#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;

namespace AdvancedRDLab.Services
{
    public sealed class ActionResult
    {
        public bool Success { get; set; }
        public string MessageKey { get; set; } = string.Empty;
        public object? Payload { get; set; }

        public static ActionResult Ok(string key = "", object? payload = null)
            => new() { Success = true, MessageKey = key, Payload = payload };

        public static ActionResult Fail(string key)
            => new() { Success = false, MessageKey = key };
    }

    /// <summary>
    /// Synchronizes R&D Laboratory state with real player-owned R&D Laboratory BuildingRegistrations
    /// and real hired EmployeeInstances (Vanilla/RLO workflow — zero fake hiring or parallel payroll).
    /// </summary>
    public sealed class RDLabManager
    {
        private readonly RDConfigDatabase _config;
        private readonly IGameEconomyAdapter _economy;
        private readonly IGameBusinessAndStaffAdapter _worldAdapter;

        public RDLabManager(
            RDConfigDatabase config,
            IGameEconomyAdapter economy,
            IGameBusinessAndStaffAdapter worldAdapter)
        {
            _config = config;
            _economy = economy;
            _worldAdapter = worldAdapter;
        }

        public LaboratoryData? GetPrimaryLab(RDLabSaveData save)
        {
            return save.Laboratories.FirstOrDefault(l => l.Status != LabStatus.NotOwned);
        }

        public List<LaboratoryData> GetActiveLabs(RDLabSaveData save)
        {
            return save.Laboratories.Where(l => l.Status != LabStatus.NotOwned).ToList();
        }

