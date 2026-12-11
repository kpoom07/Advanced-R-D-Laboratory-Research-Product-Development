#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Models;
using AdvancedRDLab.Services;
using AdvancedRDLab.UI.GameUi;
using AdvancedRDLab.Utilities;
using UI.Smartphone;
using UnityEngine;

namespace AdvancedRDLab.UI
{
    public enum HiringAppTab
    {
        Team = 0,
        Jobs = 1,
        Applicants = 2,
        Market = 3,
        Search = 4
    }

    /// <summary>
    /// Standalone R&D Hiring ("เปิดตำแหน่งงาน R&D") app hosted natively inside Big Ambitions' FullMenu
    /// and HUD SmartphoneUI, mirroring RealLifeOverhaul's RolesApp (Team, Jobs, Applicants, Market, Search).
    /// </summary>
    public sealed class RDHiringPhoneApp : MonoBehaviour
    {
        private const string AppId = "AdvancedRDLab_Hiring";
        private const int AccentTealRgb = 0x0D9488; // RLO Open Roles teal accent

        private const string NewAdRow = "newad";
        private const string NewSearchRow = "newsearch";

        private static readonly string[] TabKeys =
        {
            "ardl.hire.tab.team",
            "ardl.hire.tab.jobs",
            "ardl.hire.tab.applicants",
            "ardl.hire.tab.market",
            "ardl.hire.tab.search"
        };

        private static readonly RDTableSpec TeamSpec = new RDTableSpec()
            .Column("ardl.hire.col.name", 320f, RDTableSort.Text, flexible: true)
            .Column("ardl.hire.col.role", 230f, RDTableSort.Text)
            .Column("ardl.hire.col.lab", 260f, RDTableSort.Text)
            .Column("ardl.hire.col.skill", 160f, RDTableSort.Number)
            .Column("ardl.hire.col.wage", 180f, RDTableSort.Money)
            .Column("ardl.hire.col.status", 200f, RDTableSort.Text, right: true)
            .Empty("ardl.staff.none_native");

        private static readonly RDTableSpec JobsSpec = new RDTableSpec()
            .Column("ardl.hire.col.role", 280f, RDTableSort.Text, flexible: true)
            .Column("ardl.hire.col.level", 170f, RDTableSort.Text)
            .Column("ardl.hire.col.lab", 240f, RDTableSort.Text)
            .Column("ardl.hire.col.pay", 220f, RDTableSort.Text)
            .Column("ardl.hire.col.applicants", 150f, RDTableSort.Number)
            .Column("ardl.hire.col.status", 200f, RDTableSort.Text, right: true)
            .Empty("ardl.hire.empty.jobs");

        private static readonly RDTableSpec ApplicantsSpec = new RDTableSpec()
            .Column("ardl.hire.col.name", 260f, RDTableSort.Text, flexible: true)
            .Column("ardl.hire.col.role", 220f, RDTableSort.Text)
            .Column("ardl.hire.col.level", 150f, RDTableSort.Text)
            .Column("ardl.hire.col.skill", 160f, RDTableSort.Number)
            .Column("ardl.hire.col.ask", 160f, RDTableSort.Money)
            .Column("ardl.hire.col.source", 190f, RDTableSort.Text)
            .Column("ardl.hire.col.status", 220f, RDTableSort.Text, right: true)
            .Empty("ardl.hire.empty.applicants");

        private static readonly RDTableSpec MarketSpec = new RDTableSpec()
            .Column("ardl.hire.col.role", 320f, RDTableSort.Text, flexible: true)
            .Column("ardl.hire.level.junior", 180f, RDTableSort.Money)
            .Column("ardl.hire.level.mid", 180f, RDTableSort.Money)
            .Column("ardl.hire.level.senior", 180f, RDTableSort.Money)
            .Column("ardl.hire.level.lead", 180f, RDTableSort.Money)
            .Column("ardl.hire.col.hired", 160f, RDTableSort.Number, right: true)
            .Empty("ardl.uni_app.empty_list");

        private static readonly RDTableSpec SearchSpec = new RDTableSpec()
            .Column("ardl.hire.col.role", 290f, RDTableSort.Text, flexible: true)
            .Column("ardl.hire.col.level", 160f, RDTableSort.Text)
            .Column("ardl.hire.col.lab", 230f, RDTableSort.Text)
            .Column("ardl.hire.col.fee", 170f, RDTableSort.Money)
            .Column("ardl.hire.col.paid", 170f, RDTableSort.Money)
            .Column("ardl.hire.col.delivery", 160f, RDTableSort.Number)
            .Column("ardl.hire.col.applicants", 140f, RDTableSort.Number)
            .Column("ardl.hire.col.status", 190f, RDTableSort.Text, right: true)
            .Empty("ardl.hire.empty.search");

        private RDRuntimeContext? _ctx;
        private RDPhoneAppHost? _host;
        private RDAppShell? _shell;
        private RDDataTable? _table;

        private readonly List<RDTableRow> _rows = new(64);
        private int _usedRows;

