# Big Ambitions – Advanced R&D Laboratory Mod

> **เอกสารสำหรับ AI Coding Agent**  
> ชื่อ Mod: `Advanced R&D Laboratory`  
> ชื่อระบบ: `Research & Product Development`  
> เป้าหมาย: เพิ่ม `R&D Laboratory` เป็นประเภทธุรกิจใหม่ที่ผู้เล่นเปิดกิจการและบริหารได้จริง เพื่อวิจัยสินค้าใหม่ คิดค้นต้นแบบ ทดสอบ ปรับปรุง และนำสินค้าออกสู่ตลาดใน Big Ambitions  
> สถานะเอกสาร: Product / Technical Specification  
> **Asset Direction:** Reuse-first, Create-when-needed — ใช้ Model/Prefab/อุปกรณ์/สินค้า/ไอคอนที่มีอยู่ใน Big Ambitions ก่อน แต่สามารถสร้าง Asset ใหม่ได้เมื่อ Asset เดิมไม่เหมาะสมหรือไม่มีให้ใช้ โดยต้องบันทึกเหตุผลใน `ASSET_AUDIT.md`
> ภาษาเอกสาร: ไทย (ชื่อ Class, Method, Key และ Identifier ใช้ภาษาอังกฤษ)

---

## 1. เป้าหมายของ Mod

สร้าง `R&D Laboratory` ให้เป็น **ประเภทธุรกิจใหม่ (New Ownable Business Type)** ใน Big Ambitions ผู้เล่นต้องเลือกเปิดกิจการ R&D ได้จากขั้นตอนเปิดธุรกิจ จัดหาสถานที่ ตกแต่ง/ติดตั้งอุปกรณ์ จ้างนักวิจัย บริหารต้นทุน และพัฒนาผลิตภัณฑ์เพื่อออกสู่ตลาด ไม่ใช่เพียงเมนูโทรศัพท์หรือระบบปลดล็อกสินค้าที่แยกจากระบบธุรกิจ

ผู้เล่นต้องสามารถ:

1. เลือก `R&D Laboratory` จากรายการประเภทธุรกิจใหม่ แล้วเปิดกิจการในฐานะธุรกิจที่ผู้เล่นเป็นเจ้าของ
2. เช่าหรือซื้อพื้นที่สำนักงาน/พื้นที่ที่รองรับเพื่อใช้เป็นสถานที่ตั้งห้องแล็บ R&D
3. เลือกระดับและขยายขนาดห้องแล็บ
4. ซื้อหรือปลดล็อกอุปกรณ์วิจัย
5. จ้างพนักงานวิจัยที่มีความเชี่ยวชาญแตกต่างกัน
6. สำรวจตลาดเพื่อหาโอกาสและความต้องการของลูกค้า
7. เริ่มโครงการพัฒนาผลิตภัณฑ์ใหม่
8. พัฒนาสูตร/แบบ/คุณสมบัติ และสร้าง Prototype
9. ทดสอบคุณภาพ ปรับปรุง และแก้ปัญหาของต้นแบบ
10. ได้ผลิตภัณฑ์สำเร็จรูปที่มีต้นทุน คุณภาพ และกลุ่มลูกค้าเป้าหมาย
11. เปิดตัวสินค้า นำสินค้าเข้าสู่ระบบขาย และติดตามผลตอบรับของตลาด
12. วิจัยต่อยอดสินค้าเดิมเพื่อออก Version ใหม่ได้
13. บริหารค่าใช้จ่าย ความเสี่ยง และผลตอบแทนจากการลงทุนวิจัย

**หลักการสำคัญ:** ผลิตภัณฑ์ที่วิจัยสำเร็จต้องมีผลต่อ Gameplay จริง โดยเฉพาะระบบสินค้า สต็อก การตั้งราคา และยอดขาย หากยังเชื่อมต่อ Product/Sales API ของเกมไม่ได้ ห้ามแสดงว่าสินค้านั้นวางขายได้จริง ให้แสดงสถานะ `Research Complete - Awaiting Market Integration` แทน

## 2. แนวทางการพัฒนาและข้อจำกัดที่ต้องทราบ

### 2.1 ใช้ Official Big Ambitions Modding SDK เป็นแนวทางหลัก

- Official Community confirmation: EA 0.11 mod support includes a sample Mod showing how to add a new Business Type and Items: https://forum.bigambitionsgame.com/t/modding-support-for-new-business-types/6196
- Repository: https://github.com/hovgaardgames/bigambitions
- SDK ใช้ Unity `2022.3.62f2`
- ต้องเปิดโปรเจกต์ด้วย Unity เวอร์ชันที่กำหนด และ Import Game DLLs ตามขั้นตอนของ SDK
- สร้างและติดตั้ง Mod ผ่าน `Big Ambitions > Mod Builder > Build & Install`
- ตำแหน่งติดตั้ง Local Mod ใช้โฟลเดอร์ `ModsLocal`
- การอัปเดตเกมอาจทำให้ Game DLLs เปลี่ยน ต้อง Import DLLs ใหม่ก่อนตรวจสอบปัญหา Build
- ใช้ Manifest ของ SDK สำหรับ Metadata, Localization, Dependencies และ Asset Bundles ตามความสามารถที่ SDK รองรับ

**ห้ามเดา API หรือชื่อ Method ของเกมเอง** ก่อน Implement ให้ AI Agent ตรวจสอบตัวอย่าง Mod, SDK source, Manifest และ Game DLLs ที่ติดตั้งจริงก่อนทุกครั้ง

### 2.2 Framework ทางเลือก

มี Community Framework ชื่อ `ZGD_BA Framework` สำหรับ BepInEx/IL2CPP ซึ่งมี API ด้าน Economy, Business, Employees, UI, Phone Apps และ Save Data แต่เป็นคนละแนวทางกับ Official SDK

- Nexus: https://www.nexusmods.com/bigambitions/mods/12
- Framework ต้องใช้ BepInEx 6 IL2CPP และมี API reference อยู่ในไฟล์ Release
- **ห้ามกำหนดให้เป็น Dependency โดยอัตโนมัติ** ให้เลือก Framework ตามความเหมาะสมหลังตรวจสอบ SDK จริง
- ห้ามนำโค้ดหรือ Assets ของ Framework มา Bundle ซ้ำโดยไม่ได้รับอนุญาต

### 2.3 การทำงานร่วมกับ Real Life Overhaul (RLO)

ผู้เล่นมีการใช้ `Real Life Overhaul` อยู่แล้ว โดย RLO มีระบบสายธุรกิจเทคโนโลยี เช่น AI Labs, Tech Firms, Startups และระบบเศรษฐกิจของตัวเอง

แนวทางที่ต้องทำ:

- สร้าง Advanced R&D Laboratory เป็น Mod แยกอิสระ
- ไม่แก้ไข Source, DLL, Assets หรือไฟล์ภายในของ RLO
- ไม่ Fork หรือสร้าง Mod ที่เป็นการดัดแปลง RLO โดยตรง
- ไม่ใช้ Asset ของ RLO โดยไม่ได้รับอนุญาต
- ต้องทดสอบเปิด Mod ทั้งสองพร้อมกัน
- ให้ RLO Compatibility เป็น Optional Adapter เท่านั้น และเปิดใช้เมื่อพบ API/Integration Point ที่เปิดเผยและได้รับอนุญาตจริง
- ถ้าไม่มี API สำหรับเชื่อมต่อ ให้ทั้งสอง Mod ทำงานแยกกันได้โดยไม่ Error
- RLO มีระบบธุรกิจ พนักงาน การรับสมัครงาน ทักษะ/ตำแหน่งงาน ตารางกะ ใบอนุญาต และการบริหารบริษัทอยู่แล้ว แต่ R&D Laboratory ของ Mod นี้ต้องเป็น Business Type คนละ ID และมี Gameplay คนละแบบ: เน้นวิจัยและพัฒนาผลิตภัณฑ์ใหม่ที่นำไปผลิต/จำหน่ายได้ รวมถึงสัญญาวิจัยและ IP Licensing ไม่ใช่การทำธุรกิจซอฟต์แวร์/บริการ AI ของ RLO
- **กฎการเปิดธุรกิจและการจ้างงานต้องยึดระบบต้นฉบับ:** เมื่อ RLO ติดตั้งและระบบย่อยที่เกี่ยวข้องเปิดใช้งาน ให้ทำงานร่วมกับกฎ/Workflow ของ RLO ในส่วนที่ RLO ควบคุม; เมื่อไม่มี RLO หรือระบบย่อยนั้นถูกปิด ให้กลับไปใช้กฎและ Workflow ของ Big Ambitions Vanilla
- ห้ามสร้างระบบเปิดธุรกิจหรือ HR แยกที่ช่วยให้ผู้เล่นข้ามเงื่อนไขของเกม/RLO ได้ ห้ามสร้างพนักงานฟรีหรือกำหนดเงินเดือน/ตารางงานที่หลบระบบเดิม
- ห้ามเขียนทับหรือ Reuse Business Type ID ของ RLO และห้ามบังคับให้ผู้เล่นต้องติดตั้ง RLO เพื่อใช้งาน R&D Laboratory

แหล่งอ้างอิง RLO (ต้องตรวจสอบ Source/Version ที่ผู้เล่นใช้งานจริงก่อน Implement):
- Repository และ Developer Docs: https://github.com/AdultCudi/real-life-overhaul
- Staff and roles: https://github.com/AdultCudi/real-life-overhaul/blob/main/docs/features/staffing.md
- Hiring professionals: https://github.com/AdultCudi/real-life-overhaul/blob/main/docs/features/tech-hiring.md
- Running a business (staff, insurance, tax, licences): https://github.com/AdultCudi/real-life-overhaul/blob/main/docs/features/economy-company.md
- New kinds of shop / Business Manager registration: https://github.com/AdultCudi/real-life-overhaul/blob/main/docs/features/shops.md

### 2.4 กฎบังคับ: Vanilla/RLO Rules Compatibility (Business Creation & Employment)

นี่เป็นข้อกำหนดระดับสูงสุดของระบบธุรกิจและพนักงาน ห้าม AI Agent สร้างกฎใหม่เพื่อให้ R&D Lab เปิดง่ายหรือจ้างคนง่ายกว่าธุรกิจประเภทอื่นโดยไม่มีเหตุผลจากระบบต้นฉบับ

**ลำดับการเลือก Rules Provider**

1. ตรวจสอบตอนเริ่มเกมว่า RLO ติดตั้งอยู่หรือไม่ และตรวจสอบด้วยว่าระบบย่อยที่เกี่ยวข้องของ RLO ถูกเปิดใช้งานหรือปิดไว้ ห้ามตรวจแค่การมี DLL แล้วสมมติว่าทุก Feature เปิดอยู่
2. ถ้า RLO และระบบย่อยที่เกี่ยวข้องทำงานอยู่ ให้ใช้ Integration Point/Public API ของ RLO และปฏิบัติตาม Rules/Workflow ของ RLO สำหรับเรื่องที่ RLO เป็นเจ้าของ เช่น การรับสมัครผู้เชี่ยวชาญ การจัด Role/Staffing การจ่ายค่าจ้าง การขึ้นเงินเดือน การขาดงาน/ลาป่วย Overtime/Strike ตารางกะ และใบอนุญาตที่เกี่ยวข้อง
3. ใช้ระบบ Native ของ Big Ambitions สำหรับกลไกพื้นฐานที่ RLO ไม่ได้แทนที่ เช่น การลงทะเบียน Business Type, Property/Lease, Business Instance, Employee Instance, Workstation, Schedule, Economy และ Save/Load ตาม API ที่ตรวจพบจริง
4. ถ้าไม่มี RLO หรือ RLO ปิดระบบย่อยนั้น ให้ใช้ระบบ Native ของ Big Ambitions ในเรื่องนั้น ห้ามทำให้ RLO เป็น Dependency บังคับ
5. ถ้า API ที่จำเป็นไม่มี ให้หยุดและบันทึกข้อจำกัดใน `SDK_RECONNAISSANCE.md` พร้อมเสนอ Compatibility Fallback ที่ไม่ข้ามกฎเดิม ห้ามคัดลอกโค้ด/Asset ของ RLO มาใช้โดยอัตโนมัติ และห้ามอ้างว่าเชื่อมต่อ RLO แล้วหากยังไม่มี Integration Point ที่พิสูจน์ได้

**กฎสำคัญ:**
- ตรวจสอบ Version ของเกม, Official SDK, RLO และ RLO feature toggles ที่ใช้ทดสอบ แล้วบันทึกไว้ใน `COMPATIBILITY_MATRIX.md`
- อย่าฝังค่าเงินเดือน ค่ารับสมัคร จำนวนพนักงานขั้นต่ำ ค่าธรรมเนียม ใบอนุญาต ระยะเวลา/วันทำงาน หรือข้อกำหนดเปิดกิจการเป็นตัวเลขตายตัว หากกฎต้นฉบับมี Catalogue/Config/Rules ให้ดึงค่าจากแหล่งนั้น
- ไม่สร้างใบอนุญาตที่ไม่เกี่ยวกับลักษณะของ R&D Lab (เช่น Food Hygiene หรือ Alcohol) เพียงเพราะ RLO มีระบบ License; ตรวจจากประเภทกิจการและกิจกรรมจริงก่อนว่าใบอนุญาตใดใช้บังคับ
- ไม่บังคับให้ผู้เล่นมีเงิน/การศึกษา/ระดับธุรกิจ/จำนวนพนักงาน/ประสบการณ์เพิ่มจาก Vanilla/RLO เว้นแต่ R&D Lab มีข้อกำหนดเฉพาะที่พิสูจน์ได้จากระบบเกมหรือเป็นต้นทุนการติดตั้งอุปกรณ์ที่ผู้เล่นเลือกซื้อจริง
- ถ้ากฎของ Vanilla กับ RLO ต่างกัน ให้ RLO เป็น Rules Provider เฉพาะส่วนที่ RLO เปิดใช้งานและดูแลอยู่; ส่วนที่ RLO ไม่ได้เปลี่ยนให้ใช้ Vanilla ห้ามนำกฎของทั้งสองระบบมาซ้อนจนคิดเงินหรือบังคับเงื่อนไขซ้ำ
- UI ของ R&D Manager มีหน้าที่แสดง/สั่งงานข้อมูลเท่านั้น ไม่ใช่ช่องทางลัดสำหรับเปิดธุรกิจหรือจ้างพนักงานนอก Workflow มาตรฐาน

---

## 3. Gameplay Core Loop

```text
Open New Business Type: R&D Laboratory
        |
        v
Select / Rent / Buy Business Property
        |
        v
Register Business & Set Up Lab
        |
        v
Install Equipment ---- Hire Researchers
        |                       |
        +-----------+-----------+
                    v
             Market Research
                    |
                    v
          Create Research Project
                    |
                    v
          Concept & Feasibility
                    |
                    v
              Prototype
                    |
                    v
          Testing & Improvement
                    |
                    v
          Product Approval
                    |
                    v
           Product Launch
                    |
                    v
        Manufacturing / Supply
                    |
                    v
          Store / Market Sales
                    |
                    v
         Sales & Customer Feedback
                    |
                    v
          Research Next Version
```

ผู้เล่นต้องมีตัวเลือกตัดสินใจในแต่ละขั้นตอน เช่น ลดงบประมาณเพื่อประหยัดเงินแต่เพิ่มโอกาสล้มเหลว หรือเพิ่มรอบทดสอบเพื่อเพิ่มคุณภาพแต่ใช้เวลานานขึ้น

