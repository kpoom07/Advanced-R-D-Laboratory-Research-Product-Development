#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Models;

namespace AdvancedRDLab.Services
{
    public sealed class FeasibilityReport
    {
        public float FeasibilityScore { get; set; }
        public float EstimatedRisk { get; set; }
        public List<string> WarningKeys { get; set; } = new();
    }

    public sealed class ApprovalCheckResult
    {
        public bool Passed { get; set; }
        public List<string> FailedReasonKeys { get; set; } = new();
    }

    public static class RDFormulas
    {
        public static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        /// <summary>
        /// DailyResearchPoints = BaseRP * StaffEfficiency * EquipmentEfficiency * LabTierEfficiency * SpeedMultiplier
        /// Returns 0 if lab is not operational or no researchers are assigned to the project.
        /// </summary>
        public static float CalculateDailyResearchPoints(
            LaboratoryData lab,
            IReadOnlyList<ResearcherData> assignedStaff,
            RDConfigDatabase config,
            float researchSpeedMultiplier = 1.0f)
        {
            if (lab.Status != LabStatus.Operational || assignedStaff.Count == 0)
                return 0f;

            var labTier = config.GetLabTier(lab.Tier);

            // Staff efficiency: diminishing returns + hard cap so huge staff counts cannot break balance.
            float staffRaw = 0f;
            bool hasDirector = false;
            for (int i = 0; i < assignedStaff.Count; i++)
            {
                var r = assignedStaff[i];
                float primarySkill = r.Skills.GetPrimarySkill(r.Role) / 100f;
                float researchSkill = r.Skills.Research / 100f;
                float contribution = 0.45f + (primarySkill * 0.45f) + (researchSkill * 0.25f);
                // Diminishing weight per additional researcher on the same project
                float diminishing = 1f / (1f + i * 0.25f);
                staffRaw += contribution * diminishing;
                if (r.Role == ResearcherRole.ResearchDirector)
                    hasDirector = true;
            }

            if (hasDirector)
                staffRaw *= 1.15f;

            float staffEfficiency = Clamp(staffRaw, 0.35f, config.Balance.MaxStaffEfficiencyMultiplier);

            // Equipment efficiency: sum speed bonuses + hard cap.
            float equipBonus = 0f;
            foreach (var eqId in lab.GetEffectiveEquipmentIds())
            {
                var eq = config.GetEquipment(eqId);
                if (eq != null)
                    equipBonus += eq.ResearchSpeedBonus;
            }
            float equipEfficiency = Clamp(1f + equipBonus, 1f, config.Balance.MaxEquipmentEfficiencyMultiplier);

            float speedMult = Clamp(researchSpeedMultiplier, 0.25f, 5.0f);
            float rp = config.Balance.BaseDailyRP * staffEfficiency * equipEfficiency * labTier.EfficiencyMultiplier * speedMult;
            return (float)Math.Round(rp, 2);
        }

