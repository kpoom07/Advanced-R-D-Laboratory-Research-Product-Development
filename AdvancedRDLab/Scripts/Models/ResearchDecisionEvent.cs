#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    public enum DecisionEventType
    {
        Breakthrough = 0,
        CostVsQuality = 1,
        MarketPivot = 2,
        DefectMitigation = 3,
        LaunchApproval = 4
    }

    [Serializable]
    public sealed class DecisionChoice
    {
        [JsonProperty("choiceId")] public string ChoiceId { get; set; } = string.Empty;
        [JsonProperty("labelKey")] public string LabelKey { get; set; } = string.Empty;
        [JsonProperty("cost")] public float Cost { get; set; }
        [JsonProperty("qualityDelta")] public float QualityDelta { get; set; }
        [JsonProperty("marketFitDelta")] public float MarketFitDelta { get; set; }
        [JsonProperty("productionCostDeltaPct")] public float ProductionCostDeltaPct { get; set; }
        [JsonProperty("launchImmediately")] public bool LaunchImmediately { get; set; }
    }

    [Serializable]
    public sealed class ResearchDecisionEvent
    {
        [JsonProperty("eventId")] public string EventId { get; set; } = string.Empty;
        [JsonProperty("projectId")] public string ProjectId { get; set; } = string.Empty;
        [JsonProperty("labId")] public string LabId { get; set; } = string.Empty;
        [JsonProperty("productName")] public string ProductName { get; set; } = string.Empty;
        [JsonProperty("gameDay")] public int GameDay { get; set; }
        [JsonProperty("eventType")] public DecisionEventType EventType { get; set; }
        [JsonProperty("titleKey")] public string TitleKey { get; set; } = string.Empty;
        [JsonProperty("descriptionKey")] public string DescriptionKey { get; set; } = string.Empty;
        [JsonProperty("choices")] public List<DecisionChoice> Choices { get; set; } = new();
        [JsonProperty("resolved")] public bool Resolved { get; set; }
    }
}
