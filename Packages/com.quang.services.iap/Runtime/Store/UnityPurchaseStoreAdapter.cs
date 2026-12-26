using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Quang.Base;
using UnityEngine.Purchasing;

namespace Quang.IAP
{
    public sealed class UnityPurchaseStoreAdapter : IPurchaseStoreAdapter
    {
        private readonly StoreController controller;
        private readonly string storeName;
        private readonly Dictionary<string, PendingOrder> pendingOrdersByTransactionId = new Dictionary<string, PendingOrder>(StringComparer.Ordinal);
        private TaskCompletionSource<StoreRequestResult> activePurchase;
        private TaskCompletionSource<IReadOnlyList<StorePurchaseRecord>> activeFetch;
        private TaskCompletionSource<bool> activeProductFetch;
        private readonly List<ProductDefinition> productDefinitions;
        private readonly Dictionary<string, string> localizedPricesByStoreId = new Dictionary<string, string>(StringComparer.Ordinal);
        private bool connected;
        private bool productsReady;
        private string productsErrorCode;

        public UnityPurchaseStoreAdapter(StoreController controller, string storeName)
            : this(controller, storeName, null)
        {
        }

        /// <param name="products">
        /// Products to fetch on connect (see <see cref="PurchaseProductDefinitions.FromCatalog"/>). Unity Purchasing v5
        /// only sells fetched products, and fetching is what provides localized prices. Null or empty skips the fetch
        /// (legacy behaviour: the adapter is ready as soon as the store connects).
        /// </param>
        public UnityPurchaseStoreAdapter(StoreController controller, string storeName, IReadOnlyList<ProductDefinition> products)
        {
            this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
            this.storeName = string.IsNullOrEmpty(storeName) ? PurchaseStoreNames.GooglePlay : storeName;
            productDefinitions = products == null ? new List<ProductDefinition>() : new List<ProductDefinition>(products);
            productsReady = productDefinitions.Count == 0;

            controller.OnPurchasePending += OnPurchasePending;
            controller.OnPurchaseFailed += OnPurchaseFailed;
            controller.OnPurchaseDeferred += OnPurchaseDeferred;
            controller.OnPurchasesFetched += OnPurchasesFetched;
            controller.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            controller.OnStoreDisconnected += _ => connected = false;
            // Confirmation is fire-and-forget here (the ledger already records Completed); the empty handler
            // stops Unity Purchasing from warning that no confirmation callback is defined.
            controller.OnPurchaseConfirmed += _ => { };
            controller.OnProductsFetched += OnProductsFetched;
            controller.OnProductsFetchFailed += OnProductsFetchFailed;
        }

        public string StoreName => storeName;

        public PurchaseAvailability Availability
        {
            get
            {
                if (!connected)
                    return new PurchaseAvailability(PurchaseCapabilityState.SupportedNotReady, "UNITY_PURCHASING_NOT_CONNECTED");
                if (!productsReady)
                    return new PurchaseAvailability(PurchaseCapabilityState.SupportedNotReady, productsErrorCode ?? "UNITY_PRODUCTS_NOT_FETCHED");
                return new PurchaseAvailability(PurchaseCapabilityState.Ready);
            }
        }

        public event Action<StorePurchaseRecord> PurchaseObserved;

        /// <summary>Raised after products were fetched and localized prices are known.</summary>
        public event Action PricesChanged;

        public async Task ConnectAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            await controller.Connect().ConfigureAwait(false);
            connected = true;

            if (productDefinitions.Count == 0 || productsReady)
                return;

            activeProductFetch = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (token.CanBeCanceled)
                token.Register(() => activeProductFetch.TrySetCanceled());

            controller.FetchProductsWithNoRetries(productDefinitions);
            await activeProductFetch.Task.ConfigureAwait(false);
        }

        /// <summary>Localized price string the store reported for a store product id.</summary>
        public bool TryGetLocalizedPrice(string storeProductId, out string price)
        {
            price = null;
            if (string.IsNullOrEmpty(storeProductId))
                return false;

            lock (localizedPricesByStoreId)
                return localizedPricesByStoreId.TryGetValue(storeProductId, out price) && !string.IsNullOrEmpty(price);
        }

        public Task<StoreRequestResult> BeginPurchaseAsync(string storeProductId, CancellationToken token)
        {
            activePurchase = new TaskCompletionSource<StoreRequestResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (token.CanBeCanceled)
                token.Register(() => activePurchase.TrySetCanceled());

            controller.PurchaseProduct(storeProductId);
            return activePurchase.Task;
        }

