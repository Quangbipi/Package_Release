using System;

namespace Quang.Base
{
    public static partial class Locator
    {
        private static IPurchaseIntegrityService purchasing;
        private static IPurchasePriceProvider purchasePrices;

        /// <summary>Raised whenever <see cref="Purchasing"/> or <see cref="PurchasePrices"/> is assigned.</summary>
        public static event Action PurchasingChanged;

        /// <summary>The purchase pipeline. Null when purchasing is not composed or not supported on this platform.</summary>
        public static IPurchaseIntegrityService Purchasing
        {
            get => purchasing;
            set
            {
                purchasing = value;
                PurchasingChanged?.Invoke();
            }
        }

        /// <summary>Localized store prices. Null until a store adapter that knows prices is composed.</summary>
        public static IPurchasePriceProvider PurchasePrices
        {
            get => purchasePrices;
            set
            {
                purchasePrices = value;
                PurchasingChanged?.Invoke();
            }
        }
    }
}