## 4. ประเภทธุรกิจใหม่: R&D Laboratory (New Ownable Business Type)

### 4.1 นิยามประเภทธุรกิจ

`R&D Laboratory` ต้องเป็น **Business Type ใหม่ที่ผู้เล่นเปิดกิจการและเป็นเจ้าของได้จริง** ไม่ใช่แค่ห้องแล็บที่ผูกกับ Phone App, ไม่ใช่ Furniture Upgrade ของสำนักงานเดิม และไม่ใช่การเปลี่ยนชื่อ/Reskin ธุรกิจประเภทอื่น

| Field | Requirement |
|---|---|
| Display Name | R&D Laboratory |
| Suggested Type ID | `ResearchAndDevelopmentLab` (ตรวจรูปแบบ ID ที่ SDK กำหนดก่อนใช้จริง) |
| Business Class | Office / Research (ประเภทธุรกิจสำนักงานที่ให้บริการแบบดิจิทัล/งานวิจัย ไม่พึ่ง Walk-in Customers) |
| Ownership | ผู้เล่นเปิดกิจการ เป็นเจ้าของ ปิดกิจการ และบริหารได้ผ่านระบบธุรกิจหลัก |
| Location | เช่าหรือซื้อพื้นที่สำนักงาน/พื้นที่ที่ SDK อนุญาตให้ใช้กับ Custom Business Type |
| Employees | Research Director, Researcher, Product Designer, Engineer, Tester และ Market Analyst |
| Core Operations | Research Projects, Prototyping, Testing, Product Launch, Research Contracts และ IP Licensing |
| Main Costs | ค่าเช่า/สถานที่ เงินเดือน อุปกรณ์ วัสดุทดสอบ ค่าสาธารณูปโภค และค่าใช้จ่ายโครงการ |
| Main Outputs | ผลิตภัณฑ์ใหม่ สิทธิบัตร/License ผลวิจัย และรายได้จากสัญญาวิจัย |

ข้อบังคับด้าน Business Integration:

- ประเภทธุรกิจต้องปรากฏในหน้าหรือขั้นตอน `Open New Business` / Business Type Selection ของเกม
- เมื่อเปิดกิจการแล้ว ต้องปรากฏใน Business Manager (BizMan) หรือระบบบริหารธุรกิจมาตรฐานที่ SDK รองรับ พร้อมชื่อธุรกิจ สถานที่ สถานะการดำเนินงาน พนักงาน และการเงิน
- ต้องรองรับการ Save/Load, การปิดกิจการ และการเปิดหลายสาขาตามข้อจำกัดของระบบธุรกิจเกม
- ต้องมีเงื่อนไขสถานที่และเฟอร์นิเจอร์/อุปกรณ์ที่สัมพันธ์กับการดำเนินงานจริง ไม่ใช่แค่กดปุ่มเริ่มวิจัยจากเมนูโทรศัพท์
- ห้องแล็บแต่ละแห่งเป็นคนละ Business Instance มีพนักงาน อุปกรณ์ งบประมาณ Project Slot และค่าใช้จ่ายของตัวเอง
- R&D Lab เป็นธุรกิจสำนักงานแบบ B2B ไม่ต้องมีลูกค้าเดินเข้าร้านเหมือนธุรกิจ Retail

### 4.2 โมเดลการดำเนินธุรกิจและรายได้

R&D Laboratory ต้องมีทั้งต้นทุนและช่องทางสร้างรายได้ เพื่อให้เป็นธุรกิจที่บริหารได้ ไม่ใช่เพียง Cost Center:

1. **Product Development:** วิจัยสินค้าใหม่เพื่อให้บริษัทผู้เล่นนำไปผลิต/จำหน่ายผ่าน Factory, Warehouse, Importer หรือ Retail Business ตาม API ที่เชื่อมต่อได้ รายได้จากยอดขายสินค้าต้องเกิดในช่องทางขายจริงเท่านั้น ห้ามบวกยอดขายซ้ำในบัญชี R&D Lab
2. **Research Contracts:** รับงานวิจัยจากลูกค้าองค์กร/บริษัทจำลอง มีขอบเขตงาน งบประมาณ Deadline และเกณฑ์คุณภาพ ส่งงานสำเร็จจึงได้รับค่าจ้าง
3. **IP Licensing:** ให้สิทธิ์ใช้แบบผลิตภัณฑ์/สูตร/เทคโนโลยีแก่บริษัทอื่น และรับค่า License/Royalty เมื่อระบบเศรษฐกิจรองรับ
4. **Research Grants (Optional):** เงินสนับสนุนโครงการวิจัยตามเงื่อนไข Milestone ไม่ใช่เงินฟรีแบบไม่มีเงื่อนไข

รายได้ข้อ 2–4 อาจใช้ Virtual B2B Market เป็น Fallback หากไม่มี Native Contract/License API แต่ UI และ Finance Ledger ต้องระบุว่าเป็น `Mod Simulated Revenue` ให้ชัดเจน

### 4.3 การเปิดกิจการและเริ่มต้นห้องแล็บ (ใช้กฎ Vanilla/RLO)

การสร้างธุรกิจต้องเริ่มจาก Workflow เปิดกิจการมาตรฐานของเกม ไม่ทำหน้า Register Business แยก และไม่ให้ R&D Manager สร้าง Business Instance โดยข้ามเงื่อนไขของเกม/RLO

1. ผู้เล่นเลือก `R&D Laboratory` จากรายการประเภทธุรกิจ/ขั้นตอนเปิดกิจการมาตรฐานที่ Mod ลงทะเบียนไว้
2. ใช้กฎเดียวกับ Business Type ที่ใกล้เคียงกันของระบบที่ใช้งานอยู่ สำหรับการตรวจสิทธิ์เปิดกิจการ การเลือก Property/Office การเช่าหรือซื้อ การวางมัดจำ/ค่าเช่า และการผูกสถานที่กับ Business Instance
3. เรียกเก็บเฉพาะค่าใช้จ่ายที่เกิดจาก Workflow มาตรฐานและสิ่งที่ผู้เล่นเลือกซื้อ/ติดตั้งจริง ห้ามเพิ่ม Registration Fee หรือ Hidden Setup Fee ใหม่ที่ทำให้ R&D Lab มีข้อได้เปรียบ/เสียเปรียบโดยไม่มี Rule รองรับ
4. หลังเปิดกิจการ ให้ผู้เล่นจัด Lab Tier และซื้อ/ติดตั้ง Equipment ตามระบบซื้อของ/เฟอร์นิเจอร์/อุปกรณ์ของเกม โดยต้นทุน Lab Tier ในตาราง Balance ต้องเป็นต้นทุนอุปกรณ์/การ Upgrade ที่มองเห็นและตรวจสอบได้ ไม่ใช่ค่าธรรมเนียมลับตอนจดทะเบียนธุรกิจ
5. รับสมัครพนักงานผ่าน Recruitment Workflow มาตรฐานของ Rules Provider ที่เลือกอยู่ (ดูหัวข้อ 5) และจัด Workstation/Desk/Shift ตามเงื่อนไขของเกม/RLO
6. อย่าบังคับให้ต้องมี Researcher อย่างน้อย 1 คนเพื่อ “จดทะเบียน/สร้าง” ธุรกิจ หาก Vanilla/RLO ไม่ได้บังคับกับ Business Type เทียบเคียง ให้เปิดกิจการได้แต่แสดงสถานะ `Understaffed` หรือ `SetupRequired` จนกว่าจะมีพนักงาน/อุปกรณ์เพียงพอสำหรับเริ่ม Research Project
7. สถานะ `Operational` และสิทธิ์เริ่ม Project ต้องตรวจจากเงื่อนไขที่จำเป็นจริง เช่น สถานที่พร้อม อุปกรณ์ที่ Project ต้องใช้ พนักงานที่มี Shift/Workstation และงบประมาณที่จ่ายได้ โดยอิงกฎต้นฉบับและ Project Requirements ที่ระบุไว้ล่วงหน้า

**ห้ามเพิ่มเงื่อนไขการเป็นเจ้าของธุรกิจที่ไม่มีในต้นฉบับ:** ห้ามกำหนดขั้นต่ำด้านเงินสด, จำนวนธุรกิจเดิม, Level ผู้เล่น, วุฒิการศึกษา, ชื่อเสียง หรือจำนวนพนักงาน เพื่อใช้เป็นประตูบังคับการเปิด R&D Lab เว้นแต่มี API/Rule ต้นฉบับที่ใช้กับธุรกิจประเภทนั้นจริง

Phone App `R&D Manager` เป็นเครื่องมือบริหารเชิงลึกและดู Research Pipeline เท่านั้น ไม่ใช่สิ่งทดแทน Business Selection/BizMan และไม่ใช่ช่องทาง bypass กฎการเปิดธุรกิจหรือจ้างงาน

### 4.3.1 Compatibility Scenarios สำหรับการเปิดธุรกิจ

| Runtime Scenario | Rules ที่ต้องใช้ | สิ่งที่ห้ามทำ |
|---|---|---|
| Vanilla only | Business creation, property และ economy rules ของ Big Ambitions | ห้ามบังคับใช้ RLO-only licensing หรือ hiring rules |
| RLO installed + Business/Company feature enabled | Native business registration ร่วมกับ RLO business policies ที่ตรวจพบว่า apply กับ R&D Lab จริง | ห้ามทำระบบใบอนุญาต/ค่าปรับ/ภาษีซ้ำกับ RLO |
| RLO installed + Staffing/Recruitment enabled | ใช้ RLO hiring/staffing integration สำหรับตำแหน่งที่ RLO รองรับ พร้อม Native Employee/Schedule เป็นแหล่งข้อมูลหลักตาม API | ห้ามสร้างพนักงานฟรีหรือใช้ปุ่ม Instant Hire ข้าม candidate pool |
| RLO installed but relevant feature disabled | Fallback เฉพาะส่วนที่ปิดไปยัง Native Vanilla | ห้าม force-enable RLO feature หรือทำให้ Mod อื่นเปิดกลับเอง |
| RLO version/API mismatch | ปิด Adapter ที่ไม่ผ่าน Compatibility Check แล้วใช้ Native fallback เท่าที่ทำได้ | ห้ามเรียก Method ที่ไม่มีอยู่หรือทำให้เกม Crash |

Phone App `R&D Manager` ต้องแสดง Compatibility Status แบบอ่านอย่างเดียว เช่น `Vanilla Rules`, `RLO Staffing Active`, `RLO Business Rules Active` เพื่อให้ผู้เล่นทราบว่าใช้ Rules Provider ใด

### 4.4 ข้อกำหนดด้าน SDK และ Fallback

ก่อน Implement ให้ตรวจสอบ Official Modding SDK และ Sample Mod ของ EA 0.11 ที่แสดงการเพิ่ม Business Type และ Items ใหม่ รวมถึงตรวจสอบ API/ตัวอย่างจากเวอร์ชัน SDK ที่ตรงกับเกมที่ผู้เล่นติดตั้งอยู่

- **เป้าหมายบังคับ:** เพิ่ม Custom Business Type ใหม่และลงทะเบียนเข้ากับระบบเปิดธุรกิจ/บริหารธุรกิจของเกม
- หากระบบ Interior/Asset บางส่วนยังไม่รองรับ ให้ใช้ Office Property และ Furniture/Workstation ที่มีอยู่เป็นชั่วคราวได้ แต่ต้องยังคงเป็น Business Type ใหม่ใน Business Selection และ BizMan
- ห้ามลดขอบเขตเหลือเพียง Phone App หรือใช้สำนักงานเดิมเป็นชื่อแฝงแล้วรายงานว่าเสร็จสมบูรณ์
- หาก SDK/API ไม่สามารถลงทะเบียน Custom Business Type ได้จริง ให้หยุดที่ Technical Proof of Concept และรายงาน Blocker พร้อม API/ข้อจำกัด ห้ามทำ Fallback ที่ทำให้ความต้องการหลักหายไป
- ห้ามแก้ Save หรือ Game Data ด้วยวิธีเสี่ยงเพื่อบังคับให้เกิดประเภทธุรกิจ

### 4.5 ระดับห้องแล็บ

ตัวเลขด้านล่างเป็นค่า Balance เป้าหมายสำหรับต้นทุนอุปกรณ์/การ Upgrade ที่ผู้เล่นเลือกซื้อ ปรับได้จาก Config และต้องทดสอบกับ Economy จริงในเกม โดยห้ามใช้เป็น Registration Fee/Hidden Setup Fee ที่เก็บอัตโนมัติตอนเปิดธุรกิจ เว้นแต่ Workflow Native/RLO กำหนดค่าธรรมเนียมลักษณะเดียวกันไว้จริง

| Tier | ชื่อ | Equipment / Fit-out Budget | Daily Upkeep | Research Slots | Researcher Capacity | ความสามารถ |
|---|---|---:|---:|---:|---:|---|
| 1 | Basic Lab | $25,000 | $250 | 1 | 3 | วิจัยสินค้า Tier 1 |
| 2 | Professional Lab | $100,000 | $900 | 2 | 8 | วิจัย Tier 1–2, ทดลองได้เพิ่ม |
| 3 | Advanced Lab | $350,000 | $2,500 | 3 | 15 | วิจัย Tier 1–3, ลดความเสี่ยง Prototype |
| 4 | Innovation Center | $1,000,000 | $7,000 | 5 | 30 | วิจัยขั้นสูง, วิจัยพร้อมกันหลายโครงการ |

ข้อกำหนด:

- ผู้เล่นเริ่มต้นได้ด้วย Basic Lab เท่านั้น
- การ Upgrade ต้องเสียเงินและอาจต้องมี Research Milestone
- ค่า Upkeep คิดตามรอบเวลาของเกม ไม่ใช่ทุก Frame
- หากเงินไม่พอ ให้แจ้งเตือนและลดประสิทธิภาพ/หยุดโครงการตาม Config ไม่ควรลบ Project หรือ Research Progress
- Research Slot หมายถึงจำนวนโครงการที่กำลังดำเนินการพร้อมกัน

### 4.6 อุปกรณ์วิจัย

อุปกรณ์มีผลต่อความเร็ว คุณภาพ และความเสี่ยงของการวิจัย รายการด้านล่างเป็น **บทบาทเชิง Gameplay** ไม่ได้บังคับว่าต้องสร้าง 3D Model ใหม่ทุกชิ้น

| Equipment ID | ชื่อแสดงผล | ราคาเริ่มต้น | ผลต่อระบบ | แนวทาง Asset เริ่มต้น |
|---|---|---:|---|---|
| `basic_workbench` | Basic Workbench | $5,000 | ปลดล็อกการสร้าง Prototype | ใช้โต๊ะทำงาน/โต๊ะช่างเดิมที่เหมาะสม |
| `research_computer` | Research Computer | $12,000 | เพิ่ม Research Speed | ใช้คอมพิวเตอร์ จอ และโต๊ะเดิม |
| `testing_station` | Testing Station | $18,000 | เพิ่ม Testing Quality | ประกอบจากโต๊ะ อุปกรณ์ และจอเดิมก่อน |
| `3d_printer` | 3D Printer | $25,000 | ลดต้นทุน/เวลาการทำต้นแบบบางประเภท | ใช้ Model เครื่องจักรเดิมที่ใกล้เคียง หรือสร้างใหม่ถ้าไม่มี |
| `material_analyzer` | Material Analyzer | $35,000 | ลดความเสี่ยงจากวัตถุดิบและวัสดุ | ใช้เครื่องมือ/อุปกรณ์อุตสาหกรรมเดิมก่อน |
| `quality_scanner` | Quality Scanner | $45,000 | เพิ่มความแม่นยำในการตรวจคุณภาพ | ใช้เครื่องสแกน/อุปกรณ์สำนักงานหรือโรงงานเดิมก่อน |
| `advanced_simulation` | Advanced Simulation System | $100,000 | เพิ่มประสิทธิภาพการทดสอบ Tier สูง | ใช้คอมพิวเตอร์/จอหลายชุดหรือ Server Asset เดิมก่อน |
| `automated_prototype_line` | Automated Prototype Line | $250,000 | ลดเวลา Prototype และรองรับหลายโครงการ | ใช้เครื่องจักร/สายการผลิตเดิมก่อน; สร้างใหม่เมื่อจำเป็น |

