using System;
using System.Collections.Generic;
using Quang.Base;

namespace Quang.Data
{
    /// <summary>Validated, indexed set of shop packs. Built from <see cref="ShopPackCatalogSO"/> or directly in tests.</summary>
    public sealed class ShopPackCatalog : IShopPackSource
    {
        private readonly List<ShopPackDefinition> packs;
        private readonly Dictionary<PurchaseProductId, ShopPackDefinition> byId = new();

        public ShopPackCatalog(IEnumerable<ShopPackDefinition> definitions)
        {
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            packs = new List<ShopPackDefinition>(definitions);

            for (int i = 0; i < packs.Count; i++)
            {
                ShopPackDefinition pack = packs[i] ?? throw new InvalidOperationException($"Shop pack {i} is null.");
                PurchaseProductId id;
                try
                {
                    id = pack.ProductId;
                }
                catch (ArgumentException)
                {
                    throw new InvalidOperationException($"Shop pack {i} has invalid product id '{pack.ProductIdValue}'.");
                }

                if (byId.ContainsKey(id))
                    throw new InvalidOperationException($"Shop pack {i} duplicates product id '{id}'.");

                foreach (ItemReward reward in pack.Rewards)
                {
                    if (!reward.Id.IsValid)
                        throw new InvalidOperationException($"Shop pack '{id}' has a reward with invalid item id '{reward.Id}'.");
                    if (reward.Quantity <= 0)
                        throw new InvalidOperationException($"Shop pack '{id}' reward '{reward.Id}' must have quantity > 0.");
                }

                if (pack.HasOwnedMarker && !ItemId.TryParse(pack.OwnedMarkerValue, out _))
                    throw new InvalidOperationException($"Shop pack '{id}' has invalid owned marker '{pack.OwnedMarkerValue}'.");

                byId.Add(id, pack);
            }
        }

        public IReadOnlyList<ShopPackDefinition> Packs => packs;

        public bool TryGet(PurchaseProductId productId, out ShopPackDefinition pack) => byId.TryGetValue(productId, out pack);
    }
}
