#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;

namespace AdvancedRDLab.Services
{
    /// <summary>
    /// Phase 3 Mod-Simulated Competitor AI (explicitly labeled Simulated Competitor per Spec §9.4).
    /// Rival companies manage real cash reserves, pay daily R&D lab upkeep & research costs, open/upgrade
    /// simulated R&D labs, run independent R&D projects, launch competing products & V2+ versions,
    /// react to player launches (Fast Followers), and generate market news & competitive pressure.
    /// </summary>
    public sealed class CompetitorAIService
    {
        private readonly RDConfigDatabase _config;

        public CompetitorAIService(RDConfigDatabase config)
        {
            _config = config;
        }

        public void EnsureCompetitorsInitialized(RDLabSaveData save, int currentGameDay)
        {
            if (save.CompetitorsInitialized && save.Competitors.Count > 0)
                return;

            save.Competitors ??= new List<CompetitorCompanyData>();
            save.CompetitorProjects ??= new List<CompetitorProjectData>();
            save.CompetitorProducts ??= new List<CompetitorProductData>();
            save.CompetitorNews ??= new List<CompetitorNewsItem>();

            save.Competitors.Clear();
            save.Competitors.AddRange(new[]
            {
                new CompetitorCompanyData
                {
                    CompetitorId = "rival_valuespark",
                    DisplayName = "ValueSpark Corp",
                    Archetype = CompetitorArchetype.BudgetInnovator,
                    CashReserve = 140000f,
                    DailyRDBudget = 1100f,
                    RiskTolerance = 0.45f,
                    InnovationLevel = 0.85f,
                    ResearchSpeed = 1.18f,
                    QualityTarget = 66,
                    TargetSegments = new List<CustomerSegment> { CustomerSegment.Budget, CustomerSegment.Mainstream },
                    PreferredCategories = new List<string> { "electronics", "food", "beverages" },
                    BrandStrength = 52f,
                    HasRDLab = true,
                    RDLabTier = 1,
                    RDStaffCount = 2,
                    RDEquipmentLevel = 1,
                    LastDecisionGameDay = currentGameDay
                },
                new CompetitorCompanyData
                {
                    CompetitorId = "rival_aurelia",
                    DisplayName = "Aurelia Atelier",
                    Archetype = CompetitorArchetype.PremiumBrand,
                    CashReserve = 240000f,
                    DailyRDBudget = 2200f,
                    RiskTolerance = 0.30f,
                    InnovationLevel = 1.25f,
                    ResearchSpeed = 0.92f,
                    QualityTarget = 86,
                    TargetSegments = new List<CustomerSegment> { CustomerSegment.Premium, CustomerSegment.Luxury },
                    PreferredCategories = new List<string> { "jewelry", "cosmetics", "clothing" },
                    BrandStrength = 76f,
                    HasRDLab = true,
                    RDLabTier = 2,
                    RDStaffCount = 3,
                    RDEquipmentLevel = 2,
                    LastDecisionGameDay = currentGameDay
                },
                new CompetitorCompanyData
                {
                    CompetitorId = "rival_quicktrend",
                    DisplayName = "QuickTrend Labs",
                    Archetype = CompetitorArchetype.FastFollower,
                    CashReserve = 165000f,
                    DailyRDBudget = 1500f,
                    RiskTolerance = 0.50f,
                    InnovationLevel = 0.95f,
                    ResearchSpeed = 1.25f,
                    QualityTarget = 72,
                    TargetSegments = new List<CustomerSegment> { CustomerSegment.Mainstream, CustomerSegment.Budget },
                    PreferredCategories = new List<string> { "electronics", "clothing", "fitness" },
                    BrandStrength = 58f,
                    HasRDLab = true,
                    RDLabTier = 1,
                    RDStaffCount = 2,
                    RDEquipmentLevel = 1,
                    LastDecisionGameDay = currentGameDay
                },
                new CompetitorCompanyData
                {
                    CompetitorId = "rival_nichecraft",
                    DisplayName = "NicheCraft Studio",
                    Archetype = CompetitorArchetype.NicheSpecialist,
                    CashReserve = 115000f,
                    DailyRDBudget = 1000f,
                    RiskTolerance = 0.40f,
                    InnovationLevel = 1.15f,
                    ResearchSpeed = 1.00f,
                    QualityTarget = 80,
                    TargetSegments = new List<CustomerSegment> { CustomerSegment.Professional, CustomerSegment.Premium },
                    PreferredCategories = new List<string> { "furniture", "fitness", "beverages" },
                    BrandStrength = 60f,
                    HasRDLab = false, // Will invest to open a Simulated R&D Lab once cash/market opportunity aligns
                    RDLabTier = 1,
                    RDStaffCount = 0,
                    RDEquipmentLevel = 0,
                    LastDecisionGameDay = currentGameDay
                },
                new CompetitorCompanyData
                {
                    CompetitorId = "rival_omnicore",
                    DisplayName = "OmniCore Industries",
                    Archetype = CompetitorArchetype.MassMarketLeader,
                    CashReserve = 320000f,
                    DailyRDBudget = 2600f,
                    RiskTolerance = 0.35f,
                    InnovationLevel = 1.05f,
                    ResearchSpeed = 0.95f,
                    QualityTarget = 76,
                    TargetSegments = new List<CustomerSegment> { CustomerSegment.Mainstream, CustomerSegment.Premium },
                    PreferredCategories = new List<string> { "electronics", "furniture", "food" },
                    BrandStrength = 82f,
                    HasRDLab = true,
                    RDLabTier = 2,
                    RDStaffCount = 4,
                    RDEquipmentLevel = 2,
                    LastDecisionGameDay = currentGameDay
                },
                new CompetitorCompanyData
                {
                    CompetitorId = "rival_quantumleap",
                    DisplayName = "QuantumLeap R&D",
                    Archetype = CompetitorArchetype.ExperimentalInnovator,
                    CashReserve = 195000f,
                    DailyRDBudget = 2000f,
                    RiskTolerance = 0.78f,
                    InnovationLevel = 1.40f,
                    ResearchSpeed = 1.10f,
                    QualityTarget = 88,
                    TargetSegments = new List<CustomerSegment> { CustomerSegment.Professional, CustomerSegment.Luxury },
                    PreferredCategories = new List<string> { "electronics", "fitness", "cosmetics" },
                    BrandStrength = 64f,
                    HasRDLab = true,
                    RDLabTier = 2,
                    RDStaffCount = 3,
                    RDEquipmentLevel = 2,
                    LastDecisionGameDay = currentGameDay
                }
            });

            save.CompetitorsInitialized = true;
            save.LastCompetitorTickDay = currentGameDay;
        }