        /// <summary>
        /// Discovers player-owned R&D Laboratory businesses and their hired employees from the game.
        /// </summary>
        public void SyncWithNativeWorld(
            RDLabSaveData save,
            int currentGameDay,
            bool requireEquipment = true,
            bool requireShiftOrDesk = true)
        {
            if (!_worldAdapter.IsAvailable)
                return;

            var nativeLabs = _worldAdapter.GetPlayerRDLabs();
            var activeAddressKeys = new HashSet<string>(nativeLabs.Select(n => n.AddressKey), StringComparer.OrdinalIgnoreCase);

            // 1. Add or update labs that exist in-game
            foreach (var snap in nativeLabs)
            {
                var lab = save.Laboratories.FirstOrDefault(l =>
                    string.Equals(l.PropertyReference, snap.AddressKey, StringComparison.OrdinalIgnoreCase));

                if (lab == null)
                {
                    lab = new LaboratoryData
                    {
                        LabId = IdGenerator.NextId(save, "lab"),
                        DisplayName = snap.BusinessName,
                        Tier = 1,
                        PropertyReference = snap.AddressKey,
                        Status = LabStatus.SetupRequired,
                        CreatedAtGameDay = currentGameDay
                    };
                    save.Laboratories.Add(lab);
                    ModLogger.Info($"Discovered new native R&D Laboratory business '{lab.DisplayName}' at '{snap.AddressKey}'.");
                }
                else
                {
                    lab.DisplayName = snap.BusinessName;
                }

                lab.PhysicalEquipmentIds = snap.DetectedPhysicalEquipmentIds != null
                    ? new List<string>(snap.DetectedPhysicalEquipmentIds)
                    : new List<string>();
                lab.PhysicalFurnitureCounts = snap.DetectedPhysicalFurnitureCounts != null
                    ? new Dictionary<string, int>(snap.DetectedPhysicalFurnitureCounts, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                lab.PhysicalStorageCapacity = Math.Max(0, snap.DetectedStorageCapacity);

                SyncLabEmployees(save, lab, snap, currentGameDay);
                RefreshLabStatus(save, lab, suspendedByFunds: lab.Status == LabStatus.Suspended, temporarilyClosed: snap.IsTemporarilyClosed, requireEquipment: requireEquipment, requireShiftOrDesk: requireShiftOrDesk);
            }

            // 2. Mark labs whose business was closed/sold in-game as NotOwned (never deleting historical products)
            foreach (var lab in save.Laboratories)
            {
                if (!activeAddressKeys.Contains(lab.PropertyReference))
                {
                    lab.Status = LabStatus.NotOwned;
                    lab.StaffIds.Clear();
                }
            }
        }

        private void SyncLabEmployees(RDLabSaveData save, LaboratoryData lab, LabBusinessSnapshot snap, int currentGameDay)
        {
            var nativeEmps = _worldAdapter.GetEmployeesAtAddress(snap.AddressKey);
            var activeEmpIds = new HashSet<string>(nativeEmps.Select(e => e.EmployeeId), StringComparer.OrdinalIgnoreCase);

            lab.StaffIds.Clear();

            foreach (var emp in nativeEmps)
            {
                lab.StaffIds.Add(emp.EmployeeId);

                var meta = save.Researchers.FirstOrDefault(r =>
                    string.Equals(r.ResearcherId, emp.EmployeeId, StringComparison.OrdinalIgnoreCase));

                int derivedSkill = (int)RDFormulas.Clamp(emp.PrimarySkillValue > 0f ? emp.PrimarySkillValue : 50f, 25f, 100f);

                if (meta == null)
                {
                    var mappedRole = MapNativeSkillToRole(emp.PrimarySkillName);
                    if (!mappedRole.HasValue)
                    {
                        var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, "emp_meta", emp.EmployeeId);
                        var roles = (ResearcherRole[])Enum.GetValues(typeof(ResearcherRole));
                        mappedRole = roles[rng.Next(roles.Length)];
                    }
                    var defaultRole = mappedRole.Value;

                    meta = new ResearcherData
                    {
                        ResearcherId = emp.EmployeeId,
                        FullName = emp.FullName,
                        Role = defaultRole,
                        Skills = BuildSkillsFromNative(derivedSkill, defaultRole),
                        HourlyWage = emp.HourlyWage,
                        AssignedWeeklyHours = emp.AssignedWeeklyHours,
                        HasWorkstation = emp.HasWorkstation,
                        IsAbsent = emp.IsAbsent,
                        AssignedLabId = lab.LabId,
                        HiredAtGameDay = currentGameDay
                    };
                    save.Researchers.Add(meta);
                }
                else
                {
                    meta.FullName = emp.FullName;
                    meta.HourlyWage = emp.HourlyWage;
                    meta.AssignedWeeklyHours = emp.AssignedWeeklyHours;
                    meta.HasWorkstation = emp.HasWorkstation;
                    meta.IsAbsent = emp.IsAbsent;
                    meta.AssignedLabId = lab.LabId;
                }
            }

            // Remove metadata for employees no longer working at this lab & unassign them from active projects
            var departed = save.Researchers
                .Where(r => r.AssignedLabId == lab.LabId && !activeEmpIds.Contains(r.ResearcherId))
                .ToList();

            foreach (var r in departed)
            {
                if (!string.IsNullOrEmpty(r.AssignedProjectId))
                {
                    var proj = save.Projects.FirstOrDefault(p => p.ProjectId == r.AssignedProjectId);
                    proj?.AssignedStaffIds.Remove(r.ResearcherId);
                }
                save.Researchers.Remove(r);
            }
        }

        private static ResearcherRole? MapNativeSkillToRole(string? skillName)
        {
            if (string.IsNullOrWhiteSpace(skillName))
                return null;

            return skillName!.ToLowerInvariant() switch
            {
                "ardl:skill_research_director" => ResearcherRole.ResearchDirector,
                "ardl:skill_product_designer" => ResearcherRole.ProductDesigner,
                "ardl:skill_material_engineer" => ResearcherRole.MaterialEngineer,
                "ardl:skill_product_engineer" => ResearcherRole.ProductEngineer,
                "ardl:skill_researcher" => ResearcherRole.ProductEngineer,
                "ardl:skill_quality_tester" => ResearcherRole.QualityTester,
                "ardl:skill_market_analyst" => ResearcherRole.MarketAnalyst,
                _ => null
            };
        }

        private static ResearcherSkills BuildSkillsFromNative(int baseSkill, ResearcherRole role)
        {
            int secondary = Math.Max(25, baseSkill - 15);
            return new ResearcherSkills
            {
                Research = role == ResearcherRole.ResearchDirector ? baseSkill : secondary,
                Design = role == ResearcherRole.ProductDesigner ? baseSkill : secondary,
                Materials = role == ResearcherRole.MaterialEngineer ? baseSkill : secondary,
                Engineering = role == ResearcherRole.ProductEngineer ? baseSkill : secondary,
                Testing = role == ResearcherRole.QualityTester ? baseSkill : secondary,
                MarketAnalysis = role == ResearcherRole.MarketAnalyst ? baseSkill : secondary
            };
        }

