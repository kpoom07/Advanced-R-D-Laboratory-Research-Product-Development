#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    [Serializable]
    public sealed class ProductDefinition
    {
        [JsonProperty("productId")] public string ProductId { get; set; } = string.Empty;
        [JsonProperty("productName")] public string ProductName { get; set; } = string.Empty;
        [JsonProperty("categoryId")] public string CategoryId { get; set; } = string.Empty;
        [JsonProperty("productTier")] public int ProductTier { get; set; } = 1;
        [JsonProperty("targetSegment")] public CustomerSegment TargetSegment { get; set; }
        [JsonProperty("mainFeatures")] public List<string> MainFeatures { get; set; } = new();
        [JsonProperty("quality")] public float Quality { get; set; }
        [JsonProperty("designScore")] public float DesignScore { get; set; }
        [JsonProperty("durabilityScore")] public float DurabilityScore { get; set; }
        [JsonProperty("reliabilityScore")] public float ReliabilityScore { get; set; }
        [JsonProperty("performanceScore")] public float PerformanceScore { get; set; }
        [JsonProperty("marketFit")] public float MarketFit { get; set; }
        [JsonProperty("productionCost")] public float ProductionCost { get; set; }
        [JsonProperty("recommendedRetailPrice")] public float RecommendedRetailPrice { get; set; }
        [JsonProperty("researchCost")] public float ResearchCost { get; set; }
        [JsonProperty("launchDay")] public int LaunchDay { get; set; }
        [JsonProperty("integrationMode")] public ProductIntegrationMode IntegrationMode { get; set; } = ProductIntegrationMode.VirtualProduct;
        [JsonProperty("launchStatus")] public ProductLaunchStatus LaunchStatus { get; set; } = ProductLaunchStatus.AwaitingMarketIntegration;
        [JsonProperty("version")] public int Version { get; set; } = 1;
        [JsonProperty("parentProductId")] public string? ParentProductId { get; set; }
        [JsonProperty("gameProductReference")] public string? GameProductReference { get; set; }
        [JsonProperty("factoryRecipeId")] public string? FactoryRecipeId { get; set; }
        [JsonProperty("factoryWorkstationType")] public string? FactoryWorkstationType { get; set; }
    }
}