        public List<CompetitorNewsItem> ProcessDailyCompetitors(
            RDLabSaveData save,
            int currentGameDay,
            bool enabled = true,
            float speedMultiplier = 1.0f,
            int maxProjectsPerCompany = 2)
        {
            var generatedNews = new List<CompetitorNewsItem>();
            if (!enabled)
                return generatedNews;

            EnsureCompetitorsInitialized(save, currentGameDay);
            if (save.LastCompetitorTickDay >= currentGameDay)
                return generatedNews;

            save.LastCompetitorTickDay = currentGameDay;
            speedMultiplier = RDFormulas.Clamp(speedMultiplier, 0.25f, 3.0f);

            foreach (var rival in save.Competitors)
            {
                var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, "rival_day", rival.CompetitorId, currentGameDay.ToString());

                // 1. Daily simulated commercial revenue from existing brand & launched products
                var rivalProducts = save.CompetitorProducts.Where(p => p.CompetitorId == rival.CompetitorId).ToList();
                float baseRevenue = 1400f + (rival.BrandStrength * 18f) + rivalProducts.Sum(p => p.Quality * 14f + p.ProductTier * 450f);
                rival.CashReserve += baseRevenue;

                // 2. If rival does not have a Simulated R&D Lab yet, decide whether to invest and open one
                if (!rival.HasRDLab)
                {
                    const float openLabCost = 45000f;
                    if (rival.CashReserve >= openLabCost + 35000f)
                    {
                        rival.CashReserve -= openLabCost;
                        rival.HasRDLab = true;
                        rival.RDLabTier = 1;
                        rival.RDStaffCount = 2;
                        rival.RDEquipmentLevel = 1;
                        rival.LastDecisionGameDay = currentGameDay;
                        AddNews(save, generatedNews, currentGameDay, rival.DisplayName, "ardl.comp.news.opened_lab", string.Empty, string.Empty, 0f, 0f);
                    }
                    continue;
                }

                // 3. Pay real daily R&D Lab upkeep + staff salaries (rivals never research for free!)
                var tierCfg = _config.GetLabTier(rival.RDLabTier);
                float dailyCost = tierCfg.DailyUpkeep + (rival.RDStaffCount * 220f);
                rival.CashReserve -= dailyCost;

                // 4. Consider upgrading Simulated R&D Lab Tier
                if (rival.RDLabTier < 4)
                {
                    var nextTier = _config.GetLabTier(rival.RDLabTier + 1);
                    if (rival.CashReserve >= nextTier.SetupCost + 60000f && rng.NextDouble() < 0.15)
                    {
                        rival.CashReserve -= nextTier.SetupCost;
                        rival.RDLabTier++;
                        rival.RDStaffCount = Math.Min(nextTier.ResearcherCapacity, rival.RDStaffCount + 1);
                        rival.RDEquipmentLevel = Math.Min(4, rival.RDEquipmentLevel + 1);
                        rival.LastDecisionGameDay = currentGameDay;
                        AddNews(save, generatedNews, currentGameDay, rival.DisplayName, "ardl.comp.news.upgraded_lab", $"Tier {rival.RDLabTier}", string.Empty, 0f, 0f);
                    }
                }

                // 5. Advance active rival R&D projects
                var activeProjects = save.CompetitorProjects
                    .Where(p => p.IsActive && p.CompetitorId == rival.CompetitorId)
                    .ToList();

                foreach (var proj in activeProjects)
                {
                    float projectDailyCost = Math.Min(rival.DailyRDBudget, 650f * proj.ProductTier);
                    if (rival.CashReserve < projectDailyCost)
                        continue; // Cannot advance without funds

                    rival.CashReserve -= projectDailyCost;
                    proj.CostSpent += projectDailyCost;

                    float dailyRp = (7.5f + rival.RDStaffCount * 3.8f + rival.RDEquipmentLevel * 2.5f) * rival.ResearchSpeed * speedMultiplier;
                    proj.ProgressRP += dailyRp;

                    if (proj.ProgressRP >= proj.RequiredRP)
                    {
                        // Check prototype/breakthrough failure risk (Experimental Innovators fail more often!)
                        float failChance = rival.Archetype == CompetitorArchetype.ExperimentalInnovator ? 0.22f : 0.08f;
                        if (rng.NextDouble() < failChance)
                        {
                            proj.ProgressRP *= 0.65f; // Setback requiring extra research
                            continue;
                        }

                        LaunchCompetitorProduct(save, generatedNews, rival, proj, currentGameDay, rng);
                    }
                }

                // 6. Start a new rival R&D project if slots & cash allow
                int currentActiveCount = save.CompetitorProjects.Count(p => p.IsActive && p.CompetitorId == rival.CompetitorId);
                int maxSlots = Math.Min(maxProjectsPerCompany, tierCfg.ResearchSlots);
                if (currentActiveCount < maxSlots && rival.CashReserve >= 25000f)
                {
                    StartNewCompetitorProject(save, rival, currentGameDay, rng);
                }
            }

