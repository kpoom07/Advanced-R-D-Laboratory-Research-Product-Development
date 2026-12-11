#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Soft reflection bridge to RealLifeOverhaul's CareersDirector &amp; StudyFile.
    /// Zero hard assembly dependency on RLO: when RLO is installed, the 5 R&amp;D courses live natively
    /// inside RLO's StudyCatalogue, Campus app, and Hudson City University building.
    /// </summary>
    public static class RLOUniversityBridge
    {
        // RLO StudyCatalogue course IDs allocated for Advanced R&D Laboratory
        public const int CourseRdFoundations = 37;
        public const int CourseRdMaterialsProto = 38;
        public const int CourseRdProductEng = 39;
        public const int CourseRdMarketIntel = 44;
        public const int CourseRdPhdLeadership = 45;

        private static readonly Dictionary<string, int> CourseIdMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["rd_foundations"] = CourseRdFoundations,
            ["rd_materials_proto"] = CourseRdMaterialsProto,
            ["rd_product_eng"] = CourseRdProductEng,
            ["rd_market_intel"] = CourseRdMarketIntel,
            ["rd_phd_leadership"] = CourseRdPhdLeadership
        };

        private static bool _lookupDone;
        private static Type? _careersDirectorType;
        private static PropertyInfo? _instanceProp;
        private static PropertyInfo? _studyRunningProp;
        private static PropertyInfo? _studyProp;
        private static MethodInfo? _openCampusMethod;

        private static Type? _studyFileType;
        private static MethodInfo? _holdsMethod;
        private static MethodInfo? _gradeOfMethod;
        private static FieldInfo? _resultsField;

        private static Type? _enrolmentType;
        private static FieldInfo? _enrolCourseField;
        private static FieldInfo? _enrolStageField;
        private static FieldInfo? _enrolGradeField;
        private static FieldInfo? _enrolScoreField;
        private static FieldInfo? _enrolEndedField;
        private static FieldInfo? _enrolGraduatedField;

        private static bool _legacySynced;

        /// <summary>True when RealLifeOverhaul's CareersDirector assembly/type is loaded in the game.</summary>
        public static bool IsInstalled
        {
            get
            {
                EnsureLookup();
                return _careersDirectorType != null;
            }
        }

        /// <summary>True when RLO CareersDirector is active and Study system is running for the current save.</summary>
        public static bool IsAvailable => GetStudyFile() != null;

        public static void ResetSessionState()
        {
            _legacySynced = false;
        }

        private static void EnsureLookup()
        {
            if (_lookupDone)
                return;
            _lookupDone = true;

            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType("RealLifeOverhaul.Careers.CareersDirector", throwOnError: false);
                    if (t == null)
                        continue;

                    _careersDirectorType = t;
                    _instanceProp = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                    _studyRunningProp = t.GetProperty("StudyRunning", BindingFlags.Public | BindingFlags.Instance);
                    _studyProp = t.GetProperty("Study", BindingFlags.Public | BindingFlags.Instance);
                    _openCampusMethod = t.GetMethod("OpenCampus", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int), typeof(string) }, null);

                    _studyFileType = asm.GetType("RealLifeOverhaul.Careers.StudyFile", throwOnError: false);
                    if (_studyFileType != null)
                    {
                        _holdsMethod = _studyFileType.GetMethod("Holds", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int) }, null);
                        _gradeOfMethod = _studyFileType.GetMethod("GradeOf", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int) }, null);
                        _resultsField = _studyFileType.GetField("Results", BindingFlags.Public | BindingFlags.Instance);
                    }

                    _enrolmentType = asm.GetType("RealLifeOverhaul.Careers.Enrolment", throwOnError: false);
                    if (_enrolmentType != null)
                    {
                        _enrolCourseField = _enrolmentType.GetField("Course", BindingFlags.Public | BindingFlags.Instance);
                        _enrolStageField = _enrolmentType.GetField("Stage", BindingFlags.Public | BindingFlags.Instance);
                        _enrolGradeField = _enrolmentType.GetField("Grade", BindingFlags.Public | BindingFlags.Instance);
                        _enrolScoreField = _enrolmentType.GetField("Score", BindingFlags.Public | BindingFlags.Instance);
                        _enrolEndedField = _enrolmentType.GetField("Ended", BindingFlags.Public | BindingFlags.Instance);
                        _enrolGraduatedField = _enrolmentType.GetField("Graduated", BindingFlags.Public | BindingFlags.Instance);
                    }
                    break;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"RLOUniversityBridge reflection lookup failed: {ex.Message}");
            }
        }

        private static object? GetCareersDirectorInstance()
        {
            EnsureLookup();
            if (_instanceProp == null)
                return null;

            try
            {
                var inst = _instanceProp.GetValue(null);
                if (inst is UnityEngine.Object uo && uo == null)
                    return null;
                return inst;
            }
            catch
            {
                return null;
            }
        }

        private static object? GetStudyFile()
        {
            var inst = GetCareersDirectorInstance();
            if (inst == null || _studyProp == null)
                return null;

            try
            {
                if (_studyRunningProp != null && _studyRunningProp.GetValue(inst) is bool running && !running)
                    return null;
                return _studyProp.GetValue(inst);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Opens RLO's Campus phone app (tab 0 = Courses, 1 = Studying, 2 = Results, 3 = Skills).</summary>
        public static bool TryOpenRLOCampusApp(int tab = 0, string? pick = null)
        {
            var inst = GetCareersDirectorInstance();
            if (inst == null || _openCampusMethod == null)
                return false;

            try
            {
                _openCampusMethod.Invoke(inst, new object?[] { tab, pick });
                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to open RLO Campus app: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Queries whether the player has passed the given R&amp;D course in RLO's StudyFile,
        /// and maps RLO's grade into <see cref="CourseGrade"/> for Honours buff scaling.
        /// </summary>
        public static bool TryGetCourseResult(string courseId, out bool passed, out CourseGrade grade)
        {
            passed = false;
            grade = CourseGrade.None;

            if (!CourseIdMap.TryGetValue(courseId, out int rloCourseId))
                return false;

            var study = GetStudyFile();
            if (study == null || _holdsMethod == null)
                return false;

            try
            {
                if (_holdsMethod.Invoke(study, new object[] { rloCourseId }) is bool holds && holds)
                {
                    passed = true;
                    int rloGrade = 2;
                    if (_gradeOfMethod != null && _gradeOfMethod.Invoke(study, new object[] { rloCourseId }) is int g)
                        rloGrade = g;

                    bool isVocational = rloCourseId == CourseRdFoundations;
                    grade = MapRloGrade(rloGrade, isVocational);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static CourseGrade MapRloGrade(int rloGrade, bool isVocational)
        {
            if (isVocational)
            {
                // RLO non-higher: 1 = Pass, 2 = Merit, 3 = Distinction (honours)
                return rloGrade switch
                {
                    >= 3 => CourseGrade.UpperSecond,
                    2 => CourseGrade.LowerSecond,
                    1 => CourseGrade.Third,
                    _ => CourseGrade.Third
                };
            }

            // RLO Degree/Postgrad: 1 = Third, 2 = LowerSecond, 3 = UpperSecond, 4 = First
            return rloGrade switch
            {
                >= 4 => CourseGrade.First,
                3 => CourseGrade.UpperSecond,
                2 => CourseGrade.LowerSecond,
                1 => CourseGrade.Third,
                _ => CourseGrade.Third
            };
        }

        /// <summary>
        /// One-time migration for saves that completed R&amp;D courses before the RLO university merge:
        /// injects passed records into RLO's StudyFile.Results if not already held.
        /// </summary>
        public static int SyncLegacyCompletedCoursesToRLO(RDLabSaveData? save, int currentDay)
        {
            if (_legacySynced || save?.PlayerCourses == null || save.PlayerCourses.Count == 0)
                return 0;

            var study = GetStudyFile();
            if (study == null || _holdsMethod == null || _resultsField == null || _enrolmentType == null)
                return 0;

            _legacySynced = true;
            int migrated = 0;

            try
            {
                if (_resultsField.GetValue(study) is not IList results)
                    return 0;

                foreach (var prog in save.PlayerCourses)
                {
                    if (prog == null || (!prog.Completed && prog.Stage != CourseStage.Passed))
                        continue;
                    if (!CourseIdMap.TryGetValue(prog.CourseId, out int rloCourseId))
                        continue;

                    if (_holdsMethod.Invoke(study, new object[] { rloCourseId }) is bool holds && holds)
                        continue;

                    var enrol = Activator.CreateInstance(_enrolmentType);
                    if (enrol == null)
                        continue;

                    bool isVocational = rloCourseId == CourseRdFoundations;
                    int rloGrade = prog.Grade switch
                    {
                        CourseGrade.First => isVocational ? 3 : 4,
                        CourseGrade.UpperSecond => 3,
                        CourseGrade.LowerSecond => 2,
                        _ => 1
                    };

                    _enrolCourseField?.SetValue(enrol, rloCourseId);
                    _enrolStageField?.SetValue(enrol, 2); // EnrolStage.Passed == 2
                    _enrolGradeField?.SetValue(enrol, rloGrade);
                    _enrolScoreField?.SetValue(enrol, prog.ExamScore > 0 ? prog.ExamScore : 75);
                    _enrolEndedField?.SetValue(enrol, Math.Max(1, currentDay));
                    _enrolGraduatedField?.SetValue(enrol, true);

                    results.Add(enrol);
                    migrated++;
                }

                if (migrated > 0)
                    ModLogger.Info($"Migrated {migrated} legacy R&D course(s) into RealLifeOverhaul Campus.");
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to migrate legacy R&D courses to RLO: {ex.Message}");
            }

            return migrated;
        }
    }
}
