#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdvancedRDLab.Core;
using AdvancedRDLab.Utilities;
using BAModAPI;
using BigAmbitions.Items;
using Buildings;
using Dialogs;
using Entities;
using Helpers;
using Services;
using UI.Smartphone.Apps.Contacts;
using UnityEngine;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Registers TWO distinct item families into Big Ambitions' ItemsGetter (Reuse-first prefab mapping):
    /// 1. R&D Research Furniture (ardl:furn_<id>) — desks, chairs, sample cabinets, prototype tables.
    /// 2. R&D Research Equipment (ardl:eq_<id>) — workbenches, research computers, testing stations, 3D printers, etc.
    /// Both are exposed to Furniture Stores (ContractItemsForSaleService), and Equipment is also exposed to Importers.
    /// </summary>
    public sealed class GameEquipmentRegistrar
    {
        public const string FurnitureItemPrefix = "ardl:itemname_furn";
        public const string EquipmentItemPrefix = "ardl:itemname_eq";
        public const string SupplierContactId = "ardl_lab_supplier";
        public const string SupplierDescriptionKey = "ardl.supplier.description";
        public static readonly Address SupplierAddress = new("ardl:street_research_park", 101);

        private static readonly FieldInfo? DefaultMarketPriceField =
            typeof(Item).GetField("defaultMarketPrice", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo? PrefabCacheField =
            typeof(PrefabHelper).GetField("PrefabCache", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly FieldInfo? ItemControllerCacheField =
            typeof(PrefabHelper).GetField("ItemControllerCache", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly FieldInfo? ShelfItemNamesField =
            typeof(BuildingHelper).GetField("ShelfItemNames", BindingFlags.NonPublic | BindingFlags.Static);

        private readonly List<string> _registeredItemNames = new();
        private readonly List<(string ItemName, string TemplateItemName, string TemplateAssetName, string? CustomMachineId)> _prefabMappings = new();
        private readonly Dictionary<Address, List<string>> _originalAddressCatalog = new();
        private readonly Dictionary<string, List<string>> _originalContactCatalog = new();
        private readonly List<(ImportExportSettings Settings, string ItemName)> _addedImporterEntries = new();
        private bool _itemsRegistered;
        private bool _cityHooked;

        public static string NormalizeSuffix(string id) => (id ?? string.Empty).Replace("_", string.Empty).ToLowerInvariant();
        public static string GetFurnitureItemName(string furnitureId) => FurnitureItemPrefix + NormalizeSuffix(furnitureId);
        public static string GetEquipmentItemName(string equipmentId) => EquipmentItemPrefix + NormalizeSuffix(equipmentId);

        public static string ExtractPrefabKey(string itemName)
        {
            if (string.IsNullOrEmpty(itemName))
                return string.Empty;

            var parts = itemName.Split('_');
            return parts.Length >= 2 ? parts[1] : itemName;
        }

        public static string? TryExtractFurnitureId(string? itemName, RDConfigDatabase? config = null)
        {
            if (string.IsNullOrEmpty(itemName))
                return null;

            if (itemName!.StartsWith(FurnitureItemPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var suffix = itemName.Substring(FurnitureItemPrefix.Length);
                if (config != null)
                {
                    var match = config.Furniture.FirstOrDefault(f =>
                        string.Equals(NormalizeSuffix(f.FurnitureId), suffix, StringComparison.OrdinalIgnoreCase));
                    if (match != null) return match.FurnitureId;
                }
                return suffix switch
                {
                    "rddesk" => "rd_desk",
                    "rdchair" => "rd_chair",
                    "rdstorage" => "rd_storage",
                    "rdworktable" => "rd_worktable",
                    "rdmaterialrack" => "rd_material_rack",
                    _ => suffix
                };
            }

            return null;
        }

        public static string? TryExtractEquipmentId(string? itemName, RDConfigDatabase? config = null)
        {
            if (string.IsNullOrEmpty(itemName))
                return null;

            if (itemName!.StartsWith(EquipmentItemPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var suffix = itemName.Substring(EquipmentItemPrefix.Length);
                if (config != null)
                {
                    var match = config.Equipment.FirstOrDefault(e =>
                        string.Equals(NormalizeSuffix(e.EquipmentId), suffix, StringComparison.OrdinalIgnoreCase));
                    if (match != null) return match.EquipmentId;
                }
                return suffix switch
                {
                    "basicworkbench" => "basic_workbench",
                    "researchcomputer" => "research_computer",
                    "testingstation" => "testing_station",
                    "printer3d" => "printer_3d",
                    "materialanalyzer" => "material_analyzer",
                    "qualityscanner" => "quality_scanner",
                    "advancedsimulation" => "advanced_simulation",
                    "automatedprototypeline" => "automated_prototype_line",
                    _ => suffix
                };
            }

            return null;
        }

        public static void MapPrefabToTemplate(
            string newItemName,
            string templateItemName,
            string? templateAssetName = null,
            string? customMachineEquipmentId = null)
        {
            try
            {
                string templateKey = ExtractPrefabKey(templateItemName);
                string newKey = ExtractPrefabKey(newItemName);

                // Calling LoadItemControllerFromPrefab populates PrefabHelper.PrefabCache with the EXACT path key & Object type
                ItemController? controller = null;
                try { controller = PrefabHelper.LoadItemControllerFromPrefab(templateItemName); } catch { }
                if (controller == null)
                {
                    try { controller = PrefabHelper.LoadItemControllerFromPrefab(templateKey); } catch { }
                }

                GameObject? prefab = controller != null ? controller.gameObject : null;

                // If this is one of the 4 specialized R&D machines, build a distinct custom 3D model prefab!
                if (!string.IsNullOrEmpty(customMachineEquipmentId) && prefab != null)
                {
                    var customGo = RDCustomModelBuilder.CreateCustomMachinePrefab(customMachineEquipmentId!, prefab);
                    prefab = customGo;
                    var customCtrl = customGo.GetComponent<ItemController>();
                    if (customCtrl != null)
                        controller = customCtrl;
                }

                if (PrefabCacheField?.GetValue(null) is Dictionary<string, UnityEngine.Object> prefabCache)
                {
                    int mappedCount = 0;
                    var matchingEntries = prefabCache
                        .Where(kv =>
                            !string.IsNullOrEmpty(templateKey) &&
                            kv.Key.IndexOf(templateKey, StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToList();

                    foreach (var kv in matchingEntries)
                    {
                        string mappedKey = ReplaceCaseInsensitive(kv.Key, templateKey, newKey);
                        if (!string.Equals(mappedKey, kv.Key, StringComparison.Ordinal))
                        {
                            // Preserve exact Object type expected by PrefabHelper (ItemController vs GameObject)
                            UnityEngine.Object? valToStore = kv.Value is ItemController
                                ? (UnityEngine.Object?)controller
                                : (UnityEngine.Object?)prefab ?? kv.Value;

                            if (valToStore != null)
                            {
                                prefabCache[mappedKey] = valToStore;
                                mappedCount++;
                                ModLogger.Info($"Mapped PrefabCache['{mappedKey}'] = {valToStore.GetType().Name} '{valToStore.name}' (from '{kv.Key}').");
                            }
                        }
                    }

                    UnityEngine.Object? fallbackVal = (UnityEngine.Object?)prefab ?? controller;
                    if (fallbackVal != null)
                    {
                        if (!prefabCache.ContainsKey(newKey)) prefabCache[newKey] = fallbackVal;
                        if (!prefabCache.ContainsKey(newItemName)) prefabCache[newItemName] = fallbackVal;
                        if (!prefabCache.ContainsKey("Prefabs/Items/" + newKey)) prefabCache["Prefabs/Items/" + newKey] = fallbackVal;
                        if (!prefabCache.ContainsKey("Items/" + newKey)) prefabCache["Items/" + newKey] = fallbackVal;
                    }

                    if (mappedCount == 0 && fallbackVal != null)
                    {
                        ModLogger.Info($"Mapped fallback PrefabCache keys for '{newKey}' -> '{fallbackVal.name}'.");
                    }
                }

                if (controller != null && ItemControllerCacheField?.GetValue(null) is Dictionary<string, ItemController> ctrlCache)
                {
                    ctrlCache[newKey] = controller;
                    ctrlCache[newItemName] = controller;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Could not map prefab cache for '{newItemName}' -> '{templateItemName}': {ex.Message}");
            }
        }

        private static string ReplaceCaseInsensitive(string input, string search, string replacement)
        {
            if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(search))
                return input;

            int idx = input.IndexOf(search, StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
                return input;

            return input.Substring(0, idx) + replacement + input.Substring(idx + search.Length);
        }

        /// <summary>
        /// Step 1 (Initialization Load — BEFORE save games load): registers all R&D Furniture & Equipment
        /// items into ItemsGetter so saved boxes & placed furniture are never stripped when loading a save.
        /// </summary>
        public void RegisterItemsEarly(RDConfigDatabase config)
        {
            if (_itemsRegistered || ItemsGetter.AllItems == null)
                return;

            var allItems = ItemsGetter.AllItems
                .Where(i => i != null && !string.IsNullOrEmpty(i.itemName) && !ItemsGetter.IsModItem(i.itemName))
                .ToList();
            if (allItems.Count == 0)
                return;

            var deskTemplate = allItems.FirstOrDefault(i => i.itemName == "ba:itemname_officedesk1")
                               ?? allItems.FirstOrDefault(i => (i.type & ItemType.Desk) != 0 && i.isFurniture)
                               ?? allItems.FirstOrDefault(i => i.isFurniture);
            var tableTemplate = allItems.FirstOrDefault(i => i.itemName == "ba:itemname_table1")
                                ?? allItems.FirstOrDefault(i => (i.type & ItemType.Table) != 0 && i.isFurniture)
                                ?? deskTemplate;
            var seatTemplate = allItems.FirstOrDefault(i => i.isFurniture && i.itemName.IndexOf("officechair", StringComparison.OrdinalIgnoreCase) >= 0)
                               ?? allItems.FirstOrDefault(i => i.isFurniture && i.itemName.IndexOf("chair", StringComparison.OrdinalIgnoreCase) >= 0)
                               ?? allItems.FirstOrDefault(i => (i.type & ItemType.Seat) != 0 && i.isFurniture)
                               ?? deskTemplate;
            var storageTemplate = allItems.FirstOrDefault(i =>
                                      i.isFurniture &&
                                      i.buildingHeightRequirement <= 2.5f &&
                                      i.itemName.IndexOf("pallet", StringComparison.OrdinalIgnoreCase) < 0 &&
                                      (i.itemName.IndexOf("cabinet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       i.itemName.IndexOf("locker", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       i.itemName.IndexOf("storage", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       (i.type & ItemType.StorageShelf) != 0))
                                  ?? tableTemplate
                                  ?? deskTemplate;
            var realStorageShelfTemplate = allItems.FirstOrDefault(i =>
                                               i.isFurniture &&
                                               (i.type & ItemType.StorageShelf) != 0 &&
                                               i.cargoCapacity > 0 &&
                                               i.buildingHeightRequirement <= 2.8f &&
                                               i.itemName.IndexOf("pallet", StringComparison.OrdinalIgnoreCase) < 0)
                                           ?? allItems.FirstOrDefault(i =>
                                               i.isFurniture &&
                                               (i.type & ItemType.StorageShelf) != 0 &&
                                               i.itemName.IndexOf("pallet", StringComparison.OrdinalIgnoreCase) < 0)
                                           ?? storageTemplate;
            var computerTemplate = allItems.FirstOrDefault(i => (i.type & ItemType.Computer) != 0 && i.isFurniture)
                                   ?? deskTemplate;
            var machineTemplate = allItems.FirstOrDefault(i => (i.type & ItemType.FactoryMachine) != 0 && i.isFurniture)
                                  ?? deskTemplate;

            if (deskTemplate == null)
                return;

            int furnCount = 0;
            foreach (var furn in config.Furniture)
            {
                string itemName = GetFurnitureItemName(furn.FurnitureId);
                if (ItemsGetter.GetByName(itemName, suppressError: true) != null)
                    continue;

                bool isWorkstationFurn = furn.FurnitureId == "rd_desk" || furn.FurnitureId == "rd_worktable";
                bool isCustomStorage = furn.FurnitureId == "rd_storage";
                bool isMaterialRack = furn.FurnitureId == "rd_material_rack";
                var template = furn.TemplateKind.ToLowerInvariant() switch
                {
                    "desk" => deskTemplate,
                    "seat" => seatTemplate,
                    "storage" => isMaterialRack ? realStorageShelfTemplate : (isCustomStorage ? tableTemplate : storageTemplate),
                    "table" => isWorkstationFurn ? deskTemplate : tableTemplate,
                    _ => deskTemplate
                } ?? deskTemplate;

                string? customVisualId = (isWorkstationFurn || isCustomStorage) ? furn.FurnitureId : null;
                if (RegisterClonedFurnitureItem(itemName, furn.Cost, template, acceptRDSkills: isWorkstationFurn, clearFactoryRequirements: true))
                {
                    _prefabMappings.Add((itemName, template.itemName, template.name, customVisualId));
                    furnCount++;
                }
            }

            int eqCount = 0;
            foreach (var eq in config.Equipment)
            {
                string itemName = GetEquipmentItemName(eq.EquipmentId);
                if (ItemsGetter.GetByName(itemName, suppressError: true) != null)
                    continue;

                bool isCustomMachine = eq.EquipmentId == "printer_3d"
                                       || eq.EquipmentId == "material_analyzer"
                                       || eq.EquipmentId == "quality_scanner"
                                       || eq.EquipmentId == "automated_prototype_line";
                bool isWorkbench = eq.EquipmentId == "basic_workbench";

                // Use deskTemplate for workbenches so they function as real workable R&D workstations,
                // and clean floor-placed tableTemplate for the 4 custom machines (zero Factory/Food-Assembly requirements!)
                var template = eq.EquipmentId switch
                {
                    "basic_workbench" => deskTemplate,
                    "research_computer" => computerTemplate,
                    "testing_station" => deskTemplate,
                    "advanced_simulation" => computerTemplate,
                    _ => tableTemplate
                } ?? deskTemplate;

                string? customVisualId = (isCustomMachine || isWorkbench) ? eq.EquipmentId : null;
                if (RegisterClonedFurnitureItem(itemName, eq.Cost, template, acceptRDSkills: !isCustomMachine, clearFactoryRequirements: true))
                {
                    _prefabMappings.Add((itemName, template.itemName, template.name, customVisualId));
                    eqCount++;
                }
            }

            try
            {
                if (ShelfItemNamesField?.GetValue(null) is HashSet<string> shelfSet)
                    shelfSet.Clear();
            }
            catch { }

            ModLogger.Info($"Early-registered {furnCount} R&D Furniture item(s) and {eqCount} R&D Equipment item(s) into ItemsGetter.");
            _itemsRegistered = true;
        }

        /// <summary>
        /// Step 2 (City Load): maps 3D prefabs into PrefabHelper.PrefabCache (Dictionary<string, UnityEngine.Object>),
        /// registers the R&D Lab Supply Co. Phone Contact, and adds items to Importers.
        /// </summary>
        public void RegisterCitySupplyAndPrefabs(RDConfigDatabase config)
        {
            if (!_itemsRegistered)
                RegisterItemsEarly(config);

            // Always ensure PrefabCache mappings are present (PrefabHelper.OnGameUnloaded clears PrefabCache between loads!)
            foreach (var (itemName, templateItemName, templateAssetName, customMachineId) in _prefabMappings)
            {
                MapPrefabToTemplate(itemName, templateItemName, templateAssetName, customMachineId);
            }

            if (_cityHooked || _registeredItemNames.Count == 0)
                return;

            RegisterSupplierContact(_registeredItemNames);
            AddToFurnitureStores(_registeredItemNames);

            var eqItems = _registeredItemNames
                .Where(n => n.StartsWith(EquipmentItemPrefix, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (eqItems.Count > 0)
                AddToImporters(eqItems);

            _cityHooked = true;
        }

        public void ResetCityHooks()
        {
            try
            {
                ContractItemsForSaleService.RemoveContact(SupplierContactId);
                ContractItemsForSaleService.RemoveContactForAddress(SupplierAddress);
            }
            catch { }

            foreach (var kv in _originalAddressCatalog)
            {
                try { ContractItemsForSaleService.SetItemsForAddress(kv.Key, kv.Value); } catch { }
            }
            _originalAddressCatalog.Clear();

            foreach (var kv in _originalContactCatalog)
            {
                try { ContractItemsForSaleService.SetItemsForContact(kv.Key, kv.Value); } catch { }
            }
            _originalContactCatalog.Clear();

            foreach (var (settings, itemName) in _addedImporterEntries)
            {
                try { settings.itemsAvailable?.Remove(itemName); } catch { }
            }
            _addedImporterEntries.Clear();
            _cityHooked = false;
        }

        private void RegisterSupplierContact(List<string> allItemNames)
        {
            try
            {
                ContractItemsForSaleService.SetContactForAddress(SupplierAddress, SupplierContactId);
                ContractItemsForSaleService.SetItemsForContact(SupplierContactId, new HashSet<string>(allItemNames));

                var contact = Contact.GetContact(SupplierContactId, ContactCategoryName.FurnitureAndEquipment, SupplierDescriptionKey);
                if (contact != null)
                {
                    var dialogType = (CallDialogType)ModEnumHash.GetSafeHash("ardl_lab_supplier_dialog");
                    contact.callDialogTypeOverride = dialogType;
                    CallDialogFactory.RegisterDialog(dialogType, () => new RDLabSupplierDialog());

                    if (contact.messagesQueue == null || contact.messagesQueue.Count == 0)
                    {
                        contact.SendMessage(new TextMessage("ardl.supplier.welcome_sms"), sendNotificationInstantly: false);
                    }
                }

                ModLogger.Info($"Registered R&D Lab Supplier Phone Contact ({allItemNames.Count} items available via Contacts -> Furniture & Equipment).");
            }
            catch (Exception ex)
            {
                ModLogger.Error("Failed to register R&D Lab Supplier Phone Contact", ex);
            }
        }

        private bool RegisterClonedFurnitureItem(string itemName, float cost, Item template, bool acceptRDSkills, bool clearFactoryRequirements)
        {
            try
            {
                var item = UnityEngine.Object.Instantiate(template);
                item.name = itemName;
                item.itemName = itemName;
                item.isFurniture = true;
                item.wholesalePrice = Math.Max(50f, cost);
                DefaultMarketPriceField?.SetValue(item, Math.Max(50f, cost));
                item.isADemandedProduct = false;
                item.isSpecialRivalOnly = false;
                item.isSeasonalForSale = false;
                item.buildingHeightRequirement = 0f;

                if (clearFactoryRequirements)
                {
                    item.furnitureRequirements = new List<FurnitureRequirement>();
                    item.type &= ~ItemType.FactoryMachine;
                }

                if (acceptRDSkills && item.suitableSkills != null && item.suitableSkills.Length > 0)
                {
                    item.suitableSkills = item.suitableSkills
                        .Concat(GameSkillRegistrar.AllRDSkillIds)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToArray();
                }

                ItemsGetter.RegisterModItem(item);
                _registeredItemNames.Add(itemName);
                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to register item '{itemName}': {ex.Message}");
                return false;
            }
        }

        private void AddToFurnitureStores(List<string> itemNames)
        {
            if (BuildingHelper.SpecialServiceBuildings == null)
                return;

            int patchedStores = 0;
            foreach (var kv in BuildingHelper.SpecialServiceBuildings)
            {
                var address = kv.Key;
                var building = kv.Value;
                if (building?.SpecialService?.settings is not FurnitureStoreSettings)
                    continue;

                try
                {
                    if (ContractItemsForSaleService.TryGetItemsForAddress(address, out var existingAddrItems) && existingAddrItems != null)
                    {
                        if (!_originalAddressCatalog.ContainsKey(address))
                            _originalAddressCatalog[address] = existingAddrItems.ToList();

                        var merged = existingAddrItems.Concat(itemNames).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                        ContractItemsForSaleService.SetItemsForAddress(address, merged);
                        patchedStores++;
                    }

                    if (ContractItemsForSaleService.TryGetContactIdForAddress(address, out var contactId) && !string.IsNullOrEmpty(contactId))
                    {
                        if (ContractItemsForSaleService.TryGetItemsForContact(contactId, out var existingContactItems) && existingContactItems != null)
                        {
                            if (!_originalContactCatalog.ContainsKey(contactId))
                                _originalContactCatalog[contactId] = existingContactItems.ToList();

                            var merged = existingContactItems.Concat(itemNames).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                            ContractItemsForSaleService.SetItemsForContact(contactId, merged);
                        }
                    }
                }
                catch (Exception ex)
                {
                    ModLogger.Warn($"Failed to add R&D items to furniture store at '{address}': {ex.Message}");
                }
            }

            if (patchedStores > 0)
                ModLogger.Info($"Added R&D Furniture & Equipment to {patchedStores} Furniture Store catalog(s).");
        }

        private void AddToImporters(List<string> itemNames)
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
                        foreach (var itemName in itemNames)
                        {
                            if (!settings.itemsAvailable.Contains(itemName))
                            {
                                settings.itemsAvailable.Add(itemName);
                                _addedImporterEntries.Add((settings, itemName));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to add R&D equipment to Importers: {ex.Message}");
            }
        }

        public void UnregisterAll()
        {
            ResetCityHooks();
            RDCustomModelBuilder.CleanupAll();

            foreach (var itemName in _registeredItemNames)
            {
                try { ItemsGetter.UnregisterModItem(itemName); } catch { }
            }
            _registeredItemNames.Clear();
            _prefabMappings.Clear();
            _itemsRegistered = false;
        }
    }
}
