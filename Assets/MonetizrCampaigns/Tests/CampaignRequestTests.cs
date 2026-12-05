using System.Collections;
using System.Threading.Tasks;
using Monetizr.SDK.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monetizr.Tests
{
    /// <summary>
    /// The campaign request at startup. Without network (or with the API down) it must still finish: report "no campaigns"
    /// and call the game's onRequestComplete, instead of throwing out of an async void method. After a network failure it
    /// tries again a few times within seconds, before leaving it to the periodic request.
    /// The API address is a closed local port, so nothing leaves the machine.
    /// </summary>
    public class CampaignRequestTests
    {
        private const string UnreachableApi = "https://127.0.0.1:1";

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
        public IEnumerator RequestCampaigns_WhenTheApiIsUnreachable_CompletesWithoutCampaigns ()
        {
            MonetizrInstance instance = TestManager.CreateBareMonetizrInstance();
            TestManager.AddConnectionsClient(instance, baseApiUrl: UnreachableApi);
            int completeCalls = 0;

            Task request = instance.RequestCampaignsAsync(() => completeCalls++);

            float deadline = Time.realtimeSinceStartup + 10f;
            while (!request.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;

            Assert.IsTrue(request.IsCompleted, "The request did not finish within 10 seconds.");
            Assert.IsFalse(request.IsFaulted, $"The request threw: {request.Exception?.GetBaseException()}");
            Assert.AreEqual(1, completeCalls, "onRequestComplete should be called once.");
            Assert.IsFalse(instance.IsSDKActiveAndHasCampaigns());
        }

        [UnityTest]
        public IEnumerator RequestCampaigns_ReplacedByANewerRequest_IsDiscarded ()
        {
            // An API key change starts a new request while the old one may still be running.
            MonetizrInstance instance = TestManager.CreateBareMonetizrInstance();
            TestManager.AddConnectionsClient(instance, baseApiUrl: UnreachableApi);
            int olderCalls = 0, newerCalls = 0;

            Task older = instance.RequestCampaignsAsync(() => olderCalls++);
            Task newer = instance.RequestCampaignsAsync(() => newerCalls++);

            float deadline = Time.realtimeSinceStartup + 10f;
            while (!(older.IsCompleted && newer.IsCompleted) && Time.realtimeSinceStartup < deadline) yield return null;

            Assert.IsTrue(older.IsCompleted && newer.IsCompleted, "The requests did not finish within 10 seconds.");
            Assert.IsFalse(older.IsFaulted || newer.IsFaulted);
            Assert.AreEqual(0, olderCalls, "The replaced request should not report.");
            Assert.AreEqual(1, newerCalls);
        }

        [UnityTest]
        public IEnumerator RequestCampaigns_AfterANetworkFailure_TriesAgainSoonThenLeavesItToThePeriodicRequest ()
        {
            // A device whose network is still coming up at launch used to wait 5 minutes (requestCampaignTime) for campaigns.
            MonetizrInstance instance = TestManager.CreateBareMonetizrInstance();
            TestManager.AddConnectionsClient(instance, baseApiUrl: UnreachableApi);
            instance.networkRetryDelays = new[] { 0.2f, 0.2f };
            int completeCalls = 0;

            instance.RequestCampaignsAsync(() => completeCalls++);

            // The first failure reports at once, then each quick retry reports again.
            float deadline = Time.realtimeSinceStartup + 10f;
            while (completeCalls < 3 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(3, completeCalls, "Expected the first request and 2 quick retries.");

            float settle = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < settle) yield return null;
            Assert.AreEqual(3, completeCalls, "No quick retry after the last delay.");
        }

        [UnityTest]
        public IEnumerator RequestCampaigns_ANewerRequestDropsThePendingRetry ()
        {
            // An API key change while a retry is waiting: the retry of the old request must not run on top of the new one.
            MonetizrInstance instance = TestManager.CreateBareMonetizrInstance();
            TestManager.AddConnectionsClient(instance, baseApiUrl: UnreachableApi);
            instance.networkRetryDelays = new[] { 0.5f };
            int olderCalls = 0, newerCalls = 0;

            Task older = instance.RequestCampaignsAsync(() => olderCalls++);
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!older.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(1, olderCalls);

            Task newer = instance.RequestCampaignsAsync(() => newerCalls++);
            while (!newer.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;

            float settle = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < settle) yield return null;
            Assert.AreEqual(1, olderCalls, "The retry of the replaced request should have been dropped.");
            Assert.AreEqual(1, newerCalls, "The newer request has no retry left (one delay, already used).");
        }
    }
}
