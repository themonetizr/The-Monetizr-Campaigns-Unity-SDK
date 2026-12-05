using System.Linq;
using Monetizr.SDK;
using Monetizr.SDK.Analytics;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Networking;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// The URL of a fallback endpoint campaign: the server's base URL (often with its own query and [MACRO]s),
    /// plus the endpoint_params and the parameters the SDK always adds.
    /// </summary>
    public class EndpointURLTests
    {
        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            TestManager.AddConnectionsClient(TestManager.CreateBareMonetizrInstance());
        }

        [TearDown]
        public void TearDown ()
        {
            TestManager.End();
        }

        [Test]
        public void BaseUrlWithQuery_GetsTheParametersAfterAnAmpersand ()
        {
            string url = NetworkingUtils.BuildEndpointURL(TestUtils.CreateCampaignWithSettings("c1"), "https://ssp.example.com/vast?client=abc&plcmt=1");

            StringAssert.StartsWith("https://ssp.example.com/vast?client=abc&plcmt=1&", url);
            Assert.AreEqual(1, url.Count(c => c == '?'), url);
        }

        [Test]
        public void BaseUrlWithoutQuery_StartsTheQuery ()
        {
            string url = NetworkingUtils.BuildEndpointURL(TestUtils.CreateCampaignWithSettings("c1"), "https://ssp.example.com/vast");

            StringAssert.StartsWith("https://ssp.example.com/vast?", url);
            Assert.AreEqual(1, url.Count(c => c == '?'), url);
        }

        [TestCase("Land%20Slice%20%28Test%29")]
        [TestCase("Land Slice (Test)")]
        public void EndpointParamValue_IsEncodedExactlyOnce (string serverValue)
        {
            ServerCampaign campaign = TestUtils.CreateCampaignWithSettings("c1", ("endpoint_params", "{\"app.name\":\"" + serverValue + "\"}"));

            string url = NetworkingUtils.BuildEndpointURL(campaign, "https://ssp.example.com/vast");

            StringAssert.Contains("app.name=Land%20Slice%20%28Test%29", url);
            StringAssert.DoesNotContain("%25", url);
        }

        [Test]
        public void BracketMacrosInTheBaseUrl_AreReplaced ()
        {
            MonetizrMobileAnalytics.advertisingID = "ad-id-1";
            MonetizrMobileAnalytics.limitAdvertising = true;
            MonetizrManager.SetUserConsentParameters(true, false, false, true, "consent-string");

            string url = NetworkingUtils.BuildEndpointURL(TestUtils.CreateCampaignWithSettings("c1"),
                "https://ssp.example.com/vast?ifa=[IFA]&lmt=[LMT]&coppa=[COPPA]&consent=[CONSENT]&isp=[ISP]");

            StringAssert.StartsWith("https://ssp.example.com/vast?ifa=ad-id-1&lmt=1&coppa=1&consent=consent-string&isp=&", url);
        }

        [Test]
        public void UnknownBracketMacro_UsesTheServerValueWhenThereIsOne ()
        {
            ServerCampaign campaign = TestUtils.CreateCampaignWithSettings("c1", ("app.ISP", "Some ISP"));

            string url = NetworkingUtils.BuildEndpointURL(campaign, "https://ssp.example.com/vast?isp=[ISP]");

            StringAssert.StartsWith("https://ssp.example.com/vast?isp=Some%20ISP&", url);
        }
    }
}
