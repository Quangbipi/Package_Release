using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Quang.Base;

namespace Quang.IAP.Tests
{
    public sealed class EditorPurchaseValidatorTests
    {
        private static StorePurchaseRecord Record(string store) =>
            new("t1", store, "e.coins", "receipt", "fp", PurchaseProductType.Consumable);

        [Test]
        public async Task Validate_EditorStore_IsValid()
        {
            PurchaseValidationResult result = await new EditorPurchaseValidator().ValidateAsync(Record(PurchaseStoreNames.Editor), null, CancellationToken.None);

            Assert.That(result.Status, Is.EqualTo(PurchaseValidationStatus.Valid));
        }

        [Test]
        public async Task Validate_RealStore_IsConfigurationError()
        {
            PurchaseValidationResult result = await new EditorPurchaseValidator().ValidateAsync(Record(PurchaseStoreNames.GooglePlay), null, CancellationToken.None);

            Assert.That(result.Status, Is.EqualTo(PurchaseValidationStatus.ConfigurationError));
        }
    }
}
