using System;
using System.Collections.Generic;
using Quang.Base;
using UnityEngine;

namespace Quang.Data
{
    /// <summary>
    /// A purchasable pack: the logical product id (same id as the purchase catalog), what the player
    /// receives, and the price shown until the store reports a localized one.
    /// </summary>
    [Serializable]
    public class ShopPackDefinition
    {
        [SerializeField] private string productId;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [Tooltip("Shown when the store has no localized price yet (Editor, offline, products not fetched).")]
        [SerializeField] private string fallbackPrice;
        [Tooltip("Bought at most once (starter pack, remove ads). Use with an owned marker to hide it after purchase.")]
        [SerializeField] private bool oneTime;
        [Tooltip("Optional item granted x1 with the pack to remember it was bought. Leave empty for repeatable packs.")]
        [SerializeField] private string ownedMarker;
        [SerializeField] private List<ItemReward> rewards = new();

        public ShopPackDefinition() { }

        public ShopPackDefinition(string productId, string fallbackPrice, IEnumerable<ItemReward> rewards,
            bool oneTime = false, string ownedMarker = null, string displayName = null, Sprite icon = null)
        {
            this.productId = productId;
            this.fallbackPrice = fallbackPrice;
            this.rewards = new List<ItemReward>(rewards ?? Array.Empty<ItemReward>());
            this.oneTime = oneTime;
            this.ownedMarker = ownedMarker;
            this.displayName = displayName;
            this.icon = icon;
        }

        public string ProductIdValue => productId;
        public PurchaseProductId ProductId => new(productId);
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public string FallbackPrice => fallbackPrice;
        public bool OneTime => oneTime;
        public bool HasOwnedMarker => !string.IsNullOrEmpty(ownedMarker);
        public string OwnedMarkerValue => ownedMarker;
        public ItemId OwnedMarker => HasOwnedMarker ? new ItemId(ownedMarker) : default;
        public IReadOnlyList<ItemReward> Rewards => rewards;

        /// <summary>Total quantity of one item across the reward lines (e.g. coins shown on a coin pack).</summary>
        public int QuantityOf(ItemId item)
        {
            int total = 0;
            foreach (ItemReward reward in rewards)
            {
                if (reward.Id == item) total += reward.Quantity;
            }
            return total;
        }
    }
}
