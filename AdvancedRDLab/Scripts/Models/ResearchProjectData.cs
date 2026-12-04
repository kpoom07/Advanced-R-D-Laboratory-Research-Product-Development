#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    [Serializable]
    public sealed class MarketResearchReport
    {
        [JsonProperty("reportId")] public string ReportId { get; set; } = string.Empty;
        [JsonProperty("categoryId")] public string CategoryId { get; set; } = string.Empty;
        [JsonProperty("segment")] public CustomerSegment Segment { get; set; }
        [JsonProperty("gameDay")] public int GameDay { get; set; }
        [JsonProperty("estimatedDemand")] public int EstimatedDemand { get; set; }
        [JsonProperty("competition")] public int Competition { get; set; }
        [JsonProperty("expectedMinPrice")] public float ExpectedMinPrice { get; set; }
        [JsonProperty("expectedMaxPrice")] public float ExpectedMaxPrice { get; set; }
        [JsonProperty("marketOpportunity")] public int MarketOpportunity { get; set; }
        [JsonProperty("consumerPreference")] public string ConsumerPreference { get; set; } = string.Empty;
        [JsonProperty("confidence")] public int Confidence { get; set; }
        [JsonProperty("costSpent")] public float CostSpent { get; set; }
        [JsonProperty("usedMarketAnalyst")] public bool UsedMarketAnalyst { get; set; }
        [JsonProperty("analystSkillUsed")] public int AnalystSkillUsed { get; set; }
    }

    [Serializable]
    public sealed class ProductConceptData
    {
        [JsonProperty("productName")] public string ProductName { get; set; } = string.Empty;
        [JsonProperty("categoryId")] public string CategoryId { get; set; } = "electronics";
        [JsonProperty("productTier")] public int ProductTier { get; set; } = 1;
        [JsonProperty("targetSegment")] public CustomerSegment TargetSegment { get; set; } = CustomerSegment.Mainstream;
        [JsonProperty("mainFeatures")] public List<string> MainFeatures { get; set; } = new();
        [JsonProperty("qualityTarget")] public int QualityTarget { get; set; } = 70;
        [JsonProperty("estimatedSellingPrice")] public float EstimatedSellingPrice { get; set; } = 85f;
        [JsonProperty("targetProductionCost")] public float TargetProductionCost { get; set; } = 38f;
    }

    [Serializable]
    public sealed class PrototypeResult
    {
        [JsonProperty("iteration")] public int Iteration { get; set; }
        [JsonProperty("mode")] public PrototypeQualityMode Mode { get; set; }
        [JsonProperty("succeeded")] public bool Succeeded { get; set; }
        [JsonProperty("prototypeScore")] public float PrototypeScore { get; set; }
        [JsonProperty("designScore")] public float DesignScore { get; set; }
        [JsonProperty("manufacturingFeasibility")] public float ManufacturingFeasibility { get; set; }
        [JsonProperty("costSpent")] public float CostSpent { get; set; }
        [JsonProperty("createdAtGameDay")] public int CreatedAtGameDay { get; set; }
    }

    [Serializable]
    public sealed class ProjectIssue
    {
        [JsonProperty("issueId")] public string IssueId { get; set; } = string.Empty;
        [JsonProperty("issueKey")] public string IssueKey { get; set; } = string.Empty;
        [JsonProperty("impactArea")] public string ImpactArea { get; set; } = string.Empty;
        [JsonProperty("severity")] public int Severity { get; set; } = 10;
        [JsonProperty("fixCost")] public float FixCost { get; set; } = 1200f;
        [JsonProperty("resolved")] public bool Resolved { get; set; }
    }

    [Serializable]
    public sealed class TestingMetrics
    {
        [JsonProperty("hasTested")] public bool HasTested { get; set; }
        [JsonProperty("durability")] public float Durability { get; set; }
        [JsonProperty("reliability")] public float Reliability { get; set; }
        [JsonProperty("performance")] public float Performance { get; set; }
        [JsonProperty("design")] public float Design { get; set; }
        [JsonProperty("safety")] public float Safety { get; set; } = 80f;
        [JsonProperty("customerSatisfaction")] public float CustomerSatisfaction { get; set; }
        [JsonProperty("productionFeasibility")] public float ProductionFeasibility { get; set; }
        [JsonProperty("testingScore")] public float TestingScore { get; set; }
        [JsonProperty("marketFit")] public float MarketFit { get; set; }
        [JsonProperty("overallQuality")] public float OverallQuality { get; set; }
        [JsonProperty("compliancePassed")] public bool CompliancePassed { get; set; } = true;
    }

    [Serializable]
    public sealed class ResearchProjectData
    {
        [JsonProperty("projectId")] public string ProjectId { get; set; } = string.Empty;
        [JsonProperty("labId")] public string LabId { get; set; } = string.Empty;
        [JsonProperty("concept")] public ProductConceptData Concept { get; set; } = new();
        [JsonProperty("stage")] public ResearchStage Stage { get; set; } = ResearchStage.Concept;
        [JsonProperty("progressRP")] public float ProgressRP { get; set; }
        [JsonProperty("requiredRP")] public float RequiredRP { get; set; } = 100f;
        [JsonProperty("budget")] public float Budget { get; set; } = 8000f;
        [JsonProperty("costSpent")] public float CostSpent { get; set; }
        [JsonProperty("feasibilityScore")] public float FeasibilityScore { get; set; }
        [JsonProperty("currentRisk")] public float CurrentRisk { get; set; }
        [JsonProperty("assignedStaffIds")] public List<string> AssignedStaffIds { get; set; } = new();
        [JsonProperty("prototypes")] public List<PrototypeResult> Prototypes { get; set; } = new();
        [JsonProperty("issues")] public List<ProjectIssue> Issues { get; set; } = new();
        [JsonProperty("testing")] public TestingMetrics Testing { get; set; } = new();
        [JsonProperty("startedAtGameDay")] public int StartedAtGameDay { get; set; }
        [JsonProperty("completedAtGameDay")] public int CompletedAtGameDay { get; set; }
        [JsonProperty("lastMarketReportId")] public string? LastMarketReportId { get; set; }
        [JsonProperty("producedProductId")] public string? ProducedProductId { get; set; }
        [JsonProperty("autoManaged")] public bool AutoManaged { get; set; } = true;
        [JsonProperty("preferredPrototypeMode")] public PrototypeQualityMode PreferredPrototypeMode { get; set; } = PrototypeQualityMode.Standard;
        [JsonProperty("midEventTriggered")] public bool MidEventTriggered { get; set; }
        [JsonProperty("bonusQuality")] public float BonusQuality { get; set; }
        [JsonProperty("bonusMarketFit")] public float BonusMarketFit { get; set; }
        [JsonProperty("parentProductId")] public string? ParentProductId { get; set; }
        [JsonProperty("targetVersion")] public int TargetVersion { get; set; } = 1;
    }
}
