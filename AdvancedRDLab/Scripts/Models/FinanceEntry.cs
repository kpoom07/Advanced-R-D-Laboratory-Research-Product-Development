#nullable enable
using System;
using Newtonsoft.Json;

namespace AdvancedRDLab.Models
{
    [Serializable]
    public sealed class FinanceEntry
    {
        [JsonProperty("transactionId")] public string TransactionId { get; set; } = string.Empty;
        [JsonProperty("transactionType")] public FinanceTransactionType TransactionType { get; set; }
        [JsonProperty("amount")] public float Amount { get; set; }
        [JsonProperty("gameDay")] public int GameDay { get; set; }
        [JsonProperty("referenceId")] public string ReferenceId { get; set; } = string.Empty;
        [JsonProperty("note")] public string Note { get; set; } = string.Empty;
    }
}
