#nullable enable
using System;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    public enum RDHiringLevel
    {
        Junior = 0,
        Mid = 1,
        Senior = 2,
        Lead = 3
    }

    public enum RDApplyStage
    {
        New = 0,
        Shortlisted = 1,
        Interviewed = 2,
        Offered = 3,
        Countered = 4,
        Accepted = 5,
        Started = 6,
        Declined = 7,
        Rejected = 8,
        Withdrawn = 9
    }

    /// <summary>
    /// Represents either a Job Board posting (IsSearch == false) or a Headhunter / Search Firm brief
    /// (IsSearch == true, supporting 1-4 team headcount) modeled after RealLifeOverhaul's Open Roles system.
    /// </summary>
    [Serializable]
    public sealed class RDJobAdData
    {
        [JsonProperty("adId")] public string AdId { get; set; } = string.Empty;
        [JsonProperty("labId")] public string LabId { get; set; } = string.Empty;
        [JsonProperty("labAddressKey")] public string LabAddressKey { get; set; } = string.Empty;
        [JsonProperty("labName")] public string LabName { get; set; } = string.Empty;
        [JsonProperty("role")] public ResearcherRole Role { get; set; }
        [JsonProperty("level")] public RDHiringLevel Level { get; set; }
        [JsonProperty("minHourlyWage")] public float MinHourlyWage { get; set; }
        [JsonProperty("maxHourlyWage")] public float MaxHourlyWage { get; set; }
        [JsonProperty("minSkill")] public int MinSkill { get; set; }
        [JsonProperty("fromDay")] public int FromDay { get; set; }
        [JsonProperty("toDay")] public int ToDay { get; set; }
        [JsonProperty("boosted")] public bool Boosted { get; set; }
        [JsonProperty("applicantsReceived")] public int ApplicantsReceived { get; set; }
        [JsonProperty("isClosed")] public bool IsClosed { get; set; }

        // Headhunter / Search Firm fields
        [JsonProperty("isSearch")] public bool IsSearch { get; set; }
        [JsonProperty("headcount")] public int Headcount { get; set; } = 1;
        [JsonProperty("totalFee")] public float TotalFee { get; set; }
        [JsonProperty("feePaid")] public float FeePaid { get; set; }
        [JsonProperty("deliveryDay")] public int DeliveryDay { get; set; }
        [JsonProperty("delivered")] public bool Delivered { get; set; }
        [JsonProperty("hiredCount")] public int HiredCount { get; set; }

        public bool IsOpenOnDay(int day) => !IsClosed && day >= FromDay && day < ToDay && HiredCount < Math.Max(1, Headcount);
    }

    /// <summary>
    /// An applicant to an R&D Job Ad or a candidate delivered by a Headhunter Search.
    /// </summary>
    [Serializable]
    public sealed class RDApplicantData
    {
        [JsonProperty("applicantId")] public string ApplicantId { get; set; } = string.Empty;
        [JsonProperty("adId")] public string AdId { get; set; } = string.Empty;
        [JsonProperty("labId")] public string LabId { get; set; } = string.Empty;
        [JsonProperty("labAddressKey")] public string LabAddressKey { get; set; } = string.Empty;
        [JsonProperty("fullName")] public string FullName { get; set; } = string.Empty;
        [JsonProperty("isFemale")] public bool IsFemale { get; set; }
        [JsonProperty("age")] public int Age { get; set; } = 28;
        [JsonProperty("role")] public ResearcherRole Role { get; set; }
        [JsonProperty("level")] public RDHiringLevel Level { get; set; }
        [JsonProperty("trueSkill")] public int TrueSkill { get; set; } = 50;
        [JsonProperty("claimedSkill")] public int ClaimedSkill { get; set; } = 55;
        [JsonProperty("askHourlyWage")] public float AskHourlyWage { get; set; } = 35f;
        [JsonProperty("interest")] public int Interest { get; set; } = 65;
        [JsonProperty("fitScore")] public int FitScore { get; set; } = 75;
        [JsonProperty("appliedDay")] public int AppliedDay { get; set; }
        [JsonProperty("stage")] public RDApplyStage Stage { get; set; } = RDApplyStage.New;
        [JsonProperty("revealedSkill")] public bool RevealedSkill { get; set; }
        [JsonProperty("revealedAsk")] public bool RevealedAsk { get; set; }
        [JsonProperty("revealedFit")] public bool RevealedFit { get; set; }
        [JsonProperty("offerHourlyWage")] public float OfferHourlyWage { get; set; }
        [JsonProperty("counterHourlyWage")] public float CounterHourlyWage { get; set; }
        [JsonProperty("offerDay")] public int OfferDay { get; set; }
        [JsonProperty("startDay")] public int StartDay { get; set; }
        [JsonProperty("fromSearch")] public bool FromSearch { get; set; }
        [JsonProperty("hiredNativeEmployeeId")] public string HiredNativeEmployeeId { get; set; } = string.Empty;

        public bool IsLive => Stage <= RDApplyStage.Accepted;
    }
}
