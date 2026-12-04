#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    [Serializable]
    public sealed class LaboratoryData
    {
        [JsonProperty("labId")] public string LabId { get; set; } = string.Empty;
        [JsonProperty("displayName")] public string DisplayName { get; set; } = string.Empty;
        [JsonProperty("tier")] public int Tier { get; set; } = 1;
        [JsonProperty("propertyReference")] public string PropertyReference { get; set; } = string.Empty;
        [JsonProperty("status")] public LabStatus Status { get; set; } = LabStatus.SetupRequired;
        [JsonProperty("equipmentIds")] public List<string> EquipmentIds { get; set; } = new();
        [JsonProperty("physicalEquipmentIds")] public List<string> PhysicalEquipmentIds { get; set; } = new();
        [JsonProperty("physicalFurnitureCounts")] public Dictionary<string, int> PhysicalFurnitureCounts { get; set; } = new();
        [JsonProperty("staffIds")] public List<string> StaffIds { get; set; } = new();
        [JsonProperty("materialStock")] public Dictionary<string, int> MaterialStock { get; set; } = new();
        [JsonProperty("physicalStorageCapacity")] public int PhysicalStorageCapacity { get; set; }
        [JsonProperty("createdAtGameDay")] public int CreatedAtGameDay { get; set; }

        /// <summary>
        /// Returns all active equipment IDs (union of logical upgrades purchased in R&D Manager
        /// and physical furniture/desks/computers detected inside the Office room).
        /// </summary>
        public List<string> GetEffectiveEquipmentIds()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (EquipmentIds != null)
            {
                foreach (var id in EquipmentIds) set.Add(id);
            }
            if (PhysicalEquipmentIds != null)
            {
                foreach (var id in PhysicalEquipmentIds) set.Add(id);
            }
            return set.ToList();
        }

        public bool HasEquipment(string equipmentId)
        {
            return (EquipmentIds != null && EquipmentIds.Contains(equipmentId))
                   || (PhysicalEquipmentIds != null && PhysicalEquipmentIds.Contains(equipmentId));
        }

        public bool HasPhysicalEquipment(string equipmentId)
        {
            return PhysicalEquipmentIds != null && PhysicalEquipmentIds.Contains(equipmentId);
        }

        public int GetTotalMaterialUnitsStored()
        {
            if (MaterialStock == null || MaterialStock.Count == 0)
                return 0;

            int sum = 0;
            foreach (var kv in MaterialStock)
            {
                if (kv.Value > 0) sum += kv.Value;
            }
            return sum;
        }

        public int GetMaterialStock(string materialId)
        {
            if (MaterialStock == null || string.IsNullOrEmpty(materialId))
                return 0;

            return MaterialStock.TryGetValue(materialId, out int qty) ? Math.Max(0, qty) : 0;
        }

        public int GetAvailableStorageSpace()
        {
            return Math.Max(0, PhysicalStorageCapacity - GetTotalMaterialUnitsStored());
        }
    }
}
