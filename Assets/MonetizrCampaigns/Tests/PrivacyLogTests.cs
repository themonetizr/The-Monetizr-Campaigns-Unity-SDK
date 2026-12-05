using System.Collections.Generic;
using System.Linq;
using Monetizr.SDK;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Debug;
using Monetizr.SDK.Missions;
using Monetizr.SDK.Networking;
using Monetizr.SDK.Prebid;
using NUnit.Framework;
using UnityEngine;

namespace Monetizr.Tests
{
    /// <summary>
    /// What the SDK logs when the game enables the logger. Test builds show the log on screen, and testers share screenshots
    /// of it: the API key, the player's IP, location and advertising ID must not be there.
    /// </summary>
    public class PrivacyLogTests
    {
        private const string ApiKey = "secret-api-key-0123456789";
        private readonly List<string> logs = new List<string>();

        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            MonetizrLogger.isEnabled = true;
            logs.Clear();
            Application.logMessageReceived += Capture;
        }

        [TearDown]
        public void TearDown ()
        {
            Application.logMessageReceived -= Capture;
            TestManager.End();
        }

        private void Capture (string message, string stackTrace, LogType type)
        {
            logs.Add(message);
        }

        private string AllLogs => string.Join("\n", logs);

        [Test]
        public void SavedMissions_AreLoggedWithoutTheApiKey ()
        {
            MissionsSerializeManager serializer = new MissionsSerializeManager();
            serializer.GetMissions().Add(new Mission { apiKey = ApiKey, campaignId = "c1", serverId = 1 });

            serializer.SaveData();
            serializer.LoadData();

            StringAssert.Contains("Saving missions", AllLogs);
            StringAssert.Contains("Loading missions", AllLogs);
            StringAssert.DoesNotContain(ApiKey, AllLogs);
            Assert.AreEqual(ApiKey, serializer.GetMissions().Single().apiKey, "Only the log hides the key: the saved data keeps it.");
        }

        [Test]
        public void EndpointUrl_IsLoggedWithoutItsQuery ()
        {
            TestManager.AddConnectionsClient(TestManager.CreateBareMonetizrInstance());
            ServerCampaign campaign = TestUtils.CreateCampaignWithSettings("c1",
                ("endpoint_params", "{\"device.ip\":\"203.0.113.7\",\"device.geo.lat\":\"-23.5505\"}"));

            NetworkingUtils.BuildEndpointURL(campaign, "https://ssp.example.com/vast?yob=1990");

            StringAssert.Contains("https://ssp.example.com/vast", AllLogs);
            StringAssert.DoesNotContain("203.0.113.7", AllLogs);
            StringAssert.DoesNotContain("-23.5505", AllLogs);
            StringAssert.DoesNotContain("1990", AllLogs);
        }

        [TestCase("secret-api-key-0123456789", "secr...")]
        [TestCase("LOCAL_TESTING", "LOCA...")]
        [TestCase("short", "...")]
        [TestCase("", "")]
        public void ApiKeys_AreMaskedToTheirFirstCharacters (string key, string logged)
        {
            Assert.AreEqual(logged, NetworkingUtils.MaskKey(key));
        }

        [Test]
        public void Trackers_AreLoggedWithoutTheirQuery ()
        {
            TestManager.CreateBareMonetizrInstance();

            // Port 1 refuses the connection: nothing leaves the machine.
            TrackingUtils.FireTrackers(new[] { "https://127.0.0.1:1/track?ifa=ad-id-secret" });

            StringAssert.Contains("https://127.0.0.1:1/track", AllLogs);
            StringAssert.DoesNotContain("ad-id-secret", AllLogs);
        }

        // The state is what a tester's screenshot needs: all zeros means the player did not allow tracking (ATT on iOS).
        [TestCase("6f1c2d3e-4a5b-4c6d-8e7f-0123456789ab", "set")]
        [TestCase("00000000-0000-0000-0000-000000000000", "all zeros")]
        [TestCase("", "empty")]
        [TestCase(null, "empty")]
        public void AdvertisingId_IsLoggedAsItsStateOnly (string advertisingId, string state)
        {
            MonetizrManager.SetAdvertisingIds(advertisingId, true);

            StringAssert.Contains($"Advertising ID: {state}", AllLogs);
            StringAssert.Contains("limit ad tracking: True", AllLogs);
            if (state == "set") StringAssert.DoesNotContain(advertisingId, AllLogs);
        }
    }
}
