# SDK Reconnaissance Report – Advanced R&D Laboratory

> **วันที่สำรวจ:** 2026-12-03  
> **Phase:** Phase 0 – SDK Reconnaissance  
> **เป้าหมาย:** ตรวจสอบ Official Big Ambitions Modding SDK, โครงสร้าง Mod Loader, และ Game Managed DLLs ของตัวเกมที่ติดตั้งจริง เพื่อยืนยัน API ที่มีอยู่จริงและระดับความเป็นไปได้ของ Native Product Integration

---

## 1. สภาพแวดล้อมและตัวเกมที่ตรวจสอบจริง

| รายการ | ผลการตรวจสอบ |
|---|---|
| **Game Install Path** | `E:\Games\Big Ambitions` |
| **Scripting Backend** | **Mono** (`MonoBleedingEdge` + `Big Ambitions_Data\Managed\*.dll`) — ไม่ใช่ IL2CPP |
| **Local Mod Folder** | `%USERPROFILE%\AppData\LocalLow\Hovgaard Games\Big Ambitions\ModsLocal` |
| **Installed Local Mods (สังเกตการณ์)** | `RealLifeOverhaul`, `VoogleRoute`, `WideCityMap`, `LIB_BaUnifiedUI`, `LIB_BaPlayerLocation` |
| **Official SDK Repository** | Cloned จาก `https://github.com/hovgaardgames/bigambitions` ไปที่ `./sdk/` |
| **.NET SDK** | `.NET 6.0.402`, `.NET 7.0.202` (`C:\Program Files\dotnet\dotnet.exe`) |
| **Unity Editor 2022.3.62f2** | ยังไม่พบในพาธมาตรฐาน (`C:\Program Files\Unity\Hub\Editor`, `E:\Unity`) — สามารถ Compile Mod ที่เป็น Pure C# ด้วย `dotnet build` (.NET Framework 4.8 / netstandard2.1 compatible) และเตรียม `.asmdef` + `ModManifest` ไว้สำหรับ Unity ModBuilder ได้ แต่หากต้องสร้าง Custom 3D AssetBundle ในอนาคตจะต้องติดตั้ง Unity `2022.3.62f2` |

### Game-Specific Managed DLLs สำคัญที่พบใน `Big Ambitions_Data\Managed`

- `BigAmbitions.ModAPI.dll` – Official Mod API (`BAModAPI`, `BigAmbitions.Mods`)
- `BigAmbitions.ModsInternal.dll` – Mod discovery, lifecycle loader, compatibility validator
- `BigAmbitions.Items.dll` – `Item`, `ItemType`, `ItemInstance`, `ItemsGetter`, `CargoInstance`, `ICargoHolder`
- `BigAmbitions.Factories.dll` – `FactoriesHelper`, `Recipe`, `FactoryWorkstation`, `FactoryWorkstationHelper`
- `BigAmbitions.dll` – Core game systems (`GameInstance`, `GameManager`, `SaveGameManager`, `GlobalEvents`, `BusinessType`, `BuildingRegistration`, `ProductMarketHelper`, `RivalsHelper`, `SmartphoneUI`, `FullMenu`, `EmployeeInstance`, ฯลฯ)
- `HGPlugins.dll` – `Localizor.LocalizorManager`, `TextLocalizationComponent`
- `Newtonsoft.Json.dll` – JSON Serialization (ติดมากับตัวเกม ไม่ต้อง Bundle ซ้ำ)

---

## 2. Official SDK: Manifest, Packaging และ Mod Loading Lifecycle

จากการตรวจสอบ `sdk/Assets/Editor/ModBuilder/ModPackager.cs`, `BAModManifest.cs`, `ModInstaller.cs` และ `BigAmbitions.ModsInternal.dll`:

### 2.1 โครงสร้างโฟลเดอร์ Mod ที่เกมโหลดจาก `ModsLocal/<ModId>/`

