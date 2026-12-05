using Monetizr.SDK.Analytics;
using Monetizr.SDK.Campaigns;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// Nielsen DAR tracking runs on every impression. Campaigns without a DAR tag must send nothing:
    /// requesting an empty URL fails on device with "Curl error 3: URL rejected".
    /// </summary>
    public class NielsenDarTests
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

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void CampaignWithoutDarTag_HasNoTrackingUrl (string darTag)
        {
            ServerCampaign campaign = TestUtils.CreateCampaign("c1");
            campaign.dar_tag = darTag;

            Assert.IsNull(NielsenDar.BuildTrackingUrl(campaign, AdPlacement.TinyTeaser));
        }

        [Test]
        public void NoCampaign_HasNoTrackingUrl ()
        {
            Assert.IsNull(NielsenDar.BuildTrackingUrl(null, AdPlacement.TinyTeaser));
        }
    }
}
