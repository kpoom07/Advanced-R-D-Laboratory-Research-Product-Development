#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;

namespace AdvancedRDLab.Services
{
    public sealed class HiringDailySummary
    {
        public int NewApplicantsCount { get; set; }
        public int DeliveredSearchesCount { get; set; }
        public int OfferResponsesCount { get; set; }
        public int StartedEmployeesCount { get; set; }
    }

    public readonly struct SearchQuoteInfo
    {
        public readonly float TotalFee;
        public readonly float FeePerHire;
        public readonly float UpfrontRetainer;
        public readonly float RemainderOnStart;
        public readonly int ExpectedCandidates;
        public readonly int MinDays;
        public readonly int MaxDays;

        public SearchQuoteInfo(float totalFee, float feePerHire, float upfrontRetainer, float remainderOnStart, int expectedCandidates, int minDays, int maxDays)
        {
            TotalFee = totalFee;
            FeePerHire = feePerHire;
            UpfrontRetainer = upfrontRetainer;
            RemainderOnStart = remainderOnStart;
            ExpectedCandidates = expectedCandidates;
            MinDays = minDays;
            MaxDays = maxDays;
        }
    }

    /// <summary>
    /// RealLifeOverhaul-style Recruitment & Headhunter service for R&D Laboratories:
    /// supports Job Board Ads, Headhunter / Team Searches (1-4 headcount, upfront retainer, delivery in 2-4 days, Rush),
    /// Applicant screening (Shortlist, Interview revealing true skill/ask/fit, Offer, Counter-offer negotiation),
    /// and hiring accepted candidates directly as real Big Ambitions EmployeeInstances.
    /// </summary>
    public sealed class RDHiringService
    {
        public const int MaxOpenAds = 6;
        public static readonly int[] AdDurations = { 7, 14, 21 };
        public static readonly int[] PayBandPercentages = { 90, 100, 110, 120, 135 };
        public static readonly int[] OfferBandPercentages = { 90, 95, 100, 105, 110, 120 };

        private static readonly string[] FirstNamesMale =
        {
            "Liam", "Noah", "Ethan", "Lucas", "Mason", "Owen", "Daniel", "Nathan", "Caleb", "Ryan",
            "Adrian", "Julian", "Victor", "Marcus", "Evan", "Isaac", "Gabriel", "Leo", "Samuel", "David"
        };

        private static readonly string[] FirstNamesFemale =
        {
            "Emma", "Olivia", "Sophia", "Ava", "Mia", "Clara", "Hannah", "Grace", "Chloe", "Nora",
            "Elena", "Maya", "Zoe", "Audrey", "Naomi", "Rachel", "Lydia", "Iris", "Evelyn", "Sarah"
        };

        private static readonly string[] LastNames =
        {
            "Chen", "Patel", "Carter", "Brooks", "Kim", "Bennett", "Nguyen", "Foster", "Reed", "Hayes",
            "Ross", "Morgan", "Vance", "Lin", "Keller", "Walsh", "Sato", "Bauer", "Grant", "Diaz",
            "Park", "Mercer", "Collins", "Sinclair", "Alvarez", "Hughes", "West", "Stone", "Price", "Cole"
        };

        private readonly IGameEconomyAdapter _economy;
        private readonly IRDHiringNativeAdapter? _nativeHiring;

        public RDHiringService(IGameEconomyAdapter economy, IRDHiringNativeAdapter? nativeHiring = null)
        {
            _economy = economy;
            _nativeHiring = nativeHiring;
        }

        public static float GetGoingHourlyWage(ResearcherRole role, RDHiringLevel level)
        {
            float baseWage = role switch
            {
                ResearcherRole.ResearchDirector => 48f,
                ResearcherRole.ProductEngineer => 38f,
                ResearcherRole.MaterialEngineer => 36f,
                ResearcherRole.ProductDesigner => 34f,
                ResearcherRole.MarketAnalyst => 34f,
                ResearcherRole.QualityTester => 30f,
                _ => 32f
            };

            float levelMult = level switch
            {
                RDHiringLevel.Junior => 0.80f,
                RDHiringLevel.Mid => 1.00f,
                RDHiringLevel.Senior => 1.32f,
                RDHiringLevel.Lead => 1.65f,
                _ => 1.00f
            };

            return (float)Math.Round(baseWage * levelMult, 0);
        }

