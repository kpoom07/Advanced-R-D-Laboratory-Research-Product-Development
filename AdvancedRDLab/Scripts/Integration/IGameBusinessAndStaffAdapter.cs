#nullable enable
using System.Collections.Generic;

namespace AdvancedRDLab.Integration
{
    public sealed class LabBusinessSnapshot
    {
        public string AddressKey { get; set; } = string.Empty;
        public string BusinessName { get; set; } = string.Empty;
        public string Neighborhood { get; set; } = string.Empty;
        public bool IsTemporarilyClosed { get; set; }
        public int WorkstationCount { get; set; }
        public float DailyRent { get; set; }
        public List<string> DetectedPhysicalEquipmentIds { get; set; } = new();
        public Dictionary<string, int> DetectedPhysicalFurnitureCounts { get; set; } = new();
        public int DetectedStorageCapacity { get; set; }
    }

    public sealed class NativeEmployeeSnapshot
    {
        public string EmployeeId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string AssignedAddressKey { get; set; } = string.Empty;
        public float HourlyWage { get; set; }
        public int AssignedWeeklyHours { get; set; }
        public bool HasWorkstation { get; set; }
        public bool IsAbsent { get; set; }
        public string PrimarySkillName { get; set; } = string.Empty;
        public float PrimarySkillValue { get; set; }

        public bool IsEligibleForActiveResearch => !IsAbsent && (AssignedWeeklyHours > 0 || HasWorkstation);
    }

    public sealed class RulesCompatibilityInfo
    {
        public bool IsRLODetected { get; set; }
        public string RLOVersion { get; set; } = string.Empty;
        public string StatusSummaryKey { get; set; } = "ardl.compat.vanilla";
    }

    public interface IGameBusinessAndStaffAdapter
    {
        bool IsAvailable { get; }
        List<LabBusinessSnapshot> GetPlayerRDLabs();
        List<NativeEmployeeSnapshot> GetEmployeesAtAddress(string addressKey);
        bool IsLabActivelyStaffedNow(string addressKey, int currentHour, bool requireShiftOrDesk = true);
        int GetPhysicalItemStock(string addressKey, string vanillaItemName);
        int TryConsumePhysicalItemStock(string addressKey, string vanillaItemName, int maxAmountToConsume);
        RulesCompatibilityInfo GetCompatibilityInfo();
    }
}
