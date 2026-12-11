#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;
using BigAmbitions.Characters.Skills;
using BigAmbitions.Items;
using Buildings;
using Helpers;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Registers custom R&D employee skills (Researcher, Research Director, Product Designer,
    /// Material Engineer, Product Engineer, Quality Tester, Market Analyst) into Big Ambitions'
    /// SkillHelper, RecruitmentAgencySettings, and Office Workstation suitableSkills.
    /// </summary>
    public sealed class GameSkillRegistrar
    {
        public const string SkillResearcher = "ardl:skill_researcher";
        public const string SkillResearchDirector = "ardl:skill_research_director";
        public const string SkillProductDesigner = "ardl:skill_product_designer";
        public const string SkillMaterialEngineer = "ardl:skill_material_engineer";
        public const string SkillProductEngineer = "ardl:skill_product_engineer";
        public const string SkillQualityTester = "ardl:skill_quality_tester";
        public const string SkillMarketAnalyst = "ardl:skill_market_analyst";

        public static readonly (string SkillId, float BaseHourlyWage, ResearcherRole MappedRole)[] AllRDSkills =
        {
            (SkillResearcher, 32f, ResearcherRole.ProductEngineer),
            (SkillResearchDirector, 48f, ResearcherRole.ResearchDirector),
            (SkillProductDesigner, 34f, ResearcherRole.ProductDesigner),
            (SkillMaterialEngineer, 36f, ResearcherRole.MaterialEngineer),
            (SkillProductEngineer, 38f, ResearcherRole.ProductEngineer),
            (SkillQualityTester, 30f, ResearcherRole.QualityTester),
            (SkillMarketAnalyst, 34f, ResearcherRole.MarketAnalyst),
        };

        public static string[] AllRDSkillIds => AllRDSkills.Select(s => s.SkillId).ToArray();

        private static readonly FieldInfo? SkillsDictField =
            typeof(SkillHelper).GetField("Skills", BindingFlags.NonPublic | BindingFlags.Static);

        private readonly List<string> _registeredSkillIds = new();
        private readonly Dictionary<RecruitmentAgencySettings, string[]> _originalAgencySkills = new();
        private readonly Dictionary<Item, string[]> _originalItemSuitableSkills = new();
        private bool _recruitmentPatched;

        public static ResearcherRole? TryMapSkillToRole(string? skillName)
        {
            if (string.IsNullOrWhiteSpace(skillName))
                return null;

            foreach (var entry in AllRDSkills)
            {
                if (string.Equals(entry.SkillId, skillName, StringComparison.OrdinalIgnoreCase))
                    return entry.MappedRole;
            }
            return null;
        }

        public bool TryRegisterSkills(string? templateOfficeSkillName)
        {
            try
            {
                if (SkillsDictField?.GetValue(null) is not Dictionary<string, SkillData> skillsDict || skillsDict.Count == 0)
                {
                    ModLogger.Warn("SkillHelper.Skills dictionary is not populated yet; will retry on City Load.");
                    return false;
                }

                SkillData? template = null;
                if (!string.IsNullOrWhiteSpace(templateOfficeSkillName))
                    skillsDict.TryGetValue(templateOfficeSkillName!, out template);

                template ??= skillsDict.Values.FirstOrDefault(s => s != null);
                if (template == null)
                    return false;

                int added = 0;
                foreach (var (skillId, wage, _) in AllRDSkills)
                {
                    if (skillsDict.ContainsKey(skillId))
                        continue;

                    var cloned = UnityEngine.Object.Instantiate(template);
                    cloned.name = skillId;
                    cloned.skillName = skillId;
                    cloned.baseHourlyWage = wage;
                    cloned.icon28 = RDIconGenerator.GetOrCreateLabFlaskSprite();
                    skillsDict[skillId] = cloned;
                    _registeredSkillIds.Add(skillId);
                    added++;
                }

                if (added > 0)
                    ModLogger.Info($"Registered {added} custom R&D SkillData entries (cloned from '{template.skillName}').");

                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Error("Failed to register custom R&D skills in SkillHelper", ex);
                return false;
            }
        }

        public void PatchRecruitmentAndWorkstations(string? templateOfficeSkillName)
        {
            if (_recruitmentPatched)
                return;

            var rdIds = AllRDSkillIds;
            int patchedAgencies = 0;
            int patchedItems = 0;

            // 1. Add R&D skills to Recruitment Agencies so players can recruit Researchers natively
            try
            {
                if (BuildingHelper.SpecialServiceBuildings != null)
                {
                    foreach (var building in BuildingHelper.SpecialServiceBuildings.Values)
                    {
                        if (building?.SpecialService?.settings is RecruitmentAgencySettings agency &&
                            agency.availableEmployeeSkills != null)
                        {
                            if (!_originalAgencySkills.ContainsKey(agency))
                                _originalAgencySkills[agency] = agency.availableEmployeeSkills.ToArray();

                            var merged = agency.availableEmployeeSkills
                                .Concat(rdIds)
                                .Distinct(StringComparer.OrdinalIgnoreCase)
                                .ToArray();
                            agency.availableEmployeeSkills = merged;
                            patchedAgencies++;
                        }
                    }

                    if (patchedAgencies > 0)
                        ModLogger.Info($"Patched {patchedAgencies} Recruitment Agency(s) with R&D skills.");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to patch RecruitmentAgencySettings: {ex.Message}");
            }

            // 2. Add R&D skills to Office Desks / Workstations so hired Researchers can be assigned to desks.
            // Prepend rdIds before vanilla skills so BusinessEmployeeGenerator.CalculateNeededSkillForce
            // matches R&D skills first for R&D Labs (vanilla office types don't include ardl:skill_* in
            // employeePrimarySkills, so they remain completely unaffected).
            try
            {
                if (ItemsGetter.AllItems != null)
                {
                    foreach (var item in ItemsGetter.AllItems)
                    {
                        if (item == null || item.suitableSkills == null || item.suitableSkills.Length == 0)
                            continue;

                        bool isOfficeStation = (!string.IsNullOrEmpty(templateOfficeSkillName) &&
                                                item.suitableSkills.Contains(templateOfficeSkillName))
                                               || (item.type & ItemType.Desk) != 0
                                               || (item.type & ItemType.Computer) != 0;

                        if (!isOfficeStation)
                            continue;

                        if (!_originalItemSuitableSkills.ContainsKey(item))
                            _originalItemSuitableSkills[item] = item.suitableSkills.ToArray();

                        item.suitableSkills = rdIds
                            .Concat(item.suitableSkills)
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToArray();
                        patchedItems++;
                    }

                    if (patchedItems > 0)
                        ModLogger.Info($"Patched {patchedItems} Office Workstation item(s) to accept R&D skills.");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to patch Office Workstation suitableSkills: {ex.Message}");
            }

            _recruitmentPatched = patchedAgencies > 0 && patchedItems > 0;
        }

        public void UnregisterAll()
        {
            foreach (var kv in _originalAgencySkills)
            {
                if (kv.Key != null)
                    kv.Key.availableEmployeeSkills = kv.Value;
            }
            _originalAgencySkills.Clear();

            foreach (var kv in _originalItemSuitableSkills)
            {
                if (kv.Key != null)
                    kv.Key.suitableSkills = kv.Value;
            }
            _originalItemSuitableSkills.Clear();
            _recruitmentPatched = false;

            try
            {
                if (SkillsDictField?.GetValue(null) is Dictionary<string, SkillData> skillsDict)
                {
                    foreach (var id in _registeredSkillIds)
                        skillsDict.Remove(id);
                }
            }
            catch { }
            _registeredSkillIds.Clear();
        }
    }
}
