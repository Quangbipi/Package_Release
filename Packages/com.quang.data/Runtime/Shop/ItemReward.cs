using System;
using Quang.Base;
using UnityEngine;

namespace Quang.Data
{
    /// <summary>One reward line of a shop pack: an item id and how many of it. Currency is an item too.</summary>
    [Serializable]
    public struct ItemReward
    {
        [SerializeField] private ItemId id;
        [SerializeField] private int quantity;

        public ItemReward(ItemId id, int quantity)
        {
            this.id = id;
            this.quantity = quantity;
        }

        public ItemId Id => id;
        public int Quantity => quantity;
    }
}
