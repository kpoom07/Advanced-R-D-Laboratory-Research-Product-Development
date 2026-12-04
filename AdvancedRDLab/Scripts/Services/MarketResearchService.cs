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
    /// Simulated, deterministic Market Research service.
    /// Results are seeded by SaveSeed + Category + Segment + 7-day Market Window so opening/reopening UI
    /// produces identical results, while market trends evolve naturally over game weeks.
    /// Having an active Market Analyst in the lab is required for high-confidence, accurate insights.
    /// </summary>
    public sealed class MarketResearchService
    {
        private readonly RDConfigDatabase _config;

        public MarketResearchService(RDConfigDatabase config)
        {
            _config = config;
        }

        public MarketResearchReport RunMarketResearch(
            RDLabSaveData save,
            string categoryId,
            CustomerSegment segment,
            int currentGameDay,
            IReadOnlyList<ResearcherData> labStaff,
            float costSpent)
        {
            var cat = _config.GetCategory(categoryId);
            int marketWindow = Math.Max(0, currentGameDay / 7);
            var rng = IdGenerator.CreateDeterministicRandom(
                save.SaveSeed,
                "market_research",
                cat.CategoryId,
                segment.ToString(),
                marketWindow.ToString());

            var analysts = labStaff
                .Where(s => s.Role == ResearcherRole.MarketAnalyst)
                .ToList();

            bool hasAnalyst = analysts.Count > 0;
            int bestAnalystSkill = hasAnalyst
                ? analysts.Max(s => s.Skills.MarketAnalysis)
                : 0;
            int teamBonus = analysts.Count > 1 ? Math.Min(10, (analysts.Count - 1) * 4) : 0;

            int trueDemand = rng.Next(38, 92);
            float rivalPressure = save.CompetitorProducts != null
                ? RDFormulas.Clamp(save.CompetitorProducts
                    .Where(p => string.Equals(p.CategoryId, cat.CategoryId, StringComparison.OrdinalIgnoreCase))
                    .Sum(p => (p.Quality / 100f) * 6f + p.ProductTier * 1.5f), 0f, 28f)
                : 0f;
            int trueCompetition = (int)RDFormulas.Clamp(rng.Next(25, 78) + rivalPressure, 20f, 98f);
            int trueOpportunity = (int)RDFormulas.Clamp(trueDemand - (trueCompetition * 0.45f) + 28f, 15f, 98f);

            float segMult = segment switch
            {
                CustomerSegment.Budget => 0.72f,
                CustomerSegment.Mainstream => 1.0f,
                CustomerSegment.Premium => 1.45f,
                CustomerSegment.Luxury => 2.15f,
                CustomerSegment.Professional => 1.65f,
                _ => 1.0f
            };

            float midPrice = cat.BaseRetailPrice * segMult * (0.90f + (float)rng.NextDouble() * 0.25f);
            string truePreference = cat.SuggestedFeatures.Count > 0
                ? cat.SuggestedFeatures[rng.Next(cat.SuggestedFeatures.Count)]
                : "Quality";

            int demand;
            int competition;
            int opportunity;
            int confidence;
            float minPrice;
            float maxPrice;
            string preference;

            var uniBuffs = UniversityService.ComputeBuffs(save, _config);
            if (hasAnalyst)
            {
                // Skilled Market Analyst: tight accurate range, high confidence, reveals exact consumer preference
                demand = trueDemand;
                competition = trueCompetition;
                opportunity = trueOpportunity;
                confidence = (int)RDFormulas.Clamp(62f + (bestAnalystSkill * 0.34f) + teamBonus + uniBuffs.MarketConfidenceBonus + rng.Next(-2, 4), 65f, 99f);
                minPrice = (float)Math.Round(midPrice * 0.86f, 2);
                maxPrice = (float)Math.Round(midPrice * 1.14f, 2);
                preference = truePreference;
            }
            else
            {
                // No Market Analyst: rough noisy estimate, low confidence, wide price band, unclear preference
                demand = (int)RDFormulas.Clamp(trueDemand + rng.Next(-22, 23), 15f, 95f);
                competition = (int)RDFormulas.Clamp(trueCompetition + rng.Next(-22, 23), 15f, 95f);
                opportunity = (int)RDFormulas.Clamp(trueOpportunity - rng.Next(8, 20), 10f, 70f);
                confidence = (int)RDFormulas.Clamp(22 + uniBuffs.MarketConfidenceBonus + rng.Next(0, 14), 20f, 55f);
                minPrice = (float)Math.Round(midPrice * 0.62f, 2);
                maxPrice = (float)Math.Round(midPrice * 1.42f, 2);
                preference = "?";
            }

            var report = new MarketResearchReport
            {
                ReportId = IdGenerator.NextId(save, "mr"),
                CategoryId = cat.CategoryId,
                Segment = segment,
                GameDay = currentGameDay,
                EstimatedDemand = demand,
                Competition = competition,
                ExpectedMinPrice = minPrice,
                ExpectedMaxPrice = maxPrice,
                MarketOpportunity = opportunity,
                ConsumerPreference = preference,
                Confidence = confidence,
                CostSpent = costSpent,
                UsedMarketAnalyst = hasAnalyst,
                AnalystSkillUsed = bestAnalystSkill
            };

            save.MarketResearchReports.Insert(0, report);
            if (save.MarketResearchReports.Count > 25)
                save.MarketResearchReports.RemoveRange(25, save.MarketResearchReports.Count - 25);

            return report;
        }
    }
}
