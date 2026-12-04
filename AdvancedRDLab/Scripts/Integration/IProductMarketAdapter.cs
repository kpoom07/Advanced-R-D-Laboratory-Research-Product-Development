#nullable enable
using System.Collections.Generic;
using AdvancedRDLab.Models;

namespace AdvancedRDLab.Integration
{
    public sealed class ProductRegistrationResult
    {
        public bool Success { get; set; }
        public ProductIntegrationMode Mode { get; set; } = ProductIntegrationMode.VirtualProduct;
        public ProductLaunchStatus LaunchStatus { get; set; } = ProductLaunchStatus.AwaitingMarketIntegration;
        public string? GameProductReference { get; set; }
        public string? FactoryRecipeId { get; set; }
        public string? FactoryWorkstationType { get; set; }
        public string MessageKey { get; set; } = string.Empty;
        public List<string> CompatibleBusinessTypes { get; set; } = new();
    }

    public sealed class StoreCompatibilityInfo
    {
        public string AddressKey { get; set; } = string.Empty;
        public string BusinessName { get; set; } = string.Empty;
        public string BusinessTypeName { get; set; } = string.Empty;
        public int StockCount { get; set; }
        public float CurrentRetailPrice { get; set; }
        public int TotalUnitsSold { get; set; }
        public float TotalRevenue { get; set; }
    }

    public sealed class ProductSalesSummary
    {
        public string ProductId { get; set; } = string.Empty;
        public int CompatibleStoreCount { get; set; }
        public int TotalStock { get; set; }
        public int TotalUnitsSold { get; set; }
        public float TotalRevenue { get; set; }
        public float TotalWholesaleCost { get; set; }
        public List<StoreCompatibilityInfo> Stores { get; set; } = new();
    }

    public interface IProductMarketAdapter
    {
        bool IsAvailable { get; }
        bool CanRegisterCustomProduct { get; }
        ProductRegistrationResult RegisterProduct(ProductDefinition product);
        void ReRegisterAllProducts(IReadOnlyList<ProductDefinition> products);
        void UnregisterAll();
        ProductSalesSummary GetSalesSummary(string productId);
        bool TrySetRetailPrice(string addressKey, string productId, float newPrice);
    }

    /// <summary>
    /// Honest virtual fallback adapter (used in unit tests or if game APIs are unavailable).
    /// </summary>
    public sealed class VirtualProductMarketAdapter : IProductMarketAdapter
    {
        public bool IsAvailable => false;
        public bool CanRegisterCustomProduct => false;

        public ProductRegistrationResult RegisterProduct(ProductDefinition product)
        {
            return new ProductRegistrationResult
            {
                Success = true,
                Mode = ProductIntegrationMode.VirtualProduct,
                LaunchStatus = ProductLaunchStatus.AwaitingMarketIntegration,
                GameProductReference = null,
                MessageKey = "ardl.product.status.awaiting_market"
            };
        }

        public void ReRegisterAllProducts(IReadOnlyList<ProductDefinition> products) { }
        public void UnregisterAll() { }
        public ProductSalesSummary GetSalesSummary(string productId) => new() { ProductId = productId };
        public bool TrySetRetailPrice(string addressKey, string productId, float newPrice) => false;
    }
}
