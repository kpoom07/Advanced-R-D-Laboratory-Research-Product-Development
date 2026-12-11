#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;

namespace AdvancedRDLab.Services
{
    /// <summary>
    /// Manages the RealLifeOverhaul-style Researcher University / Academy system:
    /// 1. Progressive 5-course Player CEO curriculum:
    ///    - Enroll in On-Campus (University building, -15% fee) or Online (Home Computer) mode.
    ///    - Attend scheduled classes on fixed Days of Week and Hours (each class assigns 1 Homework).
    ///    - Do Homework at Home Computer (adds up to +20 marks to your Final Exam!).
    ///    - Sit the 5-question Final Exam in person at the University (Mon-Fri 09:00-17:00).
    ///    - Earn a Mark (0-100) and RLO Honours Grade (Fail / Third / Lower Second / Upper Second Honours / First-Class Honours).
    ///    - If failed, pay a 25% Retake Fee and resit on a later weekday.
    /// 2. Research Staff University Training enrollments (2-4 days) for permanent skill gains.
    /// </summary>
    public sealed class UniversityService
    {
        public const float CampusTuitionDiscount = 0.15f;
        public const float RetakeFeeRatio = 0.25f;
        public const int HomeworkDurationMinutes = 60;
        public const float HomeworkEnergyCost = 6f;
        public const int ExamDurationMinutes = 120;
        public const float ExamEnergyCost = 15f;
        public const int ExamOpenHour = 9;
        public const int ExamCloseHour = 17;
        public const string PhDCourseId = "rd_phd_leadership";

        public delegate bool ExternalCourseLookup(string courseId, out bool passed, out CourseGrade grade);
        public static ExternalCourseLookup? ExternalCourseProvider { get; set; }

        private readonly RDConfigDatabase _config;
        private readonly IGameEconomyAdapter _economy;

        public UniversityService(RDConfigDatabase config, IGameEconomyAdapter economy)
        {
            _config = config;
            _economy = economy;
        }

        public IReadOnlyList<UniversityCourseConfig> GetAllCourses()
        {
            return _config.UniversityCourses.OrderBy(c => c.Order).ToList();
        }

        public static int GetDayOfWeekNumber(int gameDay)
        {
            if (gameDay <= 0) return 1;
            return ((gameDay - 1) % 7) + 1;
        }

        public static bool IsExamWindowOpen(int dayOfWeek, int currentHour)
        {
            // Exact RLO rule: weekdays (Mon-Fri, 1..5) between 09:00 and 17:00
            return dayOfWeek >= 1 && dayOfWeek <= 5 && currentHour >= ExamOpenHour && currentHour < ExamCloseHour;
        }

        public static CourseGrade GradeFromScore(int score)
        {
            if (score < 40) return CourseGrade.Fail;
            if (score < 50) return CourseGrade.Third;
            if (score < 60) return CourseGrade.LowerSecond;
            if (score < 70) return CourseGrade.UpperSecond;
            return CourseGrade.First;
        }

        public static float GetHonoursMultiplier(CourseGrade grade) => grade switch
        {
            CourseGrade.UpperSecond => 1.10f,
            CourseGrade.First => 1.20f,
            _ => 1.00f
        };

        public static bool IsHonoursGrade(CourseGrade grade)
            => grade == CourseGrade.UpperSecond || grade == CourseGrade.First;