**Reuse-first rule:** ให้ค้นหาและนำ Furniture, Workstation, Computer, Industrial Machine, Retail Product และ Prop ที่มีอยู่ในเกมมาใช้ก่อน โดยอุปกรณ์ R&D แต่ละชนิดสามารถเป็น Logical Equipment ที่ผูกกับ Model เดิมหนึ่งชิ้นหรือประกอบจากหลายชิ้นได้ ไม่จำเป็นต้องมี Model เฉพาะตัวทุก ID

อุปกรณ์ต้องมีเงื่อนไขการใช้งานตาม Lab Tier และ Product Category ห้ามให้ผู้เล่นซื้ออุปกรณ์ Tier สูงมาใช้ใน Basic Lab หากยังไม่ได้ Upgrade ทั้งนี้ อนุญาตให้สร้าง Model ใหม่สำหรับอุปกรณ์ที่ไม่มี Asset เดิมเหมาะสม โดยต้องทำตาม Asset Policy ในหัวข้อ 13.2

### 4.7 สถานะห้องแล็บ

- `NotOwned`
- `SetupRequired`
- `Operational`
- `Understaffed`
- `MaintenanceRequired`
- `Suspended`

---

## 5. ระบบพนักงานวิจัย (Research Staff)

เพิ่มบทบาทพนักงานเฉพาะทาง โดยลงทะเบียนเข้ากับ Employee/HR/Recruitment API ของ Rules Provider ที่กำลังทำงานอยู่ ห้ามสร้างระบบจ้างงานแยก; Native Big Ambitions เป็น fallback เมื่อไม่มี RLO หรือ RLO ปิดระบบย่อยด้าน Staffing/Recruitment

### 5.1 ตำแหน่งงาน

| Role | หน้าที่ | Bonus |
|---|---|---|
| Research Director | บริหารงานวิจัย | เพิ่ม Research Efficiency ของทุกโครงการ |
| Product Designer | ออกแบบสินค้า | เพิ่ม Design Quality |
| Material Engineer | วิจัยวัสดุ | ลด Material Cost และ Material Failure |
| Product Engineer | สร้าง Prototype | เพิ่ม Prototype Quality |
| Quality Tester | ทดสอบสินค้า | เพิ่ม Testing Score และลด Defect |
| Market Analyst | วิเคราะห์ตลาด | เพิ่ม Market Fit และลดความเสี่ยงสินค้าไม่ตรงความต้องการ |

### 5.2 ค่าความสามารถพนักงาน

พนักงานแต่ละคนมี Skill 0–100 แยกตามสายงาน เช่น:

- Research
- Design
- Engineering
- Materials
- Testing
- MarketAnalysis

คำนวณ Skill Effect แบบมีเพดาน ไม่ให้พนักงานจำนวนมากเพิ่มโบนัสแบบไร้ขีดจำกัด

ข้อกำหนด:

- แสดง Salary, Skill, Role, Employment Status, Assigned Business, Workstation/Desk, Shift และ Productivity โดยดึงข้อมูลค่าจ้าง/เวลาทำงานจากระบบ Native/RLO ไม่สร้างตัวเลขเงินเดือนอีกชุดหนึ่ง
- **ห้ามสร้างปุ่ม Instant Hire หรือ Generate Employee ที่ให้พนักงานเกิดขึ้นโดยไม่ผ่าน Recruitment Workflow** การจ้างต้องผ่าน Candidate/Applicant/Recruitment Agency/Job Board/Recruitment Office/Head-hunter ที่ Rules Provider ปัจจุบันรองรับ
- เมื่อ RLO Staffing/Recruitment ทำงานอยู่ ให้ตรวจสอบ workflow สำหรับ Open Roles, applicants/offers, recruitment agency หรือ search firm ใน RLO version จริง และใช้เส้นทางที่เหมาะกับระดับตำแหน่ง; หาก RLO ปิดหรือไม่มี API ให้ใช้ candidate/recruitment workflow ของ Vanilla
- เพิ่ม Research Role/Skill ด้วยวิธี Registration/Extension ที่ SDK หรือ RLO เปิดให้ใช้เท่านั้น ตรวจสอบว่า Role นั้นผูกกับ Business Type `ResearchAndDevelopmentLab` และ Recruitment Source ที่ถูกต้อง หากต้องใช้ companion framework เช่น Skill Kit ให้เป็น Optional Dependency และประกาศความจำเป็นอย่างชัดเจน ห้ามบังคับ Dependency โดยไม่จำเป็น
- หากไม่มี API สำหรับ Custom Role ให้ใช้ Employee Instance จริงของเกมที่ผ่านการรับสมัครตามปกติ แล้วเก็บเฉพาะ Research Specialization/Skill Metadata ภายใน Mod โดยผูกกับ `EmployeeInstance.id`; ห้ามสร้าง Employee ปลอมและห้ามทำให้พนักงานซ้ำใน My Employees/Payroll
- การผ่านการรับสมัครยังต้องเคารพ Candidate Availability, Role/Skill Eligibility, Wage Expectation/Going Rate, Hiring Cost/Agency Fee, Business Eligibility และข้อจำกัดอื่นที่ Rules Provider ใช้จริง ห้ามลดค่าหรือข้ามการตรวจเหล่านี้เพื่อเติมตำแหน่งวิจัย
- พนักงานที่รับเข้ามาต้องมี Workstation/Desk และ Shift/Work Schedule ที่ถูกต้องตามกฎ Native/RLO; การจ้างสำเร็จไม่ได้แปลว่าพร้อมทำงานทันทีหากยังไม่มี Shift หรือ Seat
- ใช้ Schedule/Job Demand ของเกมในการสร้างหรือตรวจสอบตารางงาน เคารพชั่วโมงทำงาน วันหยุด/ข้อเรียกร้องของพนักงาน และห้ามเขียน Shift ทับตารางที่ผู้เล่นจัดไว้เองโดยไม่ผ่านการกระทำที่ผู้เล่นอนุมัติ
- การเลิกจ้าง ย้ายธุรกิจ ขึ้นเงินเดือน การลา/ขาดงาน Overtime การลาออก/Strike และการรับข้อเสนอจากคู่แข่ง ต้องผ่านระบบ Native/RLO ที่รับผิดชอบพฤติกรรมนั้น ห้ามหัก Payroll ซ้ำหรือป้องกัน Lifecycle เดิมของพนักงาน
- ถ้า Employee API ไม่อนุญาตสร้าง Role ใหม่ ให้ทำเฉพาะ Metadata ภายใน Mod ตามข้อข้างต้น โดยการจ่ายเงินเดือน สถานะการจ้าง Schedule และการสิ้นสุดการจ้างยังต้องมาจากระบบพนักงานจริงของเกม/RLO
- ค่าเงินเดือนและค่าจ้างเสริม (ถ้ามีกฎรองรับ) จ่ายตามรอบเวลาของเกมและใช้ Transaction/Finance API ที่ตรวจพบจริง ห้ามจ่ายเงินเดือนซ้ำทั้ง Native และ Mod
- หากพนักงานขาดงาน ไม่มี Shift ไม่มี Workstation หรือ Lab ไม่ Operational ต้องลด/หยุด Research Output ตามสถานะจริง พร้อมบอกเหตุผลผู้เล่น

**หลักการกำหนดขั้นต่ำของทีม:** ไม่กำหนดจำนวนพนักงานขั้นต่ำเพื่อเปิดกิจการเอง ให้ใช้ข้อกำหนดการเปิดกิจการของ Vanilla/RLO ส่วนจำนวน/ประเภทพนักงานที่ต้องใช้กับแต่ละ Research Project ให้ระบุเป็น Project Requirement ที่เห็นได้ก่อนเริ่ม และตรวจจากพนักงานจริงที่มีคุณสมบัติ/Shift/Workstation ครบ

---

## 6. สาขาการวิจัย (Research Categories)

ให้ระบบรองรับการเพิ่มหมวดหมู่ได้จาก Data File โดยไม่ต้องแก้ Core Code ทุกครั้ง

หมวดเริ่มต้นที่เสนอ:

| Category ID | หมวดสินค้า | ตัวอย่างผลิตภัณฑ์ |
|---|---|---|
| `electronics` | อิเล็กทรอนิกส์ | หูฟัง ลำโพง อุปกรณ์ Smart Home |
| `clothing` | เสื้อผ้าและแฟชั่น | เสื้อผ้า รองเท้า กระเป๋า |
| `beauty` | ความงามและดูแลร่างกาย | สกินแคร์ เครื่องสำอาง |
| `food_beverage` | อาหารและเครื่องดื่ม | อาหารพร้อมทาน เครื่องดื่ม สูตรใหม่ |
| `furniture` | เฟอร์นิเจอร์ | โต๊ะ เก้าอี้ โซฟา |
| `home_appliance` | เครื่องใช้ในบ้าน | เครื่องครัว เครื่องใช้ไฟฟ้า |
| `sports` | กีฬาและสุขภาพ | อุปกรณ์ออกกำลังกาย |
| `toys_games` | ของเล่นและเกม | ของเล่น บอร์ดเกม อุปกรณ์เกม |

**ข้อบังคับทางเทคนิค:** ก่อนสร้าง Category ให้ตรวจสอบว่ามี Product Category ที่เกมรองรับอยู่แล้วอะไรบ้าง และมี API เพิ่ม Product/Item ใหม่หรือไม่ อย่ากำหนดชื่อ Category ใน Mod แล้วสมมติว่าเกมจะรู้จัก Category นั้นเอง

ให้แยกระดับความเป็นไปได้ของ Integration:

- `NativeProduct`: เพิ่มเป็นสินค้าใน Catalog ของเกมได้จริง
- `ProductVariant`: สร้างเป็น Variant/รุ่นใหม่ภายใต้สินค้าฐานที่เกมรองรับ
- `VirtualProduct`: เก็บข้อมูลและคำนวณผลในระบบ Mod แต่ยังไม่สามารถขายผ่านระบบร้านค้าปกติ

เป้าหมาย Release 1.0 คือ `NativeProduct` หรือ `ProductVariant` อย่างน้อยหนึ่งหมวดที่ทดสอบการขายได้จริง หากไม่มี API รองรับ ให้ระบุข้อจำกัดและอย่าโฆษณาว่าเป็นสินค้าใหม่ที่ขายได้

---

## 7. ขั้นตอนการวิจัยสินค้า (Research Pipeline)

ทุกโครงการต้องผ่าน Pipeline ที่จัดเก็บสถานะและ Progress ได้

### Stage 1: Market Research

ผู้เล่นเลือก:

- Product Category
- Target Customer Segment
- Price Range
- Key Feature ที่ต้องการเน้น
- Research Budget

ตัวอย่าง Customer Segment:

- Budget
- Mainstream
- Premium
- Luxury
- Professional

ผลลัพธ์ Market Research:

- Estimated Demand: 0–100
- Competition: 0–100
- Expected Price Range
- Market Opportunity
- Consumer Preference
- Market Research Confidence

Market Data ควรเปลี่ยนแปลงตามเวลา/Trend หากเกมมี Market Event API ให้ใช้ API จริง ถ้าไม่มีให้ใช้ระบบจำลองภายใน Mod ที่กำหนด Seed ต่อ Save เพื่อให้ผลลัพธ์ไม่สุ่มเปลี่ยนทุกครั้งที่เปิดหน้าจอ

### Stage 2: Concept & Feasibility

ผู้เล่นกำหนด Product Concept:

- Product Name
- Category
- Target Segment
- Main Feature 1–3 รายการ
- Quality Target
- Estimated Selling Price
- Target Production Cost

ระบบคำนวณ Feasibility Score พร้อมแสดงคำเตือน เช่น:

- งบประมาณไม่พอ
- Lab Tier ต่ำเกินไป
- ไม่มี Researcher ที่มี Skill เหมาะสม
- อุปกรณ์ไม่ครบ
- ราคาขายสูงกว่าที่ตลาดยอมรับ

ผู้เล่นยืนยันเพื่อเริ่มโครงการได้ แม้คะแนนต่ำ แต่ต้องมีความเสี่ยงเพิ่มขึ้น

### Stage 3: Prototype Development

- ใช้เวลาในเกมตาม Tier และ Research Speed
- ใช้เงินสำหรับ Materials/Development Cost
- ใช้ Researcher ที่มี Skill เกี่ยวข้อง
- ผู้เล่นเลือกได้ว่าจะทำ Prototype แบบประหยัด/มาตรฐาน/คุณภาพสูง
- แต่ละรอบอาจได้ Prototype Quality, Design Quality และ Manufacturing Feasibility ต่างกัน
- ผู้เล่นสามารถทิ้ง Prototype แล้วเริ่มรอบใหม่ได้ แต่ต้องเสียค่าใช้จ่าย

### Stage 4: Testing & Improvement

ทดสอบองค์ประกอบ:

- Durability
- Reliability
- Performance
- Design
- Safety (เฉพาะหมวดที่เกี่ยวข้อง)
- Customer Satisfaction
- Production Feasibility

ให้แสดงปัญหาเป็น Defect/Issue เช่น:

- High production cost
- Low durability
- Poor design feedback
- Material instability
- Low market fit

ผู้เล่นเลือกแก้ไข Issue ได้โดยใช้เงินและเวลาเพิ่ม

### Stage 5: Final Approval

เมื่อผ่านเกณฑ์ที่กำหนดให้เปลี่ยนสถานะเป็น `ReadyForLaunch`

เกณฑ์ตัวอย่าง:

- Overall Quality >= 60
- Testing Score >= 55
- Manufacturing Feasibility >= 50
- Required Compliance ผ่าน (หากเป็นหมวดที่ต้องมี)

หากไม่ผ่าน ผู้เล่นต้องเลือก Improve, Retest หรือ Cancel

### Stage 6: Product Launch

เมื่อ Launch:

1. สร้าง Product Definition ที่มี Unique Product ID
2. บันทึกต้นทุนผลิต คุณภาพ ราคาขายแนะนำ และ Target Segment
3. เชื่อมกับ Catalog/Inventory/Sales API ที่ตรวจสอบแล้ว
4. แสดงสถานะ Product Launch สำเร็จ
5. สร้างรายงานคาดการณ์ยอดขาย
6. เริ่มติดตามยอดขายจริงหาก Product Integration รองรับ

หากระบบเกมไม่มี API สำหรับเพิ่มสินค้าจริง:

- เก็บสินค้าเป็น `VirtualProduct` เท่านั้น
- แสดงข้อความชัดเจนว่าไม่สามารถนำเข้าร้านค้าปกติได้
- ห้ามเพิ่มเงินหรือยอดขายปลอมเข้า Economy ของเกม
- ให้เก็บ Adapter Interface ไว้เพื่อพัฒนา Native Integration ในอนาคต

