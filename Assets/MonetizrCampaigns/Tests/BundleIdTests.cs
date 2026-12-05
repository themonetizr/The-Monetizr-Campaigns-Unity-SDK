using System.Linq;
using System.Net.Http;
using Monetizr.SDK;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Core;
using Monetizr.SDK.Networking;
using Monetizr.SDK.VAST;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// The bundle ID the SDK reports: the one loaded with the API key (settings asset or Debug_MonetizrBundleID),
    /// unless the game set the optional MonetizrManager.bundleId override.
    /// </summary>
    public class BundleIdTests
    {
        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            TestManager.AddConnectionsClient(TestManager.CreateBareMonetizrInstance());
            MonetizrSettings.bundleID = "com.test.loaded";
            MonetizrManager.bundleId = null;
        }

        [TearDown]
        public void TearDown ()
        {
            TestManager.End();
        }

        [Test]
        public void RequestHeader_UsesTheLoadedBundleID ()
        {
            HttpRequestMessage request = NetworkingUtils.GenerateHttpRequestMessage("", "https://example.com/");

            Assert.AreEqual("com.test.loaded", request.Headers.GetValues("app-bundle-id").Single());
        }

        [Test]
        public void RequestHeader_PrefersTheGameOverride ()
        {
            MonetizrManager.bundleId = "com.test.override";

            HttpRequestMessage request = NetworkingUtils.GenerateHttpRequestMessage("", "https://example.com/");

            Assert.AreEqual("com.test.override", request.Headers.GetValues("app-bundle-id").Single());
        }

        [Test]
        public void VastAppBundleMacro_UsesTheLoadedBundleID ()
        {
            ServerCampaign campaign = TestUtils.CreateCampaignWithSettings("c1");
            VastTagsReplacer replacer = new VastTagsReplacer(campaign, campaign.assets[0], "test-agent");

            Assert.AreEqual("https://vast.example.com/ad?bundle=com.test.loaded", replacer.Replace("https://vast.example.com/ad?bundle=[APPBUNDLE]"));
        }
    }
}