        public PlayerCourseProgress GetOrCreateProgress(RDLabSaveData save, string courseId)
        {
            save.PlayerCourses ??= new List<PlayerCourseProgress>();
            var existing = save.PlayerCourses.FirstOrDefault(p =>
                string.Equals(p.CourseId, courseId, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                NormalizeLegacyStage(existing);
                return existing;
            }

            var created = new PlayerCourseProgress
            {
                CourseId = courseId,
                Stage = CourseStage.NotEnrolled,
                Enrolled = false,
                StudyMode = CourseStudyMode.OnCampus
            };
            save.PlayerCourses.Add(created);
            return created;
        }

        public PlayerCourseProgress GetProgressReadOnly(RDLabSaveData save, string courseId)
        {
            var existing = save.PlayerCourses?.FirstOrDefault(p =>
                string.Equals(p.CourseId, courseId, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                NormalizeLegacyStage(existing);
                return existing;
            }
            return new PlayerCourseProgress { CourseId = courseId, Stage = CourseStage.NotEnrolled };
        }

        private static void NormalizeLegacyStage(PlayerCourseProgress p)
        {
            if (p.Completed && p.Stage != CourseStage.Passed)
            {
                p.Stage = CourseStage.Passed;
                if (p.Grade == CourseGrade.None)
                    p.Grade = CourseGrade.LowerSecond;
            }
            else if (p.Enrolled && p.Stage == CourseStage.NotEnrolled)
            {
                p.Stage = CourseStage.Studying;
            }
        }

        public bool IsCourseCompletedByPlayer(RDLabSaveData save, string courseId)
        {
            return save.PlayerCourses != null &&
                   save.PlayerCourses.Any(p =>
                       string.Equals(p.CourseId, courseId, StringComparison.OrdinalIgnoreCase) &&
                       (p.Completed || p.Stage == CourseStage.Passed));
        }

        public bool ArePrerequisitesMet(RDLabSaveData save, UniversityCourseConfig course)
        {
            if (course.RequiredCourseIds == null || course.RequiredCourseIds.Count == 0)
                return true;

            foreach (var reqId in course.RequiredCourseIds)
            {
                if (!IsCourseCompletedByPlayer(save, reqId))
                    return false;
            }
            return true;
        }

        public float CalculateEnrollmentTuition(UniversityCourseConfig course, CourseStudyMode mode)
        {
            float baseFee = course.EnrollmentTuition > 0f
                ? course.EnrollmentTuition
                : course.TuitionPerHour * Math.Max(1f, course.RequiredMinutes / 60f);
            float discount = mode == CourseStudyMode.OnCampus ? (1f - CampusTuitionDiscount) : 1f;
            return (float)Math.Round(baseFee * discount, 2);
        }

        public float CalculateRetakeFee(UniversityCourseConfig course)
        {
            float baseFee = course.EnrollmentTuition > 0f ? course.EnrollmentTuition : 1500f;
            return (float)Math.Round(baseFee * RetakeFeeRatio, 2);
        }

        public static bool IsClassInSessionNow(UniversityCourseConfig course, CourseStudyMode mode, int dayOfWeek, int currentHour)
        {
            if (course.ScheduleDays == null || !course.ScheduleDays.Contains(dayOfWeek))
                return false;

            int start = course.GetStartHour(mode);
            int end = course.GetEndHour(mode);
            return currentHour >= start && currentHour < end;
        }

        public List<(UniversityCourseConfig Course, PlayerCourseProgress Progress)> GetCoursesInSessionNow(
            RDLabSaveData save,
            int currentGameDay,
            int dayOfWeek,
            int currentHour)
        {
            var list = new List<(UniversityCourseConfig, PlayerCourseProgress)>();
            if (save.PlayerCourses == null)
                return list;

            foreach (var progress in save.PlayerCourses)
            {
                NormalizeLegacyStage(progress);
                if (progress.Stage != CourseStage.Studying || progress.LastAttendedGameDay >= currentGameDay)
                    continue;

                var course = _config.GetUniversityCourse(progress.CourseId);
                if (course == null)
                    continue;

                if (IsClassInSessionNow(course, progress.StudyMode, dayOfWeek, currentHour))
                    list.Add((course, progress));
            }

            return list;
        }

        public List<(UniversityCourseConfig Course, PlayerCourseProgress Progress)> GetCoursesReadyForExam(RDLabSaveData save)
        {
            var list = new List<(UniversityCourseConfig, PlayerCourseProgress)>();
            if (save.PlayerCourses == null)
                return list;

            foreach (var progress in save.PlayerCourses)
            {
                NormalizeLegacyStage(progress);
                if (progress.Stage != CourseStage.ExamToSit && progress.Stage != CourseStage.RetakeToSit)
                    continue;

                var course = _config.GetUniversityCourse(progress.CourseId);
                if (course != null)
                    list.Add((course, progress));
            }

            return list;
        }

        public List<(UniversityCourseConfig Course, PlayerCourseProgress Progress)> GetCoursesWithPendingHomework(RDLabSaveData save)
        {
            var list = new List<(UniversityCourseConfig, PlayerCourseProgress)>();
            if (save.PlayerCourses == null)
                return list;

            foreach (var progress in save.PlayerCourses)
            {
                NormalizeLegacyStage(progress);
                if (progress.Stage != CourseStage.Studying &&
                    progress.Stage != CourseStage.ExamToSit &&
                    progress.Stage != CourseStage.RetakeToSit)
                    continue;

                if (progress.PendingHomework <= 0)
                    continue;

                var course = _config.GetUniversityCourse(progress.CourseId);
                if (course != null)
                    list.Add((course, progress));
            }

            return list;
        }

        public List<(UniversityCourseConfig Course, PlayerCourseProgress Progress)> GetCoursesStartingAtHour(
            RDLabSaveData save,
            int currentGameDay,
            int dayOfWeek,
            int currentHour)
        {
            var list = new List<(UniversityCourseConfig, PlayerCourseProgress)>();
            if (save.PlayerCourses == null)
                return list;

            foreach (var progress in save.PlayerCourses)
            {
                NormalizeLegacyStage(progress);
                if (progress.Stage != CourseStage.Studying || progress.LastAttendedGameDay >= currentGameDay)
                    continue;

                var course = _config.GetUniversityCourse(progress.CourseId);
                if (course == null || course.ScheduleDays == null || !course.ScheduleDays.Contains(dayOfWeek))
                    continue;

                if (course.GetStartHour(progress.StudyMode) == currentHour)
                    list.Add((course, progress));
            }

            return list;
        }

        public static string FormatDaysList(UniversityCourseConfig course, Func<string, string>? localize = null)
        {
            if (course.ScheduleDays == null || course.ScheduleDays.Count == 0)
                return "-";

            string[] fallback = { "", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
            return string.Join(", ", course.ScheduleDays.OrderBy(d => d).Select(d =>
                localize != null
                    ? localize($"ardl.uni.day.{d}")
                    : (d >= 1 && d <= 7 ? fallback[d] : d.ToString())));
        }

        public static string FormatSchedule(UniversityCourseConfig course, CourseStudyMode mode, Func<string, string>? localize = null)
        {
            int start = course.GetStartHour(mode);
            int end = course.GetEndHour(mode);
            return $"{FormatDaysList(course, localize)} · {start:00}:00–{end:00}:00";
        }

        /// <summary>
        /// Enrolls the Player CEO in a scheduled University Course (On-Campus or Online).
        /// </summary>
        public ActionResult EnrollPlayerInCourse(
            RDLabSaveData save,
            string courseId,
            CourseStudyMode mode,
            int currentGameDay)
        {
            var course = _config.GetUniversityCourse(courseId);
            if (course == null)
                return ActionResult.Fail("ardl.uni.err.course_not_found");

            if (!ArePrerequisitesMet(save, course))
                return ActionResult.Fail("ardl.uni.err.prereq_required");

            var progress = GetOrCreateProgress(save, course.CourseId);
            if (progress.Completed || progress.Stage == CourseStage.Passed)
                return ActionResult.Fail("ardl.uni.err.already_completed");

            if (progress.Stage == CourseStage.Studying || progress.Stage == CourseStage.ExamToSit || progress.Stage == CourseStage.RetakeToSit)
                return ActionResult.Fail("ardl.uni.err.already_enrolled");

            float tuition = CalculateEnrollmentTuition(course, mode);
            if (!_economy.TrySpendMoney(tuition, "ardl_uni_enroll", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            progress.Stage = CourseStage.Studying;
            progress.Enrolled = true;
            progress.StudyMode = mode;
            progress.EnrolledAtGameDay = currentGameDay;
            progress.SessionsAttended = 0;
            progress.HomeworkAssigned = 0;
            progress.HomeworkDone = 0;
            progress.ExamScore = 0;
            progress.Grade = CourseGrade.None;
            progress.RetakeCount = 0;
            progress.LastAttendedGameDay = 0;
            progress.LastExamGameDay = 0;

            RDLabManager.RecordFinance(save, FinanceTransactionType.UniversityTuition, tuition, currentGameDay, course.CourseId, $"{course.CourseId} ({mode})");
            ModLogger.Info($"Player enrolled in '{course.CourseId}' ({mode}, tuition=${tuition:N0}) on Day {currentGameDay}.");
            return ActionResult.Ok("ardl.uni.msg.enrolled", progress);
        }

        /// <summary>
        /// Withdraws from an active course (RLO-style: tuition is not refunded).
        /// </summary>
        public ActionResult WithdrawFromCourse(RDLabSaveData save, string courseId)
        {
            var progress = save.PlayerCourses?.FirstOrDefault(p =>
                string.Equals(p.CourseId, courseId, StringComparison.OrdinalIgnoreCase));
            if (progress == null || progress.Completed || progress.Stage == CourseStage.NotEnrolled || progress.Stage == CourseStage.Withdrawn)
                return ActionResult.Fail("ardl.uni.err.not_enrolled");

            progress.Stage = CourseStage.Withdrawn;
            progress.Enrolled = false;
            ModLogger.Info($"Player withdrew from '{courseId}'.");
            return ActionResult.Ok("ardl.uni.msg.withdrawn", progress);
        }

        public ActionResult SwitchStudyMode(RDLabSaveData save, string courseId, CourseStudyMode newMode)
        {
            var progress = save.PlayerCourses?.FirstOrDefault(p =>
                string.Equals(p.CourseId, courseId, StringComparison.OrdinalIgnoreCase));
            if (progress == null || progress.Stage != CourseStage.Studying)
                return ActionResult.Fail("ardl.uni.err.not_enrolled");

            progress.StudyMode = newMode;
            ModLogger.Info($"Player switched '{courseId}' study mode to {newMode}.");
            return ActionResult.Ok("ardl.uni.msg.mode_switched", progress);
        }

        /// <summary>
        /// Attends a scheduled class session. Each session assigns 1 Homework.
        /// Once RequiredSessions are attended, transitions to ExamToSit (sit Final Exam at University).
        /// </summary>
        public ActionResult AttendScheduledClass(
            RDLabSaveData save,
            string courseId,
            int currentGameDay,
            int dayOfWeek,
            int currentHour,
            bool atUniversity,
            bool nearHomeComputer,
            float availableEnergy,
            out int minutesAttended,
            out float energyUsed,
            out bool readyForExam)
        {
            minutesAttended = 0;
            energyUsed = 0f;
            readyForExam = false;

            var course = _config.GetUniversityCourse(courseId);
            if (course == null)
                return ActionResult.Fail("ardl.uni.err.course_not_found");

            var progress = GetOrCreateProgress(save, course.CourseId);
            if (progress.Completed || progress.Stage == CourseStage.Passed)
                return ActionResult.Fail("ardl.uni.err.already_completed");

            if (progress.Stage == CourseStage.ExamToSit || progress.Stage == CourseStage.RetakeToSit)
                return ActionResult.Fail("ardl.uni.err.already_ready_exam");

            if (progress.Stage != CourseStage.Studying)
                return ActionResult.Fail("ardl.uni.err.not_enrolled");

            if (progress.LastAttendedGameDay >= currentGameDay)
                return ActionResult.Fail("ardl.uni.err.already_attended_today");

            if (!IsClassInSessionNow(course, progress.StudyMode, dayOfWeek, currentHour))
                return ActionResult.Fail("ardl.uni.err.not_class_time");

            if (progress.StudyMode == CourseStudyMode.OnCampus && !atUniversity)
                return ActionResult.Fail("ardl.uni.err.must_be_at_university");

            if (progress.StudyMode == CourseStudyMode.Online && !nearHomeComputer)
                return ActionResult.Fail("ardl.uni.err.must_be_at_home_computer");

            int durationMin = Math.Max(60, course.SessionDurationMinutes);
            float durationHours = durationMin / 60f;
            float neededEnergy = course.EnergyCostPerHour * durationHours;
            if (availableEnergy < neededEnergy)
                return ActionResult.Fail("ardl.uni.err.low_energy");

            int reqSessions = Math.Max(1, course.RequiredSessions);
            progress.SessionsAttended++;
            progress.HomeworkAssigned = Math.Min(reqSessions, progress.HomeworkAssigned + 1);
            progress.MinutesStudied += durationMin;
            progress.LastAttendedGameDay = currentGameDay;
            minutesAttended = durationMin;
            energyUsed = neededEnergy;

            if (progress.SessionsAttended >= reqSessions)
            {
                progress.SessionsAttended = reqSessions;
                progress.Stage = CourseStage.ExamToSit;
                readyForExam = true;
                ModLogger.Info($"Player completed all classes for '{course.CourseId}' -> Stage=ExamToSit!");
                return ActionResult.Ok("ardl.uni.msg.ready_for_exam", progress);
            }

            ModLogger.Info($"Player attended scheduled class '{course.CourseId}' ({progress.StudyMode}, {progress.SessionsAttended}/{reqSessions}, hw={progress.HomeworkDone}/{progress.HomeworkAssigned}).");
            return ActionResult.Ok("ardl.uni.msg.attended", progress);
        }

        /// <summary>
        /// Completes 1 pending Homework assignment at the player's Home Computer (1h, 6 energy).
        /// Homework contributes up to +20 marks on the Final Exam!
        /// </summary>
        public ActionResult DoHomework(
            RDLabSaveData save,
            string courseId,
            bool nearHomeComputer,
            float availableEnergy,
            out int minutesSpent,
            out float energyUsed)
        {
            minutesSpent = 0;
            energyUsed = 0f;

            var course = _config.GetUniversityCourse(courseId);
            if (course == null)
                return ActionResult.Fail("ardl.uni.err.course_not_found");

            var progress = GetOrCreateProgress(save, course.CourseId);
            if (progress.Stage != CourseStage.Studying &&
                progress.Stage != CourseStage.ExamToSit &&
                progress.Stage != CourseStage.RetakeToSit)
                return ActionResult.Fail("ardl.uni.err.not_enrolled");

            if (progress.PendingHomework <= 0)
                return ActionResult.Fail("ardl.uni.err.no_homework");

            if (!nearHomeComputer)
                return ActionResult.Fail("ardl.uni.err.homework_must_be_home");

            if (availableEnergy < HomeworkEnergyCost)
                return ActionResult.Fail("ardl.uni.err.low_energy");

            progress.HomeworkDone++;
            progress.MinutesStudied += HomeworkDurationMinutes;
            minutesSpent = HomeworkDurationMinutes;
            energyUsed = HomeworkEnergyCost;

            ModLogger.Info($"Player completed homework for '{course.CourseId}' ({progress.HomeworkDone}/{progress.HomeworkAssigned}).");
            return ActionResult.Ok("ardl.uni.msg.homework_done", progress);
        }

        /// <summary>
        /// Checks whether the player can sit the Final Exam right now (at University, Mon-Fri 09:00-17:00).
        /// </summary>
        public ActionResult ValidateCanSitExam(
            RDLabSaveData save,
            string courseId,
            int currentGameDay,
            int dayOfWeek,
            int currentHour,
            bool atUniversity,
            float availableEnergy)
        {
            var course = _config.GetUniversityCourse(courseId);
            if (course == null)
                return ActionResult.Fail("ardl.uni.err.course_not_found");

            var progress = GetOrCreateProgress(save, course.CourseId);
            if (progress.Completed || progress.Stage == CourseStage.Passed)
                return ActionResult.Fail("ardl.uni.err.already_completed");

            if (progress.Stage != CourseStage.ExamToSit && progress.Stage != CourseStage.RetakeToSit)
                return ActionResult.Fail("ardl.uni.err.exam_not_ready");

            if (progress.Stage == CourseStage.RetakeToSit && progress.LastExamGameDay >= currentGameDay)
                return ActionResult.Fail("ardl.uni.err.exam_wait_tomorrow");

            if (!IsExamWindowOpen(dayOfWeek, currentHour))
                return ActionResult.Fail("ardl.uni.err.exam_hours");

            if (!atUniversity)
                return ActionResult.Fail("ardl.uni.err.exam_must_be_university");

            if (availableEnergy < ExamEnergyCost)
                return ActionResult.Fail("ardl.uni.err.low_energy");

            if (progress.Stage == CourseStage.RetakeToSit)
            {
                float fee = CalculateRetakeFee(course);
                if (_economy.GetPlayerMoney() < fee)
                    return ActionResult.Fail("ardl.err.insufficient_funds");
            }

            return ActionResult.Ok();
        }

        /// <summary>
        /// Submits the 5-question Final Exam at the University.
        /// Final Mark (0-100) = Quiz (up to 70) + Homework (up to 20) + Attendance (10).
        /// Score >= 40 passes with RLO Honours Grade; Score < 40 enters RetakeToSit.
        /// </summary>
        public ActionResult SubmitFinalExam(
            RDLabSaveData save,
            string courseId,
            int[] selectedAnswers,
            int currentGameDay,
            int dayOfWeek,
            int currentHour,
            bool atUniversity,
            float availableEnergy,
            out int finalScore,
            out CourseGrade grade,
            out int correctAnswers,
            out int minutesSpent,
            out float energyUsed)
        {
            finalScore = 0;
            grade = CourseGrade.None;
            correctAnswers = 0;
            minutesSpent = 0;
            energyUsed = 0f;

            var check = ValidateCanSitExam(save, courseId, currentGameDay, dayOfWeek, currentHour, atUniversity, availableEnergy);
            if (!check.Success)
                return check;

            var course = _config.GetUniversityCourse(courseId)!;
            var progress = GetOrCreateProgress(save, course.CourseId);

            // Charge retake fee if this is a retake
            if (progress.Stage == CourseStage.RetakeToSit)
            {
                float fee = CalculateRetakeFee(course);
                if (!_economy.TrySpendMoney(fee, "ardl_uni_retake", currentGameDay))
                    return ActionResult.Fail("ardl.err.insufficient_funds");
                RDLabManager.RecordFinance(save, FinanceTransactionType.UniversityTuition, fee, currentGameDay, course.CourseId, $"{course.CourseId} (Retake)");
            }

            var questions = ExamQuestionBank.GetQuestionsForCourse(course.CourseId);
            int correct = 0;
            for (int i = 0; i < questions.Length && i < selectedAnswers.Length; i++)
            {
                if (selectedAnswers[i] == questions[i].CorrectIndex)
                    correct++;
            }

            int quizMarks = correct * 14; // 5 * 14 = 70 max
            int reqSessions = Math.Max(1, course.RequiredSessions);
            int hwMarks = (int)Math.Round(20f * Math.Min(1f, (float)progress.HomeworkDone / reqSessions));
            int attendanceMarks = 10;
            int total = Math.Min(100, quizMarks + hwMarks + attendanceMarks);
            var awardedGrade = GradeFromScore(total);

            progress.ExamScore = total;
            progress.Grade = awardedGrade;
            progress.LastExamGameDay = currentGameDay;
            finalScore = total;
            grade = awardedGrade;
            correctAnswers = correct;
            minutesSpent = ExamDurationMinutes;
            energyUsed = ExamEnergyCost;

            if (awardedGrade == CourseGrade.Fail)
            {
                progress.Stage = CourseStage.RetakeToSit;
                progress.RetakeCount++;
                ModLogger.Info($"Player failed exam for '{course.CourseId}' (score={total}/100, correct={correct}/5, hw={progress.HomeworkDone}/{reqSessions}).");
                return ActionResult.Fail("ardl.uni.msg.exam_failed");
            }

            progress.Stage = CourseStage.Passed;
            progress.Completed = true;
            progress.Enrolled = false;
            progress.CompletedAtGameDay = currentGameDay;
            ModLogger.Info($"Player PASSED exam for '{course.CourseId}' with {awardedGrade} ({total}/100, correct={correct}/5, hw={progress.HomeworkDone}/{reqSessions})!");
            return ActionResult.Ok("ardl.uni.msg.exam_passed", progress);
        }

        public UniversityBuffSummary GetActiveBuffs(RDLabSaveData save) => ComputeBuffs(save, _config);

        public static UniversityBuffSummary ComputeBuffs(RDLabSaveData save, RDConfigDatabase config)
        {
            var summary = new UniversityBuffSummary
            {
                TotalCourseCount = config.UniversityCourses.Count
            };

            foreach (var course in config.UniversityCourses)
            {
                bool passed = false;
                CourseGrade bestGrade = CourseGrade.None;

                if (ExternalCourseProvider != null && ExternalCourseProvider(course.CourseId, out bool rloPassed, out CourseGrade rloGrade) && rloPassed)
                {
                    passed = true;
                    bestGrade = rloGrade;
                }

                var prog = save.PlayerCourses?.FirstOrDefault(p =>
                    string.Equals(p.CourseId, course.CourseId, StringComparison.OrdinalIgnoreCase) &&
                    (p.Completed || p.Stage == CourseStage.Passed));
                if (prog != null)
                {
                    passed = true;
                    if (prog.Grade > bestGrade)
                        bestGrade = prog.Grade;
                }

                if (!passed)
                    continue;

                float mult = GetHonoursMultiplier(bestGrade);
                summary.CompletedCourseCount++;
                if (IsHonoursGrade(bestGrade))
                    summary.HonoursCount++;

                summary.ResearchSpeedBonus += course.ResearchSpeedBonus * mult;
                summary.ResearchCostReduction += course.ResearchCostReduction * mult;
                summary.FailureRateReduction += course.FailureRateReduction * mult;
                summary.QualityBonus += course.QualityBonus * mult;
                summary.MachineTimeReduction += course.MachineTimeReduction * mult;
                summary.MarketConfidenceBonus += course.MarketConfidenceBonus * mult;

                if (string.Equals(course.CourseId, PhDCourseId, StringComparison.OrdinalIgnoreCase))
                    summary.HasPhD = true;
            }

            summary.ResearchSpeedBonus = RDFormulas.Clamp(summary.ResearchSpeedBonus, 0f, 0.70f);
            summary.ResearchCostReduction = RDFormulas.Clamp(summary.ResearchCostReduction, 0f, 0.40f);
            summary.FailureRateReduction = RDFormulas.Clamp(summary.FailureRateReduction, 0f, 0.50f);
            summary.QualityBonus = RDFormulas.Clamp(summary.QualityBonus, 0f, 30f);
            summary.MachineTimeReduction = RDFormulas.Clamp(summary.MachineTimeReduction, 0f, 0.35f);
            summary.MarketConfidenceBonus = RDFormulas.Clamp(summary.MarketConfidenceBonus, 0f, 30f);
            return summary;
        }

        /// <summary>
        /// Enrolls a hired Research Staff member into a University Course for multi-day skill training.
        /// </summary>
        public ActionResult EnrollStaffInCourse(
            RDLabSaveData save,
            string researcherId,
            string courseId,
            int currentGameDay)
        {
            var researcher = save.Researchers.FirstOrDefault(r =>
                string.Equals(r.ResearcherId, researcherId, StringComparison.OrdinalIgnoreCase));
            if (researcher == null)
                return ActionResult.Fail("ardl.err.staff_not_found");

            if (researcher.IsInUniversityTraining)
                return ActionResult.Fail("ardl.uni.err.staff_already_training");

            var course = _config.GetUniversityCourse(courseId);
            if (course == null)
                return ActionResult.Fail("ardl.uni.err.course_not_found");

            researcher.CompletedCourseIds ??= new List<string>();
            if (researcher.CompletedCourseIds.Any(id => string.Equals(id, course.CourseId, StringComparison.OrdinalIgnoreCase)))
                return ActionResult.Fail("ardl.uni.err.staff_already_completed");

            float tuition = (float)Math.Round(course.StaffTuition, 2);
            if (!_economy.TrySpendMoney(tuition, "ardl_staff_uni_tuition", currentGameDay))
                return ActionResult.Fail("ardl.err.insufficient_funds");

            save.StaffTrainings ??= new List<StaffTrainingEnrollment>();
            int completeDay = currentGameDay + Math.Max(1, course.StaffDurationDays);
            var enrollment = new StaffTrainingEnrollment
            {
                EnrollmentId = IdGenerator.NextId(save, "tr"),
                ResearcherId = researcher.ResearcherId,
                ResearcherName = researcher.FullName,
                CourseId = course.CourseId,
                EnrolledAtGameDay = currentGameDay,
                CompleteAtGameDay = completeDay,
                TuitionPaid = tuition,
                Completed = false
            };

            save.StaffTrainings.Insert(0, enrollment);
            researcher.IsInUniversityTraining = true;
            researcher.ActiveTrainingCourseId = course.CourseId;
            researcher.TrainingCompleteDay = completeDay;

            RDLabManager.RecordFinance(save, FinanceTransactionType.UniversityTuition, tuition, currentGameDay, enrollment.EnrollmentId, researcher.FullName);
            ModLogger.Info($"Enrolled researcher '{researcher.FullName}' in '{course.CourseId}' (completes Day {completeDay}, tuition=${tuition:N0}).");
            return ActionResult.Ok("ardl.uni.msg.staff_enrolled", enrollment);
        }

        public List<StaffTrainingEnrollment> ProcessDailyGraduations(RDLabSaveData save, int currentGameDay)
        {
            var graduated = new List<StaffTrainingEnrollment>();
            if (save.StaffTrainings == null || save.StaffTrainings.Count == 0)
                return graduated;

            foreach (var enrollment in save.StaffTrainings)
            {
                if (enrollment.Completed || currentGameDay < enrollment.CompleteAtGameDay)
                    continue;

                enrollment.Completed = true;
                var researcher = save.Researchers.FirstOrDefault(r =>
                    string.Equals(r.ResearcherId, enrollment.ResearcherId, StringComparison.OrdinalIgnoreCase));

                if (researcher != null)
                {
                    researcher.IsInUniversityTraining = false;
                    researcher.ActiveTrainingCourseId = null;
                    researcher.TrainingCompleteDay = 0;
                    researcher.CompletedCourseIds ??= new List<string>();

                    if (!researcher.CompletedCourseIds.Any(id => string.Equals(id, enrollment.CourseId, StringComparison.OrdinalIgnoreCase)))
                        researcher.CompletedCourseIds.Add(enrollment.CourseId);

                    var course = _config.GetUniversityCourse(enrollment.CourseId);
                    if (course != null)
                        ApplyStaffSkillGains(researcher, course);
                }

                graduated.Add(enrollment);
                ModLogger.Info($"Researcher '{enrollment.ResearcherName}' graduated from '{enrollment.CourseId}' on Day {currentGameDay}!");
            }

            return graduated;
        }

        private static void ApplyStaffSkillGains(ResearcherData researcher, UniversityCourseConfig course)
        {
            bool isPreferredRole = !string.IsNullOrWhiteSpace(course.PreferredRole) &&
                                   string.Equals(researcher.Role.ToString(), course.PreferredRole, StringComparison.OrdinalIgnoreCase);

            int primaryGain = course.StaffPrimarySkillGain + (isPreferredRole ? 4 : 0);
            int researchGain = course.StaffResearchSkillGain;

            researcher.Skills.Research = Math.Min(100, researcher.Skills.Research + researchGain);

            switch (researcher.Role)
            {
                case ResearcherRole.ResearchDirector:
                    researcher.Skills.Research = Math.Min(100, researcher.Skills.Research + primaryGain);
                    break;
                case ResearcherRole.ProductDesigner:
                    researcher.Skills.Design = Math.Min(100, researcher.Skills.Design + primaryGain);
                    break;
                case ResearcherRole.MaterialEngineer:
                    researcher.Skills.Materials = Math.Min(100, researcher.Skills.Materials + primaryGain);
                    break;
                case ResearcherRole.ProductEngineer:
                    researcher.Skills.Engineering = Math.Min(100, researcher.Skills.Engineering + primaryGain);
                    break;
                case ResearcherRole.QualityTester:
                    researcher.Skills.Testing = Math.Min(100, researcher.Skills.Testing + primaryGain);
                    break;
                case ResearcherRole.MarketAnalyst:
                    researcher.Skills.MarketAnalysis = Math.Min(100, researcher.Skills.MarketAnalysis + primaryGain);
                    break;
            }
        }
    }
}
