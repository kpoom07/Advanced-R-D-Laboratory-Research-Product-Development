#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Models;
using AdvancedRDLab.Services;
using AdvancedRDLab.UI;
using AdvancedRDLab.Utilities;
using BigAmbitions.Items;
using Helpers;
using Localizor;
using TMPro;
using UI.Notification;
using UnityEngine;
using UnityEngine.UI;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Detects when the player is physically at the University (Manhattan Business School or RLO's
    /// Hudson City University) OR near a Computer/Laptop at home, displays contextual RLO-style HUD
    /// banners for Classes, Pending Homework, and Final Exams, and executes time/energy integration.
    /// </summary>
    public sealed class RDUniversityCampusController : MonoBehaviour
    {
        public static RDUniversityCampusController? Current { get; private set; }

        private enum BannerActionKind { OpenAcademy, AttendClass, DoHomework, OpenExam }

        private RDRuntimeContext? _ctx;
        private RDLabPhoneApp? _phoneApp;
        private float _nextCheckTime;
        private float _nextDoorCacheRetryTime;
        private bool _isPlayerAtCampus;
        private bool _isPlayerNearHomeComputer;
        private bool _isInsideBuilding;
        private BannerActionKind _bannerAction = BannerActionKind.OpenAcademy;
        private string? _bannerActionCourseId;

        private readonly List<Transform> _cachedEducationDoors = new();
        private readonly List<Transform> _cachedRoomComputers = new();
        private bool _educationDoorsScanned;

        private int _lastBannerDay = -1;
        private int _lastBannerHour = -1;
        private bool _lastBannerPhoneOpen;
        private bool _bannerDirty = true;

        private Canvas? _bannerCanvas;
        private GameObject? _bannerRoot;
        private Image? _bannerBg;
        private TMP_Text? _bannerTitle;
        private TMP_Text? _bannerSubtitle;
        private TMP_Text? _bannerButtonLabel;

        public bool IsPlayerAtCampus => _isPlayerAtCampus;
        public bool IsPlayerNearHomeComputer => _isPlayerNearHomeComputer;

        public static RDUniversityCampusController Create(RDRuntimeContext context, RDLabPhoneApp? phoneApp)
        {
            var go = new GameObject("AdvancedRDLab_UniversityCampusController");
            var ctrl = go.AddComponent<RDUniversityCampusController>();
            ctrl.Initialize(context, phoneApp);
            return ctrl;
        }

        private void Initialize(RDRuntimeContext context, RDLabPhoneApp? phoneApp)
        {
            Current = this;
            _ctx = context;
            _phoneApp = phoneApp;
            LocalizorManager.OnLanguageChanged += OnLanguageChanged;
            GlobalEvents.onEnterBuildingDelayed += HandleEnterBuilding;
            GlobalEvents.onExitBuilding += HandleExitBuilding;
            if (_ctx != null)
                _ctx.SaveManager.OnDataChanged += HandleDataChanged;

            BuildCampusBannerUi();
            SetBannerVisible(false);

            // Detect if player loaded a save while already inside a building
            try
            {
                if (SaveGameManager.Current != null && !string.IsNullOrEmpty(SaveGameManager.Current.CurrentStreetName))
                {
                    _isInsideBuilding = true;
                    CacheCurrentRoomComputers();
                }
            }
            catch { }

            CacheEducationDoors();
        }

        private void OnDestroy()
        {
            LocalizorManager.OnLanguageChanged -= OnLanguageChanged;
            GlobalEvents.onEnterBuildingDelayed -= HandleEnterBuilding;
            GlobalEvents.onExitBuilding -= HandleExitBuilding;
            if (_ctx != null)
                _ctx.SaveManager.OnDataChanged -= HandleDataChanged;
            if (Current == this)
                Current = null;
        }

        private void HandleEnterBuilding(Address _)
        {
            _isInsideBuilding = true;
            CacheCurrentRoomComputers();
            if (!_educationDoorsScanned || _cachedEducationDoors.Count == 0)
                CacheEducationDoors();
            _bannerDirty = true;
            _nextCheckTime = 0f;
        }

        private void HandleExitBuilding(Address _)
        {
            _isInsideBuilding = false;
            _cachedRoomComputers.Clear();
            if (_isPlayerNearHomeComputer)
            {
                _isPlayerNearHomeComputer = false;
                _bannerDirty = true;
            }
            _nextCheckTime = 0f;
        }

        private void HandleDataChanged(RDLabSaveData _)
        {
            _bannerDirty = true;
        }

        private void OnLanguageChanged()
        {
            _bannerDirty = true;
            RefreshContextualBanner();
        }

        private void CacheEducationDoors()
        {
            _cachedEducationDoors.Clear();
            try
            {
                var doors = UnityEngine.Object.FindObjectsOfType<EducationDoorController>();
                if (doors != null)
                {
                    for (int i = 0; i < doors.Length; i++)
                    {
                        var door = doors[i];
                        if (door != null)
                            _cachedEducationDoors.Add(door.transform);
                    }
                }
                _educationDoorsScanned = _cachedEducationDoors.Count > 0;
            }
            catch { }
        }

        private void CacheCurrentRoomComputers()
        {
            _cachedRoomComputers.Clear();
            try
            {
                var items = UnityEngine.Object.FindObjectsOfType<ItemController>();
                if (items == null || items.Length == 0)
                    return;

                for (int i = 0; i < items.Length; i++)
                {
                    var item = items[i];
                    if (item == null || !item.isActiveAndEnabled || string.IsNullOrEmpty(item.itemName))
                        continue;

                    bool isComputerName = item.itemName.IndexOf("computer", StringComparison.OrdinalIgnoreCase) >= 0
                                       || item.itemName.IndexOf("laptop", StringComparison.OrdinalIgnoreCase) >= 0
                                       || item.itemName.IndexOf("workstation", StringComparison.OrdinalIgnoreCase) >= 0;

                    bool isComputerType = false;
                    if (!isComputerName)
                    {
                        var data = ItemsGetter.GetByName(item.itemName, true);
                        isComputerType = data != null && (data.type & ItemType.Computer) != 0;
                    }

                    if (isComputerType || isComputerName)
                        _cachedRoomComputers.Add(item.transform);
                }
            }
            catch { }
        }

        private void Update()
        {
            try
            {
                if (Time.unscaledTime < _nextCheckTime)
                    return;

                _nextCheckTime = Time.unscaledTime + 1.0f;

                // Lazily retry caching education doors only if none were found on startup (at most every 15s)
                if (!_educationDoorsScanned && Time.unscaledTime >= _nextDoorCacheRetryTime)
                {
                    _nextDoorCacheRetryTime = Time.unscaledTime + 15.0f;
                    CacheEducationDoors();
                }

                var playerPos = PlayerHelper.GetPosition();
                bool atCampus = DetectUniversityInteriorFast(playerPos);
                bool nearComputer = !atCampus && _isInsideBuilding && DetectHomeComputerNearbyFast(playerPos);

                bool locChanged = atCampus != _isPlayerAtCampus || nearComputer != _isPlayerNearHomeComputer;
                _isPlayerAtCampus = atCampus;
                _isPlayerNearHomeComputer = nearComputer;

                bool phoneOpen = _phoneApp != null && _phoneApp.IsOpen;
                if (locChanged && phoneOpen)
                    _phoneApp!.RefreshView();

                int day = TimeHelper.CurrentDay;
                int hour = TimeHelper.CurrentHour;
                if (locChanged || _bannerDirty || day != _lastBannerDay || hour != _lastBannerHour || phoneOpen != _lastBannerPhoneOpen)
                {
                    _lastBannerDay = day;
                    _lastBannerHour = hour;
                    _lastBannerPhoneOpen = phoneOpen;
                    _bannerDirty = false;
                    RefreshContextualBanner();
                }
            }
            catch (Exception ex)
            {
                ModLogger.DebugLog($"University location check error: {ex.Message}");
            }
        }

        private bool DetectUniversityInteriorFast(Vector3 playerPos)
        {
            const float maxDistSqr = 65f * 65f;
            for (int i = _cachedEducationDoors.Count - 1; i >= 0; i--)
            {
                var doorTf = _cachedEducationDoors[i];
                if (doorTf == null)
                {
                    _cachedEducationDoors.RemoveAt(i);
                    continue;
                }

                if (!doorTf.gameObject.activeInHierarchy)
                    continue;

                if ((playerPos - doorTf.position).sqrMagnitude <= maxDistSqr)
                    return true;
            }
            return false;
        }

        private bool DetectHomeComputerNearbyFast(Vector3 playerPos)
        {
            const float maxDistSqr = 12f * 12f;
            for (int i = _cachedRoomComputers.Count - 1; i >= 0; i--)
            {
                var tf = _cachedRoomComputers[i];
                if (tf == null)
                {
                    _cachedRoomComputers.RemoveAt(i);
                    continue;
                }

                if (!tf.gameObject.activeInHierarchy)
                    continue;

                if ((playerPos - tf.position).sqrMagnitude <= maxDistSqr)
                    return true;
            }
            return false;
        }

        private void RefreshContextualBanner()
        {
            if (_ctx == null || _bannerRoot == null || (_phoneApp != null && _phoneApp.IsOpen))
            {
                SetBannerVisible(false);
                return;
            }

            var save = _ctx.SaveManager.CurrentData;
            int day = TimeHelper.CurrentDay;
            int dow = (int)TimeHelper.GetDayOfWeek();
            int hour = TimeHelper.CurrentHour;
            var inSession = _ctx.University.GetCoursesInSessionNow(save, day, dow, hour);

            // 1. Scheduled On-Campus class ready to attend RIGHT HERE at University
            var readyCampus = inSession.FirstOrDefault(x => x.Progress.StudyMode == CourseStudyMode.OnCampus && _isPlayerAtCampus);
            if (readyCampus.Course != null)
            {
                _bannerAction = BannerActionKind.AttendClass;
                _bannerActionCourseId = readyCampus.Course.CourseId;
                SetBannerStyle(new Color(0.06f, 0.24f, 0.16f, 0.96f),
                    ModLoc.Get("ardl.uni.banner.campus_ready_title", ("course", ModLoc.Get(readyCampus.Course.NameKey))),
                    ModLoc.Get("ardl.uni.banner.campus_ready_sub", ("time", UniversityService.FormatSchedule(readyCampus.Course, CourseStudyMode.OnCampus, k => ModLoc.Get(k)))),
                    ModLoc.Get("ardl.uni.btn.attend_now"));
                SetBannerVisible(true);
                return;
            }

            // 2. Scheduled Online class ready to attend RIGHT HERE at Home Computer
            var readyOnline = inSession.FirstOrDefault(x => x.Progress.StudyMode == CourseStudyMode.Online && _isPlayerNearHomeComputer);
            if (readyOnline.Course != null)
            {
                _bannerAction = BannerActionKind.AttendClass;
                _bannerActionCourseId = readyOnline.Course.CourseId;
                SetBannerStyle(new Color(0.07f, 0.19f, 0.30f, 0.96f),
                    ModLoc.Get("ardl.uni.banner.online_ready_title", ("course", ModLoc.Get(readyOnline.Course.NameKey))),
                    ModLoc.Get("ardl.uni.banner.online_ready_sub", ("time", UniversityService.FormatSchedule(readyOnline.Course, CourseStudyMode.Online, k => ModLoc.Get(k)))),
                    ModLoc.Get("ardl.uni.btn.join_online_now"));
                SetBannerVisible(true);
                return;
            }

            // 3. Final Exam ready at University (Mon-Fri 09:00-17:00)
            if (_isPlayerAtCampus && UniversityService.IsExamWindowOpen(dow, hour))
            {
                var readyExam = _ctx.University.GetCoursesReadyForExam(save)
                    .FirstOrDefault(x => x.Progress.Stage == CourseStage.ExamToSit || x.Progress.LastExamGameDay < day);
                if (readyExam.Course != null)
                {
                    _bannerAction = BannerActionKind.OpenExam;
                    _bannerActionCourseId = readyExam.Course.CourseId;
                    SetBannerStyle(new Color(0.22f, 0.14f, 0.32f, 0.96f),
                        ModLoc.Get("ardl.uni.banner.exam_ready_title", ("course", ModLoc.Get(readyExam.Course.NameKey))),
                        ModLoc.Get("ardl.uni.banner.exam_ready_sub", ("hw", readyExam.Progress.HomeworkDone), ("total", readyExam.Course.RequiredSessions)),
                        ModLoc.Get("ardl.uni.btn.sit_exam"));
                    SetBannerVisible(true);
                    return;
                }
            }

            // 4. Pending Homework ready at Home Computer
            if (_isPlayerNearHomeComputer)
            {
                var hwCourse = _ctx.University.GetCoursesWithPendingHomework(save).FirstOrDefault();
                if (hwCourse.Course != null)
                {
                    _bannerAction = BannerActionKind.DoHomework;
                    _bannerActionCourseId = hwCourse.Course.CourseId;
                    SetBannerStyle(new Color(0.08f, 0.22f, 0.26f, 0.95f),
                        ModLoc.Get("ardl.uni.banner.hw_ready_title", ("course", ModLoc.Get(hwCourse.Course.NameKey))),
                        ModLoc.Get("ardl.uni.banner.hw_ready_sub", ("done", hwCourse.Progress.HomeworkDone), ("assigned", hwCourse.Progress.HomeworkAssigned)),
                        ModLoc.Get("ardl.uni.btn.do_homework"));
                    SetBannerVisible(true);
                    return;
                }
            }

            // 5. Class is in session NOW elsewhere -> remind player where to go
            if (inSession.Count > 0)
            {
                var first = inSession[0];
                _bannerAction = BannerActionKind.OpenAcademy;
                _bannerActionCourseId = null;
                string where = first.Progress.StudyMode == CourseStudyMode.Online
                    ? ModLoc.Get("ardl.uni.loc.home_computer")
                    : ModLoc.Get("ardl.uni.loc.university");
                SetBannerStyle(new Color(0.24f, 0.17f, 0.06f, 0.95f),
                    ModLoc.Get("ardl.uni.banner.reminder_title", ("course", ModLoc.Get(first.Course.NameKey))),
                    ModLoc.Get("ardl.uni.banner.reminder_sub", ("where", where)),
                    ModLoc.Get("ardl.uni.campus_banner.open_btn"));
                SetBannerVisible(true);
                return;
            }

            // 6. Inside University outside class/exam hours
            if (_isPlayerAtCampus)
            {
                _bannerAction = BannerActionKind.OpenAcademy;
                _bannerActionCourseId = null;
                SetBannerStyle(new Color(0.09f, 0.14f, 0.24f, 0.94f),
                    ModLoc.Get("ardl.uni.campus_banner.title"),
                    ModLoc.Get("ardl.uni.campus_banner.subtitle"),
                    ModLoc.Get("ardl.uni.campus_banner.open_btn"));
                SetBannerVisible(true);
                return;
            }

            SetBannerVisible(false);
        }

        private void SetBannerStyle(Color bgColor, string title, string subtitle, string buttonLabel)
        {
            if (_bannerBg != null && _bannerBg.color != bgColor) _bannerBg.color = bgColor;
            if (_bannerTitle != null && !string.Equals(_bannerTitle.text, title, StringComparison.Ordinal)) _bannerTitle.text = title;
            if (_bannerSubtitle != null && !string.Equals(_bannerSubtitle.text, subtitle, StringComparison.Ordinal)) _bannerSubtitle.text = subtitle;
            if (_bannerButtonLabel != null && !string.Equals(_bannerButtonLabel.text, buttonLabel, StringComparison.Ordinal)) _bannerButtonLabel.text = buttonLabel;
        }

        private void OnBannerButtonClicked()
        {
            if (_ctx == null)
                return;

            if (_bannerAction == BannerActionKind.AttendClass && !string.IsNullOrEmpty(_bannerActionCourseId))
            {
                ExecuteAttendScheduledClass(_ctx, _bannerActionCourseId!, _isPlayerAtCampus, _isPlayerNearHomeComputer, out var msg, out var isErr);
                if (_phoneApp != null)
                {
                    _phoneApp.OpenToTab(RDTab.Academy);
                    _phoneApp.ShowExternalBanner(msg, isErr);
                }
                RefreshContextualBanner();
                return;
            }

            if (_bannerAction == BannerActionKind.DoHomework && !string.IsNullOrEmpty(_bannerActionCourseId))
            {
                ExecuteDoHomework(_ctx, _bannerActionCourseId!, _isPlayerNearHomeComputer, out var msg, out var isErr);
                if (_phoneApp != null)
                {
                    _phoneApp.OpenToTab(RDTab.Academy);
                    _phoneApp.ShowExternalBanner(msg, isErr);
                }
                RefreshContextualBanner();
                return;
            }

            if (_bannerAction == BannerActionKind.OpenExam && !string.IsNullOrEmpty(_bannerActionCourseId))
            {
                _phoneApp?.OpenExamForCourse(_bannerActionCourseId!);
                return;
            }

            _phoneApp?.OpenToTab(RDTab.Academy);
        }

        private void BuildCampusBannerUi()
        {
            var font = RDLabUiFactory.GetDefaultFont();
            var canvasGo = new GameObject("ARDL_CampusBannerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            _bannerCanvas = canvasGo.GetComponent<Canvas>();
            _bannerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _bannerCanvas.sortingOrder = 85;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _bannerRoot = new GameObject("CampusBannerCard", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            _bannerRoot.transform.SetParent(canvasGo.transform, false);

            var rect = _bannerRoot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -72f);
            rect.sizeDelta = new Vector2(720f, 60f);

            _bannerBg = _bannerRoot.GetComponent<Image>();
            _bannerBg.sprite = RDLabUiFactory.GetRoundedFillSprite(12);
            _bannerBg.type = Image.Type.Sliced;
            _bannerBg.color = new Color(0.09f, 0.14f, 0.24f, 0.94f);

            var layout = _bannerRoot.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 14, 8, 8);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var textCol = new GameObject("TextCol", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            textCol.transform.SetParent(_bannerRoot.transform, false);
            var textColLe = textCol.GetComponent<LayoutElement>();
            textColLe.flexibleWidth = 1f;
            var vLayout = textCol.GetComponent<VerticalLayoutGroup>();
            vLayout.spacing = 2f;
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = true;
            vLayout.childForceExpandHeight = false;

            _bannerTitle = RDLabUiFactory.CreateText(textCol.transform, font, "", 14, FontStyle.Bold, new Color(0.95f, 0.97f, 1f, 1f));
            _bannerSubtitle = RDLabUiFactory.CreateText(textCol.transform, font, "", 11, FontStyle.Normal, new Color(0.75f, 0.90f, 0.85f, 1f));

            var btn = RDLabUiFactory.CreateButton(
                _bannerRoot.transform,
                font,
                "",
                RDLabUiFactory.AccentBlue,
                OnBannerButtonClicked,
                preferredWidth: 200f,
                preferredHeight: 36f,
                fontSize: 13);
            _bannerButtonLabel = btn.GetComponentInChildren<TMP_Text>();
        }

        private void SetBannerVisible(bool visible)
        {
            if (_bannerRoot != null && _bannerRoot.activeSelf != visible)
                _bannerRoot.SetActive(visible);
            if (_bannerCanvas != null && _bannerCanvas.enabled != visible)
                _bannerCanvas.enabled = visible;
        }

        private static void ApplyTimeAndStats(int minutes, float energyUsed, float hungerDelta)
        {
            try
            {
                var game = SaveGameManager.Current;
                if (game != null)
                {
                    game.Energy = Math.Max(0f, game.Energy - energyUsed);
                    game.Hunger = Math.Max(0f, game.Hunger - hungerDelta);
                }

                var nextTime = TimeHelper.Now().AddMinutes(minutes);
                TimeHelper.SetCurrentTime(nextTime);
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Non-fatal error applying time/energy: {ex.Message}");
            }
        }

        public static bool ExecuteAttendScheduledClass(
            RDRuntimeContext ctx,
            string courseId,
            bool atUniversity,
            bool nearHomeComputer,
            out string statusMessage,
            out bool isError)
        {
            var game = SaveGameManager.Current;
            float currentEnergy = game != null ? game.Energy : 100f;
            int currentDay = TimeHelper.CurrentDay;
            int dow = (int)TimeHelper.GetDayOfWeek();
            int currentHour = TimeHelper.CurrentHour;

            var result = ctx.University.AttendScheduledClass(
                ctx.SaveManager.CurrentData,
                courseId,
                currentDay,
                dow,
                currentHour,
                atUniversity,
                nearHomeComputer,
                currentEnergy,
                out int minutesAttended,
                out float energyUsed,
                out bool readyForExam);

            if (!result.Success)
            {
                statusMessage = ModLoc.Get(result.MessageKey);
                isError = true;
                return false;
            }

            int hours = Math.Max(1, minutesAttended / 60);
            ApplyTimeAndStats(minutesAttended, energyUsed, hours * 4f);
            ctx.SaveManager.SaveToCurrentGame(markGameDirty: true);

            var course = ctx.Config.GetUniversityCourse(courseId);
            string courseName = course != null ? ModLoc.Get(course.NameKey) : courseId;
            var prog = ctx.University.GetProgressReadOnly(ctx.SaveManager.CurrentData, courseId);

            if (readyForExam)
            {
                statusMessage = ModLoc.Get("ardl.uni.msg.ready_for_exam_detail", ("course", courseName));
                try
                {
                    Notifications.Show(
                        NotificationType.Info,
                        "ardl.uni.notif.exam_unlocked",
                        null,
                        6f,
                        "ardl_uni_exam_ready_" + courseId + "_" + currentDay,
                        null,
                        notificationSound: true,
                        trackOnSaveGame: false);
                }
                catch { }
            }
            else
            {
                statusMessage = ModLoc.Get(
                    "ardl.uni.msg.attended_detail",
                    ("course", courseName),
                    ("done", prog.SessionsAttended),
                    ("total", course?.RequiredSessions ?? 3));
            }

            isError = false;
            return true;
        }

        public static bool ExecuteDoHomework(
            RDRuntimeContext ctx,
            string courseId,
            bool nearHomeComputer,
            out string statusMessage,
            out bool isError)
        {
            var game = SaveGameManager.Current;
            float currentEnergy = game != null ? game.Energy : 100f;

            var result = ctx.University.DoHomework(
                ctx.SaveManager.CurrentData,
                courseId,
                nearHomeComputer,
                currentEnergy,
                out int minutesSpent,
                out float energyUsed);

            if (!result.Success)
            {
                statusMessage = ModLoc.Get(result.MessageKey);
                isError = true;
                return false;
            }

            ApplyTimeAndStats(minutesSpent, energyUsed, 2f);
            ctx.SaveManager.SaveToCurrentGame(markGameDirty: true);

            var course = ctx.Config.GetUniversityCourse(courseId);
            string courseName = course != null ? ModLoc.Get(course.NameKey) : courseId;
            var prog = ctx.University.GetProgressReadOnly(ctx.SaveManager.CurrentData, courseId);

            statusMessage = ModLoc.Get(
                "ardl.uni.msg.homework_done_detail",
                ("course", courseName),
                ("done", prog.HomeworkDone),
                ("total", course?.RequiredSessions ?? 3));
            isError = false;
            return true;
        }

        public static bool ExecuteSubmitFinalExam(
            RDRuntimeContext ctx,
            string courseId,
            int[] selectedAnswers,
            bool atUniversity,
            out string statusMessage,
            out bool isError)
        {
            var game = SaveGameManager.Current;
            float currentEnergy = game != null ? game.Energy : 100f;
            int currentDay = TimeHelper.CurrentDay;
            int dow = (int)TimeHelper.GetDayOfWeek();
            int currentHour = TimeHelper.CurrentHour;

            var result = ctx.University.SubmitFinalExam(
                ctx.SaveManager.CurrentData,
                courseId,
                selectedAnswers,
                currentDay,
                dow,
                currentHour,
                atUniversity,
                currentEnergy,
                out int finalScore,
                out CourseGrade grade,
                out int correctAnswers,
                out int minutesSpent,
                out float energyUsed);

            if (minutesSpent > 0)
            {
                ApplyTimeAndStats(minutesSpent, energyUsed, 8f);
                ctx.SaveManager.SaveToCurrentGame(markGameDirty: true);
            }

            var course = ctx.Config.GetUniversityCourse(courseId);
            string courseName = course != null ? ModLoc.Get(course.NameKey) : courseId;
            string gradeName = ModLoc.Get($"ardl.uni.grade.{(int)grade}");

            if (!result.Success)
            {
                if (grade == CourseGrade.Fail)
                {
                    statusMessage = ModLoc.Get(
                        "ardl.uni.msg.exam_failed_detail",
                        ("course", courseName),
                        ("score", finalScore),
                        ("correct", correctAnswers));
                }
                else
                {
                    statusMessage = ModLoc.Get(result.MessageKey);
                }
                isError = true;
                return false;
            }

            statusMessage = ModLoc.Get(
                "ardl.uni.msg.exam_passed_detail",
                ("course", courseName),
                ("grade", gradeName),
                ("score", finalScore),
                ("correct", correctAnswers));

            try
            {
                Notifications.Show(
                    NotificationType.Success,
                    "ardl.uni.notif.player_graduated",
                    null,
                    6f,
                    "ardl_uni_grad_" + courseId + "_" + currentDay,
                    null,
                    notificationSound: true,
                    trackOnSaveGame: false);
            }
            catch { }

            isError = false;
            return true;
        }
    }
}