```text
ModsLocal/AdvancedRDLab/
├── AdvancedRDLab.dll           # Managed C# assembly (Compiled player DLL)
├── Locales/                    # (Optional) ไฟล์ JSON ภาษา เช่น en.json, th.json
├── AssetBundles/Windows/...    # (Optional) เฉพาะกรณีมี Custom Prefab/ScriptableObject
├── Dependencies/               # (Optional) Third-party DLLs ที่ไม่ได้มากับเกม
└── enums.txt                   # (Optional) Custom enum definitions
```

> **ข้อสังเกต:** `ModManifest.asset` เป็น Editor-only `ScriptableObject` สำหรับ Unity ModBuilder เท่านั้น ไม่ได้ถูกอ่านตอน Runtime; ตัวเกมค้นหา Entry Point จาก Assembly Attribute `[assembly: RegisterModClass(typeof(...))]` ใน DLL โดยตรง

### 2.2 Mod Entry Points & Lifecycle (`BigAmbitions.ModAPI.dll`)

- **Interface:** `BAModAPI.IModBigAmbitions`
  - `string[] RelativeAssetBundlePaths { get; }`
  - `Task OnLoadAsync(ModContext context)`
  - `Task OnUnloadAsync()`
- **Base Class:** `BAModAPI.ModBigAmbitionsBase`
- **Registration Attribute:** `[assembly: BAModAPI.RegisterModClass(typeof(MyModClass))]`
- **Scope Attributes (กำหนดช่วงที่ Mod ถูก Load/Unload):**
  - `[BAModAPI.ModEntryOnInitializationLoad]` – โหลดตั้งแต่เริ่มเกม (เหมาะสำหรับ Register Options, Items, BusinessTypes, Localization)
  - `[BAModAPI.ModEntryMainMenu]` – โหลดเมื่ออยู่หน้า Main Menu
  - `[BAModAPI.ModEntryOnCityLoad]` – โหลดเมื่อเข้าสู่ City / โหลด Save (เหมาะสำหรับ Hook `GlobalEvents`, สร้าง UI, โหลด Save Data, เริ่ม Scheduler)
  - `[BAModAPI.ModEntryOnIntroLoad]` / `[BAModAPI.ModEntryOnBlueprintCreatorLoad]`
- **Context:** `BAModAPI.ModContext`
  - `string ModRootPath { get; }`
  - `string ModId { get; }`
  - `IModLogger Logger { get; }` (`Info`, `Warn`, `Error`)
- **Unity Loop Hook:** `BAModAPI.Services.UnityLifecycleProvider` (`OnUpdate`, `OnFixedUpdate`, `OnLateUpdate`) — ใช้เท่าที่จำเป็น (เช่น Hotkey / UI refresh) ห้ามคำนวณ Research ทุก Frame
- **Mod Options API (`BigAmbitions.Mods`):**
  - `OptionsService.Register(string modId, ModOptions options)`
  - `OptionsService.RemoveModOptions(string modId)`
  - `ModOptions`: `AddHeader`, `AddSplitter`, `AddButton`, `AddToggle`, `AddSlider`, `AddDropdown`, `AddCustom`

---

## 3. รายการ Game APIs ที่ตรวจสอบพบจริง

### 3.1 Save / Load & Persistence (รองรับเต็มรูปแบบ!)

| Namespace / Type | Member / Signature | การใช้งาน & ข้อจำกัด |
|---|---|---|
| `SaveGameManager` | `public static GameInstance Current { get; set; }` | เข้าถึง Save ปัจจุบันทั้งหมด |
| `SaveGameManager` | `public static bool MarkChange()` | แจ้งระบบว่าข้อมูล Save มีการเปลี่ยนแปลง |
| `GameInstance` | `public Dictionary<string, string> modData` | **Native Per-Save Mod Persistence!** เก็บ JSON string แยกตาม Mod Key (เช่น `"ardl_save_v1"`) ผูกกับ Save Slot โดยตรง ไม่ทับไฟล์ Save หลักและไม่พังเมื่อ Uninstall Mod |
| `GameInstance` | `public string seed`, `public string SaveGameName`, `public string characterId` | ใช้สร้าง Deterministic Seed แยกต่อ Save สำหรับ Market Research และ Competitor AI |
| `GlobalEvents` | `public static Action onSaveGame` | Event ก่อน/ขณะบันทึก Save — ใช้ Serialize State ล่าสุดลง `SaveGameManager.Current.modData` |
| `GlobalEvents` | `public static void RegisterOnGameLoadedCallback(Action call)` | Callback เมื่อโหลด Save เสร็จ |
| `GlobalEvents` | `public static void RegisterOnGameLoadedLateCallback(Action call)` | Callback หลังระบบหลักโหลดครบ |
| `GlobalEvents` | `public static Action onGameUnloaded` | Cleanup state และ Unsubscribe events |

