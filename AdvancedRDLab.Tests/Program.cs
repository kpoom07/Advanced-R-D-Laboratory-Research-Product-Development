using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Models;
using AdvancedRDLab.Services;
using Newtonsoft.Json;

namespace AdvancedRDLab.Utilities
{
    public static class ModLogger
    {
        public static bool ShowDebugLogs { get; set; }
        public static void Info(string m) { }
        public static void DebugLog(string m) { }
        public static void Warn(string m) { }
        public static void Error(string m, Exception? ex = null) { }
    }
}

namespace AdvancedRDLab.Tests
{
    internal sealed class MockEconomy : IGameEconomyAdapter
    {
        public float Money { get; set; } = 100000f;
        public List<(float Amount, string Key, int Day)> Charges { get; } = new();
        public bool IsAvailable => true;
        public float GetPlayerMoney() => Money;
        public bool TrySpendMoney(float amount, string transactionKey, int gameDay, bool showNotification = true)
        {
            if (Money < amount) return false;
            Money -= amount;
            Charges.Add((amount, transactionKey, gameDay));
            return true;
        }
        public bool TryAddMoney(float amount, string transactionKey, int gameDay, bool showNotification = true)
        {
            if (amount <= 0f) return true;
            Money += amount;
            Charges.Add((-amount, transactionKey, gameDay));
            return true;
        }
    }

    internal sealed class MockWorldAdapter : IGameBusinessAndStaffAdapter
    {
        public List<LabBusinessSnapshot> Labs { get; } = new();
        public List<NativeEmployeeSnapshot> Employees { get; } = new();
        public Dictionary<string, int> PhysicalShelfStock { get; } = new(StringComparer.OrdinalIgnoreCase);
        public bool IsDayOff { get; set; }
        public bool PlayerWorkingInLab { get; set; }
        public bool IsAvailable => true;
        public List<LabBusinessSnapshot> GetPlayerRDLabs() => Labs.ToList();
        public List<NativeEmployeeSnapshot> GetEmployeesAtAddress(string addressKey) =>
            Employees.Where(e => e.AssignedAddressKey == addressKey).ToList();
        public bool IsLabActivelyStaffedNow(string addressKey, int currentHour, bool requireShiftOrDesk = true)
        {
            if (PlayerWorkingInLab) return true;
            if (IsDayOff) return false;
            return Employees.Any(e => e.AssignedAddressKey == addressKey && !e.IsAbsent && (!requireShiftOrDesk || e.IsEligibleForActiveResearch));
        }
        public int GetPhysicalItemStock(string addressKey, string vanillaItemName)
        {
            return PhysicalShelfStock.TryGetValue($"{addressKey}|{vanillaItemName}", out int v) ? v : 0;
        }
        public int TryConsumePhysicalItemStock(string addressKey, string vanillaItemName, int maxAmountToConsume)
        {
            string key = $"{addressKey}|{vanillaItemName}";
            if (!PhysicalShelfStock.TryGetValue(key, out int cur) || cur <= 0) return 0;
            int take = Math.Min(cur, maxAmountToConsume);
            PhysicalShelfStock[key] = cur - take;
            return take;
        }
        public RulesCompatibilityInfo GetCompatibilityInfo() => new() { IsRLODetected = false, StatusSummaryKey = "ardl.compat.vanilla" };
    }

    internal sealed class MockNativeProductAdapter : IProductMarketAdapter
    {
        public HashSet<string> RegisteredIds { get; } = new();
        public Dictionary<string, float> Prices { get; } = new();
        public bool IsAvailable => true;
        public bool CanRegisterCustomProduct => true;

        public ProductRegistrationResult RegisterProduct(ProductDefinition product)
        {
            RegisteredIds.Add(product.ProductId);
            return new ProductRegistrationResult
            {
                Success = true,
                Mode = ProductIntegrationMode.NativeProduct,
                LaunchStatus = ProductLaunchStatus.LaunchedNative,
                GameProductReference = product.ProductId,
                FactoryRecipeId = $"ardl_recipe_{product.ProductId}",
                FactoryWorkstationType = "ElectronicsWorkstation",
                MessageKey = "ardl.msg.product_launched_native"
            };
        }

