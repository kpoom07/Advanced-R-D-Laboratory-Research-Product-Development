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
    public sealed class ResearchProjectManager
    {
        private readonly RDConfigDatabase _config;
        private readonly IGameEconomyAdapter _economy;
        private readonly IProductMarketAdapter _productMarket;
        private readonly RDLabManager _labManager;

        public ResearchProjectManager(
            RDConfigDatabase config,
            IGameEconomyAdapter economy,
            IProductMarketAdapter productMarket,
            RDLabManager labManager)
        {
            _config = config;
            _economy = economy;
            _productMarket = productMarket;
            _labManager = labManager;
        }

        public List<ResearchProjectData> GetActiveProjects(RDLabSaveData save, string labId)
        {
            return save.Projects.Where(p =>
                p.LabId == labId &&
                p.Stage != ResearchStage.Completed &&
                p.Stage != ResearchStage.Cancelled).ToList();
        }

        public ActionResult CreateProject(
            RDLabSaveData save,
            LaboratoryData lab,
            ProductConceptData concept,
            float budget,
            int currentGameDay,
            string? marketReportId = null,
            bool requireEquipment = true,
            bool requireShiftOrDesk = true)
        {
            _labManager.RefreshLabStatus(save, lab, requireEquipment: requireEquipment, requireShiftOrDesk: requireShiftOrDesk);
            if (lab.Status != LabStatus.Operational)
                return ActionResult.Fail("ardl.err.lab_not_operational");

            var labTier = _config.GetLabTier(lab.Tier);
            var active = GetActiveProjects(save, lab.LabId);
            if (active.Count >= labTier.ResearchSlots)
                return ActionResult.Fail("ardl.err.no_research_slots");

            var tierCfg = _config.GetProductTier(concept.ProductTier);
            if (concept.ProductTier > labTier.MaxProductTier)
                return ActionResult.Fail("ardl.err.lab_tier_required");

            if (string.IsNullOrWhiteSpace(concept.ProductName))
                return ActionResult.Fail("ardl.err.invalid_product_name");

            var staff = _labManager.GetLabStaff(save, lab.LabId);
            var report = string.IsNullOrEmpty(marketReportId)
                ? save.MarketResearchReports.FirstOrDefault(r => r.CategoryId == concept.CategoryId && r.Segment == concept.TargetSegment)
                : save.MarketResearchReports.FirstOrDefault(r => r.ReportId == marketReportId);

            var feasibility = RDFormulas.CalculateFeasibility(lab, concept, budget, staff, _config, report);

            var project = new ResearchProjectData
            {
                ProjectId = IdGenerator.NextId(save, "proj"),
                LabId = lab.LabId,
                Concept = concept,
                Stage = ResearchStage.Concept,
                ProgressRP = 0f,
                RequiredRP = tierCfg.RequiredRP,
                Budget = Math.Max(1000f, budget),
                CostSpent = 0f,
                FeasibilityScore = feasibility.FeasibilityScore,
                CurrentRisk = feasibility.EstimatedRisk,
                StartedAtGameDay = currentGameDay,
                LastMarketReportId = report?.ReportId
            };

            // Auto-assign all unassigned lab staff to this new project so RP begins on the next day
            foreach (var r in staff.Where(s => string.IsNullOrEmpty(s.AssignedProjectId)))
            {
                r.AssignedProjectId = project.ProjectId;
                project.AssignedStaffIds.Add(r.ResearcherId);
            }

            save.Projects.Insert(0, project);
            return ActionResult.Ok("ardl.msg.project_created", project);
        }

        public ActionResult CreateVersionUpgradeProject(
            RDLabSaveData save,
            LaboratoryData lab,
            ProductDefinition baseProduct,
            int currentGameDay,
            bool requireEquipment = true,
            bool requireShiftOrDesk = true)
        {
            int nextVersion = baseProduct.Version + 1;
            var labTier = _config.GetLabTier(lab.Tier);
            int targetTier = Math.Min(labTier.MaxProductTier, Math.Max(baseProduct.ProductTier, Math.Min(5, baseProduct.ProductTier + 1)));
            var tierCfg = _config.GetProductTier(targetTier);

            string cleanBaseName = baseProduct.ProductName;
            int vIdx = cleanBaseName.LastIndexOf(" V", StringComparison.OrdinalIgnoreCase);
            if (vIdx > 0)
                cleanBaseName = cleanBaseName.Substring(0, vIdx);

            var concept = new ProductConceptData
            {
                ProductName = $"{cleanBaseName} V{nextVersion}",
                CategoryId = baseProduct.CategoryId,
                ProductTier = targetTier,
                TargetSegment = baseProduct.TargetSegment,
                MainFeatures = new List<string>(baseProduct.MainFeatures),
                QualityTarget = (int)RDFormulas.Clamp(baseProduct.Quality + 8f, 70f, 98f),
                TargetProductionCost = (float)Math.Round(baseProduct.ProductionCost * 0.96f, 2),
                EstimatedSellingPrice = (float)Math.Round(baseProduct.RecommendedRetailPrice * 1.12f, 2)
            };

            var res = CreateProject(save, lab, concept, tierCfg.BaseProjectBudget, currentGameDay, null, requireEquipment, requireShiftOrDesk);
            if (res.Success && res.Payload is ResearchProjectData proj)
            {
                proj.ParentProductId = baseProduct.ProductId;
                proj.TargetVersion = nextVersion;
                proj.RequiredRP = (float)Math.Round(proj.RequiredRP * 0.85f, 1); // 15% inherited R&D knowledge discount
                proj.BonusQuality += 6f;
                proj.BonusMarketFit += 4f;
                return ActionResult.Ok("ardl.msg.version_project_created", proj);
            }

            return res;
        }

        public ActionResult ToggleStaffAssignment(RDLabSaveData save, ResearchProjectData project, string researcherId)
        {
            var staff = save.Researchers.FirstOrDefault(r => r.ResearcherId == researcherId);
            if (staff == null)
                return ActionResult.Fail("ardl.err.staff_not_found");

            if (project.AssignedStaffIds.Contains(researcherId))
            {
                project.AssignedStaffIds.Remove(researcherId);
                if (staff.AssignedProjectId == project.ProjectId)
                    staff.AssignedProjectId = null;
            }
            else
            {
                if (!string.IsNullOrEmpty(staff.AssignedProjectId))
                {
                    var oldProj = save.Projects.FirstOrDefault(p => p.ProjectId == staff.AssignedProjectId);
                    oldProj?.AssignedStaffIds.Remove(researcherId);
                }

                staff.AssignedProjectId = project.ProjectId;
                project.AssignedStaffIds.Add(researcherId);
            }

            return ActionResult.Ok();
        }

        public float ProcessDailyProgress(RDLabSaveData save, LaboratoryData lab, float researchSpeedMultiplier, bool requireShiftOrDesk = true)
        {
            if (lab.Status != LabStatus.Operational)
                return 0f;

            float totalRp = 0f;
            var activeProjects = GetActiveProjects(save, lab.LabId);
            var uniBuffs = UniversityService.ComputeBuffs(save, _config);
            float effectiveSpeedMult = researchSpeedMultiplier * (1f + uniBuffs.ResearchSpeedBonus);

            foreach (var project in activeProjects)
            {
                if (project.Stage == ResearchStage.ReadyForLaunch)
                    continue;

                var assigned = save.Researchers
                    .Where(r => project.AssignedStaffIds.Contains(r.ResearcherId) &&
                                (requireShiftOrDesk ? r.IsEligibleForResearch : !r.IsAbsent))
                    .ToList();

                float rp = RDFormulas.CalculateDailyResearchPoints(lab, assigned, _config, effectiveSpeedMult);
                if (rp <= 0f)
                    continue;

                project.ProgressRP = Math.Min(project.RequiredRP, (float)Math.Round(project.ProgressRP + rp, 2));
                totalRp += rp;

                // Automatically unlock Prototype stage once Concept research reaches 30% RP
                if (project.Stage == ResearchStage.Concept && project.ProgressRP >= project.RequiredRP * 0.30f)
                {
                    project.Stage = ResearchStage.Prototype;
                }
            }

            return (float)Math.Round(totalRp, 2);
        }

        public ActionResult RunPrototype(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearchProjectData project,
            PrototypeQualityMode mode,
            int currentGameDay,
            float costMultiplier = 1.0f,
            float failureRateMultiplier = 1.0f,
            bool requireEquipment = true,
            bool requireMaterials = true)
        {
            if (project.Stage != ResearchStage.Prototype && project.Stage != ResearchStage.Testing && project.Stage != ResearchStage.FinalApproval)
                return ActionResult.Fail("ardl.err.stage_not_ready_prototype");

            var effectiveEq = lab.GetEffectiveEquipmentIds();
            bool hasWorkbench = !requireEquipment || effectiveEq.Any(id => _config.GetEquipment(id)?.UnlocksPrototype == true);
            if (!hasWorkbench)
                return ActionResult.Fail("ardl.err.workbench_required");

            int reqMat = RDLabManager.GetPrototypeMaterialRequirement(project.Concept.ProductTier, mode);
            if (requireMaterials && !_labManager.HasRequiredMaterials(lab, project.Concept.CategoryId, reqMat))
                return ActionResult.Fail("ardl.err.insufficient_materials");

            var tierCfg = _config.GetProductTier(project.Concept.ProductTier);
            float modeCostMult = mode switch
            {
                PrototypeQualityMode.Budget => 0.70f,
                PrototypeQualityMode.Standard => 1.00f,
                PrototypeQualityMode.HighQuality => 1.45f,
                _ => 1.00f
            };

            float equipDiscount = effectiveEq
                .Select(id => _config.GetEquipment(id)?.PrototypeCostReduction ?? 0f)
                .Sum();
            equipDiscount = RDFormulas.Clamp(equipDiscount, 0f, 0.45f);

            var uniBuffs = UniversityService.ComputeBuffs(save, _config);
            float effectiveCostMult = costMultiplier * (1f - uniBuffs.ResearchCostReduction);
            float effectiveFailMult = failureRateMultiplier * (1f - uniBuffs.FailureRateReduction);

            float cost = (float)Math.Round(tierCfg.PrototypeBaseCost * modeCostMult * (1f - equipDiscount) * effectiveCostMult, 2);
            if (!_economy.TrySpendMoney(cost, "ardl_prototype", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            if (requireMaterials)
                _labManager.TryConsumeMaterials(lab, project.Concept.CategoryId, reqMat);

            project.CostSpent += cost;
            RDLabManager.RecordFinance(save, FinanceTransactionType.PrototypeMaterials, cost, currentGameDay, project.ProjectId, project.Concept.ProductName);

            int iter = project.Prototypes.Count + 1;
            var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, project.ProjectId, "proto", iter.ToString(), mode.ToString());

            float modeRiskDelta = mode switch
            {
                PrototypeQualityMode.Budget => 0.12f,
                PrototypeQualityMode.Standard => 0.0f,
                PrototypeQualityMode.HighQuality => -0.08f,
                _ => 0f
            };

            float failChance = RDFormulas.Clamp((project.CurrentRisk + modeRiskDelta) * effectiveFailMult, 0.02f, 0.85f);
            bool succeeded = rng.NextDouble() >= failChance;

            var assigned = save.Researchers.Where(r => project.AssignedStaffIds.Contains(r.ResearcherId)).ToList();
            float engSkill = assigned.Select(s => s.Skills.Engineering).DefaultIfEmpty(45).Max();
            float designSkill = assigned.Select(s => s.Skills.Design).DefaultIfEmpty(45).Max();
            float matSkill = assigned.Select(s => s.Skills.Materials).DefaultIfEmpty(45).Max();

            float modeQualityBonus = mode switch
            {
                PrototypeQualityMode.Budget => -8f,
                PrototypeQualityMode.Standard => 4f,
                PrototypeQualityMode.HighQuality => 14f,
                _ => 0f
            };

            var proto = new PrototypeResult
            {
                Iteration = iter,
                Mode = mode,
                Succeeded = succeeded,
                PrototypeScore = succeeded ? (float)Math.Round(RDFormulas.Clamp(42f + engSkill * 0.42f + modeQualityBonus + rng.Next(-6, 9), 20f, 98f), 1) : 0f,
                DesignScore = succeeded ? (float)Math.Round(RDFormulas.Clamp(40f + designSkill * 0.44f + modeQualityBonus * 0.8f + rng.Next(-6, 9), 20f, 98f), 1) : 0f,
                ManufacturingFeasibility = succeeded ? (float)Math.Round(RDFormulas.Clamp(45f + matSkill * 0.38f + rng.Next(-6, 8), 25f, 96f), 1) : 0f,
                CostSpent = cost,
                CreatedAtGameDay = currentGameDay
            };

            project.Prototypes.Add(proto);
            if (!succeeded)
                return ActionResult.Fail("ardl.msg.prototype_failed");

            project.Stage = ResearchStage.Testing;
            return ActionResult.Ok("ardl.msg.prototype_succeeded", proto);
        }

        public ActionResult RunTesting(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearchProjectData project,
            int currentGameDay,
            float costMultiplier = 1.0f,
            bool requireMaterials = true)
        {
            var lastProto = project.Prototypes.LastOrDefault(p => p.Succeeded);
            if (lastProto == null)
                return ActionResult.Fail("ardl.err.no_valid_prototype");

            if (project.ProgressRP < project.RequiredRP)
                return ActionResult.Fail("ardl.err.rp_not_complete");

            int reqMat = RDLabManager.GetTestingMaterialRequirement(project.Concept.ProductTier);
            if (requireMaterials && !_labManager.HasRequiredMaterials(lab, project.Concept.CategoryId, reqMat))
                return ActionResult.Fail("ardl.err.insufficient_materials");

            var tierCfg = _config.GetProductTier(project.Concept.ProductTier);
            float cost = (float)Math.Round(tierCfg.TestingBaseCost * costMultiplier, 2);
            if (!_economy.TrySpendMoney(cost, "ardl_testing", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            if (requireMaterials)
                _labManager.TryConsumeMaterials(lab, project.Concept.CategoryId, reqMat);

            project.CostSpent += cost;
            RDLabManager.RecordFinance(save, FinanceTransactionType.TestingCost, cost, currentGameDay, project.ProjectId, project.Concept.ProductName);

            var cat = _config.GetCategory(project.Concept.CategoryId);
            var assigned = save.Researchers.Where(r => project.AssignedStaffIds.Contains(r.ResearcherId)).ToList();
            float testSkill = assigned.Select(s => s.Skills.Testing).DefaultIfEmpty(45).Max();
            float marketSkill = assigned.Select(s => s.Skills.MarketAnalysis).DefaultIfEmpty(45).Max();
            float equipTestBonus = lab.GetEffectiveEquipmentIds().Select(id => _config.GetEquipment(id)?.TestingQualityBonus ?? 0f).Sum() * 40f;

            var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, project.ProjectId, "test", project.Prototypes.Count.ToString(), project.Issues.Count.ToString());

            var report = save.MarketResearchReports.FirstOrDefault(r => r.ReportId == project.LastMarketReportId);
            float marketBase = report != null ? (report.EstimatedDemand * 0.45f + report.MarketOpportunity * 0.45f) : 58f;

            float durability = RDFormulas.Clamp(lastProto.PrototypeScore * 0.55f + testSkill * 0.35f + equipTestBonus * 0.4f + rng.Next(-7, 8), 25f, 99f);
            float reliability = RDFormulas.Clamp(lastProto.PrototypeScore * 0.50f + testSkill * 0.40f + equipTestBonus * 0.5f + rng.Next(-6, 8), 25f, 99f);
            float performance = RDFormulas.Clamp(lastProto.PrototypeScore * 0.65f + equipTestBonus * 0.35f + rng.Next(-6, 9), 25f, 99f);
            float design = lastProto.DesignScore;
            float safety = cat.RequiresSafetyCompliance
                ? RDFormulas.Clamp(52f + testSkill * 0.35f + equipTestBonus * 0.4f + rng.Next(-8, 9), 30f, 99f)
                : 90f;
            float marketFit = RDFormulas.Clamp(marketBase * 0.65f + marketSkill * 0.35f + project.BonusMarketFit + rng.Next(-5, 7), 25f, 99f);
            float testingScore = (float)Math.Round((durability + reliability + performance + safety) / 4f, 1);
            float custSat = (float)Math.Round((design * 0.35f + performance * 0.35f + marketFit * 0.30f), 1);

            // Generate 1–2 transparent defects if scores are below thresholds
            project.Issues.Clear();
            void TryAddIssue(string key, string area, float metric, float threshold)
            {
                if (metric < threshold)
                {
                    project.Issues.Add(new ProjectIssue
                    {
                        IssueId = IdGenerator.NextId(save, "iss"),
                        IssueKey = key,
                        ImpactArea = area,
                        Severity = (int)Math.Ceiling(threshold - metric),
                        FixCost = (float)Math.Round(tierCfg.ImprovementBaseCost * costMultiplier, 2),
                        Resolved = false
                    });
                }
            }

            TryAddIssue("ardl.issue.low_durability", "durability", durability, 68f);
            TryAddIssue("ardl.issue.poor_design", "design", design, 65f);
            TryAddIssue("ardl.issue.low_market_fit", "marketFit", marketFit, 65f);
            TryAddIssue("ardl.issue.high_cost", "feasibility", lastProto.ManufacturingFeasibility, 60f);

            var uniBuffs = UniversityService.ComputeBuffs(save, _config);
            float overallQuality = RDFormulas.Clamp(
                RDFormulas.CalculateOverallQuality(cat, design, lastProto.PrototypeScore, testingScore, reliability, marketFit) + project.BonusQuality + uniBuffs.QualityBonus,
                0f, 100f);

            project.Testing = new TestingMetrics
            {
                HasTested = true,
                Durability = (float)Math.Round(durability, 1),
                Reliability = (float)Math.Round(reliability, 1),
                Performance = (float)Math.Round(performance, 1),
                Design = (float)Math.Round(design, 1),
                Safety = (float)Math.Round(safety, 1),
                CustomerSatisfaction = custSat,
                ProductionFeasibility = lastProto.ManufacturingFeasibility,
                TestingScore = testingScore,
                MarketFit = (float)Math.Round(marketFit, 1),
                OverallQuality = overallQuality,
                CompliancePassed = !cat.RequiresSafetyCompliance || safety >= 55f
            };

            var approval = RDFormulas.EvaluateApproval(project, cat, _config.Balance);
            project.Stage = approval.Passed ? ResearchStage.ReadyForLaunch : ResearchStage.FinalApproval;

            return ActionResult.Ok(approval.Passed ? "ardl.msg.testing_ready_launch" : "ardl.msg.testing_needs_improvement", project.Testing);
        }

        public ActionResult ResolveIssue(RDLabSaveData save, ResearchProjectData project, string issueId, int currentGameDay)
        {
            var issue = project.Issues.FirstOrDefault(i => i.IssueId == issueId && !i.Resolved);
            if (issue == null)
                return ActionResult.Fail("ardl.err.issue_not_found");

            if (!_economy.TrySpendMoney(issue.FixCost, "ardl_improvement", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            issue.Resolved = true;
            project.CostSpent += issue.FixCost;
            RDLabManager.RecordFinance(save, FinanceTransactionType.ImprovementCost, issue.FixCost, currentGameDay, project.ProjectId, issue.IssueKey);

            var t = project.Testing;
            switch (issue.ImpactArea)
            {
                case "durability":
                    t.Durability = RDFormulas.Clamp(t.Durability + 12f, 0f, 100f);
                    t.Reliability = RDFormulas.Clamp(t.Reliability + 6f, 0f, 100f);
                    break;
                case "design":
                    t.Design = RDFormulas.Clamp(t.Design + 12f, 0f, 100f);
                    break;
                case "marketFit":
                    t.MarketFit = RDFormulas.Clamp(t.MarketFit + 12f, 0f, 100f);
                    break;
                case "feasibility":
                    t.ProductionFeasibility = RDFormulas.Clamp(t.ProductionFeasibility + 14f, 0f, 100f);
                    break;
            }

            t.TestingScore = (float)Math.Round((t.Durability + t.Reliability + t.Performance + t.Safety) / 4f, 1);
            var cat = _config.GetCategory(project.Concept.CategoryId);
            var lastProto = project.Prototypes.LastOrDefault(p => p.Succeeded);
            float protoScore = lastProto?.PrototypeScore ?? 60f;
            t.OverallQuality = RDFormulas.CalculateOverallQuality(cat, t.Design, protoScore, t.TestingScore, t.Reliability, t.MarketFit);
            t.CompliancePassed = !cat.RequiresSafetyCompliance || t.Safety >= 55f;

            var approval = RDFormulas.EvaluateApproval(project, cat, _config.Balance);
            if (approval.Passed)
                project.Stage = ResearchStage.ReadyForLaunch;

            return ActionResult.Ok("ardl.msg.issue_resolved");
        }

        public ActionResult LaunchProduct(RDLabSaveData save, ResearchProjectData project, int currentGameDay)
        {
            var cat = _config.GetCategory(project.Concept.CategoryId);
            var approval = RDFormulas.EvaluateApproval(project, cat, _config.Balance);
            if (!approval.Passed)
                return ActionResult.Fail(approval.FailedReasonKeys.FirstOrDefault() ?? "ardl.err.approval_failed");

            var product = new ProductDefinition
            {
                ProductId = IdGenerator.NextProductId(save, project.Concept.CategoryId),
                ProductName = project.Concept.ProductName,
                CategoryId = project.Concept.CategoryId,
                ProductTier = project.Concept.ProductTier,
                TargetSegment = project.Concept.TargetSegment,
                MainFeatures = new List<string>(project.Concept.MainFeatures),
                Quality = project.Testing.OverallQuality,
                DesignScore = project.Testing.Design,
                DurabilityScore = project.Testing.Durability,
                ReliabilityScore = project.Testing.Reliability,
                PerformanceScore = project.Testing.Performance,
                MarketFit = project.Testing.MarketFit,
                ProductionCost = project.Concept.TargetProductionCost,
                RecommendedRetailPrice = project.Concept.EstimatedSellingPrice,
                ResearchCost = project.CostSpent,
                LaunchDay = currentGameDay,
                Version = Math.Max(1, project.TargetVersion),
                ParentProductId = project.ParentProductId
            };

            var reg = _productMarket.RegisterProduct(product);
            product.IntegrationMode = reg.Mode;
            product.LaunchStatus = reg.LaunchStatus;
            product.GameProductReference = reg.GameProductReference;
            product.FactoryRecipeId = reg.FactoryRecipeId;
            product.FactoryWorkstationType = reg.FactoryWorkstationType;

            save.Products.Insert(0, product);
            project.ProducedProductId = product.ProductId;
            project.Stage = ResearchStage.Completed;
            project.CompletedAtGameDay = currentGameDay;

            ReleaseAssignedStaff(save, project);
            return ActionResult.Ok(reg.MessageKey, product);
        }

        public bool HasActiveMachineProcess(RDLabSaveData save, string projectId)
        {
            return save.ActiveMachineProcesses.Any(m => !m.Completed && m.ProjectId == projectId);
        }

        public MachineProcessData? GetActiveMachineProcess(RDLabSaveData save, string projectId)
        {
            return save.ActiveMachineProcesses.FirstOrDefault(m => !m.Completed && m.ProjectId == projectId);
        }

        /// <summary>
        /// Queues a timed Prototype build on the 3D Printer or Automated Prototype Line (4–6 game hours).
        /// </summary>
        public ActionResult QueuePrototypeProcess(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearchProjectData project,
            PrototypeQualityMode mode,
            int currentGameDay,
            int currentGameHour,
            float costMultiplier = 1.0f,
            bool requireEquipment = true,
            bool requireMaterials = true)
        {
            if (HasActiveMachineProcess(save, project.ProjectId))
                return ActionResult.Fail("ardl.err.machine_busy");

            if (project.Stage != ResearchStage.Prototype && project.Stage != ResearchStage.Testing && project.Stage != ResearchStage.FinalApproval)
                return ActionResult.Fail("ardl.err.stage_not_ready_prototype");

            var effectiveEq = lab.GetEffectiveEquipmentIds();
            bool hasWorkbench = !requireEquipment || effectiveEq.Any(id => _config.GetEquipment(id)?.UnlocksPrototype == true);
            if (!hasWorkbench)
                return ActionResult.Fail("ardl.err.workbench_required");

            int reqMat = RDLabManager.GetPrototypeMaterialRequirement(project.Concept.ProductTier, mode);
            if (requireMaterials && !_labManager.HasRequiredMaterials(lab, project.Concept.CategoryId, reqMat))
                return ActionResult.Fail("ardl.err.insufficient_materials");

            var tierCfg = _config.GetProductTier(project.Concept.ProductTier);
            float modeCostMult = mode switch
            {
                PrototypeQualityMode.Budget => 0.70f,
                PrototypeQualityMode.Standard => 1.00f,
                PrototypeQualityMode.HighQuality => 1.45f,
                _ => 1.00f
            };

            float equipDiscount = RDFormulas.Clamp(effectiveEq.Select(id => _config.GetEquipment(id)?.PrototypeCostReduction ?? 0f).Sum(), 0f, 0.45f);
            float cost = (float)Math.Round(tierCfg.PrototypeBaseCost * modeCostMult * (1f - equipDiscount) * costMultiplier, 2);

            if (!_economy.TrySpendMoney(cost, "ardl_prototype", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            if (requireMaterials)
                _labManager.TryConsumeMaterials(lab, project.Concept.CategoryId, reqMat);

            project.CostSpent += cost;
            RDLabManager.RecordFinance(save, FinanceTransactionType.PrototypeMaterials, cost, currentGameDay, project.ProjectId, project.Concept.ProductName);

            bool hasAutoLine = effectiveEq.Contains("automated_prototype_line");
            string machineId = hasAutoLine ? "automated_prototype_line" : "printer_3d";
            int hours = hasAutoLine ? 3 : (mode == PrototypeQualityMode.HighQuality ? 6 : 4);

            var proc = new MachineProcessData
            {
                ProcessId = IdGenerator.NextId(save, "proc"),
                ProjectId = project.ProjectId,
                LabId = lab.LabId,
                ProductName = project.Concept.ProductName,
                EquipmentId = machineId,
                AssignedEmployeeId = project.AssignedStaffIds.FirstOrDefault(),
                ProcessType = MachineProcessType.Prototype,
                PrototypeMode = mode,
                DurationHours = hours,
                ElapsedHours = 0,
                CostPaid = cost,
                StartedGameDay = currentGameDay,
                StartedGameHour = currentGameHour,
                Completed = false
            };

            save.ActiveMachineProcesses.Add(proc);
            return ActionResult.Ok("ardl.msg.machine_started_proto", proc);
        }

        /// <summary>
        /// Queues a timed Testing scan on the Quality Scanner or Material Analyzer (4–5 game hours).
        /// </summary>
        public ActionResult QueueTestingProcess(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearchProjectData project,
            int currentGameDay,
            int currentGameHour,
            float costMultiplier = 1.0f,
            bool requireMaterials = true)
        {
            if (HasActiveMachineProcess(save, project.ProjectId))
                return ActionResult.Fail("ardl.err.machine_busy");

            if (!project.Prototypes.Any(p => p.Succeeded))
                return ActionResult.Fail("ardl.err.no_valid_prototype");

            if (project.ProgressRP < project.RequiredRP)
                return ActionResult.Fail("ardl.err.rp_not_complete");

            int reqMat = RDLabManager.GetTestingMaterialRequirement(project.Concept.ProductTier);
            if (requireMaterials && !_labManager.HasRequiredMaterials(lab, project.Concept.CategoryId, reqMat))
                return ActionResult.Fail("ardl.err.insufficient_materials");

            var tierCfg = _config.GetProductTier(project.Concept.ProductTier);
            float cost = (float)Math.Round(tierCfg.TestingBaseCost * costMultiplier, 2);
            if (!_economy.TrySpendMoney(cost, "ardl_testing", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            if (requireMaterials)
                _labManager.TryConsumeMaterials(lab, project.Concept.CategoryId, reqMat);

            project.CostSpent += cost;
            RDLabManager.RecordFinance(save, FinanceTransactionType.TestingCost, cost, currentGameDay, project.ProjectId, project.Concept.ProductName);

            var effectiveEq = lab.GetEffectiveEquipmentIds();
            string machineId = effectiveEq.Contains("quality_scanner") ? "quality_scanner" : "material_analyzer";
            int hours = effectiveEq.Contains("quality_scanner") ? 4 : 5;

            var proc = new MachineProcessData
            {
                ProcessId = IdGenerator.NextId(save, "proc"),
                ProjectId = project.ProjectId,
                LabId = lab.LabId,
                ProductName = project.Concept.ProductName,
                EquipmentId = machineId,
                AssignedEmployeeId = project.AssignedStaffIds.FirstOrDefault(),
                ProcessType = MachineProcessType.Testing,
                DurationHours = hours,
                ElapsedHours = 0,
                CostPaid = cost,
                StartedGameDay = currentGameDay,
                StartedGameHour = currentGameHour,
                Completed = false
            };

            save.ActiveMachineProcesses.Add(proc);
            return ActionResult.Ok("ardl.msg.machine_started_test", proc);
        }

        /// <summary>
        /// Queues a timed Defect Improvement cycle on the Material Analyzer or Quality Scanner (3 game hours).
        /// </summary>
        public ActionResult QueueImprovementProcess(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearchProjectData project,
            string issueId,
            int currentGameDay,
            int currentGameHour,
            bool requireMaterials = true)
        {
            if (HasActiveMachineProcess(save, project.ProjectId))
                return ActionResult.Fail("ardl.err.machine_busy");

            var issue = project.Issues.FirstOrDefault(i => i.IssueId == issueId && !i.Resolved);
            if (issue == null)
                return ActionResult.Fail("ardl.err.issue_not_found");

            int reqMat = RDLabManager.GetImprovementMaterialRequirement(project.Concept.ProductTier);
            if (requireMaterials && !_labManager.HasRequiredMaterials(lab, project.Concept.CategoryId, reqMat))
                return ActionResult.Fail("ardl.err.insufficient_materials");

            if (!_economy.TrySpendMoney(issue.FixCost, "ardl_improvement", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            if (requireMaterials)
                _labManager.TryConsumeMaterials(lab, project.Concept.CategoryId, reqMat);

            project.CostSpent += issue.FixCost;
            RDLabManager.RecordFinance(save, FinanceTransactionType.ImprovementCost, issue.FixCost, currentGameDay, project.ProjectId, issue.IssueKey);

            var effectiveEq = lab.GetEffectiveEquipmentIds();
            string machineId = effectiveEq.Contains("material_analyzer") ? "material_analyzer" : "quality_scanner";

            var proc = new MachineProcessData
            {
                ProcessId = IdGenerator.NextId(save, "proc"),
                ProjectId = project.ProjectId,
                LabId = lab.LabId,
                ProductName = project.Concept.ProductName,
                EquipmentId = machineId,
                AssignedEmployeeId = project.AssignedStaffIds.FirstOrDefault(),
                ProcessType = MachineProcessType.Improvement,
                TargetIssueId = issue.IssueId,
                DurationHours = 3,
                ElapsedHours = 0,
                CostPaid = issue.FixCost,
                StartedGameDay = currentGameDay,
                StartedGameHour = currentGameHour,
                Completed = false
            };

            save.ActiveMachineProcesses.Add(proc);
            return ActionResult.Ok("ardl.msg.machine_started_improve", proc);
        }

        /// <summary>
        /// Advances active R&D machine processes by 1 in-game hour (triggered on GlobalEvents.onNewHour).
        /// Only advances when an employee is actively working during open hours OR the player is working in the lab.
        /// </summary>
        public List<MachineProcessData> ProcessHourlyMachineTicks(
            RDLabSaveData save,
            int currentGameDay,
            int currentGameHour,
            float costMultiplier = 1.0f,
            float failureRateMultiplier = 1.0f,
            bool requireShiftOrDesk = true)
        {
            var finished = new List<MachineProcessData>();
            int totalHours = currentGameDay * 24 + currentGameHour;
            if (totalHours <= save.LastProcessedTotalHours)
                return finished;

            save.LastProcessedTotalHours = totalHours;

            foreach (var proc in save.ActiveMachineProcesses.Where(p => !p.Completed).ToList())
            {
                var lab = save.Laboratories.FirstOrDefault(l => l.LabId == proc.LabId);
                var project = save.Projects.FirstOrDefault(p => p.ProjectId == proc.ProjectId);

                if (lab == null || project == null || lab.Status != LabStatus.Operational ||
                    project.Stage == ResearchStage.Completed || project.Stage == ResearchStage.Cancelled)
                {
                    continue;
                }

                // Pause machine process if nobody is working / day off (unless player is working in the lab!)
                if (!_labManager.IsLabActivelyStaffedNow(lab, currentGameHour, requireShiftOrDesk))
                    continue;

                proc.ElapsedHours++;
                if (proc.ElapsedHours < proc.DurationHours)
                    continue;

                proc.Completed = true;
                finished.Add(proc);

                switch (proc.ProcessType)
                {
                    case MachineProcessType.Prototype:
                        FinalizePrototype(save, project, proc.PrototypeMode, proc.CostPaid, currentGameDay, failureRateMultiplier);
                        break;
                    case MachineProcessType.Testing:
                        FinalizeTesting(save, lab, project, costMultiplier);
                        break;
                    case MachineProcessType.Improvement:
                        if (!string.IsNullOrEmpty(proc.TargetIssueId))
                            FinalizeResolveIssue(project, proc.TargetIssueId!);
                        break;
                }
            }

            save.ActiveMachineProcesses.RemoveAll(p => p.Completed);
            return finished;
        }

        private ActionResult FinalizePrototype(
            RDLabSaveData save,
            ResearchProjectData project,
            PrototypeQualityMode mode,
            float costPaid,
            int currentGameDay,
            float failureRateMultiplier)
        {
            int iter = project.Prototypes.Count + 1;
            var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, project.ProjectId, "proto", iter.ToString(), mode.ToString());

            float modeRiskDelta = mode switch
            {
                PrototypeQualityMode.Budget => 0.12f,
                PrototypeQualityMode.Standard => 0.0f,
                PrototypeQualityMode.HighQuality => -0.08f,
                _ => 0f
            };

            float failChance = RDFormulas.Clamp((project.CurrentRisk + modeRiskDelta) * failureRateMultiplier, 0.02f, 0.85f);
            bool succeeded = rng.NextDouble() >= failChance;

            var assigned = save.Researchers.Where(r => project.AssignedStaffIds.Contains(r.ResearcherId)).ToList();
            float engSkill = assigned.Select(s => s.Skills.Engineering).DefaultIfEmpty(45).Max();
            float designSkill = assigned.Select(s => s.Skills.Design).DefaultIfEmpty(45).Max();
            float matSkill = assigned.Select(s => s.Skills.Materials).DefaultIfEmpty(45).Max();

            float modeQualityBonus = mode switch
            {
                PrototypeQualityMode.Budget => -8f,
                PrototypeQualityMode.Standard => 4f,
                PrototypeQualityMode.HighQuality => 14f,
                _ => 0f
            };

            var proto = new PrototypeResult
            {
                Iteration = iter,
                Mode = mode,
                Succeeded = succeeded,
                PrototypeScore = succeeded ? (float)Math.Round(RDFormulas.Clamp(42f + engSkill * 0.42f + modeQualityBonus + rng.Next(-6, 9), 20f, 98f), 1) : 0f,
                DesignScore = succeeded ? (float)Math.Round(RDFormulas.Clamp(40f + designSkill * 0.44f + modeQualityBonus * 0.8f + rng.Next(-6, 9), 20f, 98f), 1) : 0f,
                ManufacturingFeasibility = succeeded ? (float)Math.Round(RDFormulas.Clamp(45f + matSkill * 0.38f + rng.Next(-6, 8), 25f, 96f), 1) : 0f,
                CostSpent = costPaid,
                CreatedAtGameDay = currentGameDay
            };

            project.Prototypes.Add(proto);
            if (!succeeded)
                return ActionResult.Fail("ardl.msg.prototype_failed");

            project.Stage = ResearchStage.Testing;
            return ActionResult.Ok("ardl.msg.prototype_succeeded", proto);
        }

        private ActionResult FinalizeTesting(RDLabSaveData save, LaboratoryData lab, ResearchProjectData project, float costMultiplier)
        {
            var lastProto = project.Prototypes.LastOrDefault(p => p.Succeeded);
            if (lastProto == null)
                return ActionResult.Fail("ardl.err.no_valid_prototype");

            var tierCfg = _config.GetProductTier(project.Concept.ProductTier);
            var cat = _config.GetCategory(project.Concept.CategoryId);
            var assigned = save.Researchers.Where(r => project.AssignedStaffIds.Contains(r.ResearcherId)).ToList();
            float testSkill = assigned.Select(s => s.Skills.Testing).DefaultIfEmpty(45).Max();
            float marketSkill = assigned.Select(s => s.Skills.MarketAnalysis).DefaultIfEmpty(45).Max();
            float equipTestBonus = lab.GetEffectiveEquipmentIds().Select(id => _config.GetEquipment(id)?.TestingQualityBonus ?? 0f).Sum() * 40f;

            var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, project.ProjectId, "test", project.Prototypes.Count.ToString(), project.Issues.Count.ToString());
            var report = save.MarketResearchReports.FirstOrDefault(r => r.ReportId == project.LastMarketReportId);
            float marketBase = report != null ? (report.EstimatedDemand * 0.45f + report.MarketOpportunity * 0.45f) : 58f;

            float durability = RDFormulas.Clamp(lastProto.PrototypeScore * 0.55f + testSkill * 0.35f + equipTestBonus * 0.4f + rng.Next(-7, 8), 25f, 99f);
            float reliability = RDFormulas.Clamp(lastProto.PrototypeScore * 0.50f + testSkill * 0.40f + equipTestBonus * 0.5f + rng.Next(-6, 8), 25f, 99f);
            float performance = RDFormulas.Clamp(lastProto.PrototypeScore * 0.65f + equipTestBonus * 0.35f + rng.Next(-6, 9), 25f, 99f);
            float design = lastProto.DesignScore;
            float safety = cat.RequiresSafetyCompliance
                ? RDFormulas.Clamp(52f + testSkill * 0.35f + equipTestBonus * 0.4f + rng.Next(-8, 9), 30f, 99f)
                : 90f;
            float marketFit = RDFormulas.Clamp(marketBase * 0.65f + marketSkill * 0.35f + project.BonusMarketFit + rng.Next(-5, 7), 25f, 99f);
            float testingScore = (float)Math.Round((durability + reliability + performance + safety) / 4f, 1);
            float custSat = (float)Math.Round((design * 0.35f + performance * 0.35f + marketFit * 0.30f), 1);

            project.Issues.Clear();
            void TryAddIssue(string key, string area, float metric, float threshold)
            {
                if (metric < threshold)
                {
                    project.Issues.Add(new ProjectIssue
                    {
                        IssueId = IdGenerator.NextId(save, "iss"),
                        IssueKey = key,
                        ImpactArea = area,
                        Severity = (int)Math.Ceiling(threshold - metric),
                        FixCost = (float)Math.Round(tierCfg.ImprovementBaseCost * costMultiplier, 2),
                        Resolved = false
                    });
                }
            }

            TryAddIssue("ardl.issue.low_durability", "durability", durability, 68f);
            TryAddIssue("ardl.issue.poor_design", "design", design, 65f);
            TryAddIssue("ardl.issue.low_market_fit", "marketFit", marketFit, 65f);
            TryAddIssue("ardl.issue.high_cost", "feasibility", lastProto.ManufacturingFeasibility, 60f);

            var uniBuffs = UniversityService.ComputeBuffs(save, _config);
            float overallQuality = RDFormulas.Clamp(
                RDFormulas.CalculateOverallQuality(cat, design, lastProto.PrototypeScore, testingScore, reliability, marketFit) + project.BonusQuality + uniBuffs.QualityBonus,
                0f, 100f);

            project.Testing = new TestingMetrics
            {
                HasTested = true,
                Durability = (float)Math.Round(durability, 1),
                Reliability = (float)Math.Round(reliability, 1),
                Performance = (float)Math.Round(performance, 1),
                Design = (float)Math.Round(design, 1),
                Safety = (float)Math.Round(safety, 1),
                CustomerSatisfaction = custSat,
                ProductionFeasibility = lastProto.ManufacturingFeasibility,
                TestingScore = testingScore,
                MarketFit = (float)Math.Round(marketFit, 1),
                OverallQuality = overallQuality,
                CompliancePassed = !cat.RequiresSafetyCompliance || safety >= 55f
            };

            var approval = RDFormulas.EvaluateApproval(project, cat, _config.Balance);
            project.Stage = approval.Passed ? ResearchStage.ReadyForLaunch : ResearchStage.FinalApproval;
            return ActionResult.Ok(approval.Passed ? "ardl.msg.testing_ready_launch" : "ardl.msg.testing_needs_improvement", project.Testing);
        }

        private ActionResult FinalizeResolveIssue(ResearchProjectData project, string issueId)
        {
            var issue = project.Issues.FirstOrDefault(i => i.IssueId == issueId && !i.Resolved);
            if (issue == null)
                return ActionResult.Fail("ardl.err.issue_not_found");

            issue.Resolved = true;
            var t = project.Testing;
            switch (issue.ImpactArea)
            {
                case "durability":
                    t.Durability = RDFormulas.Clamp(t.Durability + 12f, 0f, 100f);
                    t.Reliability = RDFormulas.Clamp(t.Reliability + 6f, 0f, 100f);
                    break;
                case "design":
                    t.Design = RDFormulas.Clamp(t.Design + 12f, 0f, 100f);
                    break;
                case "marketFit":
                    t.MarketFit = RDFormulas.Clamp(t.MarketFit + 12f, 0f, 100f);
                    break;
                case "feasibility":
                    t.ProductionFeasibility = RDFormulas.Clamp(t.ProductionFeasibility + 14f, 0f, 100f);
                    break;
            }

            t.TestingScore = (float)Math.Round((t.Durability + t.Reliability + t.Performance + t.Safety) / 4f, 1);
            var cat = _config.GetCategory(project.Concept.CategoryId);
            var lastProto = project.Prototypes.LastOrDefault(p => p.Succeeded);
            float protoScore = lastProto?.PrototypeScore ?? 60f;
            t.OverallQuality = RDFormulas.Clamp(
                RDFormulas.CalculateOverallQuality(cat, t.Design, protoScore, t.TestingScore, t.Reliability, t.MarketFit) + project.BonusQuality,
                0f, 100f);
            t.CompliancePassed = !cat.RequiresSafetyCompliance || t.Safety >= 55f;

            var approval = RDFormulas.EvaluateApproval(project, cat, _config.Balance);
            if (approval.Passed)
                project.Stage = ResearchStage.ReadyForLaunch;

            return ActionResult.Ok("ardl.msg.issue_resolved");
        }

        public ActionResult CancelProject(RDLabSaveData save, ResearchProjectData project)
        {
            if (project.Stage == ResearchStage.Completed || project.Stage == ResearchStage.Cancelled)
                return ActionResult.Fail("ardl.err.project_already_closed");

            project.Stage = ResearchStage.Cancelled;
            save.PendingDecisions.RemoveAll(d => d.ProjectId == project.ProjectId);
            save.ActiveMachineProcesses.RemoveAll(m => m.ProjectId == project.ProjectId);
            ReleaseAssignedStaff(save, project);
            return ActionResult.Ok("ardl.msg.project_cancelled");
        }

        /// <summary>
        /// Autonomous R&D team execution: staff automatically advance Prototype, Testing, and Defect fixes
        /// day by day, pausing only when an occasional CEO Decision Event or Final Launch Approval occurs.
        /// </summary>
        public int ProcessAutonomousDailySteps(
            RDLabSaveData save,
            LaboratoryData lab,
            int currentGameDay,
            float costMultiplier = 1.0f,
            float failureRateMultiplier = 1.0f,
            bool requireEquipment = true,
            bool requireMaterials = true)
        {
            int newEventsCreated = 0;
            var activeProjects = GetActiveProjects(save, lab.LabId);

            foreach (var project in activeProjects)
            {
                if (!project.AutoManaged)
                    continue;

                // If there is already an unresolved CEO decision OR an active machine process running, wait!
                bool hasPending = save.PendingDecisions.Any(d => !d.Resolved && d.ProjectId == project.ProjectId);
                if (hasPending || HasActiveMachineProcess(save, project.ProjectId))
                    continue;

                // 1. Auto-queue Prototype on 3D Printer / Prototype Line when RP >= 30% and no valid prototype yet
                bool hasValidProto = project.Prototypes.Any(p => p.Succeeded);
                if (project.Stage == ResearchStage.Prototype && !hasValidProto)
                {
                    QueuePrototypeProcess(save, lab, project, project.PreferredPrototypeMode, currentGameDay, 8, costMultiplier, requireEquipment, requireMaterials);
                    continue;
                }

                // 2. Occasional mid-project CEO Decision Event (~45% chance once RP crosses 55%)
                if (!project.MidEventTriggered && project.RequiredRP > 0f && project.ProgressRP >= project.RequiredRP * 0.55f && project.ProgressRP < project.RequiredRP)
                {
                    project.MidEventTriggered = true;
                    var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, project.ProjectId, "mid_event");
                    if (rng.NextDouble() < 0.45)
                    {
                        var ev = CreateMidProjectDecisionEvent(save, lab, project, currentGameDay, costMultiplier, rng.Next(3));
                        save.PendingDecisions.Insert(0, ev);
                        newEventsCreated++;
                        continue;
                    }
                }

                // 3. Auto-queue Testing on Quality Scanner / Material Analyzer when RP == 100% and valid prototype exists
                if (project.ProgressRP >= project.RequiredRP && hasValidProto && !project.Testing.HasTested)
                {
                    QueueTestingProcess(save, lab, project, currentGameDay, 9, costMultiplier, requireMaterials);
                    continue;
                }

                // 4. Auto-queue Defect Fix on Material Analyzer / Quality Scanner if testing found issues
                if (project.Testing.HasTested && project.Stage == ResearchStage.FinalApproval)
                {
                    var unresolved = project.Issues.Where(i => !i.Resolved).ToList();
                    if (unresolved.Count > 0)
                    {
                        var firstIssue = unresolved[0];
                        var fixRes = QueueImprovementProcess(save, lab, project, firstIssue.IssueId, currentGameDay, 10, requireMaterials);
                        if (!fixRes.Success && fixRes.MessageKey != "ardl.err.insufficient_materials")
                        {
                            var ev = CreateDefectDecisionEvent(save, lab, project, firstIssue, currentGameDay);
                            save.PendingDecisions.Insert(0, ev);
                            newEventsCreated++;
                        }
                        continue;
                    }
                }

                // 5. ReadyForLaunch -> create CEO Final Launch Approval decision so player chooses Launch Now vs Polish
                if (project.Stage == ResearchStage.ReadyForLaunch)
                {
                    bool alreadyHasLaunch = save.PendingDecisions.Any(d => d.ProjectId == project.ProjectId && d.EventType == DecisionEventType.LaunchApproval);
                    if (!alreadyHasLaunch)
                    {
                        var ev = CreateLaunchApprovalEvent(save, lab, project, currentGameDay, costMultiplier);
                        save.PendingDecisions.Insert(0, ev);
                        newEventsCreated++;
                    }
                }
            }

            return newEventsCreated;
        }

        public ActionResult ResolveDecision(RDLabSaveData save, string eventId, string choiceId, int currentGameDay)
        {
            var ev = save.PendingDecisions.FirstOrDefault(d => d.EventId == eventId && !d.Resolved);
            if (ev == null)
                return ActionResult.Fail("ardl.err.decision_not_found");

            var choice = ev.Choices.FirstOrDefault(c => c.ChoiceId == choiceId);
            if (choice == null)
                return ActionResult.Fail("ardl.err.decision_not_found");

            var project = save.Projects.FirstOrDefault(p => p.ProjectId == ev.ProjectId);
            if (project == null)
            {
                ev.Resolved = true;
                return ActionResult.Ok();
            }

            if (choice.Cost > 0f)
            {
                if (!_economy.TrySpendMoney(choice.Cost, "ardl_decision", currentGameDay))
                    return ActionResult.Fail("ardl.err.insufficient_funds");

                project.CostSpent += choice.Cost;
                RDLabManager.RecordFinance(save, FinanceTransactionType.ImprovementCost, choice.Cost, currentGameDay, project.ProjectId, ev.TitleKey);
            }

            if (Math.Abs(choice.QualityDelta) > 0.01f)
            {
                project.BonusQuality += choice.QualityDelta;
                if (project.Testing.HasTested)
                    project.Testing.OverallQuality = RDFormulas.Clamp(project.Testing.OverallQuality + choice.QualityDelta, 0f, 100f);
            }

            if (Math.Abs(choice.MarketFitDelta) > 0.01f)
            {
                project.BonusMarketFit += choice.MarketFitDelta;
                if (project.Testing.HasTested)
                    project.Testing.MarketFit = RDFormulas.Clamp(project.Testing.MarketFit + choice.MarketFitDelta, 0f, 100f);
            }

            if (Math.Abs(choice.ProductionCostDeltaPct) > 0.001f)
            {
                project.Concept.TargetProductionCost = (float)Math.Max(1.0, Math.Round(project.Concept.TargetProductionCost * (1f + choice.ProductionCostDeltaPct), 2));
            }

            ev.Resolved = true;

            if (choice.LaunchImmediately)
            {
                var launchRes = LaunchProduct(save, project, currentGameDay);
                return launchRes;
            }

            return ActionResult.Ok("ardl.msg.decision_resolved");
        }

        private static float GetDecisionTierMultiplier(int productTier)
        {
            return productTier switch
            {
                1 => 20f,
                2 => 25f,
                3 => 32f,
                4 => 40f,
                >= 5 => 50f,
                _ => 20f
            };
        }

        private static ResearchDecisionEvent CreateMidProjectDecisionEvent(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearchProjectData project,
            int day,
            float costMult,
            int variant)
        {
            float tierMult = GetDecisionTierMultiplier(project.Concept.ProductTier);
            if (variant == 0)
            {
                float invest = (float)Math.Round(3500f * tierMult * costMult, 0);
                return new ResearchDecisionEvent
                {
                    EventId = IdGenerator.NextId(save, "dec"),
                    ProjectId = project.ProjectId,
                    LabId = lab.LabId,
                    ProductName = project.Concept.ProductName,
                    GameDay = day,
                    EventType = DecisionEventType.Breakthrough,
                    TitleKey = "ardl.dec.breakthrough.title",
                    DescriptionKey = "ardl.dec.breakthrough.desc",
                    Choices = new List<DecisionChoice>
                    {
                        new() { ChoiceId = "invest", LabelKey = "ardl.dec.breakthrough.invest", Cost = invest, QualityDelta = 12f, MarketFitDelta = 8f },
                        new() { ChoiceId = "keep", LabelKey = "ardl.dec.breakthrough.keep", Cost = 0f }
                    }
                };
            }

            if (variant == 1)
            {
                return new ResearchDecisionEvent
                {
                    EventId = IdGenerator.NextId(save, "dec"),
                    ProjectId = project.ProjectId,
                    LabId = lab.LabId,
                    ProductName = project.Concept.ProductName,
                    GameDay = day,
                    EventType = DecisionEventType.CostVsQuality,
                    TitleKey = "ardl.dec.cost_vs_quality.title",
                    DescriptionKey = "ardl.dec.cost_vs_quality.desc",
                    Choices = new List<DecisionChoice>
                    {
                        new() { ChoiceId = "cut_cost", LabelKey = "ardl.dec.cost_vs_quality.cut", Cost = 0f, QualityDelta = -5f, ProductionCostDeltaPct = -0.15f },
                        new() { ChoiceId = "premium", LabelKey = "ardl.dec.cost_vs_quality.premium", Cost = (float)Math.Round(2000f * tierMult * costMult, 0), QualityDelta = 8f, ProductionCostDeltaPct = 0.08f }
                    }
                };
            }

            float pivotCost = (float)Math.Round(2200f * tierMult * costMult, 0);
            return new ResearchDecisionEvent
            {
                EventId = IdGenerator.NextId(save, "dec"),
                ProjectId = project.ProjectId,
                LabId = lab.LabId,
                ProductName = project.Concept.ProductName,
                GameDay = day,
                EventType = DecisionEventType.MarketPivot,
                TitleKey = "ardl.dec.pivot.title",
                DescriptionKey = "ardl.dec.pivot.desc",
                Choices = new List<DecisionChoice>
                {
                    new() { ChoiceId = "pivot", LabelKey = "ardl.dec.pivot.adopt", Cost = pivotCost, MarketFitDelta = 14f },
                    new() { ChoiceId = "stay", LabelKey = "ardl.dec.pivot.stay", Cost = 0f }
                }
            };
        }

        private static ResearchDecisionEvent CreateDefectDecisionEvent(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearchProjectData project,
            ProjectIssue issue,
            int day)
        {
            return new ResearchDecisionEvent
            {
                EventId = IdGenerator.NextId(save, "dec"),
                ProjectId = project.ProjectId,
                LabId = lab.LabId,
                ProductName = project.Concept.ProductName,
                GameDay = day,
                EventType = DecisionEventType.DefectMitigation,
                TitleKey = "ardl.dec.defect.title",
                DescriptionKey = "ardl.dec.defect.desc",
                Choices = new List<DecisionChoice>
                {
                    new() { ChoiceId = "fix", LabelKey = "ardl.dec.defect.fix", Cost = issue.FixCost, QualityDelta = 10f },
                    new() { ChoiceId = "skip", LabelKey = "ardl.dec.defect.skip", Cost = 0f, QualityDelta = -6f }
                }
            };
        }

        private static ResearchDecisionEvent CreateLaunchApprovalEvent(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearchProjectData project,
            int day,
            float costMult)
        {
            float tierMult = GetDecisionTierMultiplier(project.Concept.ProductTier);
            float polishCost = (float)Math.Round(2500f * tierMult * costMult, 0);
            return new ResearchDecisionEvent
            {
                EventId = IdGenerator.NextId(save, "dec"),
                ProjectId = project.ProjectId,
                LabId = lab.LabId,
                ProductName = project.Concept.ProductName,
                GameDay = day,
                EventType = DecisionEventType.LaunchApproval,
                TitleKey = "ardl.dec.launch.title",
                DescriptionKey = "ardl.dec.launch.desc",
                Choices = new List<DecisionChoice>
                {
                    new() { ChoiceId = "launch_now", LabelKey = "ardl.dec.launch.now", Cost = 0f, LaunchImmediately = true },
                    new() { ChoiceId = "polish_launch", LabelKey = "ardl.dec.launch.polish", Cost = polishCost, QualityDelta = 8f, MarketFitDelta = 5f, LaunchImmediately = true }
                }
            };
        }

        private static void ReleaseAssignedStaff(RDLabSaveData save, ResearchProjectData project)
        {
            foreach (var staffId in project.AssignedStaffIds)
            {
                var staff = save.Researchers.FirstOrDefault(r => r.ResearcherId == staffId);
                if (staff != null && staff.AssignedProjectId == project.ProjectId)
                    staff.AssignedProjectId = null;
            }
            project.AssignedStaffIds.Clear();
        }
    }
}