### 3.2 Time, Scheduling & Pause

| Namespace / Type | Member / Signature | การใช้งาน & ข้อจำกัด |
|---|---|---|
| `GlobalEvents` | `public static Action onNewDay` | **Daily Tick** สำหรับ Research RP, Lab Upkeep, Staff Salary, Competitor AI Decision |
| `GlobalEvents` | `public static Action onNewHour` | **Hourly Tick** สำหรับ Progress ย่อยหรือ UI Update |
| `GlobalEvents` | `public static Action<bool> onPause` | ตรวจจับ Pause/Resume |
| `TimeHelper` | `public static int CurrentDay { get; }`, `CurrentHour`, `CurrentMinute`, `IsWeekend` | แหล่งเวลาหลักของเกม |
| `TimeHelper` | `public static Timestamp Now()`, `GetCurrentFormattedTime(bool removeMinutes)` | จัดรูปแบบเวลาให้ตรงกับ UI เกม |

### 3.3 Economy & Transactions

| Namespace / Type | Member / Signature | การใช้งาน & ข้อจำกัด |
|---|---|---|
| `GameManager` | `public static bool ChangeMoneySafe(float amount, TransactionInfo transactionInfo, int? dayOfTransaction, Address address, bool force, bool showNotification)` | **API หลักสำหรับหัก/เพิ่มเงินอย่างปลอดภัย** (บันทึก Transaction และเช็คยอดเงินไม่ให้ติดลบหาก `force = false`) |
| `GameInstance` | `public float Money` | ตรวจสอบยอดเงินปัจจุบัน (Read-only แนะนำให้แก้ผ่าน `ChangeMoneySafe` เท่านั้น) |
| `TransactionInfo` | `Type`, `Categories`, `Data`, `IsTaxDeductible` | Metadata ของธุรกรรมใน EconoView |

### 3.4 Product Catalog, Business, Shelves, Supply & Sales (หัวใจของ Phase 2)

