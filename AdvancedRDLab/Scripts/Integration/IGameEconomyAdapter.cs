#nullable enable
namespace AdvancedRDLab.Integration
{
    public interface IGameEconomyAdapter
    {
        bool IsAvailable { get; }
        float GetPlayerMoney();
        bool TrySpendMoney(float amount, string transactionKey, int gameDay, bool showNotification = true);
        bool TryAddMoney(float amount, string transactionKey, int gameDay, bool showNotification = true);
    }
}
