#nullable enable
using System;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    [Serializable]
    public sealed class CompetitorB2BOffer
    {
        [JsonProperty("offerId")] public string OfferId { get; set; } = string.Empty;
        [JsonProperty("offerType")] public B2BOfferType OfferType { get; set; }
        [JsonProperty("status")] public B2BOfferStatus Status { get; set; } = B2BOfferStatus.Pending;

        [JsonProperty("competitorId")] public string CompetitorId { get; set; } = string.Empty;
        [JsonProperty("competitorName")] public string CompetitorName { get; set; } = string.Empty;

        [JsonProperty("productId")] public string ProductId { get; set; } = string.Empty;
        [JsonProperty("productName")] public string ProductName { get; set; } = string.Empty;
        [JsonProperty("productTier")] public int ProductTier { get; set; } = 1;
        [JsonProperty("productQuality")] public float ProductQuality { get; set; }

        [JsonProperty("gameDayCreated")] public int GameDayCreated { get; set; }
        [JsonProperty("expiresAtGameDay")] public int ExpiresAtGameDay { get; set; }
        [JsonProperty("acceptedGameDay")] public int AcceptedGameDay { get; set; }

        // Wholesale Order fields
        [JsonProperty("quantity")] public int Quantity { get; set; }
        [JsonProperty("unitPrice")] public float UnitPrice { get; set; }
        [JsonProperty("grossRevenue")] public float GrossRevenue { get; set; }
        [JsonProperty("fulfillmentCost")] public float FulfillmentCost { get; set; }
        [JsonProperty("netProfit")] public float NetProfit { get; set; }

        // Product Licensing fields
        [JsonProperty("upfrontFee")] public float UpfrontFee { get; set; }
        [JsonProperty("dailyRoyalty")] public float DailyRoyalty { get; set; }
        [JsonProperty("durationDays")] public int DurationDays { get; set; }
        [JsonProperty("daysRemaining")] public int DaysRemaining { get; set; }
        [JsonProperty("totalRoyaltiesPaid")] public float TotalRoyaltiesPaid { get; set; }
    }
}
