using Monetizr.SDK;
using Monetizr.SDK.Core;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// Games call EngagedUserAction from a button (revive, extra coins) and show a regular ad when it reports Skipped.
    /// It must always report Skipped when the SDK cannot show anything, and never throw.
    /// </summary>
    public class EngagedUserActionTests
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
        public void WithoutTheSdk_ReportsSkipped ()
        {
            OnCompleteStatus? status = null;

            MonetizrManager.EngagedUserAction(s => status = s);

            Assert.AreEqual(OnCompleteStatus.Skipped, status);
        }

        [Test]
        public void WithoutTheSdkAndWithoutCallback_DoesNotThrow ()
        {
            Assert.DoesNotThrow(() => MonetizrManager.EngagedUserAction(null));
        }

        [Test]
        public void WithoutAnActiveCampaign_ReportsSkipped ()
        {
            TestManager.CreateBareMonetizrInstance();
            OnCompleteStatus? status = null;

            MonetizrManager.EngagedUserAction(s => status = s);

            Assert.AreEqual(OnCompleteStatus.Skipped, status);
        }

        [Test]
        public void WithoutAnActiveCampaignAndWithoutCallback_DoesNotThrow ()
        {
            TestManager.CreateBareMonetizrInstance();

            Assert.DoesNotThrow(() => MonetizrManager.EngagedUserAction(null));
        }
    }
}
