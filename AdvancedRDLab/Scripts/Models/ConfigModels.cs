#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    [Serializable]
    public sealed class ResearchCategoryConfig
    {
        [JsonProperty("categoryId")] public string CategoryId { get; set; } = string.Empty;
        [JsonProperty("nameKey")] public string NameKey { get; set; } = string.Empty;
        [JsonProperty("baseProductionCost")] public float BaseProductionCost { get; set; } = 20f;
        [JsonProperty("baseRetailPrice")] public float BaseRetailPrice { get; set; } = 60f;
        [JsonProperty("requiresSafetyCompliance")] public bool RequiresSafetyCompliance { get; set; }
        [JsonProperty("designWeight")] public float DesignWeight { get; set; } = 0.20f;
        [JsonProperty("prototypeWeight")] public float PrototypeWeight { get; set; } = 0.25f;
        [JsonProperty("testingWeight")] public float TestingWeight { get; set; } = 0.25f;
        [JsonProperty("reliabilityWeight")] public float ReliabilityWeight { get; set; } = 0.15f;
        [JsonProperty("marketFitWeight")] public float MarketFitWeight { get; set; } = 0.15f;
        [JsonProperty("suggestedFeatures")] public List<string> SuggestedFeatures { get; set; } = new();
    }

    [Serializable]
    public sealed class FurnitureConfig
    {
        [JsonProperty("furnitureId")] public string FurnitureId { get; set; } = string.Empty;
        [JsonProperty("nameKey")] public string NameKey { get; set; } = string.Empty;
        [JsonProperty("descKey")] public string DescKey { get; set; } = string.Empty;
        [JsonProperty("templateKind")] public string TemplateKind { get; set; } = "desk";
        [JsonProperty("cost")] public float Cost { get; set; } = 1000f;
        [JsonProperty("grantsEquipmentId")] public string GrantsEquipmentId { get; set; } = string.Empty;
    }

    [Serializable]
    public sealed class EquipmentConfig
    {
        [JsonProperty("equipmentId")] public string EquipmentId { get; set; } = string.Empty;
        [JsonProperty("nameKey")] public string NameKey { get; set; } = string.Empty;
        [JsonProperty("descKey")] public string DescKey { get; set; } = string.Empty;
        [JsonProperty("requiredLabTier")] public int RequiredLabTier { get; set; } = 1;
        [JsonProperty("cost")] public float Cost { get; set; } = 5000f;
        [JsonProperty("researchSpeedBonus")] public float ResearchSpeedBonus { get; set; }
        [JsonProperty("testingQualityBonus")] public float TestingQualityBonus { get; set; }
        [JsonProperty("riskReductionBonus")] public float RiskReductionBonus { get; set; }
        [JsonProperty("prototypeCostReduction")] public float PrototypeCostReduction { get; set; }
        [JsonProperty("unlocksPrototype")] public bool UnlocksPrototype { get; set; }
    }

    [Serializable]
    public sealed class ProductTierConfig
    {
        [JsonProperty("tier")] public int Tier { get; set; } = 1;
        [JsonProperty("nameKey")] public string NameKey { get; set; } = string.Empty;
        [JsonProperty("requiredLabTier")] public int RequiredLabTier { get; set; } = 1;
        [JsonProperty("requiredRP")] public float RequiredRP { get; set; } = 100f;
        [JsonProperty("baseProjectBudget")] public float BaseProjectBudget { get; set; } = 160000f;
        [JsonProperty("prototypeBaseCost")] public float PrototypeBaseCost { get; set; } = 50000f;
        [JsonProperty("testingBaseCost")] public float TestingBaseCost { get; set; } = 30000f;
        [JsonProperty("improvementBaseCost")] public float ImprovementBaseCost { get; set; } = 24000f;
        [JsonProperty("baseFailureRisk")] public float BaseFailureRisk { get; set; } = 0.18f;
        [JsonProperty("priceMultiplier")] public float PriceMultiplier { get; set; } = 1.0f;
    }

    [Serializable]
    public sealed class LabTierConfig
    {
        [JsonProperty("tier")] public int Tier { get; set; } = 1;
        [JsonProperty("nameKey")] public string NameKey { get; set; } = string.Empty;
        [JsonProperty("setupCost")] public float SetupCost { get; set; } = 25000f;
        [JsonProperty("dailyUpkeep")] public float DailyUpkeep { get; set; } = 250f;
        [JsonProperty("researchSlots")] public int ResearchSlots { get; set; } = 1;
        [JsonProperty("researcherCapacity")] public int ResearcherCapacity { get; set; } = 3;
        [JsonProperty("efficiencyMultiplier")] public float EfficiencyMultiplier { get; set; } = 1.0f;
        [JsonProperty("maxProductTier")] public int MaxProductTier { get; set; } = 1;
    }

    [Serializable]
    public sealed class BalanceConfig
    {
        [JsonProperty("baseDailyRP")] public float BaseDailyRP { get; set; } = 18f;
        [JsonProperty("maxStaffEfficiencyMultiplier")] public float MaxStaffEfficiencyMultiplier { get; set; } = 2.5f;
        [JsonProperty("maxEquipmentEfficiencyMultiplier")] public float MaxEquipmentEfficiencyMultiplier { get; set; } = 2.2f;
        [JsonProperty("marketResearchBaseCost")] public float MarketResearchBaseCost { get; set; } = 50000f;
        [JsonProperty("minApprovalOverallQuality")] public float MinApprovalOverallQuality { get; set; } = 60f;
        [JsonProperty("minApprovalTestingScore")] public float MinApprovalTestingScore { get; set; } = 55f;
        [JsonProperty("minApprovalFeasibility")] public float MinApprovalFeasibility { get; set; } = 50f;
        [JsonProperty("staffHiringFeeMultiplier")] public float StaffHiringFeeMultiplier { get; set; } = 3f;
        [JsonProperty("labTiers")] public List<LabTierConfig> LabTiers { get; set; } = new();
    }

    [Serializable]
    public sealed class ResearchMaterialConfig
    {
        [JsonProperty("materialId")] public string MaterialId { get; set; } = string.Empty;
        [JsonProperty("alternativeMaterialIds")] public List<string> AlternativeMaterialIds { get; set; } = new();
        [JsonProperty("categoryId")] public string CategoryId { get; set; } = string.Empty;
        [JsonProperty("nameKey")] public string NameKey { get; set; } = string.Empty;
        [JsonProperty("unitCost")] public float UnitCost { get; set; }

        public IEnumerable<string> GetAllAcceptedItemNames()
        {
            if (!string.IsNullOrWhiteSpace(MaterialId))
                yield return MaterialId;

            if (AlternativeMaterialIds != null)
            {
                foreach (var alt in AlternativeMaterialIds)
                {
                    if (!string.IsNullOrWhiteSpace(alt))
                        yield return alt;
                }
            }
        }
    }
}
