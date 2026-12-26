#if UNITY_EDITOR
using System.Threading;
using System.Threading.Tasks;

namespace Quang.IAP
{
    /// <summary>
    /// Editor-only validator for Unity Purchasing's fake store, whose receipts are not signed.
    /// Accepts only records from <see cref="PurchaseStoreNames.Editor"/>. Compiled out of player builds,
    /// so it can never stand in for real receipt validation.
    /// </summary>
    public sealed class EditorPurchaseValidator : IPurchaseValidator
    {
        public const string NotEditorStore = "PURCHASE_EDITOR_VALIDATOR_STORE_NOT_EDITOR";

        public Task<PurchaseValidationResult> ValidateAsync(StorePurchaseRecord record, PurchaseCatalogEntry entry, CancellationToken token)
        {
            if (record.StoreName != PurchaseStoreNames.Editor)
                return Task.FromResult(PurchaseValidationResult.ConfigurationError(NotEditorStore));

            return Task.FromResult(PurchaseValidationResult.Valid("{\"store\":\"Editor\"}"));
        }
    }
}
#endif
