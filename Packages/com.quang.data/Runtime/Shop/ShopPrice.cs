using Quang.Base;

namespace Quang.Data
{
    /// <summary>Picks the price to show for a pack: the store's localized price when known, else the authored fallback.</summary>
    public static class ShopPrice
    {
        public static string Resolve(ShopPackDefinition pack, IPurchasePriceProvider prices)
        {
            if (pack == null) return string.Empty;
            if (prices != null && prices.TryGetLocalizedPrice(pack.ProductId, out string local) && !string.IsNullOrEmpty(local))
                return local;
            return pack.FallbackPrice ?? string.Empty;
        }
    }
}