        public static (int MinSkill, int MaxSkill) GetSkillRange(RDHiringLevel level)
        {
            return level switch
            {
                RDHiringLevel.Junior => (28, 52),
                RDHiringLevel.Mid => (48, 72),
                RDHiringLevel.Senior => (68, 88),
                RDHiringLevel.Lead => (82, 98),
                _ => (45, 70)
            };
        }

        public static float CalculateAdCost(int durationDays, bool boosted)
        {
            float baseCost = durationDays switch
            {
                <= 7 => 450f,
                <= 14 => 800f,
                _ => 1100f
            };
            return boosted ? (float)Math.Round(baseCost * 1.6f, 0) : baseCost;
        }

        public static SearchQuoteInfo CalculateSearchQuote(ResearcherRole role, RDHiringLevel level, int headcount)
        {
            headcount = Math.Max(1, Math.Min(4, headcount));
            float hourly = GetGoingHourlyWage(role, level);
            // Annualized salary (40h * 52w = 2080h) * 8%..15% fee rate depending on seniority
            float feeRate = level switch
            {
                RDHiringLevel.Junior => 0.08f,
                RDHiringLevel.Mid => 0.10f,
                RDHiringLevel.Senior => 0.13f,
                RDHiringLevel.Lead => 0.16f,
                _ => 0.10f
            };
            float feePerHire = (float)Math.Round(hourly * 2080f * feeRate / 10f, 0) * 10f;
            float totalFee = feePerHire * headcount;
            float upfront = (float)Math.Round(totalFee / 3f, 0);
            float remainder = Math.Max(0f, totalFee - upfront);
            int expectedCandidates = Math.Min(8, headcount * 2);
            return new SearchQuoteInfo(totalFee, feePerHire, upfront, remainder, expectedCandidates, 2, 4);
        }

        public static float CalculateRushFee(RDJobAdData ad, int currentDay)
        {
            int daysSaved = Math.Max(0, ad.DeliveryDay - (currentDay + 1));
            if (daysSaved <= 0)
                return 0f;
            return (float)Math.Round(ad.TotalFee * 0.12f * daysSaved, 0);
        }

        public ActionResult PostJobAd(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearcherRole role,
            RDHiringLevel level,
            int payBandPct,
            int minSkill,
            int durationDays,
            bool boosted,
            int currentDay)
        {
            save.JobAds ??= new List<RDJobAdData>();
            int openCount = save.JobAds.Count(a => !a.IsSearch && a.IsOpenOnDay(currentDay));
            if (openCount >= MaxOpenAds)
                return ActionResult.Fail($"Maximum {MaxOpenAds} open job ads reached.");

            float cost = CalculateAdCost(durationDays, boosted);
            if (_economy.GetPlayerMoney() < cost || !_economy.TrySpendMoney(cost, "ardl_hiring_ad", currentDay, showNotification: false))
                return ActionResult.Fail($"Insufficient funds (need ${cost:N0}).");

            float going = GetGoingHourlyWage(role, level);
            float maxWage = (float)Math.Round(going * (payBandPct / 100f), 1);
            float minWage = (float)Math.Round(maxWage * 0.85f, 1);

            var ad = new RDJobAdData
            {
                AdId = IdGenerator.NextId(save, "ad"),
                LabId = lab.LabId,
                LabAddressKey = lab.PropertyReference,
                LabName = lab.DisplayName,
                Role = role,
                Level = level,
                MinHourlyWage = minWage,
                MaxHourlyWage = maxWage,
                MinSkill = minSkill,
                FromDay = currentDay,
                ToDay = currentDay + durationDays,
                Boosted = boosted,
                IsSearch = false,
                Headcount = 1
            };

            save.JobAds.Insert(0, ad);
            RDLabManager.RecordFinance(save, FinanceTransactionType.EquipmentPurchase, cost, currentDay, lab.LabId, $"Job Ad: {role}");
            return ActionResult.Ok($"Posted {level} {role} job ad (${cost:N0}).");
        }

        public ActionResult CloseJobAd(RDLabSaveData save, string adId)
        {
            var ad = save.JobAds?.FirstOrDefault(a => a.AdId == adId);
            if (ad == null)
                return ActionResult.Fail("Job ad not found.");

            ad.IsClosed = true;
            return ActionResult.Ok("Closed job ad.");
        }

