using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Quang.Base;

namespace Quang.Data.Tests.Shop
{
    public sealed class ShopPackTests
    {
        private static readonly ItemId Gold = BaseItemIds.Gold;
        private static readonly ItemId Magnet = ItemId.Parse("test.magnet");
        private static readonly ItemId Starter = ItemId.Parse("test.starter_pack");

        private GameData data;
        private int saves;
        private bool failSave;

        [SetUp]
        public void SetUp()
        {
            data = new GameData();
            data.InitData(new[] { Gold, Magnet, Starter });
            saves = 0;
            failSave = false;
        }

        private ItemPackGrantHandler Handler(params ShopPackDefinition[] packs) =>
            new(new ShopPackCatalog(packs), () => data, () =>
            {
                if (failSave) throw new InvalidOperationException("disk full");
                saves++;
            });

        private static ShopPackDefinition Coins(int qty) =>
            new("test.coins", "$0.99", new[] { new ItemReward(Gold, qty) });

        private static ShopPackDefinition StarterPack() =>
            new("test.starter", "$1.99", new[] { new ItemReward(Magnet, 3), new ItemReward(Gold, 500) },
                oneTime: true, ownedMarker: Starter.Value);

        private static PurchaseGrantRequest Request(string product, string txn) =>
            new(txn, new PurchaseProductId(product), PurchaseProductType.Consumable, PurchaseSource.NewPurchase, "Editor", product);

        [Test]
        public async Task Grant_AddsEachRewardByIdAndSaves()
        {
            PurchaseGrantStatus status = await Handler(Coins(1000)).GrantAsync(Request("test.coins", "t1"));

            Assert.That(status, Is.EqualTo(PurchaseGrantStatus.Granted));
            Assert.That(data.GetItemData(Gold).Quantity, Is.EqualTo(1000));
            Assert.That(saves, Is.EqualTo(1));
        }

        [Test]
        public async Task Grant_OneTimePack_AddsRewardsAndOwnedMarker()
        {
            await Handler(StarterPack()).GrantAsync(Request("test.starter", "t1"));

            Assert.That(data.GetItemData(Magnet).Quantity, Is.EqualTo(3));
            Assert.That(data.GetItemData(Gold).Quantity, Is.EqualTo(500));
            Assert.That(data.GetItemData(Starter).Quantity, Is.EqualTo(1));
        }

        [Test]
        public async Task Grant_SameTransactionTwice_ReturnsAlreadyGrantedWithoutAddingAgain()
        {
            ItemPackGrantHandler handler = Handler(Coins(1000));
            await handler.GrantAsync(Request("test.coins", "t1"));

            PurchaseGrantStatus second = await handler.GrantAsync(Request("test.coins", "t1"));

            Assert.That(second, Is.EqualTo(PurchaseGrantStatus.AlreadyGranted));
            Assert.That(data.GetItemData(Gold).Quantity, Is.EqualTo(1000));
        }

        [Test]
        public async Task Grant_NewTransactionOfSamePack_AddsAgain()
        {
            ItemPackGrantHandler handler = Handler(Coins(1000));
            await handler.GrantAsync(Request("test.coins", "t1"));
            await handler.GrantAsync(Request("test.coins", "t2"));

            Assert.That(data.GetItemData(Gold).Quantity, Is.EqualTo(2000));
        }

        [Test]
        public async Task Grant_UnknownPack_ReturnsPermanentFailure()
        {
            PurchaseGrantStatus status = await Handler(Coins(1000)).GrantAsync(Request("test.other", "t1"));

            Assert.That(status, Is.EqualTo(PurchaseGrantStatus.PermanentFailure));
            Assert.That(data.GetItemData(Gold).Quantity, Is.Zero);
        }

        [Test]
        public async Task Grant_SaveFails_ReturnsRetryableAndRestoresState()
        {
            failSave = true;
            ItemPackGrantHandler handler = Handler(Coins(1000));

            PurchaseGrantStatus status = await handler.GrantAsync(Request("test.coins", "t1"));

            Assert.That(status, Is.EqualTo(PurchaseGrantStatus.RetryableFailure));
            Assert.That(data.GetItemData(Gold).Quantity, Is.Zero);

            failSave = false;
            Assert.That(await handler.GrantAsync(Request("test.coins", "t1")), Is.EqualTo(PurchaseGrantStatus.Granted));
            Assert.That(data.GetItemData(Gold).Quantity, Is.EqualTo(1000));
        }

        [Test]
        public async Task Grant_RaisesGrantedOnlyForNewGrant()
        {
            ItemPackGrantHandler handler = Handler(Coins(10));
            var granted = new List<PurchaseProductId>();
            handler.Granted += granted.Add;

            await handler.GrantAsync(Request("test.coins", "t1"));
            await handler.GrantAsync(Request("test.coins", "t1"));

            Assert.That(granted, Has.Count.EqualTo(1));
        }

        [Test]
        public void Catalog_DuplicateProductId_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new ShopPackCatalog(new[] { Coins(1), Coins(2) }));
        }

        [Test]
        public void Catalog_ZeroQuantity_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new ShopPackCatalog(new[] { Coins(0) }));
        }

        [Test]
        public void QuantityOf_SumsMatchingLines()
        {
            Assert.That(StarterPack().QuantityOf(Gold), Is.EqualTo(500));
            Assert.That(StarterPack().QuantityOf(Starter), Is.Zero);
        }

        [Test]
        public void Price_UsesLocalizedWhenAvailable()
        {
            Assert.That(ShopPrice.Resolve(Coins(1), new FakePrices("29.000 ₫")), Is.EqualTo("29.000 ₫"));
        }

        [Test]
        public void Price_FallsBackWhenProviderMissingOrEmpty()
        {
            Assert.That(ShopPrice.Resolve(Coins(1), null), Is.EqualTo("$0.99"));
            Assert.That(ShopPrice.Resolve(Coins(1), new FakePrices(null)), Is.EqualTo("$0.99"));
        }

        private sealed class FakePrices : IPurchasePriceProvider
        {
            private readonly string price;
            public FakePrices(string price) => this.price = price;
#pragma warning disable CS0067
            public event Action PricesChanged;
#pragma warning restore CS0067
            public bool TryGetLocalizedPrice(PurchaseProductId productId, out string value)
            {
                value = price;
                return price != null;
            }
        }
    }
}