| Namespace / Type | Member / Signature | การใช้งาน & ข้อจำกัด |
|---|---|---|
| `BigAmbitions.Items.Item` | `ScriptableObject` (`itemName`, `type`, `wholesalePrice`, `DefaultMarketPrice`, `productSalesRatio`, `boxSize`, `showBoxAsHandItem`, `isADemandedProduct`, `maxWholesaleOrderAmount`, `maxOrderAmountPerImporter`, `icon`, `itemsThatCanShowcase`) | โครงสร้างข้อมูลสินค้าหลักของเกม (`ItemType.RetailProduct = 2`) |
| `BigAmbitions.Items.ItemsGetter` | `public static void RegisterModItem(Item item)`<br>`public static bool UnregisterModItem(string itemName)`<br>`public static bool IsModItem(string itemName)`<br>`public static Item GetByName(string name, bool suppressError)`<br>`public static IEnumerable<Item> AllItems { get; }` | **ลงทะเบียนสินค้าใหม่เข้าสู่ Catalog ของเกมได้จริง!** |
| `BAModAPI.ModdingAPI` | `public static bool RegisterModBusinessType(BusinessType businessType)`<br>`public static bool UnregisterModBusinessType(string businessTypeName)` | ลงทะเบียนประเภทธุรกิจใหม่ได้จริง (เช่น R&D Lab หรือร้านเฉพาะทาง หากต้องการ) |
| `BusinessType` & `Helpers.BusinessTypeHelper` | `businessType.businessProducts` (`BusinessProduct[] { itemName, impact }`), `BusinessTypeHelper.GetData(string)`, `GetAllPlayerAvailableBusinesses()` | สามารถเพิ่มสินค้า R&D เข้าไปใน `businessProducts` ของร้านค้าเดิมในเกมได้ |
| `ShelfController` | `public static void RegisterItemToShow(string itemNameToShow, string shelfName, string copyItemPlacementOfItemName)`<br>`public static void UnregisterItemToShow(string itemNameToShow)` | ผูกสินค้าใหม่เข้ากับชั้นวางสินค้า (`ShowcaseShelf`) โดยอ้างอิงตำแหน่งจัดวางจากสินค้าฐานในเกม |
| `Buildings.ImportExportSettings` | `public List<string> itemsAvailable` | เพิ่มสินค้าเข้า Importer เพื่อให้ผู้เล่นสั่งนำเข้า/เติมสต็อกผ่าน Logistics ปกติของเกม (ยืนยันจาก `Example-BusinessType`) |
| `BigAmbitions.Factories.FactoriesHelper` & `FactoryWorkstation` | `AllRecipes` (`HashSet<Recipe>`), `FactoryWorkstation.supportedRecipes` (`List<Recipe>`) | รองรับการเพิ่มสูตรผลิตในโรงงาน (`Recipe { id, ingredients, output }`) |
| `Helpers.ProductMarketHelper` | `UpdateMarketDemand(string itemName, Item item, GameInstance gameInstance)`<br>`GetProductMarketEntry(string itemName)`<br>`GetNeighborhoodDemand(string itemName, string neighbourhood)`<br>`GetProductMarketEventMultiplier(string product, string neighbourhood)` | สร้าง/คำนวณ Demand และ Market Events ให้สินค้าใหม่ใน Market Insider และระบบจำลองลูกค้า |
| `BuildingRegistration` | `retailPrices` (`List<RetailPrice { itemName, price }`), `orderHistory` (`List<OrderHistoryEntry>` -> `ItemReport { itemName, amountSold, totalPrice, totalWholesalePrice }`), `cachedAvailableProducts` | อ่าน/ตั้งราคาขายปลีก และดึงยอดขายจริงจากเกมโดยไม่คำนวณซ้ำ |
| `Helpers.BuildingHelper` | `GetPlayerBuildingRegistrations(...)`, `CountTotalResourcesInStock(...)`, `GetImportExportBuildingRegistrations()` | ตรวจสอบธุรกิจของผู้เล่น, สต็อกสินค้าจริงในร้าน/โกดัง, และ Importer |

### 3.5 Employees / Research Staff

| Namespace / Type | Member / Signature | การใช้งาน & ข้อจำกัด |
|---|---|---|
| `Entities.EmployeeInstance` | `id`, `characterData`, `hourlyWage`, `assignedAddress`, `skills` (`List<Skill>`), `satisfaction`, `isAbsent`, `HasSkill(string)`, `GetSkillValue(string)` | อ่านข้อมูลพนักงานในเกมได้ |
| `Helpers.EmployeeHelper` | `EmployeeInstancesDictionary`, `PayDailyWages()`, `CalculateHourlyWageForSkill(...)` | **ข้อจำกัด:** ไม่มี Official API สำหรับสร้าง Employee Role/Skill ใหม่ที่ผูกกับ Recruitment/Headhunter UI ของเกมโดยปลอดภัย ดังนั้นตาม Spec §5.2 ให้ทำ **Mod-managed Research Staff Record** ภายใน Mod (หักเงินเดือนผ่าน `GameManager.ChangeMoneySafe` ตาม `onNewDay`) เพื่อไม่แก้ข้อมูล Employee หลักของเกม |

### 3.6 Competitors / Rivals

