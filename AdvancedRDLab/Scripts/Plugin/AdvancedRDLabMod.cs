#nullable enable
using System;
using System.Threading.Tasks;
using AdvancedRDLab.Core;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Plugin;
using AdvancedRDLab.UI;
using AdvancedRDLab.Utilities;
using BAModAPI;
using BigAmbitions.Mods;
using UI.Notification;

[assembly: RegisterModClass(typeof(AdvancedRDLabInitMod))]
[assembly: RegisterModClass(typeof(AdvancedRDLabCityMod))]
[assembly: RegisterModClass(typeof(AdvancedRDLabBlueprintMod))]

namespace AdvancedRDLab.Plugin
{
    public static class ModSettingsState
    {
        public static bool EnableResearchSystem { get; set; } = true;
        public static bool RequireCourseForRDLab { get; set; } = true;
        public static bool RequireEquipmentForLab { get; set; } = true;
        public static bool RequireMaterialsForResearch { get; set; } = true;
        public static bool RequireShiftForActiveStaff { get; set; } = true;
        public static bool EnableDailyUpkeep { get; set; } = true;
        public static float ResearchSpeedMultiplier { get; set; } = 1.0f;
        public static float ResearchCostMultiplier { get; set; } = 1.0f;
        public static float PrototypeFailureRate { get; set; } = 1.0f;
        public static bool EnableCompetitorAI { get; set; } = true;
        public static bool EnableCompetitorNews { get; set; } = true;
        public static float CompetitorSpeedMultiplier { get; set; } = 1.0f;

        public static bool ShowDebugLogs
        {
            get => ModLogger.ShowDebugLogs;
            set => ModLogger.ShowDebugLogs = value;
        }
    }

    /// <summary>
    /// Runs on game initialization: registers Mod Options (including testing toggles),
    /// loads fallback locales/configs, and registers the custom ownable BusinessType "R&D Laboratory".
    /// </summary>
    [ModEntryOnInitializationLoad]
    public sealed class AdvancedRDLabInitMod : IModBigAmbitions
    {
        internal static readonly GameBusinessTypeRegistrar BusinessTypeRegistrar = new();
        internal static readonly GameEquipmentRegistrar EquipmentRegistrar = new();
        internal static readonly GameRivalMapManager RivalMapManager = new();
        private string? _registeredModId;

        public string[] RelativeAssetBundlePaths => Array.Empty<string>();

        public Task OnLoadAsync(ModContext context)
        {
            _registeredModId = context.ModId;
            ModLogger.Initialize(context.Logger);
            ModLoc.LoadFallbackLocales(context.ModRootPath);
            var config = RDConfigLoader.LoadOrGetCached(context.ModRootPath);

            BusinessTypeRegistrar.TryRegister(ModSettingsState.RequireCourseForRDLab, config);
            EquipmentRegistrar.RegisterItemsEarly(config);

            try
            {
                var options = new ModOptions()
                    .AddHeader("ardl.options.header")
                    .AddToggle("enable_research_system", "ardl.options.enable_research", ModSettingsState.EnableResearchSystem,
                        value => ModSettingsState.EnableResearchSystem = value)
                    .AddToggle("require_course_rdlab", "ardl.options.require_course", ModSettingsState.RequireCourseForRDLab,
                        value =>
                        {
                            ModSettingsState.RequireCourseForRDLab = value;
                            BusinessTypeRegistrar.ApplyCourseRequirement(value);
                        })
                    .AddToggle("require_equipment_lab", "ardl.options.require_equipment", ModSettingsState.RequireEquipmentForLab,
                        value => ModSettingsState.RequireEquipmentForLab = value)
                    .AddToggle("require_materials_research", "ardl.options.require_materials", ModSettingsState.RequireMaterialsForResearch,
                        value => ModSettingsState.RequireMaterialsForResearch = value)
                    .AddToggle("require_shift_staff", "ardl.options.require_shift", ModSettingsState.RequireShiftForActiveStaff,
                        value => ModSettingsState.RequireShiftForActiveStaff = value)
                    .AddToggle("enable_daily_upkeep", "ardl.options.enable_upkeep", ModSettingsState.EnableDailyUpkeep,
                        value => ModSettingsState.EnableDailyUpkeep = value)
                    .AddSplitter()
                    .AddSlider("research_speed_pct", "ardl.options.research_speed", 25, 300, 100,
                        value => ModSettingsState.ResearchSpeedMultiplier = value / 100f, "ardl.options.percent_value")
                    .AddSlider("research_cost_pct", "ardl.options.research_cost", 25, 300, 100,
                        value => ModSettingsState.ResearchCostMultiplier = value / 100f, "ardl.options.percent_value")
                    .AddSlider("prototype_fail_pct", "ardl.options.prototype_failure", 0, 200, 100,
                        value => ModSettingsState.PrototypeFailureRate = value / 100f, "ardl.options.percent_value")
                    .AddSplitter()
                    .AddToggle("enable_competitor_ai", "ardl.options.enable_competitors", ModSettingsState.EnableCompetitorAI,
                        value => ModSettingsState.EnableCompetitorAI = value)
                    .AddToggle("enable_competitor_news", "ardl.options.enable_competitor_news", ModSettingsState.EnableCompetitorNews,
                        value => ModSettingsState.EnableCompetitorNews = value)
                    .AddSlider("competitor_speed_pct", "ardl.options.competitor_speed", 25, 250, 100,
                        value => ModSettingsState.CompetitorSpeedMultiplier = value / 100f, "ardl.options.percent_value")
                    .AddToggle("show_debug_logs", "ardl.options.show_debug_logs", ModSettingsState.ShowDebugLogs,
                        value => ModSettingsState.ShowDebugLogs = value);

                OptionsService.Register(context.ModId, options);
                ModLogger.Info($"Advanced R&D Laboratory initialized (ModId={context.ModId}).");
            }
            catch (Exception ex)
            {
                ModLogger.Error("Failed to register Mod Options during initialization", ex);
            }

            return Task.CompletedTask;
        }

