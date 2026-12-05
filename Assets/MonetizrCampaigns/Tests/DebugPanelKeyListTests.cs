using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Monetizr.SDK;
using Monetizr.SDK.Debug;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monetizr.Tests
{
    /// <summary>
    /// The debug panel's two list buttons. Each one opens the list it names, and the button of the list on screen is the
    /// one that can't be tapped. They used to be crossed: "Campaigns" opened the development keys and "Development" the
    /// campaign keys (seen on the emulator on 05/12/2026). The development list stays locked until the tenth tap while
    /// the current key is a campaign key.
    /// </summary>
    public class DebugPanelKeyListTests
    {
        private const string CampaignKeyName = "Campaign A";
        private const string DevKeyName = "Dev One";

        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            TestManager.ClearAllSdkKeys();
            DebugSettings.campaignKeys = new List<string> { "key-a" };
            DebugSettings.campaignKeyNames = new Dictionary<string, string> { { "key-a", CampaignKeyName } };
            DebugSettings.devKeys = new List<string> { "dev-1" };
            DebugSettings.devKeyNames = new Dictionary<string, string> { { "dev-1", DevKeyName } };
        }

        [TearDown]
        public void TearDown ()
        {
            TestManager.End();
        }

        [UnityTest]
        public IEnumerator EachButton_OpensTheListItNames ()
        {
            DebugPanel panel = null;
            yield return OpenPanel(p => panel = p);
            AssertList(panel, CampaignKeyName);

            TapDevelopment(panel, 10);
            AssertList(panel, DevKeyName);

            panel.campaignButton.onClick.Invoke();
            AssertList(panel, CampaignKeyName);
        }

        [UnityTest]
        public IEnumerator DevelopmentList_OpensOnTheTenthTap ()
        {
            DebugPanel panel = null;
            yield return OpenPanel(p => panel = p);

            TapDevelopment(panel, 9);
            AssertList(panel, CampaignKeyName);

            TapDevelopment(panel, 1);
            AssertList(panel, DevKeyName);
        }

        [UnityTest]
        public IEnumerator WithADevelopmentKey_OpensOnTheDevelopmentListUnlocked ()
        {
            PlayerPrefs.SetString("Debug_MonetizrAPIKey", "dev-1");

            DebugPanel panel = null;
            yield return OpenPanel(p => panel = p);
            AssertList(panel, DevKeyName);

            panel.campaignButton.onClick.Invoke();
            AssertList(panel, CampaignKeyName);

            TapDevelopment(panel, 1);
            AssertList(panel, DevKeyName);
        }

        private static IEnumerator OpenPanel (System.Action<DebugPanel> found)
        {
            MonetizrManager.ShowDebug();
            yield return null;
            DebugPanel panel = Object.FindFirstObjectByType<DebugPanel>();
            Assert.IsNotNull(panel);
            found(panel);
        }

        private static void TapDevelopment (DebugPanel panel, int taps)
        {
            for (int i = 0; i < taps; i++) panel.developmentButton.onClick.Invoke();
        }

        private static void AssertList (DebugPanel panel, string keyName)
        {
            CollectionAssert.AreEqual(new[] { keyName }, panel.apiKeysList.options.Select(o => o.text).ToArray());

            bool isCampaignList = keyName == CampaignKeyName;
            Assert.AreEqual(!isCampaignList, panel.campaignButton.interactable, "Only the other list's button can be tapped.");
            Assert.AreEqual(isCampaignList, panel.developmentButton.interactable, "Only the other list's button can be tapped.");
        }
    }
}