---

## 8. Product Definition และคุณสมบัติสินค้า

ข้อมูลผลิตภัณฑ์อย่างน้อยต้องประกอบด้วย:

```json
{
  "productId": "ardl_electronics_000001",
  "productName": "Nova Wireless Headphones",
  "categoryId": "electronics",
  "productTier": 1,
  "targetSegment": "mainstream",
  "quality": 78,
  "designScore": 82,
  "durabilityScore": 75,
  "reliabilityScore": 80,
  "performanceScore": 77,
  "marketFit": 84,
  "productionCost": 42.50,
  "recommendedRetailPrice": 89.00,
  "researchCost": 18500,
  "launchDay": 120,
  "status": "Launched",
  "version": 1
}
```

ตัวเลขในตัวอย่างเป็นข้อมูลสาธิตเท่านั้น ไม่ใช่ค่าที่ API เกมกำหนด

### 8.1 Product Quality

คะแนนควรอยู่ในช่วง 0–100 และคำนวณจากปัจจัยที่ตรวจสอบได้

สูตรเริ่มต้นที่เสนอ:

```text
OverallQuality =
    DesignScore       * 0.20
  + PrototypeScore   * 0.25
  + TestingScore     * 0.25
  + ReliabilityScore * 0.15
  + MarketFit        * 0.15
```

ปรับ Weight ตาม Category ได้ เช่น Electronics ให้ Reliability/Performance สำคัญกว่า Design ส่วน Clothing ให้ Design สำคัญกว่า

### 8.2 Product Tier

| Tier | Level | คุณสมบัติ |
|---|---|---|
| 1 | Basic | สินค้าทั่วไป ต้นทุนและความเสี่ยงต่ำ |
| 2 | Improved | คุณภาพดีขึ้น ต้องใช้ Lab และ Staff มากขึ้น |
| 3 | Premium | คุณสมบัติพิเศษ/ต้นทุนสูง/ตลาดเฉพาะกลุ่ม |
| 4 | Advanced | เทคโนโลยีหรือวัสดุขั้นสูง ต้องใช้ Lab ระดับสูง |
| 5 | Breakthrough | นวัตกรรมระดับสูง ใช้เวลาและเงินลงทุนสูงมาก |

Tier ไม่ควรเป็นแค่ตัวคูณราคาขาย ต้องมีความแตกต่างของ Feature, Cost, Research Time และ Market Risk จริง

### 8.3 Product Versioning

สินค้าเดิมสามารถทำ R&D รอบใหม่เพื่อสร้าง Version 2, Version 3 เป็นต้นได้

ตัวอย่าง:

- Wireless Headphones V1 → V2: เพิ่ม Battery Life
- Smart Watch V1 → V2: เพิ่ม Health Tracking
- Premium Coffee V1 → V2: ปรับสูตรและรสชาติ

การทำ Version ใหม่ต้องกำหนดว่าจะเป็น:

- `NewProduct`: สินค้าใหม่แยกจากสินค้าเดิม
- `ProductUpgrade`: อัปเกรดสินค้าเดิม หากระบบเกมรองรับการอัปเดตสินค้าโดยไม่ทำลายข้อมูลยอดขายเก่า

ห้ามแก้ Product ID ของสินค้าที่ขายไปแล้วโดยไม่ทำ Migration

---

## 9. การเปิดตัวสินค้าและระบบตลาด (Market Integration)

ส่วนนี้เป็นหัวใจของ Mod และเป็นความเสี่ยงทางเทคนิคสูงที่สุด

AI Agent ต้องตรวจสอบ Game DLLs และ SDK Samples เพื่อหา API ที่เกี่ยวข้องกับ:

- Product Catalog / Product Database
- Product Definition / Item Registration
- Business Product Availability
- Store Category Compatibility
- Inventory / Stock
- Purchase / Restock
- Retail Price
- Customer Demand
- Sales Transaction
- Product Performance / Insights

### 9.1 เป้าหมายการเชื่อมต่อ

เมื่อสินค้า R&D ถูก Launch ผู้เล่นควรทำได้:

1. เลือกบริษัท/ร้านค้าที่ต้องการขาย
2. ตรวจสอบว่าร้านค้านั้นรองรับ Product Category หรือไม่
3. เปิดขายสินค้าตัวใหม่
4. กำหนดราคาขาย
5. สั่งผลิต/เติมสต็อกผ่านระบบที่เกมรองรับ
6. ดูจำนวนขาย รายได้ ต้นทุน และกำไร
7. เปรียบเทียบยอดขายของ Product Version ต่าง ๆ

### 9.2 Manufacturing & Supply

ถ้าเกมมี Factory/Production API ให้เชื่อมต่อโดยตรง

ถ้าไม่มี ให้พิจารณา Adapter ตามลำดับ:

1. ใช้ระบบ Production ของเกมผ่าน API ที่รองรับ
2. สร้าง Production Order ภายใน Mod แล้วเชื่อมกับ Inventory ที่เปิดเผยผ่าน API
3. ใช้ Product Variant ที่ผูกกับสินค้าฐานที่เกมรองรับ
4. ใช้ Virtual Market เป็น Prototype ชั่วคราวเท่านั้น และต้องระบุว่าไม่ใช่การขายผ่านระบบร้านค้าจริง

ห้ามเขียนข้อมูลลงไฟล์ Save หรือ Memory ของเกมโดยตรง หากไม่มี API/Serialization Contract ที่ปลอดภัย

### 9.3 Market Demand Model

ใช้ข้อมูลต่อไปนี้ในการคำนวณ Demand:

- Market Fit
- Product Quality
- Price Competitiveness
- Target Segment Match
- Brand Reputation (ถ้ามี API)
- Market Trend (ถ้ามี API)
- Competitor Pressure (ถ้ามี API)
- Store Category / Location Compatibility

สูตรจำลองเบื้องต้นสำหรับ Virtual Market:

```text
DemandMultiplier = Clamp(
    MarketFitFactor
  * QualityFactor
  * PriceFactor
  * TrendFactor
  * BrandFactor,
  0.35,
  2.00
)
```

สูตรนี้ใช้เฉพาะกรณีจำลองตลาดภายใน Mod เท่านั้น หากเชื่อมกับ Customer Demand ของเกมได้ ให้ใช้ระบบเกมเป็น Source of Truth และอย่าคำนวณยอดขายซ้ำ

### 9.4 ระบบคู่แข่ง AI: Rival Companies & Competing R&D (ข้อกำหนดหลัก)

**คำตอบด้าน Gameplay ที่ต้องได้:** คู่แข่งต้องวิจัยสินค้าใหม่ได้เองโดยไม่ต้องรอให้ผู้เล่นทำสำเร็จก่อน คู่แข่งสามารถมี R&D Laboratory / R&D Department ของตนเอง เลือกตลาด วางงบประมาณ ตั้งทีมวิจัย พัฒนาต้นแบบ ทดสอบ เปิดตัวสินค้าใหม่ ออกรุ่นปรับปรุง และแย่งส่วนแบ่งตลาดจากผู้เล่นได้ โดยบริษัทคู่แข่งที่มี R&D ต้องรับภาระค่าเช่า เงินเดือน อุปกรณ์ และงบวิจัย ไม่ได้วิจัยฟรี

ระบบนี้ต้องแยกความสามารถออกเป็น 2 ระดับ และห้ามอ้างว่าเป็น NPC R&D ของเกมจริงหากยังไม่มี API รองรับ:

1. **Native Competitor Integration:** หาก SDK/Game DLLs เปิด API สำหรับบริษัทคู่แข่ง ธุรกิจ NPC, AI Decision, Product Catalog หรือ Market Simulation ให้เชื่อมกับระบบเกมผ่าน Adapter และปล่อยให้ AI ของเกมเป็นผู้ตัดสินใจในส่วนที่ API รองรับ
2. **Mod-simulated Rival AI (Fallback ที่ต้องทำได้):** หากเกมไม่เปิด API ให้ Mod สร้างบริษัทคู่แข่งจำลองภายในระบบ R&D ของตัวเอง มีงบประมาณ ทีมวิจัย โครงการ สินค้า และผลกระทบต่อตลาด โดยไม่สร้างหรือแก้ NPC/บริษัทจริงแบบที่ไม่มี API รองรับ

ในหน้า UI ต้องระบุสถานะให้ชัดว่าเป็น `Native Competitor` หรือ `Simulated Competitor` ผู้เล่นต้องไม่เข้าใจว่าคู่แข่งจำลองเป็นธุรกิจ NPC จริงในเกม หากเป็นเพียงการคำนวณภายใน Mod

#### 9.4.1 โปรไฟล์บริษัทคู่แข่ง

สร้างคู่แข่งเริ่มต้น 5–8 บริษัท (ปรับได้ตาม Performance) ให้มีเอกลักษณ์และพฤติกรรมต่างกัน เช่น:

| Archetype | กลยุทธ์ | พฤติกรรม R&D | จุดแข็ง / จุดอ่อน |
|---|---|---|---|
| Budget Innovator | เน้นราคาต่ำและปริมาณ | วิจัยสินค้าใช้ต้นทุนต่ำ ผลิตเร็ว | ราคาชนะ แต่คุณภาพ/Feature ปานกลาง |
| Premium Brand | เน้นคุณภาพและภาพลักษณ์ | ลงทุนวิจัยสูง ทดสอบหลายรอบ | คุณภาพสูง แต่ใช้เวลาและเงินมาก |
| Fast Follower | ตามเทรนด์และคู่แข่ง | วิเคราะห์สินค้าที่ประสบความสำเร็จแล้วพัฒนารุ่นแข่งขัน | ออกสินค้าเร็ว แต่ความแตกต่างต่ำ |
| Niche Specialist | เจาะตลาดเฉพาะกลุ่ม | วิจัย Feature เฉพาะทาง | Market Fit สูงใน Niche แต่ตลาดเล็ก |
| Mass Market Leader | ครองตลาดวงกว้าง | ทำ Product Line หลายระดับราคา | Distribution/Brand แข็งแกร่ง แต่ปรับตัวช้า |
| Experimental Innovator | กล้าเสี่ยง | ทดลองแนวคิดใหม่และเทคโนโลยีใหม่ | มีโอกาสได้สินค้าล้ำหน้า แต่ Failure Rate สูง |

ข้อมูลประจำบริษัทอย่างน้อยต้องมี `competitorId`, `displayName`, `archetype`, `cashReserve`, `dailyRDBudget`, `riskTolerance`, `innovationLevel`, `researchSpeed`, `qualityTarget`, `targetSegments`, `preferredCategories`, `brandStrength`, `marketShareByCategory`, `hasRDLab`, `rdLabTier`, `rdStaffCount`, `rdEquipmentLevel`, `activeProjectIds`, `launchedProductIds` และ `lastDecisionGameDay`

บริษัทคู่แข่งบางรายอาจเริ่มเกมด้วย R&D Laboratory อยู่แล้ว ส่วนรายอื่นสามารถตัดสินใจลงทุนเปิด/ขยาย R&D Laboratory เมื่อเงินทุนและโอกาสตลาดเหมาะสม หาก Native AI Business API รองรับ ให้จดทะเบียนเป็น Business Type ใหม่ของ NPC จริง; หากไม่รองรับ ให้จำลอง `R&D Department / Simulated R&D Lab` ภายใน Rival AI และต้องแสดงสถานะว่าเป็น Simulation อย่างชัดเจน ห้ามอ้างว่าเป็นอาคารหรือกิจการ NPC จริง

คู่แข่งแต่ละรายต้องมีข้อจำกัดด้านเงินและทรัพยากร ไม่สามารถเปิดทุกโครงการพร้อมกันหรือวิจัยได้ฟรี

**Rival Hiring & Business Rules Parity:** คู่แข่ง Native ต้องใช้กฎ Business/Employee/Recruitment ของเกมหรือ RLO เช่นเดียวกับผู้เล่นตามที่ API รองรับ ส่วน Simulated Rival ต้องจำลองต้นทุนเปิด/ขยาย Lab, ค่าอุปกรณ์, ค่าจ้าง, ระยะเวลาสรรหา, จำนวนตำแหน่งว่าง, Workstation/Capacity และความพร้อมของแรงงานให้สมเหตุสมผลตาม Rules Provider ปัจจุบัน ห้ามสร้างนักวิจัยไม่จำกัดหรือให้คู่แข่งเปิด Lab/รับพนักงานได้ฟรี หาก RLO มี hiring pool/candidate availability ให้ Native integration ใช้ pool เดียวกันตาม API; ส่วน Simulation ต้องมี pool/ข้อจำกัดของตัวเองและระบุชัดว่าเป็นการจำลอง

#### 9.4.2 วงจรการตัดสินใจของคู่แข่ง

ทำงานตาม Game Day / Game Time Scheduler เท่านั้น ไม่คำนวณทุก Frame และใช้ลำดับการตัดสินใจดังนี้:

1. **Observe Market:** ประเมินยอดขาย/แนวโน้ม/หมวดสินค้าที่มี Demand, ช่องว่างตลาด และสินค้าของคู่แข่ง
2. **Choose Opportunity:** เลือกหมวดสินค้า Segment และ Price Position ตามกลยุทธ์บริษัท
3. **Allocate Budget:** กำหนดงบ R&D จากเงินสด กระแสเงินสด และความเสี่ยงที่ยอมรับได้
4. **Start Research:** สร้าง Research Project และกำหนดเป้าหมาย Quality, Feature, Cost และ Launch Window
5. **Develop & Test:** เพิ่ม Research Progress ตามความสามารถ ทีมวิจัย อุปกรณ์ และงบประมาณ พร้อมโอกาสเกิด Prototype/Testing Failure
6. **Launch Product:** เปิดตัวเมื่อผ่านเกณฑ์ โดยสินค้าต้องมีคุณสมบัติ ต้นทุน ราคา และ Customer Segment ของตัวเอง
7. **Compete:** คำนวณผลต่อ Demand/Market Share/Price Pressure และแสดงคู่แข่งที่กำลังเปิดตัวหรือปรับปรุงสินค้า
8. **Learn & React:** หากสินค้าผู้เล่นทำยอดขายดี คู่แข่งบางรายอาจทำ Fast Follow; หากสินค้าคู่แข่งชนะ ผู้เล่นสามารถตอบโต้ด้วย R&D หรือปรับราคาได้

ทุกการตัดสินใจต้องมี Cooldown และ Budget Gate ป้องกันการเริ่ม/ยกเลิก Project ซ้ำทุกวันเพื่อ exploit ระบบ

#### 9.4.3 ความสามารถในการวิจัยของคู่แข่ง

- คู่แข่งเลือก Category, Segment, Feature Focus และ Price Tier ได้
- ใช้ Research Points, เวลา, ค่าใช้จ่าย, Prototype และ Test Stage ตามกติกาเดียวกับผู้เล่น แต่ใช้ค่าความสามารถของบริษัทคู่แข่ง
- บริษัทที่มี Innovation Level สูงมีโอกาสคิด Feature ใหม่ แต่ใช้เวลา/งบประมาณมากขึ้น
- Fast Follower สามารถเริ่มโครงการจากแนวโน้มของสินค้าที่วางขายแล้ว แต่ห้าม Copy Product Definition หรือ ID ของผู้เล่นแบบตรงตัว
- สินค้าคู่แข่งต้องมี Product ID เฉพาะ เช่น `rival_{competitorId}_{productKey}` และเก็บ Version แยกกัน
- คู่แข่งสามารถ Research Next Version, ลดต้นทุน, เพิ่มคุณภาพ หรือปรับ Segment ได้
- จำกัดจำนวนโครงการพร้อมกันต่อบริษัทตาม Tier/เงินทุน และกำหนดเพดานจำนวนสินค้าจำลองในตลาด
- ไม่ควรสร้างสินค้าทุกหมวดแบบสุ่ม ต้องตรวจสอบ Market Opportunity และ Product Category ที่ระบบเกม/Virtual Market รองรับ

