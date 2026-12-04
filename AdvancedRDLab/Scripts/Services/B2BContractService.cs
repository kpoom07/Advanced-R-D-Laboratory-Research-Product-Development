#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;

namespace AdvancedRDLab.Services
{
    public sealed class B2BDailySummary
    {
        public int NewOffersCount { get; set; }
        public float RoyaltiesPaidTotal { get; set; }
        public int CompletedLicensesCount { get; set; }
        public int ExpiredOffersCount { get; set; }
    }

    /// <summary>
    /// Handles Competitor B2B Wholesale Orders (OEM bulk supply from player's R&D / Factory)
    /// and Product Licensing Agreements (upfront fee + daily royalties from simulated rival sales).
    /// </summary>
    public sealed class B2BContractService
    {
        private readonly RDConfigDatabase _config;
        private readonly IGameEconomyAdapter _economy;

        public B2BContractService(RDConfigDatabase config, IGameEconomyAdapter economy)
        {
            _config = config;
            _economy = economy;
        }

        public static bool IsRevenueTransaction(FinanceTransactionType type)
        {
            return type == FinanceTransactionType.B2BWholesaleRevenue ||
                   type == FinanceTransactionType.LicensingUpfrontRevenue ||
                   type == FinanceTransactionType.LicensingRoyaltyRevenue;
        }

        public List<CompetitorB2BOffer> GetPendingOffers(RDLabSaveData save)
        {
            save.B2BOffers ??= new List<CompetitorB2BOffer>();
            return save.B2BOffers
                .Where(o => o.Status == B2BOfferStatus.Pending)
                .OrderByDescending(o => o.GameDayCreated)
                .ToList();
        }

        public List<CompetitorB2BOffer> GetActiveLicenses(RDLabSaveData save)
        {
            save.B2BOffers ??= new List<CompetitorB2BOffer>();
            return save.B2BOffers
                .Where(o => o.OfferType == B2BOfferType.ProductLicense &&
                            o.Status == B2BOfferStatus.Accepted &&
                            o.DaysRemaining > 0)
                .OrderByDescending(o => o.AcceptedGameDay)
                .ToList();
        }

        public B2BDailySummary ProcessDailyB2B(RDLabSaveData save, int currentGameDay, bool enabled = true)
        {
            var summary = new B2BDailySummary();
            save.B2BOffers ??= new List<CompetitorB2BOffer>();

            if (!enabled)
                return summary;

            // 1. Expire old pending offers
            foreach (var offer in save.B2BOffers.Where(o => o.Status == B2BOfferStatus.Pending))
            {
                if (currentGameDay > offer.ExpiresAtGameDay)
                {
                    offer.Status = B2BOfferStatus.Expired;
                    summary.ExpiredOffersCount++;
                }
            }

            // 2. Pay daily royalties on active licensing agreements
            foreach (var lic in save.B2BOffers.Where(o =>
                         o.OfferType == B2BOfferType.ProductLicense &&
                         o.Status == B2BOfferStatus.Accepted &&
                         o.DaysRemaining > 0))
            {
                if (_economy.TryAddMoney(lic.DailyRoyalty, "ardl_license_royalty", currentGameDay, showNotification: false))
                {
                    lic.TotalRoyaltiesPaid = (float)Math.Round(lic.TotalRoyaltiesPaid + lic.DailyRoyalty, 2);
                    summary.RoyaltiesPaidTotal += lic.DailyRoyalty;
                    RDLabManager.RecordFinance(
                        save,
                        FinanceTransactionType.LicensingRoyaltyRevenue,
                        lic.DailyRoyalty,
                        currentGameDay,
                        lic.OfferId,
                        $"{lic.CompetitorName} · {lic.ProductName}");
                }

                lic.DaysRemaining--;
                if (lic.DaysRemaining <= 0)
                {
                    lic.Status = B2BOfferStatus.Completed;
                    summary.CompletedLicensesCount++;
                }
            }

            // 3. Generate new B2B Wholesale / Licensing offers from rival companies for player's launched products
            if (save.Products.Count > 0 && save.Competitors.Count > 0)
            {
                int pendingCount = save.B2BOffers.Count(o => o.Status == B2BOfferStatus.Pending);
                if (pendingCount < 4)
                {
                    var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, "b2b_daily", currentGameDay.ToString());
                    double spawnChance = pendingCount == 0 ? 0.85 : 0.45;
                    if (rng.NextDouble() < spawnChance)
                    {
                        var created = TryCreateOffer(save, currentGameDay, rng);
                        if (created != null)
                        {
                            save.B2BOffers.Insert(0, created);
                            summary.NewOffersCount++;
                        }
                    }
                }
            }

