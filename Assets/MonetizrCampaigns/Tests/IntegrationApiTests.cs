using Monetizr.SDK;
using Monetizr.SDK.Core;
using Monetizr.SDK.Utils;
using NUnit.Framework;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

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

        [Test]
        public void StateQueries_WithoutTheSdk_AreFalse ()
        {
            Assert.IsFalse(MonetizrManager.IsInitialized());
            Assert.IsFalse(MonetizrManager.IsActiveAndEnabled());
            Assert.IsFalse(MonetizrManager.HasActiveCampaign());
        }

        [Test]
        public void StateQueries_WithTheSdkButNoCampaigns ()
        {
            TestManager.CreateBareMonetizrInstance();

            Assert.IsTrue(MonetizrManager.IsInitialized());
            Assert.IsFalse(MonetizrManager.IsActiveAndEnabled());
            Assert.IsFalse(MonetizrManager.HasActiveCampaign());
        }

        [Test]
        public void ShowRewardCenter_WithoutTheSdk_ReportsSkipped ()
        {
            OnCompleteStatus? status = null;

            MonetizrManager.ShowRewardCenter(s => status = s);

            Assert.AreEqual(OnCompleteStatus.Skipped, status);
        }

        [Test]
        public void ShowRewardCenter_WithoutCampaigns_ReportsSkipped ()
        {
            TestManager.CreateBareMonetizrInstance();
            OnCompleteStatus? status = null;

            MonetizrManager.ShowRewardCenter(s => status = s);

            Assert.AreEqual(OnCompleteStatus.Skipped, status);
        }

        [Test]
        public void TeaserAndDebugCalls_WithoutTheSdk_DoNotThrow ()
        {
            Assert.DoesNotThrow(() =>
            {
                MonetizrManager.OnMainMenuShow();
                MonetizrManager.ShowTeaser();
                MonetizrManager.HideTeaser();
                MonetizrManager.OnMainMenuHide();
                MonetizrManager.ShowRewardCenter();
                MonetizrManager.ShowDebug();
            });
        }

        [Test]
        public void OnMainMenuShow_BeforeInitialize_LetsTheTeaserShowOnceTheSdkStarts ()
        {
            MonetizrManager.OnMainMenuShow();
            MonetizrInstance instance = TestManager.CreateBareMonetizrInstance();

            MonetizrManager.ApplyPendingSettings(instance);

            Assert.IsTrue(instance.canTeaserBeVisible);
        }

        [Test]
        public void OnMainMenuHide_BeforeInitialize_KeepsTheTeaserHidden ()
        {
            MonetizrManager.OnMainMenuShow();
            MonetizrManager.OnMainMenuHide();
            MonetizrInstance instance = TestManager.CreateBareMonetizrInstance();

            MonetizrManager.ApplyPendingSettings(instance);

            Assert.IsFalse(instance.canTeaserBeVisible);
        }

        [Test]
        public void OnMainMenuShowAndHide_WithTheSdk_ReachTheInstance ()
        {
            MonetizrInstance instance = TestManager.CreateBareMonetizrInstance();

            MonetizrManager.OnMainMenuShow();
            Assert.IsTrue(instance.canTeaserBeVisible);

            MonetizrManager.OnMainMenuHide();
            Assert.IsFalse(instance.canTeaserBeVisible);
        }

        [UnityTest]
        public IEnumerator TeaserHelper_WithoutTheSdk_DoesNotThrow ()
        {
            // Games put TeaserHelper on their menu; it must not break the menu when the SDK did not start.
            GameObject menu = new GameObject("Menu (test)");

            try
            {
                Assert.DoesNotThrow(() => menu.AddComponent<TeaserHelper>());
                yield return null;
                yield return null;
                Assert.IsTrue(MonetizrManager.isMainMenuVisible);

                Assert.DoesNotThrow(() => menu.SetActive(false));
                Assert.IsFalse(MonetizrManager.isMainMenuVisible);
            }
            finally
            {
                Object.DestroyImmediate(menu);
            }
        }

        [UnityTest]
        public IEnumerator TeaserHelper_MenuClosedInTheFrameItOpened_IsNotReported ()
        {
            // Landslice's screen manager: the menu is enabled as the scene loads, disabled in the screen manager's Awake
            // (same frame) and enabled again a frame later. The teaser showed, hid and showed again: two impressions.
            GameObject menu = new GameObject("Menu (test)");

            try
            {
                menu.AddComponent<TeaserHelper>();
                Assert.IsFalse(MonetizrManager.isMainMenuVisible, "The menu counts as open from the next frame.");

                menu.SetActive(false);
                yield return null;
                yield return null;
                Assert.IsFalse(MonetizrManager.isMainMenuVisible, "A menu closed in the frame it opened never counts as open.");

                menu.SetActive(true);
                yield return null;
                yield return null;
                Assert.IsTrue(MonetizrManager.isMainMenuVisible);
            }
            finally
            {
                Object.DestroyImmediate(menu);
            }
        }

        [UnityTest]
        public IEnumerator TeaserHelper_DisabledInTheFrameItWasEnabled_IsNotReported ()
        {
            // Unity keeps a disabled component's coroutines running: it stops them only when the object is deactivated.
            GameObject menu = new GameObject("Menu (test)");

            try
            {
                TeaserHelper helper = menu.AddComponent<TeaserHelper>();
                helper.enabled = false;
                yield return null;
                yield return null;
                Assert.IsFalse(MonetizrManager.isMainMenuVisible);
            }
            finally
            {
                Object.DestroyImmediate(menu);
            }
        }
    }
}
