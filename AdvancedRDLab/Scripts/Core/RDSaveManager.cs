#nullable enable
using System;
using System.Collections.Generic;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;
using Newtonsoft.Json;

namespace AdvancedRDLab.Core
{
    /// <summary>
    /// Manages per-save persistence via Big Ambitions' native GameInstance.modData dictionary.
    /// Supports forward-compatible schema migration (v1 -> v2) and preserves unknown fields.
    /// </summary>
    public sealed class RDSaveManager
    {
        public const string ModDataKey = "ardl_save_v1";

        private static readonly JsonSerializerSettings SerializerSettings = new()
        {
            Formatting = Formatting.None,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Include,
        };

        public RDLabSaveData CurrentData { get; private set; } = new();

        public event Action<RDLabSaveData>? OnDataChanged;

        public void LoadFromCurrentGame()
        {
            var game = SaveGameManager.Current;
            if (game == null)
            {
                ModLogger.Warn("SaveGameManager.Current is null during LoadFromCurrentGame; using fresh in-memory state.");
                CurrentData = CreateDefaultData(null, 0);
                NotifyChanged();
                return;
            }

            if (game.modData == null)
                game.modData = new Dictionary<string, string>();

            if (game.modData.TryGetValue(ModDataKey, out var rawJson) && !string.IsNullOrWhiteSpace(rawJson))
            {
                CurrentData = DeserializeAndMigrate(rawJson, game.seed, game.Day);
                ModLogger.Info($"Loaded R&D save data (schema v{CurrentData.SchemaVersion}, labs={CurrentData.Laboratories.Count}, staff={CurrentData.Researchers.Count}, projects={CurrentData.Projects.Count}, products={CurrentData.Products.Count}).");
                NotifyChanged();
                return;
            }

            ModLogger.Info("No existing R&D save data found in this save slot; initializing fresh state.");
            CurrentData = CreateDefaultData(game.seed, game.Day);
            NotifyChanged();
        }

        public static RDLabSaveData DeserializeAndMigrate(string rawJson, string? fallbackSeed, int currentGameDay)
        {
            try
            {
                var loaded = JsonConvert.DeserializeObject<RDLabSaveData>(rawJson, SerializerSettings);
                if (loaded != null)
                    return MigrateIfNeeded(loaded, fallbackSeed, currentGameDay);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"Failed to deserialize R&D save data for key '{ModDataKey}'. Recovering with default state.", ex);
            }

            return CreateDefaultData(fallbackSeed, currentGameDay);
        }

        public static string Serialize(RDLabSaveData data)
        {
            data.SchemaVersion = RDLabSaveData.CurrentSchemaVersion;
            return JsonConvert.SerializeObject(data, SerializerSettings);
        }

        public bool SaveToCurrentGame(bool markGameDirty = true)
        {
            var game = SaveGameManager.Current;
            if (game == null)
            {
                ModLogger.Warn("SaveGameManager.Current is null during SaveToCurrentGame.");
                return false;
            }

            try
            {
                if (game.modData == null)
                    game.modData = new Dictionary<string, string>();

                CurrentData.LastSavedAtGameDay = TimeHelper.CurrentDay;
                var json = Serialize(CurrentData);
                game.modData[ModDataKey] = json;

                if (markGameDirty)
                    SaveGameManager.MarkChange();

                ModLogger.DebugLog($"Serialized R&D save data to GameInstance.modData['{ModDataKey}'] ({json.Length} chars).");
                NotifyChanged();
                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Error("Failed to serialize R&D save data.", ex);
                return false;
            }
        }

        public void NotifyChanged()
        {
            OnDataChanged?.Invoke(CurrentData);
        }

        private static RDLabSaveData CreateDefaultData(string? seed, int currentDay)
        {
            var resolvedSeed = !string.IsNullOrWhiteSpace(seed) ? seed! : Guid.NewGuid().ToString("N");
            return new RDLabSaveData
            {
                SchemaVersion = RDLabSaveData.CurrentSchemaVersion,
                SaveSeed = resolvedSeed,
                LastProcessedGameDay = currentDay,
                LastSavedAtGameDay = currentDay,
                NextSequence = 1
            };
        }

        private static RDLabSaveData MigrateIfNeeded(RDLabSaveData data, string? fallbackSeed, int currentDay)
        {
            if (data.SchemaVersion < RDLabSaveData.CurrentSchemaVersion)
            {
                ModLogger.Info($"Migrating R&D save data from schema v{data.SchemaVersion} to v{RDLabSaveData.CurrentSchemaVersion}.");
                data.SchemaVersion = RDLabSaveData.CurrentSchemaVersion;
            }

            if (string.IsNullOrWhiteSpace(data.SaveSeed))
                data.SaveSeed = !string.IsNullOrWhiteSpace(fallbackSeed) ? fallbackSeed! : Guid.NewGuid().ToString("N");

            if (data.NextSequence <= 0)
                data.NextSequence = 1;

            data.Laboratories ??= new List<LaboratoryData>();
            data.Researchers ??= new List<ResearcherData>();
            data.Projects ??= new List<ResearchProjectData>();
            data.Products ??= new List<ProductDefinition>();
            data.MarketResearchReports ??= new List<MarketResearchReport>();
            data.PendingDecisions ??= new List<ResearchDecisionEvent>();
            data.ActiveMachineProcesses ??= new List<MachineProcessData>();
            data.FinanceLedger ??= new List<FinanceEntry>();
            data.Competitors ??= new List<CompetitorCompanyData>();
            data.CompetitorProjects ??= new List<CompetitorProjectData>();
            data.CompetitorProducts ??= new List<CompetitorProductData>();
            data.CompetitorNews ??= new List<CompetitorNewsItem>();
            data.PlayerCourses ??= new List<PlayerCourseProgress>();
            data.StaffTrainings ??= new List<StaffTrainingEnrollment>();

            foreach (var r in data.Researchers)
                r.CompletedCourseIds ??= new List<string>();

            if (data.LastProcessedGameDay < 0)
                data.LastProcessedGameDay = currentDay;

            return data;
        }
    }
}