#### 9.4.4 ผลกระทบต่อผู้เล่นและตลาด

สินค้าคู่แข่งต้องส่งผลต่อการแข่งขันจริงในระบบที่ Mod ควบคุม และต้องไม่เพิ่มยอดขาย/ลดรายได้ซ้ำกับระบบเศรษฐกิจของเกม:

- **Demand Share:** ลูกค้าใน Segment/Category เดียวกันกระจายความต้องการตาม Quality, Price, Feature, Brand และ Availability
- **Price Pressure:** คู่แข่งสาย Budget สามารถกดราคาตลาด ทำให้สินค้าราคาแพงต้องชู Quality/Feature หรือปรับราคา
- **Innovation Pressure:** คู่แข่งเปิดตัว Feature ใหม่อาจทำให้ Market Fit ของสินค้ารุ่นเก่าลดลงตามเวลา
- **Market Saturation:** บริษัทหลายรายแย่งตลาดเดียวกันทำให้ Opportunity และ Expected Sales ลดลง
- **Trend Creation:** สินค้าที่ประสบความสำเร็จของคู่แข่งสามารถสร้าง Trend ใหม่และเปิดโอกาสให้ผู้เล่นวิจัยตาม
- **Competitive Response:** คู่แข่งอาจตอบโต้ Product Launch ของผู้เล่น แต่ไม่ควรตอบโต้ทันทีทุกครั้งหรือรู้ข้อมูล Project ที่ยังไม่เปิดเผย

การคำนวณ Market Share ต้อง Normalize รวมกันในกลุ่ม Category + Segment และมีส่วน `Other Market` เพื่อไม่ให้ Market Share รวมเกิน 100%

สูตรเชิงแนวคิดสำหรับ Virtual Market เท่านั้น:

```text
ProductAttractiveness =
    QualityScore   * 0.30
  + FeatureFit     * 0.25
  + PriceValue     * 0.20
  + BrandStrength  * 0.10
  + Availability   * 0.15

MarketShare = Normalize(
    ProductAttractiveness ^ CompetitionSensitivity
)

EstimatedDailySales =
    SegmentDemand * MarketShare * MarketCondition
```

ต้องมี Minimum/Maximum Bound และ Test กรณีราคา/คะแนนเป็นศูนย์ รวมถึงกรณีคู่แข่งไม่มีสินค้าใน Segment นั้น สูตรนี้ห้ามนำไปบวก/ลบกับยอดขาย Native Game ซ้ำ

#### 9.4.5 การเปิดเผยข้อมูลคู่แข่ง (Competitor Intelligence)

ผู้เล่นควรเข้าถึงข้อมูลผ่านหน้า `Competition` ใน R&D Phone App:

- รายชื่อบริษัทคู่แข่งและกลยุทธ์โดยสรุป
- สินค้าที่คู่แข่งเปิดตัวแล้ว แยก Category/Segment/Price/Quality/Features
- ข่าวตลาด เช่น คู่แข่งเริ่มวิจัยสินค้าใหม่, เปิดตัวสินค้า, ลดราคา หรือเพิ่มคุณภาพ
- Market Share และ Trend แบบค่าประมาณ หากผู้เล่นยังไม่มีข้อมูลเชิงลึก
- Research Intelligence เช่น Estimated R&D Level และ Innovation Rating
- ใช้ Market Analyst หรือซื้อ Market Report เพื่อเพิ่มความแม่นยำของข้อมูล

ห้ามเปิดเผย Project ภายในของคู่แข่งทั้งหมดตั้งแต่เริ่มเกม ข้อมูล Project ที่ยังไม่เปิดตัวควรเป็นข่าวลือ/ค่าประมาณ และเปิดเผยได้มากขึ้นจาก Market Research หรือ Intelligence Upgrade

#### 9.4.6 ความยุติธรรมและการป้องกันการโกง

- คู่แข่งต้องใช้เงินและเวลาจริงตาม Simulation Clock ไม่เกิดสินค้าใหม่ทันทีเมื่อผู้เล่นเปิดหน้า UI
- ใช้ Deterministic Seed แยกต่อ Save และ Competitor ID เพื่อให้ผลลัพธ์คงที่เมื่อ Save/Load
- คู่แข่งต้องมีโอกาสล้มเหลว ขาดสภาพคล่อง ลดงบ หรือพัก R&D ได้
- ห้ามให้คู่แข่งรู้ข้อมูลที่ผู้เล่นยังไม่เปิดเผย เช่น Research Project ที่เป็นความลับ เว้นแต่มีระบบ Spy/Market Intelligence ในอนาคต
- ห้ามให้คู่แข่งสร้างสินค้า/เงินไม่จำกัดเพื่อไล่ตามผู้เล่นแบบ Rubber-banding
- ระดับความยากมีผลต่อ Budget, Decision Quality และ Research Efficiency อย่างโปร่งใส ไม่ปรับค่าซ่อนเร้นเพื่อบังคับให้ผู้เล่นแพ้
- รองรับ Pause/Time Speed โดย Research Tick และ AI Decision ต้องสัมพันธ์กับ Game Time
- ถ้าปิด Competitor AI ผ่าน Settings ต้องหยุดการสร้าง Project ใหม่ แต่ไม่ลบคู่แข่ง/สินค้า/ประวัติที่บันทึกไปแล้ว

#### 9.4.7 Performance และขอบเขตของ Simulation

- เริ่มต้น 5 บริษัทคู่แข่ง, จำกัด 1–2 Active Projects ต่อบริษัท และจำกัดสินค้า Active ตาม Config
- ประมวลผลเฉพาะเมื่อถึง Daily/Weekly Tick หรือมี Market Event สำคัญ
- ใช้ Utility/Deterministic Calculation แทนการสร้าง Game GameObject จำนวนมากสำหรับคู่แข่งจำลอง
- UI ต้องแสดง `Simulated Rival Economy` หากไม่ได้เชื่อม NPC/Business/Inventory จริง
- หาก Native Game API สามารถรองรับคู่แข่งได้ ให้ใช้ Native API เป็น Source of Truth และปิดผลกระทบ Virtual Market ที่ซ้ำซ้อน

---

## 10. เศรษฐกิจและความสมดุล (Economy & Balance)

ระบบ R&D ต้องมีต้นทุนหลายประเภท:

- Lab Setup / Upgrade
- Equipment
- Staff Salary
- Daily Upkeep
- Market Research
- Prototype Materials
- Testing Cost
- Certification Cost (ถ้ามี)
- Product Launch / Marketing Cost

### 10.1 Research Points (RP)

ใช้ Research Points เพื่อวัดความคืบหน้า ไม่ใช่เงินโดยตรง

แนวคิดสูตร:

```text
DailyResearchPoints = BaseRP
                     * StaffEfficiency
                     * EquipmentEfficiency
                     * LabTierEfficiency
```

ข้อกำหนด:

- คิด RP จาก Skill ของพนักงานที่ทำงานในโครงการจริง
- มีเพดาน Efficiency เพื่อป้องกัน Exploit
- โครงการที่ไม่มี Researcher ไม่ควรเดินหน้าเอง
- คำนวณจาก Game Time/Day Tick ไม่ใช่ Update ทุก Frame

### 10.2 Research Difficulty และเวลา

| Product Tier | Required RP (เริ่มต้น) | ระยะเวลาเป้าหมาย |
|---|---:|---|
| Tier 1 | 100 | 3–6 วัน |
| Tier 2 | 250 | 7–12 วัน |
| Tier 3 | 500 | 14–25 วัน |
| Tier 4 | 900 | 25–40 วัน |
| Tier 5 | 1,500 | 40–60 วัน |

ระยะเวลาเป็นเป้าหมาย Balance สำหรับ Lab ที่เหมาะสม ไม่ใช่เวลาตายตัว และต้องปรับตาม RP จริง

### 10.3 Failure & Risk

ความเสี่ยงที่เป็นไปได้:

- Prototype Failure: สูญเสียเงินและเวลาในรอบทดลอง
- Defect: คุณภาพบางด้านต่ำกว่าที่คาด
- Market Failure: สินค้าคุณภาพดีแต่ตลาดไม่ต้องการ
- Cost Overrun: ต้นทุนผลิตสูงกว่าประมาณการ
- Compliance Failure: ไม่ผ่านข้อกำหนดเฉพาะหมวด

ไม่ควรสุ่มให้โครงการล้มเหลวโดยไม่มีเหตุผลที่ผู้เล่นมองเห็นได้ ความเสี่ยงต้องสัมพันธ์กับ Skill, Equipment, Budget และ Testing

---

## 11. UI/UX Requirements

### 11.1 R&D Phone App

ชื่อ App: `R&D Manager`

หน้าหลักควรมี Navigation ดังนี้:

1. Dashboard
2. Laboratory
3. Projects
4. Product Catalog
5. Staff
6. Equipment
7. Market Research
8. Finance
9. Settings

### 11.2 Dashboard

แสดง:

- Lab Status
- Current Lab Tier
- Active Research Projects
- Research Progress
- Daily Operating Cost
- Staff Count
- Research Points Today
- Products Successfully Launched
- Total R&D Investment
- Research ROI (เฉพาะข้อมูลที่คำนวณได้จริง)

### 11.3 Project Detail

แสดง:

- Project Name / Product Name
- Category / Tier
- Current Stage
- Progress Bar
- Research Points Required / Completed
- Estimated Completion Day
- Budget Used / Remaining Budget
- Staff Assigned
- Equipment Required
- Current Risk
- Issues / Warnings
- Action Buttons: Continue, Assign Staff, Improve, Retest, Cancel, Launch

### 11.4 Product Catalog

แสดงรายการสินค้า:

- Product Name
- Category
- Tier
- Quality
- Production Cost
- Recommended Price
- Market Fit
- Product Status
- Sales Performance (ถ้าระบบเกมส่งข้อมูลได้)

### 11.5 UX Rules

- แยกปุ่ม Cancel Project ออกจากปุ่ม Delete Product ให้ชัดเจน
- การยกเลิกต้องมี Confirmation Dialog
- แสดงเงินเป็นสกุลเงินเดียวกับเกม
- แสดงวัน/เวลาโดยใช้ Game Time
- UI ต้องไม่ล็อกเกมระหว่างคำนวณ Research
- เมื่อโหลด Save ต้องคืนสถานะหน้าจอ/โครงการได้ถูกต้อง
- ต้องมีข้อความแจ้งเมื่อ API หรือ Integration ที่จำเป็นไม่พร้อมใช้งาน

---

## 12. Save Data และ Data Model

ใช้ Save/Mod Persistence API ของ Official SDK หากมี หรือ Persistence ที่ SDK กำหนดเท่านั้น

ข้อมูลต้องแยกตาม Save Slot และรองรับ Migration

โครงสร้างข้อมูลแนะนำ:

```text
RDLabSaveData
├── schemaVersion
├── laboratories[]
│   ├── labId
│   ├── tier
│   ├── propertyReference
│   ├── status
│   ├── equipmentIds[]
│   ├── staffIds[]
│   └── createdAtGameDay
├── researchers[]
│   ├── researcherId
│   ├── role
│   ├── skills
│   ├── salary
│   └── assignedProjectId
├── projects[]
│   ├── projectId
│   ├── productConcept
│   ├── stage
│   ├── progressRP
│   ├── requiredRP
│   ├── budget
│   ├── costSpent
│   ├── assignedStaffIds[]
│   ├── issues[]
│   └── prototypes[]
├── products[]
│   ├── productId
│   ├── productDefinition
│   ├── version
│   ├── launchStatus
│   └── gameProductReference
├── competitorCompanies[]
│   ├── competitorId
│   ├── archetype
│   ├── cashReserve
│   ├── dailyRDBudget
│   ├── innovationLevel
│   ├── marketShareByCategory
│   ├── activeProjectIds[]
│   └── launchedProductIds[]
├── competitorProjects[]
│   ├── projectId
│   ├── competitorId
│   ├── productConcept
│   ├── stage
│   ├── progressRP
│   ├── requiredRP
│   ├── budget
│   ├── costSpent
│   ├── startedAtGameDay
│   └── expectedLaunchWindow
├── competitorProducts[]
│   ├── productId
│   ├── competitorId
│   ├── productDefinition
│   ├── version
│   ├── launchGameDay
│   ├── marketShare
│   └── status
├── marketSnapshots[]
│   ├── categoryId
│   ├── segmentId
│   ├── gameDay
│   ├── totalDemand
│   ├── competitorShares
│   └── trendIndex
└── financeLedger[]
    ├── transactionId
    ├── transactionType
    ├── amount
    ├── gameDay
    └── referenceId
```

ข้อกำหนดด้าน Persistence:

- มี `schemaVersion`
- มี Migration สำหรับ Save Version เก่า
- ไม่สร้าง ID ซ้ำ
- ป้องกันการบันทึก Transaction ซ้ำหลัง Load/Reload
- บันทึก Project Progress หลังเปลี่ยน Stage และในจังหวะ Save ที่เหมาะสม
- หากข้อมูลบางส่วนเสียหาย ให้กู้ข้อมูลส่วนที่ยังอ่านได้และ Log Error
- ห้าม Reset ข้อมูล R&D ทั้งหมดเพียงเพราะพบ Field ใหม่/ไม่รู้จัก
- ไม่เก็บ Game Object Reference ที่ Serialize ไม่ได้ลง Save โดยตรง ให้เก็บ Stable ID แล้ว Resolve ใหม่หลัง Load

---

## 13. Architecture ที่แนะนำ

โครงสร้างเป็นแนวทางเบื้องต้น ให้ปรับตาม Official SDK Sample จริง:

```text
AdvancedRDLab/
├── Manifest/
│   └── ModManifest.asset
├── Scripts/
│   ├── Plugin/
│   │   └── AdvancedRDLabMod.cs
│   ├── Core/
│   │   ├── RDLabManager.cs
│   │   ├── ResearchProjectManager.cs
│   │   ├── ProductRegistry.cs
│   │   ├── ResearchScheduler.cs
│   │   └── RDSaveManager.cs
│   ├── Models/
│   │   ├── LaboratoryData.cs
│   │   ├── ResearcherData.cs
│   │   ├── ResearchProjectData.cs
│   │   ├── ProductDefinition.cs
│   │   └── ResearchResult.cs
│   ├── Services/
│   │   ├── MarketResearchService.cs
│   │   ├── PrototypeService.cs
│   │   ├── TestingService.cs
│   │   ├── ProductLaunchService.cs
│   │   ├── EconomyService.cs
│   │   └── StaffService.cs
│   ├── Integration/
│   │   ├── GameEconomyAdapter.cs
│   │   ├── GameEmployeeAdapter.cs
│   │   ├── GameProductAdapter.cs
│   │   ├── GameInventoryAdapter.cs
│   │   ├── GameSalesAdapter.cs
│   │   └── RLOCompatibilityAdapter.cs
│   ├── UI/
│   │   ├── RDLabPhoneApp.cs
│   │   ├── DashboardView.cs
│   │   ├── ProjectView.cs
│   │   ├── ProductCatalogView.cs
│   │   └── StaffView.cs
│   └── Utilities/
│       ├── GameTimeProvider.cs
│       ├── IdGenerator.cs
│       ├── Logger.cs
│       └── SafeEventHandler.cs
├── Data/
│   ├── research-categories.json
│   ├── equipment.json
│   ├── product-tiers.json
│   └── balance.json
├── Locales/
│   ├── en.json
│   └── th.json
├── Assets/
│   └── (เฉพาะ Assets ที่ Mod สร้างเอง)
└── README.md
```

