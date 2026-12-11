#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Models;
using AdvancedRDLab.Services;
using AdvancedRDLab.UI.GameUi;
using AdvancedRDLab.Utilities;
using Localizor;
using Localizor.LanguageChangeEvent;
using UI.Notification;
using UI.Smartphone;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AdvancedRDLab.UI
{
    public enum UniAppTab
    {
        Courses = 0,
        Studying = 1,
        Grades = 2,
        Skills = 3,
        StaffTraining = 4
    }

    /// <summary>
    /// Standalone University ("มหาวิทยาลัย") app hosted natively inside Big Ambitions' FullMenu
    /// and HUD SmartphoneUI, using an exact clone of MyEmployees (RLO CampusApp / AppShell pattern).
    /// Shows in the FullMenu top app bar alongside native & RLO apps with zero freeze/input issues.
    /// </summary>
    public sealed class RDUniversityPhoneApp : MonoBehaviour
    {
        private const string AppId = "AdvancedRDLab_University";
        private const int AccentAmberRgb = 0xB87333; // Exact RLO CampusApp accent colour

        private static readonly string[] CourseStatusFilterKeys =
        {
            "ardl.uni_app.filter.open",
            "ardl.uni_app.filter.studying",
            "ardl.uni_app.filter.passed"
        };

        private static readonly string[] CourseTypeFilterKeys =
        {
            "ardl.uni_app.type.foundations",
            "ardl.uni_app.type.engineering",
            "ardl.uni_app.type.market",
            "ardl.uni_app.type.phd"
        };

        private static readonly RDTableSpec CoursesSpec = new RDTableSpec()
            .Column("ardl.uni_app.col.course", 330f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.type", 210f, RDTableSort.Text)
            .Column("ardl.uni_app.col.location", 260f, RDTableSort.Text)
            .Column("ardl.uni_app.col.sessions", 140f, RDTableSort.Number)
            .Column("ardl.uni_app.col.schedule", 290f, RDTableSort.Text)
            .Column("ardl.uni_app.col.duration", 160f, RDTableSort.Number)
            .Column("ardl.uni_app.col.fee", 180f, RDTableSort.Money)
            .Column("ardl.uni_app.col.teaches", 330f, RDTableSort.Text)
            .Column("ardl.uni_app.col.status", 200f, RDTableSort.Text, right: true)
            .Filter("ardl.uni_app.filter.all_types", CourseTypeFilterKeys)
            .Filter("ardl.uni_app.filter.all_status", CourseStatusFilterKeys)
            .Empty("ardl.uni_app.empty_list");

        private static readonly RDTableSpec StudyingSpec = new RDTableSpec()
            .Column("ardl.uni_app.col.course", 340f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.mode", 200f, RDTableSort.Text)
            .Column("ardl.uni_app.col.schedule", 300f, RDTableSort.Text)
            .Column("ardl.uni_app.kv.attended", 190f, RDTableSort.Number)
            .Column("ardl.uni_app.sec.homework", 190f, RDTableSort.Number)
            .Column("ardl.uni_app.kv.paid_fee", 190f, RDTableSort.Money, sums: true)
            .Column("ardl.uni_app.sec.exam", 200f, RDTableSort.Text)
            .Column("ardl.uni_app.col.status", 220f, RDTableSort.Text, right: true)
            .Empty("ardl.uni_app.empty_list");

        private static readonly RDTableSpec GradesSpec = new RDTableSpec()
            .Column("ardl.uni_app.col.course", 420f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.score", 220f, RDTableSort.Number)
            .Column("ardl.uni_app.col.grade", 320f, RDTableSort.Text)
            .Column("ardl.uni_app.col.completed_day", 260f, RDTableSort.Number, right: true)
            .Empty("ardl.uni_app.empty_grades");

        private static readonly RDTableSpec SkillsSpec = new RDTableSpec()
            .Column("ardl.uni_app.tab.skills", 520f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.score", 240f, RDTableSort.Number)
            .Column("ardl.uni_app.col.status", 260f, RDTableSort.Text, right: true)
            .Empty("ardl.uni_app.empty_list");

        private static readonly RDTableSpec StaffSpec = new RDTableSpec()
            .Column("ardl.uni.staff_section_title", 380f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.type", 240f, RDTableSort.Text)
            .Column("ardl.uni_app.tab.skills", 320f, RDTableSort.Number)
            .Column("ardl.uni_app.col.status", 260f, RDTableSort.Text, right: true)
            .Empty("ardl.staff.empty");

        private RDRuntimeContext? _ctx;
        private RDPhoneAppHost? _host;
        private RDAppShell? _shell;
        private RDDataTable? _table;

        private readonly List<RDTableRow> _rows = new(32);
        private int _usedRows;

        private UniAppTab _activeTab = UniAppTab.Courses;
        private string? _pickedRowId;
        private int _selectedStudyModeIdx; // 0 = OnCampus, 1 = Online
        private int _staffTrainCourseIndex;
        private string? _activeExamCourseId;
        private int[] _examAnswers = { -1, -1, -1, -1, -1 };
        private string _lastNotice = string.Empty;
        private bool _lastNoticeError;

        private float _nextInstallAttemptTime;
        private float _nextLiveRefreshTime;

        public bool IsOpen => _host != null && _host.Showing;

        public static RDUniversityPhoneApp Create(RDRuntimeContext context, RDLabPhoneApp? rdLabApp)
        {
            var go = new GameObject("AdvancedRDLab_UniversityPhoneApp");
            DontDestroyOnLoad(go);
            var app = go.AddComponent<RDUniversityPhoneApp>();
            app.Initialize(context);
            return app;
        }

        private void Initialize(RDRuntimeContext context)
        {
            _ctx = context;
            _ctx.SaveManager.OnDataChanged += HandleDataChanged;
            LocalizorManager.OnLanguageChanged += HandleLanguageChanged;

            _host = new RDPhoneAppHost(
                AppId,
                () => ModLoc.Get("ardl.uni_app.title"),
                () => RDIconGenerator.GetOrCreateUniversityAppIconSprite(),
                BuildAppPanel,
                OnAppOpened,
                OnAppClosed);

            _host.TryInstall();
        }

        private void OnDestroy()
        {
            if (_ctx != null) _ctx.SaveManager.OnDataChanged -= HandleDataChanged;
            LocalizorManager.OnLanguageChanged -= HandleLanguageChanged;
            _host?.Remove();
        }

        private void Update()
        {
            if (_host != null && !_host.Installed && Time.unscaledTime >= _nextInstallAttemptTime)
            {
                _nextInstallAttemptTime = Time.unscaledTime + 1.0f;
                if (_host.TryInstall())
                    UpdateBadge();
            }

            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            {
                if (IsOpen) _host?.Close();
                else _host?.Open();
            }

            if (IsOpen && Time.unscaledTime >= _nextLiveRefreshTime)
            {
                _nextLiveRefreshTime = Time.unscaledTime + 2.0f;
                UpdateBadge();
            }
        }

        public void OpenToTab(UniAppTab tab)
        {
            _activeTab = tab;
            _activeExamCourseId = null;
            _pickedRowId = null;
            _host?.Open();
            RefreshView();
        }

        public void OpenExamForCourse(string courseId)
        {
            _activeTab = UniAppTab.Studying;
            _pickedRowId = "course:" + courseId;
            _activeExamCourseId = courseId;
            _examAnswers = new[] { -1, -1, -1, -1, -1 };
            _lastNotice = string.Empty;
            _host?.Open();
            RefreshView();
        }

        public void ShowExternalBanner(string message, bool isError)
        {
            _lastNotice = message ?? string.Empty;
            _lastNoticeError = isError;
            ShowGameNotice(_lastNotice, isError);
            if (IsOpen) RefreshView();
        }

        private void HandleDataChanged(RDLabSaveData _)
        {
            UpdateBadge();
            if (IsOpen) RefreshView();
        }

        private void HandleLanguageChanged()
        {
            _host?.RefreshButtonTitle();
            if (IsOpen)
            {
                RefreshTabLabels();
                RefreshView();
            }
        }

        private void UpdateBadge()
        {
            if (_ctx == null || _host == null || !_host.Installed) return;
            var save = _ctx.SaveManager.CurrentData;
            int pending = 0;
            foreach (var p in save.PlayerCourses)
            {
                if (p.Completed || p.Stage == CourseStage.Passed) continue;
                if (p.Stage == CourseStage.ExamToSit || p.Stage == CourseStage.RetakeToSit) pending++;
                else if (p.PendingHomework > 0) pending++;
            }
            _host.SetBadge(pending);
        }

        private GameObject? BuildAppPanel(FullMenu menu, Transform dormant)
        {
            _shell = RDAppShell.Make(menu, dormant, AppId, AccentAmberRgb);
            if (_shell == null || !_shell.SetTabCount(5))
            {
                if (_shell != null) DestroyImmediate(_shell.Root);
                _shell = null;
                return null;
            }

            RefreshTabLabels();
            for (int i = 0; i < 5; i++)
            {
                int tabIndex = i;
                RDGameUiClone.Rewire(_shell.Tabs[i], () => SwitchTab((UniAppTab)tabIndex));
            }

            _table = RDDataTable.On(_shell);
            if (_table == null)
            {
                DestroyImmediate(_shell.Root);
                _shell = null;
                return null;
            }

            _table.Money = amt => "$" + Math.Round(amt).ToString("N0");
            _table.onRowSelected.AddListener(row => RDGameUiClone.Safe(() => OnRowSelected(row)));
            _table.SelectionLost = () => RDGameUiClone.Safe(() =>
            {
                _pickedRowId = null;
                RefreshView();
            });

            return _shell.Root;
        }

        private void RefreshTabLabels()
        {
            if (_shell == null || _shell.TabLabels.Length < 5) return;
            RDGameUiClone.Key(_shell.TabLabels[0], "ardl.uni_app.tab.courses");
            RDGameUiClone.Key(_shell.TabLabels[1], "ardl.uni_app.tab.studying");
            RDGameUiClone.Key(_shell.TabLabels[2], "ardl.uni_app.tab.grades");
            RDGameUiClone.Key(_shell.TabLabels[3], "ardl.uni_app.tab.skills");
            RDGameUiClone.Key(_shell.TabLabels[4], "ardl.uni_app.tab.staff");
        }

        private void OnAppOpened()
        {
            RefreshTabLabels();
            RefreshView();
        }

        private void OnAppClosed()
        {
            _lastNotice = string.Empty;
        }

        private void SwitchTab(UniAppTab tab)
        {
            if (_activeTab == tab && _activeExamCourseId == null) return;
            _activeTab = tab;
            _activeExamCourseId = null;
            _pickedRowId = null;
            _lastNotice = string.Empty;
            _shell?.Box.ScrollToTop();
            RefreshView();
        }

        private void OnRowSelected(RDTableRow? row)
        {
            if (row == null || !row.Pick) return;
            _pickedRowId = row.Id;
            _selectedStudyModeIdx = 0;
            _activeExamCourseId = null;
            _lastNotice = string.Empty;
            _shell?.Box.ScrollToTop();
            RefreshView();
        }

        private void CloseDetail()
        {
            _pickedRowId = null;
            _activeExamCourseId = null;
            _table?.ClearSelection();
            _shell?.Box.ScrollToTop();
            RefreshView();
        }

        private RDTableRow NextRow(string id, bool pick = true)
        {
            while (_usedRows >= _rows.Count) _rows.Add(new RDTableRow());
            RDTableRow r = _rows[_usedRows++].Reset(id);
            r.Pick = pick;
            return r;
        }

        public void RefreshView()
        {
            if (_ctx == null || _shell == null || _table == null || !IsOpen) return;

            try
            {
                var save = _ctx.SaveManager.CurrentData;
                int studyingCount = save.PlayerCourses.Count(p =>
                    !p.Completed && (p.Stage == CourseStage.Studying || p.Stage == CourseStage.ExamToSit || p.Stage == CourseStage.RetakeToSit));
                int passedCount = save.PlayerCourses.Count(p => p.Completed || p.Stage == CourseStage.Passed);

                RDGameUiClone.Words(_shell.Header,
                    ModLoc.Get("ardl.uni_app.summary_header", ("studying", studyingCount), ("passed", passedCount)));
                _shell.ShowTab((int)_activeTab);

                _usedRows = 0;
                RDInfoBox box = _shell.Box;
                box.Clear();

                RDTableSpec spec = _activeTab switch
                {
                    UniAppTab.Courses => WriteCoursesTab(box, _ctx),
                    UniAppTab.Studying => WriteStudyingTab(box, _ctx),
                    UniAppTab.Grades => WriteGradesTab(box, _ctx),
                    UniAppTab.Skills => WriteSkillsTab(box, _ctx),
                    UniAppTab.StaffTraining => WriteStaffTab(box, _ctx),
                    _ => WriteCoursesTab(box, _ctx)
                };

                if (_usedRows < _rows.Count)
                    _rows.RemoveRange(_usedRows, _rows.Count - _usedRows);

                box.Done();
                _table.Show(spec, _rows, _pickedRowId);
            }
            catch (Exception ex)
            {
                ModLogger.Error("Error in RDUniversityPhoneApp.RefreshView", ex);
            }
        }

        // ==================== TAB 0: COURSES ====================
        private RDTableSpec WriteCoursesTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var allCourses = ctx.University.GetAllCourses();
            UniversityCourseConfig? picked = null;

            foreach (var c in allCourses)
            {
                var prog = ctx.University.GetProgressReadOnly(save, c.CourseId);
                bool prereqOk = ctx.University.ArePrerequisitesMet(save, c);
                bool isStudying = !prog.Completed && (prog.Stage == CourseStage.Studying || prog.Stage == CourseStage.ExamToSit || prog.Stage == CourseStage.RetakeToSit);
                bool isPassed = prog.Completed || prog.Stage == CourseStage.Passed;

                string rowId = "course:" + c.CourseId;
                RDTableRow row = NextRow(rowId);

                string locLabel = prog.Stage != CourseStage.NotEnrolled && prog.StudyMode == CourseStudyMode.Online
                    ? ModLoc.Get("ardl.uni.loc.home_computer")
                    : ModLoc.Get("ardl.uni_app.campus_name");
                string schedStr = UniversityService.FormatSchedule(c, prog.Stage != CourseStage.NotEnrolled ? prog.StudyMode : CourseStudyMode.OnCampus, k => ModLoc.Get(k));
                int weeks = Math.Max(1, (int)Math.Ceiling(c.RequiredSessions / 2.5f));
                float fee = ctx.University.CalculateEnrollmentTuition(c, CourseStudyMode.OnCampus);

                string statusStr = isPassed
                    ? ModLoc.Get("ardl.uni_app.status.passed")
                    : (prog.Stage == CourseStage.ExamToSit || prog.Stage == CourseStage.RetakeToSit
                        ? ModLoc.Get("ardl.uni_app.status.exam")
                        : (isStudying
                            ? $"{prog.SessionsAttended}/{c.RequiredSessions}"
                            : (prereqOk ? ModLoc.Get("ardl.uni_app.status.open") : ModLoc.Get("ardl.uni_app.status.locked"))));

                RDCellTone statusTone = isPassed || isStudying
                    ? RDCellTone.Green
                    : (prereqOk ? RDCellTone.Plain : RDCellTone.Yellow);

                row.Set(0, ModLoc.Get(c.NameKey));
                row.Set(1, ModLoc.Get(GetCourseCategoryTypeKey(c.CourseId)));
                row.Set(2, locLabel);
                row.Set(3, c.RequiredSessions.ToString(), c.RequiredSessions);
                row.Set(4, schedStr);
                row.Set(5, ModLoc.Get("ardl.uni_app.duration_weeks", ("weeks", weeks)), weeks);
                row.Set(6, $"${fee:N0}", fee);
                row.Set(7, ModLoc.Get(c.BuffSummaryKey));
                row.Set(8, statusStr, statusTone);

                row.Kind = GetCourseCategoryTypeIndex(c.CourseId);
                row.Kind2 = isPassed ? 2 : (isStudying ? 1 : (prereqOk ? 0 : -1));

                if (_pickedRowId == rowId) picked = c;
            }

            if (picked != null)
            {
                var prog = ctx.University.GetProgressReadOnly(save, picked.CourseId);
                WriteCourseDetail(box, ctx, picked, prog);
                return CoursesSpec;
            }

            _pickedRowId = null;
            WriteOverviewBox(box, ctx, "ardl.uni_app.tab.courses", "ardl.uni_app.left_intro");
            return CoursesSpec;
        }

        private void WriteCourseDetail(RDInfoBox box, RDRuntimeContext ctx, UniversityCourseConfig c, PlayerCourseProgress prog)
        {
            var save = ctx.SaveManager.CurrentData;
            bool passed = prog.Completed || prog.Stage == CourseStage.Passed;
            bool isEnrolled = !passed && prog.Stage != CourseStage.NotEnrolled;
            bool prereqOk = ctx.University.ArePrerequisitesMet(save, c);
            int currentDay = TimeHelper.CurrentDay;

            box.Title(ModLoc.Get(c.NameKey));
            box.Subtitle($"{ModLoc.Get(GetCourseCategoryTypeKey(c.CourseId))} · {ModLoc.Get("ardl.uni_app.campus_name")}");

            if (isEnrolled)
                box.Chip(ModLoc.Get("ardl.uni_app.badge.studying"), RDCellTone.Green);
            else if (passed)
                box.Chip(ModLoc.Get("ardl.uni_app.status.passed"), RDCellTone.Green);
            else if (prereqOk)
                box.Chip(ModLoc.Get("ardl.uni_app.badge.open_for_you"));
            else
                box.Chip(ModLoc.Get("ardl.uni_app.status.locked"), RDCellTone.Red);

            box.Note(ModLoc.Get(c.DescKey));
            WriteNoticeIfAny(box);

            CourseStudyMode mode = _selectedStudyModeIdx == 1 ? CourseStudyMode.Online : CourseStudyMode.OnCampus;
            float selectedFee = ctx.University.CalculateEnrollmentTuition(c, mode);
            float campusFee = ctx.University.CalculateEnrollmentTuition(c, CourseStudyMode.OnCampus);
            float onlineFee = ctx.University.CalculateEnrollmentTuition(c, CourseStudyMode.Online);

            // Section 1: หลักสูตร
            box.SectionWords(ModLoc.Get("ardl.uni_app.tab.courses"));
            box.RowWords(ModLoc.Get("ardl.uni_app.col.fee"), $"${selectedFee:N0}", mode == CourseStudyMode.OnCampus ? RDCellTone.Green : RDCellTone.Plain);
            box.RowPairWords(ModLoc.Get("ardl.uni.mode.campus"), $"${campusFee:N0}", ModLoc.Get("ardl.uni.mode.online"), $"${onlineFee:N0}");
            box.RowWords(ModLoc.Get("ardl.uni_app.kv.payment_type"), ModLoc.Get("ardl.uni_app.kv.one_time"));
            box.RowWords(ModLoc.Get("ardl.uni_app.kv.counts_as"), ModLoc.Get("ardl.uni_app.kv.rd_degree"));

            // Section 2: สอนเรื่อง (with meters)
            box.SectionWords(ModLoc.Get("ardl.uni_app.col.teaches"));
            float fill = passed ? 1f : 0f;
            RDCellTone meterTone = passed ? RDCellTone.Green : RDCellTone.Plain;
            if (c.ResearchSpeedBonus > 0f)
                box.MeterWords("Research Speed (RP)", fill, $"+{c.ResearchSpeedBonus * 100f:F0}%", meterTone);
            if (c.ResearchCostReduction > 0f)
                box.MeterWords(ModLoc.Get("ardl.uni.buff.cost"), fill, $"-{c.ResearchCostReduction * 100f:F0}%", meterTone);
            if (c.FailureRateReduction > 0f)
                box.MeterWords(ModLoc.Get("ardl.uni.buff.fail"), fill, $"-{c.FailureRateReduction * 100f:F0}%", meterTone);
            if (c.QualityBonus > 0f)
                box.MeterWords(ModLoc.Get("ardl.uni.buff.quality"), fill, $"+{c.QualityBonus:F0}", meterTone);
            if (c.MarketConfidenceBonus > 0f)
                box.MeterWords("Market Confidence", fill, $"+{c.MarketConfidenceBonus:F0}%", meterTone);

            // Section 3: วิธีการทำงาน
            box.SectionWords(ModLoc.Get("ardl.uni_app.sec.how_it_works"));
            box.Note(ModLoc.Get("ardl.uni_app.how_it_works_body", ("sessions", c.RequiredSessions)));

            // Section 4: ตารางเรียน
            box.SectionWords(ModLoc.Get("ardl.uni_app.col.schedule"));
            if (!isEnrolled && !passed && box.HasSelector)
            {
                box.Selector(2, _selectedStudyModeIdx,
                    i => ModLoc.Get(i == 0 ? "ardl.uni.mode.campus" : "ardl.uni.mode.online"),
                    i => { _selectedStudyModeIdx = i; RefreshView(); });
            }
            box.RowWords(ModLoc.Get("ardl.uni_app.col.mode"), ModLoc.Get(mode == CourseStudyMode.OnCampus ? "ardl.uni.mode.campus" : "ardl.uni.mode.online"));
            box.RowWords(ModLoc.Get("ardl.uni_app.col.schedule"), UniversityService.FormatSchedule(c, mode, k => ModLoc.Get(k)));
            box.RowWords(ModLoc.Get("ardl.uni_app.kv.per_class"), ModLoc.Get("ardl.uni_app.kv.hours", ("hours", Math.Max(1, c.SessionDurationMinutes / 60))));
            box.RowWords(ModLoc.Get("ardl.uni_app.kv.total_classes"), c.RequiredSessions.ToString());
            box.RowWords(ModLoc.Get("ardl.uni_app.col.location"), ModLoc.Get(mode == CourseStudyMode.Online ? "ardl.uni.loc.home_computer" : "ardl.uni_app.campus_name"));

            if (!prereqOk && !passed)
            {
                box.SectionWords(ModLoc.Get("ardl.uni_app.status.locked"));
                foreach (var reqId in c.RequiredCourseIds)
                {
                    var req = ctx.Config.GetUniversityCourse(reqId);
                    if (req == null) continue;
                    bool met = ctx.University.GetProgressReadOnly(save, reqId).Completed;
                    box.Check(ModLoc.Get(req.NameKey), met);
                }
            }

            Transform btns = box.ButtonRow();
            var captured = c;
            if (isEnrolled)
            {
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, ModLoc.Get("ardl.uni_app.tab.studying"), () =>
                {
                    _activeTab = UniAppTab.Studying;
                    _pickedRowId = "course:" + captured.CourseId;
                    RefreshView();
                });
            }
            else if (!passed)
            {
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive,
                    $"{ModLoc.Get("ardl.uni_app.btn.enroll_pay")} (${selectedFee:N0})",
                    () =>
                    {
                        var res = ctx.University.EnrollPlayerInCourse(save, captured.CourseId, mode, currentDay);
                        HandleActionResult(res);
                        if (res.Success)
                        {
                            _activeTab = UniAppTab.Studying;
                            _pickedRowId = "course:" + captured.CourseId;
                            RefreshView();
                        }
                    },
                    interactable: prereqOk);
            }
            RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
            box.FooterNote(ModLoc.Get("ardl.uni_app.left_guide_footer"));
        }

        // ==================== TAB 1: STUDYING ====================
        private RDTableSpec WriteStudyingTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var active = save.PlayerCourses
                .Where(p => !p.Completed && p.Stage != CourseStage.NotEnrolled && p.Stage != CourseStage.Passed)
                .ToList();

            UniversityCourseConfig? pickedCourse = null;
            PlayerCourseProgress? pickedProg = null;

            foreach (var p in active)
            {
                var c = ctx.Config.GetUniversityCourse(p.CourseId);
                if (c == null) continue;
                string rowId = "course:" + c.CourseId;
                RDTableRow row = NextRow(rowId);

                float fee = ctx.University.CalculateEnrollmentTuition(c, p.StudyMode);
                string modeStr = ModLoc.Get(p.StudyMode == CourseStudyMode.Online ? "ardl.uni.mode.online" : "ardl.uni.mode.campus");
                string schedStr = UniversityService.FormatSchedule(c, p.StudyMode, k => ModLoc.Get(k));
                bool examReady = p.Stage == CourseStage.ExamToSit || p.Stage == CourseStage.RetakeToSit;
                string examStr = examReady ? ModLoc.Get("ardl.uni_app.status.exam") : "-";
                string statusStr = examReady ? ModLoc.Get("ardl.uni_app.status.exam") : ModLoc.Get("ardl.uni_app.badge.studying");

                row.Set(0, ModLoc.Get(c.NameKey));
                row.Set(1, modeStr);
                row.Set(2, schedStr);
                row.Set(3, $"{p.SessionsAttended} / {c.RequiredSessions}", p.SessionsAttended);
                row.Set(4, $"{p.HomeworkDone} / {c.RequiredSessions}", p.HomeworkDone);
                row.Set(5, $"${fee:N0}", fee);
                row.Set(6, examStr, examReady ? RDCellTone.Green : RDCellTone.Plain);
                row.Set(7, statusStr, examReady ? RDCellTone.Green : RDCellTone.Plain);

                if (_pickedRowId == rowId)
                {
                    pickedCourse = c;
                    pickedProg = p;
                }
            }

            if (!string.IsNullOrEmpty(_activeExamCourseId))
            {
                WriteExamBox(box, ctx, _activeExamCourseId!);
                return StudyingSpec;
            }

            if (pickedCourse != null && pickedProg != null)
            {
                WriteStudyingDetail(box, ctx, pickedCourse, pickedProg);
                return StudyingSpec;
            }

            _pickedRowId = null;
            WriteOverviewBox(box, ctx, "ardl.uni_app.tab.studying", "ardl.uni_app.left_intro");
            return StudyingSpec;
        }

        private void WriteStudyingDetail(RDInfoBox box, RDRuntimeContext ctx, UniversityCourseConfig c, PlayerCourseProgress prog)
        {
            var save = ctx.SaveManager.CurrentData;
            int currentDay = TimeHelper.CurrentDay;
            int dow = (int)TimeHelper.GetDayOfWeek();
            int currentHour = TimeHelper.CurrentHour;
            bool atCampus = RDUniversityCampusController.Current != null && RDUniversityCampusController.Current.IsPlayerAtCampus;
            bool nearComputer = RDUniversityCampusController.Current != null && RDUniversityCampusController.Current.IsPlayerNearHomeComputer;
            float playerEnergy = ReadPlayerEnergySafe();

            bool isStudying = prog.Stage == CourseStage.Studying;
            bool isExamStage = prog.Stage == CourseStage.ExamToSit || prog.Stage == CourseStage.RetakeToSit;
            bool inSessionNow = isStudying &&
                                prog.LastAttendedGameDay < currentDay &&
                                UniversityService.IsClassInSessionNow(c, prog.StudyMode, dow, currentHour);

            box.Title(ModLoc.Get(c.NameKey));
            string modeStr = ModLoc.Get(prog.StudyMode == CourseStudyMode.Online ? "ardl.uni.mode.online" : "ardl.uni.mode.campus");
            string placeStr = ModLoc.Get(prog.StudyMode == CourseStudyMode.Online ? "ardl.uni.loc.home_computer" : "ardl.uni_app.campus_name");
            box.Subtitle($"{modeStr} · {placeStr}");
            box.Chip(ModLoc.Get(isExamStage ? "ardl.uni_app.status.exam" : "ardl.uni_app.badge.studying"), isExamStage ? RDCellTone.Green : RDCellTone.Plain);
            box.Chip(ModLoc.Get("ardl.uni_app.badge.sessions_of", ("done", prog.SessionsAttended), ("total", c.RequiredSessions)));
            WriteNoticeIfAny(box);

            // Section 1: ชั้นเรียน
            box.SectionWords(ModLoc.Get("ardl.uni_app.sec.classes"));
            box.RowWords(ModLoc.Get("ardl.uni_app.kv.since"), ModLoc.Get("ardl.uni_app.day_num", ("day", prog.EnrolledAtGameDay)));
            float attRatio = c.RequiredSessions > 0 ? Math.Min(1f, (float)prog.SessionsAttended / c.RequiredSessions) : 1f;
            box.MeterWords(ModLoc.Get("ardl.uni_app.kv.attended"), attRatio,
                $"{prog.SessionsAttended} / {c.RequiredSessions} ({attRatio * 100f:F0}%)",
                attRatio >= 1f ? RDCellTone.Green : (attRatio >= 0.5f ? RDCellTone.Yellow : RDCellTone.Red));
            box.RowWords(ModLoc.Get("ardl.uni_app.kv.total_classes"), c.RequiredSessions.ToString());
            box.RowWords(ModLoc.Get("ardl.uni_app.col.schedule"), UniversityService.FormatSchedule(c, prog.StudyMode, k => ModLoc.Get(k)));

            // Section 2: การบ้าน
            box.SectionWords(ModLoc.Get("ardl.uni_app.sec.homework"));
            float hwRatio = c.RequiredSessions > 0 ? Math.Min(1f, (float)prog.HomeworkDone / c.RequiredSessions) : 0f;
            box.MeterWords(ModLoc.Get("ardl.uni_app.kv.hw_done"), hwRatio,
                ModLoc.Get("ardl.uni_app.kv.hw_summary", ("done", prog.HomeworkDone), ("total", c.RequiredSessions), ("assigned", prog.HomeworkAssigned)),
                prog.PendingHomework > 0 ? RDCellTone.Yellow : RDCellTone.Green);

            // Section 3: สิ่งที่คะแนนของคุณประกอบด้วย
            box.SectionWords(ModLoc.Get("ardl.uni_app.sec.score_breakdown"));
            int attPts = (int)Math.Round(10f * attRatio);
            int hwPts = (int)Math.Round(20f * hwRatio);
            box.MeterWords(ModLoc.Get("ardl.uni_app.kv.score_attend"), attPts / 10f, $"{attPts} / 10", attPts >= 10 ? RDCellTone.Green : RDCellTone.Plain);
            box.MeterWords(ModLoc.Get("ardl.uni_app.kv.score_hw"), hwPts / 20f, $"{hwPts} / 20", hwPts > 0 ? RDCellTone.Green : RDCellTone.Plain);
            box.MeterWords(ModLoc.Get("ardl.uni_app.kv.score_exam"), 0f, "0 - 70", RDCellTone.Plain);
            box.Note(ModLoc.Get("ardl.uni_app.energy_note", ("energy", Mathf.RoundToInt(playerEnergy))));

            // Section 4: การเงิน
            box.SectionWords(ModLoc.Get("ardl.uni_app.sec.finance"));
            float paidFee = ctx.University.CalculateEnrollmentTuition(c, prog.StudyMode);
            box.RowWords(ModLoc.Get("ardl.uni_app.kv.paid_fee"), $"${paidFee:N0}");

            // Section 5: การสอบ
            box.SectionWords(ModLoc.Get("ardl.uni_app.sec.exam"));
            box.Note(ModLoc.Get("ardl.uni.exam_info_line"));

            // Pinned Footer Buttons
            var captured = c;
            Transform row1 = box.ButtonRow();
            if (isStudying)
            {
                string attLabel = ModLoc.Get(prog.StudyMode == CourseStudyMode.Online ? "ardl.uni.btn.join_online_now" : "ardl.uni.btn.attend_now");
                RDInfoBox.ButtonWords(row1, RDInfoBox.Positive, attLabel, () =>
                {
                    RDUniversityCampusController.ExecuteAttendScheduledClass(ctx, captured.CourseId, atCampus, nearComputer, out var msg, out var err);
                    ShowExternalBanner(msg, err);
                }, interactable: inSessionNow);
            }
            else if (isExamStage)
            {
                string examLabel = prog.Stage == CourseStage.RetakeToSit
                    ? ModLoc.Get("ardl.uni.btn.retake_exam", ("fee", ctx.University.CalculateRetakeFee(c).ToString("N0")))
                    : ModLoc.Get("ardl.uni.btn.sit_exam");
                RDInfoBox.ButtonWords(row1, RDInfoBox.Positive, examLabel, () =>
                {
                    var check = ctx.University.ValidateCanSitExam(save, captured.CourseId, currentDay, dow, currentHour, atCampus, playerEnergy);
                    if (!check.Success)
                    {
                        ShowExternalBanner(ModLoc.Get(check.MessageKey), true);
                        return;
                    }
                    _activeExamCourseId = captured.CourseId;
                    _examAnswers = new[] { -1, -1, -1, -1, -1 };
                    _lastNotice = string.Empty;
                    _shell?.Box.ScrollToTop();
                    RefreshView();
                });
            }

            RDInfoBox.ButtonWords(row1, RDInfoBox.Additional,
                ModLoc.Get("ardl.uni.btn.do_homework_count", ("pending", prog.PendingHomework)),
                () =>
                {
                    RDUniversityCampusController.ExecuteDoHomework(ctx, captured.CourseId, nearComputer, out var msg, out var err);
                    ShowExternalBanner(msg, err);
                }, interactable: prog.PendingHomework > 0);

            Transform row2 = box.ButtonRow();
            if (isStudying)
            {
                var targetMode = prog.StudyMode == CourseStudyMode.Online ? CourseStudyMode.OnCampus : CourseStudyMode.Online;
                RDInfoBox.ButtonWords(row2, RDInfoBox.Additional,
                    ModLoc.Get(targetMode == CourseStudyMode.Online ? "ardl.uni.btn.switch_online" : "ardl.uni.btn.switch_campus"),
                    () => HandleActionResult(ctx.University.SwitchStudyMode(save, captured.CourseId, targetMode)));
            }
            RDInfoBox.ButtonWords(row2, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
            box.FooterNote(ModLoc.Get("ardl.uni_app.left_guide_footer"));
        }

        private void WriteExamBox(RDInfoBox box, RDRuntimeContext ctx, string courseId)
        {
            var course = ctx.Config.GetUniversityCourse(courseId);
            if (course == null)
            {
                _activeExamCourseId = null;
                return;
            }
            var questions = ExamQuestionBank.GetQuestionsForCourse(courseId);
            bool atCampus = RDUniversityCampusController.Current != null && RDUniversityCampusController.Current.IsPlayerAtCampus;

            box.Title(ModLoc.Get("ardl.uni.exam.paper_title", ("course", ModLoc.Get(course.NameKey))));
            box.Chip(ModLoc.Get("ardl.uni_app.status.exam"), RDCellTone.Green);
            WriteNoticeIfAny(box);

            for (int qi = 0; qi < questions.Length; qi++)
            {
                var q = questions[qi];
                int qIdx = qi;
                box.SectionWords($"{qi + 1}. {ModLoc.Get(q.QuestionKey)}");

                if (box.HasSelector)
                {
                    int currentPick = _examAnswers[qIdx] >= 0 ? _examAnswers[qIdx] + 1 : 0;
                    box.Selector(q.OptionKeys.Length + 1, currentPick,
                        idx => idx == 0 ? "—" : ModLoc.Get(q.OptionKeys[idx - 1]),
                        idx =>
                        {
                            _examAnswers[qIdx] = idx - 1;
                            RefreshView();
                        });
                }
                else
                {
                    for (int oi = 0; oi < q.OptionKeys.Length; oi++)
                    {
                        int optIdx = oi;
                        bool picked = _examAnswers[qIdx] == optIdx;
                        Transform optRow = box.ButtonRow();
                        RDInfoBox.ButtonWords(optRow, picked ? RDInfoBox.Positive : RDInfoBox.Additional,
                            (picked ? "● " : "○ ") + ModLoc.Get(q.OptionKeys[oi]),
                            () => { _examAnswers[qIdx] = optIdx; RefreshView(); });
                    }
                }
            }

            bool allAnswered = _examAnswers.All(a => a >= 0);
            Transform btns = box.ButtonRow();
            RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, ModLoc.Get("ardl.uni.exam.submit"), () =>
            {
                if (!allAnswered)
                {
                    ShowExternalBanner(ModLoc.Get("ardl.uni.exam.answer_all"), true);
                    return;
                }
                RDUniversityCampusController.ExecuteSubmitFinalExam(ctx, courseId, _examAnswers, atCampus, out var msg, out var isErr);
                _activeExamCourseId = null;
                ShowExternalBanner(msg, isErr);
            }, interactable: allAnswered);

            RDInfoBox.ButtonWords(btns, RDInfoBox.Negative, ModLoc.Get("ardl.uni.exam.cancel"), () =>
            {
                _activeExamCourseId = null;
                RefreshView();
            });
        }

        // ==================== TAB 2: GRADES ====================
        private RDTableSpec WriteGradesTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var passed = save.PlayerCourses.Where(p => p.Completed || p.Stage == CourseStage.Passed).ToList();
            UniversityCourseConfig? pickedCourse = null;
            PlayerCourseProgress? pickedProg = null;

            foreach (var p in passed)
            {
                var c = ctx.Config.GetUniversityCourse(p.CourseId);
                if (c == null) continue;
                string rowId = "grade:" + c.CourseId;
                RDTableRow row = NextRow(rowId);
                bool honours = UniversityService.IsHonoursGrade(p.Grade);
                row.Set(0, ModLoc.Get(c.NameKey));
                row.Set(1, $"{p.ExamScore}/100", p.ExamScore);
                row.Set(2, ModLoc.Get($"ardl.uni.grade.{(int)p.Grade}"), honours ? RDCellTone.Green : RDCellTone.Plain);
                row.Set(3, ModLoc.Get("ardl.uni_app.day_num", ("day", p.CompletedAtGameDay)), p.CompletedAtGameDay);

                if (_pickedRowId == rowId)
                {
                    pickedCourse = c;
                    pickedProg = p;
                }
            }

            if (pickedCourse != null && pickedProg != null)
            {
                bool honours = UniversityService.IsHonoursGrade(pickedProg.Grade);
                box.Title(ModLoc.Get(pickedCourse.NameKey));
                box.Subtitle(ModLoc.Get(GetCourseCategoryTypeKey(pickedCourse.CourseId)));
                box.Chip(ModLoc.Get("ardl.uni_app.status.passed"), RDCellTone.Green);
                box.Note(ModLoc.Get(pickedCourse.DescKey));
                box.SectionWords(ModLoc.Get("ardl.uni_app.tab.grades"));
                box.RowWords(ModLoc.Get("ardl.uni_app.col.grade"), ModLoc.Get($"ardl.uni.grade.{(int)pickedProg.Grade}"), honours ? RDCellTone.Green : RDCellTone.Plain);
                box.RowWords(ModLoc.Get("ardl.uni_app.col.score"), $"{pickedProg.ExamScore} / 100");
                box.RowWords(ModLoc.Get("ardl.uni_app.col.completed_day"), ModLoc.Get("ardl.uni_app.day_num", ("day", pickedProg.CompletedAtGameDay)));
                RDInfoBox.ButtonWords(box.ButtonRow(), RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                box.FooterNote(ModLoc.Get("ardl.uni_app.left_guide_footer"));
                return GradesSpec;
            }

            _pickedRowId = null;
            WriteOverviewBox(box, ctx, "ardl.uni_app.tab.grades", "ardl.uni_app.left_intro");
            return GradesSpec;
        }

        // ==================== TAB 3: SKILLS ====================
        private RDTableSpec WriteSkillsTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var buffs = ctx.University.GetActiveBuffs(ctx.SaveManager.CurrentData);
            var skills = new (string Id, string Label, string Val, float Key, bool Active)[]
            {
                ("sk:rp", "Research Speed (RP)", $"+{buffs.ResearchSpeedBonus * 100f:F0}%", buffs.ResearchSpeedBonus * 100f, buffs.ResearchSpeedBonus > 0f),
                ("sk:cost", ModLoc.Get("ardl.uni.buff.cost"), $"-{buffs.ResearchCostReduction * 100f:F0}%", buffs.ResearchCostReduction * 100f, buffs.ResearchCostReduction > 0f),
                ("sk:fail", ModLoc.Get("ardl.uni.buff.fail"), $"-{buffs.FailureRateReduction * 100f:F0}%", buffs.FailureRateReduction * 100f, buffs.FailureRateReduction > 0f),
                ("sk:qual", ModLoc.Get("ardl.uni.buff.quality"), $"+{buffs.QualityBonus:F0}", buffs.QualityBonus, buffs.QualityBonus > 0f),
                ("sk:mkt", "Market Confidence", $"+{buffs.MarketConfidenceBonus:F0}%", buffs.MarketConfidenceBonus, buffs.MarketConfidenceBonus > 0f),
                ("sk:hon", ModLoc.Get("ardl.uni_app.honours_label"), buffs.HonoursCount.ToString(), buffs.HonoursCount, buffs.HonoursCount > 0)
            };

            for (int i = 0; i < skills.Length; i++)
            {
                var (id, lbl, val, key, active) = skills[i];
                RDTableRow row = NextRow(id, pick: false);
                row.Set(0, lbl);
                row.Set(1, val, key, active ? RDCellTone.Green : RDCellTone.Plain);
                row.Set(2, ModLoc.Get(active ? "ardl.uni_app.skill_active" : "ardl.uni_app.skill_none"), active ? RDCellTone.Green : RDCellTone.Plain);
            }

            _pickedRowId = null;
            WriteOverviewBox(box, ctx, "ardl.uni_app.your_skills_title", "ardl.uni_app.your_skills_desc");
            return SkillsSpec;
        }

        // ==================== TAB 4: STAFF TRAINING ====================
        private RDTableSpec WriteStaffTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var courses = ctx.University.GetAllCourses();
            ResearcherData? pickedStaff = null;

            foreach (var r in save.Researchers)
            {
                string rowId = "staff:" + r.ResearcherId;
                RDTableRow row = NextRow(rowId);
                int primary = r.Skills.GetPrimarySkill(r.Role);
                string statusStr;
                RDCellTone tone;
                if (r.IsInUniversityTraining)
                {
                    var activeEnroll = save.StaffTrainings.FirstOrDefault(t => !t.Completed && t.ResearcherId == r.ResearcherId);
                    int daysLeft = activeEnroll != null ? Math.Max(1, activeEnroll.CompleteAtGameDay - TimeHelper.CurrentDay) : 1;
                    statusStr = ModLoc.Get("ardl.uni.staff_in_training", ("days", daysLeft));
                    tone = RDCellTone.Yellow;
                }
                else
                {
                    statusStr = ModLoc.Get("ardl.uni_app.status.open");
                    tone = RDCellTone.Green;
                }

                row.Set(0, r.FullName);
                row.Set(1, r.Role.ToString());
                row.Set(2, $"Primary {primary} · Research {r.Skills.Research}", primary);
                row.Set(3, statusStr, tone);

                if (_pickedRowId == rowId) pickedStaff = r;
            }

            if (pickedStaff != null && courses.Count > 0)
            {
                _staffTrainCourseIndex = Mathf.Clamp(_staffTrainCourseIndex, 0, courses.Count - 1);
                var selCourse = courses[_staffTrainCourseIndex];

                box.Title(pickedStaff.FullName);
                box.Subtitle(pickedStaff.Role.ToString());
                box.Chip(pickedStaff.IsInUniversityTraining ? ModLoc.Get("ardl.uni_app.badge.studying") : ModLoc.Get("ardl.uni_app.status.open"),
                    pickedStaff.IsInUniversityTraining ? RDCellTone.Yellow : RDCellTone.Green);
                WriteNoticeIfAny(box);

                box.SectionWords(ModLoc.Get("ardl.uni_app.tab.skills"));
                box.RowWords("Primary", pickedStaff.Skills.GetPrimarySkill(pickedStaff.Role).ToString());
                box.RowWords("Research", pickedStaff.Skills.Research.ToString());

                box.SectionWords(ModLoc.Get("ardl.uni.staff_section_title"));
                if (box.HasSelector)
                {
                    box.Selector(courses.Count, _staffTrainCourseIndex,
                        idx => ModLoc.Get(courses[idx].NameKey),
                        idx => { _staffTrainCourseIndex = idx; RefreshView(); });
                }
                box.RowWords(ModLoc.Get("ardl.uni_app.col.fee"), $"${selCourse.StaffTuition:N0}");
                box.RowWords(ModLoc.Get("ardl.uni_app.col.duration"), $"{selCourse.StaffDurationDays}d");

                var capturedStaff = pickedStaff;
                Transform btns = box.ButtonRow();
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive,
                    ModLoc.Get("ardl.uni.btn.send_staff", ("cost", selCourse.StaffTuition.ToString("N0"))),
                    () => HandleActionResult(ctx.University.EnrollStaffInCourse(save, capturedStaff.ResearcherId, selCourse.CourseId, TimeHelper.CurrentDay)),
                    interactable: !capturedStaff.IsInUniversityTraining);
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                box.FooterNote(ModLoc.Get("ardl.uni_app.left_guide_footer"));
                return StaffSpec;
            }

            _pickedRowId = null;
            WriteOverviewBox(box, ctx, "ardl.uni_app.tab.staff", "ardl.uni_app.left_intro");
            return StaffSpec;
        }

        private void WriteOverviewBox(RDInfoBox box, RDRuntimeContext ctx, string titleKey, string descKey)
        {
            var save = ctx.SaveManager.CurrentData;
            var buffs = ctx.University.GetActiveBuffs(save);
            bool atCampus = RDUniversityCampusController.Current != null && RDUniversityCampusController.Current.IsPlayerAtCampus;
            bool nearComputer = RDUniversityCampusController.Current != null && RDUniversityCampusController.Current.IsPlayerNearHomeComputer;
            float energy = ReadPlayerEnergySafe();

            box.Title(ModLoc.Get(titleKey));
            box.Note(ModLoc.Get(descKey));
            WriteNoticeIfAny(box);

            box.SectionWords(ModLoc.Get("ardl.uni_app.now_title"));
            box.RowWords(ModLoc.Get("ardl.uni.loc.university"),
                ModLoc.Get(atCampus ? "ardl.uni.loc_pill.university" : "ardl.uni.loc_pill.elsewhere"),
                atCampus ? RDCellTone.Green : RDCellTone.Plain);
            box.RowWords(ModLoc.Get("ardl.uni.loc.home_computer"),
                ModLoc.Get(nearComputer ? "ardl.uni.loc_pill.home_pc" : "ardl.uni.loc_pill.elsewhere"),
                nearComputer ? RDCellTone.Green : RDCellTone.Plain);
            box.RowWords(ModLoc.Get("ardl.uni_app.skills_owned_label"), $"{buffs.CompletedCourseCount} / {buffs.TotalCourseCount}");
            box.RowWords(ModLoc.Get("ardl.uni_app.honours_label"), buffs.HonoursCount.ToString(), buffs.HonoursCount > 0 ? RDCellTone.Green : RDCellTone.Plain);
            box.Note(ModLoc.Get("ardl.uni_app.energy_note", ("energy", Mathf.RoundToInt(energy))));

            box.FooterNote(ModLoc.Get("ardl.uni_app.left_guide_footer") + " [F9]");
        }

        private void WriteNoticeIfAny(RDInfoBox box)
        {
            if (string.IsNullOrEmpty(_lastNotice)) return;
            box.Line(_lastNotice, _lastNoticeError ? RDCellTone.Red : RDCellTone.Green);
        }

        private void HandleActionResult(ActionResult? res)
        {
            if (res == null) return;
            string msg = string.IsNullOrEmpty(res.MessageKey) ? string.Empty : ModLoc.Get(res.MessageKey);
            _lastNotice = msg;
            _lastNoticeError = !res.Success;
            ShowGameNotice(msg, !res.Success);
            _ctx?.SaveManager.SaveToCurrentGame(markGameDirty: false);
            RefreshView();
        }

        private static void ShowGameNotice(string message, bool isError)
        {
            if (string.IsNullOrEmpty(message)) return;
            try
            {
                Notifications.Show(isError ? NotificationType.Error : NotificationType.Success, message, null, 6f, null, null, false, false);
            }
            catch
            {
                // Ignore if Notifications UI is not active yet
            }
        }

        private static float ReadPlayerEnergySafe()
        {
            try { return SaveGameManager.Current != null ? SaveGameManager.Current.Energy : 100f; }
            catch { return 100f; }
        }

        private static int GetCourseCategoryTypeIndex(string courseId) => courseId switch
        {
            "rd_foundations" => 0,
            "rd_materials_proto" => 1,
            "rd_product_eng" => 1,
            "rd_market_intel" => 2,
            "rd_phd_leadership" => 3,
            _ => 0
        };

        private static string GetCourseCategoryTypeKey(string courseId) => GetCourseCategoryTypeIndex(courseId) switch
        {
            0 => "ardl.uni_app.type.foundations",
            1 => "ardl.uni_app.type.engineering",
            2 => "ardl.uni_app.type.market",
            3 => "ardl.uni_app.type.phd",
            _ => "ardl.uni_app.type.foundations"
        };
    }
}
