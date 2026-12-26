using System;

namespace Quang.Base
{
    /// <summary>
    /// Store prices for display. A shop shows the localized store price when this returns one,
    /// and falls back to its own authored price otherwise (store not connected, products not fetched, Editor).
    /// </summary>
    public interface IPurchasePriceProvider
    {
        /// <summary>Raised after the store fetched products, so shops can swap fallback prices for local ones.</summary>
        event Action PricesChanged;

        /// <summary>Localized price string (e.g. "$1.99", "29.000 ₫") for a logical product, if the store has one.</summary>
        bool TryGetLocalizedPrice(PurchaseProductId productId, out string price);
    }
}