            // Trim old closed offers to keep save lightweight
            if (save.B2BOffers.Count > 40)
            {
                var toKeep = save.B2BOffers
                    .Where(o => o.Status == B2BOfferStatus.Pending || o.Status == B2BOfferStatus.Accepted)
                    .ToList();
                var closed = save.B2BOffers
                    .Where(o => o.Status != B2BOfferStatus.Pending && o.Status != B2BOfferStatus.Accepted)
                    .Take(Math.Max(0, 40 - toKeep.Count))
                    .ToList();
                save.B2BOffers = toKeep.Concat(closed).ToList();
            }

            return summary;
        }

        public ActionResult AcceptOffer(RDLabSaveData save, string offerId, int currentGameDay)
        {
            save.B2BOffers ??= new List<CompetitorB2BOffer>();
            var offer = save.B2BOffers.FirstOrDefault(o => o.OfferId == offerId);
            if (offer == null || offer.Status != B2BOfferStatus.Pending)
                return ActionResult.Fail("ardl.b2b.err.offer_not_found");

            if (currentGameDay > offer.ExpiresAtGameDay)
            {
                offer.Status = B2BOfferStatus.Expired;
                return ActionResult.Fail("ardl.b2b.err.offer_expired");
            }

            if (offer.OfferType == B2BOfferType.WholesaleOrder)
            {
                if (!_economy.TryAddMoney(offer.NetProfit, "ardl_b2b_wholesale", currentGameDay, showNotification: true))
                    return ActionResult.Fail("ardl.b2b.err.payment_failed");

                offer.Status = B2BOfferStatus.Completed;
                offer.AcceptedGameDay = currentGameDay;

                RDLabManager.RecordFinance(
                    save,
                    FinanceTransactionType.B2BWholesaleRevenue,
                    offer.NetProfit,
                    currentGameDay,
                    offer.OfferId,
                    $"{offer.CompetitorName} · {offer.Quantity:N0}x {offer.ProductName}");

                AddB2BNews(save, currentGameDay, offer.CompetitorName, "ardl.comp.news.b2b_wholesale", offer.ProductName, offer.ProductQuality, offer.NetProfit);
                return ActionResult.Ok("ardl.b2b.msg.wholesale_accepted", offer);
            }
            else
            {
                if (!_economy.TryAddMoney(offer.UpfrontFee, "ardl_license_upfront", currentGameDay, showNotification: true))
                    return ActionResult.Fail("ardl.b2b.err.payment_failed");

                offer.Status = B2BOfferStatus.Accepted;
                offer.AcceptedGameDay = currentGameDay;
                offer.DaysRemaining = offer.DurationDays;

                RDLabManager.RecordFinance(
                    save,
                    FinanceTransactionType.LicensingUpfrontRevenue,
                    offer.UpfrontFee,
                    currentGameDay,
                    offer.OfferId,
                    $"{offer.CompetitorName} · {offer.ProductName} ({offer.DurationDays}d)");

                AddB2BNews(save, currentGameDay, offer.CompetitorName, "ardl.comp.news.b2b_license", offer.ProductName, offer.ProductQuality, offer.UpfrontFee);
                return ActionResult.Ok("ardl.b2b.msg.license_accepted", offer);
            }
        }

        public ActionResult RejectOffer(RDLabSaveData save, string offerId)
        {
            save.B2BOffers ??= new List<CompetitorB2BOffer>();
            var offer = save.B2BOffers.FirstOrDefault(o => o.OfferId == offerId && o.Status == B2BOfferStatus.Pending);
            if (offer == null)
                return ActionResult.Fail("ardl.b2b.err.offer_not_found");

            offer.Status = B2BOfferStatus.Rejected;
            return ActionResult.Ok("ardl.b2b.msg.offer_rejected");
        }

