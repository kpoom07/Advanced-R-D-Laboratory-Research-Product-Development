#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    public enum CourseStudyMode
    {
        OnCampus = 0,
        Online = 1
    }

    public enum CourseStage
    {
        NotEnrolled = 0,
        Studying = 1,
        ExamToSit = 2,
        RetakeToSit = 3,
        Passed = 4,
        Withdrawn = 5
    }

    public enum CourseGrade
    {
        None = 0,
        Fail = 1,
        Third = 2,
        LowerSecond = 3,
        UpperSecond = 4,
        First = 5
    }

    public sealed class ExamQuestion
    {
        public string QuestionKey { get; set; } = string.Empty;
        public string[] OptionKeys { get; set; } = Array.Empty<string>();
        public int CorrectIndex { get; set; }
    }

    /// <summary>
    /// Configuration for a scheduled Researcher University Course (RealLifeOverhaul-style):
    /// Enroll (On-Campus or Online) -> Attend scheduled classes -> Do Homework at Home ->
    /// Sit Final Exam at University (Mon-Fri 09:00-17:00) -> Graduate with Honours Grade!
    /// </summary>
    [Serializable]
    public sealed class UniversityCourseConfig
    {
        [JsonProperty("courseId")] public string CourseId { get; set; } = string.Empty;
        [JsonProperty("order")] public int Order { get; set; } = 1;
        [JsonProperty("nameKey")] public string NameKey { get; set; } = string.Empty;
        [JsonProperty("descKey")] public string DescKey { get; set; } = string.Empty;
        [JsonProperty("buffSummaryKey")] public string BuffSummaryKey { get; set; } = string.Empty;
        [JsonProperty("requiredCourseIds")] public List<string> RequiredCourseIds { get; set; } = new();

        // Weekly class timetable (1=Mon, 2=Tue, 3=Wed, 4=Thu, 5=Fri, 6=Sat, 7=Sun)
        [JsonProperty("scheduleDays")] public List<int> ScheduleDays { get; set; } = new() { 1, 3, 5 };
        [JsonProperty("campusStartHour")] public int CampusStartHour { get; set; } = 9;
        [JsonProperty("campusEndHour")] public int CampusEndHour { get; set; } = 11;
        [JsonProperty("onlineStartHour")] public int OnlineStartHour { get; set; } = 19;
        [JsonProperty("onlineEndHour")] public int OnlineEndHour { get; set; } = 21;
        [JsonProperty("sessionDurationMinutes")] public int SessionDurationMinutes { get; set; } = 120;
        [JsonProperty("requiredSessions")] public int RequiredSessions { get; set; } = 3;

        // Player CEO tuition & energy
        [JsonProperty("requiredMinutes")] public int RequiredMinutes { get; set; } = 360;
        [JsonProperty("enrollmentTuition")] public float EnrollmentTuition { get; set; } = 1500f;
        [JsonProperty("tuitionPerHour")] public float TuitionPerHour { get; set; } = 250f;
        [JsonProperty("energyCostPerHour")] public float EnergyCostPerHour { get; set; } = 8f;

        // Permanent Player CEO graduation buffs
        [JsonProperty("researchSpeedBonus")] public float ResearchSpeedBonus { get; set; }
        [JsonProperty("researchCostReduction")] public float ResearchCostReduction { get; set; }
        [JsonProperty("failureRateReduction")] public float FailureRateReduction { get; set; }
        [JsonProperty("qualityBonus")] public float QualityBonus { get; set; }
        [JsonProperty("machineTimeReduction")] public float MachineTimeReduction { get; set; }
        [JsonProperty("marketConfidenceBonus")] public float MarketConfidenceBonus { get; set; }

        // Research Staff university training parameters
        [JsonProperty("staffTuition")] public float StaffTuition { get; set; } = 2400f;
        [JsonProperty("staffDurationDays")] public int StaffDurationDays { get; set; } = 2;
        [JsonProperty("staffPrimarySkillGain")] public int StaffPrimarySkillGain { get; set; } = 10;
        [JsonProperty("staffResearchSkillGain")] public int StaffResearchSkillGain { get; set; } = 6;
        [JsonProperty("preferredRole")] public string PreferredRole { get; set; } = string.Empty;

        public int GetStartHour(CourseStudyMode mode) => mode == CourseStudyMode.Online ? OnlineStartHour : CampusStartHour;
        public int GetEndHour(CourseStudyMode mode) => mode == CourseStudyMode.Online ? OnlineEndHour : CampusEndHour;
    }

    /// <summary>
    /// Per-save Player CEO enrollment, class attendance, homework, and exam record for a University Course.
    /// </summary>
    [Serializable]
    public sealed class PlayerCourseProgress
    {
        [JsonProperty("courseId")] public string CourseId { get; set; } = string.Empty;
        [JsonProperty("stage")] public CourseStage Stage { get; set; } = CourseStage.NotEnrolled;
        [JsonProperty("enrolled")] public bool Enrolled { get; set; }
        [JsonProperty("studyMode")] public CourseStudyMode StudyMode { get; set; } = CourseStudyMode.OnCampus;
        [JsonProperty("enrolledAtGameDay")] public int EnrolledAtGameDay { get; set; }
        [JsonProperty("sessionsAttended")] public int SessionsAttended { get; set; }
        [JsonProperty("lastAttendedGameDay")] public int LastAttendedGameDay { get; set; }
        [JsonProperty("homeworkAssigned")] public int HomeworkAssigned { get; set; }
        [JsonProperty("homeworkDone")] public int HomeworkDone { get; set; }
        [JsonProperty("examScore")] public int ExamScore { get; set; }
        [JsonProperty("grade")] public CourseGrade Grade { get; set; } = CourseGrade.None;
        [JsonProperty("retakeCount")] public int RetakeCount { get; set; }
        [JsonProperty("lastExamGameDay")] public int LastExamGameDay { get; set; }
        [JsonProperty("minutesStudied")] public int MinutesStudied { get; set; }
        [JsonProperty("completed")] public bool Completed { get; set; }
        [JsonProperty("completedAtGameDay")] public int CompletedAtGameDay { get; set; }

        [JsonIgnore]
        public int PendingHomework => Math.Max(0, HomeworkAssigned - HomeworkDone);
    }

    /// <summary>
    /// Per-save enrollment record for sending a Research Staff member to University Training.
    /// </summary>
    [Serializable]
    public sealed class StaffTrainingEnrollment
    {
        [JsonProperty("enrollmentId")] public string EnrollmentId { get; set; } = string.Empty;
        [JsonProperty("researcherId")] public string ResearcherId { get; set; } = string.Empty;
        [JsonProperty("researcherName")] public string ResearcherName { get; set; } = string.Empty;
        [JsonProperty("courseId")] public string CourseId { get; set; } = string.Empty;
        [JsonProperty("enrolledAtGameDay")] public int EnrolledAtGameDay { get; set; }
        [JsonProperty("completeAtGameDay")] public int CompleteAtGameDay { get; set; }
        [JsonProperty("tuitionPaid")] public float TuitionPaid { get; set; }
        [JsonProperty("completed")] public bool Completed { get; set; }
    }

    /// <summary>
    /// Aggregated permanent research bonuses granted by the Player CEO's passed University Courses
    /// (including Honours multipliers for Upper Second 2:1 and First-Class Honours).
    /// </summary>
    public sealed class UniversityBuffSummary
    {
        public float ResearchSpeedBonus { get; set; }
        public float ResearchCostReduction { get; set; }
        public float FailureRateReduction { get; set; }
        public float QualityBonus { get; set; }
        public float MachineTimeReduction { get; set; }
        public float MarketConfidenceBonus { get; set; }
        public int CompletedCourseCount { get; set; }
        public int HonoursCount { get; set; }
        public int TotalCourseCount { get; set; }
        public bool HasPhD { get; set; }
    }
}
