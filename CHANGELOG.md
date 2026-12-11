# Changelog — Advanced R&D Laboratory

## [1.2.0] — Native Phone UI, RLO Bridges, Rival Map Manager & 3D Lab Remodel (2026-12-11)

### Native Phone App UI & Dedicated Apps (`Scripts/UI/GameUi/`)
- Rebuilt **R&D Manager** (`RDLabPhoneApp.cs`) onto a native-styled phone app host (`RDPhoneAppHost`, `RDAppShell`, `RDDataTable`, `RDInfoBox`, `RDGameUiClone`) with auto-scaling for high-DPI / 4K FullMenu layouts.
- Added dedicated **R&D Hiring** (`RDHiringPhoneApp.cs`, `RDHiringService.cs`, `GameHiringAdapter.cs`, `HiringModels.cs`) and **R&D University** (`RDUniversityPhoneApp.cs`) phone apps.
- Expanded procedural icons (`RDIconGenerator.cs`) and EN/TH localization parity (`Locales/en.json`, `Locales/th.json`).

### Real Life Overhaul (RLO) Integration (`RLOHiringBridge`, `RLOUniversityBridge`)
- Added zero-hard-dependency reflection bridges to integrate with RLO Open Roles hiring and RLO University/College courses when RLO is installed, while falling back cleanly to Vanilla systems otherwise.

### Rival Map & Physical 3D Models
- Added `GameRivalMapManager.cs` to display and track rival R&D labs on the city map.
- Upgraded procedural 3D R&D lab equipment and workstation models in `RDCustomModelBuilder.cs`, with improved machine work animations (`RDMachineWorkController.cs`) and campus controller updates (`RDUniversityCampusController.cs`).

---

## [1.1.0] — End-Game Economy, Factory Manufacturing, Competitor B2B/Licensing & Physical Vanilla Materials (2026-12-04)

### Progressive R&D Cost Rebalance (20x → 50x)
- Rebalanced `Data/product-tiers.json` (`baseProjectBudget`, `prototypeBaseCost`, `testingBaseCost`, `improvementBaseCost`) along a progressive tier curve: **Tier 1 (20x)**, **Tier 2 (25x)**, **Tier 3 (32x)**, **Tier 4 (40x)**, **Tier 5 (50x)**.
- Updated `marketResearchBaseCost` in `Data/balance.json` to **\$50,000** (25x) and scaled **CEO Decision Event** investments dynamically by Product Tier (`20x–50x`) in `ResearchProjectManager.cs`.
- Preserved Simulated Competitor AI project viability (`CompetitorAIService.cs`) so rival cash reserves do not starve under late-game player R&D scaling.

### Native Factory Manufacturing Integration (`BigAmbitions.Factories`)
- Extended `GameProductAdapter.RegisterProduct` to clone and register native `Recipe` definitions into `FactoryWorkstation.supportedRecipes` and `FactoriesHelper.AllRecipes` (with clean teardown on `UnregisterAll`).
- Added Factory Workstation readiness badges on launched product cards in the **Catalog** tab (`RDLabPhoneApp.cs`).

### Competitor B2B Wholesale Orders & Product Licensing (`B2BContractService`)
- Added `IGameEconomyAdapter.TryAddMoney` via `GameManager.ChangeMoneySafe` for safe B2B revenue payouts.
- Implemented `B2BContractService` (`B2BModels.cs`, `RDLabSaveData` Schema **v5**):
  - **Bulk OEM Wholesale Orders:** Rivals offer bulk purchase contracts (350–4,200 units by tier) crediting net OEM profit upon fulfillment.
  - **Product Licensing Agreements:** Rivals pay an upfront licensing fee plus daily passive royalties over 14–28 days.
- Added B2B deal management & active royalty tracking UI in the **Competitors** tab, native daily offer notifications, and separated **Investment (-)** vs **B2B & Licensing Revenue (+)** in the **Finance** tab.

