# Compatibility Matrix – Vanilla vs Real Life Overhaul (RLO)

> **วันที่ตรวจสอบ:** 2026-12-03  
> **Game Build:** Big Ambitions (Mono, `E:\Games\Big Ambitions`)  
> **Official SDK:** `https://github.com/hovgaardgames/bigambitions` (Unity `2022.3.62f2`)  
> **RLO Version ที่ตรวจพบจริง:** `RealLifeOverhaul v1.0.36.0` (`ModsLocal/RealLifeOverhaul/RealLifeOverhaul.dll`)

---

## 1. ผลการตรวจสอบ RLO Assembly & Feature Detection

จากการตรวจสอบแบบ Read-Only ต่อ `RealLifeOverhaul.dll` (`v1.0.36.0`):
- RLO ประกอบด้วยโมดูลย่อยที่มี Options แยกแต่ละระบบ เช่น `RealLifeOverhaul.Economy.StaffRules`, `RealLifeOverhaul.BusinessCatalogue`, `RealLifeOverhaul.BusinessDirector`, `RealLifeOverhaul.Insurance.InsuranceOptions`, `RealLifeOverhaul.Construction.ConstructionOptions` ฯลฯ
- RLO **ไม่ได้** เปิด Public Extension API สำหรับ External Mod ในการลงทะเบียน Custom R&D Business Role หรือ External Recruitment Pipeline โดยตรง
- ดังนั้นตาม Spec §2.4 ข้อ 5: `AdvancedRDLab` จะ **ไม่** เรียก Private API หรือแก้ Private State ของ RLO, **ไม่** คัดลอกโค้ด/Asset ของ RLO, และใช้ **Native Big Ambitions Business & Employee APIs** เป็นฐานร่วมที่ทั้ง Vanilla และ RLO ทำงานทับอยู่ได้อย่างปลอดภัยโดยไม่เกิดการซ้ำซ้อน

---

## 2. ตารางเปรียบเทียบ Rules Provider (Vanilla vs RLO)

| ระบบย่อย | Vanilla Only | RLO Installed + Active (`v1.0.36.0`) | RLO Disabled / Feature Off / Version Mismatch | แนวทางของ `AdvancedRDLab` |
|---|---|---|---|---|
| **การเปิดธุรกิจ (Business Creation)** | Big Ambitions Native (`Open New Business` -> `ba:buildingtype_office`) | ใช้ Native Business Creation Workflow เดียวกัน; RLO Business Policies ที่ apply กับ Office Business จะทำงานตามปกติ | Fallback อัตโนมัติไป Native Vanilla | ลงทะเบียน `ardl:businesstype_rdlab` ผ่าน `ModdingAPI.RegisterModBusinessType` — **ไม่มีปุ่มสร้างธุรกิจลัดใน Phone App** และไม่มี Registration Fee ลับ |
| **สถานที่ / ค่าเช่า (Property & Lease)** | Native `BuildingRegistration` (Rent / Buy Office) | Native `BuildingRegistration` + RLO Property/Lease rules (ถ้าเปิด) | Native Vanilla | `R&D Manager` ค้นหา `BuildingRegistration` ที่ `businessTypeName == "ardl:businesstype_rdlab"` โดยตรง ไม่หักค่าเช่าซ้ำ |
| **การจ้างพนักงาน (Recruitment & Hiring)** | Native Recruitment Agency / Headhunter -> `EmployeeInstance` | RLO Staffing / Recruitment Workflow (ถ้าเปิด) -> `EmployeeInstance` | Native Vanilla | **ลบปุ่ม Instant Hire / Candidate Generator ออกทั้งหมด** — ดึงพนักงานจริงจาก `SaveGameManager.Current.EmployeeInstances` ที่ประจำอยู่ที่ Address ของ R&D Lab เท่านั้น |
| **เงินเดือน / Payroll** | Native `EmployeeHelper.PayDailyWages()` | Native / RLO Payroll | Native Vanilla | **ไม่หักเงินเดือนพนักงานซ้ำใน Mod**; แสดงค่าจ้างจริง (`employee.hourlyWage`) และเก็บเฉพาะ Research Role Metadata ผูกกับ `EmployeeInstance.id` |
| **Workstation & Shift / Absence** | Native `assignedWorkStationItems`, `assignedWeeklyHours`, `isAbsent` | Native + RLO Rota/Absence rules | Native Vanilla | พนักงานจะถูกนับเป็น Active Researcher และผลิต RP ได้เฉพาะเมื่อไม่ขาดงาน (`!isAbsent`) และมีตารางงาน/Workstation (`assignedWeeklyHours > 0 || assignedWorkStationItems.Count > 0`) |
| **ใบอนุญาต / ภาษี (Licences & Tax)** | Native `TaxHelper` | RLO Business/Company Rules (ถ้าเปิด) | Native Vanilla | ไม่สร้างใบอนุญาตที่ไม่เกี่ยวข้อง (เช่น Food/Alcohol) และไม่คิดภาษี/ค่าปรับซ้ำกับ RLO; รายจ่ายเฉพาะ R&D (อุปกรณ์/วัสดุทดลอง) หักผ่าน `GameManager.ChangeMoneySafe` พร้อม `isTaxDeductible: true` |
| **UI Compatibility Status** | แสดง `Vanilla Rules` | แสดง `RLO v1.0.36.0 Detected (Native Workflow Active)` | แสดง `Vanilla Rules` | แสดงสถานะแบบ Read-Only บน Header ของ `R&D Manager` |

---

## 3. กรณีทดสอบที่ต้องผ่าน (Test Matrix)

1. **Vanilla Only** (เปิดเฉพาะ `AdvancedRDLab`) — เปิดธุรกิจ `R&D Laboratory` ในอาคาร Office -> แสดงใน BizMan -> จ้างพนักงานผ่านระบบเกม -> จัด Shift/Desk -> ทำวิจัยและ Launch สินค้าได้
2. **RLO + AdvancedRDLab** (เปิดทั้งสอง Mod พร้อมกัน) — ไม่มี Exception, ไม่ทับ Phone App, ไม่หักเงินเดือนซ้ำ, ไม่ทับ Business Type ของ RLO (`AI Labs` / `Tech Firms`)
3. **RLO Off after playing with RLO** — Save ยังโหลดได้ตามปกติ และ R&D Lab ทำงานต่อด้วย Vanilla Rules ได้โดยไม่ Error
