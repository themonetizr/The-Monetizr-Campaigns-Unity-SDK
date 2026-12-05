using System;
using System.IO;
using System.Text.RegularExpressions;
using Monetizr.SDK;
using Monetizr.SDK.Analytics;
using Monetizr.SDK.Core;
using Monetizr.SDK.Debug;
using Monetizr.SDK.Utils;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monetizr.Tests
{
    /// <summary>
    /// The setup calls a game makes before MonetizrManager.Initialize, and how Initialize refuses an incomplete setup.
    /// None of these tests let the SDK reach the network.
    /// </summary>
    public class SetupTests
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
        public void SDKVersion_IsAThreePartNumericVersion ()
        {
            Assert.That(MonetizrSettings.SDKVersion, Does.Match(@"^\d+\.\d+\.\d+$"));
        }

#if UNITY_EDITOR
        [Serializable]
        private class PackageJson
        {
            public string version;
        }

        [Test]
        public void SDKVersion_MatchesPackageJson ()
        {
            // Inside a game the SDK is a UPM package; in the SDK host project it sits in Assets/ next to package.json.
            UnityEditor.PackageManager.PackageInfo package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(MonetizrSettings).Assembly);
            string packageJsonPath = package != null ? Path.Combine(package.resolvedPath, "package.json") : Path.Combine(Application.dataPath, "package.json");

            if (!File.Exists(packageJsonPath)) Assert.Ignore($"package.json not found at {packageJsonPath}");

            PackageJson packageJson = JsonUtility.FromJson<PackageJson>(File.ReadAllText(packageJsonPath));
            Assert.AreEqual(packageJson.version, MonetizrSettings.SDKVersion, "MonetizrSettings.SDKVersion is sent to the server and must match package.json.");
        }
