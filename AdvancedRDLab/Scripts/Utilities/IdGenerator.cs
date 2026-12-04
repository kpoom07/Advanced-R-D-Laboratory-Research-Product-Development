#nullable enable
using System;
using System.Text;
using AdvancedRDLab.Models;

namespace AdvancedRDLab.Utilities
{
    public static class IdGenerator
    {
        public static string NextId(RDLabSaveData save, string prefix, int padDigits = 4)
        {
            if (save.NextSequence <= 0)
                save.NextSequence = 1;

            int seq = save.NextSequence++;
            return $"{prefix}_{seq.ToString().PadLeft(padDigits, '0')}";
        }

        public static string NextProductId(RDLabSaveData save, string categoryId)
        {
            var safeCat = string.IsNullOrWhiteSpace(categoryId) ? "general" : categoryId.Trim().Replace("_", string.Empty).ToLowerInvariant();
            if (save.NextSequence <= 0)
                save.NextSequence = 1;
            int seq = save.NextSequence++;
            // Single underscore matches Big Ambitions' PrefabHelper.CreatePrefabItem key extraction (itemName.Split('_')[1])
            return $"ardl:itemname_{safeCat}{seq.ToString().PadLeft(6, '0')}";
        }

        /// <summary>
        /// Stable, deterministic FNV-1a 32-bit hash for reproducible save-seeded simulation.
        /// </summary>
        public static int StableHash(string input)
        {
            unchecked
            {
                uint hash = 2166136261u;
                var bytes = Encoding.UTF8.GetBytes(input ?? string.Empty);
                for (int i = 0; i < bytes.Length; i++)
                {
                    hash ^= bytes[i];
                    hash *= 16777619u;
                }
                return (int)(hash & 0x7FFFFFFFu);
            }
        }

        public static Random CreateDeterministicRandom(params string[] parts)
        {
            var combined = string.Join("|", parts);
            return new Random(StableHash(combined));
        }
    }
}
