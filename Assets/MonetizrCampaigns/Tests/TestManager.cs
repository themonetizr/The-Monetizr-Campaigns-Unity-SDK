using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Monetizr.SDK;
using Monetizr.SDK.Analytics;
using Monetizr.SDK.Core;
using Monetizr.SDK.Debug;
using Monetizr.SDK.Networking;
using UnityEngine;

namespace Monetizr.Tests
{
    /// <summary>
    /// Saves the SDK's static state, and the PlayerPrefs the SDK reads and writes, before a test and restores them after it.
    /// Tests never need a real API key and never overwrite the keys or the saved missions of the project that runs them.
    /// Call <see cref="Begin"/> in [SetUp] and <see cref="End"/> in [TearDown].
    /// </summary>
    internal static class TestManager
    {
        private static readonly string[] PlayerPrefsKeys = { "Debug_MonetizrAPIKey", "Debug_MonetizrBundleID" };

        // Saved missions and campaign settings (MissionsSerializeManager, LocalSettingsManager): mission tests write them.
        private static readonly string[] SavedDataKeys = { "missions", "campaigns" };

        private static Snapshot snapshot;

        public static void Begin ()
        {
            snapshot = Snapshot.Take();
            MonetizrLogger.isEnabled = false;
            MonetizrManager.gameRewards = new Dictionary<RewardType, GameReward>();
            MonetizrManager.teaserPosition = null;
            MonetizrManager.teaserRoot = null;
            MonetizrManager.isMainMenuVisible = false;
        }

        public static void End ()
        {
            MonetizrManager.CloseSetupUI(true);
            DestroyMonetizrInstance();
            snapshot?.Restore();
            snapshot = null;
        }

        /// <summary>Makes <see cref="MonetizrManager.Initialize"/> see no API key or bundle ID, from any source.</summary>
        public static void ClearAllSdkKeys ()
        {
            MonetizrSettingsMenu.LoadSettings();
            MonetizrSettings.apiKey = "";
            MonetizrSettings.bundleID = "";
            foreach (string key in PlayerPrefsKeys) PlayerPrefs.DeleteKey(key);
        }

        /// <summary>A bare MonetizrInstance with only the managers a test needs. Nothing is requested from the network.</summary>
        public static MonetizrInstance CreateBareMonetizrInstance ()
        {
            GameObject monetizrObject = new GameObject("MonetizrInstance (Test)");
            MonetizrInstance instance = monetizrObject.AddComponent<MonetizrInstance>();
            instance.missionsManager = new SDK.Missions.MissionsManager();
            return instance;
        }

