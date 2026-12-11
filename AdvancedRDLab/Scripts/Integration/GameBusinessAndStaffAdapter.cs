#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Utilities;
using BigAmbitions.Items;
using Buildings;
using Helpers;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Reads real player-owned R&D Laboratory BuildingRegistrations and real hired EmployeeInstances
    /// directly from Big Ambitions' native systems. Never creates fake businesses or duplicate payroll.
    /// </summary>
    public sealed class GameBusinessAndStaffAdapter : IGameBusinessAndStaffAdapter
    {
        public bool IsAvailable => SaveGameManager.Current != null;

        public List<LabBusinessSnapshot> GetPlayerRDLabs()
        {
            var result = new List<LabBusinessSnapshot>();
            if (SaveGameManager.Current == null)
                return result;

            try
            {
                var playerRegs = BuildingHelper.GetPlayerBuildingRegistrations(null, null);
                if (playerRegs == null)
                    return result;

                foreach (var reg in playerRegs)
                {
                    if (reg == null || !reg.HasEstablishedBusiness)
                        continue;

                    if (!string.Equals(reg.businessTypeName, GameBusinessTypeRegistrar.RDLabBusinessTypeName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    int workstations = 0;
                    int storageCapacity = 0;
                    var detectedEquip = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var detectedFurnCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        var ws = reg.GetItemsOfType(ItemType.EmployeeWorkstation);
                        var desks = reg.GetItemsOfType(ItemType.Desk);
                        workstations = Math.Max(ws?.Count ?? 0, desks?.Count ?? 0);

                        if (reg.itemInstances != null)
                        {
                            foreach (var inst in reg.itemInstances.Values)
                            {
                                if (inst == null || string.IsNullOrEmpty(inst.itemName))
                                    continue;

                                // 1. Custom physical R&D Furniture item placed in room (ardl:furn_<id>)
                                var customFurnId = GameEquipmentRegistrar.TryExtractFurnitureId(inst.itemName);
                                if (!string.IsNullOrEmpty(customFurnId))
                                {
                                    detectedFurnCounts[customFurnId!] = detectedFurnCounts.TryGetValue(customFurnId!, out var c) ? c + 1 : 1;
                                    if (string.Equals(customFurnId, "rd_desk", StringComparison.OrdinalIgnoreCase) ||
                                        string.Equals(customFurnId, "rd_worktable", StringComparison.OrdinalIgnoreCase))
                                    {
                                        detectedEquip.Add("basic_workbench");
                                    }
                                    if (string.Equals(customFurnId, "rd_material_rack", StringComparison.OrdinalIgnoreCase))
                                    {
                                        storageCapacity += 100;
                                    }
                                    else if (string.Equals(customFurnId, "rd_storage", StringComparison.OrdinalIgnoreCase))
                                    {
                                        storageCapacity += 40;
                                    }
                                    continue;
                                }

                                // 2. Custom physical R&D Equipment item placed in room (ardl:eq_<id>)
                                var customEqId = GameEquipmentRegistrar.TryExtractEquipmentId(inst.itemName);
                                if (!string.IsNullOrEmpty(customEqId))
                                {
                                    detectedEquip.Add(customEqId!);
                                    continue;
                                }

                                // 3. Auto-detect Vanilla Desks/Workstations -> basic_workbench & Computers -> research_computer
                                var itemDef = inst.ItemCached ?? ItemsGetter.GetByName(inst.itemName, suppressError: true);
                                if (itemDef == null)
                                    continue;

                                if ((itemDef.type & ItemType.Desk) != 0 || (itemDef.type & ItemType.EmployeeWorkstation) != 0)
                                    detectedEquip.Add("basic_workbench");

                                if ((itemDef.type & ItemType.Computer) != 0)
                                    detectedEquip.Add("research_computer");

                                if ((itemDef.type & ItemType.StorageShelf) != 0)
                                    storageCapacity += 50;
                            }
                        }
                    }
                    catch { }

                    result.Add(new LabBusinessSnapshot
                    {
                        AddressKey = FormatAddressKey(reg.Address),
                        BusinessName = string.IsNullOrWhiteSpace(reg.BusinessName) ? reg.GetDisplayName() : reg.BusinessName,
                        Neighborhood = reg.Neighborhood ?? string.Empty,
                        IsTemporarilyClosed = reg.temporarilyClosed,
                        WorkstationCount = workstations,
                        DailyRent = reg.RentPerDay,
                        DetectedPhysicalEquipmentIds = detectedEquip.ToList(),
                        DetectedPhysicalFurnitureCounts = detectedFurnCounts,
                        DetectedStorageCapacity = storageCapacity
                    });
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("Failed to query player R&D Laboratory BuildingRegistrations", ex);
            }

            return result;
        }

        public List<NativeEmployeeSnapshot> GetEmployeesAtAddress(string addressKey)
        {
            var result = new List<NativeEmployeeSnapshot>();
            var game = SaveGameManager.Current;
            if (game == null || game.EmployeeInstances == null || string.IsNullOrWhiteSpace(addressKey))
                return result;

            try
            {
                foreach (var emp in game.EmployeeInstances)
                {
                    if (emp == null || emp.IsCandidate || emp.assignedAddress == null)
                        continue;

                    var empAddr = FormatAddressKey(emp.assignedAddress);
                    if (!string.Equals(empAddr, addressKey, StringComparison.OrdinalIgnoreCase))
                        continue;

                    string primarySkill = string.Empty;
                    float primaryVal = 50f;
                    try
                    {
                        primarySkill = emp.GetPrimarySkill() ?? string.Empty;
                        if (!string.IsNullOrEmpty(primarySkill))
                            primaryVal = emp.GetSkillValue(primarySkill);
                    }
                    catch { }

                    string fullName = emp.id;
                    try
                    {
                        var infoName = emp.GetEmployeeNameWithInfo();
                        if (!string.IsNullOrWhiteSpace(infoName))
                            fullName = infoName;
                    }
                    catch { }

                    result.Add(new NativeEmployeeSnapshot
                    {
                        EmployeeId = emp.id,
                        FullName = string.IsNullOrWhiteSpace(fullName) ? emp.id : fullName,
                        AssignedAddressKey = empAddr,
                        HourlyWage = emp.hourlyWage,
                        AssignedWeeklyHours = emp.assignedWeeklyHours,
                        HasWorkstation = emp.assignedWorkStationItems != null && emp.assignedWorkStationItems.Count > 0,
                        IsAbsent = emp.isAbsent,
                        PrimarySkillName = primarySkill,
                        PrimarySkillValue = primaryVal
                    });
                }

                // Merge professionals hired via RealLifeOverhaul's "Open Roles" ("เปิดตำแหน่งงาน")
                var rloPeople = RLOHiringBridge.GetRLOPeopleAtAddress(addressKey);
                if (rloPeople.Count > 0)
                {
                    var nativeById = result.ToDictionary(x => x.EmployeeId, x => x, StringComparer.OrdinalIgnoreCase);
                    foreach (var p in rloPeople)
                    {
                        string mappedSkillId = GameHiringAdapter.MapRoleToSkillId(p.MappedRole);
                        if (!p.IsOffGamePayroll && !string.IsNullOrEmpty(p.NativeEmployeeId) &&
                            nativeById.TryGetValue(p.NativeEmployeeId, out var existing))
                        {
                            // Upgrade generic ba:skill_programmer/graphicdesigner to the exact R&D role matching their RLO title
                            if (GameSkillRegistrar.TryMapSkillToRole(existing.PrimarySkillName) == null)
                                existing.PrimarySkillName = mappedSkillId;
                            continue;
                        }

                        if (p.IsOffGamePayroll)
                        {
                            string rloEmpId = "rlo_" + (!string.IsNullOrWhiteSpace(p.ProfileId) ? p.ProfileId : p.FullName.Replace(" ", "_"));
                            if (!nativeById.ContainsKey(rloEmpId))
                            {
                                result.Add(new NativeEmployeeSnapshot
                                {
                                    EmployeeId = rloEmpId,
                                    FullName = p.FullName,
                                    AssignedAddressKey = addressKey,
                                    HourlyWage = p.HourlyWage,
                                    AssignedWeeklyHours = 40,
                                    HasWorkstation = true,
                                    IsAbsent = false,
                                    PrimarySkillName = mappedSkillId,
                                    PrimarySkillValue = p.MainSkill
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"Failed to query EmployeeInstances for address '{addressKey}'", ex);
            }

            return result;
        }

        private RulesCompatibilityInfo? _cachedCompatInfo;

        private static BuildingRegistration? FindPlayerBuildingRegistration(string addressKey)
        {
            if (SaveGameManager.Current == null || string.IsNullOrWhiteSpace(addressKey))
                return null;

            var playerRegs = BuildingHelper.GetPlayerBuildingRegistrations(null, null);
            return playerRegs?.FirstOrDefault(r =>
                r != null && string.Equals(FormatAddressKey(r.Address), addressKey, StringComparison.OrdinalIgnoreCase));
        }

        public int GetPhysicalItemStock(string addressKey, string vanillaItemName)
        {
            if (SaveGameManager.Current == null || string.IsNullOrWhiteSpace(addressKey) || string.IsNullOrWhiteSpace(vanillaItemName))
                return 0;

            try
            {
                var reg = FindPlayerBuildingRegistration(addressKey);
                if (reg == null)
                    return 0;

                int stock = 0;
                try
                {
                    stock = BuildingHelper.CountTotalResourcesInStock(reg, vanillaItemName, includeProducers: false, includePallets: true, includeBoxItemInstances: true);
                }
                catch { }

                int manual = 0;
                if (reg.itemInstances != null)
                {
                    foreach (var inst in reg.itemInstances.Values)
                    {
                        if (inst == null) continue;
                        try { manual += inst.GetAmountByItemName(vanillaItemName); } catch { }
                    }
                }

                return Math.Max(stock, manual);
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to read physical stock of '{vanillaItemName}' at '{addressKey}': {ex.Message}");
                return 0;
            }
        }

        public int TryConsumePhysicalItemStock(string addressKey, string vanillaItemName, int maxAmountToConsume)
        {
            if (maxAmountToConsume <= 0 || SaveGameManager.Current == null || string.IsNullOrWhiteSpace(addressKey) || string.IsNullOrWhiteSpace(vanillaItemName))
                return 0;

            try
            {
                var reg = FindPlayerBuildingRegistration(addressKey);
                if (reg == null || reg.itemInstances == null)
                    return 0;

                int remaining = maxAmountToConsume;
                int consumed = 0;

                // 1. Consume from storage racks / shelves / pallets holding CargoInstances
                foreach (var inst in reg.itemInstances.Values.ToList())
                {
                    if (remaining <= 0) break;
                    if (inst?.cargoInstances == null || inst.cargoInstances.Count == 0) continue;

                    for (int i = inst.cargoInstances.Count - 1; i >= 0 && remaining > 0; i--)
                    {
                        var cargo = inst.cargoInstances[i];
                        if (cargo == null || cargo.amount <= 0) continue;
                        if (!string.Equals(cargo.itemName, vanillaItemName, StringComparison.OrdinalIgnoreCase)) continue;

                        int take = Math.Min(remaining, cargo.amount);
                        inst.ReduceFromCargo(cargo, take);
                        remaining -= take;
                        consumed += take;
                    }

                    try { BuildingHelper.RemoveEmptyCargo(inst.cargoInstances); } catch { }
                }

                // Also check nestedCargoInstances inside pallets/boxes if still remaining
                if (remaining > 0)
                {
                    foreach (var inst in reg.itemInstances.Values.ToList())
                    {
                        if (remaining <= 0) break;
                        if (inst?.cargoInstances == null) continue;

                        foreach (var outer in inst.cargoInstances)
                        {
                            if (remaining <= 0) break;
                            if (outer?.nestedCargoInstances == null || outer.nestedCargoInstances.Count == 0) continue;

                            for (int j = outer.nestedCargoInstances.Count - 1; j >= 0 && remaining > 0; j--)
                            {
                                var nested = outer.nestedCargoInstances[j];
                                if (nested == null || nested.amount <= 0) continue;
                                if (!string.Equals(nested.itemName, vanillaItemName, StringComparison.OrdinalIgnoreCase)) continue;

                                int take = Math.Min(remaining, nested.amount);
                                nested.amount -= take;
                                remaining -= take;
                                consumed += take;
                                if (nested.amount <= 0)
                                    outer.nestedCargoInstances.RemoveAt(j);
                            }

                            try { inst.OnItemsInCargoUpdated()?.Invoke(); } catch { }
                        }
                    }
                }

                if (consumed > 0)
                {
                    SaveGameManager.MarkChange();
                }

                return consumed;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"Failed to consume physical stock of '{vanillaItemName}' at '{addressKey}'", ex);
                return 0;
            }
        }

        public bool IsLabActivelyStaffedNow(string addressKey, int currentHour, bool requireShiftOrDesk = true)
        {
            var game = SaveGameManager.Current;
            if (game == null || string.IsNullOrWhiteSpace(addressKey))
                return false;

            try
            {
                if (!TryParseAddressKey(addressKey, out int targetStreetNum, out string targetStreetName))
                    return false;

                var playerRegs = BuildingHelper.GetPlayerBuildingRegistrations(null, null);
                BuildingRegistration? reg = null;
                if (playerRegs != null)
                {
                    for (int i = 0; i < playerRegs.Count; i++)
                    {
                        var r = playerRegs[i];
                        if (r != null && AddressMatches(r.Address, targetStreetNum, targetStreetName))
                        {
                            reg = r;
                            break;
                        }
                    }
                }

                if (reg == null || !reg.HasEstablishedBusiness)
                    return false;

                // Exception: If the player themselves is working in the R&D Lab, processes always run (even on days off / after hours!)
                if (PlayerHelper.IsPlayerWorkingAtRegistration(reg))
                    return true;

                // Otherwise, if temporarily closed or outside business opening hours (e.g. day off), pause machine processes!
                if (reg.temporarilyClosed)
                    return false;

                if (requireShiftOrDesk && !BusinessHelper.IsBusinessOpen(reg, currentHour))
                    return false;

                if (game.EmployeeInstances == null)
                    return false;

                for (int i = 0; i < game.EmployeeInstances.Count; i++)
                {
                    var emp = game.EmployeeInstances[i];
                    if (emp == null || emp.IsCandidate || emp.isAbsent || emp.assignedAddress == null)
                        continue;

                    if (!AddressMatches(emp.assignedAddress, targetStreetNum, targetStreetName))
                        continue;

                    if (!requireShiftOrDesk)
                        return true;

                    try
                    {
                        if (emp.IsWorking(false, default))
                            return true;
                    }
                    catch
                    {
                        if (emp.assignedWeeklyHours > 0)
                            return true;
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"IsLabActivelyStaffedNow check failed for '{addressKey}': {ex.Message}");
                return false;
            }
        }

        private static bool TryParseAddressKey(string addressKey, out int streetNumber, out string streetName)
        {
            int sep = addressKey.IndexOf('|');
            if (sep <= 0 || sep >= addressKey.Length - 1)
            {
                streetNumber = 0;
                streetName = string.Empty;
                return false;
            }

            if (!int.TryParse(addressKey.Substring(0, sep), out streetNumber))
            {
                streetName = string.Empty;
                return false;
            }

            streetName = addressKey.Substring(sep + 1);
            return true;
        }

        private static bool AddressMatches(Address? addr, int streetNumber, string streetName)
        {
            return addr != null
                && addr.streetNumber == streetNumber
                && string.Equals(addr.streetName, streetName, StringComparison.OrdinalIgnoreCase);
        }

        public RulesCompatibilityInfo GetCompatibilityInfo()
        {
            if (_cachedCompatInfo != null)
                return _cachedCompatInfo;

            var info = new RulesCompatibilityInfo();
            try
            {
                var rloAsm = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => string.Equals(a.GetName().Name, "RealLifeOverhaul", StringComparison.OrdinalIgnoreCase));

                if (rloAsm != null)
                {
                    info.IsRLODetected = true;
                    info.RLOVersion = rloAsm.GetName().Version?.ToString() ?? "unknown";
                    info.StatusSummaryKey = "ardl.compat.rlo_detected";
                }
                else
                {
                    info.IsRLODetected = false;
                    info.StatusSummaryKey = "ardl.compat.vanilla";
                }
            }
            catch
            {
                info.StatusSummaryKey = "ardl.compat.vanilla";
            }

            _cachedCompatInfo = info;
            return info;
        }

        public static string FormatAddressKey(Address? address)
        {
            if (address == null)
                return string.Empty;

            return $"{address.streetNumber}|{address.streetName}";
        }
    }
}