        private HiringAppTab _activeTab = HiringAppTab.Search;
        private string? _pickedRowId;

        // Form selector state (mirrors RLO RolesApp.Hiring)
        private int _labIndex;
        private int _roleIndex;
        private int _levelIndex = 1;
        private int _payBandIndex = 1;
        private int _minSkillIndex;
        private int _durationIndex = 1;
        private bool _boostAd;
        private int _searchHeadcount = 1;
        private int _offerBandIndex = 2;

        private string _lastNotice = string.Empty;
        private bool _lastNoticeError;
        private float _nextInstallAttemptTime;
        private bool _writing;

        public Action? OnOpenUniversityAppRequested { get; set; }
        public bool IsOpen => _host != null && _host.Showing;

        public static RDHiringPhoneApp Create(RDRuntimeContext runtime)
        {
            var go = new GameObject("AdvancedRDLab_HiringPhoneApp");
            DontDestroyOnLoad(go);
            var app = go.AddComponent<RDHiringPhoneApp>();
            app.Initialize(runtime);
            return app;
        }

        public void Initialize(RDRuntimeContext runtime)
        {
            _ctx = runtime;
            _host = new RDPhoneAppHost(
                AppId,
                () => ModLoc.Get("ardl.hire.app_title"),
                () => RDIconGenerator.GetOrCreateLabFlaskSprite(),
                BuildBody,
                RefreshView,
                () => { });

            _host.TryInstall();
        }

        public void OpenToTab(HiringAppTab tab, string? pickRowId = null)
        {
            _activeTab = tab;
            _pickedRowId = pickRowId;
            if (_host == null)
                return;
            if (!_host.Installed)
                _host.TryInstall();
            _host.Open();
            RefreshView();
        }

        public void RefreshView()
        {
            if (_writing || _shell == null || _table == null || _ctx == null || _host == null || !_host.Showing)
                return;

            _writing = true;
            try
            {
                _usedRows = 0;
                _shell.ShowTab((int)_activeTab);
                RDInfoBox box = _shell.Box;
                box.Clear();

                var save = _ctx.SaveManager.CurrentData;
                int liveStaff = save.Researchers.Count;
                RDGameUiClone.Words(_shell.Header, ModLoc.Get("ardl.hire.header", ("count", liveStaff)));

                RDTableSpec spec = _activeTab switch
                {
                    HiringAppTab.Jobs => WriteJobsTab(box, _ctx),
                    HiringAppTab.Applicants => WriteApplicantsTab(box, _ctx),
                    HiringAppTab.Market => WriteMarketTab(box, _ctx),
                    HiringAppTab.Search => WriteSearchTab(box, _ctx),
                    _ => WriteTeamTab(box, _ctx)
                };

                box.Done();
                var activeRows = _rows.GetRange(0, _usedRows);
                _table.Show(spec, activeRows, _pickedRowId);
            }
            catch (Exception ex)
            {
                ModLogger.Error("Error refreshing R&D Hiring App", ex);
            }
            finally
            {
                _writing = false;
            }
        }

        private void Update()
        {
            if (_host != null && !_host.Installed && Time.unscaledTime >= _nextInstallAttemptTime)
            {
                _nextInstallAttemptTime = Time.unscaledTime + 1.5f;
                _host.TryInstall();
            }
        }

        private void OnDestroy()
        {
            _host?.Remove();
            _host = null;
        }

        private GameObject? BuildBody(FullMenu menu, Transform dormant)
        {
            _shell = RDAppShell.Make(menu, dormant, AppId, AccentTealRgb);
            if (_shell == null || !_shell.SetTabCount(TabKeys.Length))
            {
                if (_shell != null) DestroyImmediate(_shell.Root);
                _shell = null;
                return null;
            }

            _table = RDDataTable.On(_shell);
            if (_table == null)
            {
                DestroyImmediate(_shell.Root);
                _shell = null;
                return null;
            }

            _table.Money = amount => $"${amount:N0}";
            _table.SelectionLost = CloseDetail;
            _table.onRowSelected.AddListener(row => RDGameUiClone.Safe(() => OnRowSelected(row)));

            for (int i = 0; i < TabKeys.Length; i++)
            {
                int tabIndex = i;
                RDGameUiClone.Key(_shell.TabLabels[i], TabKeys[i]);
                RDGameUiClone.Rewire(_shell.Tabs[i], () => SwitchTab((HiringAppTab)tabIndex));
            }

            return _shell.Root;
        }

        private void SwitchTab(HiringAppTab tab)
        {
            _activeTab = tab;
            _pickedRowId = null;
            _lastNotice = string.Empty;
            RefreshView();
        }

        private void CloseDetail()
        {
            _pickedRowId = null;
            RefreshView();
        }

        private void OnRowSelected(RDTableRow row)
        {
            if (row == null || !row.Pick)
                return;

            _pickedRowId = row.Id;
            _lastNotice = string.Empty;
            RefreshView();
        }

