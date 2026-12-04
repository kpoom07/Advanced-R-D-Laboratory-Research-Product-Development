#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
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
                    _registeredType.employeePrimarySkills = GameSkillRegistrar.AllRDSkillIds;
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
                if (_skillRegistrar.TryRegisterSkills(_templateOfficeSkillName))
                {
                    rdLab.employeePrimarySkills = GameSkillRegistrar.AllRDSkillIds;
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
                _registeredType.employeePrimarySkills = GameSkillRegistrar.AllRDSkillIds;
            _skillRegistrar.PatchRecruitmentAndWorkstations(_templateOfficeSkillName);
        }

        public void ApplyLogisticsMaterials(RDConfigDatabase? config)
        {
            if (_registeredType == null || config == null || config.Materials == null || config.Materials.Count == 0)
                return;

            var products = config.Materials
                .Where(m => !string.IsNullOrWhiteSpace(m.MaterialId))
                .Select(m => m.MaterialId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(itemName => new BusinessProduct { itemName = itemName, impact = 0f })
                .ToArray();

            _registeredType.businessProducts = products;
        }

        private void EnsureOfficeAllowsWarehouseDelivery()
        {
            try
            {
                var officeType = BuildingTypeHelper.GetData("ba:buildingtype_office");
                var tags = officeType?.tagIndexes;
                if (officeType != null && tags != null && !officeType.HasTag(TagRef.Buildingtypetag.iswarehousedestination))
                {
                    tags.Add(TagRef.Buildingtypetag.iswarehousedestination);
                    _addedOfficeWarehouseDestTag = true;
                }
            }
            catch { }
        }

        public void Unregister()
        {
            _skillRegistrar.UnregisterAll();

            if (_addedOfficeWarehouseDestTag)
            {
                try
                {
                    var officeType = BuildingTypeHelper.GetData("ba:buildingtype_office");
                    officeType?.tagIndexes?.Remove(TagRef.Buildingtypetag.iswarehousedestination);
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
