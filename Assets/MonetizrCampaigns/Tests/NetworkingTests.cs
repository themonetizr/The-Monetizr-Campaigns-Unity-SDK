using Monetizr.SDK.Networking;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// Networking helpers that need no server. The tests never call the Monetizr API: that needs a real API key,
    /// and the SDK repository is public.
    /// </summary>
    public class NetworkingTests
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

        [TestCase("https://example.com/landing", true)]
        [TestCase("http://brand.com", true)]
        [TestCase("https://cdn.monetizr.com/video.html", false)]
        [TestCase("https://mntzr.io/x", false)]
        [TestCase("file:///storage/index.html", false)]
        [TestCase("about:blank", false)]
        [TestCase("data:text/html,hi", false)]
        [TestCase("uniwebview://close", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void IsExternalURL_TreatsLocalAndMonetizrPagesAsInternal (string url, bool expected)
        {
            Assert.AreEqual(expected, NetworkingUtils.IsExternalURL(url));
        }

        [Test]
        public void GetInternetConnectionType_ReturnsAKnownHeaderValue ()
        {
            CollectionAssert.Contains(new[] { "no_connection", "mobile", "lan", "unknown" }, NetworkingUtils.GetInternetConnectionType());
        }

        [Test]
        public void BuildEndpointURL_WithoutBaseUrl_ReturnsNull ()
        {
            Assert.IsNull(NetworkingUtils.BuildEndpointURL(TestUtils.CreateCampaignWithSettings("c1")));
        }
    }
}
