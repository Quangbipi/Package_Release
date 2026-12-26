using System.Collections.Generic;
using Quang.Base;

namespace Quang.Data
{
    /// <summary>Lookup of shop packs by logical product id.</summary>
    public interface IShopPackSource
    {
        IReadOnlyList<ShopPackDefinition> Packs { get; }

        bool TryGet(PurchaseProductId productId, out ShopPackDefinition pack);
    }
}
