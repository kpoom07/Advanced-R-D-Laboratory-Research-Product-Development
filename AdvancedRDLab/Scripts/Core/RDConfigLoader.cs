#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;
using Newtonsoft.Json;

namespace AdvancedRDLab.Core
{
    public sealed class RDConfigDatabase
    {
        public List<ResearchCategoryConfig> Categories { get; set; } = new();
        public List<FurnitureConfig> Furniture { get; set; } = new();
        public List<EquipmentConfig> Equipment { get; set; } = new();
        public List<ProductTierConfig> ProductTiers { get; set; } = new();
        public List<UniversityCourseConfig> UniversityCourses { get; set; } = new();
        public List<ResearchMaterialConfig> Materials { get; set; } = new();
        public BalanceConfig Balance { get; set; } = new();

        public ResearchCategoryConfig GetCategory(string categoryId)
        {
            return Categories.FirstOrDefault(c => string.Equals(c.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase))
                   ?? Categories.First();
        }

        public FurnitureConfig? GetFurniture(string furnitureId)
        {
            return Furniture.FirstOrDefault(f => string.Equals(f.FurnitureId, furnitureId, StringComparison.OrdinalIgnoreCase));
        }

        public EquipmentConfig? GetEquipment(string equipmentId)
        {
            return Equipment.FirstOrDefault(e => string.Equals(e.EquipmentId, equipmentId, StringComparison.OrdinalIgnoreCase));
        }

        public ProductTierConfig GetProductTier(int tier)
        {
            return ProductTiers.FirstOrDefault(t => t.Tier == tier) ?? ProductTiers.First();
        }

        public LabTierConfig GetLabTier(int tier)
        {
            return Balance.LabTiers.FirstOrDefault(t => t.Tier == tier) ?? Balance.LabTiers.First();
        }

        public UniversityCourseConfig? GetUniversityCourse(string courseId)
        {
            return UniversityCourses.FirstOrDefault(c => string.Equals(c.CourseId, courseId, StringComparison.OrdinalIgnoreCase));
        }

        public ResearchMaterialConfig? GetMaterial(string materialId)
        {
            return Materials.FirstOrDefault(m => string.Equals(m.MaterialId, materialId, StringComparison.OrdinalIgnoreCase));
        }

        public ResearchMaterialConfig? GetMaterialForCategory(string categoryId)
        {
            return Materials.FirstOrDefault(m => string.Equals(m.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase))
                   ?? Materials.FirstOrDefault();
        }
    }

    public static class RDConfigLoader
    {
        private static RDConfigDatabase? _cached;

        public static RDConfigDatabase LoadOrGetCached(string? modRootPath)
        {
            if (_cached != null)
                return _cached;

            _cached = LoadFromDirectory(string.IsNullOrWhiteSpace(modRootPath) ? null : Path.Combine(modRootPath, "Data"));
            return _cached;
        }

        public static void ClearCache()
        {
            _cached = null;
        }

        public static RDConfigDatabase LoadFromDirectory(string? dataDir)
        {
            var db = CreateDefaults();
            if (string.IsNullOrWhiteSpace(dataDir) || !Directory.Exists(dataDir))
            {
                ModLogger.Warn($"Config Data folder not found ('{dataDir}'); using built-in balance defaults.");
                return db;
            }

            var cats = TryReadJson<List<ResearchCategoryConfig>>(Path.Combine(dataDir, "research-categories.json"));
            if (cats != null && cats.Count > 0) db.Categories = cats;

            var furn = TryReadJson<List<FurnitureConfig>>(Path.Combine(dataDir, "furniture.json"));
            if (furn != null && furn.Count > 0) db.Furniture = furn;

            var eq = TryReadJson<List<EquipmentConfig>>(Path.Combine(dataDir, "equipment.json"));
            if (eq != null && eq.Count > 0) db.Equipment = eq;

            var tiers = TryReadJson<List<ProductTierConfig>>(Path.Combine(dataDir, "product-tiers.json"));
            if (tiers != null && tiers.Count > 0) db.ProductTiers = tiers;

            var courses = TryReadJson<List<UniversityCourseConfig>>(Path.Combine(dataDir, "university-courses.json"));
            if (courses != null && courses.Count > 0) db.UniversityCourses = courses;

            var mats = TryReadJson<List<ResearchMaterialConfig>>(Path.Combine(dataDir, "materials.json"));
            if (mats != null && mats.Count > 0) db.Materials = mats;

            var bal = TryReadJson<BalanceConfig>(Path.Combine(dataDir, "balance.json"));
            if (bal != null && bal.LabTiers != null && bal.LabTiers.Count > 0) db.Balance = bal;

            return db;
        }