        public ActionResult SetResearcherRole(RDLabSaveData save, string researcherId, ResearcherRole newRole)
        {
            var staff = save.Researchers.FirstOrDefault(r => r.ResearcherId == researcherId);
            if (staff == null)
                return ActionResult.Fail("ardl.err.staff_not_found");

            int bestSkill = Math.Max(45, staff.Skills.GetPrimarySkill(staff.Role));
            staff.Role = newRole;
            staff.Skills = BuildSkillsFromNative(bestSkill, newRole);
            return ActionResult.Ok("ardl.msg.role_updated");
        }

        public static int GetBaseMaterialUnitsForTier(int productTier)
        {
            return productTier switch
            {
                1 => 10,
                2 => 25,
                3 => 50,
                4 => 90,
                >= 5 => 150,
                _ => 10
            };
        }

        public static int GetPrototypeMaterialRequirement(int productTier, PrototypeQualityMode mode)
        {
            int baseUnits = GetBaseMaterialUnitsForTier(productTier);
            float mult = mode switch
            {
                PrototypeQualityMode.Budget => 0.80f,
                PrototypeQualityMode.HighQuality => 1.30f,
                _ => 1.00f
            };
            return Math.Max(2, (int)Math.Round(baseUnits * mult));
        }

        public static int GetTestingMaterialRequirement(int productTier)
        {
            int baseUnits = GetBaseMaterialUnitsForTier(productTier);
            return Math.Max(2, (int)Math.Round(baseUnits * 0.40f));
        }

        public static int GetImprovementMaterialRequirement(int productTier)
        {
            int baseUnits = GetBaseMaterialUnitsForTier(productTier);
            return Math.Max(2, (int)Math.Round(baseUnits * 0.30f));
        }

        public int GetCategoryMaterialStock(LaboratoryData lab, string categoryId)
        {
            var mat = _config.GetMaterialForCategory(categoryId);
            if (mat == null)
                return 0;

            int total = 0;
            foreach (var itemName in mat.GetAllAcceptedItemNames().Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (_worldAdapter.IsAvailable)
                    total += _worldAdapter.GetPhysicalItemStock(lab.PropertyReference, itemName);
                else
                    total += lab.GetMaterialStock(itemName);
            }
            return total;
        }

        public bool HasRequiredMaterials(LaboratoryData lab, string categoryId, int requiredUnits)
        {
            if (requiredUnits <= 0)
                return true;

            var mat = _config.GetMaterialForCategory(categoryId);
            if (mat == null)
                return true;

            return GetCategoryMaterialStock(lab, categoryId) >= requiredUnits;
        }

        public bool TryConsumeMaterials(LaboratoryData lab, string categoryId, int requiredUnits)
        {
            if (requiredUnits <= 0)
                return true;

            var mat = _config.GetMaterialForCategory(categoryId);
            if (mat == null)
                return true;

            if (GetCategoryMaterialStock(lab, categoryId) < requiredUnits)
                return false;

            int remaining = requiredUnits;
            foreach (var itemName in mat.GetAllAcceptedItemNames().Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (remaining <= 0) break;
                if (_worldAdapter.IsAvailable)
                {
                    int taken = _worldAdapter.TryConsumePhysicalItemStock(lab.PropertyReference, itemName, remaining);
                    remaining -= taken;
                }
                else
                {
                    int current = lab.GetMaterialStock(itemName);
                    int take = Math.Min(remaining, current);
                    if (take > 0)
                    {
                        lab.MaterialStock ??= new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        lab.MaterialStock[itemName] = current - take;
                        remaining -= take;
                    }
                }
            }

            return remaining <= 0;
        }