        public void ReRegisterAllProducts(IReadOnlyList<ProductDefinition> products)
        {
            foreach (var p in products) RegisteredIds.Add(p.ProductId);
        }

        public void UnregisterAll() => RegisteredIds.Clear();

        public ProductSalesSummary GetSalesSummary(string productId) => new() { ProductId = productId, CompatibleStoreCount = 1, TotalStock = 50, TotalUnitsSold = 12, TotalRevenue = 1068f, TotalWholesaleCost = 480f };

        public bool TrySetRetailPrice(string addressKey, string productId, float newPrice)
        {
            Prices[$"{addressKey}:{productId}"] = newPrice;
            return true;
        }
    }

    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static void Assert(bool cond, string name)
        {
            if (cond) { _passed++; Console.WriteLine($"[PASS] {name}"); }
            else { _failed++; Console.WriteLine($"[FAIL] {name}"); }
        }

        private static int Main()
        {
            var dataDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "AdvancedRDLab", "Data"));
            var localesDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "AdvancedRDLab", "Locales"));
            var config = RDConfigLoader.LoadFromDirectory(dataDir);

            // 1. Config & Locales
            Assert(config.Categories.Count == 8 && config.Furniture.Count == 5 && config.Equipment.Count == 8 && config.Materials.Count == 8, "Config loads 8 categories, 5 R&D furniture items, 8 equipment items & 8 research materials");
            var en = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(localesDir, "en.json")))!;
            var th = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(localesDir, "th.json")))!;
            Assert(en.ContainsKey("ardl:businesstype_rdlab") && th.ContainsKey("ardl:businesstype_rdlab"), "Custom BusinessType localized in EN & TH");
            Assert(en.Keys.Except(th.Keys).Count() == 0 && th.Keys.Except(en.Keys).Count() == 0, $"EN/TH locale parity ({en.Count} keys)");

            // 2. Native Business Sync & Native Employee Sync (no fake hiring / no duplicate payroll)
            var save = new RDLabSaveData { SaveSeed = "spec-v2-seed", LastProcessedGameDay = 1 };
            var econ = new MockEconomy { Money = 1000000f };
            var world = new MockWorldAdapter();
            var productAdapter = new MockNativeProductAdapter();
            var labMgr = new RDLabManager(config, econ, world);
            var projMgr = new ResearchProjectManager(config, econ, productAdapter, labMgr);
            var scheduler = new ResearchScheduler(config, econ, labMgr, projMgr);

            world.Labs.Add(new LabBusinessSnapshot { AddressKey = "101|Broadway", BusinessName = "Apex R&D Lab", Neighborhood = "Midtown", WorkstationCount = 2, DetectedStorageCapacity = 100 });
            labMgr.SyncWithNativeWorld(save, 1);
            Assert(save.Laboratories.Count == 1 && save.Laboratories[0].Status == LabStatus.SetupRequired, "Native R&D Lab business auto-synced in SetupRequired state (no hidden setup fee)");
            Assert(econ.Charges.Count == 0, "Opening native R&D Lab does not charge duplicate setup fee in Mod");

            var lab = save.Laboratories[0];
            Assert(labMgr.GetCategoryMaterialStock(lab, "electronics") == 0 && !labMgr.HasRequiredMaterials(lab, "electronics", 10), "Detects 0 physical shelf stock before boxes are delivered to lab");

            // Stock real vanilla Integrated Circuits + Capacitors on physical shelves inside the lab
            world.PhysicalShelfStock["101|Broadway|ba:itemname_integratedcircuits"] = 40;
            world.PhysicalShelfStock["101|Broadway|ba:itemname_capacitors"] = 20;
            Assert(labMgr.GetCategoryMaterialStock(lab, "electronics") == 60 && labMgr.HasRequiredMaterials(lab, "electronics", 50), "Reads combined physical shelf stock of primary + alternative vanilla ingredients");
            Assert(labMgr.BuyEquipment(save, lab, "basic_workbench", 1).Success, "Buy Basic Workbench succeeds");
            Assert(lab.Status == LabStatus.Understaffed, "Lab without native employees is Understaffed");

            // Employee without shift/workstation should NOT make lab Operational
            world.Employees.Add(new NativeEmployeeSnapshot { EmployeeId = "emp_01", FullName = "Dr. Sara Kim", AssignedAddressKey = "101|Broadway", HourlyWage = 32f, AssignedWeeklyHours = 0, HasWorkstation = false, IsAbsent = false, PrimarySkillValue = 75f });
            labMgr.SyncWithNativeWorld(save, 1);
            Assert(save.Researchers.Count == 1 && !save.Researchers[0].IsEligibleForResearch && lab.Status == LabStatus.Understaffed, "Employee without shift/workstation is not active for research");

            // Assign shift & workstation -> Operational!
            world.Employees[0].AssignedWeeklyHours = 40;
            world.Employees[0].HasWorkstation = true;
            labMgr.SyncWithNativeWorld(save, 1);
            Assert(save.Researchers[0].IsEligibleForResearch && lab.Status == LabStatus.Operational, "Scheduled native employee makes lab Operational");

            // Change research specialization metadata
            Assert(labMgr.SetResearcherRole(save, "emp_01", ResearcherRole.ProductEngineer).Success && save.Researchers[0].Role == ResearcherRole.ProductEngineer, "SetResearcherRole updates metadata without duplicating employee");

            // 3. Project Pipeline + Phase 2 Native Product Registration
            var concept = new ProductConceptData
            {
                ProductName = "Nova Audio X1",
                CategoryId = "electronics",
                ProductTier = 1,
                TargetSegment = CustomerSegment.Mainstream,
                EstimatedSellingPrice = 89f,
                TargetProductionCost = 40f
            };
            var pRes = projMgr.CreateProject(save, lab, concept, 160000f, 1);
            Assert(pRes.Success && save.Projects.Count == 1, "Create project in native R&D Lab succeeds");
            var proj = save.Projects[0];

            // Verify scheduler only charges facility upkeep (never duplicate salary) and deduplicates same-day ticks
            int chargesBefore = econ.Charges.Count;
            var tick2 = scheduler.ProcessNewDay(save, 2);
            int chargesAfter = econ.Charges.Count;
            var tick2Dup = scheduler.ProcessNewDay(save, 2);
            Assert(tick2.Processed && !tick2Dup.Processed && (chargesAfter - chargesBefore) == 1 && econ.Charges.Last().Key == "ardl_lab_upkeep", "Scheduler charges only upkeep once per day (no duplicate salary)");
            Assert(proj.ProgressRP > 0f, $"Active native employee generates RP ({proj.ProgressRP:F1})");

            // Absent employee produces 0 RP
            world.Employees[0].IsAbsent = true;
            float rpBeforeAbsent = proj.ProgressRP;
            scheduler.ProcessNewDay(save, 3);
            Assert(Math.Abs(proj.ProgressRP - rpBeforeAbsent) < 0.01f, "Absent employee generates 0 RP");
            world.Employees[0].IsAbsent = false;

            // Test day-off pause vs player working override on a timed machine process
            var testProcRes = projMgr.QueuePrototypeProcess(save, lab, proj, PrototypeQualityMode.Standard, 3, 9);
            if (testProcRes.Success)
            {
                var proc = projMgr.GetActiveMachineProcess(save, proj.ProjectId)!;
                world.IsDayOff = true;
                world.PlayerWorkingInLab = false;
                projMgr.ProcessHourlyMachineTicks(save, 3, 10, failureRateMultiplier: 0f);
                Assert(proc.ElapsedHours == 0, "Machine process pauses on day off when nobody is working");

                world.PlayerWorkingInLab = true;
                projMgr.ProcessHourlyMachineTicks(save, 3, 11, failureRateMultiplier: 0f);
                Assert(proc.ElapsedHours == 1, "Machine process advances when player works in lab on day off");

                world.IsDayOff = false;
                world.PlayerWorkingInLab = false;
            }

            // Advance days + hourly machine ticks (with autonomous staff pipeline & timed machines!)
            for (int d = 4; d <= 20; d++)
            {
                scheduler.ProcessNewDay(save, d, prototypeFailureRate: 0f);
                for (int h = 0; h < 24; h++)
                {
                    projMgr.ProcessHourlyMachineTicks(save, d, h, failureRateMultiplier: 0f);
                }
                foreach (var dec in save.PendingDecisions.Where(x => !x.Resolved).ToList())
                {
                    if (dec.EventType != DecisionEventType.LaunchApproval)
                        projMgr.ResolveDecision(save, dec.EventId, dec.Choices[0].ChoiceId, d);
                }
            }

            Assert(proj.ProgressRP >= proj.RequiredRP && proj.Prototypes.Any(p => p.Succeeded) && proj.Testing.HasTested && labMgr.GetCategoryMaterialStock(lab, "electronics") < 60, "Timed machine processes & autonomous staff completed Prototype & Testing and consumed real vanilla shelf stock");
            var launchDec = save.PendingDecisions.FirstOrDefault(d => !d.Resolved && d.EventType == DecisionEventType.LaunchApproval);
            Assert(launchDec != null, "Autonomous pipeline creates CEO LaunchApproval decision when ready");
            var launchRes = projMgr.ResolveDecision(save, launchDec!.EventId, launchDec.Choices[0].ChoiceId, 20);
            Assert(launchRes.Success && save.Products.Count == 1, "CEO approving LaunchApproval event launches product");
            var prod = save.Products[0];
            Assert(prod.LaunchStatus == ProductLaunchStatus.LaunchedNative && prod.IntegrationMode == ProductIntegrationMode.NativeProduct && productAdapter.RegisteredIds.Contains(prod.ProductId) && !string.IsNullOrEmpty(prod.FactoryRecipeId) && prod.FactoryWorkstationType == "ElectronicsWorkstation", "Phase 2 registers product as LaunchedNative with Factory Recipe");
            Assert(productAdapter.TrySetRetailPrice("202|5thAve", prod.ProductId, 95f), "TrySetRetailPrice updates store retail price");

            // 4. Auto-detected physical Desk & Computer satisfy equipment requirement without duplicate purchase
            var lab2Snap = new LabBusinessSnapshot
            {
                AddressKey = "205|ParkAve",
                BusinessName = "Physical Lab",
                Neighborhood = "Midtown",
                WorkstationCount = 1,
                DetectedPhysicalEquipmentIds = new List<string> { "basic_workbench", "research_computer" }
            };
            world.Labs.Add(lab2Snap);
            labMgr.SyncWithNativeWorld(save, 17);
            var physLab = save.Laboratories.First(l => l.PropertyReference == "205|ParkAve");
            Assert(physLab.HasPhysicalEquipment("basic_workbench") && physLab.HasPhysicalEquipment("research_computer") && physLab.Status == LabStatus.Understaffed, "Physical desk & computer auto-detected as basic_workbench & research_computer");
            Assert(!labMgr.BuyEquipment(save, physLab, "basic_workbench", 17).Success, "Cannot duplicate-buy equipment already detected in room");

            // 5. Market Research requires MarketAnalyst for high confidence & accurate preference
            var mrService = new MarketResearchService(config);
            var noAnalystStaff = new List<ResearcherData>
            {
                new ResearcherData { ResearcherId = "r_eng", FullName = "Eng", Role = ResearcherRole.ProductEngineer, Skills = new ResearcherSkills { Engineering = 80, MarketAnalysis = 40 } }
            };
            var analystStaff = new List<ResearcherData>
            {
                new ResearcherData { ResearcherId = "r_ma", FullName = "Analyst", Role = ResearcherRole.MarketAnalyst, Skills = new ResearcherSkills { MarketAnalysis = 85 } }
            };
            var roughReport = mrService.RunMarketResearch(save, "electronics", CustomerSegment.Mainstream, 18, noAnalystStaff, 1200f);
            var accurateReport = mrService.RunMarketResearch(save, "electronics", CustomerSegment.Mainstream, 18, analystStaff, 1200f);
            Assert(!roughReport.UsedMarketAnalyst && roughReport.Confidence <= 35 && roughReport.ConsumerPreference == "?", "Market research without MarketAnalyst yields low-confidence rough estimate");
            Assert(accurateReport.UsedMarketAnalyst && accurateReport.Confidence >= 75 && accurateReport.ConsumerPreference != "?", "Market research with MarketAnalyst yields high-confidence accurate report");

            // 6. Phase 3: Lab Tier Upgrade, Product Versioning V2, and Simulated Competitor AI
            econ.Money += 250000f;
            var upgRes = labMgr.UpgradeLabTier(save, lab, 19);
            Assert(upgRes.Success && lab.Tier == 2, "Phase 3 Lab Tier Upgrade advances lab to Tier 2");

            var v2Res = projMgr.CreateVersionUpgradeProject(save, lab, prod, 19);
            Assert(v2Res.Success && v2Res.Payload is ResearchProjectData v2Proj && v2Proj.TargetVersion == 2 && v2Proj.ParentProductId == prod.ProductId, "Phase 3 Product Versioning creates V2 project linked to V1");

            var compAI = new CompetitorAIService(config);
            compAI.EnsureCompetitorsInitialized(save, 19);
            Assert(save.Competitors.Count == 6, "Phase 3 Competitor AI initializes 6 distinct rival archetypes");
            for (int cd = 20; cd <= 40; cd++)
                compAI.ProcessDailyCompetitors(save, cd, enabled: true, speedMultiplier: 1.5f);
            Assert(save.CompetitorProducts.Count > 0 && save.CompetitorNews.Count > 0, $"Phase 3 Competitor AI autonomously researches & launches rival products ({save.CompetitorProducts.Count} products, {save.CompetitorNews.Count} news)");

            // 7. Phase 4: Save Serialization & Schema v2 -> v3 Round-trip integrity
            string v2LegacyJson = "{\"schemaVersion\":2,\"saveSeed\":\"legacy-seed\",\"lastProcessedGameDay\":12,\"laboratories\":[{\"labId\":\"lab_1\",\"displayName\":\"Legacy Lab\"}]}";
            var migrated = JsonConvert.DeserializeObject<RDLabSaveData>(v2LegacyJson);
            Assert(migrated != null && migrated.Competitors != null && migrated.CompetitorNews != null && migrated.Laboratories.Count == 1, "Phase 4 Save v2 JSON loads cleanly into v3 model with initialized Competitor lists");

            string roundTripJson = JsonConvert.SerializeObject(save);
            var reloaded = JsonConvert.DeserializeObject<RDLabSaveData>(roundTripJson);
            Assert(reloaded != null && reloaded.Products.Count == save.Products.Count && reloaded.Competitors.Count == 6 && reloaded.CompetitorProducts.Count == save.CompetitorProducts.Count, "Phase 4 Save Serialize/Deserialize round-trip preserves full v3 state");

            // 8. Closing business marks Lab as NotOwned without deleting launched products
            world.Labs.Clear();
            labMgr.SyncWithNativeWorld(save, 41);
            Assert(lab.Status == LabStatus.NotOwned && save.Products.Count == 1, "Closing R&D Lab marks NotOwned while preserving launched products");

            // 9. University / Academy System (RLO-style Enrollment, Scheduled Days/Hours, Campus & Home PC)
            var uni = new UniversityService(config, econ);
            Assert(uni.GetAllCourses().Count == 5, "University curriculum loads all 5 progressive researcher courses");

            // Cannot enroll in tier-2 course before prerequisite
            var prereqFail = uni.EnrollPlayerInCourse(save, "rd_materials_proto", CourseStudyMode.OnCampus, 42);
            Assert(!prereqFail.Success && prereqFail.MessageKey == "ardl.uni.err.prereq_required", "University enforces course prerequisites on enrollment");

            // Campus 15% discount vs Online tuition
            var foundations = config.GetUniversityCourse("rd_foundations")!;
            float onlineCost = uni.CalculateEnrollmentTuition(foundations, CourseStudyMode.Online);
            float campusCost = uni.CalculateEnrollmentTuition(foundations, CourseStudyMode.OnCampus);
            Assert(campusCost < onlineCost && Math.Abs(campusCost - onlineCost * 0.85f) < 0.05f, "On-Campus enrollment grants 15% tuition discount over Online mode");

            // Enroll in Foundations (On-Campus: Mon/Wed/Fri 09:00-11:00)
            var enrollCeo = uni.EnrollPlayerInCourse(save, "rd_foundations", CourseStudyMode.OnCampus, 43);
            Assert(enrollCeo.Success, "CEO enrolls in Foundations of R&D Management (On-Campus)");

            // Schedule & Location enforcement: Day 43 = Monday (dow=1)
            var wrongHour = uni.AttendScheduledClass(save, "rd_foundations", 43, dayOfWeek: 1, currentHour: 14, atUniversity: true, nearHomeComputer: false, availableEnergy: 100f, out _, out _, out _);
            Assert(!wrongHour.Success && wrongHour.MessageKey == "ardl.uni.err.not_class_time", "Blocks attendance outside scheduled class hours");

            var wrongLoc = uni.AttendScheduledClass(save, "rd_foundations", 43, dayOfWeek: 1, currentHour: 9, atUniversity: false, nearHomeComputer: true, availableEnergy: 100f, out _, out _, out _);
            Assert(!wrongLoc.Success && wrongLoc.MessageKey == "ardl.uni.err.must_be_at_university", "On-Campus class requires being inside the University building");

            // Attend Session 1 on Monday (Day 43) at 09:00 at University
            var att1 = uni.AttendScheduledClass(save, "rd_foundations", 43, dayOfWeek: 1, currentHour: 9, atUniversity: true, nearHomeComputer: false, availableEnergy: 100f, out int m1, out _, out bool g1);
            Assert(att1.Success && m1 == 120 && !g1, "CEO attends scheduled On-Campus Session 1 (Mon 09:00)");

            // Cannot attend twice on the same day
            var dupToday = uni.AttendScheduledClass(save, "rd_foundations", 43, dayOfWeek: 1, currentHour: 10, atUniversity: true, nearHomeComputer: false, availableEnergy: 100f, out _, out _, out _);
            Assert(!dupToday.Success && dupToday.MessageKey == "ardl.uni.err.already_attended_today", "Prevents attending the same course twice on the same day");

            // Switch to Online mode (Mon/Wed/Fri 19:00-21:00 at Home Computer)
            var sw = uni.SwitchStudyMode(save, "rd_foundations", CourseStudyMode.Online);
            Assert(sw.Success, "CEO switches enrolled course to Online (Home Computer) mode");

            var noPc = uni.AttendScheduledClass(save, "rd_foundations", 45, dayOfWeek: 3, currentHour: 19, atUniversity: true, nearHomeComputer: false, availableEnergy: 100f, out _, out _, out _);
            Assert(!noPc.Success && noPc.MessageKey == "ardl.uni.err.must_be_at_home_computer", "Online class requires being near Home Computer");

            // Attend Session 2 (Wed 19:00) & Session 3 (Fri 19:00) at Home Computer -> Unlocks ExamToSit!
            var att2 = uni.AttendScheduledClass(save, "rd_foundations", 45, dayOfWeek: 3, currentHour: 19, atUniversity: false, nearHomeComputer: true, availableEnergy: 100f, out _, out _, out bool r2);
            var att3 = uni.AttendScheduledClass(save, "rd_foundations", 47, dayOfWeek: 5, currentHour: 19, atUniversity: false, nearHomeComputer: true, availableEnergy: 100f, out _, out _, out bool r3);
            var fProg = uni.GetProgressReadOnly(save, "rd_foundations");
            Assert(att2.Success && !r2 && att3.Success && r3 && fProg.Stage == CourseStage.ExamToSit && fProg.HomeworkAssigned == 3, "Finishing all 3 classes assigns 3 Homeworks and unlocks ExamToSit stage");

            // Homework must be done at Home Computer
            var hwAway = uni.DoHomework(save, "rd_foundations", nearHomeComputer: false, availableEnergy: 100f, out _, out _);
            Assert(!hwAway.Success && hwAway.MessageKey == "ardl.uni.err.homework_must_be_home", "Homework requires being near Home Computer");

            // Complete all 3 Homework assignments at Home Computer
            for (int hw = 0; hw < 3; hw++)
            {
                var hwRes = uni.DoHomework(save, "rd_foundations", nearHomeComputer: true, availableEnergy: 100f, out int hwMin, out _);
                Assert(hwRes.Success && hwMin == 60, $"Completed Homework #{hw + 1} at Home Computer (1h)");
            }
            Assert(fProg.HomeworkDone == 3 && fProg.PendingHomework == 0, "All 3 Homework assignments completed (+20 exam bonus ready)");

            // Exam rules: must be Weekday 09:00-17:00 AND inside University (even for Online students!)
            var examWeekend = uni.ValidateCanSitExam(save, "rd_foundations", 48, dayOfWeek: 6, currentHour: 10, atUniversity: true, availableEnergy: 100f);
            Assert(!examWeekend.Success && examWeekend.MessageKey == "ardl.uni.err.exam_hours", "Exam is blocked on weekends");
            var examAtHome = uni.ValidateCanSitExam(save, "rd_foundations", 50, dayOfWeek: 1, currentHour: 10, atUniversity: false, availableEnergy: 100f);
            Assert(!examAtHome.Success && examAtHome.MessageKey == "ardl.uni.err.exam_must_be_university", "Final Exam must be sat in person at the University");

            // Failing exam (0/5 correct + 20 hw + 10 attend = 30/100 < 40) -> RetakeToSit
            var wrongAnswers = new[] { 0, 0, 1, 0, 0 }; // all wrong for rd_foundations (correct: 1,2,0,2,1)
            var failExam = uni.SubmitFinalExam(save, "rd_foundations", wrongAnswers, 50, dayOfWeek: 1, currentHour: 10, atUniversity: true, availableEnergy: 100f, out int failScore, out var failGrade, out int failCorrect, out _, out _);
            Assert(!failExam.Success && failScore == 30 && failGrade == CourseGrade.Fail && failCorrect == 0 && fProg.Stage == CourseStage.RetakeToSit, "Scoring < 40 fails exam and enters RetakeToSit stage");

            // Cannot retake same day
            var sameDayRetake = uni.ValidateCanSitExam(save, "rd_foundations", 50, dayOfWeek: 1, currentHour: 14, atUniversity: true, availableEnergy: 100f);
            Assert(!sameDayRetake.Success && sameDayRetake.MessageKey == "ardl.uni.err.exam_wait_tomorrow", "Prevents retaking failed exam on the same day");

            // Retake next weekday (Day 51, Tue 10:00) with all 5 correct -> 70 + 20 + 10 = 100/100 First-Class Honours!
            var perfectAnswers = new[] { 1, 2, 0, 2, 1 };
            var passExam = uni.SubmitFinalExam(save, "rd_foundations", perfectAnswers, 51, dayOfWeek: 2, currentHour: 10, atUniversity: true, availableEnergy: 100f, out int passScore, out var passGrade, out int passCorrect, out _, out _);
            Assert(passExam.Success && passScore == 100 && passGrade == CourseGrade.First && passCorrect == 5 && fProg.Completed, "Retake with perfect answers awards 100/100 First-Class Honours");

            var buffsAfter1 = uni.GetActiveBuffs(save);
            Assert(buffsAfter1.CompletedCourseCount == 1 && buffsAfter1.HonoursCount == 1 && Math.Abs(buffsAfter1.ResearchSpeedBonus - 0.12f) < 0.001f, "First-Class Honours amplifies Foundations +10% RP buff by +20% to +12%");

            // Staff University Training & Graduation
            var trainStaff = new ResearcherData
            {
                ResearcherId = "emp_uni_1",
                FullName = "Dr. Somchai",
                Role = ResearcherRole.MaterialEngineer,
                Skills = new ResearcherSkills { Materials = 50, Research = 40 },
                HasWorkstation = true
            };
            save.Researchers.Add(trainStaff);
            var enrollRes = uni.EnrollStaffInCourse(save, trainStaff.ResearcherId, "rd_materials_proto", 42);
            Assert(enrollRes.Success && trainStaff.IsInUniversityTraining && !trainStaff.IsEligibleForResearch, "Enrolled staff is temporarily excused from lab work while at university");

            // Advance to completion day (42 + 3 = 45)
            var gradsEarly = uni.ProcessDailyGraduations(save, 44);
            Assert(gradsEarly.Count == 0 && trainStaff.IsInUniversityTraining, "Staff does not graduate before duration finishes");
            var gradsDone = uni.ProcessDailyGraduations(save, 45);
            Assert(gradsDone.Count == 1 && !trainStaff.IsInUniversityTraining && trainStaff.Skills.Materials == 66 && trainStaff.Skills.Research == 48, "Staff graduates on time with permanent primary (+12 +4 preferred role) and research (+8) skill gains");

            // 10. Competitor B2B Wholesale Orders & Product Licensing (Royalties)
            var b2b = new B2BContractService(config, econ);
            int totalGeneratedB2B = 0;
            for (int bd = 52; bd <= 65; bd++)
            {
                var bSum = b2b.ProcessDailyB2B(save, bd, enabled: true);
                totalGeneratedB2B += bSum.NewOffersCount;
            }
            Assert(totalGeneratedB2B > 0 && save.B2BOffers.Count > 0, $"Competitor B2B generates wholesale/licensing offers ({save.B2BOffers.Count} total)");

            // Test Wholesale Order acceptance
            var wholesaleOffer = new CompetitorB2BOffer
            {
                OfferId = "b2b_test_ws",
                OfferType = B2BOfferType.WholesaleOrder,
                Status = B2BOfferStatus.Pending,
                CompetitorId = "rival_valuespark",
                CompetitorName = "ValueSpark Corp",
                ProductId = prod.ProductId,
                ProductName = prod.ProductName,
                ProductTier = prod.ProductTier,
                ProductQuality = prod.Quality,
                GameDayCreated = 65,
                ExpiresAtGameDay = 70,
                Quantity = 500,
                UnitPrice = 70f,
                GrossRevenue = 35000f,
                FulfillmentCost = 13000f,
                NetProfit = 22000f
            };
            save.B2BOffers.Insert(0, wholesaleOffer);
            float moneyBeforeWs = econ.Money;
            var wsRes = b2b.AcceptOffer(save, wholesaleOffer.OfferId, 65);
            Assert(wsRes.Success && wholesaleOffer.Status == B2BOfferStatus.Completed && Math.Abs(econ.Money - (moneyBeforeWs + 22000f)) < 0.01f, "Accepting B2B Wholesale Order credits net profit and completes order");

            // Test Product License upfront fee + daily royalties + completion
            var licOffer = new CompetitorB2BOffer
            {
                OfferId = "lic_test_1",
                OfferType = B2BOfferType.ProductLicense,
                Status = B2BOfferStatus.Pending,
                CompetitorId = "rival_aurelia",
                CompetitorName = "Aurelia Atelier",
                ProductId = prod.ProductId,
                ProductName = prod.ProductName,
                ProductTier = prod.ProductTier,
                ProductQuality = prod.Quality,
                GameDayCreated = 65,
                ExpiresAtGameDay = 70,
                UpfrontFee = 80000f,
                DailyRoyalty = 6500f,
                DurationDays = 3,
                DaysRemaining = 3
            };
            save.B2BOffers.Insert(0, licOffer);
            float moneyBeforeLic = econ.Money;
            var licRes = b2b.AcceptOffer(save, licOffer.OfferId, 65);
            Assert(licRes.Success && licOffer.Status == B2BOfferStatus.Accepted && Math.Abs(econ.Money - (moneyBeforeLic + 80000f)) < 0.01f, "Accepting Product License credits upfront fee and activates royalty stream");

            float royaltySum = 0f;
            for (int rd = 66; rd <= 68; rd++)
                royaltySum += b2b.ProcessDailyB2B(save, rd, enabled: true).RoyaltiesPaidTotal;
            Assert(Math.Abs(royaltySum - 19500f) < 0.01f && licOffer.Status == B2BOfferStatus.Completed && licOffer.DaysRemaining == 0, "Active Product License pays daily royalties and completes after duration");

            // Save v5 round-trip preserves University & B2B progress
            string v5Json = JsonConvert.SerializeObject(save);
            var v5Reloaded = JsonConvert.DeserializeObject<RDLabSaveData>(v5Json);
            Assert(v5Reloaded != null && v5Reloaded.PlayerCourses.Count == 1 && v5Reloaded.PlayerCourses[0].Completed && v5Reloaded.StaffTrainings.Count == 1 && v5Reloaded.B2BOffers.Count == save.B2BOffers.Count, "Save v5 round-trip preserves PlayerCourses, StaffTrainings, and B2BOffers");

            Console.WriteLine($"\nSummary: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }
    }
}
