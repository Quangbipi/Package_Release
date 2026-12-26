using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Quang.Base;

namespace Quang.Data
{
    /// <summary>
    /// Grants a purchased shop pack by adding each reward (item id, quantity) to <see cref="GameData"/>.
    /// The store transaction id is stored as a reward receipt, so a redelivered or recovered transaction
    /// returns <see cref="PurchaseGrantStatus.AlreadyGranted"/> instead of granting twice.
    /// The grant and its receipt are saved before success is returned (the IAP pipeline confirms the store order after).
    /// </summary>
    public sealed class ItemPackGrantHandler : IPurchaseGrantHandler
    {
        public const string ClaimPrefix = "iap:";

        private readonly IShopPackSource packs;
        private readonly Func<GameData> data;
        private readonly Action save;
        private readonly Func<DateTime> utcNow;

        public ItemPackGrantHandler(IShopPackSource packs, Func<GameData> data, Action save, Func<DateTime> utcNow = null)
        {
            this.packs = packs ?? throw new ArgumentNullException(nameof(packs));
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>Raised on the calling thread after a new grant was saved (not for AlreadyGranted).</summary>
        public event Action<PurchaseProductId> Granted;

        public Task<PurchaseGrantStatus> GrantAsync(PurchaseGrantRequest request, CancellationToken token = default)
        {
            if (token.IsCancellationRequested)
                return Task.FromResult(PurchaseGrantStatus.CancelledBeforeMutation);
            if (string.IsNullOrEmpty(request.TransactionId) || !packs.TryGet(request.ProductId, out ShopPackDefinition pack))
                return Task.FromResult(PurchaseGrantStatus.PermanentFailure);

            GameData game = data();
            if (game == null)
                return Task.FromResult(PurchaseGrantStatus.RetryableFailure);

            game.user.RewardGrantReceipts ??= new List<GameData.RewardGrantReceiptData>();
            string claimId = ClaimPrefix + request.TransactionId;
            foreach (GameData.RewardGrantReceiptData receipt in game.user.RewardGrantReceipts)
            {
                if (receipt != null && receipt.ClaimId == claimId)
                    return Task.FromResult(PurchaseGrantStatus.AlreadyGranted);
            }

            var lines = new List<ItemReward>(pack.Rewards);
            if (pack.HasOwnedMarker) lines.Add(new ItemReward(pack.OwnedMarker, 1));

            // Snapshot so a failed save leaves the in-memory state unchanged (the pipeline retries the grant).
            var before = new Dictionary<ItemId, int>();
            try
            {
                foreach (ItemReward line in lines)
                {
                    if (!before.ContainsKey(line.Id)) before.Add(line.Id, game.GetItemData(line.Id).Quantity);
                }
            }
            catch (KeyNotFoundException)
            {
                // Reward item missing from the item catalog: a content error, retrying will not fix it.
                return Task.FromResult(PurchaseGrantStatus.PermanentFailure);
            }

            var newReceipt = new GameData.RewardGrantReceiptData
            {
                ClaimId = claimId,
                PayloadFingerprint = request.ProductId.Value,
                GrantedUtcTicks = utcNow().Ticks,
            };

            foreach (ItemReward line in lines) game.ClaimItem(line.Id, line.Quantity);
            game.user.RewardGrantReceipts.Add(newReceipt);

            try
            {
                save();
            }
            catch (Exception)
            {
                foreach (KeyValuePair<ItemId, int> pair in before) game.GetItemData(pair.Key).Quantity = pair.Value;
                game.user.RewardGrantReceipts.Remove(newReceipt);
                return Task.FromResult(PurchaseGrantStatus.RetryableFailure);
            }

            Granted?.Invoke(request.ProductId);
            return Task.FromResult(PurchaseGrantStatus.Granted);
        }
    }
}