        private static T? TryReadJson<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path))
                    return null;

                var raw = File.ReadAllText(path);
                return JsonConvert.DeserializeObject<T>(raw);
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to parse config '{path}': {ex.Message}");
                return null;
            }
        }

        public static RDConfigDatabase CreateDefaults()
        {
            return new RDConfigDatabase
            {
                Categories = new List<ResearchCategoryConfig>
                {
                    new() { CategoryId = "electronics", NameKey = "ardl.cat.electronics", BaseProductionCost = 40f, BaseRetailPrice = 95f, RequiresSafetyCompliance = true, DesignWeight = 0.15f, PrototypeWeight = 0.25f, TestingWeight = 0.25f, ReliabilityWeight = 0.20f, MarketFitWeight = 0.15f, SuggestedFeatures = new List<string> { "Long Battery Life", "Noise Cancellation", "Smart Connectivity" } },
                    new() { CategoryId = "clothing", NameKey = "ardl.cat.clothing", BaseProductionCost = 18f, BaseRetailPrice = 55f, RequiresSafetyCompliance = false, DesignWeight = 0.35f, PrototypeWeight = 0.20f, TestingWeight = 0.15f, ReliabilityWeight = 0.10f, MarketFitWeight = 0.20f, SuggestedFeatures = new List<string> { "Breathable Fabric", "Weatherproof", "Eco Materials" } },
                    new() { CategoryId = "beauty", NameKey = "ardl.cat.beauty", BaseProductionCost = 12f, BaseRetailPrice = 42f, RequiresSafetyCompliance = true, DesignWeight = 0.20f, PrototypeWeight = 0.20f, TestingWeight = 0.30f, ReliabilityWeight = 0.15f, MarketFitWeight = 0.15f, SuggestedFeatures = new List<string> { "Organic Formula", "Dermatologist Tested", "Long-Lasting" } },
                    new() { CategoryId = "food_beverage", NameKey = "ardl.cat.food_beverage", BaseProductionCost = 4.5f, BaseRetailPrice = 14f, RequiresSafetyCompliance = true, DesignWeight = 0.15f, PrototypeWeight = 0.25f, TestingWeight = 0.30f, ReliabilityWeight = 0.10f, MarketFitWeight = 0.20f, SuggestedFeatures = new List<string> { "Artisan Recipe", "Low Sugar", "High Protein" } }
                },
                Furniture = new List<FurnitureConfig>
                {
                    new() { FurnitureId = "rd_desk", NameKey = "ardl.furn.rd_desk", DescKey = "ardl.furn.rd_desk.desc", TemplateKind = "desk", Cost = 1200f, GrantsEquipmentId = "basic_workbench" },
                    new() { FurnitureId = "rd_chair", NameKey = "ardl.furn.rd_chair", DescKey = "ardl.furn.rd_chair.desc", TemplateKind = "seat", Cost = 450f },
                    new() { FurnitureId = "rd_storage", NameKey = "ardl.furn.rd_storage", DescKey = "ardl.furn.rd_storage.desc", TemplateKind = "storage", Cost = 900f },
                    new() { FurnitureId = "rd_worktable", NameKey = "ardl.furn.rd_worktable", DescKey = "ardl.furn.rd_worktable.desc", TemplateKind = "table", Cost = 1800f, GrantsEquipmentId = "basic_workbench" },
                    new() { FurnitureId = "rd_material_rack", NameKey = "ardl.furn.rd_material_rack", DescKey = "ardl.furn.rd_material_rack.desc", TemplateKind = "storage", Cost = 2400f }
                },
                Equipment = new List<EquipmentConfig>
                {
                    new() { EquipmentId = "basic_workbench", NameKey = "ardl.eq.basic_workbench", DescKey = "ardl.eq.basic_workbench.desc", RequiredLabTier = 1, Cost = 5000f, ResearchSpeedBonus = 0.05f, RiskReductionBonus = 0.05f, UnlocksPrototype = true },
                    new() { EquipmentId = "research_computer", NameKey = "ardl.eq.research_computer", DescKey = "ardl.eq.research_computer.desc", RequiredLabTier = 1, Cost = 12000f, ResearchSpeedBonus = 0.20f, TestingQualityBonus = 0.05f },
                    new() { EquipmentId = "testing_station", NameKey = "ardl.eq.testing_station", DescKey = "ardl.eq.testing_station.desc", RequiredLabTier = 1, Cost = 18000f, ResearchSpeedBonus = 0.05f, TestingQualityBonus = 0.18f, RiskReductionBonus = 0.10f }
                },
                ProductTiers = new List<ProductTierConfig>
                {
                    new() { Tier = 1, NameKey = "ardl.tier.1", RequiredLabTier = 1, RequiredRP = 100f, BaseProjectBudget = 160000f, PrototypeBaseCost = 50000f, TestingBaseCost = 30000f, ImprovementBaseCost = 24000f, BaseFailureRisk = 0.18f, PriceMultiplier = 1.0f },
                    new() { Tier = 2, NameKey = "ardl.tier.2", RequiredLabTier = 2, RequiredRP = 250f, BaseProjectBudget = 550000f, PrototypeBaseCost = 162500f, TestingBaseCost = 100000f, ImprovementBaseCost = 75000f, BaseFailureRisk = 0.24f, PriceMultiplier = 1.35f }
                },
                UniversityCourses = new List<UniversityCourseConfig>
                {
                    new() { CourseId = "rd_foundations", Order = 1, NameKey = "ardl.uni.course.rd_foundations.name", DescKey = "ardl.uni.course.rd_foundations.desc", BuffSummaryKey = "ardl.uni.course.rd_foundations.buff", ScheduleDays = new List<int> { 1, 3, 5 }, CampusStartHour = 9, CampusEndHour = 11, OnlineStartHour = 19, OnlineEndHour = 21, SessionDurationMinutes = 120, RequiredSessions = 3, RequiredMinutes = 360, EnrollmentTuition = 1500f, TuitionPerHour = 250f, EnergyCostPerHour = 8f, ResearchSpeedBonus = 0.10f, StaffTuition = 2400f, StaffDurationDays = 2, StaffPrimarySkillGain = 10, StaffResearchSkillGain = 6 },
                    new() { CourseId = "rd_materials_proto", Order = 2, NameKey = "ardl.uni.course.rd_materials_proto.name", DescKey = "ardl.uni.course.rd_materials_proto.desc", BuffSummaryKey = "ardl.uni.course.rd_materials_proto.buff", RequiredCourseIds = new List<string> { "rd_foundations" }, ScheduleDays = new List<int> { 2, 4, 6 }, CampusStartHour = 9, CampusEndHour = 11, OnlineStartHour = 19, OnlineEndHour = 21, SessionDurationMinutes = 120, RequiredSessions = 4, RequiredMinutes = 480, EnrollmentTuition = 2800f, TuitionPerHour = 350f, EnergyCostPerHour = 9f, FailureRateReduction = 0.20f, QualityBonus = 5f, StaffTuition = 3600f, StaffDurationDays = 3, StaffPrimarySkillGain = 12, StaffResearchSkillGain = 8, PreferredRole = "MaterialEngineer" },
                    new() { CourseId = "rd_product_eng", Order = 3, NameKey = "ardl.uni.course.rd_product_eng.name", DescKey = "ardl.uni.course.rd_product_eng.desc", BuffSummaryKey = "ardl.uni.course.rd_product_eng.buff", RequiredCourseIds = new List<string> { "rd_foundations" }, ScheduleDays = new List<int> { 1, 3, 5 }, CampusStartHour = 13, CampusEndHour = 15, OnlineStartHour = 20, OnlineEndHour = 22, SessionDurationMinutes = 120, RequiredSessions = 5, RequiredMinutes = 600, EnrollmentTuition = 4500f, TuitionPerHour = 450f, EnergyCostPerHour = 10f, ResearchSpeedBonus = 0.15f, MachineTimeReduction = 0.10f, StaffTuition = 4200f, StaffDurationDays = 3, StaffPrimarySkillGain = 14, StaffResearchSkillGain = 8, PreferredRole = "ProductEngineer" },
                    new() { CourseId = "rd_market_intel", Order = 4, NameKey = "ardl.uni.course.rd_market_intel.name", DescKey = "ardl.uni.course.rd_market_intel.desc", BuffSummaryKey = "ardl.uni.course.rd_market_intel.buff", RequiredCourseIds = new List<string> { "rd_foundations" }, ScheduleDays = new List<int> { 2, 4, 6 }, CampusStartHour = 13, CampusEndHour = 15, OnlineStartHour = 20, OnlineEndHour = 22, SessionDurationMinutes = 120, RequiredSessions = 4, RequiredMinutes = 480, EnrollmentTuition = 2800f, TuitionPerHour = 350f, EnergyCostPerHour = 8f, MarketConfidenceBonus = 15f, QualityBonus = 3f, StaffTuition = 3400f, StaffDurationDays = 2, StaffPrimarySkillGain = 12, StaffResearchSkillGain = 6, PreferredRole = "MarketAnalyst" },
                    new() { CourseId = "rd_phd_leadership", Order = 5, NameKey = "ardl.uni.course.rd_phd_leadership.name", DescKey = "ardl.uni.course.rd_phd_leadership.desc", BuffSummaryKey = "ardl.uni.course.rd_phd_leadership.buff", RequiredCourseIds = new List<string> { "rd_materials_proto", "rd_product_eng", "rd_market_intel" }, ScheduleDays = new List<int> { 1, 3, 5, 7 }, CampusStartHour = 16, CampusEndHour = 18, OnlineStartHour = 18, OnlineEndHour = 20, SessionDurationMinutes = 120, RequiredSessions = 6, RequiredMinutes = 720, EnrollmentTuition = 7200f, TuitionPerHour = 600f, EnergyCostPerHour = 11f, ResearchSpeedBonus = 0.20f, ResearchCostReduction = 0.15f, QualityBonus = 8f, StaffTuition = 6500f, StaffDurationDays = 4, StaffPrimarySkillGain = 16, StaffResearchSkillGain = 12, PreferredRole = "ResearchDirector" }
                },
                Materials = new List<ResearchMaterialConfig>
                {
                    new() { MaterialId = "ba:itemname_integratedcircuits", AlternativeMaterialIds = new List<string> { "ba:itemname_coppercladlaminate", "ba:itemname_capacitors", "ba:itemname_transistors", "ba:itemname_resistors" }, CategoryId = "electronics", NameKey = "ba:itemname_integratedcircuits" },
                    new() { MaterialId = "ba:itemname_fabricexpensive", AlternativeMaterialIds = new List<string> { "ba:itemname_fabriccheap" }, CategoryId = "clothing", NameKey = "ba:itemname_fabricexpensive" },
                    new() { MaterialId = "ba:itemname_haircareformula", AlternativeMaterialIds = new List<string> { "ba:itemname_uncutgemscheap", "ba:itemname_uncutgemsexpensive" }, CategoryId = "beauty", NameKey = "ba:itemname_haircareformula" },
                    new() { MaterialId = "ba:itemname_bakingmix", AlternativeMaterialIds = new List<string> { "ba:itemname_flavorsyrup", "ba:itemname_sugar", "ba:itemname_groundcoffeebeans", "ba:itemname_caffeineextract" }, CategoryId = "food_beverage", NameKey = "ba:itemname_bakingmix" },
                    new() { MaterialId = "ba:itemname_glass", AlternativeMaterialIds = new List<string> { "ba:itemname_clay" }, CategoryId = "furniture", NameKey = "ba:itemname_glass" },
                    new() { MaterialId = "ba:itemname_metalwire", AlternativeMaterialIds = new List<string> { "ba:itemname_metalband" }, CategoryId = "home_appliance", NameKey = "ba:itemname_metalwire" },
                    new() { MaterialId = "ba:itemname_plastic", AlternativeMaterialIds = new List<string> { "ba:itemname_metalband" }, CategoryId = "sports", NameKey = "ba:itemname_plastic" },
                    new() { MaterialId = "ba:itemname_battery", AlternativeMaterialIds = new List<string> { "ba:itemname_paper", "ba:itemname_speaker" }, CategoryId = "toys_games", NameKey = "ba:itemname_battery" }
                },
                Balance = new BalanceConfig
                {
                    BaseDailyRP = 18f,
                    MaxStaffEfficiencyMultiplier = 2.5f,
                    MaxEquipmentEfficiencyMultiplier = 2.2f,
                    MarketResearchBaseCost = 50000f,
                    MinApprovalOverallQuality = 60f,
                    MinApprovalTestingScore = 55f,
                    MinApprovalFeasibility = 50f,
                    StaffHiringFeeMultiplier = 3f,
                    LabTiers = new List<LabTierConfig>
                    {
                        new() { Tier = 1, NameKey = "ardl.lab.tier.1", SetupCost = 25000f, DailyUpkeep = 250f, ResearchSlots = 1, ResearcherCapacity = 3, EfficiencyMultiplier = 1.0f, MaxProductTier = 1 },
                        new() { Tier = 2, NameKey = "ardl.lab.tier.2", SetupCost = 100000f, DailyUpkeep = 900f, ResearchSlots = 2, ResearcherCapacity = 8, EfficiencyMultiplier = 1.25f, MaxProductTier = 2 },
                        new() { Tier = 3, NameKey = "ardl.lab.tier.3", SetupCost = 350000f, DailyUpkeep = 2500f, ResearchSlots = 3, ResearcherCapacity = 15, EfficiencyMultiplier = 1.55f, MaxProductTier = 3 },
                        new() { Tier = 4, NameKey = "ardl.lab.tier.4", SetupCost = 1000000f, DailyUpkeep = 7000f, ResearchSlots = 5, ResearcherCapacity = 30, EfficiencyMultiplier = 1.90f, MaxProductTier = 5 }
                    }
                }
            };
        }
    }
}
