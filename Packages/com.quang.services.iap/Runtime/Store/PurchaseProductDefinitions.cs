using System;
using System.Collections.Generic;
using Quang.Base;
using UnityEngine.Purchasing;

namespace Quang.IAP
{
    /// <summary>Builds the Unity Purchasing product list for one store from the logical purchase catalog.</summary>
    public static class PurchaseProductDefinitions
    {
        /// <summary>
        /// One definition per enabled entry that has a product id for <paramref name="storeName"/>.
        /// The definition id and store-specific id are both the store product id, which is what the
        /// integrity service passes to the adapter and what the order translator reports back.
        /// </summary>
        public static List<ProductDefinition> FromCatalog(PurchaseCatalog catalog, string storeName)
        {
            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            var definitions = new List<ProductDefinition>();
            foreach (PurchaseCatalogEntry entry in catalog.Entries)
            {
                if (!entry.Enabled)
                    continue;

                string storeId = PurchaseCatalog.StoreIdFor(entry, storeName);
                if (string.IsNullOrEmpty(storeId))
                    continue;

                definitions.Add(new ProductDefinition(storeId, storeId, ToUnity(entry.Type)));
            }

            return definitions;
        }

        public static ProductType ToUnity(PurchaseProductType type)
        {
            switch (type)
            {
                case PurchaseProductType.Consumable:
                    return ProductType.Consumable;
                case PurchaseProductType.PermanentEntitlement:
                    return ProductType.NonConsumable;
                default:
                    throw new NotSupportedException($"Purchase product type '{type}' is not supported.");
            }
        }
    }
}
