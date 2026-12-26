using System.Collections.Generic;
using Quang.Base;
using UnityEngine;

namespace Quang.Data
{
    /// <summary>
    /// Authored shop packs: what each purchasable product grants and its fallback price.
    /// Product ids must match the purchase catalog (store id mapping) of the IAP package.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopPacks", menuName = "Quang/Shop/Shop Pack Catalog")]
    public sealed class ShopPackCatalogSO : ScriptableObject, IShopPackSource
    {
        [SerializeField] private List<ShopPackDefinition> packs = new();

        private ShopPackCatalog catalog;

        private ShopPackCatalog Catalog => catalog ??= new ShopPackCatalog(packs);

        public IReadOnlyList<ShopPackDefinition> Packs => Catalog.Packs;

        public bool TryGet(PurchaseProductId productId, out ShopPackDefinition pack) => Catalog.TryGet(productId, out pack);

        private void OnValidate() => catalog = null;

        private void OnEnable() => catalog = null;
    }
}
