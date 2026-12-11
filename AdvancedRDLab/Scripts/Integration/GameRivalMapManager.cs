#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;
using BigAmbitions.Rivals;
using Blueprints;
using Buildings;
using Buildings.BuildingTypes.Shared;
using BusinessLayoutSets;
using Helpers;
using Newtonsoft.Json;
using UnityEngine;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Registers native BusinessLayoutSets and AiBusinessDefaults for "ardl:businesstype_rdlab"
    /// so Big Ambitions' CityGenerator and CompetitionHelper recognize R&D Laboratories as valid
    /// rival businesses, and spawns/syncs physical Competitor R&D Labs onto real office buildings
    /// on the city map (supporting both New Games and Existing Saves).
    /// </summary>
    public sealed class GameRivalMapManager
    {
        public const string RDLabLayoutName = "RDLab";
        private const int MinVacantOfficesPerNeighborhood = 2;

        private static readonly string[] RivalBusinessDisplayNames =
        {
            "ValueSpark Corp",
            "Aurelia Atelier",
            "QuickTrend Labs",
            "NicheCraft Studio",
            "OmniCore Industries",
            "QuantumLeap R&D"
        };

        private static readonly string[] TemplateOfficeBusinessTypes =
        {
            "ba:businesstype_webdevelopmentagency",
            "ba:businesstype_lawfirm",
            "ba:businesstype_marketingagency",
            "ba:businesstype_graphicdesigner"
        };

        private static readonly string[] RivalLabSkillRotation =
        {
            GameSkillRegistrar.SkillResearchDirector,
            GameSkillRegistrar.SkillResearcher,
            GameSkillRegistrar.SkillProductEngineer,
            GameSkillRegistrar.SkillMaterialEngineer,
            GameSkillRegistrar.SkillProductDesigner,
            GameSkillRegistrar.SkillQualityTester,
            GameSkillRegistrar.SkillMarketAnalyst,
            GameSkillRegistrar.SkillResearcher
        };

        private readonly List<string> _registeredLayoutPaths = new();
        private readonly HashSet<string> _supportedSizeKeys = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<AiBusinessDefault> _registeredDefaults = new();
        private readonly Dictionary<string, AiBusinessDefault> _defaultsByName = new(StringComparer.OrdinalIgnoreCase);
        private bool _registered;

        public bool IsRegistered => _registered;

        public void EnsureRegistered()
        {
            if (_registered)
                return;

            try
            {
                RegisterLayouts();
                RegisterAiBusinessDefaults();
                _registered = _registeredLayoutPaths.Count > 0 && _registeredDefaults.Count > 0;
                ModLogger.Info($"Rival R&D Map support initialized (layouts={_registeredLayoutPaths.Count}, defaults={_registeredDefaults.Count}).");
            }
            catch (Exception ex)
            {
                ModLogger.Error("Failed to initialize Rival R&D Map layouts/defaults", ex);
            }
        }

        private void RegisterLayouts()
        {
            const BindingFlags staticFlags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
            var helperType = typeof(BusinessLayoutSetHelper);

            try
            {
                helperType.GetMethod("InitSynchronous", staticFlags)?.Invoke(null, null);
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"BusinessLayoutSetHelper.InitSynchronous threw: {ex.Message}");
            }

            var allLayouts = BusinessLayoutSetHelper.GetAllBusinessLayoutSets();
            if (allLayouts == null || allLayouts.Count == 0)
            {
                ModLogger.Warn("No vanilla BusinessLayoutSets loaded yet; cannot clone office layouts for Rival R&D Labs.");
                return;
            }

            var createKeyMethod = helperType.GetMethod("CreateLayoutSetKey", staticFlags);
            if (createKeyMethod == null)
            {
                ModLogger.Warn("Could not find BusinessLayoutSetHelper.CreateLayoutSetKey via reflection.");
                return;
            }

            string? chosenTemplateType = null;
            List<BusinessLayoutSet>? templateLayouts = null;
            foreach (var candidateType in TemplateOfficeBusinessTypes)
            {
                var matches = allLayouts.Values
                    .Where(l => l != null && string.Equals(l.BusinessType, candidateType, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (matches.Count > 0)
                {
                    chosenTemplateType = candidateType;
                    templateLayouts = matches;
                    break;
                }
            }

            if (templateLayouts == null || templateLayouts.Count == 0)
            {
                ModLogger.Warn("Could not find any vanilla Office BusinessLayoutSets to clone for Rival R&D Labs.");
                return;
            }

            var seenSizes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var src in templateLayouts)
            {
                string sizeKey = $"{src.BuildingSize}|{src.BuildingVersion}";
                if (!seenSizes.Add(sizeKey))
                    continue;

                try
                {
                    string json = JsonConvert.SerializeObject(src);
                    var clone = JsonConvert.DeserializeObject<BusinessLayoutSet>(json);
                    if (clone == null)
                        continue;

                    clone.BusinessType = GameBusinessTypeRegistrar.RDLabBusinessTypeName;
                    clone.LayoutName = RDLabLayoutName;

                    var sizeInfo = new BuildingSizeInfo(clone);
                    string? layoutKey = createKeyMethod.Invoke(null, new object[]
                    {
                        GameBusinessTypeRegistrar.RDLabBusinessTypeName,
                        sizeInfo,
                        RDLabLayoutName
                    }) as string;

                    if (string.IsNullOrWhiteSpace(layoutKey))
                        continue;

                    allLayouts[layoutKey!] = clone;
                    _registeredLayoutPaths.Add(layoutKey!);
                    _supportedSizeKeys.Add(sizeKey);
                }
                catch (Exception ex)
                {
                    ModLogger.Warn($"Failed to clone BusinessLayoutSet '{sizeKey}' from '{chosenTemplateType}': {ex.Message}");
                }
            }
        }

        private void RegisterAiBusinessDefaults()
        {
            var allDefaults = CompetitionHelper.GetAllBusinessDefaults();
            if (allDefaults == null || allDefaults.Length == 0)
            {
                ModLogger.Warn("CompetitionHelper.GetAllBusinessDefaults() returned empty; cannot clone AiBusinessDefault.");
                return;
            }

            AiBusinessDefault? template = null;
            foreach (var candidateType in TemplateOfficeBusinessTypes)
            {
                template = allDefaults.FirstOrDefault(d =>
                    d != null &&
                    string.Equals(d.businessTypeName, candidateType, StringComparison.OrdinalIgnoreCase) &&
                    string.IsNullOrEmpty(d.corporationRivalId));
                if (template != null)
                    break;
            }

            template ??= allDefaults.FirstOrDefault(d =>
                d != null && TemplateOfficeBusinessTypes.Any(t => string.Equals(d.businessTypeName, t, StringComparison.OrdinalIgnoreCase)));

            if (template == null)
            {
                ModLogger.Warn("Could not find a vanilla Office AiBusinessDefault template.");
                return;
            }

            foreach (var displayName in RivalBusinessDisplayNames)
            {
                if (_defaultsByName.ContainsKey(displayName))
                    continue;

                var clone = UnityEngine.Object.Instantiate(template);
                clone.name = "RDLabAiDefault_" + displayName.Replace(" ", "_");
                clone.businessTypeName = GameBusinessTypeRegistrar.RDLabBusinessTypeName;
                clone.buildingLayout = RDLabLayoutName;
                clone.businessName = displayName;
                clone.corporationRivalId = string.Empty;

                _registeredDefaults.Add(clone);
                _defaultsByName[displayName] = clone;
            }

            InjectDefaultsIntoGameCaches(_registeredDefaults);
        }

        /// <summary>
        /// Ensures every active R&D Competitor (HasRDLab == true) has a real physical R&D Laboratory
        /// BuildingRegistration on the city map, using Big Ambitions' native CompetitionHelper.
        /// </summary>
        public int SyncCompetitorLabsToMap(RDLabSaveData save, bool enabled)
        {
            if (!enabled || save == null || save.Competitors == null || save.Competitors.Count == 0)
                return 0;

            var game = SaveGameManager.Current;
            if (game == null || game.BuildingRegistrations == null || game.BuildingRegistrations.Count == 0)
                return 0;

            EnsureRegistered();
            if (_supportedSizeKeys.Count == 0 || _registeredDefaults.Count == 0)
                return 0;

            int newlySpawned = 0;
            bool anyChanged = false;

            // Index all existing BuildingRegistrations by normalized address key
            var regByAddress = new Dictionary<string, BuildingRegistration>(StringComparer.OrdinalIgnoreCase);
            var existingRivalLabs = new List<BuildingRegistration>();

            foreach (var reg in game.BuildingRegistrations)
            {
                if (reg == null || !reg.HasValidAddress)
                    continue;

                string key = FormatAddressKey(reg.Address);
                if (!regByAddress.ContainsKey(key))
                    regByAddress[key] = reg;

                if (!reg.RentedByPlayer &&
                    !reg.AvailableForRent &&
                    string.Equals(reg.businessTypeName, GameBusinessTypeRegistrar.RDLabBusinessTypeName, StringComparison.OrdinalIgnoreCase))
                {
                    existingRivalLabs.Add(reg);
                    if (RepairRivalLabEmployees(reg))
                        anyChanged = true;
                }
            }

            // Track addresses already claimed by competitors
            var claimedAddresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var usedNeighborhoods = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Pass 1: Validate existing MapAddressKey links (or bind to pre-existing map rival labs)
            foreach (var comp in save.Competitors)
            {
                if (!comp.HasRDLab)
                    continue;

                if (!string.IsNullOrWhiteSpace(comp.MapAddressKey) &&
                    regByAddress.TryGetValue(comp.MapAddressKey, out var existingReg))
                {
                    bool stillValidRivalLab =
                        !existingReg.RentedByPlayer &&
                        !existingReg.AvailableForRent &&
                        string.Equals(existingReg.businessTypeName, GameBusinessTypeRegistrar.RDLabBusinessTypeName, StringComparison.OrdinalIgnoreCase);

                    if (stillValidRivalLab)
                    {
                        claimedAddresses.Add(comp.MapAddressKey);
                        if (!string.IsNullOrWhiteSpace(existingReg.Neighborhood))
                            usedNeighborhoods.Add(existingReg.Neighborhood);
                        EnsureHealthyDailyIncome(existingReg);
                        continue;
                    }

                    // Player took over or building was shut down; clear stale link
                    comp.MapAddressKey = string.Empty;
                    comp.MapNeighborhood = string.Empty;
                }

                // Check if an unclaimed rival R&D Lab already exists on the map (e.g. from New Game CityGenerator)
                var unclaimed = existingRivalLabs.FirstOrDefault(r =>
                    !claimedAddresses.Contains(FormatAddressKey(r.Address)) &&
                    (string.Equals(r.BusinessName, comp.DisplayName, StringComparison.OrdinalIgnoreCase) ||
                     !save.Competitors.Any(c => string.Equals(c.MapAddressKey, FormatAddressKey(r.Address), StringComparison.OrdinalIgnoreCase))));

                if (unclaimed != null)
                {
                    string key = FormatAddressKey(unclaimed.Address);
                    comp.MapAddressKey = key;
                    comp.MapNeighborhood = unclaimed.Neighborhood ?? string.Empty;
                    comp.NativeRivalId = unclaimed.businessOwnerRivalId ?? string.Empty;
                    claimedAddresses.Add(key);
                    if (!string.IsNullOrWhiteSpace(comp.MapNeighborhood))
                        usedNeighborhoods.Add(comp.MapNeighborhood);
                    EnsureHealthyDailyIncome(unclaimed);
                }
            }

            // Count vacant offices per neighborhood so we never starve the player of rentable offices
            var vacantOfficeCountByNeighborhood = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var candidateOffices = new List<(BuildingRegistration Reg, Building Building, string AddressKey)>();

            var ignoredAddresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (RivalsHelper.IgnoredAddresses != null)
                {
                    foreach (var addr in RivalsHelper.IgnoredAddresses)
                    {
                        if (addr != null)
                            ignoredAddresses.Add(FormatAddressKey(addr));
                    }
                }
            }
            catch { }

            foreach (var reg in game.BuildingRegistrations)
            {
                if (reg == null || !reg.HasValidAddress)
                    continue;
                if (!reg.AvailableForRent || reg.RentedByPlayer || reg.BuildingOwnedByPlayer)
                    continue;

                var bldg = reg.BuildingCached ?? BuildingHelper.GetBuilding(reg.Address);
                if (bldg == null)
                    continue;
                if (!string.Equals(bldg.BuildingType, "ba:buildingtype_office", StringComparison.OrdinalIgnoreCase))
                    continue;

                string nh = reg.Neighborhood ?? bldg.Neighbourhood ?? string.Empty;
                vacantOfficeCountByNeighborhood[nh] = vacantOfficeCountByNeighborhood.TryGetValue(nh, out var c) ? c + 1 : 1;

                string addrKey = FormatAddressKey(reg.Address);
                if (claimedAddresses.Contains(addrKey) || ignoredAddresses.Contains(addrKey))
                    continue;

                string sizeKey = $"{bldg.BuildingSize}|{bldg.BuildingVersion}";
                if (!_supportedSizeKeys.Contains(sizeKey))
                    continue;

                candidateOffices.Add((reg, bldg, addrKey));
            }

            // Pass 2: Spawn physical R&D Labs for competitors that still lack one on the map
            foreach (var comp in save.Competitors)
            {
                if (!comp.HasRDLab || !string.IsNullOrWhiteSpace(comp.MapAddressKey))
                    continue;

                var pick = PickBestOfficeCandidate(candidateOffices, vacantOfficeCountByNeighborhood, usedNeighborhoods, claimedAddresses);
                if (pick == null)
                {
                    ModLogger.Warn($"No suitable vacant office building available to place Rival R&D Lab '{comp.DisplayName}'.");
                    break;
                }

                var (reg, bldg, addrKey) = pick.Value;
                var aiDefault = GetOrCreateDefaultForCompetitor(comp.DisplayName);
                if (aiDefault == null)
                    continue;

                string rivalId = ResolveNativeRivalId(reg, aiDefault);
                if (string.IsNullOrWhiteSpace(rivalId))
                {
                    ModLogger.Warn($"Could not resolve a native Rival ID for '{comp.DisplayName}'; skipping map spawn.");
                    continue;
                }

                try
                {
                    CompetitionHelper.StartNewCompetitorBusiness(
                        GameBusinessTypeRegistrar.RDLabBusinessTypeName,
                        reg,
                        impactMarket: false,
                        aiDefault,
                        rivalId,
                        setUpFirstDailyIncome: true);

                    RepairRivalLabEmployees(reg);
                    EnsureHealthyDailyIncome(reg);

                    comp.MapAddressKey = addrKey;
                    comp.MapNeighborhood = reg.Neighborhood ?? bldg.Neighbourhood ?? string.Empty;
                    comp.NativeRivalId = rivalId;

                    claimedAddresses.Add(addrKey);
                    if (!string.IsNullOrWhiteSpace(comp.MapNeighborhood))
                    {
                        usedNeighborhoods.Add(comp.MapNeighborhood);
                        if (vacantOfficeCountByNeighborhood.TryGetValue(comp.MapNeighborhood, out var vc))
                            vacantOfficeCountByNeighborhood[comp.MapNeighborhood] = Math.Max(0, vc - 1);
                    }

                    newlySpawned++;
                    anyChanged = true;

                    try
                    {
                        GlobalEvents.onBuildingRegistrationChange?.Invoke(reg.Address);
                    }
                    catch { }

                    ModLogger.Info($"Spawned Rival R&D Lab '{comp.DisplayName}' on map at {addrKey} ({comp.MapNeighborhood}), owner={rivalId}.");
                }
                catch (Exception ex)
                {
                    ModLogger.Error($"Failed to spawn Rival R&D Lab '{comp.DisplayName}' at {addrKey}", ex);
                }
            }

            if (anyChanged)
            {
                try
                {
                    SaveGameManager.MarkChange();
                }
                catch { }

                try
                {
                    RivalsHelper.RefreshRivals(onlySpecialRivals: false);
                }
                catch (Exception ex)
                {
                    ModLogger.Warn($"RivalsHelper.RefreshRivals threw after spawning Rival R&D Labs: {ex.Message}");
                }
            }

            return newlySpawned;
        }

        public void Unregister()
        {
            if (_registeredLayoutPaths.Count > 0)
            {
                try
                {
                    var allLayouts = BusinessLayoutSetHelper.GetAllBusinessLayoutSets();
                    if (allLayouts != null)
                    {
                        foreach (var path in _registeredLayoutPaths)
                            allLayouts.Remove(path);
                    }
                }
                catch { }
                _registeredLayoutPaths.Clear();
            }

            if (_registeredDefaults.Count > 0)
            {
                RemoveDefaultsFromGameCaches(_registeredDefaults);
                foreach (var def in _registeredDefaults)
                {
                    if (def != null)
                        UnityEngine.Object.Destroy(def);
                }
                _registeredDefaults.Clear();
                _defaultsByName.Clear();
            }

            _supportedSizeKeys.Clear();
            _registered = false;
        }

        private (BuildingRegistration Reg, Building Building, string AddressKey)? PickBestOfficeCandidate(
            List<(BuildingRegistration Reg, Building Building, string AddressKey)> candidates,
            Dictionary<string, int> vacantByNeighborhood,
            HashSet<string> usedNeighborhoods,
            HashSet<string> claimedAddresses)
        {
            (BuildingRegistration Reg, Building Building, string AddressKey)? fallback = null;

            foreach (var item in candidates)
            {
                if (claimedAddresses.Contains(item.AddressKey))
                    continue;

                string nh = item.Reg.Neighborhood ?? item.Building.Neighbourhood ?? string.Empty;
                int vacantInNh = vacantByNeighborhood.TryGetValue(nh, out var c) ? c : 0;
                if (vacantInNh <= MinVacantOfficesPerNeighborhood)
                    continue;

                // Prefer a neighborhood that doesn't already have a Rival R&D Lab
                if (!usedNeighborhoods.Contains(nh))
                    return item;

                fallback ??= item;
            }

            return fallback;
        }

        private AiBusinessDefault? GetOrCreateDefaultForCompetitor(string displayName)
        {
            if (_defaultsByName.TryGetValue(displayName, out var existing) && existing != null)
                return existing;

            var first = _registeredDefaults.FirstOrDefault(d => d != null);
            if (first == null)
                return null;

            var clone = UnityEngine.Object.Instantiate(first);
            clone.name = "RDLabAiDefault_" + displayName.Replace(" ", "_");
            clone.businessName = displayName;
            _registeredDefaults.Add(clone);
            _defaultsByName[displayName] = clone;
            InjectDefaultsIntoGameCaches(new[] { clone });
            return clone;
        }

        private static string ResolveNativeRivalId(BuildingRegistration reg, AiBusinessDefault aiDefault)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(reg.buildingOwnerRivalId) &&
                    !RivalsHelper.IsRivalDefeated(reg.buildingOwnerRivalId))
                {
                    return reg.buildingOwnerRivalId;
                }
            }
            catch { }

            try
            {
                var id = CompetitionHelper.GetRivalIdForBusinessDefault(aiDefault, autoselectIfWildcard: true);
                if (!string.IsNullOrWhiteSpace(id))
                    return id;
            }
            catch { }

            try
            {
                var all = RivalsHelper.GetAllRivalData();
                var active = all?.FirstOrDefault(r => r != null && !string.IsNullOrWhiteSpace(r.id) && !RivalsHelper.IsRivalDefeated(r.id));
                if (active != null)
                    return active.id;
            }
            catch { }

            return string.Empty;
        }

        private static bool RepairRivalLabEmployees(BuildingRegistration reg)
        {
            if (reg == null || reg.aiEmployees == null || reg.aiEmployees.Count == 0)
                return false;

            try
            {
                var nonCleaning = new List<AiBusinessEmployeeData>();
                bool hasNonRDSkill = false;
                var distinctSkills = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var emp in reg.aiEmployees)
                {
                    if (emp == null)
                        continue;

                    if (string.Equals(emp.primarySkillName, "ba:skill_cleaning", StringComparison.OrdinalIgnoreCase))
                        continue;

                    nonCleaning.Add(emp);
                    if (string.IsNullOrWhiteSpace(emp.primarySkillName) ||
                        !emp.primarySkillName.StartsWith("ardl:skill_", StringComparison.OrdinalIgnoreCase))
                    {
                        hasNonRDSkill = true;
                    }
                    else
                    {
                        distinctSkills.Add(emp.primarySkillName);
                    }
                }

                if (nonCleaning.Count == 0)
                    return false;

                // Repair if any staff has a leaked vanilla skill (e.g. ba:skill_lawyer) or if all 3+ staff share one identical skill
                bool needsDiversify = nonCleaning.Count >= 3 && distinctSkills.Count <= 1;
                if (!hasNonRDSkill && !needsDiversify)
                    return false;

                int updated = 0;
                for (int i = 0; i < nonCleaning.Count; i++)
                {
                    var emp = nonCleaning[i];
                    string targetSkill = RivalLabSkillRotation[i % RivalLabSkillRotation.Length];
                    if (!string.Equals(emp.primarySkillName, targetSkill, StringComparison.OrdinalIgnoreCase))
                    {
                        emp.primarySkillName = targetSkill;
                        updated++;
                    }
                }

                if (updated > 0)
                {
                    ModLogger.Info($"Repaired {updated} Rival R&D Lab employee skill(s) at '{reg.BusinessName}' ({FormatAddressKey(reg.Address)}).");
                    return true;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to repair Rival R&D Lab employees: {ex.Message}");
            }

            return false;
        }

        private static void EnsureHealthyDailyIncome(BuildingRegistration reg)
        {
            try
            {
                reg.dailyIncomes ??= new List<float>();
                if (reg.dailyIncomes.Count == 0 || reg.dailyIncomes[reg.dailyIncomes.Count - 1] < 1200f)
                {
                    if (reg.dailyIncomes.Count == 0)
                        reg.dailyIncomes.Add(2500f);
                    else
                        reg.dailyIncomes[reg.dailyIncomes.Count - 1] = 2500f;
                }
            }
            catch { }
        }

        private static void InjectDefaultsIntoGameCaches(IEnumerable<AiBusinessDefault> defaultsToAdd)
        {
            var listToAdd = defaultsToAdd.Where(d => d != null).ToList();
            if (listToAdd.Count == 0)
                return;

            const BindingFlags staticFlags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;

            // 1. CompetitionHelper.BusinessDefaultsCached & BusinessDefaultsByType
            try
            {
                var chType = typeof(CompetitionHelper);
                var cachedField = chType.GetField("BusinessDefaultsCached", staticFlags);
                if (cachedField != null)
                {
                    var current = cachedField.GetValue(null) as AiBusinessDefault[];
                    var merged = new List<AiBusinessDefault>(current ?? Array.Empty<AiBusinessDefault>());
                    foreach (var d in listToAdd)
                    {
                        if (!merged.Contains(d))
                            merged.Add(d);
                    }
                    cachedField.SetValue(null, merged.ToArray());
                }

                var byTypeField = chType.GetField("BusinessDefaultsByType", staticFlags);
                if (byTypeField != null && byTypeField.GetValue(null) is Dictionary<string, AiBusinessDefault[]> byType)
                {
                    byType.TryGetValue(GameBusinessTypeRegistrar.RDLabBusinessTypeName, out var existingArr);
                    var mergedType = new List<AiBusinessDefault>(existingArr ?? Array.Empty<AiBusinessDefault>());
                    foreach (var d in listToAdd)
                    {
                        if (!mergedType.Contains(d))
                            mergedType.Add(d);
                    }
                    byType[GameBusinessTypeRegistrar.RDLabBusinessTypeName] = mergedType.ToArray();
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Could not update CompetitionHelper caches: {ex.Message}");
            }

            // 2. AiBusinessDefault.AIBusinessDefaults (used by SetAIBusinessDefault)
            try
            {
                var abdField = typeof(AiBusinessDefault).GetField("AIBusinessDefaults", staticFlags);
                if (abdField != null && abdField.GetValue(null) is List<AiBusinessDefault> abdList)
                {
                    foreach (var d in listToAdd)
                    {
                        if (!abdList.Contains(d))
                            abdList.Add(d);
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Could not update AiBusinessDefault.AIBusinessDefaults: {ex.Message}");
            }
        }

        private static void RemoveDefaultsFromGameCaches(IEnumerable<AiBusinessDefault> defaultsToRemove)
        {
            var removeSet = new HashSet<AiBusinessDefault>(defaultsToRemove.Where(d => d != null));
            if (removeSet.Count == 0)
                return;

            const BindingFlags staticFlags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;

            try
            {
                var chType = typeof(CompetitionHelper);
                var cachedField = chType.GetField("BusinessDefaultsCached", staticFlags);
                if (cachedField != null && cachedField.GetValue(null) is AiBusinessDefault[] current)
                {
                    cachedField.SetValue(null, current.Where(d => d != null && !removeSet.Contains(d)).ToArray());
                }

                var byTypeField = chType.GetField("BusinessDefaultsByType", staticFlags);
                if (byTypeField != null && byTypeField.GetValue(null) is Dictionary<string, AiBusinessDefault[]> byType)
                {
                    byType.Remove(GameBusinessTypeRegistrar.RDLabBusinessTypeName);
                }
            }
            catch { }

            try
            {
                var abdField = typeof(AiBusinessDefault).GetField("AIBusinessDefaults", staticFlags);
                if (abdField != null && abdField.GetValue(null) is List<AiBusinessDefault> abdList)
                {
                    abdList.RemoveAll(d => removeSet.Contains(d));
                }
            }
            catch { }
        }

        private static string FormatAddressKey(Address address)
        {
            return $"{address.streetNumber} {address.streetName}".Trim();
        }
    }
}
