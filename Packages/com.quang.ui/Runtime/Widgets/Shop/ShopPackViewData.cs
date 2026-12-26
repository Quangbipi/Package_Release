using System.Collections.Generic;
using UnityEngine;

namespace Quang.UI
{
    /// <summary>Everything a <see cref="UIShopPackView"/> shows, already resolved by the game (names, icons, price).</summary>
    public struct ShopPackViewData
    {
        public string Title;
        public Sprite Icon;
        public string Price;
        public IReadOnlyList<UIItemData> Rewards;
        /// <summary>One-time pack already bought: the price button is hidden and the owned state shown.</summary>
        public bool Owned;
        /// <summary>Badge text such as "ONE-TIME OFFER"; empty hides the badge.</summary>
        public string BadgeText;
    }
}