        public ActionResult StartHeadhunterSearch(
            RDLabSaveData save,
            LaboratoryData lab,
            ResearcherRole role,
            RDHiringLevel level,
            int headcount,
            int currentDay)
        {
            save.JobAds ??= new List<RDJobAdData>();
            headcount = Math.Max(1, Math.Min(4, headcount));
            var quote = CalculateSearchQuote(role, level, headcount);

            if (_economy.GetPlayerMoney() < quote.UpfrontRetainer ||
                !_economy.TrySpendMoney(quote.UpfrontRetainer, "ardl_hiring_search", currentDay, showNotification: false))
            {
                return ActionResult.Fail($"Insufficient funds for retainer (need ${quote.UpfrontRetainer:N0}).");
            }

            var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, "search_brief", currentDay.ToString(), save.NextSequence.ToString());
            int deliveryDays = rng.Next(quote.MinDays, quote.MaxDays + 1);
            float going = GetGoingHourlyWage(role, level);

            var search = new RDJobAdData
            {
                AdId = IdGenerator.NextId(save, "srch"),
                LabId = lab.LabId,
                LabAddressKey = lab.PropertyReference,
                LabName = lab.DisplayName,
                Role = role,
                Level = level,
                MinHourlyWage = (float)Math.Round(going * 0.90f, 1),
                MaxHourlyWage = (float)Math.Round(going * 1.25f, 1),
                FromDay = currentDay,
                ToDay = currentDay + deliveryDays + 14,
                IsSearch = true,
                Headcount = headcount,
                TotalFee = quote.TotalFee,
                FeePaid = quote.UpfrontRetainer,
                DeliveryDay = currentDay + deliveryDays,
                Delivered = false
            };

            save.JobAds.Insert(0, search);
            RDLabManager.RecordFinance(save, FinanceTransactionType.EquipmentPurchase, quote.UpfrontRetainer, currentDay, lab.LabId, $"Headhunter: {role} x{headcount}");
            return ActionResult.Ok($"Commissioned headhunter for {headcount}× {level} {role}. Candidates arrive Day {search.DeliveryDay}.");
        }

        public ActionResult RushHeadhunterSearch(RDLabSaveData save, string adId, int currentDay)
        {
            var ad = save.JobAds?.FirstOrDefault(a => a.AdId == adId && a.IsSearch && !a.Delivered);
            if (ad == null)
                return ActionResult.Fail("Active search not found.");

            float rushFee = CalculateRushFee(ad, currentDay);
            if (rushFee <= 0f)
                return ActionResult.Fail("Search is already delivering tomorrow.");

            if (_economy.GetPlayerMoney() < rushFee || !_economy.TrySpendMoney(rushFee, "ardl_hiring_rush", currentDay, showNotification: false))
                return ActionResult.Fail($"Insufficient funds for rush fee (need ${rushFee:N0}).");

            ad.DeliveryDay = currentDay + 1;
            ad.FeePaid += rushFee;
            ad.TotalFee += rushFee;
            return ActionResult.Ok($"Rushed search! Candidates will arrive Day {ad.DeliveryDay}.");
        }

        public ActionResult ShortlistApplicant(RDLabSaveData save, string applicantId)
        {
            var app = save.Applicants?.FirstOrDefault(a => a.ApplicantId == applicantId);
            if (app == null || !app.IsLive)
                return ActionResult.Fail("Applicant not available.");

            if (app.Stage == RDApplyStage.New)
                app.Stage = RDApplyStage.Shortlisted;

            app.Interest = Math.Min(100, app.Interest + 5);
            return ActionResult.Ok($"Shortlisted {app.FullName}.");
        }

        public ActionResult InterviewApplicant(RDLabSaveData save, string applicantId)
        {
            var app = save.Applicants?.FirstOrDefault(a => a.ApplicantId == applicantId);
            if (app == null || !app.IsLive || app.Stage >= RDApplyStage.Offered)
                return ActionResult.Fail("Applicant cannot be interviewed at this stage.");

            app.RevealedSkill = true;
            app.RevealedAsk = true;
            app.RevealedFit = true;
            app.Stage = RDApplyStage.Interviewed;
            app.Interest = Math.Min(100, app.Interest + 10);
            return ActionResult.Ok($"Interviewed {app.FullName}: True Skill {app.TrueSkill}%, Ask ${app.AskHourlyWage:N1}/hr, Fit {app.FitScore}%.");
        }

