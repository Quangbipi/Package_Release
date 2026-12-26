using NUnit.Framework;

namespace Quang.Base.Tests
{
    public class SceneGameManagerTimedProgressTests
    {
        [TestCase(0f, 5f, 0.9f, 0f)]
        [TestCase(2.5f, 5f, 0.9f, 0.5f)]
        [TestCase(5f, 5f, 0.9f, 1f)]
        [TestCase(9f, 5f, 0.45f, 0.5f)]
        [TestCase(0f, 0f, 0.9f, 1f)]
        public void TimedProgress_IsSlowerOfTimeAndLoad(float elapsed, float minSeconds, float load, float expected)
        {
            Assert.AreEqual(expected, SceneGameManager.TimedProgress(elapsed, minSeconds, load), 1e-4f);
        }
    }
}
