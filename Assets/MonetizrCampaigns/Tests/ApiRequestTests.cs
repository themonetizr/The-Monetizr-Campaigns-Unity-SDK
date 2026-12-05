using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Monetizr.SDK.Core;
using Monetizr.SDK.Networking;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TestTools;

namespace Monetizr.Tests
{
    /// <summary>
    /// Requests to the Monetizr API and to the fallback ad endpoints go through UnityWebRequest, the platform's own
    /// network stack (NSURLSession on iOS). The managed HttpClient used before did its own DNS on iOS and failed there with
    /// NameResolutionFailure on some devices. A failed request reports why (DNS, connection, TLS, timeout...), each request
    /// has its own timeout, and nothing changes process-wide settings.
    /// Nothing leaves the machine: a closed local port, or a local port that accepts the connection and never answers.
    /// </summary>
    public class ApiRequestTests
    {
        private const string RefusedUrl = "https://127.0.0.1:1/";

        private TcpListener silentServer;

        private string SilentUrl => $"https://127.0.0.1:{((IPEndPoint)silentServer.LocalEndpoint).Port}/";

        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            // Accepts connections (through the listen backlog) and never answers, so a request can only time out.
            silentServer = new TcpListener(IPAddress.Loopback, 0);
            silentServer.Start();
        }

        [TearDown]
        public void TearDown ()
        {
            silentServer.Stop();
            TestManager.End();
        }

        // RequestFailure is internal, so the cases pass its names (a public test method cannot take an internal type).
        [TestCase(UnityWebRequest.Result.Success, null, nameof(RequestFailure.None))]
        [TestCase(UnityWebRequest.Result.ProtocolError, "HTTP/1.1 500 Internal Server Error", nameof(RequestFailure.Http))]
        [TestCase(UnityWebRequest.Result.DataProcessingError, "Failed to decompress data", nameof(RequestFailure.Http))]
        [TestCase(UnityWebRequest.Result.ConnectionError, "Cannot resolve destination host", nameof(RequestFailure.Dns))]
        [TestCase(UnityWebRequest.Result.ConnectionError, "Cannot connect to destination host", nameof(RequestFailure.Connection))]
        [TestCase(UnityWebRequest.Result.ConnectionError, "Request timeout", nameof(RequestFailure.Timeout))]
        [TestCase(UnityWebRequest.Result.ConnectionError, "Unable to complete SSL connection", nameof(RequestFailure.Tls))]
        [TestCase(UnityWebRequest.Result.ConnectionError, "SSL CA certificate error", nameof(RequestFailure.Tls))]
        [TestCase(UnityWebRequest.Result.ConnectionError, "Request aborted", nameof(RequestFailure.Cancelled))]
        [TestCase(UnityWebRequest.Result.ConnectionError, null, nameof(RequestFailure.Connection))]
        public void ClassifyFailure_MapsUnityWebRequestResults (UnityWebRequest.Result result, string error, string expected)
        {
            Assert.AreEqual(Parse(expected), MonetizrHttpClient.ClassifyFailure(result, error));
        }

        [TestCase(nameof(RequestFailure.Dns), true)]
        [TestCase(nameof(RequestFailure.Connection), true)]
        [TestCase(nameof(RequestFailure.Tls), true)]
        [TestCase(nameof(RequestFailure.Timeout), true)]
        [TestCase(nameof(RequestFailure.None), false)]
        [TestCase(nameof(RequestFailure.Http), false)]
        [TestCase(nameof(RequestFailure.Cancelled), false)]
        [TestCase(nameof(RequestFailure.Blocked), false)]
        public void IsNetworkFailure_OnlyForFailuresANewAttemptCanFix (string failure, bool expected)
        {
            Assert.AreEqual(expected, ApiResponse.IsNetworkFailure(Parse(failure)));
        }

        private static RequestFailure Parse (string name)
        {
            return (RequestFailure)Enum.Parse(typeof(RequestFailure), name);
        }

        [UnityTest]
        public IEnumerator SendAsync_WhenTheConnectionIsRefused_ReportsAConnectionFailure ()
        {
            Task<ApiResponse> request = MonetizrHttpClient.SendAsync("GET", RefusedUrl, null, null, 10);
            yield return WaitFor(request, 10f);

            Assert.IsFalse(request.IsFaulted, $"The request threw: {request.Exception?.GetBaseException()}");
            Assert.AreEqual(RequestFailure.Connection, request.Result.failure);
            Assert.IsFalse(request.Result.IsSuccess);
            Assert.AreEqual("", request.Result.text);
        }

        [UnityTest]
        public IEnumerator SendAsync_WhenTheServerNeverAnswers_StopsAtItsOwnTimeout ()
        {
            float start = Time.realtimeSinceStartup;
            Task<ApiResponse> request = MonetizrHttpClient.SendAsync("GET", SilentUrl, null, null, 1);
            yield return WaitFor(request, 10f);

            Assert.AreEqual(RequestFailure.Timeout, request.Result.failure);
            Assert.Less(Time.realtimeSinceStartup - start, 5f, "The 1 s timeout was not applied.");
        }

