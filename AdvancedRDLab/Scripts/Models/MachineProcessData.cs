#nullable enable
using System;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    public enum MachineProcessType
    {
        Prototype = 0,
        Testing = 1,
        Improvement = 2
    }

    /// <summary>
    /// Represents a timed, in-progress R&D machine operation (3D Printer, Material Analyzer,
    /// Quality Scanner, or Automated Prototype Line) that advances hourly by game time.
    /// </summary>
    [Serializable]
    public sealed class MachineProcessData
    {
        [JsonProperty("processId")] public string ProcessId { get; set; } = string.Empty;
        [JsonProperty("projectId")] public string ProjectId { get; set; } = string.Empty;
        [JsonProperty("labId")] public string LabId { get; set; } = string.Empty;
        [JsonProperty("productName")] public string ProductName { get; set; } = string.Empty;
        [JsonProperty("equipmentId")] public string EquipmentId { get; set; } = "printer_3d";
        [JsonProperty("assignedEmployeeId")] public string? AssignedEmployeeId { get; set; }
        [JsonProperty("processType")] public MachineProcessType ProcessType { get; set; }
        [JsonProperty("prototypeMode")] public PrototypeQualityMode PrototypeMode { get; set; } = PrototypeQualityMode.Standard;
        [JsonProperty("targetIssueId")] public string? TargetIssueId { get; set; }
        [JsonProperty("durationHours")] public int DurationHours { get; set; } = 5;
        [JsonProperty("elapsedHours")] public int ElapsedHours { get; set; }
        [JsonProperty("costPaid")] public float CostPaid { get; set; }
        [JsonProperty("startedGameDay")] public int StartedGameDay { get; set; }
        [JsonProperty("startedGameHour")] public int StartedGameHour { get; set; }
        [JsonProperty("completed")] public bool Completed { get; set; }

        [JsonIgnore]
        public float ProgressRatio => DurationHours > 0 ? Math.Min(1f, (float)ElapsedHours / DurationHours) : 1f;

        [JsonIgnore]
        public int RemainingHours => Math.Max(0, DurationHours - ElapsedHours);
    }
}
