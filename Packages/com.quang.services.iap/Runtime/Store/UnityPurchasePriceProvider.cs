using System;
using Quang.Base;

namespace Quang.IAP
{
    /// <summary>
    /// Localized prices by logical product id: resolves the store product id through the catalog and asks the
    /// Unity adapter for the price it fetched. Assign to <see cref="Locator.PurchasePrices"/>.
    /// </summary>
    public sealed class UnityPurchasePriceProvider : IPurchasePriceProvider
    {
        private readonly PurchaseCatalog catalog;
        private readonly UnityPurchaseStoreAdapter adapter;

        public UnityPurchasePriceProvider(PurchaseCatalog catalog, UnityPurchaseStoreAdapter adapter)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
        }

        public event Action PricesChanged
        {
            add => adapter.PricesChanged += value;
            remove => adapter.PricesChanged -= value;
        }

        public bool TryGetLocalizedPrice(PurchaseProductId productId, out string price)
        {
            price = null;
            return catalog.TryGet(productId, out PurchaseCatalogEntry entry) &&
                   adapter.TryGetLocalizedPrice(PurchaseCatalog.StoreIdFor(entry, adapter.StoreName), out price);
        }
    }
}