        public Task OnUnloadAsync()
        {
            RivalMapManager.Unregister();
            EquipmentRegistrar.UnregisterAll();
            BusinessTypeRegistrar.Unregister();

            if (!string.IsNullOrEmpty(_registeredModId))
            {
                try { OptionsService.RemoveModOptions(_registeredModId); }
                catch (Exception ex) { ModLogger.Warn($"Failed to remove Mod Options on unload: {ex.Message}"); }
            }

            RDConfigLoader.ClearCache();
            ModLogger.Info("Advanced R&D Laboratory init module unloaded.");
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Runs when entering the Blueprint Creator scene: ensures R&D BusinessType and all R&D Furniture/Equipment
    /// prefabs are mapped into PrefabHelper.PrefabCache so they can be placed in blueprints.
    /// </summary>
    [ModEntryOnBlueprintCreatorLoad]
    public sealed class AdvancedRDLabBlueprintMod : IModBigAmbitions
    {
        public string[] RelativeAssetBundlePaths => Array.Empty<string>();

        public Task OnLoadAsync(ModContext context)
        {
            ModLogger.Initialize(context.Logger);
            ModLoc.LoadFallbackLocales(context.ModRootPath);

            var config = RDConfigLoader.LoadOrGetCached(context.ModRootPath);
            AdvancedRDLabInitMod.BusinessTypeRegistrar.TryRegister(ModSettingsState.RequireCourseForRDLab, config);
            AdvancedRDLabInitMod.EquipmentRegistrar.EnsurePrefabsMapped(config);
            ModLogger.Info("Advanced R&D Laboratory prefabs mapped for Blueprint Creator.");
            return Task.CompletedTask;
        }

        public Task OnUnloadAsync()
        {
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Runs when entering the City scene (save loaded): ensures R&D Laboratory BusinessType & Skills
    /// are registered and patched into Recruitment Agencies/Workstations, loads Save Data, syncs
    /// native businesses & employees, re-registers launched products, and spawns the Phone App UI.
    /// </summary>
    [ModEntryOnCityLoad]
    public sealed class AdvancedRDLabCityMod : IModBigAmbitions
    {
        private RDRuntimeContext? _runtime;
        private RDLabPhoneApp? _phoneApp;
        private RDUniversityPhoneApp? _universityApp;
        private RDMachineWorkController? _machineController;
        private RDUniversityCampusController? _campusController;
        private bool _eventsSubscribed;

        public string[] RelativeAssetBundlePaths => Array.Empty<string>();

        public Task OnLoadAsync(ModContext context)
        {
            ModLogger.Initialize(context.Logger);
            ModLoc.LoadFallbackLocales(context.ModRootPath);

            if (!ModSettingsState.EnableResearchSystem)
            {
                ModLogger.Info("R&D system disabled via Mod Options; skipping City load.");
                return Task.CompletedTask;
            }

            var config = RDConfigLoader.LoadOrGetCached(context.ModRootPath);
            AdvancedRDLabInitMod.BusinessTypeRegistrar.TryRegister(ModSettingsState.RequireCourseForRDLab, config);
            AdvancedRDLabInitMod.BusinessTypeRegistrar.EnsureRecruitmentAndWorkstationsPatched();
            AdvancedRDLabInitMod.EquipmentRegistrar.RegisterCitySupplyAndPrefabs(config);

            var saveManager = new RDSaveManager();
            saveManager.LoadFromCurrentGame();

            var productAdapter = new GameProductAdapter();
            var worldAdapter = new GameBusinessAndStaffAdapter();

            _runtime = new RDRuntimeContext(
                config,
                saveManager,
                new GameEconomyAdapter(),
                worldAdapter,
                productAdapter,
                new GameHiringAdapter());

            _runtime.LabManager.SyncWithNativeWorld(
                saveManager.CurrentData,
                TimeHelper.CurrentDay,
                ModSettingsState.RequireEquipmentForLab,
                ModSettingsState.RequireShiftForActiveStaff);

            if (ModSettingsState.EnableCompetitorAI)
            {
                _runtime.CompetitorAI.EnsureCompetitorsInitialized(saveManager.CurrentData, TimeHelper.CurrentDay);
                int spawnedOnMap = AdvancedRDLabInitMod.RivalMapManager.SyncCompetitorLabsToMap(saveManager.CurrentData, enabled: true);
                if (spawnedOnMap > 0)
                    saveManager.SaveToCurrentGame(markGameDirty: false);
            }

            _runtime.ProductMarket.ReRegisterAllProducts(saveManager.CurrentData.Products);

            RLOUniversityBridge.ResetSessionState();
            Services.UniversityService.ExternalCourseProvider = RLOUniversityBridge.TryGetCourseResult;
            SubscribeEvents();
            _phoneApp = RDLabPhoneApp.Create(_runtime);

            if (RLOUniversityBridge.IsInstalled)
            {
                _universityApp = null;
                _campusController = null;
                _phoneApp.OnOpenUniversityAppRequested = () =>
                {
                    if (!RLOUniversityBridge.TryOpenRLOCampusApp(tab: 0, pick: "course:" + RLOUniversityBridge.CourseRdFoundations))
                        ModLogger.Warn("RealLifeOverhaul Campus app is not available.");
                };
                RLOUniversityBridge.SyncLegacyCompletedCoursesToRLO(saveManager.CurrentData, TimeHelper.CurrentDay);
            }
            else
            {
                _universityApp = RDUniversityPhoneApp.Create(_runtime, _phoneApp);
                _phoneApp.OnOpenUniversityAppRequested = () => _universityApp?.OpenToTab(UniAppTab.Courses);
                _campusController = RDUniversityCampusController.Create(_runtime, _universityApp);
            }

            _phoneApp.OnOpenHiringAppRequested = () =>
            {
                if (!RLOHiringBridge.TryOpenRLORolesApp(tab: 1, pick: null))
                    ModLogger.Warn("RealLifeOverhaul Open Roles app is not available.");
            };
            _machineController = RDMachineWorkController.Create(_runtime);

            var compat = worldAdapter.GetCompatibilityInfo();
            ModLogger.Info($"Advanced R&D Laboratory city module loaded (Day={TimeHelper.CurrentDay}, CourseReq={ModSettingsState.RequireCourseForRDLab}, RLO={compat.IsRLODetected}, UniMergedToRLO={RLOUniversityBridge.IsInstalled}).");
            return Task.CompletedTask;
        }

        public Task OnUnloadAsync()
        {
            UnsubscribeEvents();

            if (_phoneApp != null)
            {
                UnityEngine.Object.Destroy(_phoneApp.gameObject);
                _phoneApp = null;
            }

            if (_universityApp != null)
            {
                UnityEngine.Object.Destroy(_universityApp.gameObject);
                _universityApp = null;
            }

            if (_machineController != null)
            {
                UnityEngine.Object.Destroy(_machineController.gameObject);
                _machineController = null;
            }

            if (_campusController != null)
            {
                UnityEngine.Object.Destroy(_campusController.gameObject);
                _campusController = null;
            }

            _runtime?.ProductMarket.UnregisterAll();
            AdvancedRDLabInitMod.EquipmentRegistrar.ResetCityHooks();
            _runtime = null;
            ModLogger.Info("Advanced R&D Laboratory city module unloaded.");
            return Task.CompletedTask;
        }

        private void SubscribeEvents()
        {
            if (_eventsSubscribed)
                return;

            GlobalEvents.onNewDay += OnNewDay;
            GlobalEvents.onNewHour += OnNewHour;
            GlobalEvents.onSaveGame += OnSaveGame;
            GlobalEvents.onBuildingRegistrationChange += OnBuildingRegistrationChange;
            GlobalEvents.onGameUnloaded += OnGameUnloaded;
            _eventsSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_eventsSubscribed)
                return;

            GlobalEvents.onNewDay -= OnNewDay;
            GlobalEvents.onNewHour -= OnNewHour;
            GlobalEvents.onSaveGame -= OnSaveGame;
            GlobalEvents.onBuildingRegistrationChange -= OnBuildingRegistrationChange;
            GlobalEvents.onGameUnloaded -= OnGameUnloaded;
            _eventsSubscribed = false;
        }

        private void OnNewHour()
        {
            if (_runtime == null)
                return;

            try
            {
                if (RLOUniversityBridge.IsInstalled)
                    RLOUniversityBridge.SyncLegacyCompletedCoursesToRLO(_runtime.SaveManager.CurrentData, TimeHelper.CurrentDay);

                var finished = _runtime.ProjectManager.ProcessHourlyMachineTicks(
                    _runtime.SaveManager.CurrentData,
                    TimeHelper.CurrentDay,
                    TimeHelper.CurrentHour,
                    ModSettingsState.ResearchCostMultiplier,
                    ModSettingsState.PrototypeFailureRate,
                    ModSettingsState.RequireShiftForActiveStaff);

                if (finished.Count > 0 || _runtime.SaveManager.CurrentData.ActiveMachineProcesses.Count > 0)
                {
                    _runtime.SaveManager.SaveToCurrentGame(markGameDirty: false);
                    _phoneApp?.RefreshView();
                    _universityApp?.RefreshView();
                }

                if (finished.Count > 0)
                {
                    try
                    {
                        Notifications.Show(
                            NotificationType.Success,
                            "ardl.notif.machine_done",
                            null,
                            5f,
                            "ardl_machine_done_" + TimeHelper.CurrentDay + "_" + TimeHelper.CurrentHour,
                            () => _phoneApp?.SetWindowVisible(true),
                            notificationSound: true,
                            trackOnSaveGame: false);
                    }
                    catch { }
                }

                // RealLifeOverhaul-style hourly reminder when an enrolled R&D University class starts
                var startingClasses = _runtime.University.GetCoursesStartingAtHour(
                    _runtime.SaveManager.CurrentData,
                    TimeHelper.CurrentDay,
                    (int)TimeHelper.GetDayOfWeek(),
                    TimeHelper.CurrentHour);

                if (startingClasses.Count > 0)
                {
                    var first = startingClasses[0];
                    string notifKey = first.Progress.StudyMode == Models.CourseStudyMode.Online
                        ? "ardl.uni.notif.class_starting_online"
                        : "ardl.uni.notif.class_starting_campus";
                    try
                    {
                        Notifications.Show(
                            NotificationType.Info,
                            notifKey,
                            null,
                            6f,
                            $"ardl_uni_start_{first.Course.CourseId}_{TimeHelper.CurrentDay}_{TimeHelper.CurrentHour}",
                            () => _universityApp?.OpenToTab(UniAppTab.Studying),
                            notificationSound: true,
                            trackOnSaveGame: false);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("Error in OnNewHour machine process handler", ex);
            }
        }

        private void OnBuildingRegistrationChange(Address _)
        {
            if (_runtime == null)
                return;

            try
            {
                _runtime.LabManager.SyncWithNativeWorld(
                    _runtime.SaveManager.CurrentData,
                    TimeHelper.CurrentDay,
                    ModSettingsState.RequireEquipmentForLab,
                    ModSettingsState.RequireShiftForActiveStaff);
                _runtime.SaveManager.SaveToCurrentGame(markGameDirty: false);
                _phoneApp?.RefreshView();
            }
            catch (Exception ex)
            {
                ModLogger.Error("Error syncing R&D Labs on building registration change", ex);
            }
        }

        private void OnNewDay()
        {
            if (_runtime == null)
                return;

            try
            {
                var day = TimeHelper.CurrentDay;
                var summary = _runtime.Scheduler.ProcessNewDay(
                    _runtime.SaveManager.CurrentData,
                    day,
                    ModSettingsState.ResearchSpeedMultiplier,
                    ModSettingsState.ResearchCostMultiplier,
                    ModSettingsState.RequireEquipmentForLab,
                    ModSettingsState.RequireShiftForActiveStaff,
                    ModSettingsState.EnableDailyUpkeep,
                    ModSettingsState.PrototypeFailureRate,
                    ModSettingsState.EnableCompetitorAI,
                    ModSettingsState.CompetitorSpeedMultiplier,
                    ModSettingsState.RequireMaterialsForResearch);

                if (summary.Processed)
                {
                    if (ModSettingsState.EnableCompetitorAI)
                        AdvancedRDLabInitMod.RivalMapManager.SyncCompetitorLabsToMap(_runtime.SaveManager.CurrentData, enabled: true);

                    _runtime.SaveManager.SaveToCurrentGame(markGameDirty: false);
                    _phoneApp?.RefreshView();
                    _universityApp?.RefreshView();

                    if (summary.GraduatedStaffCount > 0)
                    {
                        try
                        {
                            Notifications.Show(
                                NotificationType.Success,
                                "ardl.uni.notif.staff_graduated",
                                null,
                                5f,
                                "ardl_uni_staff_grad_" + day,
                                () => _universityApp?.OpenToTab(UniAppTab.StaffTraining),
                                notificationSound: true,
                                trackOnSaveGame: false);
                        }
                        catch { }
                    }

                    if (summary.CompetitorNewsCount > 0 && ModSettingsState.EnableCompetitorNews)
                    {
                        try
                        {
                            Notifications.Show(
                                NotificationType.Info,
                                "ardl.notif.competitor_news",
                                null,
                                5f,
                                "ardl_comp_news_" + day,
                                () => _phoneApp?.SetWindowVisible(true),
                                notificationSound: false,
                                trackOnSaveGame: false);
                        }
                        catch { }
                    }

                    if (summary.NewDecisionEventsCount > 0)
                    {
                        try
                        {
                            Notifications.Show(
                                NotificationType.Info,
                                "ardl.notif.decision_needed",
                                null,
                                6f,
                                "ardl_decision_" + day,
                                () => _phoneApp?.SetWindowVisible(true),
                                notificationSound: true,
                                trackOnSaveGame: false);
                        }
                        catch { }
                    }

                    if (summary.NewB2BOffersCount > 0)
                    {
                        try
                        {
                            Notifications.Show(
                                NotificationType.Success,
                                "ardl.notif.b2b_offer",
                                null,
                                6f,
                                "ardl_b2b_offer_" + day,
                                () => _phoneApp?.OpenToTab(RDTab.Competitors),
                                notificationSound: true,
                                trackOnSaveGame: false);
                        }
                        catch { }
                    }

                    if (summary.AnyLabSuspendedForFunds)
                    {
                        try
                        {
                            Notifications.ShowError("ardl.err.lab_suspended_funds", "ardl_suspended_" + day, trackOnSaveGame: false);
                        }
                        catch { }
                    }

                    ModLogger.DebugLog($"Processed daily R&D tick (Day={day}, RP={summary.TotalRPGenerated:F1}, Upkeep=${summary.TotalUpkeepPaid:N0}).");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error("Error in OnNewDay handler", ex);
            }
        }

        private void OnSaveGame()
        {
            try
            {
                _runtime?.SaveManager.SaveToCurrentGame(markGameDirty: false);
            }
            catch (Exception ex)
            {
                ModLogger.Error("Error in OnSaveGame handler", ex);
            }
        }

        private void OnGameUnloaded()
        {
            UnsubscribeEvents();
        }
    }
}