        public static FeasibilityReport CalculateFeasibility(
            LaboratoryData lab,
            ProductConceptData concept,
            float projectBudget,
            IReadOnlyList<ResearcherData> labStaff,
            RDConfigDatabase config,
            MarketResearchReport? latestMarketReport)
        {
            var report = new FeasibilityReport();
            var tierCfg = config.GetProductTier(concept.ProductTier);
            var catCfg = config.GetCategory(concept.CategoryId);

            float score = 78f;
            float risk = tierCfg.BaseFailureRisk;

            if (lab.Tier < tierCfg.RequiredLabTier)
            {
                score -= 30f;
                risk += 0.25f;
                report.WarningKeys.Add("ardl.warn.lab_tier_low");
            }

            if (projectBudget < tierCfg.BaseProjectBudget * 0.75f)
            {
                score -= 20f;
                risk += 0.18f;
                report.WarningKeys.Add("ardl.warn.budget_low");
            }

            if (labStaff.Count == 0)
            {
                score -= 25f;
                risk += 0.20f;
                report.WarningKeys.Add("ardl.warn.no_staff");
            }
            else
            {
                float avgSkill = (float)labStaff.Average(s => s.Skills.GetPrimarySkill(s.Role));
                score += (avgSkill - 50f) * 0.25f;
                risk -= (avgSkill - 50f) * 0.002f;
            }

            var effectiveEq = lab.GetEffectiveEquipmentIds();
            bool hasWorkbench = effectiveEq.Any(id =>
            {
                var eq = config.GetEquipment(id);
                return eq != null && eq.UnlocksPrototype;
            });

            if (!hasWorkbench)
            {
                score -= 15f;
                risk += 0.12f;
                report.WarningKeys.Add("ardl.warn.missing_workbench");
            }

            float expectedMax = latestMarketReport != null
                ? latestMarketReport.ExpectedMaxPrice
                : catCfg.BaseRetailPrice * tierCfg.PriceMultiplier * 1.25f;

            if (concept.EstimatedSellingPrice > expectedMax * 1.15f)
            {
                score -= 14f;
                risk += 0.10f;
                report.WarningKeys.Add("ardl.warn.price_above_market");
            }

            // Analyst-backed Market Research boosts project Feasibility and lowers Risk
            if (latestMarketReport != null && latestMarketReport.UsedMarketAnalyst && latestMarketReport.Confidence >= 65)
            {
                float analystFactor = Clamp((latestMarketReport.Confidence - 60f) / 38f, 0.25f, 1f);
                score += 4f + (6f * analystFactor);
                risk -= 0.02f + (0.04f * analystFactor);
            }

            // Equipment risk reduction
            float riskReduction = 0f;
            foreach (var eqId in effectiveEq)
            {
                var eq = config.GetEquipment(eqId);
                if (eq != null)
                    riskReduction += eq.RiskReductionBonus;
            }
            risk -= riskReduction * 0.5f;

            report.FeasibilityScore = (float)Math.Round(Clamp(score, 10f, 100f), 1);
            report.EstimatedRisk = (float)Math.Round(Clamp(risk, 0.03f, 0.85f), 3);
            return report;
        }

        public static float CalculateOverallQuality(
            ResearchCategoryConfig category,
            float designScore,
            float prototypeScore,
            float testingScore,
            float reliabilityScore,
            float marketFit)
        {
            float weightSum = category.DesignWeight + category.PrototypeWeight + category.TestingWeight
                            + category.ReliabilityWeight + category.MarketFitWeight;
            if (weightSum <= 0.001f)
                weightSum = 1f;

            float raw =
                (designScore * category.DesignWeight
                + prototypeScore * category.PrototypeWeight
                + testingScore * category.TestingWeight
                + reliabilityScore * category.ReliabilityWeight
                + marketFit * category.MarketFitWeight) / weightSum;

            return (float)Math.Round(Clamp(raw, 0f, 100f), 1);
        }

        public static ApprovalCheckResult EvaluateApproval(
            ResearchProjectData project,
            ResearchCategoryConfig category,
            BalanceConfig balance)
        {
            var result = new ApprovalCheckResult { Passed = true };
            var t = project.Testing;

            if (!t.HasTested)
            {
                result.Passed = false;
                result.FailedReasonKeys.Add("ardl.approval.fail.not_tested");
                return result;
            }

            if (t.OverallQuality < balance.MinApprovalOverallQuality)
            {
                result.Passed = false;
                result.FailedReasonKeys.Add("ardl.approval.fail.low_quality");
            }

            if (t.TestingScore < balance.MinApprovalTestingScore)
            {
                result.Passed = false;
                result.FailedReasonKeys.Add("ardl.approval.fail.low_testing");
            }

            if (t.ProductionFeasibility < balance.MinApprovalFeasibility)
            {
                result.Passed = false;
                result.FailedReasonKeys.Add("ardl.approval.fail.low_feasibility");
            }

            if (category.RequiresSafetyCompliance && !t.CompliancePassed)
            {
                result.Passed = false;
                result.FailedReasonKeys.Add("ardl.approval.fail.compliance");
            }

            return result;
        }
    }
}