        public Task<IReadOnlyList<StorePurchaseRecord>> FetchPurchasesAsync(CancellationToken token)
        {
            activeFetch = new TaskCompletionSource<IReadOnlyList<StorePurchaseRecord>>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (token.CanBeCanceled)
                token.Register(() => activeFetch.TrySetCanceled());

            controller.FetchPurchases();
            return activeFetch.Task;
        }

        public async Task<StoreRestoreResult> RestoreAsync(CancellationToken token)
        {
            var restore = new TaskCompletionSource<StoreRestoreResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (token.CanBeCanceled)
                token.Register(() => restore.TrySetCanceled());

            controller.RestoreTransactions((success, message) =>
            {
                if (!success)
                    restore.TrySetResult(StoreRestoreResult.Failed(message));
                else
                    restore.TrySetResult(StoreRestoreResult.Success(Array.Empty<StorePurchaseRecord>()));
            });

            return await restore.Task.ConfigureAwait(false);
        }

        public Task<StoreConfirmationResult> ConfirmAsync(string transactionId, CancellationToken token)
        {
            if (string.IsNullOrEmpty(transactionId) || !pendingOrdersByTransactionId.TryGetValue(transactionId, out PendingOrder pendingOrder))
                return Task.FromResult(StoreConfirmationResult.RetryableFailure("UNITY_PENDING_ORDER_NOT_FOUND"));

            token.ThrowIfCancellationRequested();
            controller.ConfirmPurchase(pendingOrder);
            return Task.FromResult(StoreConfirmationResult.Success());
        }

        private void OnProductsFetched(List<Product> products)
        {
            lock (localizedPricesByStoreId)
            {
                if (products != null)
                {
                    foreach (Product product in products)
                    {
                        string id = product?.definition?.storeSpecificId;
                        string price = product?.metadata?.localizedPriceString;
                        if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(price))
                            localizedPricesByStoreId[id] = price;
                    }
                }
            }

            productsReady = true;
            productsErrorCode = null;
            activeProductFetch?.TrySetResult(true);
            PricesChanged?.Invoke();
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            // Some products may still have been fetched (OnProductsFetched is raised for those); without any,
            // purchases stay disabled and the shop keeps its fallback prices.
            if (!productsReady)
                productsErrorCode = "UNITY_PRODUCTS_FETCH_FAILED";
            activeProductFetch?.TrySetResult(false);
        }

        private void OnPurchasePending(PendingOrder order)
        {
            UnityOrderSnapshot snapshot = UnityOrderTranslator.FromUnityOrder(order, UnityOrderKind.Pending, storeName);
            StoreRequestResult result = UnityOrderTranslator.TranslateRequestResult(snapshot);
            if (result.Status == StoreRequestStatus.Observed)
            {
                pendingOrdersByTransactionId[result.ObservedPurchase.TransactionId] = order;
                PurchaseObserved?.Invoke(result.ObservedPurchase);
            }

            activePurchase?.TrySetResult(result);
        }

        private void OnPurchaseFailed(FailedOrder order)
        {
            activePurchase?.TrySetResult(UnityOrderTranslator.TranslateRequestResult(UnityOrderTranslator.FromUnityFailedOrder(order)));
        }

        private void OnPurchaseDeferred(DeferredOrder order)
        {
            UnityOrderSnapshot snapshot = UnityOrderTranslator.FromUnityOrder(order, UnityOrderKind.Deferred, storeName);
            activePurchase?.TrySetResult(UnityOrderTranslator.TranslateRequestResult(snapshot));
        }

        private void OnPurchasesFetched(Orders orders)
        {
            var records = new List<StorePurchaseRecord>();
            AddRecords(records, orders.PendingOrders, UnityOrderKind.Pending);
            AddRecords(records, orders.ConfirmedOrders, UnityOrderKind.Confirmed);
            activeFetch?.TrySetResult(records);
        }

        private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            activeFetch?.TrySetException(new InvalidOperationException(failure.Message));
        }

        private void AddRecords<TOrder>(List<StorePurchaseRecord> records, IReadOnlyList<TOrder> orders, UnityOrderKind kind) where TOrder : Order
        {
            if (orders == null)
                return;

            foreach (TOrder order in orders)
            {
                UnityOrderSnapshot snapshot = UnityOrderTranslator.FromUnityOrder(order, kind, storeName);
                if (UnityOrderTranslator.TryTranslatePurchase(snapshot, out StorePurchaseRecord record, out _))
                    records.Add(record);
            }
        }
    }
}
