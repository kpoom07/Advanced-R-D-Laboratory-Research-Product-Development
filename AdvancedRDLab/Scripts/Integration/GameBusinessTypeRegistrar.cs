#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdvancedRDLab.Core;
using AdvancedRDLab.Utilities;
using BAModAPI;
using BigAmbitions.Tags;
using Buildings;
using Helpers;
using UnityEngine;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Registers "R&D Laboratory" (ardl:businesstype_rdlab) as a genuine ownable Business Type
    /// with custom R&D employee skills and configurable course requirement (DiplomaName).
    /// </summary>
    public sealed class GameBusinessTypeRegistrar
    {
        public const string RDLabBusinessTypeName = "ardl:businesstype_rdlab";
        private const string WarehouseDestinationTag = "ba:buildingtypetag_iswarehousedestination";

        private readonly GameSkillRegistrar _skillRegistrar = new();
        private BusinessType? _registeredType;
        private string? _templateOfficeSkillName;
        private bool _addedOfficeWarehouseDestTag;

        public bool IsRegistered => _registeredType != null;

        public bool TryRegister(bool requireCourse, RDConfigDatabase? config = null)
        {
            EnsureOfficeAllowsWarehouseDelivery();

            if (_registeredType != null)
            {
                ApplyCourseRequirement(requireCourse);
                ApplyLogisticsMaterials(config);
                if (_skillRegistrar.TryRegisterSkills(_templateOfficeSkillName))
                    _registeredType.employeePrimarySkills = BuildAllowedPrimarySkills();
                return true;
            }

            try
            {
                var existing = BusinessTypeHelper.GetData(RDLabBusinessTypeName);
                if (existing != null)
                {
                    _registeredType = existing;
                    ApplyCourseRequirement(requireCourse);
                    ApplyLogisticsMaterials(config);
                    return true;
                }

                // Reuse-first: clone an existing player-creatable Office BusinessType (excluding HQ)
                var officeCandidates = BusinessTypeHelper.GetAllPlayerAvailableBusinesses("ba:buildingtype_office")?.ToList();
                var template = officeCandidates?.FirstOrDefault(bt =>
                    bt != null &&
                    !bt.IsHeadquarters &&
                    !string.Equals(bt.businessTypeName, "ba:businesstype_headquarters", StringComparison.OrdinalIgnoreCase));

                if (template == null)
                {
                    template = BusinessTypeHelper.GetAllPlayerAvailableBusinesses()?.FirstOrDefault(bt => bt != null && !bt.IsHeadquarters);
                }

                if (template == null)
                {
                    ModLogger.Warn("Could not find a Vanilla Office BusinessType template yet; will retry on City Load.");
                    return false;
                }

                _templateOfficeSkillName = template.employeePrimarySkills?.FirstOrDefault();

                var rdLab = UnityEngine.Object.Instantiate(template);
                rdLab.name = "RDLabBusinessType";
                rdLab.businessTypeName = RDLabBusinessTypeName;
                rdLab.suitableBuildingType = "ba:buildingtype_office";
                rdLab.spawnCustomers = false; // B2B Office/Research — no walk-in retail customers
                rdLab.hasEntranceFee = false;
                rdLab.courseRequired = requireCourse ? DiplomaName.OfficeBusinesses : DiplomaName.Undefined;
                rdLab.businessProducts = Array.Empty<BusinessProduct>();
                rdLab.productSources = Array.Empty<string>();
                rdLab.aliases = new[] { "R&D Laboratory", "Research Lab", "R&D", "Research & Development" };
                rdLab.cityMapFilterColor = new Color(0.20f, 0.68f, 0.96f, 1f);
                rdLab.icon = RDIconGenerator.GetOrCreateLabFlaskSprite();

                // Register custom R&D skills (Researcher, Research Director, Product Designer, Engineers, Tester, Analyst)
                // and include RLO's in-game professional skills so staff hired via RLO's Open Roles work natively in R&D Labs.
                if (_skillRegistrar.TryRegisterSkills(_templateOfficeSkillName))
                {
                    rdLab.employeePrimarySkills = BuildAllowedPrimarySkills();
                }

                bool ok = ModdingAPI.RegisterModBusinessType(rdLab);
                if (ok)
                {
                    _registeredType = rdLab;
                    ApplyLogisticsMaterials(config);
                    ModLogger.Info($"Registered custom BusinessType '{RDLabBusinessTypeName}' (cloned from '{template.businessTypeName}', courseRequired={rdLab.courseRequired}).");
                }
                else
                {
                    UnityEngine.Object.Destroy(rdLab);
                    ModLogger.Error($"ModdingAPI.RegisterModBusinessType returned false for '{RDLabBusinessTypeName}'.");
                }

                return ok;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"Failed to register BusinessType '{RDLabBusinessTypeName}'", ex);
                return false;
            }
        }

        public void ApplyCourseRequirement(bool requireCourse)
        {
            if (_registeredType == null)
                return;

            _registeredType.courseRequired = requireCourse ? DiplomaName.OfficeBusinesses : DiplomaName.Undefined;
            ModLogger.Info($"Updated R&D Laboratory courseRequired to {_registeredType.courseRequired}.");
        }

        public void EnsureRecruitmentAndWorkstationsPatched()
        {
            _skillRegistrar.TryRegisterSkills(_templateOfficeSkillName);
            if (_registeredType != null)
                _registeredType.employeePrimarySkills = BuildAllowedPrimarySkills();
            _skillRegistrar.PatchRecruitmentAndWorkstations(_templateOfficeSkillName);
        }

        private static string[] BuildAllowedPrimarySkills()
        {
            return GameSkillRegistrar.AllRDSkillIds
                .Concat(RLOHiringBridge.RLOInGameProfessionalSkills)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public void ApplyLogisticsMaterials(RDConfigDatabase? config)
        {
            if (_registeredType == null || config == null || config.Materials == null || config.Materials.Count == 0)
                return;

            var products = config.Materials
                .Where(m => !string.IsNullOrWhiteSpace(m.MaterialId))
                .Select(m => m.MaterialId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(itemName => new BusinessProduct { itemName = itemName, impact = 1f })
                .ToArray();

            _registeredType.businessProducts = products;
            ClearBusinessTypeProductCaches(_registeredType);
        }

        private static void ClearBusinessTypeProductCaches(BusinessType businessType)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            try
            {
                var type = typeof(BusinessType);
                type.GetField("_cachedPrimaryProducts", flags)?.SetValue(businessType, null);
                type.GetField("_cachedAllProducts", flags)?.SetValue(businessType, null);
                type.GetField("_cachedPrimaryRetailProducts", flags)?.SetValue(businessType, null);
            }
            catch { }
        }

        private void EnsureOfficeAllowsWarehouseDelivery()
        {
            try
            {
                var officeType = BuildingTypeHelper.GetData("ba:buildingtype_office");
                if (officeType != null && !officeType.HasTag(TagRef.Buildingtypetag.iswarehousedestination))
                {
                    officeType.AddTag(WarehouseDestinationTag);
                    _addedOfficeWarehouseDestTag = true;
                    ModLogger.Info("Enabled Warehouse Logistics delivery destination tag on 'ba:buildingtype_office'.");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to enable Warehouse Logistics delivery on 'ba:buildingtype_office': {ex.Message}");
            }
        }

        public void Unregister()
        {
            _skillRegistrar.UnregisterAll();

            if (_addedOfficeWarehouseDestTag)
            {
                try
                {
                    var officeType = BuildingTypeHelper.GetData("ba:buildingtype_office");
                    if (officeType != null)
                    {
                        var tagsField = typeof(TaggedScriptableObject).GetField("tags", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (tagsField?.GetValue(officeType) is List<string> tagList)
                        {
                            tagList.RemoveAll(t => string.Equals(t, WarehouseDestinationTag, StringComparison.OrdinalIgnoreCase));
                        }
                        officeType.BuildTagCache();
                    }
                }
                catch { }
                _addedOfficeWarehouseDestTag = false;
            }

            if (_registeredType == null)
                return;

            try
            {
                ModdingAPI.UnregisterModBusinessType(_registeredType);
                ModLogger.Info($"Unregistered custom BusinessType '{RDLabBusinessTypeName}'.");
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Error unregistering BusinessType '{RDLabBusinessTypeName}': {ex.Message}");
            }
            finally
            {
                _registeredType = null;
            }
        }
    }
}
