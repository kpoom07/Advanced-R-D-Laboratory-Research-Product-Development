#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    /// <summary>
    /// Root per-save data model persisted inside GameInstance.modData["ardl_save_v1"].
    /// Schema v2 adds full Phase 1 R&D MVP entities while preserving Phase 0 fields for clean migration.
    /// </summary>
    [Serializable]
    public sealed class RDLabSaveData
    {
        public const int CurrentSchemaVersion = 5;

        [JsonProperty("schemaVersion")]
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        [JsonProperty("saveSeed")]
        public string SaveSeed { get; set; } = string.Empty;

        [JsonProperty("lastProcessedGameDay")]
        public int LastProcessedGameDay { get; set; }

        [JsonProperty("lastProcessedTotalHours")]
        public int LastProcessedTotalHours { get; set; }

        [JsonProperty("phase0PingCount")]
        public int Phase0PingCount { get; set; }

        [JsonProperty("lastSavedAtGameDay")]
        public int LastSavedAtGameDay { get; set; }

        [JsonProperty("lastDailyRPGenerated")]
        public float LastDailyRPGenerated { get; set; }

        [JsonProperty("nextSequence")]
        public int NextSequence { get; set; } = 1;

        [JsonProperty("laboratories")]
        public List<LaboratoryData> Laboratories { get; set; } = new();

        [JsonProperty("researchers")]
        public List<ResearcherData> Researchers { get; set; } = new();

        [JsonProperty("projects")]
        public List<ResearchProjectData> Projects { get; set; } = new();

        [JsonProperty("products")]
        public List<ProductDefinition> Products { get; set; } = new();

        [JsonProperty("marketResearchReports")]
        public List<MarketResearchReport> MarketResearchReports { get; set; } = new();

        [JsonProperty("pendingDecisions")]
        public List<ResearchDecisionEvent> PendingDecisions { get; set; } = new();

        [JsonProperty("activeMachineProcesses")]
        public List<MachineProcessData> ActiveMachineProcesses { get; set; } = new();

        [JsonProperty("financeLedger")]
        public List<FinanceEntry> FinanceLedger { get; set; } = new();

        [JsonProperty("competitorsInitialized")]
        public bool CompetitorsInitialized { get; set; }

        [JsonProperty("lastCompetitorTickDay")]
        public int LastCompetitorTickDay { get; set; }

        [JsonProperty("competitors")]
        public List<CompetitorCompanyData> Competitors { get; set; } = new();

        [JsonProperty("competitorProjects")]
        public List<CompetitorProjectData> CompetitorProjects { get; set; } = new();

        [JsonProperty("competitorProducts")]
        public List<CompetitorProductData> CompetitorProducts { get; set; } = new();

        [JsonProperty("competitorNews")]
        public List<CompetitorNewsItem> CompetitorNews { get; set; } = new();

        [JsonProperty("playerCourses")]
        public List<PlayerCourseProgress> PlayerCourses { get; set; } = new();

        [JsonProperty("staffTrainings")]
        public List<StaffTrainingEnrollment> StaffTrainings { get; set; } = new();

        [JsonProperty("b2bOffers")]
        public List<CompetitorB2BOffer> B2BOffers { get; set; } = new();

        [JsonProperty("jobAds")]
        public List<RDJobAdData> JobAds { get; set; } = new();

        [JsonProperty("applicants")]
        public List<RDApplicantData> Applicants { get; set; } = new();
    }
}
