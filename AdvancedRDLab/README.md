# Advanced R&D Laboratory — Research & Product Development (v1.1.0)

**Big Ambitions Official Modding SDK Mod** (Mono, `.NET Framework 4.7.2`, Full EN/TH Localization — 586 keys).

Transform your empire in **Big Ambitions** by opening your own **R&D Laboratory** (`ห้องปฏิบัติการวิจัย`), hiring specialized researchers through the native recruitment workflow, equipping custom 3D R&D machines and workstations, researching and launching real sellable retail products (V1 → V2+), and competing against 6 distinct **Simulated Competitor AI** companies.

---

## Key Features / ฟีเจอร์หลัก

1. **Ownable Business Type: `R&D Laboratory` (`ardl:businesstype_rdlab`)**
   - Register and open R&D Laboratories through Big Ambitions' standard Business Creation & BizMan workflow (compatible with both **Vanilla** and **RealLifeOverhaul (RLO) v1.0.36.0** with zero duplicate fees or payroll).
   - Upgrade your Lab from **Tier 1 → Tier 4** to unlock more concurrent research slots, staff capacity, advanced equipment, and Product Tiers 1–5.
2. **Native R&D Staff & Skills (7 Specialized Roles)**
   - Recruited through standard Recruitment Agencies & scheduled normally on shifts.
   - Roles: `Researcher`, `Research Director`, `Product Designer`, `Material Engineer`, `Product Engineer`, `Quality Tester`, and `Market Analyst`.
   - **Market Analyst Requirement:** Market Research reports require an active `MarketAnalyst` for high confidence (65–98%), accurate pricing bands, consumer preference insights, and project Feasibility/Risk bonuses.
   - **Day-Off / Working Hours Rule:** Timed machine processes and room animations pause on days off or unstaffed hours — unless the player personally steps in to work at the lab!
3. **Custom 3D R&D Furniture & Equipment (`R&D Lab Supply Co.`)**
   - Order directly via Phone **Contacts → Furniture & Equipment → R&D Lab Supply Co.**
   - **Custom 3D Models & Physical Storage:** `3D Printer`, `Material Analyzer`, `Quality Scanner`, `Automated Prototype Line`, `Research Desk`, `Engineering Workbench`, `Studio Drafting Worktable`, `Research Sample Cabinet`, and `R&D Material Storage Rack` (`rd_material_rack`) — a real box-holding `StorageShelf` compatible with BizMan Warehouse Logistics!
4. **Physical Vanilla Research Materials & BizMan Logistics**
   - Each of the 8 research categories consumes **real vanilla Factory raw ingredients** (`Integrated Circuits`, `Fabric`, `Hair Care Formula`, `Baking Mix`, `Glass`, `Metal Wire`, `Plastic`, `Battery` + category alternatives) directly from boxes stacked on shelves inside your R&D Lab!
   - Import raw ingredients via **Importer → Warehouse → BizMan Logistics Manager** (set your `R&D Laboratory` as a delivery destination) or carry boxes onto your lab's shelves yourself.
5. **Autonomous R&D Pipeline, High-Stakes Balance (20x–50x), Timed Machines & CEO Decisions**
   - Define a project (Category, Customer Segment, Product Tier 1–5, and Dice Randomize Name button) — your staff autonomously advance RP daily, consume physical shelf materials, and operate R&D machines over in-game hours.
   - Progressive late-game R&D investment curve (**20x at Tier 1 → 50x at Tier 5**) with tier-scaled **CEO Decision Events** (Breakthroughs, Material Strategy, Market Pivots, Defect Mitigation, Launch Approval).
6. **Native Retail + Factory Manufacturing Integration & Versioning (V1 → V2+)**
   - Launched products register directly as native sellable `RetailProduct` items in compatible stores, Showcase Shelves, Import/Export suppliers, **AND as real Factory Workstation Recipes (`FactoriesHelper.AllRecipes`)** so you can manufacture your own R&D products in player-owned Factories!
   - Track stock, units sold, revenue, adjust retail prices (`-5%` / `+5%`), and launch **V2+ Next-Gen** versions with inherited R&D bonuses without disturbing V1 sales history.
7. **Simulated Competitor AI + B2B Wholesale & Licensing Deals (`คู่แข่ง AI & ดีล B2B`)**
   - 6 distinct rival archetypes (`Budget Innovator`, `Premium Brand`, `Fast Follower`, `Niche Specialist`, `Mass Market Leader`, `Experimental Innovator`) that manage real cash reserves, open/upgrade simulated R&D labs, launch competing products, and create market pressure.
   - **B2B Monetization:** Rivals approach you with **Bulk OEM Wholesale Orders** (instant net profit) and **Product Licensing Agreements** (upfront licensing fee + daily passive royalty streams for 14–28 days).
8. **R&D University & Academy (`มหาวิทยาลัย R&D`)**
   - 5 progressive R&D courses (`Foundations`, `Materials & Prototyping`, `Product Engineering`, `Market Intelligence`, `Ph.D. R&D Leadership`) with scheduled On-Campus / Online (Home PC) classes, homework, in-person University final exams, First-Class Honours (+20% buff amplification), and Staff Training enrollments.

---

## Installation / วิธีติดตั้ง

1. Copy the `AdvancedRDLab` folder (containing `AdvancedRDLab.dll`, `Data/`, and `Locales/`) into:
   ```text
   %USERPROFILE%\AppData\LocalLow\Hovgaard Games\Big Ambitions\ModsLocal\AdvancedRDLab\
   ```
2. Launch **Big Ambitions**, enable **Advanced R&D Laboratory** in the Mods menu, and load or start a city.
3. Open **R&D Manager** from your **Smartphone** (or press **`F8`**).

---

## Mod Options

Configure directly in Big Ambitions **Settings → Mods → Advanced R&D Laboratory**:
- Enable/Disable R&D System
- Require Office Business Course for R&D Lab (enabled by default)
- Require Lab Equipment / Require Physical Vanilla Materials on Lab Shelves / Require Staff Shifts
- Enable Daily Facility Upkeep
- Research Speed, Cost, and Prototype Failure Rate sliders
- Enable/Disable Competitor AI, Competitor News Alerts, and Competitor Research Speed
- Debug Logging toggle
