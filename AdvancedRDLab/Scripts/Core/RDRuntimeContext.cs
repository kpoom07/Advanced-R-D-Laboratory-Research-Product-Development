#nullable enable
using AdvancedRDLab.Integration;
using AdvancedRDLab.Services;

namespace AdvancedRDLab.Core
{
    public sealed class RDRuntimeContext
    {
        public RDConfigDatabase Config { get; }
        public RDSaveManager SaveManager { get; }
        public IGameEconomyAdapter Economy { get; }
        public IGameBusinessAndStaffAdapter WorldAdapter { get; }
        public IProductMarketAdapter ProductMarket { get; }
        public RDLabManager LabManager { get; }
        public MarketResearchService MarketResearch { get; }
        public ResearchProjectManager ProjectManager { get; }
        public CompetitorAIService CompetitorAI { get; }
        public UniversityService University { get; }
        public B2BContractService B2BContracts { get; }
        public RDHiringService Hiring { get; }
        public ResearchScheduler Scheduler { get; }

        public RDRuntimeContext(
            RDConfigDatabase config,
            RDSaveManager saveManager,
            IGameEconomyAdapter economy,
            IGameBusinessAndStaffAdapter worldAdapter,
            IProductMarketAdapter productMarket,
            IRDHiringNativeAdapter? hiringNativeAdapter = null)
        {
            Config = config;
            SaveManager = saveManager;
            Economy = economy;
            WorldAdapter = worldAdapter;
            ProductMarket = productMarket;
            LabManager = new RDLabManager(config, economy, worldAdapter);
            MarketResearch = new MarketResearchService(config);
            ProjectManager = new ResearchProjectManager(config, economy, productMarket, LabManager);
            CompetitorAI = new CompetitorAIService(config);
            University = new UniversityService(config, economy);
            B2BContracts = new B2BContractService(config, economy);
            Hiring = new RDHiringService(economy, hiringNativeAdapter);
            Scheduler = new ResearchScheduler(config, economy, LabManager, ProjectManager, CompetitorAI, University, B2BContracts, Hiring);
        }
    }
}