        private RDTableRow NextRow(string id, bool pick = true)
        {
            RDTableRow row;
            if (_usedRows < _rows.Count)
            {
                row = _rows[_usedRows];
            }
            else
            {
                row = new RDTableRow();
                _rows.Add(row);
            }
            row.Reset(id);
            row.Pick = pick;
            _usedRows++;
            return row;
        }

        private void ShowNotice(string message, bool isError)
        {
            _lastNotice = message;
            _lastNoticeError = isError;
            RefreshView();
        }

        private void HandleAction(ActionResult res)
        {
            string msg = ModLoc.Get(res.MessageKey);
            ShowNotice(string.IsNullOrEmpty(msg) ? res.MessageKey : msg, !res.Success);
            if (res.Success && _ctx != null)
            {
                _ctx.SaveManager.SaveToCurrentGame(markGameDirty: false);
            }
        }

        private void WriteNoticeIfAny(RDInfoBox box)
        {
            if (!string.IsNullOrEmpty(_lastNotice))
                box.Line(_lastNotice, _lastNoticeError ? RDCellTone.Red : RDCellTone.Green);
        }

        // ==================== TAB 0: TEAM ====================
        private RDTableSpec WriteTeamTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var labsById = save.Laboratories.ToDictionary(l => l.LabId, l => l);
            ResearcherData? picked = null;

            foreach (var r in save.Researchers)
            {
                string rowId = "tm:" + r.ResearcherId;
                RDTableRow row = NextRow(rowId);
                string labName = labsById.TryGetValue(r.AssignedLabId, out var l) ? l.DisplayName : "-";
                int primary = r.Skills.GetPrimarySkill(r.Role);
                string status = r.IsEligibleForResearch
                    ? ModLoc.Get("ardl.staff.status.active")
                    : (r.IsAbsent ? ModLoc.Get("ardl.staff.status.absent") : ModLoc.Get("ardl.staff.status.no_shift"));

                row.Set(0, r.FullName);
                row.Set(1, RoleLabel(r.Role));
                row.Set(2, labName);
                row.Set(3, $"{primary}%", primary);
                row.Set(4, $"${r.HourlyWage:N1}/h", r.HourlyWage);
                row.Set(5, status, r.IsEligibleForResearch ? RDCellTone.Green : RDCellTone.Yellow);

                if (_pickedRowId == rowId) picked = r;
            }

            if (picked != null)
            {
                var allRoles = (ResearcherRole[])Enum.GetValues(typeof(ResearcherRole));
                var nextRole = allRoles[((int)picked.Role + 1) % allRoles.Length];
                string staffId = picked.ResearcherId;

                box.Title(picked.FullName);
                box.Subtitle(RoleLabel(picked.Role));
                box.Chip(picked.IsEligibleForResearch ? ModLoc.Get("ardl.staff.status.active") : ModLoc.Get("ardl.staff.status.no_shift"),
                    picked.IsEligibleForResearch ? RDCellTone.Green : RDCellTone.Yellow);
                WriteNoticeIfAny(box);

                box.SectionWords(ModLoc.Get("ardl.hire.tab.team"));
                box.RowWords(ModLoc.Get("ardl.hire.col.skill"), $"{picked.Skills.GetPrimarySkill(picked.Role)}%");
                box.RowWords(ModLoc.Get("ardl.hire.col.wage"), $"${picked.HourlyWage:N1}/h");
                box.RowWords("Weekly Hours", $"{picked.AssignedWeeklyHours}h");

                Transform btns = box.ButtonRow();
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, ModLoc.Get("ardl.staff.change_role"),
                    () => HandleAction(ctx.LabManager.SetResearcherRole(save, staffId, nextRole)));
                if (OnOpenUniversityAppRequested != null)
                    RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.title"), () => OnOpenUniversityAppRequested?.Invoke());
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return TeamSpec;
            }

