#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Models;
using AdvancedRDLab.Plugin;
using AdvancedRDLab.Services;
using AdvancedRDLab.Utilities;
using Localizor;
using Localizor.LanguageChangeEvent;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AdvancedRDLab.UI
{
    public enum RDTab
    {
        Dashboard = 0,
        Projects = 1,
        Laboratory = 2,
        Staff = 3,
        MarketResearch = 4,
        Catalog = 5,
        Competitors = 6,
        Finance = 7,
        Academy = 8
    }

    /// <summary>
    /// BizMan-inspired 2-column R&D Manager App UI.
    /// Left sidebar lists player-owned R&D Laboratories (just like BizMan's Business List),
    /// while the right pane displays KPI tiles, CEO Decision Events, Autonomous Projects,
    /// Timed Machine Processes, Lab Furniture/Equipment, Native Staff, Market Research, Catalog & Finance.
    /// </summary>
    public sealed class RDLabPhoneApp : MonoBehaviour
    {
        private RDRuntimeContext? _ctx;
        private Font? _font;
        private GameObject? _backdropRoot;
        private RectTransform? _windowRect;
        private RectTransform? _topPillsContainer;
        private RectTransform? _sidebarListContainer;
        private RectTransform? _sidebarFooterContainer;
        private RectTransform? _labHeaderContainer;
        private RectTransform? _navContainer;
        private RectTransform? _contentContainer;

        private Canvas? _appCanvas;
        private SmartphoneAppButton? _phoneAppButton;
        private GameObject? _phoneAppButtonGo;
        private TMP_Text? _phoneAppButtonLabel;
        private float _nextPhoneAttachAttemptTime;
        private int _phoneAttachAttempts;

        private TMP_Text? _titleText;
        private TMP_Text? _closeButtonText;
        private TMP_Text? _bannerText;
        private Image? _bannerBg;

        private RDTab _activeTab = RDTab.Dashboard;
        private int _selectedLabIndex;
        private bool _isOpen;
        private string _bannerMessage = string.Empty;
        private bool _bannerIsError;

        // UI Form state
        private int _mrCategoryIndex;
        private int _mrSegmentIndex = (int)CustomerSegment.Mainstream;
        private string _newProjectName = "Nova Prototype V1";
        private int _projCategoryIndex;
        private int _projSegmentIndex = (int)CustomerSegment.Mainstream;
        private int _projTierIndex;
        private int _staffTrainCourseIndex;
        private string? _activeExamCourseId;
        private int[] _examAnswers = new[] { -1, -1, -1, -1, -1 };
        private readonly System.Random _nameRng = new();

        public bool IsOpen => _isOpen;

        public void OpenToTab(RDTab tab)
        {
            _activeTab = tab;
            _bannerMessage = string.Empty;
            SetWindowVisible(true);
            RefreshView();
        }

        public void OpenExamForCourse(string courseId)
        {
            _activeExamCourseId = courseId;
            _examAnswers = new[] { -1, -1, -1, -1, -1 };
            OpenToTab(RDTab.Academy);
        }

        public void ShowExternalBanner(string message, bool isError)
        {
            ShowBanner(message, isError);
            RefreshView();
        }

        public static RDLabPhoneApp Create(RDRuntimeContext context)
        {
            var host = new GameObject("AdvancedRDLab_PhoneAppRoot");
            var app = host.AddComponent<RDLabPhoneApp>();
            app.Initialize(context);
            return app;
        }

        private void Initialize(RDRuntimeContext context)
        {
            _ctx = context;
            _font = RDLabUiFactory.GetDefaultFont();
            _ctx.SaveManager.OnDataChanged += HandleDataChanged;
            LocalizorManager.OnLanguageChanged += HandleLanguageChanged;

            BuildBizManShell();
            SetWindowVisible(false);
            RefreshView();
        }

        private void Update()
        {
            try
            {
                if (_phoneAppButtonGo == null && _phoneAttachAttempts < 15 && Time.unscaledTime >= _nextPhoneAttachAttemptTime)
                {
                    _phoneAttachAttempts++;
                    float delay = Mathf.Min(10.0f, 1.0f * (1 << Math.Min(_phoneAttachAttempts - 1, 3)));
                    _nextPhoneAttachAttemptTime = Time.unscaledTime + delay;
                    TryAttachSmartphoneAppButton();
                }

                var keyboard = Keyboard.current;
                if (keyboard == null)
                    return;

                if (keyboard.f8Key.wasPressedThisFrame)
                {
                    if (!GameManager.ShouldBlockKeyboardShortcuts() && !GameManager.HasInputSelected())
                        ToggleWindow();
                }
                else if (_isOpen && keyboard.escapeKey.wasPressedThisFrame && !GameManager.HasInputSelected())
                {
                    SetWindowVisible(false);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("Error in RDLabPhoneApp.Update", ex);
            }
        }

        private void OnDestroy()
        {
            if (_ctx != null)
                _ctx.SaveManager.OnDataChanged -= HandleDataChanged;

            LocalizorManager.OnLanguageChanged -= HandleLanguageChanged;

            if (_phoneAppButtonGo != null)
            {
                Destroy(_phoneAppButtonGo);
                _phoneAppButtonGo = null;
                _phoneAppButton = null;
            }
        }

        private void TryAttachSmartphoneAppButton()
        {
            try
            {
                var smartphone = UnityEngine.Object.FindObjectOfType<SmartphoneUI>(true);
                if (smartphone == null || smartphone.appButtons == null || smartphone.appButtons.Count == 0)
                    return;

                if (!smartphone.appButtons.TryGetValue(AppName.BizMan, out var templateBtn) || templateBtn == null)
                    templateBtn = smartphone.appButtons.Values.FirstOrDefault(b => b != null);

                if (templateBtn == null || templateBtn.transform.parent == null)
                    return;

                var existing = templateBtn.transform.parent.Find("ARDL_SmartphoneAppButton");
                if (existing != null)
                    Destroy(existing.gameObject);

                var clonedGo = UnityEngine.Object.Instantiate(templateBtn.gameObject, templateBtn.transform.parent, false);
                clonedGo.name = "ARDL_SmartphoneAppButton";
                clonedGo.SetActive(true);

                foreach (var locComp in clonedGo.GetComponentsInChildren<TextLocalizationComponent>(true))
                    locComp.enabled = false;

                _phoneAppButtonLabel = clonedGo.GetComponentInChildren<TMP_Text>(true);
                if (_phoneAppButtonLabel != null)
                    _phoneAppButtonLabel.text = ModLoc.Get("ardl.app.title");

                var labSprite = RDIconGenerator.GetOrCreateLabFlaskSprite();
                foreach (var img in clonedGo.GetComponentsInChildren<Image>(true))
                {
                    if (img.gameObject.name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        img.sprite = labSprite;
                        img.color = RDLabUiFactory.AccentCyan;
                    }
                }

                var btn = clonedGo.GetComponent<Button>() ?? clonedGo.GetComponentInChildren<Button>(true);
                if (btn != null)
                {
                    btn.onClick = new Button.ButtonClickedEvent();
                    btn.onClick.AddListener(ToggleWindow);
                }

                _phoneAppButtonGo = clonedGo;
                _phoneAppButton = clonedGo.GetComponent<SmartphoneAppButton>();
                UpdatePhoneBadge();
                ModLogger.Info("Attached 'R&D Manager' app icon into SmartphoneUI.");
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to attach SmartphoneUI app button: {ex.Message}");
            }
        }

        private void UpdatePhoneBadge()
        {
            if (_phoneAppButton == null || _ctx == null)
                return;

            try
            {
                int pending = _ctx.SaveManager.CurrentData.PendingDecisions.Count(d => !d.Resolved);
                _phoneAppButton.UpdateBadgeCount(pending);
            }
            catch { }
        }

        public void ToggleWindow() => SetWindowVisible(!_isOpen);

        public void SetWindowVisible(bool visible)
        {
            _isOpen = visible;
            if (_appCanvas != null && _appCanvas.enabled != visible)
                _appCanvas.enabled = visible;
            if (_backdropRoot != null)
                _backdropRoot.SetActive(visible);

            if (visible && _ctx != null)
            {
                _ctx.LabManager.SyncWithNativeWorld(
                    _ctx.SaveManager.CurrentData,
                    TimeHelper.CurrentDay,
                    ModSettingsState.RequireEquipmentForLab,
                    ModSettingsState.RequireShiftForActiveStaff);
                RefreshView();
            }
        }

        public void ShowBanner(string message, bool isError = false)
        {
            _bannerMessage = message;
            _bannerIsError = isError;
            if (_isOpen)
                UpdateBannerVisual();
        }

        private void HandleDataChanged(RDLabSaveData _)
        {
            UpdatePhoneBadge();
            if (_isOpen)
                RefreshView();
        }

        private void HandleLanguageChanged() => RefreshView();

        private LaboratoryData? GetSelectedLab(RDRuntimeContext ctx)
        {
            var labs = ctx.LabManager.GetActiveLabs(ctx.SaveManager.CurrentData);
            if (labs.Count == 0)
                return null;

            if (_selectedLabIndex >= labs.Count)
                _selectedLabIndex = 0;

            return labs[_selectedLabIndex];
        }

        // ---------------- BUILD MODERN DARK-NAVY 2-COLUMN SHELL ----------------
        private void BuildBizManShell()
        {
            _appCanvas = gameObject.AddComponent<Canvas>();
            _appCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _appCanvas.sortingOrder = 500;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // Full-screen dim backdrop
            _backdropRoot = RDLabUiFactory.CreatePanel("RDLab_Backdrop", transform, RDLabUiFactory.BgBackdrop);
            RDLabUiFactory.StretchFull(_backdropRoot.GetComponent<RectTransform>());

            // Main Rounded Dark-Navy Window (1240 x 770)
            var winGo = RDLabUiFactory.CreateRoundedPanel("RDLab_BizManWindow", _backdropRoot.transform, RDLabUiFactory.BgWindow, RDLabUiFactory.BorderSubtle, radius: 14);
            var winRect = winGo.GetComponent<RectTransform>();
            winRect.anchorMin = new Vector2(0.5f, 0.5f);
            winRect.anchorMax = new Vector2(0.5f, 0.5f);
            winRect.pivot = new Vector2(0.5f, 0.5f);
            winRect.anchoredPosition = Vector2.zero;
            winRect.sizeDelta = new Vector2(1240f, 770f);
            _windowRect = winRect;

            var winVlg = winGo.AddComponent<VerticalLayoutGroup>();
            winVlg.padding = new RectOffset(0, 0, 0, 0);
            winVlg.spacing = 0f;
            winVlg.childControlWidth = true;
            winVlg.childControlHeight = true;
            winVlg.childForceExpandWidth = true;
            winVlg.childForceExpandHeight = false;

            // 1. Top App Bar (58px, strictly fixed height)
            var topBar = RDLabUiFactory.CreatePanel("TopBar", winGo.transform, RDLabUiFactory.BgTopBar);
            var topLe = topBar.AddComponent<LayoutElement>();
            topLe.preferredHeight = 58f;
            topLe.minHeight = 58f;
            topLe.flexibleHeight = 0f;
            var topHlg = topBar.AddComponent<HorizontalLayoutGroup>();
            topHlg.padding = new RectOffset(22, 18, 0, 0);
            topHlg.spacing = 10f;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;
            topHlg.childForceExpandHeight = false;
            topHlg.childAlignment = TextAnchor.MiddleLeft;

            RDLabUiFactory.CreateIcon(topBar.transform, RDIconGenerator.GetOrCreateLabFlaskSprite(), RDLabUiFactory.AccentCyan, 26f);
            _titleText = RDLabUiFactory.CreateText(topBar.transform, _font, "R&D Manager", 20, FontStyle.Bold, RDLabUiFactory.TextPrimary, TextAnchor.MiddleLeft, flexibleWidth: 1f, preferredHeight: 34f);

            var pillsGo = RDLabUiFactory.CreateHorizontalRow(topBar.transform, "TopPills", spacing: 8f, preferredHeight: 30f);
            var pillsHlg = pillsGo.GetComponent<HorizontalLayoutGroup>();
            pillsHlg.childAlignment = TextAnchor.MiddleRight;
            var pillsLe = pillsGo.GetComponent<LayoutElement>();
            pillsLe.flexibleWidth = 0f;
            pillsLe.flexibleHeight = 0f;
            _topPillsContainer = pillsGo.GetComponent<RectTransform>();

            var closeBtn = RDLabUiFactory.CreateButton(topBar.transform, _font, "✕", RDLabUiFactory.AccentRed, () => SetWindowVisible(false), preferredWidth: 36f, preferredHeight: 34f, fontSize: 15, radius: 9);
            _closeButtonText = closeBtn.GetComponentInChildren<TMP_Text>();

            RDLabUiFactory.CreateDivider(winGo.transform, 1f);

            // 2. Main 2-Column Split Body
            var bodyGo = new GameObject("SplitBody");
            bodyGo.transform.SetParent(winGo.transform, false);
            var bodyLe = bodyGo.AddComponent<LayoutElement>();
            bodyLe.flexibleWidth = 1f;
            bodyLe.flexibleHeight = 1f;
            var bodyHlg = bodyGo.AddComponent<HorizontalLayoutGroup>();
            bodyHlg.spacing = 0f;
            bodyHlg.childControlWidth = true;
            bodyHlg.childControlHeight = true;
            bodyHlg.childForceExpandWidth = false;
            bodyHlg.childForceExpandHeight = true;

            // LEFT SIDEBAR (276px)
            var sidebar = RDLabUiFactory.CreatePanel("LeftSidebar", bodyGo.transform, RDLabUiFactory.BgSidebar);
            var sideLe = sidebar.AddComponent<LayoutElement>();
            sideLe.preferredWidth = 276f;
            sideLe.minWidth = 276f;
            sideLe.flexibleWidth = 0f;
            sideLe.flexibleHeight = 1f;
            var sideVlg = sidebar.AddComponent<VerticalLayoutGroup>();
            sideVlg.padding = new RectOffset(16, 16, 18, 16);
            sideVlg.spacing = 12f;
            sideVlg.childControlWidth = true;
            sideVlg.childControlHeight = true;
            sideVlg.childForceExpandWidth = true;
            sideVlg.childForceExpandHeight = false;

            var sideHeader = RDLabUiFactory.CreateHorizontalRow(sidebar.transform, "SidebarHeader", 8f, 34f);
            RDLabUiFactory.CreateText(sideHeader.transform, _font, "R&D Labs", 15, FontStyle.Bold, RDLabUiFactory.TextGold, flexibleWidth: 1f, preferredHeight: 28f);
            RDLabUiFactory.CreateButton(sideHeader.transform, _font, "↻", RDLabUiFactory.BgPillDark, () =>
            {
                if (_ctx != null)
                {
                    _ctx.LabManager.SyncWithNativeWorld(_ctx.SaveManager.CurrentData, TimeHelper.CurrentDay, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireShiftForActiveStaff);
                    RefreshView();
                }
            }, preferredWidth: 34f, preferredHeight: 32f, fontSize: 15, textColor: RDLabUiFactory.TextMuted, borderColor: RDLabUiFactory.BorderLight, radius: 8);

            var (_, sideListContent) = RDLabUiFactory.CreateScrollView(sidebar.transform, padding: 0);
            _sidebarListContainer = sideListContent;

            var sideFooter = RDLabUiFactory.CreateRoundedPanel("SidebarFooter", sidebar.transform, RDLabUiFactory.BgNav, RDLabUiFactory.BorderSubtle, radius: 11);
            var footLe = sideFooter.AddComponent<LayoutElement>();
            footLe.flexibleWidth = 1f;
            footLe.flexibleHeight = 0f;
            var footVlg = sideFooter.AddComponent<VerticalLayoutGroup>();
            footVlg.padding = new RectOffset(14, 14, 12, 12);
            footVlg.spacing = 6f;
            footVlg.childControlWidth = true;
            footVlg.childControlHeight = true;
            footVlg.childForceExpandWidth = true;
            footVlg.childForceExpandHeight = false;
            _sidebarFooterContainer = sideFooter.GetComponent<RectTransform>();

            // Vertical divider between sidebar and right workspace
            var vDiv = RDLabUiFactory.CreatePanel("VDivider", bodyGo.transform, RDLabUiFactory.DividerColor);
            var vDivLe = vDiv.AddComponent<LayoutElement>();
            vDivLe.preferredWidth = 1f;
            vDivLe.minWidth = 1f;
            vDivLe.flexibleWidth = 0f;

            // RIGHT WORKSPACE
            var rightPane = new GameObject("RightWorkspace");
            rightPane.transform.SetParent(bodyGo.transform, false);
            var rightLe = rightPane.AddComponent<LayoutElement>();
            rightLe.flexibleWidth = 1f;
            rightLe.flexibleHeight = 1f;
            var rightVlg = rightPane.AddComponent<VerticalLayoutGroup>();
            rightVlg.padding = new RectOffset(24, 24, 20, 14);
            rightVlg.spacing = 14f;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandWidth = true;
            rightVlg.childForceExpandHeight = false;

            // Lab Header Block (strictly content height, no ContentSizeFitter conflict)
            var labHeaderGo = new GameObject("LabHeaderBlock");
            labHeaderGo.transform.SetParent(rightPane.transform, false);
            var lhLe = labHeaderGo.AddComponent<LayoutElement>();
            lhLe.flexibleWidth = 1f;
            lhLe.flexibleHeight = 0f;
            var lhVlg = labHeaderGo.AddComponent<VerticalLayoutGroup>();
            lhVlg.padding = new RectOffset(0, 0, 0, 0);
            lhVlg.spacing = 8f;
            lhVlg.childControlWidth = true;
            lhVlg.childControlHeight = true;
            lhVlg.childForceExpandWidth = true;
            lhVlg.childForceExpandHeight = false;
            _labHeaderContainer = labHeaderGo.GetComponent<RectTransform>();

            // Segmented Pill Tab Bar Wrapper (strictly 44px height)
            var navWrapper = RDLabUiFactory.CreateHorizontalRow(rightPane.transform, "NavWrapper", 0f, 44f);
            var navPillBox = RDLabUiFactory.CreateRoundedPanel("SegmentedNavPill", navWrapper.transform, RDLabUiFactory.BgNav, RDLabUiFactory.BorderSubtle, radius: 11);
            var navHlg = navPillBox.AddComponent<HorizontalLayoutGroup>();
            navHlg.padding = new RectOffset(5, 5, 4, 4);
            navHlg.spacing = 4f;
            navHlg.childControlWidth = true;
            navHlg.childControlHeight = true;
            navHlg.childForceExpandWidth = false;
            navHlg.childForceExpandHeight = false;
            navHlg.childAlignment = TextAnchor.MiddleLeft;
            var navBoxLe = navPillBox.AddComponent<LayoutElement>();
            navBoxLe.preferredHeight = 44f;
            navBoxLe.minHeight = 44f;
            navBoxLe.flexibleWidth = 0f;
            navBoxLe.flexibleHeight = 0f;
            _navContainer = navPillBox.GetComponent<RectTransform>();

            // Feedback Banner
            var bannerGo = RDLabUiFactory.CreateRoundedPanel("Banner", rightPane.transform, RDLabUiFactory.AccentGreenDark, RDLabUiFactory.BorderGreen, radius: 8);
            var bannerLe = bannerGo.AddComponent<LayoutElement>();
            bannerLe.preferredHeight = 32f;
            bannerLe.minHeight = 32f;
            bannerLe.flexibleHeight = 0f;
            _bannerBg = bannerGo.GetComponent<Image>();
            _bannerText = RDLabUiFactory.CreateText(bannerGo.transform, _font, "", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            RDLabUiFactory.StretchFull(_bannerText.rectTransform);
            bannerGo.SetActive(false);

            // Scrollable Content Area
            var (_, contentRect) = RDLabUiFactory.CreateScrollView(rightPane.transform, padding: 2);
            _contentContainer = contentRect;
        }

        public void RefreshView()
        {
            if (_ctx == null)
                return;

            if (_phoneAppButtonLabel != null) _phoneAppButtonLabel.text = ModLoc.Get("ardl.app.title");
            UpdatePhoneBadge();

            // Skip rebuilding hundreds of hidden UI objects while the phone app window is closed.
            if (!_isOpen)
                return;

            if (_titleText != null) _titleText.text = ModLoc.Get("ardl.app.title");
            if (_closeButtonText != null) _closeButtonText.text = "✕";

            if (_topPillsContainer != null)
            {
                ClearChildren(_topPillsContainer);
                var compat = _ctx.WorldAdapter.GetCompatibilityInfo();
                string compatLabel = ModLoc.Get(compat.StatusSummaryKey, ("ver", compat.RLOVersion));
                RDLabUiFactory.CreatePill(_topPillsContainer, _font, compatLabel, RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, RDLabUiFactory.TextMuted, fontSize: 12, height: 30f, paddingH: 14, radius: 15);
                RDLabUiFactory.CreatePill(_topPillsContainer, _font, ModLoc.Get("ardl.phase0.game_day", ("day", TimeHelper.CurrentDay)), RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, RDLabUiFactory.TextSecondary, fontSize: 12, height: 30f, paddingH: 14, radius: 15);
                RDLabUiFactory.CreatePill(_topPillsContainer, _font, $"${_ctx.Economy.GetPlayerMoney():N0}", RDLabUiFactory.BgPillGreen, RDLabUiFactory.BorderGreen, RDLabUiFactory.TextSuccess, fontSize: 13, height: 30f, paddingH: 14, radius: 15, style: FontStyle.Bold);
            }

            UpdateBannerVisual();
            RebuildSidebar();
            RebuildLabHeader();
            RebuildNavBar();
            RebuildActiveTab();

            if (_windowRect != null && _isOpen)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(_windowRect);
            }
        }

        private void UpdateBannerVisual()
        {
            if (_bannerBg == null || _bannerText == null)
                return;

            bool hasMsg = !string.IsNullOrEmpty(_bannerMessage);
            _bannerBg.gameObject.SetActive(hasMsg);
            if (hasMsg)
            {
                _bannerBg.color = _bannerIsError ? RDLabUiFactory.AccentRed : RDLabUiFactory.AccentGreenDark;
                _bannerText.text = _bannerMessage;
            }
        }

        private void RebuildSidebar()
        {
            if (_sidebarListContainer == null || _sidebarFooterContainer == null || _ctx == null)
                return;

            ClearChildren(_sidebarListContainer);
            ClearChildren(_sidebarFooterContainer);

            var save = _ctx.SaveManager.CurrentData;
            var labs = _ctx.LabManager.GetActiveLabs(save);

            if (labs.Count == 0)
            {
                var empty = RDLabUiFactory.CreateCard(_sidebarListContainer, "NoLabsSide", RDLabUiFactory.BgCardDark, padding: 12, spacing: 4f, radius: 10);
                RDLabUiFactory.CreateText(empty.transform, _font, ModLoc.Get("ardl.dashboard.no_lab_title"), 13, FontStyle.Bold, RDLabUiFactory.TextWarn);
            }
            else
            {
                for (int i = 0; i < labs.Count; i++)
                {
                    int idx = i;
                    var lab = labs[i];
                    bool selected = idx == _selectedLabIndex;
                    var cardBg = selected ? RDLabUiFactory.BgCardSelected : RDLabUiFactory.BgCard;
                    var cardBorder = selected ? RDLabUiFactory.BorderBlue : RDLabUiFactory.BorderSubtle;
                    var itemCard = RDLabUiFactory.CreateCard(_sidebarListContainer, "SideLab_" + lab.LabId, cardBg, padding: 14, spacing: 4f, border: cardBorder, radius: 10);

                    var btn = itemCard.AddComponent<Button>();
                    btn.targetGraphic = itemCard.GetComponent<Image>();
                    btn.onClick.AddListener(() =>
                    {
                        _selectedLabIndex = idx;
                        RefreshView();
                    });

                    RDLabUiFactory.CreateText(itemCard.transform, _font, lab.DisplayName, 14, FontStyle.Bold, RDLabUiFactory.TextPrimary);
                    RDLabUiFactory.CreateText(itemCard.transform, _font, lab.PropertyReference.Replace("|", " "), 11, color: RDLabUiFactory.TextMuted);

                    var statusColor = lab.Status == LabStatus.Operational ? RDLabUiFactory.TextSuccess
                        : (lab.Status == LabStatus.Suspended ? RDLabUiFactory.TextDanger : RDLabUiFactory.TextWarn);
                    int activeProj = _ctx.ProjectManager.GetActiveProjects(save, lab.LabId).Count;
                    int staffCnt = _ctx.LabManager.GetActiveLabStaff(save, lab.LabId, ModSettingsState.RequireShiftForActiveStaff).Count;
                    RDLabUiFactory.CreateText(itemCard.transform, _font, $"●  {LocalizeLabStatus(lab.Status)} · {activeProj}P / {staffCnt}S", 12, FontStyle.Bold, statusColor);
                }
            }

            // Bottom Overview Summary card (matches mockup 2-column rows)
            int pendingDec = save.PendingDecisions.Count(d => !d.Resolved);
            int activeMachines = save.ActiveMachineProcesses.Count(m => !m.Completed);
            float totalInvest = save.FinanceLedger.Sum(f => f.Amount);

            RDLabUiFactory.CreateText(_sidebarFooterContainer, _font, ModLoc.Get("ardl.sidebar.summary"), 12, FontStyle.Normal, RDLabUiFactory.TextMuted);
            RDLabUiFactory.CreateKeyValueRow(_sidebarFooterContainer, _font, ModLoc.Get("ardl.dashboard.products_completed"), save.Products.Count.ToString(), RDLabUiFactory.TextSuccess, 12);
            RDLabUiFactory.CreateKeyValueRow(_sidebarFooterContainer, _font, "CEO Decisions", pendingDec.ToString(), pendingDec > 0 ? RDLabUiFactory.TextGold : RDLabUiFactory.TextPrimary, 12);
            RDLabUiFactory.CreateKeyValueRow(_sidebarFooterContainer, _font, "Machines", activeMachines.ToString(), activeMachines > 0 ? RDLabUiFactory.AccentCyan : RDLabUiFactory.TextPrimary, 12);
            RDLabUiFactory.CreateDivider(_sidebarFooterContainer, 1f);
            RDLabUiFactory.CreateKeyValueRow(_sidebarFooterContainer, _font, ModLoc.Get("ardl.dashboard.total_investment"), $"${totalInvest:N0}", RDLabUiFactory.TextPrimary, 12);
        }

        private void RebuildLabHeader()
        {
            if (_labHeaderContainer == null || _ctx == null)
                return;

            ClearChildren(_labHeaderContainer);
            var lab = GetSelectedLab(_ctx);

            if (lab == null)
            {
                RDLabUiFactory.CreateText(_labHeaderContainer, _font, ModLoc.Get("ardl.dashboard.no_lab_title"), 20, FontStyle.Bold, RDLabUiFactory.TextGold);
                return;
            }

            var tierCfg = _ctx.Config.GetLabTier(lab.Tier);
            bool workingNow = _ctx.LabManager.IsLabActivelyStaffedNow(lab, TimeHelper.CurrentHour, ModSettingsState.RequireShiftForActiveStaff);

            var topRow = RDLabUiFactory.CreateHorizontalRow(_labHeaderContainer, "HeaderTop", 12f, 34f);
            string titleRich = $"<b>{lab.DisplayName}</b>  <color=#94A3B8>— {ModLoc.Get(tierCfg.NameKey)}</color>";
            RDLabUiFactory.CreateText(topRow.transform, _font, titleRich, 22, FontStyle.Normal, RDLabUiFactory.TextPrimary, flexibleWidth: 1f);

            var statusFill = lab.Status == LabStatus.Operational ? RDLabUiFactory.BgPillGreen
                : (lab.Status == LabStatus.Suspended ? RDLabUiFactory.BgPillRed : RDLabUiFactory.BgPillAmber);
            var statusBorder = lab.Status == LabStatus.Operational ? RDLabUiFactory.BorderGreen
                : (lab.Status == LabStatus.Suspended ? RDLabUiFactory.BorderRed : RDLabUiFactory.BorderAmber);
            var statusText = lab.Status == LabStatus.Operational ? RDLabUiFactory.TextSuccess
                : (lab.Status == LabStatus.Suspended ? RDLabUiFactory.TextDanger : RDLabUiFactory.TextWarn);

            RDLabUiFactory.CreatePill(topRow.transform, _font, LocalizeLabStatus(lab.Status), statusFill, statusBorder, statusText, fontSize: 12, height: 30f, paddingH: 14, radius: 15, style: FontStyle.Bold);

            // Second row: 3 sleek rounded metadata pills
            var metaRow = RDLabUiFactory.CreateHorizontalRow(_labHeaderContainer, "HeaderMetaPills", 8f, 28f);
            RDLabUiFactory.CreatePill(metaRow.transform, _font, lab.PropertyReference.Replace("|", " "), RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, RDLabUiFactory.TextMuted, fontSize: 12, height: 28f, paddingH: 12, radius: 8);
            RDLabUiFactory.CreatePill(metaRow.transform, _font, $"{ModLoc.Get("ardl.lab.upkeep")} ${tierCfg.DailyUpkeep:N0}/day", RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, RDLabUiFactory.TextMuted, fontSize: 12, height: 28f, paddingH: 12, radius: 8);
            RDLabUiFactory.CreatePill(
                metaRow.transform,
                _font,
                workingNow ? ModLoc.Get("ardl.status.working_now") : ModLoc.Get("ardl.status.off_hours"),
                workingNow ? RDLabUiFactory.BgPillGreen : RDLabUiFactory.BgPillDark,
                workingNow ? RDLabUiFactory.BorderGreen : RDLabUiFactory.BorderLight,
                workingNow ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextMuted,
                fontSize: 12,
                height: 28f,
                paddingH: 12,
                radius: 8,
                style: workingNow ? FontStyle.Bold : FontStyle.Normal);
        }

        private void RebuildNavBar()
        {
            if (_navContainer == null)
                return;

            ClearChildren(_navContainer);
            var tabs = new (RDTab Tab, string Key)[]
            {
                (RDTab.Dashboard, "ardl.nav.dashboard"),
                (RDTab.Projects, "ardl.nav.projects"),
                (RDTab.Laboratory, "ardl.nav.lab"),
                (RDTab.Staff, "ardl.nav.staff"),
                (RDTab.Academy, "ardl.nav.academy"),
                (RDTab.MarketResearch, "ardl.nav.market"),
                (RDTab.Catalog, "ardl.nav.catalog"),
                (RDTab.Competitors, "ardl.nav.competitors"),
                (RDTab.Finance, "ardl.nav.finance"),
            };

            foreach (var (tab, key) in tabs)
            {
                var captured = tab;
                bool active = _activeTab == tab;
                var bg = active ? RDLabUiFactory.AccentBlue : Color.clear;
                var txtCol = active ? Color.white : RDLabUiFactory.TextMuted;
                string label = ModLoc.Get(key);
                float estWidth = Mathf.Clamp(label.Length * 7.6f + 18f, 64f, 106f);

                RDLabUiFactory.CreateButton(_navContainer, _font, label, bg, () =>
                {
                    _activeTab = captured;
                    _bannerMessage = string.Empty;
                    RefreshView();
                }, preferredWidth: estWidth, preferredHeight: 36f, fontSize: 13, textColor: txtCol, radius: 8);
            }
        }

        private void RebuildActiveTab()
        {
            if (_contentContainer == null || _ctx == null)
                return;

            ClearChildren(_contentContainer);

            switch (_activeTab)
            {
                case RDTab.Dashboard: BuildDashboardTab(_contentContainer, _ctx); break;
                case RDTab.Projects: BuildProjectsTab(_contentContainer, _ctx); break;
                case RDTab.Laboratory: BuildLaboratoryTab(_contentContainer, _ctx); break;
                case RDTab.Staff: BuildStaffTab(_contentContainer, _ctx); break;
                case RDTab.MarketResearch: BuildMarketResearchTab(_contentContainer, _ctx); break;
                case RDTab.Catalog: BuildCatalogTab(_contentContainer, _ctx); break;
                case RDTab.Competitors: BuildCompetitorsTab(_contentContainer, _ctx); break;
                case RDTab.Finance: BuildFinanceTab(_contentContainer, _ctx); break;
                case RDTab.Academy: BuildAcademyTab(_contentContainer, _ctx); break;
            }
        }

        private void BuildNoLabGuidanceCard(Transform root)
        {
            var card = RDLabUiFactory.CreateCard(root, "NoLabGuidance");
            RDLabUiFactory.CreateText(card.transform, _font, ModLoc.Get("ardl.dashboard.no_lab_title"), 17, FontStyle.Bold, RDLabUiFactory.TextGold);
            RDLabUiFactory.CreateText(card.transform, _font, ModLoc.Get("ardl.dashboard.no_lab_native_guide"), 14, FontStyle.Normal, RDLabUiFactory.TextPrimary);
            RDLabUiFactory.CreateButton(card.transform, _font, ModLoc.Get("ardl.lab.action.rescan"), RDLabUiFactory.AccentBlue, () =>
            {
                if (_ctx != null)
                {
                    _ctx.LabManager.SyncWithNativeWorld(_ctx.SaveManager.CurrentData, TimeHelper.CurrentDay, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireShiftForActiveStaff);
                    RefreshView();
                }
            }, preferredWidth: 240f, preferredHeight: 36f);
        }

        // ---------------- PENDING CEO DECISION EVENTS ----------------
        private void BuildPendingDecisionsSection(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var pending = save.PendingDecisions.Where(d => !d.Resolved).ToList();
            if (pending.Count == 0)
                return;

            var card = RDLabUiFactory.CreateCard(root, "PendingDecisionsCard", new Color(0.22f, 0.17f, 0.08f, 1f));
            RDLabUiFactory.CreateText(card.transform, _font, ModLoc.Get("ardl.dec.section_title", ("count", pending.Count)), 16, FontStyle.Bold, RDLabUiFactory.TextGold);

            foreach (var ev in pending)
            {
                var sub = RDLabUiFactory.CreateCard(card.transform, "Dec_" + ev.EventId, RDLabUiFactory.BgCardDark, padding: 10, spacing: 6f);
                RDLabUiFactory.CreateText(sub.transform, _font, $"[Day {ev.GameDay}] {ev.ProductName} — {ModLoc.Get(ev.TitleKey)}", 15, FontStyle.Bold, RDLabUiFactory.TextPrimary);
                RDLabUiFactory.CreateText(sub.transform, _font, ModLoc.Get(ev.DescriptionKey), 13, color: RDLabUiFactory.TextMuted);

                var btnRow = RDLabUiFactory.CreateHorizontalRow(sub.transform, "Choices", 8f, 34f);
                foreach (var choice in ev.Choices)
                {
                    var evId = ev.EventId;
                    var chId = choice.ChoiceId;
                    string costStr = choice.Cost > 0f ? $" (${choice.Cost:N0})" : string.Empty;
                    var color = choice.LaunchImmediately
                        ? RDLabUiFactory.AccentGreen
                        : (choice.Cost > 0f ? RDLabUiFactory.AccentBlue : RDLabUiFactory.AccentMuted);

                    RDLabUiFactory.CreateButton(btnRow.transform, _font, ModLoc.Get(choice.LabelKey) + costStr, color, () =>
                    {
                        var res = ctx.ProjectManager.ResolveDecision(save, evId, chId, TimeHelper.CurrentDay);
                        HandleActionResult(res);
                    }, preferredHeight: 32f, fontSize: 12);
                }
            }
        }

        // ---------------- TAB 1: OVERVIEW (BIZMAN KPI TILES + ACTIVE PROJECTS) ----------------
        private void BuildDashboardTab(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            BuildPendingDecisionsSection(root, ctx);
            var lab = GetSelectedLab(ctx);
            if (lab == null)
            {
                BuildNoLabGuidanceCard(root);
                return;
            }

            var allStaff = ctx.LabManager.GetLabStaff(save, lab.LabId);
            var activeStaff = ctx.LabManager.GetActiveLabStaff(save, lab.LabId, ModSettingsState.RequireShiftForActiveStaff);
            var activeProjects = ctx.ProjectManager.GetActiveProjects(save, lab.LabId);
            var tierCfg = ctx.Config.GetLabTier(lab.Tier);

            // 4 KPI Metric Tiles Row (BizMan Overview style)
            var kpiRow = RDLabUiFactory.CreateHorizontalRow(root, "KpiRow", 10f, 76f);
            RDLabUiFactory.CreateKpiTile(kpiRow.transform, _font, ModLoc.Get("ardl.dashboard.rp_today"), $"{save.LastDailyRPGenerated:F1} RP", RDLabUiFactory.AccentCyan);
            RDLabUiFactory.CreateKpiTile(kpiRow.transform, _font, ModLoc.Get("ardl.dashboard.active_projects"), $"{activeProjects.Count} / {tierCfg.ResearchSlots}", RDLabUiFactory.TextGold);
            RDLabUiFactory.CreateKpiTile(kpiRow.transform, _font, ModLoc.Get("ardl.dashboard.staff_count"), $"{activeStaff.Count} / {allStaff.Count}", RDLabUiFactory.TextSuccess);
            RDLabUiFactory.CreateKpiTile(kpiRow.transform, _font, ModLoc.Get("ardl.dashboard.products_completed"), $"{save.Products.Count}", RDLabUiFactory.TextPrimary);

            // Running Machines Card
            var runningProcs = save.ActiveMachineProcesses.Where(m => !m.Completed && m.LabId == lab.LabId).ToList();
            if (runningProcs.Count > 0)
            {
                var mCard = RDLabUiFactory.CreateCard(root, "RunningMachines");
                RDLabUiFactory.CreateText(mCard.transform, _font, "Active R&D Machines", 15, FontStyle.Bold, RDLabUiFactory.TextGold);
                foreach (var proc in runningProcs)
                {
                    var eqCfg = ctx.Config.GetEquipment(proc.EquipmentId);
                    string eqName = eqCfg != null ? ModLoc.Get(eqCfg.NameKey) : proc.EquipmentId;
                    RDLabUiFactory.CreateText(mCard.transform, _font, $"{proc.ProductName} — {ModLoc.Get("ardl.machine.running", ("machine", eqName), ("elapsed", proc.ElapsedHours), ("total", proc.DurationHours))}", 13, FontStyle.Bold, RDLabUiFactory.TextPrimary);
                    RDLabUiFactory.CreateProgressBar(mCard.transform, proc.ProgressRatio, RDLabUiFactory.AccentAmber, 10f);
                }
            }

            // Active Projects Preview
            if (activeProjects.Count > 0)
            {
                var projCard = RDLabUiFactory.CreateCard(root, "ActiveProjectsPreview");
                RDLabUiFactory.CreateText(projCard.transform, _font, ModLoc.Get("ardl.dashboard.active_projects"), 15, FontStyle.Bold, RDLabUiFactory.TextGold);
                foreach (var p in activeProjects)
                {
                    float pct = p.RequiredRP > 0f ? (p.ProgressRP / p.RequiredRP) * 100f : 0f;
                    RDLabUiFactory.CreateText(projCard.transform, _font, $"• {p.Concept.ProductName} [{LocalizeStage(p.Stage)}] — {p.ProgressRP:F0}/{p.RequiredRP:F0} RP ({pct:F0}%)", 14);
                    RDLabUiFactory.CreateProgressBar(projCard.transform, p.RequiredRP > 0f ? p.ProgressRP / p.RequiredRP : 0f, RDLabUiFactory.AccentBlue, 10f);
                }
            }
        }

        // ---------------- TAB 2: PROJECTS ----------------
        private void BuildProjectsTab(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            BuildPendingDecisionsSection(root, ctx);
            var lab = GetSelectedLab(ctx);
            if (lab == null)
            {
                BuildNoLabGuidanceCard(root);
                return;
            }

            var categories = ctx.Config.Categories;
            var segments = (CustomerSegment[])Enum.GetValues(typeof(CustomerSegment));
            var selectedCat = categories[_projCategoryIndex % categories.Count];
            var selectedSeg = segments[_projSegmentIndex % segments.Length];
            int selectedTierNum = (_projTierIndex % 5) + 1;
            var selectedTier = ctx.Config.GetProductTier(selectedTierNum);
            var staff = ctx.LabManager.GetActiveLabStaff(save, lab.LabId, ModSettingsState.RequireShiftForActiveStaff);

            var createCard = RDLabUiFactory.CreateCard(root, "NewProjectCard", RDLabUiFactory.BgCard, padding: 22, spacing: 16f, border: RDLabUiFactory.BorderSubtle, radius: 12);

            // Card Header + sleek optional Product Name input + Randomize Name button on right
            var cardHeader = RDLabUiFactory.CreateHorizontalRow(createCard.transform, "CardHeader", 8f, 34f);
            RDLabUiFactory.CreateText(cardHeader.transform, _font, ModLoc.Get("ardl.project.new_title"), 17, FontStyle.Bold, RDLabUiFactory.TextPrimary, flexibleWidth: 1f);
            RDLabUiFactory.CreateInputField(cardHeader.transform, _font, _newProjectName, ModLoc.Get("ardl.project.name_label"), val => _newProjectName = val, preferredHeight: 34f, preferredWidth: 230f);
            RDLabUiFactory.CreateButton(
                cardHeader.transform,
                _font,
                ModLoc.Get("ardl.project.random_name"),
                RDLabUiFactory.BgPillDark,
                () =>
                {
                    _newProjectName = GenerateRandomProjectName(selectedCat.CategoryId);
                    RefreshView();
                },
                preferredWidth: 108f,
                preferredHeight: 34f,
                fontSize: 12,
                textColor: RDLabUiFactory.TextSecondary,
                borderColor: RDLabUiFactory.BorderLight,
                radius: 8,
                icon: RDIconGenerator.GetOrCreateDiceSprite(),
                iconSize: 16f);

            // 3-Column Dropdown Selector Row (Category | Target Segment | Product Tier)
            var selRow = RDLabUiFactory.CreateHorizontalRow(createCard.transform, "ProjSelectors", 12f, 68f);
            RDLabUiFactory.CreateDropdownBox(selRow.transform, _font, ModLoc.Get("ardl.label.category"), ModLoc.Get(selectedCat.NameKey), () =>
            {
                _projCategoryIndex = (_projCategoryIndex + 1) % categories.Count;
                RefreshView();
            });
            RDLabUiFactory.CreateDropdownBox(selRow.transform, _font, ModLoc.Get("ardl.label.segment"), LocalizeSegment(selectedSeg), () =>
            {
                _projSegmentIndex = (_projSegmentIndex + 1) % segments.Length;
                RefreshView();
            });
            RDLabUiFactory.CreateDropdownBox(selRow.transform, _font, ModLoc.Get("ardl.label.product_tier"), $"Tier {selectedTier.Tier} · {ModLoc.Get(selectedTier.NameKey)}", () =>
            {
                _projTierIndex = (_projTierIndex + 1) % 5;
                RefreshView();
            });

            string resolvedName = string.IsNullOrWhiteSpace(_newProjectName)
                ? $"{ModLoc.Get(selectedCat.NameKey)} V{save.Products.Count + 1}"
                : _newProjectName.Trim();

            float costMult = 1f + (selectedTier.PriceMultiplier - 1f) * 0.72f;
            float estCost = (float)Math.Round(selectedCat.BaseProductionCost * costMult, 2);
            float estPrice = (float)Math.Round(selectedCat.BaseRetailPrice * selectedTier.PriceMultiplier, 2);

            var previewConcept = new ProductConceptData
            {
                ProductName = resolvedName,
                CategoryId = selectedCat.CategoryId,
                ProductTier = selectedTier.Tier,
                TargetSegment = selectedSeg,
                MainFeatures = selectedCat.SuggestedFeatures.Take(2).ToList(),
                QualityTarget = 65 + (selectedTier.Tier * 5),
                EstimatedSellingPrice = estPrice,
                TargetProductionCost = estCost
            };
            var latestReport = save.MarketResearchReports.FirstOrDefault(r => r.CategoryId == selectedCat.CategoryId && r.Segment == selectedSeg);
            var feas = RDFormulas.CalculateFeasibility(lab, previewConcept, selectedTier.BaseProjectBudget, staff, ctx.Config, latestReport);

            // 4-Column Metric Preview Tiles Row (matches mockup 1:1)
            var metricsRow = RDLabUiFactory.CreateHorizontalRow(createCard.transform, "MetricTilesRow", 12f, 118f);

            // Tile 1: FEASIBILITY + progress bar
            var t1 = RDLabUiFactory.CreateRoundedPanel("Tile_Feasibility", metricsRow.transform, RDLabUiFactory.BgCardDark, RDLabUiFactory.BorderSubtle, radius: 10);
            var t1Le = t1.AddComponent<LayoutElement>();
            t1Le.flexibleWidth = 1f;
            t1Le.flexibleHeight = 0f;
            t1Le.preferredHeight = 118f;
            t1Le.minHeight = 118f;
            var t1Vlg = t1.AddComponent<VerticalLayoutGroup>();
            t1Vlg.padding = new RectOffset(14, 14, 14, 14);
            t1Vlg.spacing = 8f;
            t1Vlg.childControlWidth = true;
            t1Vlg.childControlHeight = true;
            t1Vlg.childForceExpandWidth = true;
            t1Vlg.childForceExpandHeight = false;

            string feasHex = feas.FeasibilityScore >= 65f ? "#34D399" : (feas.FeasibilityScore >= 40f ? "#FBBF24" : "#F87171");
            Color feasBarColor = feas.FeasibilityScore >= 65f ? RDLabUiFactory.AccentGreen : (feas.FeasibilityScore >= 40f ? RDLabUiFactory.AccentAmber : RDLabUiFactory.AccentRed);
            RDLabUiFactory.CreateText(t1.transform, _font, "FEASIBILITY", 11, FontStyle.Normal, RDLabUiFactory.TextMuted);
            RDLabUiFactory.CreateText(t1.transform, _font, $"<color={feasHex}><b>{feas.FeasibilityScore:F0}</b></color> <size=13><color=#64748B>/ 100</color></size>", 25, FontStyle.Normal, RDLabUiFactory.TextPrimary);
            RDLabUiFactory.CreateProgressBar(t1.transform, feas.FeasibilityScore / 100f, feasBarColor, 6f);

            // Tile 2: EST. RISK + risk level label
            var t2 = RDLabUiFactory.CreateRoundedPanel("Tile_Risk", metricsRow.transform, RDLabUiFactory.BgCardDark, RDLabUiFactory.BorderSubtle, radius: 10);
            var t2Le = t2.AddComponent<LayoutElement>();
            t2Le.flexibleWidth = 1f;
            t2Le.flexibleHeight = 0f;
            t2Le.preferredHeight = 118f;
            t2Le.minHeight = 118f;
            var t2Vlg = t2.AddComponent<VerticalLayoutGroup>();
            t2Vlg.padding = new RectOffset(14, 14, 14, 14);
            t2Vlg.spacing = 6f;
            t2Vlg.childControlWidth = true;
            t2Vlg.childControlHeight = true;
            t2Vlg.childForceExpandWidth = true;
            t2Vlg.childForceExpandHeight = false;

            float riskPct = feas.EstimatedRisk * 100f;
            string riskKey = riskPct < 15f ? "ardl.risk.low" : (riskPct < 35f ? "ardl.risk.medium" : "ardl.risk.high");
            Color riskCol = riskPct < 15f ? RDLabUiFactory.TextSuccess : (riskPct < 35f ? RDLabUiFactory.TextWarn : RDLabUiFactory.TextDanger);
            RDLabUiFactory.CreateText(t2.transform, _font, "EST. RISK", 11, FontStyle.Normal, RDLabUiFactory.TextMuted);
            RDLabUiFactory.CreateText(t2.transform, _font, $"{riskPct:F0}%", 25, FontStyle.Bold, RDLabUiFactory.TextPrimary);
            RDLabUiFactory.CreateText(t2.transform, _font, ModLoc.Get(riskKey), 12, FontStyle.Normal, riskCol);

            // Tile 3: REQUIRED RP
            var t3 = RDLabUiFactory.CreateRoundedPanel("Tile_RP", metricsRow.transform, RDLabUiFactory.BgCardDark, RDLabUiFactory.BorderSubtle, radius: 10);
            var t3Le = t3.AddComponent<LayoutElement>();
            t3Le.flexibleWidth = 1f;
            t3Le.flexibleHeight = 0f;
            t3Le.preferredHeight = 118f;
            t3Le.minHeight = 118f;
            var t3Vlg = t3.AddComponent<VerticalLayoutGroup>();
            t3Vlg.padding = new RectOffset(14, 14, 14, 14);
            t3Vlg.spacing = 6f;
            t3Vlg.childControlWidth = true;
            t3Vlg.childControlHeight = true;
            t3Vlg.childForceExpandWidth = true;
            t3Vlg.childForceExpandHeight = false;

            RDLabUiFactory.CreateText(t3.transform, _font, "REQUIRED RP", 11, FontStyle.Normal, RDLabUiFactory.TextMuted);
            RDLabUiFactory.CreateText(t3.transform, _font, $"{selectedTier.RequiredRP:F0}", 25, FontStyle.Bold, RDLabUiFactory.TextPrimary);
            RDLabUiFactory.CreateText(t3.transform, _font, "Research Points", 12, FontStyle.Normal, RDLabUiFactory.TextDim);

            // Tile 4: COST -> RETAIL PRICE + PROFIT PER UNIT
            var t4 = RDLabUiFactory.CreateRoundedPanel("Tile_Economics", metricsRow.transform, RDLabUiFactory.BgCardDark, RDLabUiFactory.BorderSubtle, radius: 10);
            var t4Le = t4.AddComponent<LayoutElement>();
            t4Le.flexibleWidth = 1.25f;
            t4Le.flexibleHeight = 0f;
            t4Le.preferredHeight = 118f;
            t4Le.minHeight = 118f;
            var t4Vlg = t4.AddComponent<VerticalLayoutGroup>();
            t4Vlg.padding = new RectOffset(14, 14, 12, 12);
            t4Vlg.spacing = 4f;
            t4Vlg.childControlWidth = true;
            t4Vlg.childControlHeight = true;
            t4Vlg.childForceExpandWidth = true;
            t4Vlg.childForceExpandHeight = false;

            float unitProfit = Math.Max(0f, estPrice - estCost);
            RDLabUiFactory.CreateText(t4.transform, _font, ModLoc.Get("ardl.project.cost_to_price"), 11, FontStyle.Normal, RDLabUiFactory.TextMuted);
            var priceTxt = RDLabUiFactory.CreateText(t4.transform, _font, $"<b>${estCost:N2} →</b>\n<color=#FBBF24><b>${estPrice:N2}</b></color>", 19, FontStyle.Normal, RDLabUiFactory.TextPrimary);
            priceTxt.lineSpacing = 1.05f;
            RDLabUiFactory.CreateText(t4.transform, _font, ModLoc.Get("ardl.project.profit_per_unit", ("profit", $"${unitProfit:N2}")), 12, FontStyle.Normal, RDLabUiFactory.TextDim);

            if (feas.WarningKeys.Count > 0)
            {
                string warns = string.Join("  •  ", feas.WarningKeys.Select(k => ModLoc.Get(k)));
                RDLabUiFactory.CreateText(createCard.transform, _font, $"⚠  {warns}", 12, color: RDLabUiFactory.TextWarn);
            }

            // Full-width bright emerald green CTA button (matches mockup)
            RDLabUiFactory.CreateButton(
                createCard.transform,
                _font,
                ModLoc.Get("ardl.project.action.start"),
                RDLabUiFactory.AccentGreen,
                () =>
                {
                    var res = ctx.ProjectManager.CreateProject(save, lab, previewConcept, selectedTier.BaseProjectBudget, TimeHelper.CurrentDay, latestReport?.ReportId, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireShiftForActiveStaff);
                    HandleActionResult(res);
                },
                preferredWidth: -1f,
                preferredHeight: 46f,
                fontSize: 15,
                textColor: RDLabUiFactory.TextDarkOnGreen,
                radius: 10);

            foreach (var p in ctx.ProjectManager.GetActiveProjects(save, lab.LabId))
                BuildProjectDetailCard(root, ctx, save, lab, p, staff);
        }

        private void BuildProjectDetailCard(
            Transform root,
            RDRuntimeContext ctx,
            RDLabSaveData save,
            LaboratoryData lab,
            ResearchProjectData p,
            List<ResearcherData> activeLabStaff)
        {
            var cat = ctx.Config.GetCategory(p.Concept.CategoryId);
            var tierCfg = ctx.Config.GetProductTier(p.Concept.ProductTier);
            var card = RDLabUiFactory.CreateCard(root, "Proj_" + p.ProjectId);

            var topRow = RDLabUiFactory.CreateHorizontalRow(card.transform, "Top", 10f, 30f);
            RDLabUiFactory.CreateText(topRow.transform, _font, $"{p.Concept.ProductName} ({ModLoc.Get(cat.NameKey)} · Tier {p.Concept.ProductTier})", 16, FontStyle.Bold, RDLabUiFactory.TextGold, flexibleWidth: 1f);
            RDLabUiFactory.CreatePill(topRow.transform, _font, LocalizeStage(p.Stage), RDLabUiFactory.BgPillGreen, RDLabUiFactory.BorderGreen, RDLabUiFactory.TextSuccess, fontSize: 12, height: 26f, paddingH: 12, radius: 13, style: FontStyle.Bold);

            float ratio = p.RequiredRP > 0f ? p.ProgressRP / p.RequiredRP : 0f;
            var assigned = activeLabStaff.Where(s => p.AssignedStaffIds.Contains(s.ResearcherId)).ToList();
            float dailyRp = RDFormulas.CalculateDailyResearchPoints(lab, assigned, ctx.Config, ModSettingsState.ResearchSpeedMultiplier);
            string eta = dailyRp > 0f ? $"{Math.Ceiling((p.RequiredRP - p.ProgressRP) / dailyRp)}d" : "∞";

            RDLabUiFactory.CreateProgressBar(card.transform, ratio, RDLabUiFactory.AccentBlue, 10f);
            RDLabUiFactory.CreateText(card.transform, _font, $"RP: {p.ProgressRP:F1}/{p.RequiredRP:F0} ({ratio * 100f:F0}%)  |  +{dailyRp:F1} RP/day (ETA {eta})  |  Spent: ${p.CostSpent:N0}  |  Risk: {p.CurrentRisk * 100f:F0}%", 13, color: RDLabUiFactory.TextPrimary);

            var activeProc = ctx.ProjectManager.GetActiveMachineProcess(save, p.ProjectId);
            if (activeProc != null)
            {
                var eqCfg = ctx.Config.GetEquipment(activeProc.EquipmentId);
                string eqName = eqCfg != null ? ModLoc.Get(eqCfg.NameKey) : activeProc.EquipmentId;
                RDLabUiFactory.CreateText(card.transform, _font, ModLoc.Get("ardl.machine.running", ("machine", eqName), ("elapsed", activeProc.ElapsedHours), ("total", activeProc.DurationHours)), 13, FontStyle.Bold, RDLabUiFactory.TextGold);
                RDLabUiFactory.CreateProgressBar(card.transform, activeProc.ProgressRatio, RDLabUiFactory.AccentAmber, 8f);
            }

            bool machineBusy = activeProc != null;

            if (activeLabStaff.Count > 0)
            {
                RDLabUiFactory.CreateText(card.transform, _font, ModLoc.Get("ardl.project.staff_label"), 12, FontStyle.Bold, RDLabUiFactory.TextMuted);
                const int perRow = 3;
                for (int i = 0; i < activeLabStaff.Count; i += perRow)
                {
                    var staffRow = RDLabUiFactory.CreateHorizontalRow(card.transform, "StaffAssign_" + i, 8f, 32f);
                    for (int j = i; j < Math.Min(i + perRow, activeLabStaff.Count); j++)
                    {
                        var r = activeLabStaff[j];
                        bool isAssigned = p.AssignedStaffIds.Contains(r.ResearcherId);
                        var rId = r.ResearcherId;
                        RDLabUiFactory.CreateButton(
                            staffRow.transform,
                            _font,
                            (isAssigned ? "✓ " : "+ ") + r.FullName,
                            isAssigned ? RDLabUiFactory.AccentBlue : RDLabUiFactory.BgPillDark,
                            () =>
                            {
                                ctx.ProjectManager.ToggleStaffAssignment(save, p, rId);
                                ctx.SaveManager.SaveToCurrentGame(markGameDirty: true);
                                RefreshView();
                            },
                            preferredWidth: -1f,
                            preferredHeight: 30f,
                            fontSize: 12,
                            textColor: isAssigned ? Color.white : RDLabUiFactory.TextSecondary,
                            borderColor: isAssigned ? RDLabUiFactory.BorderBlue : RDLabUiFactory.BorderLight,
                            radius: 8);
                    }
                }
            }

            var projMat = ctx.Config.GetMaterialForCategory(p.Concept.CategoryId);
            if (ModSettingsState.RequireMaterialsForResearch && projMat != null)
            {
                int stock = ctx.LabManager.GetCategoryMaterialStock(lab, p.Concept.CategoryId);
                int reqProto = RDLabManager.GetPrototypeMaterialRequirement(p.Concept.ProductTier, PrototypeQualityMode.Standard);
                int reqTest = RDLabManager.GetTestingMaterialRequirement(p.Concept.ProductTier);
                bool enough = stock >= reqProto;
                RDLabUiFactory.CreateText(card.transform, _font,
                    ModLoc.Get("ardl.mat.project_stock", ("name", ModLoc.Get(projMat.NameKey)), ("stock", stock), ("proto", reqProto), ("test", reqTest)),
                    12, FontStyle.Bold, enough ? RDLabUiFactory.AccentCyan : RDLabUiFactory.TextWarn);
            }

            if (!machineBusy && (p.Stage == ResearchStage.Prototype || p.Stage == ResearchStage.Testing || p.Stage == ResearchStage.FinalApproval))
            {
                var protoRow = RDLabUiFactory.CreateHorizontalRow(card.transform, "ProtoActions", 8f, 34f);
                float stdCost = tierCfg.PrototypeBaseCost * ModSettingsState.ResearchCostMultiplier;
                RDLabUiFactory.CreateButton(protoRow.transform, _font, $"{ModLoc.Get("ardl.project.proto_budget")} (${stdCost * 0.7f:N0})", RDLabUiFactory.AccentMuted, () =>
                {
                    HandleActionResult(ctx.ProjectManager.QueuePrototypeProcess(save, lab, p, PrototypeQualityMode.Budget, TimeHelper.CurrentDay, TimeHelper.CurrentHour, ModSettingsState.ResearchCostMultiplier, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireMaterialsForResearch));
                }, preferredHeight: 32f, fontSize: 12);

                RDLabUiFactory.CreateButton(protoRow.transform, _font, $"{ModLoc.Get("ardl.project.proto_std")} (${stdCost:N0})", RDLabUiFactory.AccentBlue, () =>
                {
                    HandleActionResult(ctx.ProjectManager.QueuePrototypeProcess(save, lab, p, PrototypeQualityMode.Standard, TimeHelper.CurrentDay, TimeHelper.CurrentHour, ModSettingsState.ResearchCostMultiplier, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireMaterialsForResearch));
                }, preferredHeight: 32f, fontSize: 12);

                RDLabUiFactory.CreateButton(protoRow.transform, _font, $"{ModLoc.Get("ardl.project.proto_high")} (${stdCost * 1.45f:N0})", RDLabUiFactory.AccentGreen, () =>
                {
                    HandleActionResult(ctx.ProjectManager.QueuePrototypeProcess(save, lab, p, PrototypeQualityMode.HighQuality, TimeHelper.CurrentDay, TimeHelper.CurrentHour, ModSettingsState.ResearchCostMultiplier, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireMaterialsForResearch));
                }, preferredHeight: 32f, fontSize: 12);
            }

            if (p.Testing.HasTested)
            {
                var t = p.Testing;
                RDLabUiFactory.CreateText(card.transform, _font, $"Quality: {t.OverallQuality:F1} | Testing: {t.TestingScore:F1} | Design: {t.Design:F1} | Durability: {t.Durability:F1} | MarketFit: {t.MarketFit:F1} | Feasibility: {t.ProductionFeasibility:F1}", 13, FontStyle.Bold, t.OverallQuality >= ctx.Config.Balance.MinApprovalOverallQuality ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextWarn);

                foreach (var issue in p.Issues.Where(i => !i.Resolved))
                {
                    var issRow = RDLabUiFactory.CreateHorizontalRow(card.transform, "Issue_" + issue.IssueId, 8f, 32f);
                    RDLabUiFactory.CreateText(issRow.transform, _font, $"⚠ {ModLoc.Get(issue.IssueKey)} (-{issue.Severity})", 13, color: RDLabUiFactory.TextWarn, flexibleWidth: 1f);
                    var issId = issue.IssueId;
                    RDLabUiFactory.CreateButton(issRow.transform, _font, $"{ModLoc.Get("ardl.project.action.improve")} (${issue.FixCost:N0})", RDLabUiFactory.AccentAmber, () =>
                    {
                        HandleActionResult(ctx.ProjectManager.QueueImprovementProcess(save, lab, p, issId, TimeHelper.CurrentDay, TimeHelper.CurrentHour, ModSettingsState.RequireMaterialsForResearch));
                    }, preferredWidth: 170f, preferredHeight: 28f, fontSize: 12, interactable: !machineBusy);
                }
            }

            var bottomRow = RDLabUiFactory.CreateHorizontalRow(card.transform, "BottomActions", 8f, 36f);
            bool canTest = !machineBusy && p.Prototypes.Any(pr => pr.Succeeded) && p.ProgressRP >= p.RequiredRP;
            float testCost = tierCfg.TestingBaseCost * ModSettingsState.ResearchCostMultiplier;
            RDLabUiFactory.CreateButton(bottomRow.transform, _font, $"{ModLoc.Get("ardl.project.action.test")} (${testCost:N0})", RDLabUiFactory.AccentBlue, () =>
            {
                HandleActionResult(ctx.ProjectManager.QueueTestingProcess(save, lab, p, TimeHelper.CurrentDay, TimeHelper.CurrentHour, ModSettingsState.ResearchCostMultiplier, ModSettingsState.RequireMaterialsForResearch));
            }, preferredHeight: 34f, fontSize: 13, interactable: canTest);

            bool readyLaunch = p.Stage == ResearchStage.ReadyForLaunch;
            RDLabUiFactory.CreateButton(bottomRow.transform, _font, ModLoc.Get("ardl.project.action.launch"), RDLabUiFactory.AccentGreen, () =>
            {
                HandleActionResult(ctx.ProjectManager.LaunchProduct(save, p, TimeHelper.CurrentDay));
            }, preferredHeight: 36f, fontSize: 13, interactable: readyLaunch, textColor: readyLaunch ? RDLabUiFactory.TextDarkOnGreen : RDLabUiFactory.TextMuted);

            RDLabUiFactory.CreateButton(bottomRow.transform, _font, ModLoc.Get("ardl.project.action.cancel"), RDLabUiFactory.AccentRed, () =>
            {
                ConfirmCancelProject(ctx, save, p);
            }, preferredWidth: 130f, preferredHeight: 34f, fontSize: 13);
        }

        private void ConfirmCancelProject(RDRuntimeContext ctx, RDLabSaveData save, ResearchProjectData project)
        {
            try
            {
                HudConfirm.Show(
                    "ardl.confirm.cancel_project.title",
                    "ardl.confirm.cancel_project.body",
                    onConfirmAction: () => HandleActionResult(ctx.ProjectManager.CancelProject(save, project)),
                    onCancelAction: null,
                    confirmKey: "ardl.project.action.cancel",
                    cancelKey: "ardl.app.close",
                    allowConfirmationSkip: false,
                    isNegative: true);
            }
            catch
            {
                HandleActionResult(ctx.ProjectManager.CancelProject(save, project));
            }
        }

        // ---------------- TAB 3: LABORATORY TIER UPGRADE, FURNITURE & EQUIPMENT ----------------
        private void BuildLaboratoryTab(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var lab = GetSelectedLab(ctx);
            if (lab == null)
            {
                BuildNoLabGuidanceCard(root);
                return;
            }

            var curTier = ctx.Config.GetLabTier(lab.Tier);
            var upgradeCard = RDLabUiFactory.CreateCard(root, "LabTierUpgradeCard");
            var upgTop = RDLabUiFactory.CreateHorizontalRow(upgradeCard.transform, "UpgTop", 10f, 30f);
            RDLabUiFactory.CreateText(upgTop.transform, _font, $"{ModLoc.Get("ardl.lab.tier_title")} — Tier {lab.Tier} ({ModLoc.Get(curTier.NameKey)})", 16, FontStyle.Bold, RDLabUiFactory.TextGold, flexibleWidth: 1f);
            RDLabUiFactory.CreatePill(upgTop.transform, _font, $"Slots: {curTier.ResearchSlots} · Max Tier: {curTier.MaxProductTier}", RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, RDLabUiFactory.TextSecondary, fontSize: 12, height: 26f, paddingH: 12, radius: 13);

            if (lab.Tier < 4)
            {
                var nextTier = ctx.Config.GetLabTier(lab.Tier + 1);
                float upgCost = (float)Math.Round(nextTier.SetupCost * ModSettingsState.ResearchCostMultiplier, 0);
                RDLabUiFactory.CreateText(upgradeCard.transform, _font,
                    ModLoc.Get("ardl.lab.upgrade_preview",
                        ("tier", nextTier.Tier),
                        ("name", ModLoc.Get(nextTier.NameKey)),
                        ("slots", nextTier.ResearchSlots),
                        ("maxprod", nextTier.MaxProductTier)),
                    13, color: RDLabUiFactory.TextMuted);
                RDLabUiFactory.CreateButton(upgradeCard.transform, _font,
                    $"{ModLoc.Get("ardl.lab.action.upgrade", ("tier", nextTier.Tier))} (${upgCost:N0})",
                    RDLabUiFactory.AccentGreen,
                    () => HandleActionResult(ctx.LabManager.UpgradeLabTier(save, lab, TimeHelper.CurrentDay, ModSettingsState.ResearchCostMultiplier)),
                    preferredWidth: -1f, preferredHeight: 40f, fontSize: 14, textColor: RDLabUiFactory.TextDarkOnGreen, radius: 9);
            }
            else
            {
                RDLabUiFactory.CreateText(upgradeCard.transform, _font, ModLoc.Get("ardl.lab.max_tier_reached"), 13, FontStyle.Bold, RDLabUiFactory.TextSuccess);
            }

            // Physical Research Materials on Lab Storage Shelves
            var matCard = RDLabUiFactory.CreateCard(root, "MaterialsSection");
            var matHdr = RDLabUiFactory.CreateHorizontalRow(matCard.transform, "MatHdr", 10f, 30f);
            RDLabUiFactory.CreateText(matHdr.transform, _font, ModLoc.Get("ardl.mat.title"), 16, FontStyle.Bold, RDLabUiFactory.TextGold, flexibleWidth: 1f);
            bool hasShelf = lab.PhysicalStorageCapacity > 0;
            int totalPhysicalUnits = ctx.Config.Materials.Sum(m => ctx.LabManager.GetCategoryMaterialStock(lab, m.CategoryId));
            RDLabUiFactory.CreatePill(matHdr.transform, _font,
                ModLoc.Get("ardl.mat.shelf_total", ("units", totalPhysicalUnits)),
                hasShelf ? RDLabUiFactory.BgPillDark : RDLabUiFactory.BgPillAmber,
                hasShelf ? RDLabUiFactory.BorderLight : RDLabUiFactory.BorderAmber,
                hasShelf ? RDLabUiFactory.AccentCyan : RDLabUiFactory.TextWarn,
                fontSize: 12, height: 26f, paddingH: 12, radius: 13, style: FontStyle.Bold);

            if (!hasShelf)
            {
                RDLabUiFactory.CreateText(matCard.transform, _font, ModLoc.Get("ardl.mat.no_rack_warning"), 12, FontStyle.Bold, RDLabUiFactory.TextWarn);
            }
            RDLabUiFactory.CreateText(matCard.transform, _font, ModLoc.Get("ardl.mat.logistics_hint"), 12, FontStyle.Italic, RDLabUiFactory.TextMuted);

            foreach (var mat in ctx.Config.Materials)
            {
                var catCfg = ctx.Config.GetCategory(mat.CategoryId);
                int qty = ctx.LabManager.GetCategoryMaterialStock(lab, mat.CategoryId);
                string primaryName = ModLoc.Get(mat.NameKey);
                string altText = mat.AlternativeMaterialIds != null && mat.AlternativeMaterialIds.Count > 0
                    ? " (+ " + string.Join(", ", mat.AlternativeMaterialIds.Take(2).Select(a => ModLoc.Get(a))) + ")"
                    : string.Empty;

                var mRow = RDLabUiFactory.CreateHorizontalRow(matCard.transform, "Mat_" + mat.CategoryId, 8f, 32f);
                RDLabUiFactory.CreateText(mRow.transform, _font,
                    $"• {ModLoc.Get(catCfg.NameKey)}: {primaryName}{altText}",
                    12, qty > 0 ? FontStyle.Bold : FontStyle.Normal, qty > 0 ? RDLabUiFactory.TextPrimary : RDLabUiFactory.TextMuted, flexibleWidth: 1f);

                RDLabUiFactory.CreatePill(mRow.transform, _font,
                    ModLoc.Get("ardl.mat.in_stock_units", ("qty", qty)),
                    qty > 0 ? RDLabUiFactory.BgPillDark : RDLabUiFactory.BgPillAmber,
                    qty > 0 ? RDLabUiFactory.BorderLight : RDLabUiFactory.BorderAmber,
                    qty > 0 ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextWarn,
                    fontSize: 11, height: 24f, paddingH: 10, radius: 12, style: FontStyle.Bold);
            }

            var furnCard = RDLabUiFactory.CreateCard(root, "FurnitureSection");
            RDLabUiFactory.CreateText(furnCard.transform, _font, ModLoc.Get("ardl.furn.title"), 16, FontStyle.Bold, RDLabUiFactory.TextGold);
            RDLabUiFactory.CreateText(furnCard.transform, _font, ModLoc.Get("ardl.furn.store_note"), 12, FontStyle.Italic, RDLabUiFactory.TextMuted);

            foreach (var furn in ctx.Config.Furniture)
            {
                int count = lab.PhysicalFurnitureCounts != null && lab.PhysicalFurnitureCounts.TryGetValue(furn.FurnitureId, out var c) ? c : 0;
                var row = RDLabUiFactory.CreateHorizontalRow(furnCard.transform, "Furn_" + furn.FurnitureId, 10f, 38f);
                string info = $"{ModLoc.Get(furn.NameKey)} [${furn.Cost:N0}] — {ModLoc.Get(furn.DescKey)}";
                RDLabUiFactory.CreateText(row.transform, _font, info, 13, FontStyle.Normal, count > 0 ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextPrimary, flexibleWidth: 1f);

                string badge = count > 0
                    ? ModLoc.Get("ardl.furn.in_room_count", ("count", count))
                    : ModLoc.Get("ardl.furn.buy_in_store");
                RDLabUiFactory.CreateButton(row.transform, _font, badge, count > 0 ? RDLabUiFactory.AccentGreen : RDLabUiFactory.AccentMuted, () => { }, preferredWidth: 170f, preferredHeight: 30f, fontSize: 12, interactable: false);
            }

            var eqHeader = RDLabUiFactory.CreateCard(root, "EquipmentSection");
            RDLabUiFactory.CreateText(eqHeader.transform, _font, ModLoc.Get("ardl.eq.title"), 16, FontStyle.Bold, RDLabUiFactory.TextGold);
            RDLabUiFactory.CreateText(eqHeader.transform, _font, ModLoc.Get("ardl.eq.autodetect_note"), 12, FontStyle.Italic, RDLabUiFactory.TextMuted);

            foreach (var eq in ctx.Config.Equipment)
            {
                bool inRoom = lab.HasPhysicalEquipment(eq.EquipmentId);
                bool owned = lab.HasEquipment(eq.EquipmentId);
                bool tierOk = lab.Tier >= eq.RequiredLabTier;
                float price = (float)Math.Round(eq.Cost * ModSettingsState.ResearchCostMultiplier, 0);

                var row = RDLabUiFactory.CreateHorizontalRow(eqHeader.transform, "Eq_" + eq.EquipmentId, 10f, 40f);
                string info = $"{ModLoc.Get(eq.NameKey)} (Tier {eq.RequiredLabTier}) — {ModLoc.Get(eq.DescKey)}";
                RDLabUiFactory.CreateText(row.transform, _font, info, 13, FontStyle.Normal, owned ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextPrimary, flexibleWidth: 1f);

                if (inRoom)
                    RDLabUiFactory.CreateButton(row.transform, _font, ModLoc.Get("ardl.eq.owned_in_room"), RDLabUiFactory.AccentGreen, () => { }, preferredWidth: 170f, preferredHeight: 32f, interactable: false);
                else if (owned)
                    RDLabUiFactory.CreateButton(row.transform, _font, ModLoc.Get("ardl.eq.owned"), RDLabUiFactory.AccentMuted, () => { }, preferredWidth: 170f, preferredHeight: 32f, interactable: false);
                else if (!tierOk)
                    RDLabUiFactory.CreateButton(row.transform, _font, ModLoc.Get("ardl.eq.locked_tier", ("tier", eq.RequiredLabTier)), RDLabUiFactory.AccentMuted, () => { }, preferredWidth: 170f, preferredHeight: 32f, interactable: false);
                else
                {
                    var eqId = eq.EquipmentId;
                    RDLabUiFactory.CreateButton(row.transform, _font, $"{ModLoc.Get("ardl.eq.buy")} (${price:N0})", RDLabUiFactory.AccentGreen, () =>
                    {
                        HandleActionResult(ctx.LabManager.BuyEquipment(save, lab, eqId, TimeHelper.CurrentDay, ModSettingsState.ResearchCostMultiplier));
                    }, preferredWidth: 170f, preferredHeight: 32f);
                }
            }
        }

        // ---------------- TAB 4: STAFF ----------------
        private void BuildStaffTab(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var lab = GetSelectedLab(ctx);
            if (lab == null)
            {
                BuildNoLabGuidanceCard(root);
                return;
            }

            var staff = ctx.LabManager.GetLabStaff(save, lab.LabId);
            var card = RDLabUiFactory.CreateCard(root, "NativeStaffCard");
            RDLabUiFactory.CreateText(card.transform, _font, $"{ModLoc.Get("ardl.staff.hired_title")} — {lab.DisplayName} ({staff.Count})", 16, FontStyle.Bold, RDLabUiFactory.TextGold);
            RDLabUiFactory.CreateText(card.transform, _font, ModLoc.Get("ardl.staff.native_guide"), 12, FontStyle.Italic, RDLabUiFactory.TextMuted);

            if (staff.Count == 0)
            {
                RDLabUiFactory.CreateText(card.transform, _font, ModLoc.Get("ardl.staff.none_native"), 14, color: RDLabUiFactory.TextWarn);
                return;
            }

            var allRoles = (ResearcherRole[])Enum.GetValues(typeof(ResearcherRole));
            foreach (var r in staff)
            {
                var row = RDLabUiFactory.CreateHorizontalRow(card.transform, "Staff_" + r.ResearcherId, 8f, 38f);
                string statusTag = r.IsEligibleForResearch
                    ? ModLoc.Get("ardl.staff.status.active")
                    : (r.IsAbsent ? ModLoc.Get("ardl.staff.status.absent") : ModLoc.Get("ardl.staff.status.no_shift"));

                string assignedStr = string.IsNullOrEmpty(r.AssignedProjectId) ? ModLoc.Get("ardl.staff.idle") : r.AssignedProjectId!;
                string line = $"{r.FullName} | ${r.HourlyWage:N1}/hr | {r.AssignedWeeklyHours}h/wk | [{statusTag}] | {LocalizeRole(r.Role)} (Skill {r.Skills.GetPrimarySkill(r.Role)}) | {assignedStr}";
                RDLabUiFactory.CreateText(row.transform, _font, line, 12, color: r.IsEligibleForResearch ? RDLabUiFactory.TextPrimary : RDLabUiFactory.TextWarn, flexibleWidth: 1f);

                var staffId = r.ResearcherId;
                var nextRole = allRoles[((int)r.Role + 1) % allRoles.Length];
                RDLabUiFactory.CreateButton(row.transform, _font, ModLoc.Get("ardl.staff.change_role"), RDLabUiFactory.AccentBlue, () =>
                {
                    HandleActionResult(ctx.LabManager.SetResearcherRole(save, staffId, nextRole));
                }, preferredWidth: 140f, preferredHeight: 30f, fontSize: 12);
            }
        }

        // ---------------- TAB 5: MARKET RESEARCH ----------------
        private void BuildMarketResearchTab(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var lab = GetSelectedLab(ctx);
            var categories = ctx.Config.Categories;
            var segments = (CustomerSegment[])Enum.GetValues(typeof(CustomerSegment));
            var selectedCat = categories[_mrCategoryIndex % categories.Count];
            var selectedSeg = segments[_mrSegmentIndex % segments.Length];
            float cost = (float)Math.Round(ctx.Config.Balance.MarketResearchBaseCost * ModSettingsState.ResearchCostMultiplier, 0);

            var labStaff = lab != null
                ? ctx.LabManager.GetActiveLabStaff(save, lab.LabId, ModSettingsState.RequireShiftForActiveStaff)
                : new List<ResearcherData>();
            var analysts = labStaff.Where(s => s.Role == ResearcherRole.MarketAnalyst).ToList();
            bool hasAnalyst = analysts.Count > 0;
            var topAnalyst = analysts.OrderByDescending(a => a.Skills.MarketAnalysis).FirstOrDefault();

            var formCard = RDLabUiFactory.CreateCard(root, "MarketResearchForm", RDLabUiFactory.BgCard, padding: 22, spacing: 14f, border: RDLabUiFactory.BorderSubtle, radius: 12);
            RDLabUiFactory.CreateText(formCard.transform, _font, ModLoc.Get("ardl.market.title"), 17, FontStyle.Bold, RDLabUiFactory.TextPrimary);
            RDLabUiFactory.CreateText(formCard.transform, _font, ModLoc.Get("ardl.market.sim_note"), 12, FontStyle.Normal, RDLabUiFactory.TextMuted);

            // Market Analyst status box
            var analystBox = RDLabUiFactory.CreateRoundedPanel(
                "AnalystStatusBox",
                formCard.transform,
                hasAnalyst ? RDLabUiFactory.BgPillGreen : RDLabUiFactory.BgPillAmber,
                hasAnalyst ? RDLabUiFactory.BorderGreen : RDLabUiFactory.BorderAmber,
                radius: 9);
            var abLe = analystBox.AddComponent<LayoutElement>();
            abLe.flexibleWidth = 1f;
            abLe.flexibleHeight = 0f;
            var abHlg = analystBox.AddComponent<HorizontalLayoutGroup>();
            abHlg.padding = new RectOffset(14, 14, 10, 10);
            abHlg.childControlWidth = true;
            abHlg.childControlHeight = true;
            abHlg.childForceExpandWidth = true;
            abHlg.childForceExpandHeight = false;

            string analystMsg = hasAnalyst && topAnalyst != null
                ? ModLoc.Get("ardl.market.analyst_ready", ("name", topAnalyst.FullName), ("skill", topAnalyst.Skills.MarketAnalysis))
                : ModLoc.Get("ardl.market.analyst_missing");
            RDLabUiFactory.CreateText(
                analystBox.transform,
                _font,
                analystMsg,
                12,
                FontStyle.Bold,
                hasAnalyst ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextWarn,
                flexibleWidth: 1f);

            var row1 = RDLabUiFactory.CreateHorizontalRow(formCard.transform, "Selectors", 14f, 68f);
            RDLabUiFactory.CreateDropdownBox(row1.transform, _font, ModLoc.Get("ardl.label.category"), ModLoc.Get(selectedCat.NameKey), () =>
            {
                _mrCategoryIndex = (_mrCategoryIndex + 1) % categories.Count;
                RefreshView();
            });

            RDLabUiFactory.CreateDropdownBox(row1.transform, _font, ModLoc.Get("ardl.label.segment"), LocalizeSegment(selectedSeg), () =>
            {
                _mrSegmentIndex = (_mrSegmentIndex + 1) % segments.Length;
                RefreshView();
            });

            RDLabUiFactory.CreateButton(formCard.transform, _font, $"{ModLoc.Get("ardl.market.run_button")} (${cost:N0})", RDLabUiFactory.AccentGreen, () =>
            {
                if (!ctx.Economy.TrySpendMoney(cost, "ardl_market_research", TimeHelper.CurrentDay))
                {
                    ShowBanner(ModLoc.Get("ardl.err.insufficient_funds"), isError: true);
                    return;
                }

                var report = ctx.MarketResearch.RunMarketResearch(save, selectedCat.CategoryId, selectedSeg, TimeHelper.CurrentDay, labStaff, cost);
                RDLabManager.RecordFinance(save, FinanceTransactionType.MarketResearch, cost, TimeHelper.CurrentDay, report.ReportId, $"{selectedCat.CategoryId}/{selectedSeg}");
                ctx.SaveManager.SaveToCurrentGame(markGameDirty: true);
                ShowBanner(
                    report.UsedMarketAnalyst
                        ? ModLoc.Get("ardl.msg.market_research_done")
                        : ModLoc.Get("ardl.msg.market_research_no_analyst"),
                    isError: false);
            }, preferredWidth: -1f, preferredHeight: 44f, fontSize: 14, textColor: RDLabUiFactory.TextDarkOnGreen, radius: 10);

            var listCard = RDLabUiFactory.CreateCard(root, "MarketReportsList");
            RDLabUiFactory.CreateText(listCard.transform, _font, ModLoc.Get("ardl.market.reports_title"), 15, FontStyle.Bold, RDLabUiFactory.TextGold);

            if (save.MarketResearchReports.Count == 0)
            {
                RDLabUiFactory.CreateText(listCard.transform, _font, ModLoc.Get("ardl.market.no_reports"), 13, FontStyle.Italic, RDLabUiFactory.TextMuted);
            }
            else
            {
                foreach (var r in save.MarketResearchReports.Take(10))
                {
                    var catCfg = ctx.Config.GetCategory(r.CategoryId);
                    var sub = RDLabUiFactory.CreateCard(listCard.transform, "Report_" + r.ReportId, RDLabUiFactory.BgCardDark, padding: 12, spacing: 5f, radius: 10);
                    var hdr = RDLabUiFactory.CreateHorizontalRow(sub.transform, "RepHdr", 8f, 24f);
                    RDLabUiFactory.CreateText(hdr.transform, _font, $"[Day {r.GameDay}] {ModLoc.Get(catCfg.NameKey)} — {LocalizeSegment(r.Segment)}", 14, FontStyle.Bold, RDLabUiFactory.TextPrimary, flexibleWidth: 1f);
                    RDLabUiFactory.CreatePill(
                        hdr.transform,
                        _font,
                        r.UsedMarketAnalyst
                            ? ModLoc.Get("ardl.market.badge_analyst", ("skill", r.AnalystSkillUsed))
                            : ModLoc.Get("ardl.market.badge_no_analyst"),
                        r.UsedMarketAnalyst ? RDLabUiFactory.BgPillGreen : RDLabUiFactory.BgPillAmber,
                        r.UsedMarketAnalyst ? RDLabUiFactory.BorderGreen : RDLabUiFactory.BorderAmber,
                        r.UsedMarketAnalyst ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextWarn,
                        fontSize: 11,
                        height: 22f,
                        paddingH: 10,
                        radius: 11);

                    RDLabUiFactory.CreateText(sub.transform, _font, $"Demand: {r.EstimatedDemand}/100  |  Competition: {r.Competition}/100  |  Opportunity: {r.MarketOpportunity}/100  |  Confidence: {r.Confidence}%", 13, color: r.UsedMarketAnalyst ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextWarn);
                    string prefDisplay = r.ConsumerPreference == "?" ? ModLoc.Get("ardl.market.pref_unknown") : r.ConsumerPreference;
                    RDLabUiFactory.CreateText(sub.transform, _font, $"Expected Price: ${r.ExpectedMinPrice:N2} – ${r.ExpectedMaxPrice:N2}  |  Preference: {prefDisplay}", 12, color: RDLabUiFactory.TextMuted);
                }
            }
        }

        // ---------------- TAB 6: PRODUCT CATALOG & SALES INSIGHTS ----------------
        private void BuildCatalogTab(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var card = RDLabUiFactory.CreateCard(root, "CatalogCard");
            RDLabUiFactory.CreateText(card.transform, _font, ModLoc.Get("ardl.catalog.title"), 16, FontStyle.Bold, RDLabUiFactory.TextGold);

            if (save.Products.Count == 0)
            {
                RDLabUiFactory.CreateText(card.transform, _font, ModLoc.Get("ardl.catalog.empty"), 13, FontStyle.Italic, RDLabUiFactory.TextMuted);
                return;
            }

            var activeLab = GetSelectedLab(ctx);
            foreach (var prod in save.Products)
            {
                var cat = ctx.Config.GetCategory(prod.CategoryId);
                var sub = RDLabUiFactory.CreateCard(card.transform, "Prod_" + prod.ProductId, RDLabUiFactory.BgCardDark, padding: 12, spacing: 5f);
                bool isNative = prod.LaunchStatus == ProductLaunchStatus.LaunchedNative;

                var prodHdr = RDLabUiFactory.CreateHorizontalRow(sub.transform, "ProdHdr", 8f, 30f);
                RDLabUiFactory.CreateText(prodHdr.transform, _font, $"{prod.ProductName} v{prod.Version}  [{prod.ProductId}]", 15, FontStyle.Bold, RDLabUiFactory.TextPrimary, flexibleWidth: 1f);
                if (activeLab != null)
                {
                    var capturedProd = prod;
                    RDLabUiFactory.CreateButton(prodHdr.transform, _font,
                        ModLoc.Get("ardl.catalog.develop_next_version", ("ver", prod.Version + 1)),
                        RDLabUiFactory.AccentBlue,
                        () =>
                        {
                            var res = ctx.ProjectManager.CreateVersionUpgradeProject(save, activeLab, capturedProd, TimeHelper.CurrentDay, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireShiftForActiveStaff);
                            if (res.Success)
                                _activeTab = RDTab.Projects;
                            HandleActionResult(res);
                        },
                        preferredWidth: 148f, preferredHeight: 28f, fontSize: 12, radius: 8);
                }
                RDLabUiFactory.CreateText(sub.transform, _font, $"{ModLoc.Get(cat.NameKey)} · Tier {prod.ProductTier} · {LocalizeSegment(prod.TargetSegment)}  |  Quality: {prod.Quality:F1}/100  |  Market Fit: {prod.MarketFit:F1}", 13, color: RDLabUiFactory.TextSuccess);
                RDLabUiFactory.CreateText(sub.transform, _font, $"Wholesale: ${prod.ProductionCost:N2}  |  Rec. Retail: ${prod.RecommendedRetailPrice:N2}  |  R&D Cost: ${prod.ResearchCost:N0}  |  Day {prod.LaunchDay}", 12, color: RDLabUiFactory.TextMuted);

                RDLabUiFactory.CreateText(sub.transform, _font,
                    isNative ? ModLoc.Get("ardl.product.status.native_live") : ModLoc.Get("ardl.product.status.awaiting_market"),
                    13, FontStyle.Bold, isNative ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextWarn);

                if (!string.IsNullOrWhiteSpace(prod.FactoryWorkstationType))
                {
                    RDLabUiFactory.CreateText(sub.transform, _font,
                        ModLoc.Get("ardl.catalog.factory_ready", ("workstation", prod.FactoryWorkstationType!)),
                        12, FontStyle.Bold, RDLabUiFactory.AccentCyan);
                }

                if (isNative)
                {
                    var sales = ctx.ProductMarket.GetSalesSummary(prod.ProductId);
                    float profit = sales.TotalRevenue - sales.TotalWholesaleCost;
                    RDLabUiFactory.CreateText(sub.transform, _font, $"Stores: {sales.CompatibleStoreCount}  |  Stock: {sales.TotalStock}  |  Sold: {sales.TotalUnitsSold}  |  Revenue: ${sales.TotalRevenue:N0}  |  Gross Profit: ${profit:N0}", 13, FontStyle.Bold, RDLabUiFactory.TextGold);

                    foreach (var st in sales.Stores)
                    {
                        var stRow = RDLabUiFactory.CreateHorizontalRow(sub.transform, "Store_" + st.AddressKey, 8f, 30f);
                        RDLabUiFactory.CreateText(stRow.transform, _font, $"• {st.BusinessName} | Stock: {st.StockCount} | Sold: {st.TotalUnitsSold} | Price: ${st.CurrentRetailPrice:N2}", 12, color: RDLabUiFactory.TextPrimary, flexibleWidth: 1f);

                        var addr = st.AddressKey;
                        var pid = prod.ProductId;
                        float curPrice = st.CurrentRetailPrice > 0f ? st.CurrentRetailPrice : prod.RecommendedRetailPrice;

                        RDLabUiFactory.CreateButton(stRow.transform, _font, "-5%", RDLabUiFactory.AccentMuted, () =>
                        {
                            float np = (float)Math.Max(1.0, Math.Round(curPrice * 0.95f, 2));
                            if (ctx.ProductMarket.TrySetRetailPrice(addr, pid, np))
                                ShowBanner(ModLoc.Get("ardl.msg.price_updated", ("price", $"${np:N2}")));
                            RefreshView();
                        }, preferredWidth: 56f, preferredHeight: 26f, fontSize: 12);

                        RDLabUiFactory.CreateButton(stRow.transform, _font, "+5%", RDLabUiFactory.AccentBlue, () =>
                        {
                            float np = (float)Math.Round(curPrice * 1.05f, 2);
                            if (ctx.ProductMarket.TrySetRetailPrice(addr, pid, np))
                                ShowBanner(ModLoc.Get("ardl.msg.price_updated", ("price", $"${np:N2}")));
                            RefreshView();
                        }, preferredWidth: 56f, preferredHeight: 26f, fontSize: 12);
                    }
                }
            }
        }

        // ---------------- TAB 7: COMPETITOR AI (SIMULATED RIVALS) ----------------
        private void BuildCompetitorsTab(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            ctx.CompetitorAI.EnsureCompetitorsInitialized(save, TimeHelper.CurrentDay);

            var headerCard = RDLabUiFactory.CreateCard(root, "CompetitorsHeader");
            var hdrRow = RDLabUiFactory.CreateHorizontalRow(headerCard.transform, "CompHdrRow", 10f, 30f);
            RDLabUiFactory.CreateText(hdrRow.transform, _font, ModLoc.Get("ardl.comp.title"), 17, FontStyle.Bold, RDLabUiFactory.TextPrimary, flexibleWidth: 1f);
            RDLabUiFactory.CreatePill(hdrRow.transform, _font, ModLoc.Get("ardl.comp.simulated_badge"), RDLabUiFactory.BgPillAmber, RDLabUiFactory.BorderAmber, RDLabUiFactory.TextWarn, fontSize: 11, height: 24f, paddingH: 12, radius: 12, style: FontStyle.Bold);
            RDLabUiFactory.CreateText(headerCard.transform, _font, ModLoc.Get("ardl.comp.sim_disclaimer"), 12, color: RDLabUiFactory.TextMuted);

            // Competitor B2B Wholesale & Licensing Deals
            var pendingOffers = ctx.B2BContracts.GetPendingOffers(save);
            var activeLicenses = ctx.B2BContracts.GetActiveLicenses(save);

            var b2bCard = RDLabUiFactory.CreateCard(root, "CompetitorB2BCard");
            RDLabUiFactory.CreateText(b2bCard.transform, _font, ModLoc.Get("ardl.b2b.title", ("count", pendingOffers.Count)), 15, FontStyle.Bold, RDLabUiFactory.TextGold);

            if (pendingOffers.Count == 0)
            {
                RDLabUiFactory.CreateText(b2bCard.transform, _font, ModLoc.Get("ardl.b2b.empty"), 12, FontStyle.Italic, RDLabUiFactory.TextMuted);
            }
            else
            {
                foreach (var offer in pendingOffers)
                {
                    var oCard = RDLabUiFactory.CreateCard(b2bCard.transform, "Offer_" + offer.OfferId, RDLabUiFactory.BgCardDark, padding: 12, spacing: 6f, radius: 10);
                    var oHdr = RDLabUiFactory.CreateHorizontalRow(oCard.transform, "OHdr", 8f, 26f);
                    RDLabUiFactory.CreateText(oHdr.transform, _font, $"{offer.CompetitorName}  →  {offer.ProductName} (T{offer.ProductTier})", 14, FontStyle.Bold, RDLabUiFactory.TextPrimary, flexibleWidth: 1f);
                    bool isWholesale = offer.OfferType == B2BOfferType.WholesaleOrder;
                    RDLabUiFactory.CreatePill(oHdr.transform, _font,
                        ModLoc.Get(isWholesale ? "ardl.b2b.type.wholesale" : "ardl.b2b.type.license"),
                        isWholesale ? RDLabUiFactory.BgPillDark : RDLabUiFactory.BgPillAmber,
                        isWholesale ? RDLabUiFactory.BorderLight : RDLabUiFactory.BorderAmber,
                        isWholesale ? RDLabUiFactory.AccentCyan : RDLabUiFactory.TextWarn,
                        fontSize: 11, height: 22f, paddingH: 10, radius: 11, style: FontStyle.Bold);

                    int daysLeft = Math.Max(0, offer.ExpiresAtGameDay - TimeHelper.CurrentDay);
                    if (isWholesale)
                    {
                        RDLabUiFactory.CreateText(oCard.transform, _font,
                            $"Qty: {offer.Quantity:N0} @ ${offer.UnitPrice:N2}  |  Gross: ${offer.GrossRevenue:N0}  |  OEM Cost: ${offer.FulfillmentCost:N0}",
                            12, color: RDLabUiFactory.TextSecondary);
                        RDLabUiFactory.CreateText(oCard.transform, _font,
                            $"Net Profit: +${offer.NetProfit:N0}   ·   Expires in {daysLeft}d",
                            13, FontStyle.Bold, RDLabUiFactory.TextSuccess);
                    }
                    else
                    {
                        float estTotal = offer.UpfrontFee + (offer.DailyRoyalty * offer.DurationDays);
                        RDLabUiFactory.CreateText(oCard.transform, _font,
                            $"Upfront: +${offer.UpfrontFee:N0}  |  Royalty: +${offer.DailyRoyalty:N0}/day × {offer.DurationDays}d",
                            12, color: RDLabUiFactory.TextSecondary);
                        RDLabUiFactory.CreateText(oCard.transform, _font,
                            $"Est. Total Value: +${estTotal:N0}   ·   Expires in {daysLeft}d",
                            13, FontStyle.Bold, RDLabUiFactory.TextSuccess);
                    }

                    var btnRow = RDLabUiFactory.CreateHorizontalRow(oCard.transform, "OBtns", 8f, 30f);
                    var capturedOfferId = offer.OfferId;
                    RDLabUiFactory.CreateButton(btnRow.transform, _font, ModLoc.Get("ardl.b2b.accept"), RDLabUiFactory.AccentGreen, () =>
                    {
                        HandleActionResult(ctx.B2BContracts.AcceptOffer(save, capturedOfferId, TimeHelper.CurrentDay));
                    }, preferredWidth: 130f, preferredHeight: 28f, fontSize: 12, radius: 8);

                    RDLabUiFactory.CreateButton(btnRow.transform, _font, ModLoc.Get("ardl.b2b.reject"), RDLabUiFactory.AccentMuted, () =>
                    {
                        HandleActionResult(ctx.B2BContracts.RejectOffer(save, capturedOfferId));
                    }, preferredWidth: 100f, preferredHeight: 28f, fontSize: 12, radius: 8);
                }
            }

            if (activeLicenses.Count > 0)
            {
                var licCard = RDLabUiFactory.CreateCard(root, "ActiveLicensesCard");
                RDLabUiFactory.CreateText(licCard.transform, _font, ModLoc.Get("ardl.b2b.active_licenses_title", ("count", activeLicenses.Count)), 15, FontStyle.Bold, RDLabUiFactory.TextSuccess);
                foreach (var lic in activeLicenses)
                {
                    RDLabUiFactory.CreateText(licCard.transform, _font,
                        $"• {lic.CompetitorName} — {lic.ProductName} (T{lic.ProductTier})  |  +${lic.DailyRoyalty:N0}/day  |  {lic.DaysRemaining}/{lic.DurationDays}d left  |  Paid: ${lic.UpfrontFee + lic.TotalRoyaltiesPaid:N0}",
                        12, color: RDLabUiFactory.TextPrimary);
                }
            }

            // Competitor News Feed
            if (save.CompetitorNews.Count > 0)
            {
                var newsCard = RDLabUiFactory.CreateCard(root, "CompetitorNewsCard");
                RDLabUiFactory.CreateText(newsCard.transform, _font, ModLoc.Get("ardl.comp.news_title"), 15, FontStyle.Bold, RDLabUiFactory.TextGold);
                foreach (var n in save.CompetitorNews.Take(6))
                {
                    string headline = ModLoc.Get(n.HeadlineKey,
                        ("company", n.CompetitorName),
                        ("product", n.ProductName),
                        ("quality", $"{n.Quality:F0}"),
                        ("price", $"${n.Price:N2}"));
                    RDLabUiFactory.CreateText(newsCard.transform, _font, $"[Day {n.GameDay}]  {headline}", 12, color: RDLabUiFactory.TextSecondary);
                }
            }

            // Rival Companies Overview
            var rivalsCard = RDLabUiFactory.CreateCard(root, "RivalCompaniesCard");
            RDLabUiFactory.CreateText(rivalsCard.transform, _font, ModLoc.Get("ardl.comp.companies_title", ("count", save.Competitors.Count)), 15, FontStyle.Bold, RDLabUiFactory.TextGold);

            foreach (var rival in save.Competitors)
            {
                var sub = RDLabUiFactory.CreateCard(rivalsCard.transform, "Rival_" + rival.CompetitorId, RDLabUiFactory.BgCardDark, padding: 12, spacing: 6f, radius: 10);
                var rHdr = RDLabUiFactory.CreateHorizontalRow(sub.transform, "RHdr", 8f, 26f);
                RDLabUiFactory.CreateText(rHdr.transform, _font, rival.DisplayName, 14, FontStyle.Bold, RDLabUiFactory.TextPrimary, flexibleWidth: 1f);
                RDLabUiFactory.CreatePill(rHdr.transform, _font, LocalizeArchetype(rival.Archetype), RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, RDLabUiFactory.AccentCyan, fontSize: 11, height: 22f, paddingH: 10, radius: 11);

                string labStr = rival.HasRDLab
                    ? $"Sim R&D Lab Tier {rival.RDLabTier} ({rival.RDStaffCount} Staff)"
                    : ModLoc.Get("ardl.comp.no_lab_yet");
                RDLabUiFactory.CreateText(sub.transform, _font,
                    $"{labStr}  |  Reserve: ${rival.CashReserve:N0}  |  Brand: {rival.BrandStrength:F0}  |  Launched: {rival.LaunchedProductIds.Count}",
                    12, color: RDLabUiFactory.TextMuted);

                var rivalActiveProjs = save.CompetitorProjects.Where(p => p.IsActive && p.CompetitorId == rival.CompetitorId).ToList();
                foreach (var cp in rivalActiveProjs)
                {
                    float pct = cp.RequiredRP > 0f ? cp.ProgressRP / cp.RequiredRP : 0f;
                    var catCfg = ctx.Config.GetCategory(cp.CategoryId);
                    RDLabUiFactory.CreateText(sub.transform, _font,
                        $"• {cp.ProductName} v{cp.Version} ({ModLoc.Get(catCfg.NameKey)} · Tier {cp.ProductTier}) — {pct * 100f:F0}%",
                        12, color: RDLabUiFactory.TextSecondary);
                    RDLabUiFactory.CreateProgressBar(sub.transform, pct, RDLabUiFactory.AccentAmber, 6f);
                }
            }

            // Rival Products in Market
            if (save.CompetitorProducts.Count > 0)
            {
                var prodCard = RDLabUiFactory.CreateCard(root, "RivalProductsCard");
                RDLabUiFactory.CreateText(prodCard.transform, _font, ModLoc.Get("ardl.comp.products_title", ("count", save.CompetitorProducts.Count)), 15, FontStyle.Bold, RDLabUiFactory.TextGold);
                foreach (var cp in save.CompetitorProducts.Take(12))
                {
                    var catCfg = ctx.Config.GetCategory(cp.CategoryId);
                    RDLabUiFactory.CreateText(prodCard.transform, _font,
                        $"[Day {cp.LaunchDay}] {cp.CompetitorName} — {cp.ProductName} v{cp.Version} ({ModLoc.Get(catCfg.NameKey)} · Tier {cp.ProductTier})  |  Quality: {cp.Quality:F1}  |  Price: ${cp.RetailPrice:N2}",
                        12, color: RDLabUiFactory.TextSecondary);
                }
            }
        }

        // ---------------- TAB 8: FINANCE ----------------
        private void BuildFinanceTab(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var lab = GetSelectedLab(ctx);
            float totalSpent = save.FinanceLedger.Where(f => !B2BContractService.IsRevenueTransaction(f.TransactionType)).Sum(f => f.Amount);
            float totalRevenue = save.FinanceLedger.Where(f => B2BContractService.IsRevenueTransaction(f.TransactionType)).Sum(f => f.Amount);
            float dailyUpkeep = lab != null ? ctx.LabManager.CalculateDailyFacilityUpkeep(lab) : 0f;

            var summary = RDLabUiFactory.CreateCard(root, "FinanceSummary");
            RDLabUiFactory.CreateText(summary.transform, _font, ModLoc.Get("ardl.finance.title"), 16, FontStyle.Bold, RDLabUiFactory.TextGold);
            RDLabUiFactory.CreateText(summary.transform, _font, $"{ModLoc.Get("ardl.dashboard.total_investment")}: ${totalSpent:N0}   |   {ModLoc.Get("ardl.lab.upkeep")}: ${dailyUpkeep:N0}/day", 15, FontStyle.Bold, RDLabUiFactory.TextPrimary);
            RDLabUiFactory.CreateText(summary.transform, _font, $"{ModLoc.Get("ardl.finance.b2b_revenue")}: +${totalRevenue:N0}", 14, FontStyle.Bold, RDLabUiFactory.TextSuccess);
            RDLabUiFactory.CreateText(summary.transform, _font, ModLoc.Get("ardl.finance.payroll_note"), 12, FontStyle.Italic, RDLabUiFactory.TextMuted);

            var ledger = RDLabUiFactory.CreateCard(root, "FinanceLedger");
            RDLabUiFactory.CreateText(ledger.transform, _font, ModLoc.Get("ardl.finance.ledger_title"), 15, FontStyle.Bold, RDLabUiFactory.TextGold);

            if (save.FinanceLedger.Count == 0)
            {
                RDLabUiFactory.CreateText(ledger.transform, _font, ModLoc.Get("ardl.finance.empty"), 13, FontStyle.Italic, RDLabUiFactory.TextMuted);
                return;
            }

            foreach (var entry in save.FinanceLedger.Take(30))
            {
                bool isRev = B2BContractService.IsRevenueTransaction(entry.TransactionType);
                string sign = isRev ? "+" : "-";
                var col = isRev ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextMuted;
                RDLabUiFactory.CreateText(ledger.transform, _font, $"Day {entry.GameDay}  |  {entry.TransactionType}  |  {sign}${entry.Amount:N0}  |  {entry.Note}", 13, color: col);
            }
        }

        // ---------------- TAB 9: R&D UNIVERSITY & ACADEMY ----------------
        private void BuildAcademyTab(Transform root, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var courses = ctx.University.GetAllCourses();
            var buffs = ctx.University.GetActiveBuffs(save);
            bool atCampus = RDUniversityCampusController.Current != null && RDUniversityCampusController.Current.IsPlayerAtCampus;
            bool nearComputer = RDUniversityCampusController.Current != null && RDUniversityCampusController.Current.IsPlayerNearHomeComputer;
            float playerEnergy = SaveGameManager.Current != null ? SaveGameManager.Current.Energy : 100f;
            int currentDay = TimeHelper.CurrentDay;
            int dow = (int)TimeHelper.GetDayOfWeek();
            int currentHour = TimeHelper.CurrentHour;
            string nowDayName = ModLoc.Get($"ardl.uni.day.{dow}");

            // 1. Academy Summary, Current Location & Active Buffs Card
            var summaryCard = RDLabUiFactory.CreateCard(root, "AcademySummary");
            var titleRow = RDLabUiFactory.CreateHorizontalRow(summaryCard.transform, "AcademyTitleRow", 10f, 32f);
            RDLabUiFactory.CreateText(titleRow.transform, _font, ModLoc.Get("ardl.uni.title"), 17, FontStyle.Bold, RDLabUiFactory.TextGold);

            RDLabUiFactory.CreatePill(
                titleRow.transform,
                _font,
                $"{nowDayName} · {currentHour:00}:00",
                RDLabUiFactory.BgPillDark,
                RDLabUiFactory.BorderBlue,
                RDLabUiFactory.AccentCyan,
                fontSize: 12,
                height: 28f,
                paddingH: 12,
                radius: 14,
                style: FontStyle.Bold);

            string locLabel = atCampus
                ? ModLoc.Get("ardl.uni.loc_pill.university")
                : (nearComputer ? ModLoc.Get("ardl.uni.loc_pill.home_pc") : ModLoc.Get("ardl.uni.loc_pill.elsewhere"));
            RDLabUiFactory.CreatePill(
                titleRow.transform,
                _font,
                locLabel,
                atCampus ? RDLabUiFactory.BgPillGreen : (nearComputer ? RDLabUiFactory.BgCardSelected : RDLabUiFactory.BgPillDark),
                atCampus ? RDLabUiFactory.BorderGreen : (nearComputer ? RDLabUiFactory.BorderBlue : RDLabUiFactory.BorderLight),
                atCampus ? RDLabUiFactory.TextSuccess : (nearComputer ? RDLabUiFactory.AccentCyan : RDLabUiFactory.TextMuted),
                fontSize: 12,
                height: 28f,
                paddingH: 12,
                radius: 14,
                style: (atCampus || nearComputer) ? FontStyle.Bold : FontStyle.Normal);

            RDLabUiFactory.CreatePill(
                titleRow.transform,
                _font,
                ModLoc.Get("ardl.uni.energy_pill", ("energy", Mathf.RoundToInt(playerEnergy))),
                playerEnergy >= 25f ? RDLabUiFactory.BgPillDark : RDLabUiFactory.BgPillRed,
                playerEnergy >= 25f ? RDLabUiFactory.BorderLight : RDLabUiFactory.BorderRed,
                playerEnergy >= 25f ? RDLabUiFactory.TextSecondary : RDLabUiFactory.TextDanger,
                fontSize: 12,
                height: 28f,
                paddingH: 12,
                radius: 14);

            RDLabUiFactory.CreateText(summaryCard.transform, _font, ModLoc.Get("ardl.uni.subtitle"), 13, FontStyle.Normal, RDLabUiFactory.TextSecondary);

            var buffRow = RDLabUiFactory.CreateHorizontalRow(summaryCard.transform, "ActiveBuffsRow", 8f, 28f);
            RDLabUiFactory.CreatePill(buffRow.transform, _font, ModLoc.Get("ardl.uni.completed_count", ("done", buffs.CompletedCourseCount), ("total", buffs.TotalCourseCount)),
                RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderBlue, RDLabUiFactory.AccentCyan, fontSize: 12, height: 26f, paddingH: 10, radius: 10, style: FontStyle.Bold);
            RDLabUiFactory.CreatePill(buffRow.transform, _font, $"RP +{buffs.ResearchSpeedBonus * 100f:F0}%",
                RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, buffs.ResearchSpeedBonus > 0f ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextMuted, fontSize: 12, height: 26f, paddingH: 10, radius: 10);
            RDLabUiFactory.CreatePill(buffRow.transform, _font, $"{ModLoc.Get("ardl.uni.buff.cost")} -{buffs.ResearchCostReduction * 100f:F0}%",
                RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, buffs.ResearchCostReduction > 0f ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextMuted, fontSize: 12, height: 26f, paddingH: 10, radius: 10);
            RDLabUiFactory.CreatePill(buffRow.transform, _font, $"{ModLoc.Get("ardl.uni.buff.fail")} -{buffs.FailureRateReduction * 100f:F0}%",
                RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, buffs.FailureRateReduction > 0f ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextMuted, fontSize: 12, height: 26f, paddingH: 10, radius: 10);
            RDLabUiFactory.CreatePill(buffRow.transform, _font, $"{ModLoc.Get("ardl.uni.buff.quality")} +{buffs.QualityBonus:F0}",
                RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, buffs.QualityBonus > 0f ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextMuted, fontSize: 12, height: 26f, paddingH: 10, radius: 10);
            if (buffs.HasPhD)
            {
                RDLabUiFactory.CreatePill(buffRow.transform, _font, ModLoc.Get("ardl.uni.phd_badge"),
                    RDLabUiFactory.BgPillGreen, RDLabUiFactory.BorderGreen, RDLabUiFactory.TextGold, fontSize: 12, height: 26f, paddingH: 10, radius: 10, style: FontStyle.Bold);
            }

            // 1.5 Interactive Final Exam Paper (when sitting an exam at the University)
            if (!string.IsNullOrEmpty(_activeExamCourseId))
            {
                BuildInteractiveExamCard(root, ctx, _activeExamCourseId!, atCampus);
                return;
            }

            // 2. CEO Researcher Curriculum (RealLifeOverhaul-style Enrollment + Weekly Schedule + Homework + Exam)
            var ceoCard = RDLabUiFactory.CreateCard(root, "CeoCurriculumCard");
            RDLabUiFactory.CreateText(ceoCard.transform, _font, ModLoc.Get("ardl.uni.ceo_section_title"), 15, FontStyle.Bold, RDLabUiFactory.TextGold);

            foreach (var course in courses)
            {
                var capturedCourse = course;
                var progress = ctx.University.GetProgressReadOnly(save, course.CourseId);
                bool prereqsMet = ctx.University.ArePrerequisitesMet(save, course);
                bool isStudying = progress.Stage == CourseStage.Studying;
                bool isExamStage = progress.Stage == CourseStage.ExamToSit || progress.Stage == CourseStage.RetakeToSit;
                bool isPassed = progress.Completed || progress.Stage == CourseStage.Passed;
                bool inSessionNow = isStudying &&
                                    progress.LastAttendedGameDay < currentDay &&
                                    UniversityService.IsClassInSessionNow(course, progress.StudyMode, dow, currentHour);
                bool attendedToday = isStudying && progress.LastAttendedGameDay >= currentDay;

                var itemPanel = RDLabUiFactory.CreateRoundedPanel($"Course_{course.CourseId}", ceoCard.transform,
                    isPassed ? RDLabUiFactory.BgCardSelected : RDLabUiFactory.BgCardDark,
                    isPassed ? RDLabUiFactory.BorderGreen : (inSessionNow || isExamStage ? RDLabUiFactory.BorderBlue : RDLabUiFactory.BorderSubtle),
                    radius: 10);
                var itemVlg = itemPanel.AddComponent<VerticalLayoutGroup>();
                itemVlg.padding = new RectOffset(14, 14, 10, 10);
                itemVlg.spacing = 6f;
                itemVlg.childControlWidth = true;
                itemVlg.childControlHeight = true;
                itemVlg.childForceExpandWidth = true;
                itemVlg.childForceExpandHeight = false;

                var headerRow = RDLabUiFactory.CreateHorizontalRow(itemPanel.transform, "CourseHeader", 10f, 28f);
                RDLabUiFactory.CreateText(headerRow.transform, _font, $"{course.Order}. {ModLoc.Get(course.NameKey)}", 14, FontStyle.Bold,
                    isPassed ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextPrimary);

                if (isPassed)
                {
                    string gradeLabel = ModLoc.Get($"ardl.uni.grade.{(int)progress.Grade}");
                    bool isHonours = UniversityService.IsHonoursGrade(progress.Grade);
                    RDLabUiFactory.CreatePill(headerRow.transform, _font,
                        ModLoc.Get("ardl.uni.status.passed_grade", ("grade", gradeLabel), ("score", progress.ExamScore), ("day", progress.CompletedAtGameDay)),
                        RDLabUiFactory.BgPillGreen, RDLabUiFactory.BorderGreen,
                        isHonours ? RDLabUiFactory.TextGold : RDLabUiFactory.TextSuccess,
                        fontSize: 11, height: 24f, paddingH: 10, radius: 12, style: FontStyle.Bold);
                }
                else if (!prereqsMet)
                {
                    RDLabUiFactory.CreatePill(headerRow.transform, _font, ModLoc.Get("ardl.uni.status.locked"),
                        RDLabUiFactory.BgPillAmber, RDLabUiFactory.BorderAmber, RDLabUiFactory.TextWarn, fontSize: 11, height: 24f, paddingH: 10, radius: 12);
                }
                else if (isExamStage)
                {
                    bool isRetake = progress.Stage == CourseStage.RetakeToSit;
                    RDLabUiFactory.CreatePill(headerRow.transform, _font,
                        isRetake
                            ? ModLoc.Get("ardl.uni.status.retake_exam", ("score", progress.ExamScore))
                            : ModLoc.Get("ardl.uni.status.exam_to_sit"),
                        isRetake ? RDLabUiFactory.BgPillRed : RDLabUiFactory.BgPillAmber,
                        isRetake ? RDLabUiFactory.BorderRed : RDLabUiFactory.BorderAmber,
                        isRetake ? RDLabUiFactory.TextDanger : RDLabUiFactory.TextGold,
                        fontSize: 11, height: 24f, paddingH: 10, radius: 12, style: FontStyle.Bold);
                }
                else if (isStudying)
                {
                    string modeText = progress.StudyMode == CourseStudyMode.Online
                        ? ModLoc.Get("ardl.uni.mode.online")
                        : ModLoc.Get("ardl.uni.mode.campus");
                    RDLabUiFactory.CreatePill(headerRow.transform, _font,
                        $"{modeText} · {progress.SessionsAttended}/{course.RequiredSessions}",
                        RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderBlue, RDLabUiFactory.AccentCyan, fontSize: 11, height: 24f, paddingH: 10, radius: 12, style: FontStyle.Bold);

                    if (inSessionNow)
                    {
                        RDLabUiFactory.CreatePill(headerRow.transform, _font, ModLoc.Get("ardl.uni.status.in_session"),
                            RDLabUiFactory.BgPillGreen, RDLabUiFactory.BorderGreen, RDLabUiFactory.TextSuccess, fontSize: 11, height: 24f, paddingH: 10, radius: 12, style: FontStyle.Bold);
                    }
                    else if (attendedToday)
                    {
                        RDLabUiFactory.CreatePill(headerRow.transform, _font, ModLoc.Get("ardl.uni.status.attended_today"),
                            RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderGreen, RDLabUiFactory.TextSuccess, fontSize: 11, height: 24f, paddingH: 10, radius: 12);
                    }
                }
                else
                {
                    RDLabUiFactory.CreatePill(headerRow.transform, _font, ModLoc.Get("ardl.uni.status.not_enrolled"),
                        RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, RDLabUiFactory.TextMuted, fontSize: 11, height: 24f, paddingH: 10, radius: 12);
                }

                RDLabUiFactory.CreateText(itemPanel.transform, _font, ModLoc.Get(course.DescKey), 12, FontStyle.Normal, RDLabUiFactory.TextSecondary);
                RDLabUiFactory.CreateText(itemPanel.transform, _font, ModLoc.Get(course.BuffSummaryKey), 12, FontStyle.Bold, RDLabUiFactory.AccentCyan);

                if (!isPassed)
                {
                    if (!prereqsMet)
                    {
                        var reqNames = course.RequiredCourseIds
                            .Select(id => ctx.Config.GetUniversityCourse(id))
                            .Where(c => c != null)
                            .Select(c => ModLoc.Get(c!.NameKey));
                        RDLabUiFactory.CreateText(itemPanel.transform, _font,
                            ModLoc.Get("ardl.uni.prereq_label", ("reqs", string.Join(", ", reqNames))),
                            12, FontStyle.Italic, RDLabUiFactory.TextWarn);
                    }
                    else if (!isStudying && !isExamStage)
                    {
                        RDLabUiFactory.CreateText(itemPanel.transform, _font,
                            ModLoc.Get("ardl.uni.timetable_preview",
                                ("campus", UniversityService.FormatSchedule(course, CourseStudyMode.OnCampus, k => ModLoc.Get(k))),
                                ("online", UniversityService.FormatSchedule(course, CourseStudyMode.Online, k => ModLoc.Get(k))),
                                ("sessions", course.RequiredSessions)),
                            12, FontStyle.Normal, RDLabUiFactory.TextMuted);

                        var enrollRow = RDLabUiFactory.CreateHorizontalRow(itemPanel.transform, "EnrollActions", 8f, 34f);
                        float campusFee = ctx.University.CalculateEnrollmentTuition(course, CourseStudyMode.OnCampus);
                        float onlineFee = ctx.University.CalculateEnrollmentTuition(course, CourseStudyMode.Online);

                        RDLabUiFactory.CreateButton(enrollRow.transform, _font,
                            ModLoc.Get("ardl.uni.btn.enroll_campus", ("cost", campusFee.ToString("N0"))),
                            RDLabUiFactory.AccentGreenDark, () =>
                            {
                                var res = ctx.University.EnrollPlayerInCourse(save, capturedCourse.CourseId, CourseStudyMode.OnCampus, currentDay);
                                HandleActionResult(res);
                            }, preferredWidth: 250f, preferredHeight: 32f, fontSize: 12);

                        RDLabUiFactory.CreateButton(enrollRow.transform, _font,
                            ModLoc.Get("ardl.uni.btn.enroll_online", ("cost", onlineFee.ToString("N0"))),
                            RDLabUiFactory.AccentBlue, () =>
                            {
                                var res = ctx.University.EnrollPlayerInCourse(save, capturedCourse.CourseId, CourseStudyMode.Online, currentDay);
                                HandleActionResult(res);
                            }, preferredWidth: 250f, preferredHeight: 32f, fontSize: 12);
                    }
                    else
                    {
                        // Active (Studying or ExamToSit / RetakeToSit): show schedule, homework progress, and actions
                        int hwBonus = (int)Math.Round(20f * Math.Min(1f, (float)progress.HomeworkDone / Math.Max(1, course.RequiredSessions)));
                        RDLabUiFactory.CreateText(itemPanel.transform, _font,
                            ModLoc.Get("ardl.uni.hw_progress_line",
                                ("done", progress.HomeworkDone),
                                ("assigned", progress.HomeworkAssigned),
                                ("total", course.RequiredSessions),
                                ("bonus", hwBonus)),
                            12, FontStyle.Normal, progress.PendingHomework > 0 ? RDLabUiFactory.TextWarn : RDLabUiFactory.TextSuccess);

                        if (isStudying)
                        {
                            string activeSchedule = UniversityService.FormatSchedule(course, progress.StudyMode, k => ModLoc.Get(k));
                            string whereNeeded = progress.StudyMode == CourseStudyMode.Online
                                ? ModLoc.Get("ardl.uni.loc.home_computer")
                                : ModLoc.Get("ardl.uni.loc.university");

                            RDLabUiFactory.CreateText(itemPanel.transform, _font,
                                ModLoc.Get("ardl.uni.enrolled_schedule", ("schedule", activeSchedule), ("where", whereNeeded)),
                                12, FontStyle.Bold, inSessionNow ? RDLabUiFactory.TextSuccess : RDLabUiFactory.TextSecondary);
                        }
                        else
                        {
                            RDLabUiFactory.CreateText(itemPanel.transform, _font,
                                ModLoc.Get("ardl.uni.exam_info_line"),
                                12, FontStyle.Bold, RDLabUiFactory.TextGold);
                        }

                        var actionRow = RDLabUiFactory.CreateHorizontalRow(itemPanel.transform, "CourseActions", 8f, 34f);

                        if (isStudying)
                        {
                            bool atRightPlace = progress.StudyMode == CourseStudyMode.Online ? nearComputer : atCampus;
                            if (inSessionNow)
                            {
                                string btnText = progress.StudyMode == CourseStudyMode.Online
                                    ? ModLoc.Get("ardl.uni.btn.join_online_now")
                                    : ModLoc.Get("ardl.uni.btn.attend_now");
                                RDLabUiFactory.CreateButton(actionRow.transform, _font,
                                    btnText,
                                    atRightPlace ? RDLabUiFactory.AccentGreenDark : RDLabUiFactory.AccentAmber,
                                    () =>
                                    {
                                        RDUniversityCampusController.ExecuteAttendScheduledClass(ctx, capturedCourse.CourseId, atCampus, nearComputer, out var msg, out var err);
                                        ShowBanner(msg, err);
                                        RefreshView();
                                    }, preferredWidth: 215f, preferredHeight: 32f, fontSize: 12);
                            }
                            else
                            {
                                RDLabUiFactory.CreatePill(actionRow.transform, _font,
                                    attendedToday ? ModLoc.Get("ardl.uni.status.attended_today") : ModLoc.Get("ardl.uni.status.wait_next_class"),
                                    RDLabUiFactory.BgPillDark, RDLabUiFactory.BorderLight, RDLabUiFactory.TextMuted, fontSize: 11, height: 30f, paddingH: 10, radius: 10);
                            }
                        }
                        else if (isExamStage)
                        {
                            bool isRetake = progress.Stage == CourseStage.RetakeToSit;
                            bool examOpen = atCampus && UniversityService.IsExamWindowOpen(dow, currentHour);
                            string examBtnLabel = isRetake
                                ? ModLoc.Get("ardl.uni.btn.retake_exam", ("fee", ctx.University.CalculateRetakeFee(course).ToString("N0")))
                                : ModLoc.Get("ardl.uni.btn.sit_exam");

                            RDLabUiFactory.CreateButton(actionRow.transform, _font,
                                examBtnLabel,
                                examOpen ? RDLabUiFactory.AccentGreenDark : RDLabUiFactory.AccentAmber,
                                () =>
                                {
                                    var check = ctx.University.ValidateCanSitExam(save, capturedCourse.CourseId, currentDay, dow, currentHour, atCampus, playerEnergy);
                                    if (!check.Success)
                                    {
                                        ShowBanner(ModLoc.Get(check.MessageKey), isError: true);
                                        RefreshView();
                                        return;
                                    }
                                    _activeExamCourseId = capturedCourse.CourseId;
                                    _examAnswers = new[] { -1, -1, -1, -1, -1 };
                                    _bannerMessage = string.Empty;
                                    RefreshView();
                                }, preferredWidth: 215f, preferredHeight: 32f, fontSize: 12);
                        }

                        if (progress.PendingHomework > 0)
                        {
                            RDLabUiFactory.CreateButton(actionRow.transform, _font,
                                ModLoc.Get("ardl.uni.btn.do_homework_count", ("pending", progress.PendingHomework)),
                                nearComputer ? RDLabUiFactory.AccentBlue : RDLabUiFactory.AccentAmber,
                                () =>
                                {
                                    RDUniversityCampusController.ExecuteDoHomework(ctx, capturedCourse.CourseId, nearComputer, out var msg, out var err);
                                    ShowBanner(msg, err);
                                    RefreshView();
                                }, preferredWidth: 205f, preferredHeight: 32f, fontSize: 12);
                        }

                        if (isStudying)
                        {
                            var targetMode = progress.StudyMode == CourseStudyMode.Online ? CourseStudyMode.OnCampus : CourseStudyMode.Online;
                            string switchLabel = targetMode == CourseStudyMode.Online
                                ? ModLoc.Get("ardl.uni.btn.switch_online")
                                : ModLoc.Get("ardl.uni.btn.switch_campus");
                            RDLabUiFactory.CreateButton(actionRow.transform, _font,
                                switchLabel,
                                RDLabUiFactory.BgPillDark, () =>
                                {
                                    var res = ctx.University.SwitchStudyMode(save, capturedCourse.CourseId, targetMode);
                                    HandleActionResult(res);
                                }, preferredWidth: 185f, preferredHeight: 32f, fontSize: 11, textColor: RDLabUiFactory.TextSecondary);
                        }

                        RDLabUiFactory.CreateButton(actionRow.transform, _font,
                            ModLoc.Get("ardl.uni.btn.withdraw"),
                            RDLabUiFactory.BgPillRed, () =>
                            {
                                var res = ctx.University.WithdrawFromCourse(save, capturedCourse.CourseId);
                                HandleActionResult(res);
                            }, preferredWidth: 100f, preferredHeight: 32f, fontSize: 11, textColor: RDLabUiFactory.TextDanger);
                    }
                }
            }

            // 3. Research Staff University Training Section
            var staffCard = RDLabUiFactory.CreateCard(root, "StaffUniversityCard");
            RDLabUiFactory.CreateText(staffCard.transform, _font, ModLoc.Get("ardl.uni.staff_section_title"), 15, FontStyle.Bold, RDLabUiFactory.TextGold);
            RDLabUiFactory.CreateText(staffCard.transform, _font, ModLoc.Get("ardl.uni.staff_section_desc"), 12, FontStyle.Normal, RDLabUiFactory.TextSecondary);

            if (courses.Count > 0)
            {
                _staffTrainCourseIndex = Mathf.Clamp(_staffTrainCourseIndex, 0, courses.Count - 1);
                var selectedCourse = courses[_staffTrainCourseIndex];

                var pickerRow = RDLabUiFactory.CreateHorizontalRow(staffCard.transform, "StaffCoursePicker", 6f, 32f);
                for (int i = 0; i < courses.Count; i++)
                {
                    int idx = i;
                    bool isSel = idx == _staffTrainCourseIndex;
                    RDLabUiFactory.CreateButton(pickerRow.transform, _font,
                        $"{courses[i].Order}. {ModLoc.Get(courses[i].NameKey)}",
                        isSel ? RDLabUiFactory.AccentBlue : RDLabUiFactory.BgPillDark,
                        () =>
                        {
                            _staffTrainCourseIndex = idx;
                            RefreshView();
                        },
                        preferredWidth: 185f,
                        preferredHeight: 30f,
                        fontSize: 11,
                        textColor: isSel ? Color.white : RDLabUiFactory.TextSecondary,
                        radius: 8);
                }

                RDLabUiFactory.CreateText(staffCard.transform, _font,
                    ModLoc.Get("ardl.uni.staff_course_info",
                        ("course", ModLoc.Get(selectedCourse.NameKey)),
                        ("cost", selectedCourse.StaffTuition.ToString("N0")),
                        ("days", selectedCourse.StaffDurationDays),
                        ("primary", selectedCourse.StaffPrimarySkillGain),
                        ("research", selectedCourse.StaffResearchSkillGain)),
                    12, FontStyle.Bold, RDLabUiFactory.AccentCyan);

                var lab = GetSelectedLab(ctx);
                var staffList = lab != null
                    ? ctx.LabManager.GetLabStaff(save, lab.LabId)
                    : save.Researchers;

                if (staffList.Count == 0)
                {
                    RDLabUiFactory.CreateText(staffCard.transform, _font, ModLoc.Get("ardl.uni.staff_empty"), 13, FontStyle.Italic, RDLabUiFactory.TextMuted);
                }
                else
                {
                    foreach (var r in staffList)
                    {
                        var capturedR = r;
                        var row = RDLabUiFactory.CreateHorizontalRow(staffCard.transform, $"StaffTrain_{r.ResearcherId}", 10f, 36f);
                        int primaryVal = r.Skills.GetPrimarySkill(r.Role);
                        int doneCount = r.CompletedCourseIds?.Count ?? 0;

                        RDLabUiFactory.CreateText(row.transform, _font,
                            $"{r.FullName}  ({r.Role})  ·  Skill {primaryVal} / R&D {r.Skills.Research}  ·  {doneCount}/{courses.Count}",
                            13, FontStyle.Normal, RDLabUiFactory.TextPrimary);

                        bool alreadyDone = r.CompletedCourseIds != null &&
                                           r.CompletedCourseIds.Any(id => string.Equals(id, selectedCourse.CourseId, StringComparison.OrdinalIgnoreCase));

                        if (r.IsInUniversityTraining)
                        {
                            RDLabUiFactory.CreatePill(row.transform, _font,
                                ModLoc.Get("ardl.uni.staff_in_training", ("day", r.TrainingCompleteDay)),
                                RDLabUiFactory.BgPillAmber, RDLabUiFactory.BorderAmber, RDLabUiFactory.TextWarn, fontSize: 11, height: 28f, paddingH: 12, radius: 12);
                        }
                        else if (alreadyDone)
                        {
                            RDLabUiFactory.CreatePill(row.transform, _font,
                                ModLoc.Get("ardl.uni.staff_certified"),
                                RDLabUiFactory.BgPillGreen, RDLabUiFactory.BorderGreen, RDLabUiFactory.TextSuccess, fontSize: 11, height: 28f, paddingH: 12, radius: 12, style: FontStyle.Bold);
                        }
                        else
                        {
                            RDLabUiFactory.CreateButton(row.transform, _font,
                                ModLoc.Get("ardl.uni.btn.send_staff", ("cost", selectedCourse.StaffTuition.ToString("N0")), ("days", selectedCourse.StaffDurationDays)),
                                RDLabUiFactory.AccentBlue, () =>
                                {
                                    var res = ctx.University.EnrollStaffInCourse(save, capturedR.ResearcherId, selectedCourse.CourseId, TimeHelper.CurrentDay);
                                    HandleActionResult(res);
                                }, preferredWidth: 210f, preferredHeight: 30f, fontSize: 12);
                        }
                    }
                }
            }
        }

        private void BuildInteractiveExamCard(Transform root, RDRuntimeContext ctx, string courseId, bool atCampus)
        {
            var save = ctx.SaveManager.CurrentData;
            var course = ctx.Config.GetUniversityCourse(courseId);
            if (course == null)
            {
                _activeExamCourseId = null;
                return;
            }

            var progress = ctx.University.GetProgressReadOnly(save, courseId);
            var questions = ExamQuestionBank.GetQuestionsForCourse(courseId);
            if (_examAnswers.Length != questions.Length)
                _examAnswers = Enumerable.Repeat(-1, questions.Length).ToArray();

            int hwBonus = (int)Math.Round(20f * Math.Min(1f, (float)progress.HomeworkDone / Math.Max(1, course.RequiredSessions)));
            int answeredCount = _examAnswers.Count(a => a >= 0);

            var examCard = RDLabUiFactory.CreateCard(root, "InteractiveExamCard");
            RDLabUiFactory.CreateText(examCard.transform, _font,
                ModLoc.Get("ardl.uni.exam.paper_title", ("course", ModLoc.Get(course.NameKey))),
                17, FontStyle.Bold, RDLabUiFactory.TextGold);

            RDLabUiFactory.CreateText(examCard.transform, _font,
                ModLoc.Get("ardl.uni.exam.paper_rules", ("hw", hwBonus)),
                12, FontStyle.Normal, RDLabUiFactory.TextSecondary);

            string[] letters = { "A", "B", "C" };
            for (int qIdx = 0; qIdx < questions.Length; qIdx++)
            {
                int capturedQ = qIdx;
                var q = questions[qIdx];

                var qPanel = RDLabUiFactory.CreateRoundedPanel($"ExamQ_{qIdx}", examCard.transform,
                    RDLabUiFactory.BgCardDark,
                    _examAnswers[qIdx] >= 0 ? RDLabUiFactory.BorderBlue : RDLabUiFactory.BorderSubtle,
                    radius: 8);
                var qVlg = qPanel.AddComponent<VerticalLayoutGroup>();
                qVlg.padding = new RectOffset(12, 12, 8, 8);
                qVlg.spacing = 6f;
                qVlg.childControlWidth = true;
                qVlg.childControlHeight = true;
                qVlg.childForceExpandWidth = true;
                qVlg.childForceExpandHeight = false;

                RDLabUiFactory.CreateText(qPanel.transform, _font,
                    $"Q{qIdx + 1}. {ModLoc.Get(q.QuestionKey)}",
                    13, FontStyle.Bold, RDLabUiFactory.TextPrimary);

                for (int oIdx = 0; oIdx < q.OptionKeys.Length; oIdx++)
                {
                    int capturedOpt = oIdx;
                    bool selected = _examAnswers[qIdx] == oIdx;
                    string optText = $"  {letters[oIdx]}. {ModLoc.Get(q.OptionKeys[oIdx])}";
                    RDLabUiFactory.CreateButton(qPanel.transform, _font,
                        optText,
                        selected ? RDLabUiFactory.AccentBlue : RDLabUiFactory.BgPillDark,
                        () =>
                        {
                            _examAnswers[capturedQ] = capturedOpt;
                            RefreshView();
                        },
                        preferredWidth: 760f,
                        preferredHeight: 30f,
                        fontSize: 12,
                        textColor: selected ? Color.white : RDLabUiFactory.TextSecondary,
                        radius: 6);
                }
            }

            var footerRow = RDLabUiFactory.CreateHorizontalRow(examCard.transform, "ExamFooter", 10f, 38f);
            bool allAnswered = answeredCount >= questions.Length;

            RDLabUiFactory.CreateButton(footerRow.transform, _font,
                allAnswered
                    ? ModLoc.Get("ardl.uni.exam.btn_submit")
                    : ModLoc.Get("ardl.uni.exam.btn_answer_all", ("done", answeredCount), ("total", questions.Length)),
                allAnswered ? RDLabUiFactory.AccentGreenDark : RDLabUiFactory.AccentMuted,
                () =>
                {
                    if (!allAnswered)
                    {
                        ShowBanner(ModLoc.Get("ardl.uni.exam.err_incomplete"), isError: true);
                        RefreshView();
                        return;
                    }
                    RDUniversityCampusController.ExecuteSubmitFinalExam(ctx, courseId, _examAnswers, atCampus, out var msg, out var err);
                    _activeExamCourseId = null;
                    ShowBanner(msg, err);
                    RefreshView();
                }, preferredWidth: 260f, preferredHeight: 36f, fontSize: 13);

            RDLabUiFactory.CreateButton(footerRow.transform, _font,
                ModLoc.Get("ardl.uni.exam.btn_cancel"),
                RDLabUiFactory.BgPillDark,
                () =>
                {
                    _activeExamCourseId = null;
                    RefreshView();
                }, preferredWidth: 140f, preferredHeight: 36f, fontSize: 12, textColor: RDLabUiFactory.TextSecondary);
        }

        private void HandleActionResult(ActionResult res)
        {
            if (_ctx == null)
                return;

            if (res.Success)
            {
                _ctx.SaveManager.SaveToCurrentGame(markGameDirty: true);
                if (!string.IsNullOrEmpty(res.MessageKey))
                    ShowBanner(ModLoc.Get(res.MessageKey), isError: false);
            }
            else
            {
                ShowBanner(ModLoc.Get(res.MessageKey), isError: true);
            }

            RefreshView();
        }

        private string GenerateRandomProjectName(string categoryId)
        {
            string[] prefixes = categoryId switch
            {
                "electronics" => new[] { "Nova", "Aero", "Volt", "Lumina", "Hyper", "Pulse", "Stratos", "Nexa", "Zenith", "Vortex" },
                "beverages" => new[] { "Velvet", "Solstice", "Nordic", "Amber", "Spark", "Botanica", "Aura", "Summit", "Breeze", "Crest" },
                "food" => new[] { "Artisan", "Golden", "Harvest", "Savory", "Crunch", "Hearth", "Prime", "Bistro", "Velour", "Craft" },
                "clothing" => new[] { "Vanguard", "Solis", "Aether", "Mode", "Urban", "Loom", "Atelier", "Prism", "Sable", "Forma" },
                "cosmetics" => new[] { "Lumi", "PureSilk", "Flora", "Eclat", "Dew", "Velvet", "Celeste", "Radiance", "Serene", "Bloom" },
                "furniture" => new[] { "Nordic", "Modu", "ZenCraft", "Kanso", "Luxe", "Haven", "Atelier", "Timber", "Arc", "Linea" },
                "fitness" => new[] { "Apex", "Kinetic", "Stride", "Flex", "Titan", "Pulse", "Enduro", "Velo", "Core", "Aero" },
                "jewelry" => new[] { "Aurelia", "Celeste", "Sovereign", "Lumiere", "Veritas", "Regalia", "Opaline", "Solitaire", "Crown", "Elysium" },
                _ => new[] { "Nova", "Apex", "Zenith", "Aura", "Prime", "Vanguard", "Lumina", "Pulse", "Craft", "Stratos" }
            };

            string[] cores = categoryId switch
            {
                "electronics" => new[] { "Core", "Edge", "Link", "Pad", "Wave", "Sync", "Spark", "Drive", "Sense", "Beam" },
                "beverages" => new[] { "Brew", "Fizz", "Roast", "Mist", "Elixir", "Infusion", "Tonic", "Blend", "Nectar", "Drop" },
                "food" => new[] { "Bite", "Crisp", "Delight", "Reserve", "Select", "Crunch", "Truffle", "Bake", "Fusion", "Roast" },
                "clothing" => new[] { "Weave", "Fit", "Line", "Edit", "Silhouette", "Cut", "Drape", "Thread", "Wear", "Style" },
                "cosmetics" => new[] { "Glow", "Serum", "Elixir", "Veil", "Essence", "Mist", "Touch", "Luster", "Balm", "Drop" },
                "furniture" => new[] { "Form", "Living", "Loft", "Studio", "Frame", "Curve", "Suite", "Rest", "Craft", "Space" },
                "fitness" => new[] { "Pro", "Track", "Force", "Grip", "Boost", "Flow", "Band", "Gear", "Zone", "Sprint" },
                "jewelry" => new[] { "Pendant", "Crest", "Signet", "Band", "Halo", "Facet", "Charm", "Locket", "Pearl", "Tiara" },
                _ => new[] { "Series", "Line", "Edition", "Prototype", "Concept", "Design", "Model", "Studio", "Craft", "Wave" }
            };

            string[] suffixes = { "V1", "V2", "Pro", "Air", "One", "X", "S", "Lite", "Plus", "Max", "Elite", "2026" };

            string p = prefixes[_nameRng.Next(prefixes.Length)];
            string c = cores[_nameRng.Next(cores.Length)];
            string s = suffixes[_nameRng.Next(suffixes.Length)];
            return $"{p} {c} {s}";
        }

        private static string LocalizeLabStatus(LabStatus status) => ModLoc.Get("ardl.lab.status." + status.ToString().ToLowerInvariant());
        private static string LocalizeRole(ResearcherRole role) => ModLoc.Get("ardl.role." + role.ToString().ToLowerInvariant());
        private static string LocalizeSegment(CustomerSegment seg) => ModLoc.Get("ardl.segment." + seg.ToString().ToLowerInvariant());
        private static string LocalizeStage(ResearchStage stage) => ModLoc.Get("ardl.stage." + stage.ToString().ToLowerInvariant());
        private static string LocalizeArchetype(CompetitorArchetype arch) => ModLoc.Get("ardl.comp.arch." + arch.ToString().ToLowerInvariant());

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }
    }
}
