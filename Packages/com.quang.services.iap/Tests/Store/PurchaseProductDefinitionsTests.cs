using System.Linq;
using NUnit.Framework;
using Quang.Base;
using UnityEngine.Purchasing;

namespace Quang.IAP.Tests
{
    public sealed class PurchaseProductDefinitionsTests
    {
        private static PurchaseCatalog Catalog() => new(new[]
        {
            new PurchaseCatalogEntry(new PurchaseProductId("coins"), PurchaseProductType.Consumable, "g.coins", "a.coins", "e.coins", true, 1),
            new PurchaseCatalogEntry(new PurchaseProductId("no-ads"), PurchaseProductType.PermanentEntitlement, "g.noads", "a.noads", "e.noads", true, 1),
            new PurchaseCatalogEntry(new PurchaseProductId("old"), PurchaseProductType.Consumable, "g.old", "a.old", "e.old", false, 1),
            new PurchaseCatalogEntry(new PurchaseProductId("android-only"), PurchaseProductType.Consumable, "g.only", null, null, true, 1),
        });

        [Test]
        public void FromCatalog_UsesStoreIdOfRequestedStore()
        {
            var ids = PurchaseProductDefinitions.FromCatalog(Catalog(), PurchaseStoreNames.AppleAppStore).Select(d => d.id).ToArray();

            Assert.That(ids, Is.EquivalentTo(new[] { "a.coins", "a.noads" }));
        }

        [Test]
        public void FromCatalog_SkipsDisabledEntries()
        {
            var ids = PurchaseProductDefinitions.FromCatalog(Catalog(), PurchaseStoreNames.GooglePlay).Select(d => d.id).ToArray();

            Assert.That(ids, Is.EquivalentTo(new[] { "g.coins", "g.noads", "g.only" }));
        }

        [Test]
        public void FromCatalog_MapsTypesAndUsesStoreIdAsDefinitionAndStoreSpecificId()
        {
            ProductDefinition noAds = PurchaseProductDefinitions.FromCatalog(Catalog(), PurchaseStoreNames.Editor).Single(d => d.id == "e.noads");

            Assert.That(noAds.storeSpecificId, Is.EqualTo("e.noads"));
            Assert.That(noAds.type, Is.EqualTo(ProductType.NonConsumable));
        }

        [Test]
        public void StoreIdFor_PicksStoreSpecificId()
        {
            Catalog().TryGet(new PurchaseProductId("coins"), out PurchaseCatalogEntry entry);

            Assert.That(PurchaseCatalog.StoreIdFor(entry, PurchaseStoreNames.AppleAppStore), Is.EqualTo("a.coins"));
            Assert.That(PurchaseCatalog.StoreIdFor(entry, PurchaseStoreNames.Editor), Is.EqualTo("e.coins"));
            Assert.That(PurchaseCatalog.StoreIdFor(entry, null), Is.EqualTo("g.coins"));
        }
    }
}