        public ActionResult MakeOffer(RDLabSaveData save, string applicantId, float offerHourlyWage, int currentDay)
        {
            var app = save.Applicants?.FirstOrDefault(a => a.ApplicantId == applicantId);
            if (app == null || !app.IsLive || app.Stage >= RDApplyStage.Accepted)
                return ActionResult.Fail("Applicant cannot receive an offer.");

            app.OfferHourlyWage = (float)Math.Round(Math.Max(12f, offerHourlyWage), 1);
            app.OfferDay = currentDay;
            app.RevealedAsk = true;
            app.Stage = RDApplyStage.Offered;

            // Evaluate immediately if offer clearly meets or exceeds their ask so hiring feels responsive!
            if (app.OfferHourlyWage >= app.AskHourlyWage * 0.98f)
            {
                return FinalizeAcceptedApplicant(save, app, app.OfferHourlyWage, currentDay);
            }

            return ActionResult.Ok($"Sent offer of ${app.OfferHourlyWage:N1}/hr to {app.FullName}. They will respond tomorrow.");
        }

        public ActionResult AcceptCounterOffer(RDLabSaveData save, string applicantId, int currentDay)
        {
            var app = save.Applicants?.FirstOrDefault(a => a.ApplicantId == applicantId);
            if (app == null || app.Stage != RDApplyStage.Countered)
                return ActionResult.Fail("No counter-offer to accept.");

            return FinalizeAcceptedApplicant(save, app, app.CounterHourlyWage, currentDay);
        }

        public ActionResult RejectApplicant(RDLabSaveData save, string applicantId)
        {
            var app = save.Applicants?.FirstOrDefault(a => a.ApplicantId == applicantId);
            if (app == null)
                return ActionResult.Fail("Applicant not found.");

            app.Stage = RDApplyStage.Rejected;
            return ActionResult.Ok($"Rejected {app.FullName}.");
        }

        public HiringDailySummary ProcessDailyHiring(RDLabSaveData save, int currentDay)
        {
            var summary = new HiringDailySummary();
            save.JobAds ??= new List<RDJobAdData>();
            save.Applicants ??= new List<RDApplicantData>();

            // 1. Deliver Headhunter Searches due today & generate daily applicants for open Job Ads
            foreach (var ad in save.JobAds)
            {
                if (ad.IsClosed)
                    continue;

                if (ad.IsSearch)
                {
                    if (!ad.Delivered && currentDay >= ad.DeliveryDay)
                    {
                        ad.Delivered = true;
                        int count = Math.Min(8, Math.Max(2, ad.Headcount * 2));
                        for (int i = 0; i < count; i++)
                        {
                            var cand = GenerateApplicant(save, ad, currentDay, isSearch: true, salt: i);
                            save.Applicants.Insert(0, cand);
                            ad.ApplicantsReceived++;
                            summary.NewApplicantsCount++;
                        }
                        summary.DeliveredSearchesCount++;
                    }
                    continue;
                }

                if (!ad.IsOpenOnDay(currentDay))
                    continue;

                var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, "ad_daily", ad.AdId, currentDay.ToString());
                float going = GetGoingHourlyWage(ad.Role, ad.Level);
                float payRatio = going > 0f ? ad.MaxHourlyWage / going : 1f;
                double chance = 0.50 + (ad.Boosted ? 0.30 : 0.0) + (payRatio - 1.0) * 0.45;
                int maxToday = ad.Boosted ? 2 : 1;

                for (int i = 0; i < maxToday; i++)
                {
                    if (ad.ApplicantsReceived >= (ad.Boosted ? 14 : 8))
                        break;

                    if (rng.NextDouble() < Math.Max(0.15, Math.Min(0.95, chance)))
                    {
                        var cand = GenerateApplicant(save, ad, currentDay, isSearch: false, salt: i);
                        save.Applicants.Insert(0, cand);
                        ad.ApplicantsReceived++;
                        summary.NewApplicantsCount++;
                    }
                }
            }