            box.Title($"{ModLoc.Get("ardl.hire.tab.team")} ({save.Researchers.Count})");
            WriteNoticeIfAny(box);
            box.Note(ModLoc.Get("ardl.hire.team.about"));
            Transform summaryBtns = box.ButtonRow();
            RDInfoBox.ButtonWords(summaryBtns, RDInfoBox.Positive, ModLoc.Get("ardl.hire.btn.new_search"), () => OpenToTab(HiringAppTab.Search, NewSearchRow));
            RDInfoBox.ButtonWords(summaryBtns, RDInfoBox.Additional, ModLoc.Get("ardl.hire.btn.new_ad"), () => OpenToTab(HiringAppTab.Jobs, NewAdRow));
            return TeamSpec;
        }

        // ==================== TAB 1: JOBS (JOB BOARD) ====================
        private RDTableSpec WriteJobsTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            int day = TimeHelper.CurrentDay;
            save.JobAds ??= new List<RDJobAdData>();

            RDTableRow addRow = NextRow(NewAdRow);
            addRow.Pinned = true;
            addRow.Set(0, ModLoc.Get("ardl.hire.row.new_ad"), RDCellTone.Green);

            int openCount = 0;
            RDJobAdData? picked = null;
            foreach (var ad in save.JobAds)
            {
                if (ad.IsSearch)
                    continue;

                bool open = ad.IsOpenOnDay(day);
                if (open) openCount++;

                string rowId = "ad:" + ad.AdId;
                RDTableRow row = NextRow(rowId);
                row.Set(0, RoleLabel(ad.Role));
                row.Set(1, LevelLabel(ad.Level), (int)ad.Level);
                row.Set(2, ad.LabName);
                row.Set(3, $"${ad.MinHourlyWage:N0}-${ad.MaxHourlyWage:N0}/h");
                row.Set(4, ad.ApplicantsReceived.ToString(), ad.ApplicantsReceived);
                string statusText = ad.Boosted && open
                    ? ModLoc.Get("ardl.hire.status.boosted")
                    : ModLoc.Get(open ? "ardl.hire.status.open" : "ardl.hire.status.closed");
                row.Set(5, statusText, open ? RDCellTone.Green : RDCellTone.Yellow);

                if (_pickedRowId == rowId) picked = ad;
            }

            if (_pickedRowId == NewAdRow)
            {
                WriteNewAdBox(box, ctx, openCount);
                return JobsSpec;
            }

            if (picked != null)
            {
                bool open = picked.IsOpenOnDay(day);
                box.Title($"{RoleLabel(picked.Role)} — {picked.LabName}");
                box.Subtitle(LevelLabel(picked.Level));
                WriteNoticeIfAny(box);
                box.SectionWords(ModLoc.Get("ardl.hire.tab.jobs"));
                box.RowWords(ModLoc.Get("ardl.hire.col.pay"), $"${picked.MinHourlyWage:N1}–${picked.MaxHourlyWage:N1}/h");
                box.RowWords(ModLoc.Get("ardl.hire.col.applicants"), picked.ApplicantsReceived.ToString());
                box.RowWords(ModLoc.Get("ardl.hire.col.delivery"), $"Day {picked.FromDay}–{picked.ToDay}");

                string adId = picked.AdId;
                Transform btns = box.ButtonRow();
                if (open)
                {
                    RDInfoBox.ButtonWords(btns, RDInfoBox.Negative, ModLoc.Get("ardl.hire.btn.close_ad"),
                        () => HandleAction(ctx.Hiring.CloseJobAd(save, adId)));
                }
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, ModLoc.Get("ardl.hire.tab.applicants"), () => SwitchTab(HiringAppTab.Applicants));
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return JobsSpec;
            }

            box.Title(ModLoc.Get("ardl.hire.tab.jobs"));
            WriteNoticeIfAny(box);
            box.RowWords(ModLoc.Get("ardl.hire.sum.open_ads"), $"{openCount} / {RDHiringService.MaxOpenAds}");
            box.Note(ModLoc.Get("ardl.hire.jobs.about"));
            RDInfoBox.ButtonWords(box.ButtonRow(), RDInfoBox.Positive, ModLoc.Get("ardl.hire.btn.new_ad"), () => { _pickedRowId = NewAdRow; RefreshView(); });
            return JobsSpec;
        }

        private void WriteNewAdBox(RDInfoBox box, RDRuntimeContext ctx, int openCount)
        {
            var save = ctx.SaveManager.CurrentData;
            var labs = ctx.LabManager.GetActiveLabs(save);
            box.Title(ModLoc.Get("ardl.hire.new_ad.title"));
            WriteNoticeIfAny(box);

            if (labs.Count == 0)
            {
                box.Line(ModLoc.Get("ardl.lab.none_guide"), RDCellTone.Yellow);
                RDInfoBox.ButtonWords(box.ButtonRow(), RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return;
            }

            var roles = (ResearcherRole[])Enum.GetValues(typeof(ResearcherRole));
            var levels = (RDHiringLevel[])Enum.GetValues(typeof(RDHiringLevel));

            _labIndex = Mathf.Clamp(_labIndex, 0, labs.Count - 1);
            _roleIndex = Mathf.Clamp(_roleIndex, 0, roles.Length - 1);
            _levelIndex = Mathf.Clamp(_levelIndex, 0, levels.Length - 1);
            _payBandIndex = Mathf.Clamp(_payBandIndex, 0, RDHiringService.PayBandPercentages.Length - 1);
            _minSkillIndex = Mathf.Clamp(_minSkillIndex, 0, 2);
            _durationIndex = Mathf.Clamp(_durationIndex, 0, RDHiringService.AdDurations.Length - 1);

            var lab = labs[_labIndex];
            var role = roles[_roleIndex];
            var level = levels[_levelIndex];
            int payPct = RDHiringService.PayBandPercentages[_payBandIndex];
            int days = RDHiringService.AdDurations[_durationIndex];
            var (minSk, maxSk) = RDHiringService.GetSkillRange(level);
            int minSkill = _minSkillIndex == 0 ? 0 : (_minSkillIndex == 1 ? minSk : (minSk + maxSk) / 2);
            float going = RDHiringService.GetGoingHourlyWage(role, level);
            float cost = RDHiringService.CalculateAdCost(days, _boostAd);

            if (box.HasSelector)
            {
                box.Selector(labs.Count, _labIndex, i => labs[i].DisplayName, i => { _labIndex = i; RefreshView(); });
                box.Selector(roles.Length, _roleIndex, i => RoleLabel(roles[i]), i => { _roleIndex = i; RefreshView(); });
                box.Selector(levels.Length, _levelIndex, i => LevelLabel(levels[i]), i => { _levelIndex = i; RefreshView(); });
                box.Selector(RDHiringService.PayBandPercentages.Length, _payBandIndex,
                    i => $"${going * RDHiringService.PayBandPercentages[i] / 100f:N0}/h ({RDHiringService.PayBandPercentages[i]}%)",
                    i => { _payBandIndex = i; RefreshView(); });
                box.Selector(3, _minSkillIndex,
                    i => i == 0 ? ModLoc.Get("ardl.hire.skill.any") : (i == 1 ? $"{minSk}%+" : $"{(minSk + maxSk) / 2}%+"),
                    i => { _minSkillIndex = i; RefreshView(); });
                box.Selector(RDHiringService.AdDurations.Length, _durationIndex,
                    i => ModLoc.Get("ardl.hire.days_option", ("days", RDHiringService.AdDurations[i])),
                    i => { _durationIndex = i; RefreshView(); });
                box.Selector(2, _boostAd ? 1 : 0,
                    i => i == 0 ? ModLoc.Get("ardl.hire.status.open") : ModLoc.Get("ardl.hire.boost_switch"),
                    i => { _boostAd = i == 1; RefreshView(); });
            }

            box.RowWords(ModLoc.Get("ardl.hire.col.fee"), $"${cost:N0}");
            Transform btns = box.ButtonRow();
            RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, $"{ModLoc.Get("ardl.hire.btn.post_ad")} (${cost:N0})", () =>
            {
                var res = ctx.Hiring.PostJobAd(save, lab, role, level, payPct, minSkill, days, _boostAd, TimeHelper.CurrentDay);
                if (res.Success) _pickedRowId = null;
                HandleAction(res);
            }, interactable: openCount < RDHiringService.MaxOpenAds);
            RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
        }

        // ==================== TAB 2: APPLICANTS ====================
        private RDTableSpec WriteApplicantsTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            save.Applicants ??= new List<RDApplicantData>();

            RDApplicantData? picked = null;
            int liveCount = 0;

            foreach (var app in save.Applicants)
            {
                if (app.IsLive) liveCount++;
                string rowId = "app:" + app.ApplicantId;
                RDTableRow row = NextRow(rowId);

                int shownSkill = app.RevealedSkill ? app.TrueSkill : app.ClaimedSkill;
                string skillStr = app.RevealedSkill ? $"{shownSkill}%" : $"CV {shownSkill}%";
                string askStr = app.RevealedAsk ? $"${app.AskHourlyWage:N1}/h" : "?";
                string sourceStr = ModLoc.Get(app.FromSearch ? "ardl.hire.source.search" : "ardl.hire.source.ad");
                RDCellTone tone = app.Stage == RDApplyStage.Started || app.Stage == RDApplyStage.Accepted
                    ? RDCellTone.Green
                    : (app.Stage == RDApplyStage.Countered ? RDCellTone.Yellow : RDCellTone.Plain);

                row.Set(0, app.FullName);
                row.Set(1, RoleLabel(app.Role));
                row.Set(2, LevelLabel(app.Level), (int)app.Level);
                row.Set(3, skillStr, shownSkill);
                row.Set(4, askStr, app.RevealedAsk ? app.AskHourlyWage : 0f);
                row.Set(5, sourceStr);
                row.Set(6, StageLabel(app), tone);

                if (_pickedRowId == rowId) picked = app;
            }

            if (picked != null)
            {
                WriteApplicantDetail(box, ctx, picked);
                return ApplicantsSpec;
            }

            box.Title(ModLoc.Get("ardl.hire.tab.applicants"));
            WriteNoticeIfAny(box);
            box.RowWords(ModLoc.Get("ardl.hire.sum.live_applicants"), liveCount.ToString());
            box.Note(ModLoc.Get("ardl.hire.applicants.about"));
            return ApplicantsSpec;
        }

        private void WriteApplicantDetail(RDInfoBox box, RDRuntimeContext ctx, RDApplicantData app)
        {
            var save = ctx.SaveManager.CurrentData;
            box.Title(app.FullName);
            box.Subtitle($"{RoleLabel(app.Role)} · {LevelLabel(app.Level)}");
            box.Chip(StageLabel(app), app.Stage == RDApplyStage.Started ? RDCellTone.Green : RDCellTone.Plain);
            WriteNoticeIfAny(box);

            box.SectionWords(ModLoc.Get("ardl.hire.tab.applicants"));
            int shownSkill = app.RevealedSkill ? app.TrueSkill : app.ClaimedSkill;
            box.RowWords(ModLoc.Get("ardl.hire.col.skill"), app.RevealedSkill ? $"{shownSkill}% (Verified)" : $"{shownSkill}% (CV)");
            box.RowWords(ModLoc.Get("ardl.hire.col.ask"), app.RevealedAsk ? $"${app.AskHourlyWage:N1}/h" : "?");
            box.RowWords("Fit", app.RevealedFit ? $"{app.FitScore}%" : "?");
            box.RowWords("Interest", $"{app.Interest}%");

            string appId = app.ApplicantId;

            if (app.IsLive && app.Stage < RDApplyStage.Offered)
            {
                float baseRef = app.RevealedAsk ? app.AskHourlyWage : RDHiringService.GetGoingHourlyWage(app.Role, app.Level);
                _offerBandIndex = Mathf.Clamp(_offerBandIndex, 0, RDHiringService.OfferBandPercentages.Length - 1);
                float offerWage = (float)Math.Round(baseRef * RDHiringService.OfferBandPercentages[_offerBandIndex] / 100f, 1);

                if (box.HasSelector)
                {
                    box.Selector(RDHiringService.OfferBandPercentages.Length, _offerBandIndex,
                        i => $"{ModLoc.Get("ardl.hire.btn.offer")}: ${baseRef * RDHiringService.OfferBandPercentages[i] / 100f:N1}/h ({RDHiringService.OfferBandPercentages[i]}%)",
                        i => { _offerBandIndex = i; RefreshView(); });
                }

                Transform btns = box.ButtonRow();
                if (!app.RevealedSkill)
                {
                    RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.hire.btn.interview"),
                        () => HandleAction(ctx.Hiring.InterviewApplicant(save, appId)));
                }
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, $"{ModLoc.Get("ardl.hire.btn.offer")} (${offerWage:N1}/h)",
                    () => HandleAction(ctx.Hiring.MakeOffer(save, appId, offerWage, TimeHelper.CurrentDay)));
                RDInfoBox.ButtonWords(btns, RDInfoBox.Negative, ModLoc.Get("ardl.hire.btn.reject"),
                    () => HandleAction(ctx.Hiring.RejectApplicant(save, appId)));
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
            }
            else if (app.Stage == RDApplyStage.Countered)
            {
                box.Line(ModLoc.Get("ardl.hire.counter_line", ("wage", $"${app.CounterHourlyWage:N1}/h")), RDCellTone.Yellow);
                Transform btns = box.ButtonRow();
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, $"{ModLoc.Get("ardl.hire.btn.accept_counter")} (${app.CounterHourlyWage:N1}/h)",
                    () => HandleAction(ctx.Hiring.AcceptCounterOffer(save, appId, TimeHelper.CurrentDay)));
                RDInfoBox.ButtonWords(btns, RDInfoBox.Negative, ModLoc.Get("ardl.hire.btn.reject"),
                    () => HandleAction(ctx.Hiring.RejectApplicant(save, appId)));
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
            }
            else
            {
                RDInfoBox.ButtonWords(box.ButtonRow(), RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
            }
        }

        // ==================== TAB 3: MARKET ====================
        private RDTableSpec WriteMarketTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var roles = (ResearcherRole[])Enum.GetValues(typeof(ResearcherRole));
            ResearcherRole? picked = null;

            foreach (var role in roles)
            {
                string rowId = "mkt:" + (int)role;
                RDTableRow row = NextRow(rowId);
                float jr = RDHiringService.GetGoingHourlyWage(role, RDHiringLevel.Junior);
                float mid = RDHiringService.GetGoingHourlyWage(role, RDHiringLevel.Mid);
                float sr = RDHiringService.GetGoingHourlyWage(role, RDHiringLevel.Senior);
                float ld = RDHiringService.GetGoingHourlyWage(role, RDHiringLevel.Lead);
                int hired = save.Researchers.Count(r => r.Role == role);

                row.Set(0, RoleLabel(role));
                row.Set(1, $"${jr:N0}/h", jr);
                row.Set(2, $"${mid:N0}/h", mid);
                row.Set(3, $"${sr:N0}/h", sr);
                row.Set(4, $"${ld:N0}/h", ld);
                row.Set(5, hired.ToString(), hired);

                if (_pickedRowId == rowId) picked = role;
            }

            if (picked.HasValue)
            {
                var r = picked.Value;
                box.Title(RoleLabel(r));
                box.SectionWords(ModLoc.Get("ardl.hire.tab.market"));
                box.RowWords(LevelLabel(RDHiringLevel.Junior), $"${RDHiringService.GetGoingHourlyWage(r, RDHiringLevel.Junior):N0}/h");
                box.RowWords(LevelLabel(RDHiringLevel.Mid), $"${RDHiringService.GetGoingHourlyWage(r, RDHiringLevel.Mid):N0}/h");
                box.RowWords(LevelLabel(RDHiringLevel.Senior), $"${RDHiringService.GetGoingHourlyWage(r, RDHiringLevel.Senior):N0}/h");
                box.RowWords(LevelLabel(RDHiringLevel.Lead), $"${RDHiringService.GetGoingHourlyWage(r, RDHiringLevel.Lead):N0}/h");

                Transform btns = box.ButtonRow();
                RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, ModLoc.Get("ardl.hire.btn.new_search"), () =>
                {
                    _roleIndex = Array.IndexOf(roles, r);
                    OpenToTab(HiringAppTab.Search, NewSearchRow);
                });
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return MarketSpec;
            }

            box.Title(ModLoc.Get("ardl.hire.tab.market"));
            box.Note(ModLoc.Get("ardl.hire.market.about"));
            return MarketSpec;
        }

        // ==================== TAB 4: SEARCH (HEADHUNTER — MATCHES RLO SCREENSHOT) ====================
        private RDTableSpec WriteSearchTab(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            int day = TimeHelper.CurrentDay;
            save.JobAds ??= new List<RDJobAdData>();

            RDTableRow newSearch = NextRow(NewSearchRow);
            newSearch.Pinned = true;
            newSearch.Set(0, ModLoc.Get("ardl.hire.row.new_search"), RDCellTone.Green);

            RDJobAdData? picked = null;
            foreach (var ad in save.JobAds)
            {
                if (!ad.IsSearch)
                    continue;

                string rowId = "srch:" + ad.AdId;
                RDTableRow row = NextRow(rowId);
                string title = ad.Headcount > 1 ? $"{RoleLabel(ad.Role)} ×{ad.Headcount}" : RoleLabel(ad.Role);
                string status = ad.Delivered
                    ? ModLoc.Get("ardl.hire.status.delivered")
                    : ModLoc.Get("ardl.hire.status.searching");

                row.Set(0, title);
                row.Set(1, LevelLabel(ad.Level), (int)ad.Level);
                row.Set(2, ad.LabName);
                row.Set(3, $"${ad.TotalFee:N0}", ad.TotalFee);
                row.Set(4, $"${ad.FeePaid:N0}", ad.FeePaid);
                row.Set(5, ModLoc.Get("ardl.uni_app.day_num", ("day", ad.DeliveryDay)), ad.DeliveryDay);
                row.Set(6, ad.ApplicantsReceived.ToString(), ad.ApplicantsReceived);
                row.Set(7, status, ad.Delivered ? RDCellTone.Green : RDCellTone.Yellow);

                if (_pickedRowId == rowId) picked = ad;
            }

            if (_pickedRowId == NewSearchRow || (_pickedRowId == null && picked == null))
            {
                WriteNewSearchBox(box, ctx);
                return SearchSpec;
            }

            if (picked != null)
            {
                box.Title($"{RoleLabel(picked.Role)} ×{picked.Headcount}");
                box.Subtitle($"{picked.LabName} · {LevelLabel(picked.Level)}");
                WriteNoticeIfAny(box);

                box.SectionWords(ModLoc.Get("ardl.hire.tab.search"));
                box.RowWords(ModLoc.Get("ardl.hire.col.fee"), $"${picked.TotalFee:N0}");
                box.RowWords(ModLoc.Get("ardl.hire.col.paid"), $"${picked.FeePaid:N0}");
                box.RowWords(ModLoc.Get("ardl.hire.col.delivery"), ModLoc.Get("ardl.uni_app.day_num", ("day", picked.DeliveryDay)));
                box.RowWords(ModLoc.Get("ardl.hire.col.applicants"), picked.ApplicantsReceived.ToString());

                string adId = picked.AdId;
                float rushFee = !picked.Delivered ? RDHiringService.CalculateRushFee(picked, day) : 0f;

                Transform btns = box.ButtonRow();
                if (!picked.Delivered && rushFee > 0f)
                {
                    RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, $"{ModLoc.Get("ardl.hire.btn.rush")} (${rushFee:N0})",
                        () => HandleAction(ctx.Hiring.RushHeadhunterSearch(save, adId, day)));
                }
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.hire.tab.applicants"), () => SwitchTab(HiringAppTab.Applicants));
                RDInfoBox.ButtonWords(btns, RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return SearchSpec;
            }

            return SearchSpec;
        }

        private void WriteNewSearchBox(RDInfoBox box, RDRuntimeContext ctx)
        {
            var save = ctx.SaveManager.CurrentData;
            var labs = ctx.LabManager.GetActiveLabs(save);
            box.Title(ModLoc.Get("ardl.hire.new_search.title"));
            WriteNoticeIfAny(box);

            if (labs.Count == 0)
            {
                box.Line(ModLoc.Get("ardl.lab.none_guide"), RDCellTone.Yellow);
                RDInfoBox.ButtonWords(box.ButtonRow(), RDInfoBox.Additional, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
                return;
            }

            var roles = (ResearcherRole[])Enum.GetValues(typeof(ResearcherRole));
            var levels = (RDHiringLevel[])Enum.GetValues(typeof(RDHiringLevel));

            _labIndex = Mathf.Clamp(_labIndex, 0, labs.Count - 1);
            _roleIndex = Mathf.Clamp(_roleIndex, 0, roles.Length - 1);
            _levelIndex = Mathf.Clamp(_levelIndex, 0, levels.Length - 1);
            _searchHeadcount = Mathf.Clamp(_searchHeadcount, 1, 4);

            var lab = labs[_labIndex];
            var role = roles[_roleIndex];
            var level = levels[_levelIndex];
            var quote = RDHiringService.CalculateSearchQuote(role, level, _searchHeadcount);
            int currentStaff = ctx.LabManager.GetLabStaff(save, lab.LabId).Count;

            if (box.HasSelector)
            {
                box.Selector(labs.Count, _labIndex, i => labs[i].DisplayName, i => { _labIndex = i; RefreshView(); });
                box.Selector(roles.Length, _roleIndex, i => RoleLabel(roles[i]), i => { _roleIndex = i; RefreshView(); });
                box.Selector(levels.Length, _levelIndex, i => LevelLabel(levels[i]), i => { _levelIndex = i; RefreshView(); });
                box.Selector(4, _searchHeadcount - 1,
                    i => ModLoc.Get("ardl.hire.headcount_option", ("count", i + 1)),
                    i => { _searchHeadcount = i + 1; RefreshView(); });
            }

            int deskCap = ctx.Config.GetLabTier(lab.Tier).ResearcherCapacity;
            box.Line(ModLoc.Get("ardl.hire.search.staff_status", ("current", currentStaff), ("desks", deskCap)));
            box.Line(ModLoc.Get("ardl.hire.search.fee_summary",
                ("perHire", $"${quote.FeePerHire:N0}"),
                ("total", $"${quote.TotalFee:N0}"),
                ("upfront", $"${quote.UpfrontRetainer:N0}"),
                ("candidates", quote.ExpectedCandidates),
                ("minDays", quote.MinDays),
                ("maxDays", quote.MaxDays)));
            box.Note(ModLoc.Get("ardl.hire.search.about"));

            Transform btns = box.ButtonRow();
            RDInfoBox.ButtonWords(btns, RDInfoBox.Positive, ModLoc.Get("ardl.hire.btn.commission"), () =>
            {
                var res = ctx.Hiring.StartHeadhunterSearch(save, lab, role, level, _searchHeadcount, TimeHelper.CurrentDay);
                if (res.Success) _pickedRowId = null;
                HandleAction(res);
            });
            RDInfoBox.ButtonWords(btns, RDInfoBox.Negative, ModLoc.Get("ardl.uni_app.btn.close_detail"), CloseDetail);
        }

        private static string RoleLabel(ResearcherRole role)
        {
            string key = role switch
            {
                ResearcherRole.ResearchDirector => "ardl.role.research_director",
                ResearcherRole.ProductDesigner => "ardl.role.product_designer",
                ResearcherRole.MaterialEngineer => "ardl.role.material_engineer",
                ResearcherRole.ProductEngineer => "ardl.role.product_engineer",
                ResearcherRole.QualityTester => "ardl.role.quality_tester",
                ResearcherRole.MarketAnalyst => "ardl.role.market_analyst",
                _ => "ardl.role.product_engineer"
            };
            string loc = ModLoc.Get(key);
            return string.IsNullOrEmpty(loc) || loc == key ? role.ToString() : loc;
        }

        private static string LevelLabel(RDHiringLevel level)
        {
            return level switch
            {
                RDHiringLevel.Junior => ModLoc.Get("ardl.hire.level.junior"),
                RDHiringLevel.Mid => ModLoc.Get("ardl.hire.level.mid"),
                RDHiringLevel.Senior => ModLoc.Get("ardl.hire.level.senior"),
                RDHiringLevel.Lead => ModLoc.Get("ardl.hire.level.lead"),
                _ => level.ToString()
            };
        }

        private static string StageLabel(RDApplicantData app)
        {
            return app.Stage switch
            {
                RDApplyStage.New => ModLoc.Get("ardl.hire.stage.new"),
                RDApplyStage.Shortlisted => ModLoc.Get("ardl.hire.stage.shortlisted"),
                RDApplyStage.Interviewed => ModLoc.Get("ardl.hire.stage.interviewed"),
                RDApplyStage.Offered => ModLoc.Get("ardl.hire.stage.offered"),
                RDApplyStage.Countered => ModLoc.Get("ardl.hire.stage.countered", ("wage", $"${app.CounterHourlyWage:N1}/h")),
                RDApplyStage.Accepted => ModLoc.Get("ardl.hire.stage.accepted"),
                RDApplyStage.Started => ModLoc.Get("ardl.hire.stage.started"),
                RDApplyStage.Declined => ModLoc.Get("ardl.hire.stage.declined"),
                RDApplyStage.Rejected => ModLoc.Get("ardl.hire.stage.rejected"),
                _ => app.Stage.ToString()
            };
        }
    }
}