| Namespace / Type | Member / Signature | การใช้งาน & ข้อจำกัด |
|---|---|---|
| `BigAmbitions.Rivals.RivalsHelper` | `GetAllRivalData()`, `GetRivalState(string)`, `GetActiveSpecialRivals()`, `GetRivalName(string)` | อ่านรายชื่อคู่แข่ง, จำนวนธุรกิจ, และรายได้รายสัปดาห์ของ Rival ในเกมได้ (Read-only) |
| `Helpers.CompetitionHelper` | `GetMinimumRivalPrice(string itemName)`, `RecalculateRetailPrices(...)` | อ่านราคาต่ำสุดของคู่แข่งในตลาด |
| **ข้อจำกัดสำคัญ** | เกม **ไม่มี** Native R&D Pipeline สำหรับ NPC Rivals | ตาม Spec §9.4 ให้ใช้ **Mod-simulated Rival AI** เป็นระบบหลัก (ระบุชัดใน UI ว่าเป็น `Simulated Competitor` / `Simulated Rival Economy`) โดยอาจดึงชื่อ/บริบทตลาดจาก `RivalsHelper` แบบ Read-only ได้โดยไม่แก้ State ของ NPC จริง |

### 3.7 UI, Smartphone App, Dialogs & Localization

| Namespace / Type | Member / Signature | การใช้งาน & ข้อจำกัด |
|---|---|---|
| `AppName` | `enum AppName { Persona=0, Contacts=1, MyEmployees=2, BizMan=3, EconoView=4, VoogleMaps=5, MarketInsider=6, Rivals=7 }` | **ข้อจำกัดสำคัญ:** `BigAmbitions.ModAPI.dll` ยังไม่มี `RegisterSmartphoneApp(...)` API; `AppName` เป็น Fixed Enum และ `SmartphoneUI.appButtons` เป็น `Dictionary<AppName, SmartphoneAppButton>` |
| `SmartphoneUI` & `UI.Smartphone.FullMenu` | `SmartphoneUI.OpenApp(AppName)`, `FullMenu.IsOpen`, `FullMenu.ShowApp(AppName)` | สามารถค้นหา Instance ใน Scene และเพิ่มปุ่มเปิด App (หรือ Toggleable In-Game Phone/Overlay Window ที่ใช้ `UnityEngine.UI` Canvas แยกของ Mod เอง + ปุ่มลัด/Hotkey + ปุ่มบนหน้าจอ Smartphone) โดย **ไม่แก้ Enum หลักและไม่ทับซ้อนกับ RLO** |
| `HudConfirm` | `HudConfirm.Show(string headerKey, string bodyKey, Action onConfirm, Action onCancel, ...)` | Confirmation Dialog ของเกม (ใช้ยืนยันการยกเลิก Project) |
| `UI.Notification.Notifications` | `Show(NotificationType, string headerKey, Dictionary<string, string>, ...)` / `ShowError(...)` / `ShowInsufficientMoney()` | แจ้งเตือนผู้เล่นแบบ Native |
| `Localizor.LocalizorManager` | `GetLocalization(string key, object context)`, `GetLocalization(string key, object args, object context)`, `LoadedLocale`, `OnLanguageChanged` | ระบบ Localization ของเกม (โหลดไฟล์ใน `Locales/en.json`, `Locales/th.json` อัตโนมัติ) |

---

## 4. ข้อสรุป: ระดับความเป็นไปได้ของ Native Product Integration

### คำตอบ: **`NativeProduct` สามารถทำได้จริง (Feasible with Visual/Prefab Verification in Phase 2)**

