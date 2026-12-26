using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Quang.UI.Tests
{
    public sealed class ShopProbeButton : UIButton
    {
        public void Configure(Button target) => button = target;
        public void Click() => OnClick();
    }

    public sealed class UIShopPackViewTests
    {
        private readonly List<Object> created = new();
        private UIShopPackView view;
        private ShopProbeButton button;
        private RectTransform rewardRoot;

        [SetUp]
        public void SetUp()
        {
            UIButton.DefaultClickSfx = false;
            var root = New("Card", typeof(RectTransform), typeof(UIShopPackView));
            view = root.GetComponent<UIShopPackView>();

            var buttonGo = New("Price", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ShopProbeButton));
            button = buttonGo.GetComponent<ShopProbeButton>();
            button.Configure(buttonGo.GetComponent<Button>());

            rewardRoot = New("Rewards", typeof(RectTransform)).GetComponent<RectTransform>();
            var template = New("Reward", typeof(RectTransform), typeof(UIItem));
            var iconGo = New("Icon", typeof(RectTransform), typeof(Image));
            var qtyGo = New("Qty", typeof(RectTransform), typeof(TextMeshProUGUI));
            iconGo.transform.SetParent(template.transform);
            qtyGo.transform.SetParent(template.transform);
            SetField(template.GetComponent<UIItem>(), "icon", iconGo.GetComponent<Image>());
            SetField(template.GetComponent<UIItem>(), "quantityText", qtyGo.GetComponent<TMP_Text>());
            SetField(template.GetComponent<UIItem>(), "anims", new List<UIAnim>());

            var owned = New("Owned", typeof(RectTransform));
            view.Configure(null, null, button, null, rewardRoot, template.GetComponent<UIItem>(), null, null, owned);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
            UIButton.DefaultClickSfx = true;
        }

        [Test]
        public void Bind_CreatesOneActiveCellPerReward_AndHidesExtrasOnRebind()
        {
            view.Bind(Data(3));
            Assert.That(view.RewardItems, Has.Count.EqualTo(3));

            view.Bind(Data(1));
            int active = 0;
            foreach (UIItem item in view.RewardItems) if (item.gameObject.activeSelf) active++;
            Assert.That(active, Is.EqualTo(1));
            foreach (UIItem item in view.RewardItems) created.Add(item.gameObject);
        }

        [Test]
        public void Click_RaisesBuyClickedOnce()
        {
            int clicks = 0;
            view.BuyClicked += () => clicks++;
            view.Bind(Data(0));

            button.Click();

            Assert.That(clicks, Is.EqualTo(1));
        }

        [Test]
        public void Owned_HidesPriceButtonAndIgnoresClicks()
        {
            int clicks = 0;
            view.BuyClicked += () => clicks++;
            ShopPackViewData data = Data(0);
            data.Owned = true;
            view.Bind(data);

            button.Click();

            Assert.That(button.gameObject.activeSelf, Is.False);
            Assert.That(clicks, Is.Zero);
        }

        [Test]
        public void NotInteractable_IgnoresClicks()
        {
            int clicks = 0;
            view.BuyClicked += () => clicks++;
            view.Bind(Data(0));
            view.SetInteractable(false);

            button.Click();

            Assert.That(clicks, Is.Zero);
        }

        private static ShopPackViewData Data(int rewards)
        {
            var list = new List<UIItemData>();
            for (int i = 0; i < rewards; i++) list.Add(new UIItemData(null, i + 1, Color.white));
            return new ShopPackViewData { Title = "Pack", Price = "$0.99", Rewards = list };
        }

        private GameObject New(string name, params System.Type[] components)
        {
            var go = new GameObject(name, components);
            created.Add(go);
            return go;
        }

        private static void SetField(object target, string field, object value) =>
            typeof(UIItem).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(target, value);
    }
}
