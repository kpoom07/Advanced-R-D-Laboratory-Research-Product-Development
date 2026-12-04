#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdvancedRDLab.Models;
using AdvancedRDLab.Services;
using AdvancedRDLab.Utilities;
using BigAmbitions.Factories;
using BigAmbitions.Factories.Recipes;
using BigAmbitions.Factories.Workstations;
using BigAmbitions.Items;
using Buildings;
using Helpers;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Phase 2 Native Product Integration Adapter.
    /// Registers R&D products into Big Ambitions' ItemsGetter, compatible BusinessTypes, ShowcaseShelves,
    /// ImportExportSettings, and ProductMarketHelper — and reads real Inventory, Pricing, and Sales
    /// directly from BuildingRegistration.orderHistory without ever faking revenue.
    /// </summary>
    public sealed class GameProductAdapter : IProductMarketAdapter
    {
        private static readonly FieldInfo? DefaultMarketPriceField =
            typeof(Item).GetField("defaultMarketPrice", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly Dictionary<string, string[]> CategoryKeywords = new(StringComparer.OrdinalIgnoreCase)
        {
            ["electronics"] = new[] { "smartphone", "headphone", "laptop", "smartwatch", "speaker", "electronic", "tv", "console" },
            ["clothing"] = new[] { "dress", "shirt", "jacket", "shoe", "jeans", "clothing", "sneaker", "hat" },
            ["beauty"] = new[] { "perfume", "makeup", "cosmetic", "lipstick", "jewelry", "watch", "gift" },
            ["food_beverage"] = new[] { "coffee", "soda", "energy", "burger", "donut", "salad", "pizza", "cake", "wine" },
            ["furniture"] = new[] { "chair", "table", "sofa", "lamp", "desk", "gift" },
            ["home_appliance"] = new[] { "appliance", "microwave", "blender", "vacuum", "toaster", "coffee", "electronic" },
            ["sports"] = new[] { "sport", "dumbbell", "yoga", "shoe", "sneaker", "energy", "gift" },
            ["toys_games"] = new[] { "gift", "toy", "game", "book", "flower" },
        };

        private readonly HashSet<string> _registeredProductIds = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Item, string[]> _originalShelfShowcase = new();
        private readonly Dictionary<BusinessType, BusinessProduct[]> _originalBusinessProducts = new();
        private readonly List<(ImportExportSettings Settings, string ItemName)> _addedImporterEntries = new();
        private readonly List<(FactoryWorkstation Workstation, Recipe Recipe)> _addedFactoryRecipes = new();

        public bool IsAvailable => SaveGameManager.Current != null && ItemsGetter.AllItems != null;
        public bool CanRegisterCustomProduct => IsAvailable;

        public ProductRegistrationResult RegisterProduct(ProductDefinition product)
        {
            if (!IsAvailable)
            {
                return new ProductRegistrationResult
                {
                    Success = true,
                    Mode = ProductIntegrationMode.VirtualProduct,
                    LaunchStatus = ProductLaunchStatus.AwaitingMarketIntegration,
                    MessageKey = "ardl.product.status.awaiting_market"
                };
            }

            try
            {
                var templateItem = ResolveTemplateRetailItem(product.CategoryId);
                if (templateItem == null)
                {
                    ModLogger.Warn($"No Vanilla RetailProduct template found for category '{product.CategoryId}'; falling back to VirtualProduct.");
                    return new ProductRegistrationResult
                    {
                        Success = true,
                        Mode = ProductIntegrationMode.VirtualProduct,
                        LaunchStatus = ProductLaunchStatus.AwaitingMarketIntegration,
                        MessageKey = "ardl.product.status.awaiting_market"
                    };
                }

                // Avoid duplicate registration
                Item? nativeItem = ItemsGetter.GetByName(product.ProductId, suppressError: true);
                if (nativeItem == null)
                {
                    nativeItem = UnityEngine.Object.Instantiate(templateItem);
                    nativeItem.name = product.ProductId;
                    nativeItem.itemName = product.ProductId;
                    nativeItem.type = ItemType.RetailProduct;
                    nativeItem.wholesalePrice = Math.Max(1f, product.ProductionCost);
                    DefaultMarketPriceField?.SetValue(nativeItem, Math.Max(2f, product.RecommendedRetailPrice));
                    nativeItem.productSalesRatio = RDFormulas.Clamp(0.40f + (product.Quality / 160f), 0.40f, 1.0f);
                    nativeItem.isADemandedProduct = true;
                    nativeItem.showBoxAsHandItem = true;
                    nativeItem.isSpecialRivalOnly = false;
                    nativeItem.isSeasonalForSale = false;

                    ItemsGetter.RegisterModItem(nativeItem);
                    GameEquipmentRegistrar.MapPrefabToTemplate(product.ProductId, templateItem.itemName);
                    _registeredProductIds.Add(product.ProductId);
                }

                var compatTypes = AttachToCompatibleBusinessTypes(product.ProductId, templateItem.itemName);
                PatchShowcaseShelves(product.ProductId, templateItem.itemName);
                AddToImporters(product.ProductId);
                var (factoryRecipeId, factoryWorkstationType) = RegisterFactoryRecipe(product, templateItem.itemName);

                if (SaveGameManager.Current != null)
                {
                    try
                    {
                        ProductMarketHelper.UpdateMarketDemand(product.ProductId, nativeItem, SaveGameManager.Current);
                    }
                    catch (Exception ex)
                    {
                        ModLogger.Warn($"ProductMarketHelper.UpdateMarketDemand warning for '{product.ProductId}': {ex.Message}");
                    }
                }

                ModLogger.Info($"Registered Native R&D Product '{product.ProductName}' ({product.ProductId}) cloned from '{templateItem.itemName}' -> {compatTypes.Count} store type(s), factory='{factoryWorkstationType ?? "none"}'.");

                return new ProductRegistrationResult
                {
                    Success = true,
                    Mode = ProductIntegrationMode.NativeProduct,
                    LaunchStatus = ProductLaunchStatus.LaunchedNative,
                    GameProductReference = product.ProductId,
                    FactoryRecipeId = factoryRecipeId,
                    FactoryWorkstationType = factoryWorkstationType,
                    MessageKey = "ardl.msg.product_launched_native",
                    CompatibleBusinessTypes = compatTypes
                };
            }
            catch (Exception ex)
            {
                ModLogger.Error($"Failed native registration for product '{product.ProductId}'; falling back to VirtualProduct.", ex);
                return new ProductRegistrationResult
                {
                    Success = true,
                    Mode = ProductIntegrationMode.VirtualProduct,
                    LaunchStatus = ProductLaunchStatus.AwaitingMarketIntegration,
                    MessageKey = "ardl.product.status.awaiting_market"
                };
            }
        }

        public void ReRegisterAllProducts(IReadOnlyList<ProductDefinition> products)
        {
            if (!IsAvailable || products == null || products.Count == 0)
                return;

            int count = 0;
            foreach (var p in products)
            {
                var res = RegisterProduct(p);
                if (res.Mode == ProductIntegrationMode.NativeProduct)
                {
                    p.IntegrationMode = res.Mode;
                    p.LaunchStatus = res.LaunchStatus;
                    p.GameProductReference = res.GameProductReference;
                    p.FactoryRecipeId = res.FactoryRecipeId;
                    p.FactoryWorkstationType = res.FactoryWorkstationType;
                    count++;
                }
            }

            if (count > 0)
                ModLogger.Info($"Re-registered {count} saved R&D product(s) into Big Ambitions native catalog.");
        }

        public void UnregisterAll()
        {
            // Restore shelves
            foreach (var kv in _originalShelfShowcase)
            {
                if (kv.Key != null)
                    kv.Key.itemsThatCanShowcase = kv.Value;
            }
            _originalShelfShowcase.Clear();

            // Restore business types
            foreach (var kv in _originalBusinessProducts)
            {
                if (kv.Key != null)
                    kv.Key.businessProducts = kv.Value;
            }
            _originalBusinessProducts.Clear();

            // Remove from importers
            foreach (var (settings, itemName) in _addedImporterEntries)
            {
                try { settings.itemsAvailable?.Remove(itemName); } catch { }
            }
            _addedImporterEntries.Clear();

            // Remove cloned factory recipes
            foreach (var (ws, recipe) in _addedFactoryRecipes)
            {
                try { ws?.supportedRecipes?.Remove(recipe); } catch { }
                try { FactoriesHelper.AllRecipes?.Remove(recipe); } catch { }
                try { if (recipe != null) UnityEngine.Object.Destroy(recipe); } catch { }
            }
            _addedFactoryRecipes.Clear();

            // Unregister from ShelfController and ItemsGetter
            foreach (var prodId in _registeredProductIds)
            {
                try { ShelfController.UnregisterItemToShow(prodId); } catch { }
                try { ItemsGetter.UnregisterModItem(prodId); } catch { }
            }
            _registeredProductIds.Clear();
        }

        public ProductSalesSummary GetSalesSummary(string productId)
        {
            var summary = new ProductSalesSummary { ProductId = productId };
            if (SaveGameManager.Current == null || string.IsNullOrWhiteSpace(productId))
                return summary;

            try
            {
                var playerRegs = BuildingHelper.GetPlayerBuildingRegistrations(null, null);
                if (playerRegs == null)
                    return summary;

                foreach (var reg in playerRegs)
                {
                    if (reg == null || !reg.HasEstablishedBusiness)
                        continue;

                    var bt = BusinessTypeHelper.GetData(reg.businessTypeName);
                    if (bt == null || bt.businessProducts == null)
                        continue;

                    bool compatible = bt.businessProducts.Any(bp =>
                        bp != null && string.Equals(bp.itemName, productId, StringComparison.OrdinalIgnoreCase));

                    if (!compatible)
                        continue;

                    int stock = 0;
                    try
                    {
                        stock = BuildingHelper.CountTotalResourcesInStock(reg, productId, true, true, true);
                    }
                    catch { }

                    float retailPrice = 0f;
                    var rp = reg.retailPrices?.FirstOrDefault(r =>
                        r != null && string.Equals(r.itemName, productId, StringComparison.OrdinalIgnoreCase));
                    if (rp != null)
                    {
                        retailPrice = rp.price;
                    }
                    else
                    {
                        var item = ItemsGetter.GetByName(productId, suppressError: true);
                        retailPrice = item?.DefaultMarketPrice ?? 0f;
                    }

                    int sold = 0;
                    float rev = 0f;
                    float wholesale = 0f;
                    if (reg.orderHistory != null)
                    {
                        foreach (var entry in reg.orderHistory)
                        {
                            if (entry?.itemSales == null) continue;
                            foreach (var report in entry.itemSales)
                            {
                                if (report != null && string.Equals(report.itemName, productId, StringComparison.OrdinalIgnoreCase))
                                {
                                    sold += report.amountSold;
                                    rev += report.totalPrice;
                                    wholesale += report.totalWholesalePrice;
                                }
                            }
                        }
                    }

                    summary.Stores.Add(new StoreCompatibilityInfo
                    {
                        AddressKey = GameBusinessAndStaffAdapter.FormatAddressKey(reg.Address),
                        BusinessName = string.IsNullOrWhiteSpace(reg.BusinessName) ? reg.GetDisplayName() : reg.BusinessName,
                        BusinessTypeName = reg.businessTypeName,
                        StockCount = stock,
                        CurrentRetailPrice = retailPrice,
                        TotalUnitsSold = sold,
                        TotalRevenue = rev
                    });

                    summary.CompatibleStoreCount++;
                    summary.TotalStock += stock;
                    summary.TotalUnitsSold += sold;
                    summary.TotalRevenue += rev;
                    summary.TotalWholesaleCost += wholesale;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"Failed to compute native sales summary for '{productId}'", ex);
            }

            return summary;
        }

        public bool TrySetRetailPrice(string addressKey, string productId, float newPrice)
        {
            if (SaveGameManager.Current == null || newPrice <= 0f)
                return false;

            try
            {
                var playerRegs = BuildingHelper.GetPlayerBuildingRegistrations(null, null);
                var reg = playerRegs?.FirstOrDefault(r =>
                    r != null && string.Equals(GameBusinessAndStaffAdapter.FormatAddressKey(r.Address), addressKey, StringComparison.OrdinalIgnoreCase));

                if (reg == null)
                    return false;

                reg.retailPrices ??= new List<RetailPrice>();
                var existing = reg.retailPrices.FirstOrDefault(rp =>
                    rp != null && string.Equals(rp.itemName, productId, StringComparison.OrdinalIgnoreCase));

                if (existing != null)
                {
                    existing.price = newPrice;
                }
                else
                {
                    reg.retailPrices.Add(new RetailPrice { itemName = productId, price = newPrice });
                }

                SaveGameManager.MarkChange();
                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"Failed to set retail price for '{productId}' at '{addressKey}'", ex);
                return false;
            }
        }

        private static Item? ResolveTemplateRetailItem(string categoryId)
        {
            var allRetail = ItemsGetter.AllItems
                .Where(i => i != null &&
                            !string.IsNullOrEmpty(i.itemName) &&
                            !ItemsGetter.IsModItem(i.itemName) &&
                            (i.type & ItemType.RetailProduct) != 0 &&
                            !i.isSpecialRivalOnly)
                .ToList();

            if (allRetail.Count == 0)
                return null;

            if (CategoryKeywords.TryGetValue(categoryId, out var keywords))
            {
                foreach (var kw in keywords)
                {
                    var match = allRetail.FirstOrDefault(i => i.itemName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (match != null)
                        return match;
                }
            }

            return allRetail.FirstOrDefault(i => i.itemName.IndexOf("gift", StringComparison.OrdinalIgnoreCase) >= 0)
                   ?? allRetail.First();
        }

        private List<string> AttachToCompatibleBusinessTypes(string productId, string templateItemName)
        {
            var attached = new List<string>();
            var allTypes = BusinessTypeHelper.GetAllPlayerAvailableBusinesses();
            if (allTypes == null)
                return attached;

            foreach (var bt in allTypes)
            {
                if (bt == null || bt.businessProducts == null || bt.businessProducts.Length == 0)
                    continue;

                bool sellsTemplate = bt.businessProducts.Any(bp =>
                    bp != null && string.Equals(bp.itemName, templateItemName, StringComparison.OrdinalIgnoreCase));

                if (!sellsTemplate)
                    continue;

                if (bt.businessProducts.Any(bp => bp != null && string.Equals(bp.itemName, productId, StringComparison.OrdinalIgnoreCase)))
                {
                    attached.Add(bt.businessTypeName);
                    continue;
                }

                if (!_originalBusinessProducts.ContainsKey(bt))
                    _originalBusinessProducts[bt] = bt.businessProducts.ToArray();

                bt.businessProducts = bt.businessProducts
                    .Concat(new[] { new BusinessProduct { itemName = productId, impact = 0.65f } })
                    .ToArray();

                attached.Add(bt.businessTypeName);
            }

            return attached;
        }

        private void PatchShowcaseShelves(string productId, string templateItemName)
        {
            foreach (var shelf in ItemsGetter.AllItems)
            {
                if (shelf == null || shelf.itemsThatCanShowcase == null)
                    continue;

                if ((shelf.type & ItemType.ShowcaseShelf) == 0)
                    continue;

                if (!shelf.itemsThatCanShowcase.Contains(templateItemName))
                    continue;

                if (shelf.itemsThatCanShowcase.Contains(productId))
                    continue;

                try
                {
                    ShelfController.RegisterItemToShow(productId, shelf.itemName, templateItemName);
                }
                catch (Exception ex)
                {
                    ModLogger.Warn($"ShelfController.RegisterItemToShow skipped for shelf '{shelf.itemName}': {ex.Message}");
                }

                if (!_originalShelfShowcase.ContainsKey(shelf))
                    _originalShelfShowcase[shelf] = shelf.itemsThatCanShowcase.ToArray();

                shelf.itemsThatCanShowcase = shelf.itemsThatCanShowcase.Concat(new[] { productId }).ToArray();
            }
        }

        private (string? RecipeId, string? WorkstationType) RegisterFactoryRecipe(ProductDefinition product, string templateItemName)
        {
            try
            {
                var wsTypes = FactoryWorkstationHelper.GetWorkstationTypes();
                if (wsTypes == null || wsTypes.Count == 0)
                    return (null, null);

                var workstations = wsTypes
                    .Select(t => FactoryWorkstationHelper.GetWorkstation(t))
                    .Where(w => w != null)
                    .ToList();
                if (workstations.Count == 0)
                    return (null, null);

                string recipeId = $"ardl_recipe_{product.ProductId}";

                // Check if already registered
                foreach (var ws in workstations)
                {
                    if (ws?.supportedRecipes == null) continue;
                    var existing = ws.supportedRecipes.FirstOrDefault(r =>
                        r != null && (string.Equals(r.id, recipeId, StringComparison.OrdinalIgnoreCase) ||
                                      string.Equals(r.output.item, product.ProductId, StringComparison.OrdinalIgnoreCase)));
                    if (existing != null)
                        return (existing.id, ws.workstationType);
                }

                // 1. Exact match on templateItemName
                FactoryWorkstation? targetWs = null;
                Recipe? templateRecipe = null;

                foreach (var ws in workstations)
                {
                    if (ws?.supportedRecipes == null) continue;
                    var match = ws.supportedRecipes.FirstOrDefault(r =>
                        r != null && string.Equals(r.output.item, templateItemName, StringComparison.OrdinalIgnoreCase));
                    if (match != null)
                    {
                        targetWs = ws;
                        templateRecipe = match;
                        break;
                    }
                }

                // 2. Keyword match by category
                if (templateRecipe == null && CategoryKeywords.TryGetValue(product.CategoryId, out var keywords))
                {
                    foreach (var kw in keywords)
                    {
                        foreach (var ws in workstations)
                        {
                            if (ws?.supportedRecipes == null) continue;
                            var match = ws.supportedRecipes.FirstOrDefault(r =>
                                r != null && !string.IsNullOrEmpty(r.output.item) &&
                                r.output.item.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
                            if (match != null)
                            {
                                targetWs = ws;
                                templateRecipe = match;
                                break;
                            }
                        }
                        if (templateRecipe != null) break;
                    }
                }

                // 3. Fallback to first workstation with any valid recipe
                if (templateRecipe == null)
                {
                    foreach (var ws in workstations)
                    {
                        if (ws?.supportedRecipes == null) continue;
                        var first = ws.supportedRecipes.FirstOrDefault(r => r != null && r.ingredients != null && r.ingredients.Count > 0);
                        if (first != null)
                        {
                            targetWs = ws;
                            templateRecipe = first;
                            break;
                        }
                    }
                }

                if (targetWs == null || templateRecipe == null)
                    return (null, null);

                var cloned = UnityEngine.Object.Instantiate(templateRecipe);
                cloned.name = recipeId;
                cloned.id = recipeId;
                cloned.output = new RecipeItem
                {
                    item = product.ProductId,
                    amount = Math.Max(1, templateRecipe.output.amount)
                };

                targetWs.supportedRecipes.Add(cloned);
                FactoriesHelper.AllRecipes?.Add(cloned);
                _addedFactoryRecipes.Add((targetWs, cloned));

                ModLogger.Info($"Registered Factory Recipe '{recipeId}' on workstation '{targetWs.workstationType}' (cloned from '{templateRecipe.id}', output={cloned.output.amount}x {product.ProductId}).");
                return (recipeId, targetWs.workstationType);
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to register Factory recipe for '{product.ProductId}': {ex.Message}");
                return (null, null);
            }
        }

        private void AddToImporters(string productId)
        {
            try
            {
                var importers = BuildingHelper.GetImportExportBuildingRegistrations();
                if (importers == null)
                    return;

                foreach (var reg in importers)
                {
                    var building = BuildingHelper.GetBuilding(reg.Address);
                    if (building?.SpecialService?.settings is ImportExportSettings settings && settings.itemsAvailable != null)
                    {
                        if (!settings.itemsAvailable.Contains(productId))
                        {
                            settings.itemsAvailable.Add(productId);
                            _addedImporterEntries.Add((settings, productId));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to add '{productId}' to ImportExportSettings: {ex.Message}");
            }
        }
    }
}
