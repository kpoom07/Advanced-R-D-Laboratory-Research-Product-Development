# Advanced R&D Laboratory — Research & Product Development (v1.1.0)

> **Big Ambitions Official Modding SDK Mod** · Mono (`.NET Framework 4.7.2`) · Full **English & Thai** Localization (`586` keys) · **Vanilla & RealLifeOverhaul (RLO)** Compatible

Transform your empire in **Big Ambitions** by opening your own **R&D Laboratory** (`ห้องปฏิบัติการวิจัย`), hiring specialized researchers through the native recruitment workflow, stocking real vanilla raw ingredients on physical storage racks via **BizMan Logistics**, researching and launching real sellable & **Factory-manufacturable** retail products (`V1 → V2+`), earning **B2B Wholesale & Royalty Licensing** deals from 6 rival AI companies, and graduating from **R&D University**.

---

## Key Features / ฟีเจอร์หลัก

1. **Ownable Business Type: `R&D Laboratory` (`ardl:businesstype_rdlab`)**
   - Open R&D Laboratories through Big Ambitions' standard Business Creation & BizMan workflow (zero duplicate rent, fees, or payroll — works with both **Vanilla** and **RealLifeOverhaul (RLO)**).
   - Upgrade labs from **Tier 1 → Tier 4** to unlock concurrent research slots, researcher capacity, advanced equipment, and **Product Tiers 1–5**.

2. **Physical Vanilla Research Materials & Storage Racks (`Data/materials.json`)**
   - Place **`R&D Material Storage Rack`** (`rd_material_rack`, real box-holding `StorageShelf`) or standard `Storage Shelf` units inside your R&D Lab.
   - Deliver real vanilla Factory raw ingredients via **Importer → Warehouse → BizMan Logistics Manager** (set your `R&D Laboratory` as a delivery destination) or carry boxes onto lab shelves yourself.
   - Prototype, Testing, and Defect Improvement cycles check and consume real physical units directly from boxes on your lab shelves.

   | Research Category | Primary Vanilla Material (Logistics) | Accepted Alternatives |
   | :--- | :--- | :--- |
   | **Electronics** | `Integrated Circuits` | `Copper Clad Laminate`, `Capacitors`, `Transistors`, `Resistors` |
   | **Clothing** | `Fabric (Expensive)` | `Fabric (Cheap)` |
   | **Beauty** | `Hair Care Formula` | `Uncut Gems (Cheap)`, `Uncut Gems (Expensive)` |
   | **Food & Beverage** | `Baking Mix` | `Flavor Syrup`, `Sugar`, `Ground Coffee Beans`, `Caffeine Extract` |
   | **Furniture** | `Glass` | `Clay` |
   | **Home Appliance** | `Metal Wire` | `Metal Band` |
   | **Sports** | `Plastic` | `Metal Band` |
   | **Toys & Games** | `Battery` | `Paper Ream`, `Speaker` |

3. **Native R&D Staff & Skills (7 Specialized Roles)**
   - Recruited through standard Recruitment Agencies and scheduled normally on shifts: `Researcher`, `Research Director`, `Product Designer`, `Material Engineer`, `Product Engineer`, `Quality Tester`, and `Market Analyst`.
   - **Market Analyst Accuracy:** Having an active `Market Analyst` unlocks high-confidence Market Research (65–98%), tight price bands, exact consumer preferences, and Feasibility/Risk bonuses.
   - **Day-Off / Working Hours Rule:** Timed machine processes pause on days off or unstaffed hours unless the player steps in to work at the lab.

4. **Custom 3D R&D Furniture & Machines (`R&D Lab Supply Co.`)**
   - Order via Phone **Contacts → Furniture & Equipment → R&D Lab Supply Co.** or Furniture Stores.
   - Includes `3D Printer`, `Material Analyzer`, `Quality Scanner`, `Automated Prototype Line`, `Research Desk`, `Engineering Workbench`, `Studio Drafting Worktable`, `Research Sample Cabinet`, and `R&D Material Storage Rack`.

5. **End-Game Progressive R&D Economy (20x → 50x)**
   - Designed as a rewarding mid-to-late-game investment curve (further tunable via the `Research Cost %` slider in Mod Options):

   | Product Tier | Multiplier | Project Budget | Prototype (Std) | Testing | Fix Issue |
   | :--- | :---: | :---: | :---: | :---: | :---: |
   | **Tier 1** | **20x** | `$160,000` | `$50,000` | `$30,000` | `$24,000` |
   | **Tier 2** | **25x** | `$550,000` | `$162,500` | `$100,000` | `$75,000` |
   | **Tier 3** | **32x** | `$1,760,000` | `$480,000` | `$304,000` | `$224,000` |
   | **Tier 4** | **40x** | `$5,200,000` | `$1,400,000` | `$880,000` | `$640,000` |
   | **Tier 5** | **50x** | `$15,000,000` | `$4,000,000` | `$2,500,000` | `$1,750,000` |

   - Market Research: **`$50,000`** · CEO Decision Events scale dynamically by Product Tier (`20x–50x`).