### 13.1 แยก Integration ด้วย Interface

Core Logic ห้ามอ้าง Game Internal API กระจัดกระจาย ให้เรียกผ่าน Interface เช่น:

```csharp
public interface IProductMarketAdapter
{
    bool IsAvailable { get; }
    bool CanRegisterCustomProduct { get; }
    ProductRegistrationResult RegisterProduct(ProductDefinition product);
    bool CanSellInBusiness(string businessId, string productId);
    bool TrySetRetailPrice(string businessId, string productId, decimal price);
    ProductSalesSnapshot? GetSalesSnapshot(string businessId, string productId);
}
```

โค้ดด้านบนเป็น **Interface Proposal** ไม่ใช่ API ของ Big Ambitions ต้องตรวจสอบและปรับชนิดข้อมูลให้เข้ากับ SDK และ C# Version จริงก่อนใช้งาน

ถ้า API ใดไม่มี ให้ Adapter คืน `NotSupported`/`false` อย่างชัดเจน ไม่สร้างผลลัพธ์จำลองให้ UI เข้าใจผิดว่าเกมรับข้อมูลแล้ว

### 13.2 Event-driven Processing

- Subscribe เฉพาะ Game Events ที่จำเป็น
- ใช้ Game Day/Time Events สำหรับ Research Tick, Salary, Upkeep และ Rival AI Decision Tick
- Competitor AI ต้องทำงานผ่าน Scheduler กลางและมี Cooldown ไม่ตัดสินใจทุก Frame
- Market Share Snapshot ควรคำนวณเป็นรอบ และใช้ข้อมูลชุดเดียวกันทั้งหน้า Dashboard, Competitor View และ Virtual Market
- ใช้ Save/Load Events สำหรับ Persistence
- ใช้ Business/Product/Sales Events เมื่อ SDK เปิดให้ใช้
- Unsubscribe Event Handler เมื่อ Mod ปิดหรือ Unload
- ป้องกัน Event Registration ซ้ำ
- หลีกเลี่ยงการทำงานหนักใน Update ทุก Frame

---

### 13.2 Asset Policy – Reuse First, Create When Needed

**ข้อกำหนดหลัก:** สำหรับ Model, Prefab, Furniture, Workstation, เครื่องมือ, อุปกรณ์แล็บ, สินค้า, ไอคอน, Material และ Visual Asset ทุกชนิด ให้ใช้ Asset ที่มีอยู่แล้วใน Big Ambitions ก่อนเป็นลำดับแรก แต่ไม่ใช่ข้อห้ามการสร้าง Asset ใหม่ หากตรวจสอบแล้วว่าไม่มี Asset เดิมที่เหมาะสม หรือการ Reuse ทำให้ภาพ/Gameplay สื่อความหมายไม่ได้ ให้สร้าง Model หรือ Asset ใหม่ได้

#### ลำดับการตัดสินใจ

1. **ค้นหา Vanilla Asset ก่อน:** สำรวจ Asset/Prefab/Item Catalog ที่ SDK และ Game Build ปัจจุบันเข้าถึงได้ รวมถึงโต๊ะทำงาน คอมพิวเตอร์ จอ เครื่องจักร อุปกรณ์โรงงาน สินค้าที่วางขาย Furniture, Props, Icons และ Materials
2. **Reuse โดยตรง:** ถ้ามี Model เดิมที่หน้าตาและขนาดเหมาะสม ให้ Reference หรือ Instantiate ผ่านวิธีที่ SDK รองรับ ห้าม Copy ไฟล์ Asset เกมมาใส่ใน Mod โดยไม่จำเป็น
3. **Reuse แบบประกอบ:** ถ้าไม่มี Model ตรงประเภท ให้ประกอบอุปกรณ์จาก Asset เดิมหลายชิ้น เช่น โต๊ะ + คอมพิวเตอร์ + จอ + เครื่องมือ เพื่อสื่อว่าเป็น Research Station
4. **Reuse แบบปรับแต่งอย่างปลอดภัย:** อนุญาตให้ปรับ Scale, Rotation, Placement หรือ Material Property เฉพาะเมื่อ API รองรับและไม่ทำให้ Asset ต้นฉบับหรือธุรกิจอื่นในเกมเสียหาย ห้ามแก้ไขไฟล์ต้นฉบับของเกม
5. **สร้าง Asset ใหม่เมื่อจำเป็น:** หากไม่มี Asset ที่เหมาะสมจริง ๆ, รูปลักษณ์เดิมทำให้ผู้เล่นเข้าใจผิด, ต้องการจุดแสดงสินค้าเฉพาะ, หรือข้อจำกัดด้าน Collision/Interaction ทำให้ Reuse ใช้งานไม่ได้ ให้สร้าง Model/Prefab/Texture/Icon ใหม่ได้
6. **สร้างเฉพาะส่วนที่ขาด:** แม้มีเหตุผลต้องสร้างใหม่ ให้ Reuse ส่วนประกอบที่มีอยู่แล้วต่อไป เช่น ใช้โต๊ะเดิมร่วมกับเครื่อง 3D Printer Model ใหม่ ไม่สร้างห้องและอุปกรณ์ทุกชิ้นขึ้นใหม่ทั้งหมด

#### กฎสำหรับ Product Model และสินค้า

- สินค้า R&D ทุกชิ้นต้องตรวจสอบก่อนว่ามี Product Model, Display Model, Store Shelf Item หรือ Product Variant เดิมที่สามารถนำกลับมาใช้ได้หรือไม่
- ถ้าเป็นสินค้าใหม่ที่มีรูปลักษณ์ใกล้เคียงสินค้าเดิม อาจใช้ Model เดิมเป็น Visual Representation ได้ โดย Product ID, คุณสมบัติ, ราคา, คุณภาพ, Version และข้อมูลวิจัยต้องแยกเป็นของ Mod อย่างชัดเจน
- ห้ามอ้างว่าสินค้ากลายเป็น Native Product เพียงเพราะเปลี่ยนชื่อ/ไอคอน/ค่าข้อมูล หากยังไม่ได้ทดสอบ Catalog, Inventory และ Sales Integration จริง
- หากสินค้าไม่มี Model เดิมที่สื่อความหมายได้ หรือจำเป็นต้องมีรูปลักษณ์เฉพาะเพื่อแยกความแตกต่างในตลาด ให้สร้าง Product Model ใหม่ได้
- การ Reuse Visual Model ไม่ได้หมายความว่าสินค้านั้นมีสูตรการผลิตหรือ Supply Chain จริงโดยอัตโนมัติ ต้องตรวจสอบระบบการผลิตและการขายแยกต่างหาก

#### มาตรฐานเมื่อสร้าง Model ใหม่

- รูปแบบและสัดส่วนต้องกลมกลืนกับ Art Direction ของ Big Ambitions ไม่ควรเป็น Asset สมจริงจัดหรือ Stylized แตกต่างจากเกมเดิม
- ใช้ Polygon/Texture/Material เท่าที่จำเป็น และกำหนด LOD/Collision/Collider ตามความเหมาะสมของระยะมองและการโต้ตอบ
- ใช้ Pivot, Scale, Orientation และ Bounds ให้ถูกต้อง เพื่อให้วางใน Property และ Snap กับ Furniture ได้
- ตั้งชื่อ Asset และ ID ด้วย Prefix ของ Mod เช่น `ardl_` เพื่อป้องกันชื่อชนกับเกมหรือ Mod อื่น
- ใช้ Asset Bundle/Manifest/Import Pipeline ตาม Official SDK เท่านั้น ตรวจสอบ Unity Version และ Import Setting ของ Game Build ก่อน Build
- ห้ามนำ Model จากเกมอื่นหรือ Asset ที่ไม่มีสิทธิ์ใช้งานมา Bundle
- หากสร้าง Product Model ให้สร้าง Icon/Thumbnail ที่สอดคล้องกันด้วยเมื่อ UI ต้องใช้ แต่ไม่จำเป็นต้องสร้างภาพซ้ำถ้าใช้ Icon เดิมได้เหมาะสม
- เก็บ Source File ของ Asset ใหม่ที่ Mod สร้างเอง (เช่นไฟล์ต้นฉบับจากเครื่องมือ 3D) ไว้ในโฟลเดอร์แยก เพื่อให้แก้ไขและ Build ซ้ำได้

#### Asset Audit – ต้องทำก่อนสร้าง Model ใหม่

AI Agent ต้องสร้างไฟล์ `ASSET_AUDIT.md` ก่อนเริ่มงาน Model/Prefab โดยมีตารางอย่างน้อยดังนี้:

| Required Asset / Use | Existing Game Asset Candidate | Reuse Method | Fit (Good/Partial/No) | New Asset Needed? | Reason / Evidence |
|---|---|---|---|---|---|
| Basic Workbench | ระบุ Asset/Prefab ที่พบจริง | Direct / Composite / None | ... | Yes/No | ... |
| Research Computer | ระบุ Asset/Prefab ที่พบจริง | Direct / Composite / None | ... | Yes/No | ... |
| Testing Station | ระบุ Asset/Prefab ที่พบจริง | Direct / Composite / None | ... | Yes/No | ... |
| 3D Printer | ระบุ Asset/Prefab ที่พบจริง | Direct / Composite / None | ... | Yes/No | ... |
| Product Display Models | ระบุ Product Model ที่พบจริงตาม Category | Direct / Variant / New | ... | Yes/No | ... |
| Research UI Icons | ระบุ Icon ที่พบจริง | Direct / New | ... | Yes/No | ... |

ห้ามใส่ชื่อ Asset/Prefab แบบคาดเดาใน Audit ต้องบันทึกชื่อ/Path/ID/วิธี Resolve ที่ตรวจพบจริงจาก SDK หรือ Game Build ที่กำลังพัฒนา หาก SDK ไม่เปิดให้ค้น Asset โดยตรง ให้ทดลองจากตัวอย่าง Mod หรือ API ที่ได้รับอนุญาตและบันทึกข้อจำกัดไว้

**เกณฑ์อนุมัติการสร้างใหม่:** สร้าง Model ใหม่ได้เมื่อ Audit แสดงว่าไม่มี Asset เดิมที่เหมาะสม (Fit = No), Asset เดิมใช้ไม่ได้ในเชิง Technical, หรือการ Reuse ทำให้ UX/ความเข้าใจของผู้เล่นเสียไปอย่างมีนัยสำคัญ กรณี Fit = Partial ให้พิจารณาการประกอบ/ปรับ Placement ก่อนสร้างใหม่

**Deliverable:** `ASSET_AUDIT.md` พร้อมรายการ Asset ที่ Reuse, Asset ที่ประกอบจากของเดิม และ Asset ใหม่ที่ต้องสร้างพร้อมเหตุผล

---

## 14. Performance & Reliability

- ห้ามคำนวณ Research ทุก Frame
- ใช้ Tick ตาม Game Time หรือ Scheduler ที่เหมาะสม
- Cache ข้อมูล Static เช่น Equipment Definition และ Category Definition
- ห้ามสแกน Game Object ทั้ง Scene ซ้ำ ๆ โดยไม่มีเหตุผล
- การอัปเดต UI ต้องทำเฉพาะเมื่อข้อมูลเปลี่ยนหรือเมื่อเปิดหน้า
- Event Handler ทุกตัวต้องมี Error Handling
- Log Error พร้อมชื่อระบบและ Project ID
- ห้ามกลืน Exception ที่ทำให้ข้อมูล Save เสียหาย
- ต้องรองรับ Save/Load ขณะมี Research Project กำลังทำงาน
- ต้องป้องกันการเรียก Economy Transaction ซ้ำเมื่อ Game Event ถูกยิงซ้ำ

---

## 15. Compatibility Requirements

### 15.1 Base Game

- ตรวจสอบ Game Version/Build ก่อนโหลด Mod
- ถ้า API ที่จำเป็นไม่พร้อม ให้ปิดเฉพาะ Integration ที่ได้รับผลกระทบ และแสดง Warning
- ห้ามทำให้ Save เดิมเปิดไม่ได้
- ห้ามแก้ไข Game Files ต้นฉบับ
- ใช้ Official Mod Loading/Manifest/Build Workflow เท่าที่ทำได้

### 15.2 Real Life Overhaul

ทดสอบอย่างน้อย 3 แบบ:

1. เปิดเฉพาะ Advanced R&D Laboratory
2. เปิดเฉพาะ Real Life Overhaul
3. เปิดทั้งสอง Mod พร้อมกัน

ตรวจสอบ:

- เปิด Save ได้
- Phone App ไม่ทับกัน
- ไม่มี Duplicate Event Subscription
- ไม่มี Economy Transaction ซ้ำ
- ไม่มี Exception จากการค้นหา RLO API ที่ไม่มีอยู่
- ปิด/เปิด RLO แล้ว R&D Mod ยังทำงานตามปกติ

**ห้ามใช้ Reflection เข้าไปแก้ Private State ของ RLO เป็นวิธีหลัก** และห้ามใช้ RLO เป็น Mandatory Dependency เว้นแต่ผู้พัฒนา Mod ตัดสินใจภายหลังและมี API/Permission ที่เหมาะสม

---

## 16. Config และ Mod Settings

สร้าง Config ที่ผู้เล่นปรับได้:

| Setting | Default | Description |
|---|---|---|
| `EnableResearchSystem` | true | เปิด/ปิด R&D |
| `ResearchSpeedMultiplier` | 1.0 | ตัวคูณความเร็ววิจัย |
| `ResearchCostMultiplier` | 1.0 | ตัวคูณค่าใช้จ่าย |
| `PrototypeFailureRate` | 1.0 | ตัวคูณความเสี่ยง Prototype |
| `EnableVirtualMarket` | false | เปิดตลาดจำลองเมื่อไม่มี Sales Integration |
| `EnableCompetitorAI` | true | เปิดคู่แข่ง AI ที่ทำ R&D และเปิดตัวสินค้าเอง |
| `CompetitorCount` | 5 | จำนวนคู่แข่งจำลอง (แนะนำ 3–8) |
| `CompetitorDifficulty` | normal | ระดับความสามารถคู่แข่ง: easy/normal/hard |
| `CompetitorResearchSpeedMultiplier` | 1.0 | ตัวคูณความเร็ววิจัยคู่แข่ง |
| `CompetitorBudgetMultiplier` | 1.0 | ตัวคูณงบ R&D คู่แข่ง |
| `MaxRivalProjectsPerCompany` | 2 | จำนวน Project ที่ทำพร้อมกันต่อคู่แข่ง |
| `EnableCompetitorNews` | true | แสดงข่าวการวิจัย/เปิดตัวสินค้าของคู่แข่ง |
| `EnableRLOCompatibility` | false | เปิด Optional RLO Adapter |
| `ShowDebugLogs` | false | เปิด Debug Logging |

การปิด Mod ต้องไม่ทำให้ข้อมูล Save ของระบบอื่นเสียหาย

