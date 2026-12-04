#nullable enable
namespace AdvancedRDLab.Models
{
    public enum LabStatus
    {
        NotOwned = 0,
        SetupRequired = 1,
        Operational = 2,
        Understaffed = 3,
        MaintenanceRequired = 4,
        Suspended = 5
    }

    public enum ResearcherRole
    {
        ResearchDirector = 0,
        ProductDesigner = 1,
        MaterialEngineer = 2,
        ProductEngineer = 3,
        QualityTester = 4,
        MarketAnalyst = 5
    }

    public enum CustomerSegment
    {
        Budget = 0,
        Mainstream = 1,
        Premium = 2,
        Luxury = 3,
        Professional = 4
    }

    public enum ResearchStage
    {
        Concept = 0,
        Prototype = 1,
        Testing = 2,
        FinalApproval = 3,
        ReadyForLaunch = 4,
        Completed = 5,
        Cancelled = 6
    }

    public enum PrototypeQualityMode
    {
        Budget = 0,
        Standard = 1,
        HighQuality = 2
    }

    public enum ProductIntegrationMode
    {
        VirtualProduct = 0,
        ProductVariant = 1,
        NativeProduct = 2
    }

    public enum ProductLaunchStatus
    {
        AwaitingMarketIntegration = 0,
        LaunchedNative = 1,
        LaunchedVariant = 2
    }

    public enum FinanceTransactionType
    {
        LabSetup = 0,
        LabUpgrade = 1,
        EquipmentPurchase = 2,
        LabUpkeep = 3,
        StaffHire = 4,
        StaffSalary = 5,
        MarketResearch = 6,
        PrototypeMaterials = 7,
        TestingCost = 8,
        ImprovementCost = 9,
        LaunchCost = 10,
        UniversityTuition = 11,
        B2BWholesaleRevenue = 12,
        LicensingUpfrontRevenue = 13,
        LicensingRoyaltyRevenue = 14,
        ResearchMaterials = 15
    }

    public enum B2BOfferType
    {
        WholesaleOrder = 0,
        ProductLicense = 1
    }

    public enum B2BOfferStatus
    {
        Pending = 0,
        Accepted = 1,
        Rejected = 2,
        Expired = 3,
        Completed = 4
    }
}
