#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Models;
using AdvancedRDLab.Plugin;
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
    /// R&D Manager App hosted natively inside Big Ambitions' FullMenu (top app bar) and HUD SmartphoneUI,
    /// cloned directly from RLO's CompanyApp (AppShell + InfoBox + DataTable) pattern.
    /// </summary>
    public sealed class RDLabPhoneApp : MonoBehaviour
    {
        private const string AppId = "AdvancedRDLab_Manager";
        private const int AccentBlueRgb = 0x2563EB; // RLO CompanyApp corporate blue

        private static readonly string[] TabKeys =
        {
            "ardl.tab.dashboard",
            "ardl.tab.projects",
            "ardl.tab.laboratory",
            "ardl.tab.staff",
            "ardl.tab.market",
            "ardl.tab.catalog",
            "ardl.tab.competitors",
            "ardl.tab.finance"
        };

        private static readonly RDTableSpec DashboardSpec = new RDTableSpec()
            .Column("ardl.tab.laboratory", 380f, RDTableSort.Text, flexible: true)
            .Column("ardl.tab.staff", 190f, RDTableSort.Number)
            .Column("ardl.tab.projects", 190f, RDTableSort.Number)
            .Column("ardl.tab.finance", 220f, RDTableSort.Money)
            .Column("ardl.uni_app.col.status", 240f, RDTableSort.Text, right: true)
            .Empty("ardl.lab.none_short");

        private static readonly RDTableSpec ProjectsSpec = new RDTableSpec()
            .Column("ardl.tab.projects", 360f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.type", 220f, RDTableSort.Text)
            .Column("ardl.uni_app.col.score", 170f, RDTableSort.Number)
            .Column("ardl.tab.staff", 160f, RDTableSort.Number)
            .Column("ardl.uni_app.col.fee", 200f, RDTableSort.Money)
            .Column("ardl.uni_app.col.status", 240f, RDTableSort.Text, right: true)
            .Empty("ardl.project.empty");

        private static readonly RDTableSpec LabSpec = new RDTableSpec()
            .Column("ardl.eq.title", 420f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.type", 240f, RDTableSort.Text)
            .Column("ardl.uni_app.col.fee", 200f, RDTableSort.Money)
            .Column("ardl.uni_app.col.status", 260f, RDTableSort.Text, right: true)
            .Empty("ardl.lab.none_short");

        private static readonly RDTableSpec StaffSpec = new RDTableSpec()
            .Column("ardl.tab.staff", 360f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.type", 240f, RDTableSort.Text)
            .Column("ardl.uni_app.col.score", 180f, RDTableSort.Number)
            .Column("ardl.uni_app.col.fee", 180f, RDTableSort.Money)
            .Column("ardl.uni_app.col.status", 240f, RDTableSort.Text, right: true)
            .Empty("ardl.staff.none_native");

        private static readonly RDTableSpec MarketSpec = new RDTableSpec()
            .Column("ardl.tab.market", 380f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.type", 220f, RDTableSort.Text)
            .Column("ardl.uni_app.col.score", 220f, RDTableSort.Number)
            .Column("ardl.uni_app.col.completed_day", 200f, RDTableSort.Number, right: true)
            .Empty("ardl.market.empty");

        private static readonly RDTableSpec CatalogSpec = new RDTableSpec()
            .Column("ardl.tab.catalog", 360f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.type", 220f, RDTableSort.Text)
            .Column("ardl.uni_app.col.score", 170f, RDTableSort.Number)
            .Column("ardl.uni_app.col.fee", 200f, RDTableSort.Money)
            .Column("ardl.uni_app.col.status", 250f, RDTableSort.Text, right: true)
            .Empty("ardl.catalog.empty");

        private static readonly RDTableSpec CompetitorsSpec = new RDTableSpec()
            .Column("ardl.tab.competitors", 380f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.type", 240f, RDTableSort.Text)
            .Column("ardl.uni_app.col.fee", 220f, RDTableSort.Money)
            .Column("ardl.uni_app.col.status", 240f, RDTableSort.Text, right: true)
            .Empty("ardl.b2b.empty");

        private static readonly RDTableSpec FinanceSpec = new RDTableSpec()
            .Column("ardl.tab.finance", 520f, RDTableSort.Text, flexible: true)
            .Column("ardl.uni_app.col.fee", 280f, RDTableSort.Money, right: true)
            .Empty("ardl.lab.none_short");

        private RDRuntimeContext? _ctx;
        private RDPhoneAppHost? _host;
        private RDAppShell? _shell;
        private RDDataTable? _table;

        private readonly List<RDTableRow> _rows = new(48);
        private int _usedRows;

        private RDTab _activeTab = RDTab.Dashboard;
        private string? _selectedLabId;
        private string? _pickedRowId;

        // Project creation / Market research selector state
        private int _newProjCatIndex;
        private int _newProjTierIndex;
        private int _newProjSegIndex = 1;
        private int _mrCatIndex;
        private int _mrSegIndex = 1;

        private string _lastNotice = string.Empty;
        private bool _lastNoticeError;
        private float _nextInstallAttemptTime;
        private float _nextLiveRefreshTime;

        public Action? OnOpenUniversityAppRequested { get; set; }
        public Action? OnOpenHiringAppRequested { get; set; }
        public bool IsOpen => _host != null && _host.Showing;

        public static RDLabPhoneApp Create(RDRuntimeContext context)
        {
            var host = new GameObject("AdvancedRDLab_PhoneAppRoot");
            DontDestroyOnLoad(host);
            var app = host.AddComponent<RDLabPhoneApp>();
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
                () => ModLoc.Get("ardl.app.title"),
                () => RDIconGenerator.GetOrCreateRDManagerAppIconSprite(),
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

            if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
            {
                SetWindowVisible(!IsOpen);
            }

            if (IsOpen && Time.unscaledTime >= _nextLiveRefreshTime)
            {
                _nextLiveRefreshTime = Time.unscaledTime + 2.5f;
                UpdateBadge();
            }
        }

        public void SetWindowVisible(bool visible)
        {
            if (visible)
            {
                if (_ctx != null)
                {
                    try { _ctx.LabManager.SyncWithNativeWorld(_ctx.SaveManager.CurrentData, TimeHelper.CurrentDay); }
                    catch { /* ignore */ }
                }
                _host?.Open();
                RefreshView();
            }
            else
            {
                _host?.Close();
            }
        }

        public void OpenToTab(RDTab tab)
        {
            if (tab == RDTab.Academy)
            {
                OnOpenUniversityAppRequested?.Invoke();
                return;
            }
            _activeTab = tab;
            _pickedRowId = null;
            SetWindowVisible(true);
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
            int pending = save.PendingDecisions.Count(d => !d.Resolved) + _ctx.B2BContracts.GetPendingOffers(save).Count;
            _host.SetBadge(pending);
        }

        private GameObject? BuildAppPanel(FullMenu menu, Transform dormant)
        {
            _shell = RDAppShell.Make(menu, dormant, AppId, AccentBlueRgb);
            if (_shell == null || !_shell.SetTabCount(TabKeys.Length))
            {
                if (_shell != null) DestroyImmediate(_shell.Root);
                _shell = null;
                return null;
            }

            RefreshTabLabels();
            for (int i = 0; i < TabKeys.Length; i++)
            {
                int tabIndex = i;
                RDGameUiClone.Rewire(_shell.Tabs[i], () => SwitchTab((RDTab)tabIndex));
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
            if (_shell == null || _shell.TabLabels.Length < TabKeys.Length) return;
            for (int i = 0; i < TabKeys.Length; i++)
                RDGameUiClone.Key(_shell.TabLabels[i], TabKeys[i]);
        }

        private void OnAppOpened()
        {
            if (_ctx != null)
            {
                try { _ctx.LabManager.SyncWithNativeWorld(_ctx.SaveManager.CurrentData, TimeHelper.CurrentDay); }
                catch { /* ignore */ }
            }
            RefreshTabLabels();
            RefreshView();
        }

        private void OnAppClosed()
        {
            _lastNotice = string.Empty;
        }

        private void SwitchTab(RDTab tab)
        {
            if (_activeTab == tab && _pickedRowId == null) return;
            _activeTab = tab;
            _pickedRowId = null;
            _lastNotice = string.Empty;
            _shell?.Box.ScrollToTop();
            RefreshView();
        }

        private void OnRowSelected(RDTableRow? row)
        {
            if (row == null || !row.Pick) return;
            _pickedRowId = row.Id;
            if (row.Id.StartsWith("lab:", StringComparison.Ordinal))
                _selectedLabId = row.Id.Substring(4);
            _lastNotice = string.Empty;
            _shell?.Box.ScrollToTop();
            RefreshView();
        }

        private void CloseDetail()
        {
            _pickedRowId = null;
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

        private LaboratoryData? GetSelectedLab(RDRuntimeContext ctx)
        {
            var labs = ctx.LabManager.GetActiveLabs(ctx.SaveManager.CurrentData);
            if (labs.Count == 0) { _selectedLabId = null; return null; }
            var found = labs.FirstOrDefault(l => l.LabId == _selectedLabId);
            if (found != null) return found;
            _selectedLabId = labs[0].LabId;
            return labs[0];
        }

        public void RefreshView()
        {
            if (_ctx == null || _shell == null || _table == null || !IsOpen) return;

            try
            {
                var save = _ctx.SaveManager.CurrentData;
                var labs = _ctx.LabManager.GetActiveLabs(save);
                int activeProj = save.Projects.Count(p => p.Stage != ResearchStage.Completed && p.Stage != ResearchStage.Cancelled);
                int pendingDec = save.PendingDecisions.Count(d => !d.Resolved);

                string headline = $"{ModLoc.Get("ardl.app.title")}: {labs.Count} {ModLoc.Get("ardl.tab.laboratory")} · {activeProj} {ModLoc.Get("ardl.tab.projects")}";
                if (pendingDec > 0) headline += $" · {pendingDec} !";
                RDGameUiClone.Words(_shell.Header, headline);
                _shell.ShowTab(Mathf.Clamp((int)_activeTab, 0, TabKeys.Length - 1));

                _usedRows = 0;
                RDInfoBox box = _shell.Box;
                box.Clear();

                RDTableSpec spec = _activeTab switch
                {
                    RDTab.Dashboard => WriteDashboardTab(box, _ctx),
                    RDTab.Projects => WriteProjectsTab(box, _ctx),
                    RDTab.Laboratory => WriteLaboratoryTab(box, _ctx),
                    RDTab.Staff => WriteStaffTab(box, _ctx),
                    RDTab.MarketResearch => WriteMarketTab(box, _ctx),
                    RDTab.Catalog => WriteCatalogTab(box, _ctx),
                    RDTab.Competitors => WriteCompetitorsTab(box, _ctx),
                    RDTab.Finance => WriteFinanceTab(box, _ctx),
                    _ => WriteDashboardTab(box, _ctx)
                };

                if (_usedRows < _rows.Count)
                    _rows.RemoveRange(_usedRows, _rows.Count - _usedRows);

                box.Done();
                _table.Show(spec, _rows, _pickedRowId);
            }
            catch (Exception ex)
            {
                ModLogger.Error("Error in RDLabPhoneApp.RefreshView", ex);
            }
        }

        // ==================== TAB 0: DASHBOARD ====================
        private RDTableSpec WriteDashboardTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var labs = ctx.LabManager.GetActiveLabs(save);
            var pendingDecisions = save.PendingDecisions.Where(d => !d.Resolved).ToList();

            ResearchDecisionEvent? pickedDec = null;
            foreach (var dec in pendingDecisions)
            {
                string rowId = "dec:" + dec.EventId;
                RDTableRow row = NextRow(rowId);
                row.Pinned = true;
                row.Set(0, "! " + ModLoc.Get(dec.TitleKey), RDCellTone.Yellow);
                row.Set(1, "-");
                row.Set(2, "-");
                row.Set(3, "-");
                row.Set(4, "CEO Decision", RDCellTone.Yellow);
                if (_pickedRowId == rowId) pickedDec = dec;
            }

            LaboratoryData? pickedLab = null;
            foreach (var lab in labs)
            {
                string rowId = "lab:" + lab.LabId;
                RDTableRow row = NextRow(rowId);
                int staffCnt = ctx.LabManager.GetActiveLabStaff(save, lab.LabId, ModSettingsState.RequireShiftForActiveStaff).Count;
                int projCnt = ctx.ProjectManager.GetActiveProjects(save, lab.LabId).Count;
                float upkeep = ctx.LabManager.CalculateDailyFacilityUpkeep(lab);
                bool working = ctx.LabManager.IsLabActivelyStaffedNow(lab, TimeHelper.CurrentHour, ModSettingsState.RequireShiftForActiveStaff);

                row.Set(0, $"{lab.DisplayName} (T{lab.Tier})");
                row.Set(1, staffCnt.ToString(), staffCnt);
                row.Set(2, projCnt.ToString(), projCnt);
                row.Set(3, $"${upkeep:N0}/d", upkeep);
                row.Set(4, working ? ModLoc.Get("ardl.staff.status.active") : lab.Status.ToString(), working ? RDCellTone.Green : RDCellTone.Yellow);

                if (_pickedRowId == rowId) pickedLab = lab;
            }

            if (pickedDec != null)
            {
                box.Title(ModLoc.Get(pickedDec.TitleKey));
                box.Chip("CEO Decision", RDCellTone.Yellow);
                box.Note(ModLoc.Get(pickedDec.DescriptionKey));
                WriteNoticeIfAny(box);

                Transform btns = box.ButtonRow();
                var evId = pickedDec.EventId;
                foreach (var ch in pickedDec.Choices)
                {
                    var chId = ch.ChoiceId;
                    RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, ModLoc.Get(ch.LabelKey), () =>
                    {
                        var res = ctx.ProjectManager.ResolveDecision(save, evId, chId, TimeHelper.CurrentDay);
                        _pickedRowId = null;
                        HandleActionResult(res);
                    });
                }
                RDInfoBox.ButtonWords(box.ButtonRow(), RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return DashboardSpec;
            }

            var activeLab = pickedLab ?? GetSelectedLab(ctx);
            if (activeLab == null)
            {
                box.Title(ModLoc.Get("ardl.app.title"));
                box.Note(ModLoc.Get("ardl.lab.none_guide"));
                WriteNoticeIfAny(box);
                Transform btns = box.ButtonRow();
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, "Sync Labs", () =>
                {
                    ctx.LabManager.SyncWithNativeWorld(save, TimeHelper.CurrentDay);
                    RefreshView();
                });
                if (OnOpenUniversityAppRequested != null)
                    RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.title"), () => OnOpenUniversityAppRequested?.Invoke());
                return DashboardSpec;
            }

            var tierCfg = ctx.Config.GetLabTier(activeLab.Tier);
            var staff = ctx.LabManager.GetLabStaff(save, activeLab.LabId);
            var activeStaff = ctx.LabManager.GetActiveLabStaff(save, activeLab.LabId, ModSettingsState.RequireShiftForActiveStaff);
            var activeProjects = ctx.ProjectManager.GetActiveProjects(save, activeLab.LabId);

            box.Title(activeLab.DisplayName);
            box.Subtitle($"Tier {activeLab.Tier} · {ModLoc.Get(tierCfg.NameKey)}");
            box.Chip(activeLab.Status.ToString(), activeLab.Status == LabStatus.Operational ? RDCellTone.Green : RDCellTone.Yellow);
            WriteNoticeIfAny(box);

            box.SectionWords(ModLoc.Get("ardl.tab.dashboard"));
            box.RowWords(ModLoc.Get("ardl.tab.staff"), $"{activeStaff.Count} / {staff.Count}");
            box.RowWords(ModLoc.Get("ardl.tab.projects"), $"{activeProjects.Count} / {tierCfg.ResearchSlots}");
            box.RowWords(ModLoc.Get("ardl.tab.catalog"), save.Products.Count.ToString());
            box.RowWords(ModLoc.Get("ardl.tab.finance"), $"${ctx.Economy.GetPlayerMoney():N0}");

            Transform actRow = box.ButtonRow();
            RDInfoBox.ButtonWords(actRow, RDInfoBox.Positive, ModLoc.Get("ardl.tab.projects"), () => SwitchTab(RDTab.Projects));
            if (OnOpenUniversityAppRequested != null)
                RDInfoBox.ButtonWords(actRow, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.title"), () => OnOpenUniversityAppRequested?.Invoke());
            box.FooterNote("Shortcut [F8]");
            return DashboardSpec;
        }

        // ==================== TAB 1: PROJECTS ====================
        private RDTableSpec WriteProjectsTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var lab = GetSelectedLab(ctx);
            if (lab == null)
            {
                WriteCreateProjectBox(box, ctx, null);
                return ProjectsSpec;
            }

            var projects = ctx.ProjectManager.GetActiveProjects(save, lab.LabId);
            ResearchProjectData? picked = null;

            foreach (var p in projects)
            {
                string rowId = "proj:" + p.ProjectId;
                RDTableRow row = NextRow(rowId);
                var cat = ctx.Config.GetCategory(p.Concept.CategoryId);
                float pct = p.RequiredRP > 0f ? Mathf.Clamp01(p.ProgressRP / p.RequiredRP) * 100f : 100f;
                int assignedCount = save.Researchers.Count(r => r.AssignedProjectId == p.ProjectId);

                row.Set(0, $"{p.Concept.ProductName} (T{p.Concept.ProductTier})");
                row.Set(1, ModLoc.Get(cat.NameKey));
                row.Set(2, $"{pct:F0}%", pct);
                row.Set(3, assignedCount.ToString(), assignedCount);
                row.Set(4, $"${p.Budget:N0}", p.Budget);
                row.Set(5, p.Stage.ToString(), p.Stage == ResearchStage.ReadyForLaunch ? RDCellTone.Green : RDCellTone.Plain);

                if (_pickedRowId == rowId) picked = p;
            }

            if (picked != null)
            {
                WriteProjectDetail(box, ctx, lab, picked);
                return ProjectsSpec;
            }

            // Default left pane: Create New Project form (using native Selectors!)
            WriteCreateProjectBox(box, ctx, lab);
            return ProjectsSpec;
        }

        private void WriteCreateProjectBox(RDInfoBox box, RDRuntimeContext ctx, LaboratoryData? lab)
        {
            var save = ctx.SaveManager.CurrentData;
            var categories = ctx.Config.Categories;
            var segments = (CustomerSegment[])Enum.GetValues(typeof(CustomerSegment));
            int maxTier = lab != null ? Math.Max(1, ctx.Config.GetLabTier(lab.Tier).MaxProductTier) : 5;

            _newProjCatIndex = Mathf.Clamp(_newProjCatIndex, 0, Math.Max(0, categories.Count - 1));
            _newProjTierIndex = Mathf.Clamp(_newProjTierIndex, 0, maxTier - 1);
            _newProjSegIndex = Mathf.Clamp(_newProjSegIndex, 0, segments.Length - 1);

            var cat = categories[_newProjCatIndex];
            int tierNum = _newProjTierIndex + 1;
            var tierCfg = ctx.Config.GetProductTier(tierNum);
            var seg = segments[_newProjSegIndex];

            var previewConcept = new ProductConceptData
            {
                CategoryId = cat.CategoryId,
                ProductName = $"{ModLoc.Get(cat.NameKey)} T{tierNum}",
                ProductTier = tierNum,
                TargetSegment = seg
            };
            float budget = (float)Math.Round(tierCfg.BaseProjectBudget * ModSettingsState.ResearchCostMultiplier, 0);

            box.Title(ModLoc.Get("ardl.project.new_title"));
            box.Subtitle(lab != null ? $"{lab.DisplayName} · Tier {lab.Tier}" : ModLoc.Get("ardl.lab.none_short"));
            if (lab == null)
                box.Line(ModLoc.Get("ardl.lab.none_guide"), RDCellTone.Yellow);
            WriteNoticeIfAny(box);

            box.SectionWords(ModLoc.Get("ardl.tab.projects"));
            if (box.HasSelector)
            {
                box.Selector(categories.Count, _newProjCatIndex, i => ModLoc.Get(categories[i].NameKey), i => { _newProjCatIndex = i; RefreshView(); });
                box.Selector(maxTier, _newProjTierIndex, i => $"Tier {i + 1} (${ctx.Config.GetProductTier(i + 1).BaseProjectBudget * ModSettingsState.ResearchCostMultiplier:N0})", i => { _newProjTierIndex = i; RefreshView(); });
                box.Selector(segments.Length, _newProjSegIndex, i => segments[i].ToString(), i => { _newProjSegIndex = i; RefreshView(); });
            }

            box.RowWords(ModLoc.Get("ardl.uni_app.col.fee"), $"${budget:N0}");
            if (lab != null)
            {
                var staff = ctx.LabManager.GetActiveLabStaff(save, lab.LabId, ModSettingsState.RequireShiftForActiveStaff);
                var feas = RDFormulas.CalculateFeasibility(lab, previewConcept, budget, staff, ctx.Config, null);
                box.RowWords("Feasibility", $"{feas.FeasibilityScore:F0}/100", feas.FeasibilityScore >= 65f ? RDCellTone.Green : RDCellTone.Yellow);
                box.RowWords("Risk Est.", $"{feas.EstimatedRisk * 100f:F0}%", feas.EstimatedRisk <= 0.3f ? RDCellTone.Green : RDCellTone.Yellow);
            }

            Transform btns = box.ButtonRow();
            RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, $"{ModLoc.Get("ardl.project.action.create")} (${budget:N0})", () =>
            {
                if (lab == null)
                {
                    ShowNotice(ModLoc.Get("ardl.lab.none_guide"), true);
                    return;
                }
                var res = ctx.ProjectManager.CreateProject(save, lab, previewConcept, budget, TimeHelper.CurrentDay, null, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireShiftForActiveStaff);
                HandleActionResult(res);
            }, interactable: lab != null);

            if (lab == null)
            {
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, "Sync Labs", () =>
                {
                    ctx.LabManager.SyncWithNativeWorld(save, TimeHelper.CurrentDay);
                    RefreshView();
                });
            }
        }

        private void WriteProjectDetail(RDInfoBox box, RDRuntimeContext ctx, LaboratoryData lab, ResearchProjectData p)
        {
            var save = ctx.SaveManager.CurrentData;
            var cat = ctx.Config.GetCategory(p.Concept.CategoryId);
            var tierCfg = ctx.Config.GetProductTier(p.Concept.ProductTier);
            var activeStaff = ctx.LabManager.GetActiveLabStaff(save, lab.LabId, ModSettingsState.RequireShiftForActiveStaff);
            var assigned = activeStaff.Where(r => r.AssignedProjectId == p.ProjectId).ToList();
            float dailyRp = RDFormulas.CalculateDailyResearchPoints(lab, assigned, ctx.Config, ModSettingsState.ResearchSpeedMultiplier);
            var activeProc = ctx.ProjectManager.GetActiveMachineProcess(save, p.ProjectId);
            bool machineBusy = activeProc != null;

            box.Title(p.Concept.ProductName);
            box.Subtitle($"{ModLoc.Get(cat.NameKey)} · Tier {p.Concept.ProductTier} · {p.Concept.TargetSegment}");
            box.Chip(p.Stage.ToString(), p.Stage == ResearchStage.ReadyForLaunch ? RDCellTone.Green : RDCellTone.Plain);
            WriteNoticeIfAny(box);

            box.SectionWords(ModLoc.Get("ardl.tab.projects"));
            float rpRatio = p.RequiredRP > 0f ? Mathf.Clamp01(p.ProgressRP / p.RequiredRP) : 1f;
            box.MeterWords("Research (RP)", rpRatio, $"{p.ProgressRP:F0} / {p.RequiredRP:F0}", rpRatio >= 1f ? RDCellTone.Green : RDCellTone.Plain);
            box.RowWords("Daily RP", $"{dailyRp:F1}/day");
            box.RowWords(ModLoc.Get("ardl.tab.staff"), $"{assigned.Count} assigned");
            if (machineBusy && activeProc != null)
            {
                var eqCfg = ctx.Config.GetEquipment(activeProc.EquipmentId);
                box.Line($"Running: {(eqCfg != null ? ModLoc.Get(eqCfg.NameKey) : activeProc.EquipmentId)}", RDCellTone.Yellow);
            }

            // Physical materials info
            var projMat = ctx.Config.GetMaterialForCategory(p.Concept.CategoryId);
            if (ModSettingsState.RequireMaterialsForResearch && projMat != null)
            {
                int stock = ctx.LabManager.GetCategoryMaterialStock(lab, p.Concept.CategoryId);
                int reqProto = RDLabManager.GetPrototypeMaterialRequirement(p.Concept.ProductTier, PrototypeQualityMode.Standard);
                int reqTest = RDLabManager.GetTestingMaterialRequirement(p.Concept.ProductTier);
                box.RowWords(ModLoc.Get(projMat.NameKey), $"{stock} (Proto {reqProto} / Test {reqTest})", stock >= reqProto ? RDCellTone.Green : RDCellTone.Yellow);
            }

            // Staff quick toggle buttons
            if (activeStaff.Count > 0)
            {
                box.SectionWords(ModLoc.Get("ardl.tab.staff"));
                Transform sRow = box.ButtonRow();
                foreach (var r in activeStaff.Take(4))
                {
                    bool isAss = r.AssignedProjectId == p.ProjectId;
                    var rId = r.ResearcherId;
                    RDInfoBox.ButtonWords(sRow, isAss ? RDInfoBox.Positive : RDInfoBox.Additional,
                        (isAss ? "✓ " : "+ ") + r.FullName, () =>
                        {
                            ctx.ProjectManager.ToggleStaffAssignment(save, p, rId);
                            ctx.SaveManager.SaveToCurrentGame(markGameDirty: true);
                            RefreshView();
                        });
                }
            }

            // Testing results & issues
            if (p.Testing.HasTested)
            {
                box.SectionWords("Testing");
                box.MeterWords("Quality", p.Testing.OverallQuality / 100f, $"{p.Testing.OverallQuality:F1}/100",
                    p.Testing.OverallQuality >= ctx.Config.Balance.MinApprovalOverallQuality ? RDCellTone.Green : RDCellTone.Yellow);
                box.RowPairWords("Design", $"{p.Testing.Design:F0}", "Market Fit", $"{p.Testing.MarketFit:F0}");

                foreach (var issue in p.Issues.Where(i => !i.Resolved))
                {
                    var issId = issue.IssueId;
                    Transform iRow = box.ButtonRow();
                    RDInfoBox.ButtonWords(iRow, RDInfoBox.Additional, $"{ModLoc.Get("ardl.project.action.improve")}: {ModLoc.Get(issue.IssueKey)} (${issue.FixCost:N0})", () =>
                    {
                        HandleActionResult(ctx.ProjectManager.QueueImprovementProcess(save, lab, p, issId, TimeHelper.CurrentDay, TimeHelper.CurrentHour, ModSettingsState.RequireMaterialsForResearch));
                    }, interactable: !machineBusy);
                }
            }

            // Pinned Action Buttons
            Transform r1 = box.ButtonRow();
            if (!machineBusy && (p.Stage == ResearchStage.Prototype || p.Stage == ResearchStage.Testing || p.Stage == ResearchStage.FinalApproval))
            {
                float stdCost = tierCfg.PrototypeBaseCost * ModSettingsState.ResearchCostMultiplier;
                RDInfoBox.ButtonWords(r1, RDInfoBox.Positive, $"{ModLoc.Get("ardl.project.proto_std")} (${stdCost:N0})", () =>
                    HandleActionResult(ctx.ProjectManager.QueuePrototypeProcess(save, lab, p, PrototypeQualityMode.Standard, TimeHelper.CurrentDay, TimeHelper.CurrentHour, ModSettingsState.ResearchCostMultiplier, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireMaterialsForResearch)));
                RDInfoBox.ButtonWords(r1, RDInfoBox.Additional, $"{ModLoc.Get("ardl.project.proto_high")} (${stdCost * 1.45f:N0})", () =>
                    HandleActionResult(ctx.ProjectManager.QueuePrototypeProcess(save, lab, p, PrototypeQualityMode.HighQuality, TimeHelper.CurrentDay, TimeHelper.CurrentHour, ModSettingsState.ResearchCostMultiplier, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireMaterialsForResearch)));
            }

            bool canTest = !machineBusy && p.Prototypes.Any(pr => pr.Succeeded) && p.ProgressRP >= p.RequiredRP;
            float testCost = tierCfg.TestingBaseCost * ModSettingsState.ResearchCostMultiplier;
            Transform r2 = box.ButtonRow();
            if (p.Stage == ResearchStage.ReadyForLaunch)
            {
                RDInfoBox.ButtonWords(r2, RDInfoBox.Positive, ModLoc.Get("ardl.project.action.launch"), () =>
                {
                    var res = ctx.ProjectManager.LaunchProduct(save, p, TimeHelper.CurrentDay);
                    if (res.Success) _pickedRowId = null;
                    HandleActionResult(res);
                });
            }
            else
            {
                RDInfoBox.ButtonWords(r2, RDInfoBox.Positive, $"{ModLoc.Get("ardl.project.action.test")} (${testCost:N0})", () =>
                    HandleActionResult(ctx.ProjectManager.QueueTestingProcess(save, lab, p, TimeHelper.CurrentDay, TimeHelper.CurrentHour, ModSettingsState.ResearchCostMultiplier, ModSettingsState.RequireMaterialsForResearch)),
                    interactable: canTest);
            }
            RDInfoBox.ButtonWords(r2, RDInfoBox.Negative, ModLoc.Get("ardl.project.action.cancel"), () =>
            {
                var res = ctx.ProjectManager.CancelProject(save, p);
                if (res.Success) _pickedRowId = null;
                HandleActionResult(res);
            });
            RDInfoBox.ButtonWords(r2, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
        }

        // ==================== TAB 2: LABORATORY (EQUIPMENT & MATERIALS) ====================
        private RDTableSpec WriteLaboratoryTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var lab = GetSelectedLab(ctx);
            if (lab == null)
            {
                box.Title(ModLoc.Get("ardl.tab.laboratory"));
                box.Note(ModLoc.Get("ardl.lab.none_guide"));
                return LabSpec;
            }

            EquipmentConfig? pickedEq = null;
            foreach (var eq in ctx.Config.Equipment)
            {
                string rowId = "eq:" + eq.EquipmentId;
                RDTableRow row = NextRow(rowId);
                bool inRoom = lab.HasPhysicalEquipment(eq.EquipmentId);
                bool owned = lab.HasEquipment(eq.EquipmentId);
                float price = (float)Math.Round(eq.Cost * ModSettingsState.ResearchCostMultiplier, 0);
                string status = inRoom ? ModLoc.Get("ardl.eq.owned_in_room")
                    : (owned ? ModLoc.Get("ardl.eq.owned")
                    : (lab.Tier >= eq.RequiredLabTier ? ModLoc.Get("ardl.uni_app.status.open") : $"Tier {eq.RequiredLabTier}"));

                row.Set(0, ModLoc.Get(eq.NameKey));
                row.Set(1, $"Equipment (T{eq.RequiredLabTier})");
                row.Set(2, $"${price:N0}", price);
                row.Set(3, status, owned ? RDCellTone.Green : (lab.Tier >= eq.RequiredLabTier ? RDCellTone.Plain : RDCellTone.Yellow));

                if (_pickedRowId == rowId) pickedEq = eq;
            }

            foreach (var mat in ctx.Config.Materials)
            {
                string rowId = "mat:" + mat.CategoryId;
                RDTableRow row = NextRow(rowId, pick: false);
                var catCfg = ctx.Config.GetCategory(mat.CategoryId);
                int qty = ctx.LabManager.GetCategoryMaterialStock(lab, mat.CategoryId);
                row.Set(0, $"{ModLoc.Get(mat.NameKey)} ({ModLoc.Get(catCfg.NameKey)})");
                row.Set(1, ModLoc.Get("ardl.mat.title"));
                row.Set(2, "-");
                row.Set(3, ModLoc.Get("ardl.mat.in_stock_units", ("qty", qty)), qty > 0 ? RDCellTone.Green : RDCellTone.Yellow);
            }

            if (pickedEq != null)
            {
                bool owned = lab.HasEquipment(pickedEq.EquipmentId);
                bool tierOk = lab.Tier >= pickedEq.RequiredLabTier;
                float price = (float)Math.Round(pickedEq.Cost * ModSettingsState.ResearchCostMultiplier, 0);

                box.Title(ModLoc.Get(pickedEq.NameKey));
                box.Subtitle($"Tier {pickedEq.RequiredLabTier}");
                box.Chip(owned ? ModLoc.Get("ardl.eq.owned") : ModLoc.Get("ardl.uni_app.status.open"), owned ? RDCellTone.Green : RDCellTone.Plain);
                box.Note(ModLoc.Get(pickedEq.DescKey));
                WriteNoticeIfAny(box);

                box.SectionWords(ModLoc.Get("ardl.eq.title"));
                box.RowWords(ModLoc.Get("ardl.uni_app.col.fee"), $"${price:N0}");

                var eqId = pickedEq.EquipmentId;
                Transform btns = box.ButtonRow();
                if (!owned)
                {
                    RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, $"{ModLoc.Get("ardl.eq.buy")} (${price:N0})",
                        () => HandleActionResult(ctx.LabManager.BuyEquipment(save, lab, eqId, TimeHelper.CurrentDay, ModSettingsState.ResearchCostMultiplier)),
                        interactable: tierOk);
                }
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return LabSpec;
            }

            // Default left pane: Lab Tier Upgrade & Shelf Status
            var curTier = ctx.Config.GetLabTier(lab.Tier);
            int totalStock = ctx.Config.Materials.Sum(m => ctx.LabManager.GetCategoryMaterialStock(lab, m.CategoryId));
            box.Title($"{lab.DisplayName} — Tier {lab.Tier}");
            box.Subtitle(ModLoc.Get(curTier.NameKey));
            WriteNoticeIfAny(box);

            box.SectionWords(ModLoc.Get("ardl.lab.tier_title"));
            box.RowWords("Research Slots", curTier.ResearchSlots.ToString());
            box.RowWords("Max Product Tier", $"Tier {curTier.MaxProductTier}");
            box.RowWords(ModLoc.Get("ardl.mat.title"), ModLoc.Get("ardl.mat.shelf_total", ("units", totalStock)), totalStock > 0 ? RDCellTone.Green : RDCellTone.Yellow);
            if (lab.PhysicalStorageCapacity <= 0)
                box.Line(ModLoc.Get("ardl.mat.no_rack_warning"), RDCellTone.Yellow);

            if (lab.Tier < 4)
            {
                var nextTier = ctx.Config.GetLabTier(lab.Tier + 1);
                float upgCost = (float)Math.Round(nextTier.SetupCost * ModSettingsState.ResearchCostMultiplier, 0);
                Transform btns = box.ButtonRow();
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive,
                    $"{ModLoc.Get("ardl.lab.action.upgrade", ("tier", nextTier.Tier))} (${upgCost:N0})",
                    () => HandleActionResult(ctx.LabManager.UpgradeLabTier(save, lab, TimeHelper.CurrentDay, ModSettingsState.ResearchCostMultiplier)));
            }
            return LabSpec;
        }

        // ==================== TAB 3: STAFF ====================
        private RDTableSpec WriteStaffTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var lab = GetSelectedLab(ctx);
            if (lab == null)
            {
                box.Title(ModLoc.Get("ardl.tab.staff"));
                box.Note(ModLoc.Get("ardl.lab.none_guide"));
                return StaffSpec;
            }

            var staff = ctx.LabManager.GetLabStaff(save, lab.LabId);
            ResearcherData? picked = null;

            foreach (var r in staff)
            {
                string rowId = "st:" + r.ResearcherId;
                RDTableRow row = NextRow(rowId);
                int primary = r.Skills.GetPrimarySkill(r.Role);
                string status = r.IsEligibleForResearch
                    ? ModLoc.Get("ardl.staff.status.active")
                    : (r.IsAbsent ? ModLoc.Get("ardl.staff.status.absent") : ModLoc.Get("ardl.staff.status.no_shift"));

                row.Set(0, r.FullName);
                row.Set(1, r.Role.ToString());
                row.Set(2, primary.ToString(), primary);
                row.Set(3, $"${r.HourlyWage:N1}/h", r.HourlyWage);
                row.Set(4, status, r.IsEligibleForResearch ? RDCellTone.Green : RDCellTone.Yellow);

                if (_pickedRowId == rowId) picked = r;
            }

            if (picked != null)
            {
                var allRoles = (ResearcherRole[])Enum.GetValues(typeof(ResearcherRole));
                var nextRole = allRoles[((int)picked.Role + 1) % allRoles.Length];
                var staffId = picked.ResearcherId;

                box.Title(picked.FullName);
                box.Subtitle(picked.Role.ToString());
                box.Chip(picked.IsEligibleForResearch ? ModLoc.Get("ardl.staff.status.active") : ModLoc.Get("ardl.staff.status.no_shift"),
                    picked.IsEligibleForResearch ? RDCellTone.Green : RDCellTone.Yellow);
                WriteNoticeIfAny(box);

                box.SectionWords(ModLoc.Get("ardl.tab.staff"));
                box.RowWords("Primary Skill", picked.Skills.GetPrimarySkill(picked.Role).ToString());
                box.RowWords("Research", picked.Skills.Research.ToString());
                box.RowWords("Wage", $"${picked.HourlyWage:N1}/hr");
                box.RowWords("Weekly Hours", $"{picked.AssignedWeeklyHours}h");

                Transform btns = box.ButtonRow();
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, ModLoc.Get("ardl.staff.change_role"),
                    () => HandleActionResult(ctx.LabManager.SetResearcherRole(save, staffId, nextRole)));
                if (OnOpenUniversityAppRequested != null)
                    RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.title"), () => OnOpenUniversityAppRequested?.Invoke());
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return StaffSpec;
            }

            box.Title($"{ModLoc.Get("ardl.tab.staff")} ({staff.Count})");
            box.Note(ModLoc.Get("ardl.staff.native_guide"));
            Transform staffBtns = box.ButtonRow();
            if (OnOpenHiringAppRequested != null && RLOHiringBridge.IsAvailable)
                RDInfoBox.ButtonWords(staffBtns, RDInfoBox.Positive, ModLoc.Get("ardl.hire.app_title"), () => OnOpenHiringAppRequested?.Invoke());
            if (OnOpenUniversityAppRequested != null)
                RDInfoBox.ButtonWords(staffBtns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.title"), () => OnOpenUniversityAppRequested?.Invoke());
            return StaffSpec;
        }

        // ==================== TAB 4: MARKET RESEARCH ====================
        private RDTableSpec WriteMarketTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var lab = GetSelectedLab(ctx);
            MarketResearchReport? picked = null;

            foreach (var r in save.MarketResearchReports)
            {
                string rowId = "mr:" + r.ReportId;
                RDTableRow row = NextRow(rowId);
                var cat = ctx.Config.GetCategory(r.CategoryId);
                row.Set(0, ModLoc.Get(cat.NameKey));
                row.Set(1, r.Segment.ToString());
                row.Set(2, $"Demand {r.EstimatedDemand} · Conf {r.Confidence}%", r.EstimatedDemand);
                row.Set(3, ModLoc.Get("ardl.uni_app.day_num", ("day", r.GameDay)), r.GameDay);
                if (_pickedRowId == rowId) picked = r;
            }

            if (picked != null)
            {
                var cat = ctx.Config.GetCategory(picked.CategoryId);
                box.Title(ModLoc.Get(cat.NameKey));
                box.Subtitle(picked.Segment.ToString());
                box.SectionWords(ModLoc.Get("ardl.tab.market"));
                box.MeterWords("Demand", picked.EstimatedDemand / 100f, $"{picked.EstimatedDemand}/100", RDCellTone.Green);
                box.MeterWords("Competition", picked.Competition / 100f, $"{picked.Competition}/100", RDCellTone.Yellow);
                box.RowWords("Confidence", $"{picked.Confidence}%");
                box.RowWords("Est. Retail", $"${picked.ExpectedMinPrice:N0} – ${picked.ExpectedMaxPrice:N0}");
                RDInfoBox.ButtonWords(box.ButtonRow(), RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return MarketSpec;
            }

            var categories = ctx.Config.Categories;
            var segments = (CustomerSegment[])Enum.GetValues(typeof(CustomerSegment));
            _mrCatIndex = Mathf.Clamp(_mrCatIndex, 0, Math.Max(0, categories.Count - 1));
            _mrSegIndex = Mathf.Clamp(_mrSegIndex, 0, segments.Length - 1);
            var selCat = categories[_mrCatIndex];
            var selSeg = segments[_mrSegIndex];
            float cost = (float)Math.Round(ctx.Config.Balance.MarketResearchBaseCost * ModSettingsState.ResearchCostMultiplier, 0);

            var labStaff = lab != null
                ? ctx.LabManager.GetActiveLabStaff(save, lab.LabId, ModSettingsState.RequireShiftForActiveStaff)
                : new List<ResearcherData>();
            var topAnalyst = labStaff.Where(s => s.Role == ResearcherRole.MarketAnalyst).OrderByDescending(a => a.Skills.MarketAnalysis).FirstOrDefault();

            box.Title(ModLoc.Get("ardl.market.title"));
            box.Note(ModLoc.Get("ardl.market.sim_note"));
            WriteNoticeIfAny(box);

            box.SectionWords(ModLoc.Get("ardl.tab.market"));
            if (box.HasSelector)
            {
                box.Selector(categories.Count, _mrCatIndex, i => ModLoc.Get(categories[i].NameKey), i => { _mrCatIndex = i; RefreshView(); });
                box.Selector(segments.Length, _mrSegIndex, i => segments[i].ToString(), i => { _mrSegIndex = i; RefreshView(); });
            }
            box.RowWords(ModLoc.Get("ardl.uni_app.col.fee"), $"${cost:N0}");
            box.Line(topAnalyst != null
                ? ModLoc.Get("ardl.market.analyst_ready", ("name", topAnalyst.FullName), ("skill", topAnalyst.Skills.MarketAnalysis))
                : ModLoc.Get("ardl.market.analyst_missing"),
                topAnalyst != null ? RDCellTone.Green : RDCellTone.Yellow);

            Transform btns = box.ButtonRow();
            RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, $"{ModLoc.Get("ardl.market.action.run")} (${cost:N0})", () =>
            {
                if (!ctx.Economy.TrySpendMoney(cost, "ardl_market_research", TimeHelper.CurrentDay))
                {
                    ShowNotice(ModLoc.Get("ardl.err.insufficient_funds"), true);
                    return;
                }
                ctx.MarketResearch.RunMarketResearch(save, selCat.CategoryId, selSeg, TimeHelper.CurrentDay, labStaff, cost);
                ctx.SaveManager.SaveToCurrentGame(markGameDirty: true);
                ShowNotice(ModLoc.Get("ardl.market.title"), false);
            });
            return MarketSpec;
        }

        // ==================== TAB 5: CATALOG ====================
        private RDTableSpec WriteCatalogTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            ProductDefinition? picked = null;

            foreach (var prod in save.Products)
            {
                string rowId = "prod:" + prod.ProductId;
                RDTableRow row = NextRow(rowId);
                var cat = ctx.Config.GetCategory(prod.CategoryId);
                bool isNative = prod.LaunchStatus == ProductLaunchStatus.LaunchedNative;
                row.Set(0, $"{prod.ProductName} v{prod.Version}");
                row.Set(1, $"{ModLoc.Get(cat.NameKey)} (T{prod.ProductTier})");
                row.Set(2, $"{prod.Quality:F1}", prod.Quality);
                row.Set(3, $"${prod.RecommendedRetailPrice:N2}", prod.RecommendedRetailPrice);
                row.Set(4, isNative ? "Live" : "Pending", isNative ? RDCellTone.Green : RDCellTone.Yellow);
                if (_pickedRowId == rowId) picked = prod;
            }

            if (picked != null)
            {
                var cat = ctx.Config.GetCategory(picked.CategoryId);
                bool isNative = picked.LaunchStatus == ProductLaunchStatus.LaunchedNative;
                var activeLab = GetSelectedLab(ctx);

                box.Title($"{picked.ProductName} v{picked.Version}");
                box.Subtitle($"{ModLoc.Get(cat.NameKey)} · Tier {picked.ProductTier} · {picked.TargetSegment}");
                box.Chip(isNative ? "Native Live" : "Pending", isNative ? RDCellTone.Green : RDCellTone.Yellow);
                WriteNoticeIfAny(box);

                box.SectionWords(ModLoc.Get("ardl.tab.catalog"));
                box.MeterWords("Quality", picked.Quality / 100f, $"{picked.Quality:F1}/100", RDCellTone.Green);
                box.RowPairWords("Wholesale", $"${picked.ProductionCost:N2}", "Rec. Retail", $"${picked.RecommendedRetailPrice:N2}");
                if (!string.IsNullOrWhiteSpace(picked.FactoryWorkstationType))
                    box.Line(ModLoc.Get("ardl.catalog.factory_ready", ("workstation", picked.FactoryWorkstationType!)), RDCellTone.Green);

                if (isNative)
                {
                    var sales = ctx.ProductMarket.GetSalesSummary(picked.ProductId);
                    box.SectionWords("Retail Sales");
                    box.RowPairWords("Stores", sales.CompatibleStoreCount.ToString(), "Sold", sales.TotalUnitsSold.ToString());
                    box.RowWords("Revenue", $"${sales.TotalRevenue:N0}", RDCellTone.Green);
                }

                var capturedProd = picked;
                Transform btns = box.ButtonRow();
                if (activeLab != null)
                {
                    RDInfoBox.ButtonWords(btns, RDInfoBox.Positive,
                        ModLoc.Get("ardl.catalog.develop_next_version", ("ver", capturedProd.Version + 1)), () =>
                        {
                            var res = ctx.ProjectManager.CreateVersionUpgradeProject(save, activeLab, capturedProd, TimeHelper.CurrentDay, ModSettingsState.RequireEquipmentForLab, ModSettingsState.RequireShiftForActiveStaff);
                            if (res.Success) { _activeTab = RDTab.Projects; _pickedRowId = null; }
                            HandleActionResult(res);
                        });
                }
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return CatalogSpec;
            }

            box.Title(ModLoc.Get("ardl.tab.catalog"));
            box.Note($"{save.Products.Count} launched product(s).");
            return CatalogSpec;
        }

        // ==================== TAB 6: COMPETITORS & B2B ====================
        private RDTableSpec WriteCompetitorsTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            ctx.CompetitorAI.EnsureCompetitorsInitialized(save, TimeHelper.CurrentDay);
            var pendingOffers = ctx.B2BContracts.GetPendingOffers(save);
            var activeLicenses = ctx.B2BContracts.GetActiveLicenses(save);

            CompetitorB2BOffer? pickedOffer = null;
            foreach (var offer in pendingOffers)
            {
                string rowId = "b2b:" + offer.OfferId;
                RDTableRow row = NextRow(rowId);
                row.Pinned = true;
                bool isWholesale = offer.OfferType == B2BOfferType.WholesaleOrder;
                float val = isWholesale ? offer.NetProfit : (offer.UpfrontFee + offer.DailyRoyalty * offer.DurationDays);
                row.Set(0, $"{offer.CompetitorName} → {offer.ProductName}", RDCellTone.Green);
                row.Set(1, ModLoc.Get(isWholesale ? "ardl.b2b.type.wholesale" : "ardl.b2b.type.license"));
                row.Set(2, $"+${val:N0}", val, RDCellTone.Green);
                row.Set(3, $"{Math.Max(0, offer.ExpiresAtGameDay - TimeHelper.CurrentDay)}d left", RDCellTone.Yellow);
                if (_pickedRowId == rowId) pickedOffer = offer;
            }

            CompetitorCompanyData? pickedRival = null;
            foreach (var rival in save.Competitors)
            {
                string rowId = "riv:" + rival.CompetitorId;
                RDTableRow row = NextRow(rowId);
                row.Set(0, rival.DisplayName);
                row.Set(1, rival.Archetype.ToString());
                row.Set(2, $"${rival.CashReserve:N0}", rival.CashReserve);
                row.Set(3, $"{rival.LaunchedProductIds.Count} products");
                if (_pickedRowId == rowId) pickedRival = rival;
            }

            if (pickedOffer != null)
            {
                bool isWholesale = pickedOffer.OfferType == B2BOfferType.WholesaleOrder;
                box.Title(pickedOffer.CompetitorName);
                box.Subtitle($"{pickedOffer.ProductName} (Tier {pickedOffer.ProductTier})");
                box.Chip(ModLoc.Get(isWholesale ? "ardl.b2b.type.wholesale" : "ardl.b2b.type.license"), RDCellTone.Green);
                WriteNoticeIfAny(box);

                box.SectionWords("B2B Offer");
                if (isWholesale)
                {
                    box.RowWords("Quantity", $"{pickedOffer.Quantity:N0} @ ${pickedOffer.UnitPrice:N2}");
                    box.RowWords("Net Profit", $"+${pickedOffer.NetProfit:N0}", RDCellTone.Green);
                }
                else
                {
                    box.RowWords("Upfront Fee", $"+${pickedOffer.UpfrontFee:N0}", RDCellTone.Green);
                    box.RowWords("Daily Royalty", $"+${pickedOffer.DailyRoyalty:N0}/day × {pickedOffer.DurationDays}d");
                }

                var offerId = pickedOffer.OfferId;
                Transform btns = box.ButtonRow();
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, ModLoc.Get("ardl.b2b.accept"), () =>
                {
                    _pickedRowId = null;
                    HandleActionResult(ctx.B2BContracts.AcceptOffer(save, offerId, TimeHelper.CurrentDay));
                });
                RDInfoBox.ButtonWords(btns, RDInfoBox.Negative, ModLoc.Get("ardl.b2b.reject"), () =>
                {
                    _pickedRowId = null;
                    HandleActionResult(ctx.B2BContracts.RejectOffer(save, offerId));
                });
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return CompetitorsSpec;
            }

            if (pickedRival != null)
            {
                box.Title(pickedRival.DisplayName);
                box.Subtitle(pickedRival.Archetype.ToString());
                box.SectionWords(ModLoc.Get("ardl.tab.competitors"));
                string labLocation = !pickedRival.HasRDLab
                    ? "No R&D Lab yet"
                    : string.IsNullOrWhiteSpace(pickedRival.MapAddressKey)
                        ? $"Tier {pickedRival.RDLabTier} Lab (Pending Map Placement)"
                        : string.IsNullOrWhiteSpace(pickedRival.MapNeighborhood)
                            ? $"{pickedRival.MapAddressKey} (Tier {pickedRival.RDLabTier})"
                            : $"{pickedRival.MapAddressKey} — {pickedRival.MapNeighborhood} (Tier {pickedRival.RDLabTier})";
                box.RowWords("R&D Lab Location", labLocation, !string.IsNullOrWhiteSpace(pickedRival.MapAddressKey) ? RDCellTone.Green : RDCellTone.Plain);
                box.RowWords("Cash Reserve", $"${pickedRival.CashReserve:N0}");
                box.RowWords("Launched Products", pickedRival.LaunchedProductIds.Count.ToString());
                RDInfoBox.ButtonWords(box.ButtonRow(), RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return CompetitorsSpec;
            }

            box.Title(ModLoc.Get("ardl.comp.title"));
            box.Note(ModLoc.Get("ardl.comp.sim_disclaimer"));
            box.SectionWords(ModLoc.Get("ardl.b2b.title", ("count", pendingOffers.Count)));
            box.RowWords("Pending B2B Offers", pendingOffers.Count.ToString(), pendingOffers.Count > 0 ? RDCellTone.Green : RDCellTone.Plain);
            box.RowWords("Active Licenses", activeLicenses.Count.ToString());
            return CompetitorsSpec;
        }

        // ==================== TAB 7: FINANCE ====================
        private RDTableSpec WriteFinanceTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var lab = GetSelectedLab(ctx);
            float dailyUpkeep = lab != null ? ctx.LabManager.CalculateDailyFacilityUpkeep(lab) : 0f;
            float totalRDCost = save.FinanceLedger.Where(e => e.Amount < 0f).Sum(e => -e.Amount);
            float totalB2B = save.FinanceLedger.Where(e => e.Amount > 0f).Sum(e => e.Amount);
            float activeLicDaily = ctx.B2BContracts.GetActiveLicenses(save).Sum(l => l.DailyRoyalty);

            AddFinRow("Cash Balance", ctx.Economy.GetPlayerMoney(), RDCellTone.Green);
            AddFinRow("Daily Lab Upkeep", -dailyUpkeep, RDCellTone.Yellow);
            AddFinRow("Total R&D Spent", -totalRDCost, RDCellTone.Red);
            AddFinRow(ModLoc.Get("ardl.finance.b2b_revenue"), totalB2B, RDCellTone.Green);
            AddFinRow("Active Licensing Royalties / day", activeLicDaily, RDCellTone.Green);

            box.Title(ModLoc.Get("ardl.tab.finance"));
            box.SectionWords(ModLoc.Get("ardl.tab.finance"));
            box.RowWords("Cash", $"${ctx.Economy.GetPlayerMoney():N0}", RDCellTone.Green);
            box.RowWords("Total R&D Spent", $"${totalRDCost:N0}");
            box.RowWords(ModLoc.Get("ardl.finance.b2b_revenue"), $"${totalB2B:N0}", RDCellTone.Green);
            return FinanceSpec;
        }

        private void AddFinRow(string label, float amount, RDCellTone tone)
        {
            RDTableRow row = NextRow("fin:" + label, pick: false);
            row.Set(0, label);
            row.Set(1, (amount >= 0f ? "$" : "-$") + Math.Abs(amount).ToString("N0"), amount, tone);
        }

        private void WriteNoticeIfAny(RDInfoBox box)
        {
            if (!string.IsNullOrEmpty(_lastNotice))
                box.Line(_lastNotice, _lastNoticeError ? RDCellTone.Red : RDCellTone.Green);
        }

        private void HandleActionResult(ActionResult? res)
        {
            if (res == null) return;
            string msg = string.IsNullOrEmpty(res.MessageKey) ? string.Empty : ModLoc.Get(res.MessageKey);
            ShowNotice(msg, !res.Success);
            _ctx?.SaveManager.SaveToCurrentGame(markGameDirty: true);
            RefreshView();
        }

        private void ShowNotice(string message, bool isError)
        {
            _lastNotice = message ?? string.Empty;
            _lastNoticeError = isError;
            if (!string.IsNullOrEmpty(_lastNotice))
            {
                try { Notifications.Show(isError ? NotificationType.Error : NotificationType.Success, _lastNotice, null, 6f, null, null, false, false); }
                catch { /* ignore */ }
            }
            if (IsOpen) RefreshView();
        }
    }
}