### Physical Vanilla Research Materials & Storage Racks (`Data/materials.json`)
- Added `R&D Material Storage Rack` (`rd_material_rack`, `ardl:itemname_furnrdmaterialrack`) cloned from native `ItemType.StorageShelf` (`iswarehousestorage`) so real ingredient boxes can be stacked inside the R&D Lab.
- Enabled Warehouse Logistics delivery to `R&D Laboratory` (`GameBusinessTypeRegistrar.cs`) so **BizMan Logistics Manager** can automatically deliver all 8 primary vanilla raw ingredients (`Integrated Circuits`, `Fabric (Expensive)`, `Hair Care Formula`, `Baking Mix`, `Glass`, `Metal Wire`, `Plastic`, `Battery`) + category alternatives directly from player Warehouses to the Lab.
- Implemented live physical shelf stock detection (`BuildingHelper.CountTotalResourcesInStock`) and real box consumption (`ItemInstance.ReduceFromCargo` + `BuildingHelper.RemoveEmptyCargo`) during Prototype, Testing, and Defect Improvement cycles, gated by a `Require Physical Vanilla Materials on Lab Shelves` Mod Option toggle.
- Verified **62/62** automated unit tests passing with **0 warnings / 0 errors** and **586** EN/TH locale keys in 100% parity.

---

## [1.0.0] — Full Release (Phase 0 – Phase 4)

### Phase 0 — SDK Reconnaissance & Foundation
- Verified Big Ambitions Mono Managed DLLs and RLO `v1.0.36.0` compatibility (`SDK_RECONNAISSANCE.md`, `ASSET_AUDIT.md`, `COMPATIBILITY_MATRIX.md`).
- Established JSON data-driven architecture (`Data/*.json`), `GameInstance.modData` save persistence, and EN/TH localization parity.

### Phase 1 — Ownable Business Type, Native Staff, Furniture/Equipment & Autonomous R&D
- Registered ownable `R&D Laboratory` BusinessType (`ardl:businesstype_rdlab`) with custom procedural Lab Flask icon.
- Registered 7 native R&D skills into `SkillHelper` and `RecruitmentAgencySettings` (zero instant hire, zero duplicate payroll).
- Separated R&D Furniture (`rd_desk`, `rd_chair`, `rd_storage`, `rd_worktable`) and Equipment (`basic_workbench`, `research_computer`, `testing_station`, `printer_3d`, `material_analyzer`, `quality_scanner`, `advanced_simulation`, `automated_prototype_line`) with early `InitializationLoad` registration and `R&D Lab Supply Co.` Phone Supplier.
- Built distinct procedural 3D models for all 4 specialized R&D machines, Research Desk, Engineering Workbench, Studio Drafting Worktable, and Research Sample Cabinet with `NavMeshObstacle` carving and continuous indoor employee work actions.
- Implemented timed hourly machine processes, autonomous daily R&D progression, CEO Decision Events, and Day-Off / Player-Working enforcement.
- Built modern rounded dark-navy 2-column **R&D Manager** Smartphone App UI with procedural 9-sliced rounded sprites, Dice name randomizer, and Market Analyst accuracy system.

### Phase 2 — Native Retail Product Integration
- Cloned and registered launched R&D products into `ItemsGetter`, compatible `BusinessType.businessProducts`, `ShowcaseShelf` / `ShelfController`, `ImportExportSettings`, and `ProductMarketHelper`.
- Added live store stock/sales tracking and inline `-5%` / `+5%` retail price controls in the Catalog tab.

### Phase 3 — Competitor AI, Lab Tier Upgrades & Product Versioning
- Added 6-archetype `Simulated Competitor AI` (`CompetitorAIService`) with real cash accounting, simulated R&D Lab expansion, autonomous rival projects, Fast Follower reaction, Competitor News alerts, and market competition pressure.
- Added Lab Tier Upgrades (`Tier 1 → Tier 4`), Product Tier selection (`Tier 1–5`), and Product Versioning (`Develop V2+` with 15% inherited RP bonus).
- Upgraded Save Schema to v3 with automatic v2 → v3 migration.

### Phase 4 — Polish, Verification & Release Packaging
- Audited unload/cleanup lifecycles, responsive 8-tab navigation widths (EN & TH), and v2 → v3 save serialization round-trip integrity.
- Passed **30/30** automated unit tests with **0 warnings / 0 errors** and **315** EN/TH locale keys in 100% parity.
- Packaged clean distributable release archive (`Release/AdvancedRDLab_v1.0.0.zip`).
