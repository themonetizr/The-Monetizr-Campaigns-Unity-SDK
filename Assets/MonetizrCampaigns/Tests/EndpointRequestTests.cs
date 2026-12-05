using System.Collections;
using System.Net.Http;
using System.Threading.Tasks;
using Monetizr.SDK.Networking;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monetizr.Tests
{
    /// <summary>
    /// The fallback endpoint request must report a failure, not throw, when the endpoint cannot be reached
    /// (DNS error, refused connection, no network). The request goes to a closed local port, so nothing leaves the machine.
    /// </summary>
    public class EndpointRequestTests
    {
        private const string UnreachableUrl = "http://127.0.0.1:1/";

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

        [UnityTest]
        public IEnumerator DownloadUrlAsString_WhenTheEndpointIsUnreachable_ReportsFailure ()
        {
            Task<(bool isSuccess, string content)> download = MonetizrHttpClient.DownloadUrlAsString(new HttpRequestMessage(HttpMethod.Get, UnreachableUrl));

            float deadline = Time.realtimeSinceStartup + 10f;
            while (!download.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;

            Assert.IsTrue(download.IsCompleted, "The request did not finish within 10 seconds.");
            Assert.IsFalse(download.IsFaulted, $"The request threw instead of reporting a failure: {download.Exception?.GetBaseException()}");
            Assert.IsFalse(download.Result.isSuccess);
            Assert.AreEqual("", download.Result.content);
        }
    }
}