            // 2. Process pending Offers & Accepted start dates
            foreach (var app in save.Applicants)
            {
                if (app.Stage == RDApplyStage.Offered && currentDay > app.OfferDay)
                {
                    var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, "offer_resp", app.ApplicantId, currentDay.ToString());
                    float ratio = app.AskHourlyWage > 0f ? app.OfferHourlyWage / app.AskHourlyWage : 1f;
                    if (ratio >= 0.94f || (ratio >= 0.88f && rng.NextDouble() < 0.55))
                    {
                        FinalizeAcceptedApplicant(save, app, app.OfferHourlyWage, currentDay);
                        summary.OfferResponsesCount++;
                        if (app.Stage == RDApplyStage.Started)
                            summary.StartedEmployeesCount++;
                    }
                    else if (ratio >= 0.80f)
                    {
                        app.Stage = RDApplyStage.Countered;
                        app.CounterHourlyWage = (float)Math.Round((app.OfferHourlyWage + app.AskHourlyWage) * 0.52f, 1);
                        summary.OfferResponsesCount++;
                    }
                    else
                    {
                        app.Stage = RDApplyStage.Declined;
                        summary.OfferResponsesCount++;
                    }
                }
                else if (app.Stage == RDApplyStage.Accepted && currentDay >= app.StartDay)
                {
                    var res = TryStartApplicantInGame(save, app, currentDay);
                    if (res.Success)
                        summary.StartedEmployeesCount++;
                }
            }

            // Keep applicant list tidy (max 80 entries, removing oldest dead entries)
            if (save.Applicants.Count > 80)
            {
                for (int i = save.Applicants.Count - 1; i >= 0 && save.Applicants.Count > 80; i--)
                {
                    if (!save.Applicants[i].IsLive)
                        save.Applicants.RemoveAt(i);
                }
            }

            return summary;
        }

        private ActionResult FinalizeAcceptedApplicant(RDLabSaveData save, RDApplicantData app, float agreedWage, int currentDay)
        {
            app.OfferHourlyWage = agreedWage;
            app.Stage = RDApplyStage.Accepted;
            app.StartDay = currentDay;

            // Charge remaining headhunter completion fee share if from Search Firm
            var ad = save.JobAds?.FirstOrDefault(a => a.AdId == app.AdId);
            if (ad != null && ad.IsSearch)
            {
                float remainingTotal = Math.Max(0f, ad.TotalFee - ad.FeePaid);
                int remainingSlots = Math.Max(1, ad.Headcount - ad.HiredCount);
                float completionShare = (float)Math.Round(remainingTotal / remainingSlots, 0);
                if (completionShare > 0f)
                {
                    if (_economy.GetPlayerMoney() >= completionShare &&
                        _economy.TrySpendMoney(completionShare, "ardl_hiring_completion", currentDay, showNotification: false))
                    {
                        ad.FeePaid += completionShare;
                        RDLabManager.RecordFinance(save, FinanceTransactionType.EquipmentPurchase, completionShare, currentDay, ad.LabId, $"Placement Fee: {app.FullName}");
                    }
                }
            }

            var startRes = TryStartApplicantInGame(save, app, currentDay);
            if (startRes.Success)
                return ActionResult.Ok($"{app.FullName} accepted ${agreedWage:N1}/hr and joined your R&D Lab!");

            return ActionResult.Ok($"{app.FullName} accepted ${agreedWage:N1}/hr (starting Day {app.StartDay}).");
        }

        private ActionResult TryStartApplicantInGame(RDLabSaveData save, RDApplicantData app, int currentDay)
        {
            string nativeId = string.Empty;
            if (_nativeHiring != null && _nativeHiring.IsAvailable)
            {
                if (!_nativeHiring.TryHireApplicantAsNativeEmployee(app, app.OfferHourlyWage, out nativeId, out string err))
                    return ActionResult.Fail(err);
            }
            else
            {
                // Unit test / headless fallback
                nativeId = IdGenerator.NextId(save, "natemp");
            }

            app.HiredNativeEmployeeId = nativeId;
            app.Stage = RDApplyStage.Started;

            var ad = save.JobAds?.FirstOrDefault(a => a.AdId == app.AdId);
            if (ad != null)
            {
                ad.HiredCount++;
                if (ad.HiredCount >= Math.Max(1, ad.Headcount))
                    ad.IsClosed = true;
            }

            // Ensure ResearcherData record exists with the exact chosen Role & TrueSkill (ResearcherId == native EmployeeInstance.id)
            var existing = save.Researchers.FirstOrDefault(r => string.Equals(r.ResearcherId, nativeId, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                var rData = new ResearcherData
                {
                    ResearcherId = nativeId,
                    FullName = app.FullName,
                    AssignedLabId = app.LabId,
                    Role = app.Role,
                    HourlyWage = app.OfferHourlyWage,
                    AssignedWeeklyHours = 40,
                    HasWorkstation = true,
                    HiredAtGameDay = currentDay,
                    Skills = BuildSkillSet(app.Role, app.TrueSkill)
                };
                save.Researchers.Add(rData);
            }
            else
            {
                existing.Role = app.Role;
                existing.AssignedLabId = app.LabId;
                existing.HourlyWage = app.OfferHourlyWage;
            }

            return ActionResult.Ok($"Started {app.FullName}.");
        }

        private static RDApplicantData GenerateApplicant(RDLabSaveData save, RDJobAdData ad, int currentDay, bool isSearch, int salt)
        {
            var rng = IdGenerator.CreateDeterministicRandom(save.SaveSeed, "cand", ad.AdId, currentDay.ToString(), salt.ToString(), save.NextSequence.ToString());
            bool female = rng.NextDouble() < 0.5;
            string first = female ? FirstNamesFemale[rng.Next(FirstNamesFemale.Length)] : FirstNamesMale[rng.Next(FirstNamesMale.Length)];
            string last = LastNames[rng.Next(LastNames.Length)];

            var (minSk, maxSk) = GetSkillRange(ad.Level);
            if (ad.MinSkill > minSk)
                minSk = Math.Min(maxSk - 2, ad.MinSkill);

            // Search firm candidates skew toward the upper half of the skill band
            int trueSkill = isSearch
                ? rng.Next(minSk + (maxSk - minSk) / 3, maxSk + 1)
                : rng.Next(minSk, maxSk + 1);

            int claimDelta = isSearch ? rng.Next(0, 4) : rng.Next(0, 11);
            int claimedSkill = Math.Min(100, trueSkill + claimDelta);

            float going = GetGoingHourlyWage(ad.Role, ad.Level);
            float skillFactor = 0.90f + ((trueSkill - minSk) / (float)Math.Max(1, maxSk - minSk)) * 0.22f;
            float askWage = (float)Math.Round(going * skillFactor * (isSearch ? 1.04f : 1.0f), 1);

            int ageBase = ad.Level switch
            {
                RDHiringLevel.Junior => 22,
                RDHiringLevel.Mid => 27,
                RDHiringLevel.Senior => 33,
                RDHiringLevel.Lead => 38,
                _ => 26
            };

            return new RDApplicantData
            {
                ApplicantId = IdGenerator.NextId(save, "app"),
                AdId = ad.AdId,
                LabId = ad.LabId,
                LabAddressKey = ad.LabAddressKey,
                FullName = $"{first} {last}",
                IsFemale = female,
                Age = ageBase + rng.Next(0, 12),
                Role = ad.Role,
                Level = ad.Level,
                TrueSkill = trueSkill,
                ClaimedSkill = claimedSkill,
                AskHourlyWage = askWage,
                Interest = isSearch ? rng.Next(70, 92) : rng.Next(55, 85),
                FitScore = isSearch ? rng.Next(72, 98) : rng.Next(55, 95),
                AppliedDay = currentDay,
                Stage = RDApplyStage.New,
                RevealedSkill = isSearch, // Headhunter pre-vets candidates!
                RevealedAsk = isSearch,
                RevealedFit = isSearch,
                FromSearch = isSearch
            };
        }

        private static ResearcherSkills BuildSkillSet(ResearcherRole role, int primarySkill)
        {
            int sec = Math.Max(20, (int)Math.Round(primarySkill * 0.65f));
            var s = new ResearcherSkills
            {
                Research = Math.Max(30, primarySkill - 5),
                Engineering = sec,
                Design = sec,
                Materials = sec,
                Testing = sec,
                MarketAnalysis = sec
            };

            switch (role)
            {
                case ResearcherRole.ResearchDirector:
                    s.Research = primarySkill;
                    break;
                case ResearcherRole.ProductEngineer:
                    s.Engineering = primarySkill;
                    break;
                case ResearcherRole.ProductDesigner:
                    s.Design = primarySkill;
                    break;
                case ResearcherRole.MaterialEngineer:
                    s.Materials = primarySkill;
                    break;
                case ResearcherRole.QualityTester:
                    s.Testing = primarySkill;
                    break;
                case ResearcherRole.MarketAnalyst:
                    s.MarketAnalysis = primarySkill;
                    break;
            }
            return s;
        }
    }
}
