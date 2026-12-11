#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    public enum CompetitorArchetype
    {
        BudgetInnovator = 0,
        PremiumBrand = 1,
        FastFollower = 2,
        NicheSpecialist = 3,
        MassMarketLeader = 4,
        ExperimentalInnovator = 5
    }

    [Serializable]
    public sealed class CompetitorCompanyData
    {
        [JsonProperty("competitorId")] public string CompetitorId { get; set; } = string.Empty;
        [JsonProperty("displayName")] public string DisplayName { get; set; } = string.Empty;
        [JsonProperty("archetype")] public CompetitorArchetype Archetype { get; set; }
        [JsonProperty("cashReserve")] public float CashReserve { get; set; } = 120000f;
        [JsonProperty("dailyRDBudget")] public float DailyRDBudget { get; set; } = 1200f;
        [JsonProperty("riskTolerance")] public float RiskTolerance { get; set; } = 0.5f;
        [JsonProperty("innovationLevel")] public float InnovationLevel { get; set; } = 1.0f;
        [JsonProperty("researchSpeed")] public float ResearchSpeed { get; set; } = 1.0f;
        [JsonProperty("qualityTarget")] public int QualityTarget { get; set; } = 72;
        [JsonProperty("targetSegments")] public List<CustomerSegment> TargetSegments { get; set; } = new();
        [JsonProperty("preferredCategories")] public List<string> PreferredCategories { get; set; } = new();
        [JsonProperty("brandStrength")] public float BrandStrength { get; set; } = 50f;
        [JsonProperty("marketShareByCategory")] public Dictionary<string, float> MarketShareByCategory { get; set; } = new();
        [JsonProperty("hasRDLab")] public bool HasRDLab { get; set; }
        [JsonProperty("rdLabTier")] public int RDLabTier { get; set; } = 1;
        [JsonProperty("rdStaffCount")] public int RDStaffCount { get; set; } = 2;
        [JsonProperty("rdEquipmentLevel")] public int RDEquipmentLevel { get; set; } = 1;
        [JsonProperty("activeProjectIds")] public List<string> ActiveProjectIds { get; set; } = new();
        [JsonProperty("launchedProductIds")] public List<string> LaunchedProductIds { get; set; } = new();
        [JsonProperty("lastDecisionGameDay")] public int LastDecisionGameDay { get; set; }
        [JsonProperty("mapAddressKey")] public string MapAddressKey { get; set; } = string.Empty;
        [JsonProperty("mapNeighborhood")] public string MapNeighborhood { get; set; } = string.Empty;
        [JsonProperty("nativeRivalId")] public string NativeRivalId { get; set; } = string.Empty;
    }

    [Serializable]
    public sealed class CompetitorProjectData
    {
        [JsonProperty("projectId")] public string ProjectId { get; set; } = string.Empty;
        [JsonProperty("competitorId")] public string CompetitorId { get; set; } = string.Empty;
        [JsonProperty("productName")] public string ProductName { get; set; } = string.Empty;
        [JsonProperty("categoryId")] public string CategoryId { get; set; } = "electronics";
        [JsonProperty("productTier")] public int ProductTier { get; set; } = 1;
        [JsonProperty("targetSegment")] public CustomerSegment TargetSegment { get; set; } = CustomerSegment.Mainstream;
        [JsonProperty("progressRP")] public float ProgressRP { get; set; }
        [JsonProperty("requiredRP")] public float RequiredRP { get; set; } = 100f;
        [JsonProperty("budget")] public float Budget { get; set; } = 10000f;
        [JsonProperty("costSpent")] public float CostSpent { get; set; }
        [JsonProperty("startedAtGameDay")] public int StartedAtGameDay { get; set; }
        [JsonProperty("isActive")] public bool IsActive { get; set; } = true;
        [JsonProperty("version")] public int Version { get; set; } = 1;
        [JsonProperty("parentProductId")] public string? ParentProductId { get; set; }
    }

    [Serializable]
    public sealed class CompetitorProductData
    {
        [JsonProperty("productId")] public string ProductId { get; set; } = string.Empty;
        [JsonProperty("competitorId")] public string CompetitorId { get; set; } = string.Empty;
        [JsonProperty("competitorName")] public string CompetitorName { get; set; } = string.Empty;
        [JsonProperty("productName")] public string ProductName { get; set; } = string.Empty;
        [JsonProperty("categoryId")] public string CategoryId { get; set; } = "electronics";
        [JsonProperty("productTier")] public int ProductTier { get; set; } = 1;
        [JsonProperty("targetSegment")] public CustomerSegment TargetSegment { get; set; } = CustomerSegment.Mainstream;
        [JsonProperty("quality")] public float Quality { get; set; } = 70f;
        [JsonProperty("retailPrice")] public float RetailPrice { get; set; } = 85f;
        [JsonProperty("launchDay")] public int LaunchDay { get; set; }
        [JsonProperty("version")] public int Version { get; set; } = 1;
        [JsonProperty("marketShareImpact")] public float MarketShareImpact { get; set; } = 8f;
    }

    [Serializable]
    public sealed class CompetitorNewsItem
    {
        [JsonProperty("newsId")] public string NewsId { get; set; } = string.Empty;
        [JsonProperty("gameDay")] public int GameDay { get; set; }
        [JsonProperty("competitorName")] public string CompetitorName { get; set; } = string.Empty;
        [JsonProperty("headlineKey")] public string HeadlineKey { get; set; } = string.Empty;
        [JsonProperty("productName")] public string ProductName { get; set; } = string.Empty;
        [JsonProperty("categoryId")] public string CategoryId { get; set; } = string.Empty;
        [JsonProperty("quality")] public float Quality { get; set; }
        [JsonProperty("price")] public float Price { get; set; }
    }
}