        /// <summary>
        /// Gives a bare instance the HTTP client that request headers and URL macros read. It sends nothing by itself.
        /// Pass an unreachable <paramref name="baseApiUrl"/> (e.g. https://127.0.0.1:1) when the test makes the SDK call its API.
        /// Use https: Unity 6 refuses plain http by default.
        /// </summary>
        public static MonetizrHttpClient AddConnectionsClient (MonetizrInstance instance, string apiKey = "test-api-key", string baseApiUrl = null)
        {
            MonetizrHttpClient client = new MonetizrHttpClient(apiKey);

            if (baseApiUrl != null)
            {
                typeof(MonetizrHttpClient).GetField("_baseApiUrl", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(client, baseApiUrl);
            }

            typeof(MonetizrInstance).GetProperty("ConnectionsClient", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, client);
            return client;
        }

        private static void DestroyMonetizrInstance ()
        {
            if (MonetizrInstance.Instance != null) Object.DestroyImmediate(MonetizrInstance.Instance.gameObject);
            MonetizrInstance.Instance = null;
        }

        private sealed class Snapshot
        {
            private string apiKey;
            private string bundleID;
            private string managerBundleId;
            private bool isLoggerEnabled;
            private Dictionary<RewardType, GameReward> gameRewards;
            private Vector2? teaserPosition;
            private Transform teaserRoot;
            private bool coppa, gdpr, usPrivacy, uoo;
            private string consent;
            private bool isAdvertisingIDDefined;
            private string advertisingID;
            private bool limitAdvertising;
            private bool isUsingEngagedUserAction;
            private bool hasCompletedEngagedUserAction;
            private bool isMainMenuVisible;
            private System.Action pendingInitialize;
            private List<string> campaignKeys, devKeys;
            private Dictionary<string, string> campaignKeyNames, devKeyNames;
            private readonly Dictionary<string, string> playerPrefs = new Dictionary<string, string>();

            public static Snapshot Take ()
            {
                Snapshot s = new Snapshot
                {
                    apiKey = MonetizrSettings.apiKey,
                    bundleID = MonetizrSettings.bundleID,
                    managerBundleId = MonetizrManager.bundleId,
                    isLoggerEnabled = MonetizrLogger.isEnabled,
                    gameRewards = MonetizrManager.gameRewards,
                    teaserPosition = MonetizrManager.teaserPosition,
                    teaserRoot = MonetizrManager.teaserRoot,
                    coppa = MonetizrManager.s_coppa,
                    gdpr = MonetizrManager.s_gdpr,
                    usPrivacy = MonetizrManager.s_us_privacy,
                    uoo = MonetizrManager.s_uoo,
                    consent = MonetizrManager.s_consent,
                    isAdvertisingIDDefined = MonetizrMobileAnalytics.isAdvertisingIDDefined,
                    advertisingID = MonetizrMobileAnalytics.advertisingID,
                    limitAdvertising = MonetizrMobileAnalytics.limitAdvertising,
                    isUsingEngagedUserAction = MonetizrManager.isUsingEngagedUserAction,
                    hasCompletedEngagedUserAction = MonetizrManager.hasCompletedEngagedUserAction,
                    isMainMenuVisible = MonetizrManager.isMainMenuVisible,
                    pendingInitialize = MonetizrManager.pendingInitialize,
                    campaignKeys = DebugSettings.campaignKeys,
                    campaignKeyNames = DebugSettings.campaignKeyNames,
                    devKeys = DebugSettings.devKeys,
                    devKeyNames = DebugSettings.devKeyNames,
                };

                foreach (string key in PlayerPrefsKeys.Concat(SavedDataKeys))
                {
                    s.playerPrefs[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
                }

                return s;
            }

            public void Restore ()
            {
                MonetizrSettings.apiKey = apiKey;
                MonetizrSettings.bundleID = bundleID;
                MonetizrManager.bundleId = managerBundleId;
                MonetizrLogger.isEnabled = isLoggerEnabled;
                MonetizrManager.gameRewards = gameRewards;
                MonetizrManager.teaserPosition = teaserPosition;
                MonetizrManager.teaserRoot = teaserRoot;
                MonetizrManager.SetUserConsentParameters(coppa, gdpr, usPrivacy, uoo, consent);
                MonetizrMobileAnalytics.isAdvertisingIDDefined = isAdvertisingIDDefined;
                MonetizrMobileAnalytics.advertisingID = advertisingID;
                MonetizrMobileAnalytics.limitAdvertising = limitAdvertising;
                MonetizrManager.isUsingEngagedUserAction = isUsingEngagedUserAction;
                MonetizrManager.hasCompletedEngagedUserAction = hasCompletedEngagedUserAction;
                MonetizrManager.isMainMenuVisible = isMainMenuVisible;
                MonetizrManager.pendingInitialize = pendingInitialize;
                DebugSettings.campaignKeys = campaignKeys;
                DebugSettings.campaignKeyNames = campaignKeyNames;
                DebugSettings.devKeys = devKeys;
                DebugSettings.devKeyNames = devKeyNames;

                foreach (KeyValuePair<string, string> pref in playerPrefs)
                {
                    if (pref.Value == null) PlayerPrefs.DeleteKey(pref.Key);
                    else PlayerPrefs.SetString(pref.Key, pref.Value);
                }

                PlayerPrefs.Save();
            }
        }
    }
}
