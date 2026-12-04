#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    [Serializable]
    public sealed class ResearcherSkills
    {
        [JsonProperty("research")] public int Research { get; set; } = 40;
        [JsonProperty("design")] public int Design { get; set; } = 40;
        [JsonProperty("engineering")] public int Engineering { get; set; } = 40;
        [JsonProperty("materials")] public int Materials { get; set; } = 40;
        [JsonProperty("testing")] public int Testing { get; set; } = 40;
        [JsonProperty("marketAnalysis")] public int MarketAnalysis { get; set; } = 40;

        public int GetPrimarySkill(ResearcherRole role) => role switch
        {
            ResearcherRole.ResearchDirector => Research,
            ResearcherRole.ProductDesigner => Design,
            ResearcherRole.MaterialEngineer => Materials,
            ResearcherRole.ProductEngineer => Engineering,
            ResearcherRole.QualityTester => Testing,
            ResearcherRole.MarketAnalyst => MarketAnalysis,
            _ => Research
        };
    }

    /// <summary>
    /// Research Specialization Metadata linked 1-to-1 with a real Big Ambitions EmployeeInstance.id.
    /// Does NOT create parallel employees or duplicate payroll — wages/shifts/absence come from Native/RLO.
    /// </summary>
    [Serializable]
    public sealed class ResearcherData
    {
        [JsonProperty("researcherId")] public string ResearcherId { get; set; } = string.Empty;
        [JsonProperty("fullName")] public string FullName { get; set; } = string.Empty;
        [JsonProperty("role")] public ResearcherRole Role { get; set; } = ResearcherRole.ProductEngineer;
        [JsonProperty("skills")] public ResearcherSkills Skills { get; set; } = new();
        [JsonProperty("hourlyWage")] public float HourlyWage { get; set; }
        [JsonProperty("assignedWeeklyHours")] public int AssignedWeeklyHours { get; set; }
        [JsonProperty("hasWorkstation")] public bool HasWorkstation { get; set; }
        [JsonProperty("isAbsent")] public bool IsAbsent { get; set; }
        [JsonProperty("assignedLabId")] public string AssignedLabId { get; set; } = string.Empty;
        [JsonProperty("assignedProjectId")] public string? AssignedProjectId { get; set; }
        [JsonProperty("hiredAtGameDay")] public int HiredAtGameDay { get; set; }
        [JsonProperty("completedCourseIds")] public List<string> CompletedCourseIds { get; set; } = new();
        [JsonProperty("isInUniversityTraining")] public bool IsInUniversityTraining { get; set; }
        [JsonProperty("activeTrainingCourseId")] public string? ActiveTrainingCourseId { get; set; }
        [JsonProperty("trainingCompleteDay")] public int TrainingCompleteDay { get; set; }

        [JsonIgnore]
        public bool IsEligibleForResearch => !IsAbsent && !IsInUniversityTraining && (AssignedWeeklyHours > 0 || HasWorkstation);
    }
}