            if (save.CompetitorNews.Count > 30)
                save.CompetitorNews.RemoveRange(30, save.CompetitorNews.Count - 30);

            return generatedNews;
        }

        public float GetCategoryCompetitivePressure(RDLabSaveData save, string categoryId)
        {
            if (save.CompetitorProducts == null || save.CompetitorProducts.Count == 0)
                return 0f;

            var matching = save.CompetitorProducts
                .Where(p => string.Equals(p.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matching.Count == 0)
                return 0f;

            float pressure = matching.Sum(p => (p.Quality / 100f) * 8f + p.ProductTier * 2f);
            return RDFormulas.Clamp(pressure, 0f, 35f);
        }

        private void StartNewCompetitorProject(RDLabSaveData save, CompetitorCompanyData rival, int currentGameDay, Random rng)
        {
            string categoryId = rival.PreferredCategories.Count > 0
                ? rival.PreferredCategories[rng.Next(rival.PreferredCategories.Count)]
                : _config.Categories[rng.Next(_config.Categories.Count)].CategoryId;

            CustomerSegment segment = rival.TargetSegments.Count > 0
                ? rival.TargetSegments[rng.Next(rival.TargetSegments.Count)]
                : CustomerSegment.Mainstream;

            // Fast Followers actively copy/compete in categories where the player has launched products!
            if (rival.Archetype == CompetitorArchetype.FastFollower && save.Products.Count > 0 && rng.NextDouble() < 0.70)
            {
                var playerProd = save.Products[rng.Next(save.Products.Count)];
                categoryId = playerProd.CategoryId;
                segment = playerProd.TargetSegment;
            }

            // Check if upgrading one of rival's own existing products to V2+
            var existingRivalProd = save.CompetitorProducts
                .Where(p => p.CompetitorId == rival.CompetitorId && p.Version < 4 && (currentGameDay - p.LaunchDay) >= 10)
                .OrderByDescending(p => p.Quality)
                .FirstOrDefault();

            int version = 1;
            string? parentId = null;
            string productName;
            int productTier = Math.Min(rival.RDLabTier + 1, 5);
            productTier = Math.Max(1, Math.Min(productTier, rng.Next(1, rival.RDLabTier + 2)));

            if (existingRivalProd != null && rng.NextDouble() < 0.35)
            {
                categoryId = existingRivalProd.CategoryId;
                segment = existingRivalProd.TargetSegment;
                version = existingRivalProd.Version + 1;
                parentId = existingRivalProd.ProductId;
                productTier = Math.Min(5, Math.Max(existingRivalProd.ProductTier, rival.RDLabTier));
                productName = $"{existingRivalProd.ProductName.Split(' ')[0]} Gen {version}";
            }
            else
            {
                var catCfg = _config.GetCategory(categoryId);
                string[] tags = { "Alpha", "Prime", "Core", "Edge", "Plus", "Pro", "Nova", "Ultra", "One", "Apex" };
                string shortBrand = rival.DisplayName.Split(' ')[0];
                productName = $"{shortBrand} {tags[rng.Next(tags.Length)]} {catCfg.CategoryId.Substring(0, Math.Min(4, catCfg.CategoryId.Length)).ToUpperInvariant()}";
            }

            var tierCfg = _config.GetProductTier(productTier);
            float rivalTierBaseBudget = productTier switch
            {
                1 => 8000f,
                2 => 22000f,
                3 => 55000f,
                4 => 130000f,
                _ => 300000f
            };
            float startBudget = Math.Min(tierCfg.BaseProjectBudget, rivalTierBaseBudget) * 0.6f;
            if (rival.CashReserve < startBudget)
                return;

            rival.CashReserve -= startBudget;
            var proj = new CompetitorProjectData
            {
                ProjectId = IdGenerator.NextId(save, "cproj"),
                CompetitorId = rival.CompetitorId,
                ProductName = productName,
                CategoryId = categoryId,
                ProductTier = productTier,
                TargetSegment = segment,
                ProgressRP = 0f,
                RequiredRP = version > 1 ? tierCfg.RequiredRP * 0.85f : tierCfg.RequiredRP,
                Budget = startBudget,
                CostSpent = startBudget,
                StartedAtGameDay = currentGameDay,
                IsActive = true,
                Version = version,
                ParentProductId = parentId
            };

            save.CompetitorProjects.Add(proj);
            rival.ActiveProjectIds.Add(proj.ProjectId);
            rival.LastDecisionGameDay = currentGameDay;
        }

        private void LaunchCompetitorProduct(
            RDLabSaveData save,
            List<CompetitorNewsItem> generatedNews,
            CompetitorCompanyData rival,
            CompetitorProjectData proj,
            int currentGameDay,
            Random rng)
        {
            proj.IsActive = false;
            rival.ActiveProjectIds.Remove(proj.ProjectId);

            var cat = _config.GetCategory(proj.CategoryId);
            var tierCfg = _config.GetProductTier(proj.ProductTier);

            float quality = RDFormulas.Clamp(
                rival.QualityTarget + (proj.ProductTier * 3.5f) + ((proj.Version - 1) * 4f) + rng.Next(-6, 8),
                50f,
                99f);

            float priceFactor = rival.Archetype switch
            {
                CompetitorArchetype.BudgetInnovator => 0.82f,
                CompetitorArchetype.PremiumBrand => 1.28f,
                CompetitorArchetype.ExperimentalInnovator => 1.20f,
                _ => 1.0f
            };
            float retailPrice = (float)Math.Round(cat.BaseRetailPrice * tierCfg.PriceMultiplier * priceFactor, 2);

            var prod = new CompetitorProductData
            {
                ProductId = IdGenerator.NextId(save, "cprod"),
                CompetitorId = rival.CompetitorId,
                CompetitorName = rival.DisplayName,
                ProductName = proj.ProductName,
                CategoryId = proj.CategoryId,
                ProductTier = proj.ProductTier,
                TargetSegment = proj.TargetSegment,
                Quality = (float)Math.Round(quality, 1),
                RetailPrice = retailPrice,
                LaunchDay = currentGameDay,
                Version = proj.Version,
                MarketShareImpact = (float)Math.Round(RDFormulas.Clamp(quality * 0.14f, 4f, 18f), 1)
            };

            save.CompetitorProducts.Insert(0, prod);
            rival.LaunchedProductIds.Add(prod.ProductId);
            rival.BrandStrength = RDFormulas.Clamp(rival.BrandStrength + 1.5f, 20f, 100f);

            rival.MarketShareByCategory.TryGetValue(proj.CategoryId, out float currentShare);
            rival.MarketShareByCategory[proj.CategoryId] = RDFormulas.Clamp(currentShare + prod.MarketShareImpact * 0.5f, 0f, 45f);

            string headlineKey = proj.Version > 1 ? "ardl.comp.news.launched_v2" : "ardl.comp.news.launched";
            AddNews(save, generatedNews, currentGameDay, rival.DisplayName, headlineKey, prod.ProductName, prod.CategoryId, prod.Quality, prod.RetailPrice);
        }

        private static void AddNews(
            RDLabSaveData save,
            List<CompetitorNewsItem> generatedNews,
            int gameDay,
            string competitorName,
            string headlineKey,
            string productName,
            string categoryId,
            float quality,
            float price)
        {
            var item = new CompetitorNewsItem
            {
                NewsId = IdGenerator.NextId(save, "news"),
                GameDay = gameDay,
                CompetitorName = competitorName,
                HeadlineKey = headlineKey,
                ProductName = productName,
                CategoryId = categoryId,
                Quality = quality,
                Price = price
            };
            save.CompetitorNews.Insert(0, item);
            generatedNews.Add(item);
        }
    }
}
