using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Quang.UI
{
    /// <summary>
    /// A shop card: title, icon, reward cells, price button and optional badge / owned state.
    /// Pure presentation: it knows nothing about purchasing. The game binds resolved data and listens to <see cref="BuyClicked"/>.
    /// Every reference is optional, so one component serves big bundle cards and small single-item cards.
    /// </summary>
    public class UIShopPackView : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Image icon;
        [SerializeField] private UIButton priceButton;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private RectTransform rewardRoot;
        [SerializeField] private UIItem rewardPrefab;
        [SerializeField] private GameObject badge;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private GameObject ownedState;

        private readonly List<UIItem> rewardItems = new();
        private bool interactable = true;
        private bool owned;

        /// <summary>Raised when the price button is clicked while the card is interactable and not owned.</summary>
        public event Action BuyClicked;

        public IReadOnlyList<UIItem> RewardItems => rewardItems;
        public bool IsOwned => owned;

        protected virtual void Awake()
        {
            if (priceButton != null) priceButton._OnClick += OnPriceClicked;
        }

        protected virtual void OnDestroy()
        {
            if (priceButton != null) priceButton._OnClick -= OnPriceClicked;
        }

        /// <summary>Wires references from code (builders, tests). Null leaves a part unused.</summary>
        public void Configure(TMP_Text title, Image iconImage, UIButton button, TMP_Text price,
            RectTransform rewards, UIItem rewardTemplate, GameObject badgeObject, TMP_Text badgeLabel, GameObject ownedObject)
        {
            if (priceButton != null) priceButton._OnClick -= OnPriceClicked;
            titleText = title;
            icon = iconImage;
            priceButton = button;
            priceText = price;
            rewardRoot = rewards;
            rewardPrefab = rewardTemplate;
            badge = badgeObject;
            badgeText = badgeLabel;
            ownedState = ownedObject;
            if (priceButton != null) priceButton._OnClick += OnPriceClicked;
        }

        public void Bind(ShopPackViewData data)
        {
            if (titleText != null) titleText.text = data.Title ?? string.Empty;
            if (icon != null && data.Icon != null) icon.sprite = data.Icon;
            SetPrice(data.Price);
            BindRewards(data.Rewards);

            bool hasBadge = !string.IsNullOrEmpty(data.BadgeText);
            if (badge != null) badge.SetActive(hasBadge);
            if (badgeText != null && hasBadge) badgeText.text = data.BadgeText;

            SetOwned(data.Owned);
        }

        public void SetPrice(string price)
        {
            if (priceText != null) priceText.text = price ?? string.Empty;
        }

        public void SetInteractable(bool value)
        {
            interactable = value;
            if (priceButton != null) priceButton.SetInteractable(value && !owned);
        }

        public void SetOwned(bool value)
        {
            owned = value;
            if (priceButton != null) priceButton.gameObject.SetActive(!value);
            if (ownedState != null) ownedState.SetActive(value);
            SetInteractable(interactable);
        }

        private void BindRewards(IReadOnlyList<UIItemData> rewards)
        {
            int count = rewards?.Count ?? 0;
            if (rewardRoot == null || rewardPrefab == null) return;

            while (rewardItems.Count < count)
            {
                UIItem item = Instantiate(rewardPrefab, rewardRoot);
                item.gameObject.SetActive(true);
                rewardItems.Add(item);
            }

            for (int i = 0; i < rewardItems.Count; i++)
            {
                bool used = i < count;
                rewardItems[i].gameObject.SetActive(used);
                if (used) rewardItems[i].SetData(rewards[i]);
            }
        }

        private void OnPriceClicked(int _)
        {
            if (!interactable || owned) return;
            BuyClicked?.Invoke();
        }
    }
}