---

## 17. Localization

ต้องรองรับอย่างน้อย:

- English (`en`)
- Thai (`th`)

UI Text ทั้งหมดต้องเรียกจาก Localization Key ห้าม Hardcode ภาษาไว้ใน C# โดยตรง

ตัวอย่าง Key:

```json
{
  "rdlab.app.title": "R&D Manager",
  "rdlab.dashboard.title": "Research Dashboard",
  "rdlab.lab.status.operational": "Operational",
  "rdlab.project.stage.prototype": "Prototype Development",
  "rdlab.project.action.launch": "Launch Product",
  "rdlab.error.product_api_unavailable": "The game does not expose a supported product registration API."
}
```

ต้องมี Key ภาษาไทยที่ครบทุก Key ใน `en.json` และตรวจสอบ Placeholder ให้ตรงกัน

---

## 18. Testing & Acceptance Criteria

ห้ามถือว่า Build ผ่าน = Mod ใช้งานได้ ต้องมี Gameplay Test ในเกมจริง

### 18.1 Build & Loading

- [ ] Build ผ่านด้วย Official SDK
- [ ] Mod ปรากฏในหน้า Mods
- [ ] Enable/Disable ได้
- [ ] ไม่มี Missing Dependency ที่ไม่ได้ประกาศ
- [ ] ไม่มี Exception ตอนเริ่มเกม
- [ ] ใช้ได้กับ Game Build เป้าหมายที่ระบุใน Release

### 18.1A New Ownable Business Type

- [ ] `R&D Laboratory` ปรากฏในรายการประเภทธุรกิจตอนเปิดกิจการ
- [ ] ผู้เล่นเปิดกิจการ R&D Lab ใหม่ได้โดยไม่ต้องมี RLO
- [ ] R&D Lab ปรากฏใน Business Manager / BizMan พร้อมชื่อ สถานที่ สถานะ และข้อมูลการเงิน
- [ ] R&D Lab มี Business Instance / ID แยกจากธุรกิจประเภทอื่นและจาก RLO
- [ ] ผู้เล่นเช่าหรือซื้อพื้นที่ที่รองรับ และผูก Location กับ Business Instance ได้
- [ ] พนักงานและ Workstation ถูกผูกกับ R&D Lab ที่ถูกต้อง
- [ ] รายได้และค่าใช้จ่ายของแต่ละ Lab ไม่ปะปนกัน และไม่บันทึกซ้ำกับยอดขายสินค้าปลายทาง
- [ ] Save/Load, Close Business และเปิดหลาย Lab (ถ้าเกม/API อนุญาต) ทำงานได้โดยไม่สูญหายหรือ Duplicate
- [ ] หากใช้ Vanilla Office/Furniture เป็น Placeholder ต้องยังคงลงทะเบียนเป็น New Business Type จริง
- [ ] หากไม่สามารถ Register Custom Business Type ได้ ต้องรายงาน Blocker แทนการส่งมอบ Phone App-only Fallback
- [ ] การเปิดกิจการใช้ Business Creation Workflow มาตรฐาน ไม่มีหน้า/ปุ่มลัดที่ข้ามข้อกำหนดของ Vanilla/RLO
- [ ] ไม่มีเงินขั้นต่ำ/Level/วุฒิ/ชื่อเสียง/จำนวนธุรกิจเดิมที่ Mod สร้างขึ้นเองโดยไม่มี Rule ต้นฉบับรองรับ
- [ ] ค่า Registration/Deposit/Rent/Fit-out ถูกเรียกเก็บผ่าน Economy/Property Flow มาตรฐาน ไม่ซ้ำกับค่าใช้จ่ายของ Mod
- [ ] เมื่อติดตั้ง RLO และเปิด Business/Company feature ให้ Adapter เคารพ RLO Policies ที่เกี่ยวข้องโดยไม่ duplicate fees, licences, tax หรือ closure rules
- [ ] เมื่อปิด RLO หรือปิด feature ย่อยที่เกี่ยวข้อง Mod fallback ไป Native Vanilla ได้โดยไม่ Error
- [ ] มี `COMPATIBILITY_MATRIX.md` ระบุ Game/RLO Version, Feature Toggle และ Rules Provider ที่ทดสอบจริง

### 18.2 Laboratory

- [ ] สร้าง Basic Lab ได้
- [ ] Upgrade Lab ได้
- [ ] ซื้อ Equipment ได้
- [ ] Equipment ไม่ซ้ำหลัง Load
- [ ] Upkeep คิดเงินเพียงครั้งเดียวต่อรอบ
- [ ] Lab Status ถูกต้องหลัง Load Save

### 18.3 Staff

- [ ] การรับสมัครใช้ Candidate/Recruitment Workflow ของ Vanilla หรือ RLO ตาม Rules Provider ที่กำลังทำงาน
- [ ] ไม่มี Instant Hire/Free Employee/Generate Employee ที่ข้าม candidate eligibility หรือ hiring cost
- [ ] Research Role/Skill ผูกกับ Business Type และ Recruitment Source ได้อย่างถูกต้อง หรือใช้ Employee Metadata fallback โดยไม่สร้าง Employee ปลอม
- [ ] Candidate eligibility, Wage Expectation/Going Rate, Recruitment Fee และ Business Eligibility ไม่ถูก bypass
- [ ] พนักงานมี Workstation/Desk และ Shift ตาม Schedule/Job Demand ก่อนนับเป็น Active Research Staff
- [ ] Salary/Payroll คิดตามรอบถูกต้องเพียงครั้งเดียว ไม่ซ้ำระหว่าง Native กับ RLO/Mod
- [ ] Raises, absences, sick leave, overtime, strikes, resignation และ transfer ไม่ชนกับ Lifecycle ของ Native/RLO
- [ ] Skill Bonus คำนวณถูกต้องและมีเพดาน
- [ ] Researcher คนเดิมไม่ถูกสร้างซ้ำหลัง Load
- [ ] การยกเลิก Project คืน Staff Assignment ได้โดยไม่ลบ Shift ที่ผู้เล่นกำหนดเอง
- [ ] ทดสอบได้ทั้ง Vanilla-only, RLO-on, RLO feature-off และ RLO version mismatch

### 18.4 Research Pipeline

- [ ] สร้าง Project ได้
- [ ] Market Research ได้ผลลัพธ์คงที่สำหรับ Save/Project เดียวกัน
- [ ] Research Progress เพิ่มตาม Game Time
- [ ] Progress ไม่เพิ่มตอน Pause หาก Game Time ไม่เดิน
- [ ] Prototype สร้างผลลัพธ์ได้
- [ ] Testing เพิ่ม/ลดคะแนนอย่างมีเหตุผล
- [ ] Improve และ Retest ใช้เงิน/เวลาได้ถูกต้อง
- [ ] Project Cancel ไม่ทำให้ข้อมูลอื่นเสียหาย
- [ ] ReadyForLaunch เกิดเมื่อผ่านเงื่อนไข

### 18.5 Product / Sales Integration

- [ ] Product มี Unique ID
- [ ] Product Definition บันทึกและ Load ได้
- [ ] Product เชื่อม Catalog ของเกมได้จริง หรือแสดง Unsupported อย่างชัดเจน
- [ ] Product ที่ Launch แล้วไม่สร้างซ้ำหลัง Load
- [ ] ถ้า Native Product Integration สำเร็จ สามารถนำสินค้าไปขายในร้านที่รองรับได้
- [ ] Inventory และ Sales เปลี่ยนแปลงผ่าน API ของเกมเท่านั้น
- [ ] รายได้ไม่ถูกบวกซ้ำจาก Mod และเกม

### 18.6 Competitor AI & Market Competition

- [ ] สร้างบริษัทคู่แข่งตามจำนวนที่ Config กำหนดได้
- [ ] คู่แข่งแต่ละรายมี Archetype, เงินทุน และกลยุทธ์ต่างกัน
- [ ] คู่แข่งเริ่ม Research Project ได้โดยอัตโนมัติตาม Game Time
- [ ] Research Progress ของคู่แข่งเพิ่มตามงบ/ความสามารถ/เวลา ไม่เพิ่มตอน Pause
- [ ] คู่แข่งมี Prototype/Test/Failure/Launch ตาม Pipeline ที่กำหนด
- [ ] คู่แข่งเปิดตัวสินค้าใหม่และ Research Version ถัดไปได้
- [ ] สินค้าคู่แข่งมี Unique ID และไม่ Duplicate หลัง Save/Load
- [ ] สินค้าคู่แข่งส่งผลต่อ Demand/Price Pressure/Market Share ใน Virtual Market จริง
- [ ] Market Share รวมของแต่ละ Category + Segment ไม่เกิน 100%
- [ ] คู่แข่งไม่รู้ข้อมูล Project ลับของผู้เล่นก่อนเปิดเผย
- [ ] คู่แข่งมี Budget Gate/Cooldown และไม่สร้างสินค้า/เงินไม่จำกัด
- [ ] ข่าวคู่แข่งและหน้า Competition แสดงข้อมูลที่สัมพันธ์กับ Save จริง
- [ ] เมื่อปิด Competitor AI ระบบหยุดสร้างการตัดสินใจใหม่โดยไม่ลบข้อมูลเดิม
- [ ] หากใช้ Native Competitor API ต้องไม่มีการคิด Market Impact ซ้ำกับ Virtual Simulation
- [ ] UI แยก Native Competitor กับ Simulated Competitor ชัดเจน

### 18.7 Compatibility / Save Safety

- [ ] เปิด Save เก่าที่ไม่มี R&D Data ได้
- [ ] Save/Load ระหว่างมี Project ทำงานได้
- [ ] Migration จาก Schema Version เก่าได้
- [ ] เปิดพร้อม RLO ได้
- [ ] ปิด RLO แล้ว R&D ยังทำงานได้
- [ ] Disable/Uninstall Mod ตามขั้นตอนที่กำหนดแล้ว Save ไม่เสีย

### 18.8 Balance

- [ ] Basic Lab ไม่ทำกำไรเกินจริงเมื่อเทียบกับธุรกิจปกติ
- [ ] Tier สูงใช้เงินและเวลาสมเหตุสมผล
- [ ] Research Speed มีเพดาน
- [ ] ไม่สามารถกด Load/Save เพื่อรับเงินหรือ Research Progress ซ้ำ
- [ ] Market Failure มีเหตุผลอธิบายให้ผู้เล่นเข้าใจ

---

## 19. Implementation Roadmap

ต้องทำตามลำดับ ห้ามเริ่มจากระบบ 3D/Asset ก่อนพิสูจน์ว่า Product Integration ทำได้

### Phase 0 – SDK Reconnaissance (สำคัญที่สุด)

1. Clone Official SDK Repository
2. เปิดตัวอย่าง Mod ที่ใกล้เคียงกับ Phone App, UI, Save Data และ Business Integration
3. ตรวจสอบว่ามี Sample Mod ของ EA 0.11 สำหรับการเพิ่ม Business Type และ Items อยู่ใน SDK/Workshop หรือไม่ และบันทึกตำแหน่ง/เวอร์ชัน
4. ตรวจสอบ Manifest และ Mod Loading Lifecycle
5. ตรวจสอบ Game DLLs สำหรับ Business Type Registration, Property, Employee/Workstation, Product/Catalog/Inventory/Sales APIs
6. จดรายการ API ที่พบจริง พร้อม Namespace, Type, Method, Parameters และข้อจำกัด
7. สร้าง Minimal Proof of Concept สำหรับ Custom Business Type และทดสอบว่าเปิดธุรกิจและแสดงใน BizMan ได้
8. ตรวจสอบว่าเพิ่ม Product Definition ใหม่ได้จริงหรือทำได้เฉพาะ Product Variant
9. สร้าง Minimal Mod ที่แสดง Phone App และ Save/Load Data ได้
10. สำรวจ Vanilla Asset สำหรับ Lab Equipment, Furniture, Workstation, Product Models และ UI Icons พร้อมจัดทำ `ASSET_AUDIT.md`
11. ถ้าพบ RLO ให้ตรวจ RLO version, feature toggles, Developer Docs และ Source ที่เกี่ยวข้องกับ Business Registration, Staffing, Recruitment, Staff Roles, Work Schedule, Company Rules และ Licences; ระบุ Public API/Integration Point ที่ใช้ได้จริง
12. เปรียบเทียบกฎที่ใช้กับ R&D Lab ใน 2 โหมด (Vanilla และ RLO) และจัดทำ `COMPATIBILITY_MATRIX.md` โดยระบุ Rules Provider, เงื่อนไขเปิดกิจการ, ช่องทางรับสมัคร, Wage/Payroll, Workstation/Shift, Licences/Business Policies และ Fallback เมื่อ Feature ถูกปิด
13. ระบุ Asset ที่ Reuse ได้ทันที, Asset ที่ควรประกอบจากของเดิม และรายการที่จำเป็นต้องสร้าง Model ใหม่ พร้อมเหตุผลทางภาพ/เทคนิค

**Deliverables:** `SDK_RECONNAISSANCE.md` พร้อมหลักฐาน API สำหรับ Custom Business Type, Property, Employee/Workstation, Recruitment, Schedule, Save/Load และข้อสรุปว่า Native Product Integration ทำได้ระดับใด; `ASSET_AUDIT.md` ที่บันทึกผลการตรวจสอบ Asset จริง; และ `COMPATIBILITY_MATRIX.md` ที่เปรียบเทียบ Vanilla/RLO Rules ตาม Version และ Feature Toggle จริง

### Phase 1 – New Business Type + Core R&D MVP

- Register `R&D Laboratory` as a new ownable Business Type
- Show R&D Laboratory in New Business Selection and BizMan
- Business instance, property/location, operational status, finances and Save/Load
- Basic Lab interior/workstations โดย Reuse Vanilla Assets ก่อน; สร้างเฉพาะ Model ที่ Asset Audit ยืนยันว่าจำเป็น
- Reuse Product Models/Display Models เดิมสำหรับสินค้า R&D ที่มีรูปลักษณ์ใกล้เคียง; สร้าง Product Model ใหม่ได้เมื่อไม่มีของเดิมที่เหมาะสม
- R&D Phone App
- Basic Lab
- Research Role/Skill Integration ผ่าน Vanilla/RLO Recruitment & Employee workflow; Mod-only Research Metadata เป็น fallback เท่านั้น (ห้ามสร้าง Parallel HR/Payroll)
- Research Points
- Project Creation
- Market Research แบบจำลอง
- Prototype Stage
- Testing Stage
- Save/Load

**เป้าหมาย:** ผู้เล่นเปิดและบริหาร R&D Laboratory ในฐานะประเภทธุรกิจใหม่ได้จริง พร้อมทำวงจร R&D ให้จบได้ โดยยังไม่อ้างว่าขายสินค้าใหม่ผ่านเกมได้จนกว่า Product/Sales Integration จะผ่านการทดสอบ

### Phase 2 – Product Integration

- Product Definition
- Product Registry Adapter
- Product Variant / Native Product Registration ตาม API ที่ตรวจสอบแล้ว
- Store Compatibility
- Inventory / Pricing / Sales Integration
- Sales Insights

**เป้าหมาย:** สินค้า R&D อย่างน้อย 1 Category นำไปขายในร้านค้าปกติของเกมได้จริง หาก API ทำได้

### Phase 3 – Competitor AI & Expansion