        public ActionResult BuyEquipment(RDLabSaveData save, LaboratoryData lab, string equipmentId, int currentGameDay, float costMultiplier = 1.0f)
        {
            if (lab.Status == LabStatus.NotOwned)
                return ActionResult.Fail("ardl.err.lab_not_operational");

            var eq = _config.GetEquipment(equipmentId);
            if (eq == null)
                return ActionResult.Fail("ardl.err.equipment_not_found");

            if (lab.HasEquipment(eq.EquipmentId))
                return ActionResult.Fail("ardl.err.equipment_already_owned");

            if (lab.Tier < eq.RequiredLabTier)
                return ActionResult.Fail("ardl.err.lab_tier_required");

            float cost = (float)Math.Round(eq.Cost * costMultiplier, 2);
            if (!_economy.TrySpendMoney(cost, "ardl_equipment", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            lab.EquipmentIds.Add(eq.EquipmentId);
            RecordFinance(save, FinanceTransactionType.EquipmentPurchase, cost, currentGameDay, eq.EquipmentId, eq.EquipmentId);
            RefreshLabStatus(save, lab);

            return ActionResult.Ok("ardl.msg.equipment_purchased", eq);
        }

        public ActionResult UpgradeLabTier(
            RDLabSaveData save,
            LaboratoryData lab,
            int currentGameDay,
            float costMultiplier = 1.0f)
        {
            if (lab.Tier >= 4)
                return ActionResult.Fail("ardl.err.lab_max_tier");

            var nextTier = _config.GetLabTier(lab.Tier + 1);
            float cost = (float)Math.Round(nextTier.SetupCost * costMultiplier, 2);
            if (!_economy.TrySpendMoney(cost, "ardl_lab_upgrade", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            lab.Tier++;
            RecordFinance(save, FinanceTransactionType.LabUpgrade, cost, currentGameDay, lab.LabId, $"Tier {lab.Tier}");
            RefreshLabStatus(save, lab);
            return ActionResult.Ok("ardl.msg.lab_upgraded", lab);
        }

        public bool IsLabActivelyStaffedNow(LaboratoryData lab, int currentHour, bool requireShiftOrDesk = true)
        {
            if (!_worldAdapter.IsAvailable)
                return true;

            return _worldAdapter.IsLabActivelyStaffedNow(lab.PropertyReference, currentHour, requireShiftOrDesk);
        }

        public List<ResearcherData> GetLabStaff(RDLabSaveData save, string labId)
        {
            return save.Researchers.Where(r => r.AssignedLabId == labId).ToList();
        }

        public List<ResearcherData> GetActiveLabStaff(RDLabSaveData save, string labId, bool requireShiftOrDesk = true)
        {
            return save.Researchers.Where(r =>
                r.AssignedLabId == labId &&
                (requireShiftOrDesk ? r.IsEligibleForResearch : !r.IsAbsent)).ToList();
        }

        public float CalculateDailyFacilityUpkeep(LaboratoryData lab)
        {
            var tierCfg = _config.GetLabTier(lab.Tier);
            return tierCfg.DailyUpkeep;
        }

        public void RefreshLabStatus(
            RDLabSaveData save,
            LaboratoryData lab,
            bool suspendedByFunds = false,
            bool temporarilyClosed = false,
            bool requireEquipment = true,
            bool requireShiftOrDesk = true)
        {
            if (lab.Status == LabStatus.NotOwned)
                return;

            if (suspendedByFunds || temporarilyClosed)
            {
                lab.Status = LabStatus.Suspended;
                return;
            }

            var activeStaff = GetActiveLabStaff(save, lab.LabId, requireShiftOrDesk);
            if (requireEquipment && lab.GetEffectiveEquipmentIds().Count == 0)
            {
                lab.Status = LabStatus.SetupRequired;
            }
            else if (activeStaff.Count == 0)
            {
                lab.Status = LabStatus.Understaffed;
            }
            else
            {
                lab.Status = LabStatus.Operational;
            }
        }

        public static void RecordFinance(
            RDLabSaveData save,
            FinanceTransactionType type,
            float amount,
            int gameDay,
            string referenceId,
            string note)
        {
            if (amount <= 0f)
                return;

            save.FinanceLedger.Insert(0, new FinanceEntry
            {
                TransactionId = IdGenerator.NextId(save, "tx", 6),
                TransactionType = type,
                Amount = amount,
                GameDay = gameDay,
                ReferenceId = referenceId,
                Note = note
            });

            if (save.FinanceLedger.Count > 200)
                save.FinanceLedger.RemoveRange(200, save.FinanceLedger.Count - 200);
        }
    }
}