1. **ยืนยันจาก Official SDK (`Example-BusinessType`) และ `BigAmbitions.Items.dll`:**
   - ตัวเกมเปิด Official API `ItemsGetter.RegisterModItem(Item)` สำหรับเพิ่มสินค้าใหม่เข้าสู่ Catalog จริง
   - สามารถผูกสินค้าใหม่เข้ากับร้านค้าเดิมผ่าน `BusinessType.businessProducts` และชั้นวางสินค้าผ่าน `ShelfController.RegisterItemToShow(...)` + `Item.itemsThatCanShowcase`
   - สามารถเพิ่มช่องทางจัดหาสินค้าผ่าน Importer (`ImportExportSettings.itemsAvailable`) หรือ Factory (`FactoriesHelper.AllRecipes`)
   - สามารถเปิดระบบ Demand/Market Insider ผ่าน `ProductMarketHelper.UpdateMarketDemand(...)`
   - สามารถอ่านยอดขายจริงและกำไรจาก `BuildingRegistration.orderHistory` (`OrderHistoryEntry.ItemReport`) และตั้งราคาผ่าน `BuildingRegistration.retailPrices`

2. **ข้อควรระวังทางเทคนิคที่ต้องพิสูจน์ใน Phase 2:**
   - **Dynamic Runtime `Item` Visuals:** `Helpers.PrefabHelper.CreateVisualForItemNamePooled(string itemName)` ค้นหา 3D Visual ด้วย `itemName` สำหรับสินค้าที่สร้างแบบ Dynamic จาก R&D ในเกม (ไม่ได้ Pre-bake ไว้ใน AssetBundle ล่วงหน้า) ต้องทดสอบในเกมจริงว่า:
     1. การตั้ง `showBoxAsHandItem = true` ร่วมกับ `ShelfController.RegisterItemToShow(newItemName, shelfName, baseItemName)` แสดงผลบนชั้นวางและในมือลูกค้าได้โดยไม่เกิด NullReference หรือไม่
     2. หาก `PrefabHelper` ต้องการ Prefab จริง ให้ใช้แนวทาง **Pre-bundled Category Template Prefabs** (สร้างด้วย Unity `2022.3.62f2`) หรือ **ProductVariant Pool** แทน
   - **Save/Load Timing:** สินค้า R&D ที่ถูกบันทึกใน `GameInstance.modData` ต้องถูก Re-register ผ่าน `ItemsGetter.RegisterModItem(...)` ทันทีที่โหลด Save เพื่อให้ `BuildingRegistration` และ `ItemInstance` ในร้านค้า Resolve `ItemCached` ได้ถูกต้อง

3. **แผนการดำเนินงานตาม Spec:**
   - **Phase 0 (เสร็จสิ้นในขั้นนี้):** สร้าง Minimal Mod ที่โหลดใน `ModsLocal/AdvancedRDLab/`, แสดงหน้าต่าง `R&D Manager` UI + ปุ่มเปิดในเกม, และทดสอบ Save/Load ข้อมูลลง `SaveGameManager.Current.modData` ได้จริง
   - **Phase 1:** พัฒนา Core R&D Loop (Lab, Staff, RP, Projects, Market Research, Prototype, Testing, Save/Load) โดยแสดงสถานะสินค้าที่วิจัยเสร็จเป็น `Research Complete - Awaiting Market Integration` (`VirtualProduct`) อย่างตรงไปตรงมา
   - **Phase 2:** พัฒนา `GameProductAdapter` เชื่อม `ItemsGetter.RegisterModItem` + `ShelfController` + `ImportExportSettings` + `ProductMarketHelper` และทดสอบขายจริงในเกมอย่างน้อย 1 Category

---

## 5. แนวทางการอยู่ร่วมกับ Real Life Overhaul (RLO)

- สร้าง `AdvancedRDLab` เป็น Mod แยกอิสระ 100% ไม่แก้ไขไฟล์/DLL/Assets ของ `RealLifeOverhaul`
- ใช้ Namespace `AdvancedRDLab`, ModId `AdvancedRDLab`, Save Data Key `ardl_save_v1`, และ Localization Prefix `ardl.` เพื่อป้องกันการชนกันของ Key
- UI ใช้ Canvas ของ Mod เอง (พร้อมปุ่มเปิดที่ไม่ทับตำแหน่ง App เดิมของเกมและ RLO + รองรับ Hotkey และ `OptionsService`)
- ไม่เรียกใช้หรือพึ่งพา RLO assembly โดยตรง (`EnableRLOCompatibility` default = `false`)