        [UnityTest]
        public IEnumerator SendAsync_WithAPlainHttpUrl_ReportsAFailureInsteadOfThrowing ()
        {
            // Unity 6 refuses plain http by default ("Allow downloads over HTTP", like ATS on iOS): SendWebRequest throws.
            // Projects that allow http just get the refused connection.
            Task<ApiResponse> request = MonetizrHttpClient.SendAsync("GET", "http://127.0.0.1:1/", null, null, 10);
            yield return WaitFor(request, 10f);

            Assert.IsFalse(request.IsFaulted, $"The request threw: {request.Exception?.GetBaseException()}");
            CollectionAssert.Contains(new[] { RequestFailure.Blocked, RequestFailure.Connection }, request.Result.failure);
        }

        [UnityTest]
        public IEnumerator SendAsync_WhenTheTokenIsCancelled_IsCancelled ()
        {
            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                // CancelAfter fires on a thread-pool thread: the request must still be aborted safely.
                cts.CancelAfter(200);
                Task<ApiResponse> request = MonetizrHttpClient.SendAsync("GET", SilentUrl, null, null, 30, cts.Token);
                yield return WaitFor(request, 5f);

                Assert.IsTrue(request.IsCanceled, $"Expected a cancelled task, got {request.Status} {request.Exception?.GetBaseException()}");
            }
        }

        [UnityTest]
        public IEnumerator Close_AbortsTheApiRequestsInProgress ()
        {
            // An API key change or a restart closes the client: the old requests must not run until their 40 s timeout.
            MonetizrInstance instance = TestManager.CreateBareMonetizrInstance();
            MonetizrHttpClient client = TestManager.AddConnectionsClient(instance, baseApiUrl: SilentUrl.TrimEnd('/'));

            Task settings = client.GetGlobalSettings();
            yield return null;
            client.Close();
            yield return WaitFor(settings, 5f);

            ApiRequestException failure = settings.Exception?.GetBaseException() as ApiRequestException;
            Assert.IsNotNull(failure, $"Expected an ApiRequestException, got {settings.Status} {settings.Exception?.GetBaseException()}");
            Assert.AreEqual(RequestFailure.Cancelled, failure.failure);
        }

        [UnityTest]
        public IEnumerator GetList_WhenTheApiIsUnreachable_ThrowsANetworkFailureThatSaysWhy ()
        {
            MonetizrInstance instance = TestManager.CreateBareMonetizrInstance();
            MonetizrHttpClient client = TestManager.AddConnectionsClient(instance, baseApiUrl: "https://127.0.0.1:1");

            Task list = client.GetList();
            yield return WaitFor(list, 10f);

            ApiRequestException failure = list.Exception?.GetBaseException() as ApiRequestException;
            Assert.IsNotNull(failure, $"Expected an ApiRequestException, got {list.Status} {list.Exception?.GetBaseException()}");
            Assert.AreEqual(RequestFailure.Connection, failure.failure);
            StringAssert.Contains("https://127.0.0.1:1/api/campaigns", failure.Message);
            StringAssert.Contains("connection:", failure.Message);
        }

        [UnityTest]
        public IEnumerator DownloadVastXmlAsync_UsesItsOwnTimeout ()
        {
            float start = Time.realtimeSinceStartup;
            Task<string> vast = MonetizrHttpClient.DownloadVastXmlAsync(SilentUrl, 1000);
            yield return WaitFor(vast, 10f);

            Assert.IsNull(vast.Result);
            Assert.Less(Time.realtimeSinceStartup - start, 5f, "The 1 s VAST timeout was not applied.");
        }

        [Test]
        public void CreatingTheClient_LeavesTheProcessTlsSettingsAlone ()
        {
            // The SDK used to OR TLS 1.0 and 1.1 into ServicePointManager.SecurityProtocol, for the whole game.
            SecurityProtocolType before = ServicePointManager.SecurityProtocol;

            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                new MonetizrHttpClient("test-api-key");
                Assert.AreEqual(SecurityProtocolType.Tls12, ServicePointManager.SecurityProtocol);
            }
            finally
            {
                ServicePointManager.SecurityProtocol = before;
            }
        }

        [Test]
        public void RequestHeaders_CarryTheApiKeyAndNoNullValues ()
        {
            TestManager.AddConnectionsClient(TestManager.CreateBareMonetizrInstance());

            List<KeyValuePair<string, string>> headers = NetworkingUtils.GenerateRequestHeaders("test-api-key");

            Assert.AreEqual("Bearer test-api-key", Value(headers, "Authorization"));
            Assert.AreEqual("application/json", Value(headers, "Accept"));
            Assert.IsTrue(headers.All(h => h.Value != null), "UnityWebRequest refuses null header values.");
        }

        [Test]
        public void RequestHeaders_SendAnEmptyUserAgentEvenWhenTheWebViewOneIsKnown ()
        {
            // The API answers /api/campaigns at once without a User-Agent, but with any User-Agent at all (even "x") it
            // hangs ~30 s and answers 500 (seen 05/12/2026). UnityWebRequest sends its own User-Agent unless the request
            // sets one, and an empty value drops the header (libcurl, Editor and Android).
            TestManager.AddConnectionsClient(TestManager.CreateBareMonetizrInstance());

            List<KeyValuePair<string, string>> headers = NetworkingUtils.GenerateRequestHeaders("test-api-key");

            Assert.AreEqual("", Value(headers, "User-Agent"));
        }

        private static string Value (List<KeyValuePair<string, string>> headers, string name)
        {
            return headers.Single(h => h.Key == name).Value;
        }

        private static IEnumerator WaitFor (Task task, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted, $"The request did not finish within {seconds} seconds.");
        }
    }
}