        private CompetitorB2BOffer? TryCreateOffer(RDLabSaveData save, int currentGameDay, Random rng)
        {
            var product = save.Products[rng.Next(save.Products.Count)];
            var rival = save.Competitors[rng.Next(save.Competitors.Count)];

            bool hasActiveLicenseSamePair = save.B2BOffers.Any(o =>
                o.OfferType == B2BOfferType.ProductLicense &&
                (o.Status == B2BOfferStatus.Pending || o.Status == B2BOfferStatus.Accepted) &&
                o.CompetitorId == rival.CompetitorId &&
                o.ProductId == product.ProductId);

            bool isLicense = !hasActiveLicenseSamePair && rng.NextDouble() < 0.45;
            float qualityFactor = RDFormulas.Clamp(0.75f + (product.Quality / 125f) + (product.MarketFit / 250f), 0.85f, 1.95f);

            if (!isLicense)
            {
                int baseQty = product.ProductTier switch
                {
                    1 => rng.Next(350, 700),
                    2 => rng.Next(600, 1200),
                    3 => rng.Next(1000, 2000),
                    4 => rng.Next(1500, 3000),
                    _ => rng.Next(2200, 4200)
                };

                float baseUnit = Math.Max(product.ProductionCost * 1.45f, product.RecommendedRetailPrice * 0.72f);
                float unitPrice = (float)Math.Round(baseUnit * RDFormulas.Clamp(0.92f + (product.Quality / 250f), 0.95f, 1.35f), 2);
                float gross = (float)Math.Round(baseQty * unitPrice, 0);
                // Factory OEM manufacturing cost is ~65% of standard wholesale production cost
                float fulfillmentCost = (float)Math.Round(baseQty * product.ProductionCost * 0.65f, 0);
                float netProfit = Math.Max(1000f, gross - fulfillmentCost);

                return new CompetitorB2BOffer
                {
                    OfferId = IdGenerator.NextId(save, "b2b"),
                    OfferType = B2BOfferType.WholesaleOrder,
                    Status = B2BOfferStatus.Pending,
                    CompetitorId = rival.CompetitorId,
                    CompetitorName = rival.DisplayName,
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    ProductTier = product.ProductTier,
                    ProductQuality = product.Quality,
                    GameDayCreated = currentGameDay,
                    ExpiresAtGameDay = currentGameDay + 5,
                    Quantity = baseQty,
                    UnitPrice = unitPrice,
                    GrossRevenue = gross,
                    FulfillmentCost = fulfillmentCost,
                    NetProfit = netProfit
                };
            }
            else
            {
                float tierBaseUpfront = product.ProductTier switch
                {
                    1 => 55000f,
                    2 => 175000f,
                    3 => 520000f,
                    4 => 1400000f,
                    _ => 3500000f
                };

                int durationDays = rng.Next(14, 29);
                float upfront = (float)Math.Round(tierBaseUpfront * qualityFactor * (0.90f + (float)rng.NextDouble() * 0.25f), 0);
                float dailyRoyalty = (float)Math.Round(upfront * (0.075f + (float)rng.NextDouble() * 0.03f), 0);

                return new CompetitorB2BOffer
                {
                    OfferId = IdGenerator.NextId(save, "lic"),
                    OfferType = B2BOfferType.ProductLicense,
                    Status = B2BOfferStatus.Pending,
                    CompetitorId = rival.CompetitorId,
                    CompetitorName = rival.DisplayName,
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    ProductTier = product.ProductTier,
                    ProductQuality = product.Quality,
                    GameDayCreated = currentGameDay,
                    ExpiresAtGameDay = currentGameDay + 6,
                    UpfrontFee = upfront,
                    DailyRoyalty = dailyRoyalty,
                    DurationDays = durationDays,
                    DaysRemaining = durationDays,
                    TotalRoyaltiesPaid = 0f
                };
            }
        }

        private static void AddB2BNews(
            RDLabSaveData save,
            int day,
            string competitorName,
            string headlineKey,
            string productName,
            float quality,
            float dealValue)
        {
            save.CompetitorNews ??= new List<CompetitorNewsItem>();
            save.CompetitorNews.Insert(0, new CompetitorNewsItem
            {
                NewsId = IdGenerator.NextId(save, "news"),
                GameDay = day,
                CompetitorName = competitorName,
                HeadlineKey = headlineKey,
                ProductName = productName,
                Quality = quality,
                Price = dealValue
            });

            if (save.CompetitorNews.Count > 30)
                save.CompetitorNews.RemoveRange(30, save.CompetitorNews.Count - 30);
        }
    }
}
