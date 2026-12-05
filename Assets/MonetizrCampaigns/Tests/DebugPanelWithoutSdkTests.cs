using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Monetizr.SDK;
using Monetizr.SDK.Core;
using Monetizr.SDK.Debug;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monetizr.Tests
{
    /// <summary>
    /// On a clean install with no API key, Initialize gives up and the debug panel is the only way to pick a key in
    /// the app. It must open without the SDK, save the chosen key and try Initialize again. Nothing reaches the network:
    /// the retried Initialize stops at the missing game rewards.
    /// </summary>
    public class DebugPanelWithoutSdkTests
    {
        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            TestManager.ClearAllSdkKeys();
            DebugSettings.campaignKeys = new List<string> { "key-a" };
            DebugSettings.campaignKeyNames = new Dictionary<string, string> { { "key-a", "com.example.game" } };
            DebugSettings.devKeys = new List<string>();
            DebugSettings.devKeyNames = new Dictionary<string, string>();
        }

        [TearDown]
        public void TearDown ()
        {
            TestManager.End();
        }

        [UnityTest]
        public IEnumerator ShowDebug_WithoutTheSdk_OpensTheDebugPanel ()
        {
            MonetizrManager.ShowDebug();
            yield return null;

            Assert.IsNotNull(Object.FindFirstObjectByType<DebugPanel>());
        }

        [UnityTest]
        public IEnumerator ClosingIt_SavesTheChosenKeyAndRetriesInitialize ()
        {
            MonetizrManager.Initialize();
            Assert.IsNull(MonetizrInstance.Instance, "Initialize should give up without an API key.");

            MonetizrManager.ShowDebug();
            yield return null;
            DebugPanel panel = Object.FindFirstObjectByType<DebugPanel>();
            Assert.IsNotNull(panel);

            // The retried Initialize gets past the API key and stops at the next missing setting.
            MonetizrLogger.isEnabled = true;
            LogAssert.Expect(LogType.Error, new Regex("Missing SDK Settings - GameReward"));
            LogAssert.Expect(LogType.Error, new Regex("SDK Setup Incomplete"));

            panel.SetActive(false, true);
            yield return null;

            Assert.AreEqual("key-a", PlayerPrefs.GetString("Debug_MonetizrAPIKey"));
            Assert.AreEqual("com.example.game", PlayerPrefs.GetString("Debug_MonetizrBundleID"));
            Assert.IsNull(MonetizrInstance.Instance);
            Assert.IsTrue(panel == null, "The debug panel should be destroyed after closing.");
        }

        [UnityTest]
        public IEnumerator WithoutKeyLists_OpensAndClosesWithoutChangingTheKey ()
        {
            DebugSettings.campaignKeys = null;
            DebugSettings.campaignKeyNames = null;
            DebugSettings.devKeys = null;
            DebugSettings.devKeyNames = null;

            MonetizrManager.ShowDebug();
            yield return null;
            DebugPanel panel = Object.FindFirstObjectByType<DebugPanel>();
            Assert.IsNotNull(panel);

            panel.SetActive(false, true);
            yield return null;

            Assert.IsFalse(PlayerPrefs.HasKey("Debug_MonetizrAPIKey"));
        }
    }
}