6. **Native Retail + Factory Manufacturing Integration & Versioning (`V1 → V2+`)**
   - Launched products register as real `RetailProduct` items in compatible stores, Showcase Shelves, Import/Export suppliers, **and as real Factory Workstation Recipes (`FactoriesHelper.AllRecipes`)** so you can manufacture your own R&D products in player-owned Factories.
   - Track live store stock/sales, adjust retail prices inline (`-5%` / `+5%`), and develop **V2+ Next-Gen** versions with a 15% inherited RP discount.

7. **Simulated Competitor AI + B2B Wholesale & Licensing Deals**
   - 6 distinct rival archetypes (`ValueSpark Corp`, `Aurelia Atelier`, `QuickTrend Labs`, `NicheCraft Studio`, `OmniCore Industries`, `QuantumLeap R&D`) with simulated labs, cash reserves, and market competition pressure.
   - **B2B Wholesale Orders:** Rivals offer bulk OEM shipments (350–4,200 units by tier) paying instant net profit.
   - **Product Licensing & Royalties:** Rivals pay an upfront licensing fee plus daily passive royalties for 14–28 days.

8. **R&D University & Academy**
   - 5 progressive courses with scheduled On-Campus / Online (Home PC) classes, homework, in-person University final exams, First-Class Honours (+20% buff amplification), and Staff Training enrollments.

---

## Installation / วิธีติดตั้ง

1. Copy the built `AdvancedRDLab` folder (`AdvancedRDLab.dll`, `Data/`, and `Locales/`) to:
   ```text
   %USERPROFILE%\AppData\LocalLow\Hovgaard Games\Big Ambitions\ModsLocal\AdvancedRDLab\
   ```
2. Launch **Big Ambitions**, enable **Advanced R&D Laboratory** in the Mods menu, and load or start a city.
3. Open **R&D Manager** from your **Smartphone** (or press **`F8`**).

---

## Building & Testing from Source

Requires `.NET SDK 7+` and a local installation of **Big Ambitions** (default `BigAmbitionsManagedDir`: `E:\Games\Big Ambitions\Big Ambitions_Data\Managed`).

```powershell
# Build Release DLL
dotnet build AdvancedRDLab\AdvancedRDLab.csproj -c Release

# Run automated unit tests (62 tests, including EN/TH locale parity & Save Schema v5 round-trip)
dotnet run --project AdvancedRDLab.Tests\AdvancedRDLab.Tests.csproj -c Release
```

---

## Project Structure

```text
├── AdvancedRDLab/                  # Main Mod project (net472)
│   ├── Data/                       # JSON balance, categories, tiers, furniture, equipment, materials, courses
│   ├── Locales/                    # Full EN & TH localization (en.json, th.json — 586 keys)
│   └── Scripts/
│       ├── Core/                   # Config loader, runtime context, save manager, daily scheduler
│       ├── Integration/            # Native Big Ambitions adapters (BusinessType, Factory, Items, Economy, 3D Models)
│       ├── Models/                 # Save data (Schema v5), B2B, Lab, Project, Competitor, University models
│       ├── Plugin/                 # Mod entry points (InitLoad, CityLoad) & Mod Options
│       ├── Services/               # Formulas, Lab/Project managers, B2B contracts, Competitor AI, University
│       └── UI/                     # Smartphone App UI (RDLabPhoneApp, RDLabUiFactory)
├── AdvancedRDLab.Tests/            # Standalone .NET 7 unit test runner (62 tests)
├── Big_Ambitions_Advanced_RD_Lab_Mod_Spec.md
├── CHANGELOG.md
├── COMPATIBILITY_MATRIX.md
├── ASSET_AUDIT.md
├── SDK_RECONNAISSANCE.md
└── PHASE_3_4_TEST_CHECKLIST.md
```

---

## Documentation

- [CHANGELOG.md](CHANGELOG.md) — Release history (`v1.0.0` → `v1.1.0`)
- [Big_Ambitions_Advanced_RD_Lab_Mod_Spec.md](Big_Ambitions_Advanced_RD_Lab_Mod_Spec.md) — Full technical specification & Appendix B (`v1.1.0`)
- [COMPATIBILITY_MATRIX.md](COMPATIBILITY_MATRIX.md) — Vanilla vs RealLifeOverhaul (RLO) compatibility matrix
- [ASSET_AUDIT.md](ASSET_AUDIT.md) — Reuse-first asset & prefab audit
- [PHASE_3_4_TEST_CHECKLIST.md](PHASE_3_4_TEST_CHECKLIST.md) — In-game QA checklist
