#nullable enable
using System;
using AdvancedRDLab.Utilities;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Safe adapter over Big Ambitions' GameManager.ChangeMoneySafe API.
    /// Never modifies GameInstance.Money directly.
    /// </summary>
    public sealed class GameEconomyAdapter : IGameEconomyAdapter
    {
        public bool IsAvailable => SaveGameManager.Current != null;

        public float GetPlayerMoney()
        {
            return SaveGameManager.Current?.Money ?? 0f;
        }

        public bool TrySpendMoney(float amount, string transactionKey, int gameDay, bool showNotification = true)
        {
            if (amount <= 0f)
                return true;

            if (SaveGameManager.Current == null)
            {
                ModLogger.Warn($"Cannot spend ${amount:N0} ({transactionKey}): SaveGameManager.Current is null.");
                return false;
            }

            if (SaveGameManager.Current.Money < amount)
            {
                return false;
            }

            try
            {
                var info = new TransactionInfo(transactionKey, isTaxDeductible: true);
                bool ok = GameManager.ChangeMoneySafe(
                    -amount,
                    info,
                    gameDay > 0 ? gameDay : TimeHelper.CurrentDay,
                    address: null,
                    force: false,
                    showNotification: showNotification);

                if (ok)
                {
                    ModLogger.DebugLog($"Charged ${amount:N0} via GameManager.ChangeMoneySafe ({transactionKey}).");
                }
                return ok;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"GameManager.ChangeMoneySafe failed for {transactionKey} (${amount:N0})", ex);
                return false;
            }
        }

        public bool TryAddMoney(float amount, string transactionKey, int gameDay, bool showNotification = true)
        {
            if (amount <= 0f)
                return true;

            if (SaveGameManager.Current == null)
            {
                ModLogger.Warn($"Cannot add ${amount:N0} ({transactionKey}): SaveGameManager.Current is null.");
                return false;
            }

            try
            {
                var info = new TransactionInfo(transactionKey, isTaxDeductible: false);
                bool ok = GameManager.ChangeMoneySafe(
                    amount,
                    info,
                    gameDay > 0 ? gameDay : TimeHelper.CurrentDay,
                    address: null,
                    force: true,
                    showNotification: showNotification);

                if (ok)
                {
                    ModLogger.DebugLog($"Added ${amount:N0} via GameManager.ChangeMoneySafe ({transactionKey}).");
                }
                return ok;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"GameManager.ChangeMoneySafe failed to add for {transactionKey} (${amount:N0})", ex);
                return false;
            }
        }
    }
}