- Competitor Company Profiles / Archetypes
- Rival AI Decision Scheduler และ Research Pipeline
- Rival Product Catalog และ Product Versioning
- Virtual Market Share / Price Pressure / Market Saturation
- Competitor News และ Market Intelligence UI
- Difficulty / Budget / Performance Balancing
- Lab Tier 2–4
- Advanced Equipment
- Staff Role & Skill Progression
- Product Versioning
- Product Categories เพิ่มเติม
- Market Trends
- Certification / Compliance

### Phase 4 – Polish & Release

- Localization Thai/English
- Balance Pass
- Save Migration Tests
- RLO Coexistence Tests
- Performance Tests
- Mod Description / Thumbnail
- Release Notes / Known Limitations

---

## 20. สิ่งที่ AI Coding Agent ต้องส่งมอบ

1. `SDK_RECONNAISSANCE.md` – สรุป API ที่ตรวจสอบได้จริง
2. Source Code ของ Mod แยกจาก RLO
3. Official SDK Manifest และ Dependency ที่ถูกต้อง
4. R&D Phone App ที่ใช้งานได้
5. Laboratory, Staff และ Research Project System
6. Product Integration Adapter พร้อมผลทดสอบ
7. Save/Load และ Migration
8. English/Thai Localization
9. Unit Tests สำหรับ Formula, State Transition และ Save Migration เท่าที่ทำได้
10. Gameplay Test Checklist พร้อมผลการทดสอบจริง
11. Build Output และวิธีติดตั้ง
12. `ASSET_AUDIT.md` ระบุ Vanilla Asset ที่ Reuse, Asset ที่ประกอบจากของเดิม และเหตุผลของทุก Model ใหม่
13. Source File และ Build Instructions สำหรับ Custom Model/Texture/Icon ที่ Mod สร้างเอง (ถ้ามี)
14. README ที่ระบุ Game Build, Dependencies, Known Limitations และวิธี Uninstall

### Definition of Done

Mod จะถือว่าเสร็จสมบูรณ์เมื่อ:

- ผู้เล่นสร้าง Lab ได้
- จ้าง Research Staff ได้
- เริ่มและทำ Research Project จนสำเร็จได้
- ได้ Product Definition ที่บันทึกลง Save ได้
- สินค้าสามารถเข้าสู่ระบบ Catalog/Inventory/Sales ของเกมจริงอย่างน้อยหนึ่ง Category หรือมีการระบุข้อจำกัดชัดเจนว่าเป็น Virtual Product เท่านั้น
- คู่แข่ง AI สามารถทำ R&D, เปิดตัวสินค้า และแข่งขันในตลาดได้อย่างอิสระจากการกระทำของผู้เล่น
- สินค้าคู่แข่งส่งผลต่อ Market Share/Price Pressure ในตลาดจำลอง หรือ Native Market API ตาม Integration ที่ตรวจสอบแล้ว
- เปิด/โหลด Save ซ้ำแล้ว Progress, Player Product และ Competitor Product ไม่หายหรือซ้ำ
- ทำงานร่วมกับ Real Life Overhaul ได้โดยไม่ Error
- มี `ASSET_AUDIT.md` และยืนยันว่าได้ Reuse Asset เดิมก่อนสร้าง Model ใหม่ทุกกรณี
- Model ใหม่ทุกชิ้นมีเหตุผลรองรับ มี Prefix ของ Mod และไม่ Override Asset ต้นฉบับ
- Build ผ่านและผ่าน Gameplay Test ตาม Acceptance Criteria

---

## 21. คำสั่งสำหรับ AI Agent

ให้ดำเนินการตามข้อกำหนดนี้โดยยึดลำดับความสำคัญดังต่อไปนี้:

1. **สำรวจ SDK และ Game DLLs ก่อนเขียนระบบหลัก** ห้ามเดา API
2. พิสูจน์ให้ได้ก่อนว่าเกมรองรับการเพิ่มสินค้าใหม่เข้าสู่ Product Catalog หรือไม่
3. สร้าง Mod แยกอิสระ ไม่แก้ Source/Assets/DLL ของ Real Life Overhaul
4. สร้าง MVP ให้ Save/Load และ Research Pipeline ทำงานได้ก่อน
5. เชื่อมระบบ Economy, Employee, Product, Inventory, Sales และ Competitor ผ่าน API ที่ตรวจสอบแล้วเท่านั้น
6. พัฒนาระบบ Rival AI ให้คู่แข่งวิจัยสินค้า เปิดตัว และแข่งขันได้ แม้ผู้เล่นไม่ได้ทำ R&D ในช่วงนั้น
7. ถ้าไม่มี Native NPC/Competitor API ให้ใช้ Mod-simulated Rival AI และระบุชัดว่าเป็น Virtual Competitor
8. ไม่สร้างยอดขายหรือรายได้ปลอมเพื่อทำให้ดูเหมือน Native Integration สำเร็จ
9. หาก API ไม่รองรับ ให้บอกข้อจำกัดและเสนอ Fallback ที่ไม่ทำให้ผู้เล่นเข้าใจผิด
10. ทดสอบในเกมจริงทุก Phase พร้อมแนบ Log/Error ที่สำคัญ
11. อย่าแก้หรือเขียนทับ Save เกมจริงระหว่างทดสอบ ให้ใช้ Test Save และสำรองข้อมูลก่อน
12. เมื่อมีการแก้ไข ให้ Build และรันทดสอบ Regression ที่เกี่ยวข้องทุกครั้ง
13. ก่อนสร้าง Model/Prefab/Texture/Icon ใหม่ ต้องตรวจสอบ Vanilla Asset และบันทึกผลใน `ASSET_AUDIT.md` ก่อนเสมอ แต่หากไม่มี Asset ที่เหมาะสม ให้สร้างใหม่ได้โดยรักษา Art Direction และมาตรฐาน Performance ของเกม

**Priority สูงสุด:** (1) ผู้เล่นวิจัยและนำสินค้าออกขายได้จริงตาม API ที่เกมรองรับ (2) คู่แข่ง AI ต้องวิจัยและเปิดตัวสินค้าได้เอง พร้อมส่งผลต่อการแข่งขันในตลาด (3) Reuse Vanilla Assets ก่อนและสร้าง Model ใหม่เฉพาะเมื่อจำเป็น (4) ต้องไม่ทำให้ Economy หรือ Save ของ Big Ambitions และ Real Life Overhaul เสียหาย

---

## 22. References

อ้างอิงข้อมูล Modding และระบบที่ตรวจสอบ ณ วันที่ 3 ธันวาคม 2026:

1. Hovgaard Games – Official Big Ambitions Modding SDK  
   https://github.com/hovgaardgames/bigambitions
2. Big Ambitions Steam Workshop  
   https://steamcommunity.com/app/1331550/workshop/
3. ZGD_BA Framework – Community API Reference (ใช้เป็นทางเลือกเท่านั้น)  
   https://www.nexusmods.com/bigambitions/mods/12
4. Real Life Overhaul – Source Repository  
   https://github.com/AdultCudi/real-life-overhaul
5. Real Life Overhaul – Nexus Mod Page  
   https://www.nexusmods.com/bigambitions/mods/33

> หมายเหตุ: ความสามารถในการเพิ่มสินค้าใหม่เข้าสู่ Catalog, Inventory และ Sales ของเกมยังต้องตรวจสอบจาก SDK/Game DLLs ของ Game Build ที่ติดตั้งจริง เอกสารนี้จึงกำหนด API Integration เป็นงานสำรวจและ Acceptance Criteria ไม่ได้อ้างว่ามี API ดังกล่าวแน่นอน


## Appendix A – External Rule References (ตรวจสอบล่าสุด 2026-12-03)

เอกสารต่อไปนี้ใช้เป็นจุดเริ่มต้นสำหรับ Agent ในการตรวจสอบ Workflow ไม่ใช่การอนุญาตให้ Hard-code ตัวเลขหรือสมมติว่า API ทุกตัวเป็น Public API:

- Big Ambitions official community confirms the EA 0.11 sample mod demonstrates adding a new Business Type and Items: https://forum.bigambitionsgame.com/t/modding-support-for-new-business-types/6196
- RLO Staff and roles reference: documents role catalogues and explains that a hire at a tech firm needs both a role record and a valid desk shift; its staffing system uses the game's employee and schedule data: https://github.com/AdultCudi/real-life-overhaul/blob/main/docs/features/staffing.md
- RLO Hiring professionals: documents job boards, applicants/offers, recruitment/search firms and professional hiring paths: https://github.com/AdultCudi/real-life-overhaul/blob/main/docs/features/tech-hiring.md
- RLO Running a business: documents the mod's optional company-management parts, including wage/raise/strike/overtime/sick-pay rules and business licences; licence applicability depends on business type and operating hours/activities: https://github.com/AdultCudi/real-life-overhaul/blob/main/docs/features/economy-company.md
- RLO New kinds of shop: documents registering custom business types into the game's own BizMan/business-start flow and linking related game systems such as food licences only where relevant: https://github.com/AdultCudi/real-life-overhaul/blob/main/docs/features/shops.md

**Important:** RLO changes frequently. Agent must inspect the exact source/version installed by the user before implementation and must not assume current `main` branch equals the user's installed Workshop build.

---

## Appendix B – v1.1.0 Expansion Specification (อัปเดต 2026-12-04)

ส่วนขยายเพิ่มเติมที่พัฒนาและทดสอบจริงใน `v1.1.0` (Save Schema `v5`, Automated Tests `62/62`, Localization EN/TH `586` keys):

### B.1 การปรับสมดุลต้นทุนการวิจัยระดับ End-Game (Progressive 20x → 50x)
- ปรับค่าใน `Data/product-tiers.json` แบบไล่ระดับตาม Tier เพื่อรองรับเศรษฐกิจช่วงกลางถึงท้ายเกม:
  - **Tier 1 (20x):** Budget \$160,000 | Prototype \$50,000 | Testing \$30,000 | Improvement \$24,000
  - **Tier 2 (25x):** Budget \$550,000 | Prototype \$162,500 | Testing \$100,000 | Improvement \$75,000
  - **Tier 3 (32x):** Budget \$1,760,000 | Prototype \$480,000 | Testing \$304,000 | Improvement \$224,000
  - **Tier 4 (40x):** Budget \$5,200,000 | Prototype \$1,400,000 | Testing \$880,000 | Improvement \$640,000
  - **Tier 5 (50x):** Budget \$15,000,000 | Prototype \$4,000,000 | Testing \$2,500,000 | Improvement \$1,750,000
- ปรับ `marketResearchBaseCost` ใน `Data/balance.json` เป็น **\$50,000** (25x) และปรับค่าใช้จ่ายใน **CEO Decision Events** ให้คูณตามระดับ Product Tier (`20x–50x`)
- แยกเพดานงบเริ่มต้นของ `CompetitorAIService` ไม่ให้บริษัทคู่แข่งจำลองขาดสภาพคล่องจากตัวคูณของผู้เล่น

### B.2 ระบบผลิตสินค้า R&D ในโรงงานของผู้เล่น (Native Factory Integration)
- เชื่อมต่อกับ `BigAmbitions.Factories` ใน `GameProductAdapter.RegisterProduct`:
  - ค้นหา `FactoryWorkstation` และ `Recipe` ต้นแบบของหมวดสินค้า Clone เป็น `Recipe` ใหม่ (`ardl_recipe_<productId>`) โดยคงวัตถุดิบตั้งต้น (`ingredients`) และ `machineVisuals` เดิมไว้ แล้วเปลี่ยน `output.item` เป็นสินค้า R&D ของผู้เล่น
  - ลงทะเบียนเข้า `FactoryWorkstation.supportedRecipes` และ `FactoriesHelper.AllRecipes` พร้อมถอดถอนคืนอย่างปลอดภัยใน `UnregisterAll()`

### B.3 ระบบขายส่ง B2B และสัญญาลิขสิทธิ์ให้คู่แข่ง (`B2BContractService`)
- เพิ่ม `IGameEconomyAdapter.TryAddMoney` (เรียกผ่าน `GameManager.ChangeMoneySafe` แบบปลอดภัย)
- เพิ่มโมเดล `CompetitorB2BOffer` ใน `RDLabSaveData.B2BOffers` (Schema `v5`) รองรับดีล 2 รูปแบบจากคู่แข่ง AI:
  1. **Wholesale Order (สั่งซื้อล็อตใหญ่ OEM):** สั่งซื้อจำนวน 350–4,200 ชิ้นตาม Tier โอนกำไรสุทธิ (`NetProfit = GrossRevenue - OEM FulfillmentCost`) เข้าบัญชีผู้เล่นทันทีเมื่อกดตอบรับ
  2. **Product License (ซื้อลิขสิทธิ์ผลิตและจำหน่าย):** จ่ายค่าลิขสิทธิ์ก้อนแรก (`UpfrontFee`) ทันที และจ่ายค่า `DailyRoyalty` รายวันอัตโนมัติใน `ResearchScheduler.ProcessNewDay` ต่อเนื่อง 14–28 วัน
- แยกการแสดงผลรายการ **รายจ่ายลงทุน (-)** และ **รายรับ B2B & Royalty (+)** ในแท็บการเงิน (`Finance`)

### B.4 ระบบวัตถุดิบจริงบนชั้นวางในห้องแล็บ & BizMan Logistics (`Data/materials.json`)
- เพิ่มเฟอร์นิเจอร์ `R&D Material Storage Rack` (`rd_material_rack`, `ardl:itemname_furnrdmaterialrack`) ที่ Clone จาก `ItemType.StorageShelf` จริง (`cargoCapacity > 0`, `iswarehousestorage`) และล้าง Cache `BuildingHelper.ShelfItemNames` เพื่อให้วางกล่องวัตถุดิบจริงซ้อนบนชั้นได้
- ผูกวัตถุดิบโรงงานจริงของเกมทั้ง 8 หมวดเข้ากับ `R&D Laboratory.businessProducts` (`spawnCustomers = false`) และเปิดแท็ก `TagRef.Buildingtypetag.iswarehousedestination` ให้ `ba:buildingtype_office` เพื่อให้ตั้งสายส่งของอัตโนมัติจาก **Warehouse → R&D Lab** ใน **BizMan Logistics Manager** ได้ทันที:
  - `electronics`: `ba:itemname_integratedcircuits` *(+ Copper Clad Laminate, Capacitors, Transistors, Resistors)*
  - `clothing`: `ba:itemname_fabricexpensive` *(+ Fabric Cheap)*
  - `beauty`: `ba:itemname_haircareformula` *(+ Uncut Gems Cheap/Expensive)*
  - `food_beverage`: `ba:itemname_bakingmix` *(+ Flavor Syrup, Sugar, Ground Coffee Beans, Caffeine Extract)*
  - `furniture`: `ba:itemname_glass` *(+ Clay)*
  - `home_appliance`: `ba:itemname_metalwire` *(+ Metal Band)*
  - `sports`: `ba:itemname_plastic` *(+ Metal Band)*
  - `toys_games`: `ba:itemname_battery` *(+ Paper Ream, Speaker)*
- ตรวจสอบสต็อกจริงด้วย `BuildingHelper.CountTotalResourcesInStock` และหักของจริงจากกล่องบนชั้นวางด้วย `ItemInstance.ReduceFromCargo` + `BuildingHelper.RemoveEmptyCargo` ในทุกขั้นตอน Prototype (ฐาน 10 / 25 / 50 / 90 / 150 ชิ้นตาม Tier 1–5), Testing (40%) และ Improvement (30%) พร้อมสวิตช์เปิด/ปิดใน Mod Options (`RequireMaterialsForResearch`)
