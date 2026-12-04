# Asset Audit – Advanced R&D Laboratory

> **วันที่ตรวจสอบ:** 2026-12-03  
> **Asset Policy:** Reuse-first, Create-when-needed (ตาม Spec §13.2)  
> **แหล่งตรวจสอบ:** `BigAmbitions.dll`, `BigAmbitions.Items.dll`, `sdk/Assets/Mods/Example-BusinessType/`, และ Runtime Catalog (`ItemsGetter.AllItems`, `BusinessTypeHelper`)

---

## 1. ตารางตรวจสอบ Asset (Asset Audit Table)

| Required Asset / Use | Existing Game Asset Candidate | Reuse Method | Fit (Good/Partial/No) | New Asset Needed? | Reason / Evidence |
|---|---|---|---|---|---|
| **R&D Laboratory Business Icon & Office Requirements** | Cloned dynamically at runtime from Vanilla Office `BusinessType` (`BusinessTypeHelper.GetAllPlayerAvailableBusinesses("ba:buildingtype_office")`) | Direct (Runtime Clone) | Good | No | ใช้ Icon, `BusinessSimulator`, `businessRequirements`, และ `employeePrimarySkills` ของธุรกิจ Office ต้นฉบับ ทำให้เปิดในอาคารสำนักงาน (`ba:buildingtype_office`) และแสดงใน BizMan ได้ทันทีโดยไม่ต้อง Bundle Asset ใหม่ |
| **Basic Workbench** (`basic_workbench`) | `ba:itemname_officedesk1`, `ba:itemname_officedesk2left`, `ba:itemname_officedesk2right`, `ba:itemname_table1` | Direct / Logical Equipment | Good | No | โต๊ะสำนักงานและโต๊ะทำงานที่มีอยู่ในเกมรองรับ `AttachmentPointType.WorkSurface` และ `Computer` อยู่แล้ว สามารถผูกเป็น Logical Equipment ระดับ Tier 1 ได้ทันที |
| **Research Computer** (`research_computer`) | Vanilla `ItemType.Computer` items in `ItemsGetter.AllItems` + `ba:itemname_officedesk1` | Composite / Direct | Good | No | เกมมีเครื่องคอมพิวเตอร์สำนักงานและ `ComputerAttachmentPoint` อยู่แล้ว ไม่จำเป็นต้องสร้าง Model ใหม่ |
| **Testing Station** (`testing_station`) | Vanilla Office Desk + Computer / Industrial Table (`ItemType.Desk` / `ItemType.WorkSurface`) | Composite / Logical | Partial | No (Phase 1–2) | ประกอบ/อ้างอิงจากโต๊ะและอุปกรณ์สำนักงานเดิมได้ใน Phase 1–2; หากต้องการ Visual เฉพาะใน Phase 4 สามารถสร้างเพิ่มผ่าน Unity `2022.3.62f2` ได้ |
| **3D Printer** (`printer_3d`) | `ba:itemname_automatedbakingmachine` (ทดลองแล้วไม่เหมาะสม) | New Custom 3D Model | **No** | **Yes** | การ Reuse เครื่องอบขนมจากโรงงานทำให้ผู้เล่นสับสนและติด Factory Requirement ("ต้องติดตั้งกับเครื่องประกอบอาหาร") — สร้าง Model 3D Printer แยกเฉพาะ (`ARDL_Prefab_printer_3d`) พร้อมกรอบสีฟ้าและแท่นพิมพ์เรืองแสง |
| **Material Analyzer** (`material_analyzer`) | `ba:itemname_automatedbakingmachine` (ทดลองแล้วไม่เหมาะสม) | New Custom 3D Model | **No** | **Yes** | ซ้ำกับเครื่องอื่นและติด Factory Requirement — สร้าง Model โต๊ะวิเคราะห์วัสดุ + Spectrometer ทรงกระบอกสีเขียวน้ำทะเลและจอแสดงผล (`ARDL_Prefab_material_analyzer`) |
| **Quality Scanner** (`quality_scanner`) | `ba:itemname_automatedbakingmachine` (ทดลองแล้วไม่เหมาะสม) | New Custom 3D Model | **No** | **Yes** | ซ้ำกับเครื่องอื่นและติด Factory Requirement — สร้าง Model ซุ้มสแกนคุณภาพสีม่วงพร้อมแถบเลเซอร์สีเขียว (`ARDL_Prefab_quality_scanner`) |
| **Automated Prototype Line** (`automated_prototype_line`) | `ba:itemname_automatedbakingmachine` (ทดลองแล้วไม่เหมาะสม) | New Custom 3D Model | **No** | **Yes** | ซ้ำกับเครื่องอื่นและติด Factory Requirement — สร้าง Model สายพานต้นแบบพร้อมแขนกลคู่สีส้ม-ฟ้า (`ARDL_Prefab_automated_prototype_line`) |
| **R&D Material Storage Rack** (`rd_material_rack`) | Vanilla `ItemType.StorageShelf` (`cargoCapacity > 0`, `iswarehousestorage`) | Direct (Runtime Clone) | Good | No | Clone จาก `StorageShelf` จริงในเกมและล้าง Cache `BuildingHelper.ShelfItemNames` เพื่อให้วางกล่องวัตถุดิบจริงใน 3D และรับของจาก BizMan Logistics Manager ได้ทันที |
| **Research Materials (8 Categories)** | Vanilla Factory Raw Ingredients (`ba:itemname_integratedcircuits`, `ba:itemname_fabricexpensive`, `ba:itemname_haircareformula`, `ba:itemname_bakingmix`, `ba:itemname_glass`, `ba:itemname_metalwire`, `ba:itemname_plastic`, `ba:itemname_battery` + alternatives) | Direct (100% Vanilla Items) | Good | No | ใช้วัตถุดิบโรงงานที่มีอยู่จริงในเกมครบทั้ง 8 สายวิจัย สั่งนำเข้าจาก Importer → Warehouse → ส่งมาวางบนชั้นใน R&D Lab และหักสต็อกจริงผ่าน `ItemInstance.ReduceFromCargo` |
| **Product Display Models (Phase 2 Native Products)** | Vanilla `ItemType.RetailProduct` items resolved dynamically per category from `ItemsGetter.AllItems` (เช่น `ba:itemname_cheapgift`, `ba:itemname_expensivegift`, อุปกรณ์อิเล็กทรอนิกส์, เสื้อผ้า, อาหาร ฯลฯ) + `ShelfController.RegisterItemToShow(newItemId, shelfName, baseItemName)` | Direct / Variant Visual Reuse | Good | No | `Example-BusinessType` ยืนยันว่า `ShelfController.RegisterItemToShow` สามารถคัดลอกการจัดวางบนชั้นวางจากสินค้าฐานในเกมได้ และตั้ง `showBoxAsHandItem = true` + Reuse `baseItem.icon` ทำให้สินค้า R&D ที่สร้างแบบ Dynamic วางขายบนชั้นวางจริงได้โดยไม่ต้องสร้าง Prefab แยกทุกสินค้า |
| **Research UI Icons & Phone App UI** | Unity built-in UI (`UnityEngine.UI`) + Vanilla `BusinessType.icon` / `Item.icon` | Direct | Good | No | ใช้ UI Runtime ที่ไม่ชนกับ `AppName` enum และไม่ต้อง Bundle Texture ใหม่ใน Phase 1–2 |

---

## 2. สรุปการตัดสินใจด้าน Asset

- **Reuse ทันที (Phase 1–2):** 100% ของ Business Type, Workstations, Product Display Models, Shelf Placement และ Icons ใช้การ Reuse จาก Vanilla Assets ผ่าน Official API (`ItemsGetter`, `BusinessTypeHelper`, `ShelfController`, `ModdingAPI`)
- **รายการที่อาจสร้าง Custom Asset ในอนาคต (Phase 3–4 เมื่อติดตั้ง Unity `2022.3.62f2`):**
  1. Custom Icon สำหรับ `R&D Laboratory` ในหน้า Business Selection / BizMan (ปัจจุบัน Reuse จาก Office template)
  2. Custom 3D Models สำหรับอุปกรณ์เฉพาะทางระดับสูง (`ardl_3d_printer`, `ardl_material_analyzer`) หากผู้เล่นต้องการวางประดับห้องแล็บแบบเห็นโมเดลเฉพาะ
