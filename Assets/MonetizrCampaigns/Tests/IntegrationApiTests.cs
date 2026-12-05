using Monetizr.SDK;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// The calls a game makes on MonetizrManager. A game may call them before Initialize, or after Initialize gave up
    /// (no API key on a clean install), so none of them may throw when the SDK is not running.
    /// </summary>
    public class IntegrationApiTests
    {
        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
        }

        [TearDown]
        public void TearDown ()
        {
            TestManager.End();
        }

        [Test]
        public void SetGameCoinMaximumReward_WithoutTheSdk_UpdatesTheReward ()
        {
            MonetizrManager.SetGameCoinAsset(RewardType.Reward1, null, "Coins", () => 0, _ => { }, 100);

            MonetizrManager.SetGameCoinMaximumReward(RewardType.Reward1, 500);

            Assert.AreEqual(500, MonetizrManager.gameRewards[RewardType.Reward1].maximumAmount);
        }

        [Test]
        public void SetGameCoinMaximumReward_ForAnUnknownReward_DoesNothing ()
        {
            Assert.DoesNotThrow(() => MonetizrManager.SetGameCoinMaximumReward(RewardType.Reward2, 500));
            Assert.IsFalse(MonetizrManager.gameRewards.ContainsKey(RewardType.Reward2));
        }

        [Test]
        public void GetMainCanvas_WithoutTheSdk_ReturnsNull ()
        {
            Assert.IsNull(MonetizrManager.GetMainCanvas());
        }
    }
}
