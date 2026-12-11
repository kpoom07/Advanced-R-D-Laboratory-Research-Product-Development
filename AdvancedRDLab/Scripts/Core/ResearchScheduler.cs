#nullable enable
using System;
using AdvancedRDLab.Integration;
using AdvancedRDLab.Models;
using AdvancedRDLab.Services;
using AdvancedRDLab.Utilities;

namespace AdvancedRDLab.Core
{
    public sealed class DailyTickSummary
    {
        public bool Processed { get; set; }
        public int GameDay { get; set; }
        public float TotalUpkeepPaid { get; set; }
        public float TotalRPGenerated { get; set; }
        public int NewDecisionEventsCount { get; set; }
        public int CompetitorNewsCount { get; set; }
        public int GraduatedStaffCount { get; set; }
        public int NewB2BOffersCount { get; set; }
        public float TotalB2BRoyaltiesReceived { get; set; }
        public int NewApplicantsCount { get; set; }
        public int StartedEmployeesCount { get; set; }
        public bool AnyLabSuspendedForFunds { get; set; }
    }

    /// <summary>
    /// Event-driven daily scheduler triggered on GlobalEvents.onNewDay.
    /// Deduplicates by LastProcessedGameDay. Charges ONLY R&D facility/equipment upkeep
    /// (native Rent & Employee Payroll are handled exclusively by Big Ambitions / RLO to prevent double-charging).
    /// </summary>
    public sealed class ResearchScheduler
    {
        private readonly RDConfigDatabase _config;
        private readonly IGameEconomyAdapter _economy;
        private readonly RDLabManager _labManager;
        private readonly ResearchProjectManager _projectManager;
        private readonly CompetitorAIService? _competitorAI;
        private readonly UniversityService? _university;
        private readonly B2BContractService? _b2bContracts;
        private readonly RDHiringService? _hiring;

        public ResearchScheduler(
            RDConfigDatabase config,
            IGameEconomyAdapter economy,
            RDLabManager labManager,
            ResearchProjectManager projectManager,
            CompetitorAIService? competitorAI = null,
            UniversityService? university = null,
            B2BContractService? b2bContracts = null,
            RDHiringService? hiring = null)
        {
            _config = config;
            _economy = economy;
            _labManager = labManager;
            _projectManager = projectManager;
            _competitorAI = competitorAI;
            _university = university;
            _b2bContracts = b2bContracts;
            _hiring = hiring;
        }

        public DailyTickSummary ProcessNewDay(
            RDLabSaveData save,
            int currentGameDay,
            float researchSpeedMultiplier = 1.0f,
            float researchCostMultiplier = 1.0f,
            bool requireEquipment = true,
            bool requireShiftOrDesk = true,
            bool enableDailyUpkeep = true,
            float prototypeFailureRate = 1.0f,
            bool enableCompetitorAI = true,
            float competitorSpeedMultiplier = 1.0f,
            bool requireMaterials = true)
        {
            var summary = new DailyTickSummary { GameDay = currentGameDay };

            if (currentGameDay <= save.LastProcessedGameDay)
            {
                ModLogger.DebugLog($"Skipping duplicate daily tick for day {currentGameDay} (lastProcessed={save.LastProcessedGameDay}).");
                return summary;
            }

            save.LastProcessedGameDay = currentGameDay;
            summary.Processed = true;

            _labManager.SyncWithNativeWorld(save, currentGameDay, requireEquipment, requireShiftOrDesk);

            if (_university != null)
            {
                var graduated = _university.ProcessDailyGraduations(save, currentGameDay);
                summary.GraduatedStaffCount = graduated.Count;
            }

            if (_hiring != null)
            {
                var hiringSummary = _hiring.ProcessDailyHiring(save, currentGameDay);
                summary.NewApplicantsCount = hiringSummary.NewApplicantsCount;
                summary.StartedEmployeesCount = hiringSummary.StartedEmployeesCount;
            }

            float totalRp = 0f;

            foreach (var lab in _labManager.GetActiveLabs(save))
            {
                var tierCfg = _config.GetLabTier(lab.Tier);
                float upkeep = enableDailyUpkeep ? (float)Math.Round(tierCfg.DailyUpkeep * researchCostMultiplier, 2) : 0f;

                bool fundsOk = true;
                if (upkeep > 0f)
                {
                    if (_economy.GetPlayerMoney() >= upkeep &&
                        _economy.TrySpendMoney(upkeep, "ardl_lab_upkeep", currentGameDay, showNotification: false))
                    {
                        summary.TotalUpkeepPaid += upkeep;
                        RDLabManager.RecordFinance(save, FinanceTransactionType.LabUpkeep, upkeep, currentGameDay, lab.LabId, lab.DisplayName);
                    }
                    else
                    {
                        fundsOk = false;
                        summary.AnyLabSuspendedForFunds = true;
                        ModLogger.Warn($"Lab '{lab.DisplayName}' suspended on day {currentGameDay}: insufficient funds for equipment upkeep (${upkeep:N0}).");
                    }
                }

                _labManager.RefreshLabStatus(save, lab, suspendedByFunds: !fundsOk, requireEquipment: requireEquipment, requireShiftOrDesk: requireShiftOrDesk);

                if (fundsOk && lab.Status == LabStatus.Operational)
                {
                    totalRp += _projectManager.ProcessDailyProgress(save, lab, researchSpeedMultiplier, requireShiftOrDesk);
                    summary.NewDecisionEventsCount += _projectManager.ProcessAutonomousDailySteps(
                        save,
                        lab,
                        currentGameDay,
                        researchCostMultiplier,
                        prototypeFailureRate,
                        requireEquipment,
                        requireMaterials);
                }
            }

            if (_competitorAI != null && enableCompetitorAI)
            {
                var news = _competitorAI.ProcessDailyCompetitors(save, currentGameDay, enableCompetitorAI, competitorSpeedMultiplier);
                summary.CompetitorNewsCount = news.Count;
            }

            if (_b2bContracts != null && enableCompetitorAI)
            {
                var b2b = _b2bContracts.ProcessDailyB2B(save, currentGameDay, enableCompetitorAI);
                summary.NewB2BOffersCount = b2b.NewOffersCount;
                summary.TotalB2BRoyaltiesReceived = b2b.RoyaltiesPaidTotal;
            }

            save.LastDailyRPGenerated = (float)Math.Round(totalRp, 2);
            summary.TotalRPGenerated = save.LastDailyRPGenerated;
            return summary;
        }
    }
}