#endif

        [Test]
        public void SetAdvertisingIds_StoresTheValues ()
        {
            MonetizrMobileAnalytics.isAdvertisingIDDefined = false;

            MonetizrManager.SetAdvertisingIds("test-ad-id", true);

            Assert.IsTrue(MonetizrMobileAnalytics.isAdvertisingIDDefined);
            Assert.AreEqual("test-ad-id", MonetizrMobileAnalytics.advertisingID);
            Assert.IsTrue(MonetizrMobileAnalytics.limitAdvertising);
        }

        [Test]
        public void SetUserConsentParameters_StoresTheValues ()
        {
            MonetizrManager.SetUserConsentParameters(true, true, true, false, "consent-string");

            Assert.IsTrue(MonetizrManager.s_coppa);
            Assert.IsTrue(MonetizrManager.s_gdpr);
            Assert.IsTrue(MonetizrManager.s_us_privacy);
            Assert.IsFalse(MonetizrManager.s_uoo);
            Assert.AreEqual("consent-string", MonetizrManager.s_consent);
        }

        [Test]
        public void SetGameCoinAsset_RegistersOneRewardPerType ()
        {
            Sprite icon = TestUtils.CreateMockSprite();

            MonetizrManager.SetGameCoinAsset(RewardType.Coins, icon, "Coins", () => 0, reward => { }, 100);
            MonetizrManager.SetGameCoinAsset(RewardType.Coins, icon, "Gems", () => 0, reward => { }, 500);
            MonetizrManager.SetGameCoinAsset(RewardType.AdditionalCoins, icon, "Extra", () => 0, reward => { }, 10);

            Assert.AreEqual(2, MonetizrManager.gameRewards.Count);
            Assert.AreEqual("Gems", MonetizrManager.gameRewards[RewardType.Coins].title);
            Assert.AreEqual(500UL, MonetizrManager.gameRewards[RewardType.Coins].maximumAmount);
        }

        [Test]
        public void GameReward_IsValidOnlyWithASquareIconOfAtLeast128px ()
        {
            Assert.IsTrue(CreateReward(TestUtils.CreateMockSprite(128, 128)).IsSetupValid());
            Assert.IsFalse(CreateReward(TestUtils.CreateMockSprite(64, 64)).IsSetupValid());
            Assert.IsFalse(CreateReward(TestUtils.CreateMockSprite(256, 128)).IsSetupValid());
            Assert.IsFalse(CreateReward(null).IsSetupValid());
        }

        [Test]
        public void SetTeaserPosition_BeforeInitialize_IsKeptForTheInstance ()
        {
            MonetizrManager.SetTeaserPosition(new Vector2(10, 20));

            Assert.AreEqual(new Vector2(10, 20), MonetizrManager.teaserPosition);
        }

        [Test]
        public void IsActiveAndEnabled_IsFalseWithoutInitialize ()
        {
            Assert.IsFalse(MonetizrManager.IsActiveAndEnabled());
        }

        [Test]
        public void ShowCampaignNotificationAndEngage_WithoutInitialize_ReportsSkipped ()
        {
            OnCompleteStatus? status = null;

            MonetizrManager.ShowCampaignNotificationAndEngage(s => status = s);

            Assert.AreEqual(OnCompleteStatus.Skipped, status);
        }

        [Test]
        public void Initialize_WithoutApiKey_DoesNotCreateTheInstance ()
        {
            SetUpEverythingButKeys();
            TestManager.ClearAllSdkKeys();
            MonetizrLogger.isEnabled = true;

            LogAssert.Expect(LogType.Error, new Regex("Missing SDK Settings - API Key"));
            LogAssert.Expect(LogType.Error, new Regex("SDK Setup Incomplete"));
            MonetizrManager.Initialize();

            Assert.IsTrue(MonetizrInstance.Instance == null);
        }

        [Test]
        public void Initialize_WithoutBundleId_DoesNotCreateTheInstance ()
        {
            SetUpEverythingButKeys();
            TestManager.ClearAllSdkKeys();
            MonetizrSettings.apiKey = "NOT_A_REAL_KEY";
            MonetizrLogger.isEnabled = true;

            LogAssert.Expect(LogType.Error, new Regex("Missing SDK Settings - Bundle ID"));
            LogAssert.Expect(LogType.Error, new Regex("SDK Setup Incomplete"));
            MonetizrManager.Initialize();

            Assert.IsTrue(MonetizrInstance.Instance == null);
        }

        [Test]
        public void Initialize_WithoutGameReward_DoesNotCreateTheInstance ()
        {
            SetUpEverythingButKeys();
            UseFakeKeys();
            MonetizrManager.gameRewards.Clear();
            MonetizrLogger.isEnabled = true;

            LogAssert.Expect(LogType.Error, new Regex("Missing SDK Settings - GameReward"));
            LogAssert.Expect(LogType.Error, new Regex("SDK Setup Incomplete"));
            MonetizrManager.Initialize();

            Assert.IsTrue(MonetizrInstance.Instance == null);
        }

        [Test]
        public void Initialize_WithInvalidRewardIcon_DoesNotCreateTheInstance ()
        {
            SetUpEverythingButKeys();
            UseFakeKeys();
            MonetizrManager.SetGameCoinAsset(RewardType.Coins, TestUtils.CreateMockSprite(64, 64), "Coins", () => 0, reward => { }, 100);
            MonetizrLogger.isEnabled = true;

            LogAssert.Expect(LogType.Error, new Regex("GameReward error"));
            LogAssert.Expect(LogType.Error, new Regex("Invalid GameReward Setup"));
            LogAssert.Expect(LogType.Error, new Regex("SDK Setup Incomplete"));
            MonetizrManager.Initialize();

            Assert.IsTrue(MonetizrInstance.Instance == null);
        }

        [Test]
        public void Initialize_WithoutAdvertisingIds_DoesNotCreateTheInstance ()
        {
            SetUpEverythingButKeys();
            UseFakeKeys();
            MonetizrMobileAnalytics.isAdvertisingIDDefined = false;
            MonetizrLogger.isEnabled = true;

            LogAssert.Expect(LogType.Error, new Regex("Missing SDK Settings - Advertising ID"));
            LogAssert.Expect(LogType.Error, new Regex("SDK Setup Incomplete"));
            MonetizrManager.Initialize();

            Assert.IsTrue(MonetizrInstance.Instance == null);
        }

        private static void SetUpEverythingButKeys ()
        {
            MonetizrManager.SetAdvertisingIds("", false);
            MonetizrManager.SetGameCoinAsset(RewardType.Coins, TestUtils.CreateMockSprite(), "Coins", () => 0, reward => { }, 100);
        }

        // Fake values: every test that uses them fails a later check, so Initialize never reaches the network.
        private static void UseFakeKeys ()
        {
            TestManager.ClearAllSdkKeys();
            MonetizrSettings.apiKey = "NOT_A_REAL_KEY";
            MonetizrSettings.bundleID = "com.monetizr.tests";
        }

        private static GameReward CreateReward (Sprite icon)
        {
            return new GameReward { icon = icon, title = "Coins", _GetCurrencyFunc = () => 0, _AddCurrencyAction = reward => { }, maximumAmount = 100 };
        }
    }
}
