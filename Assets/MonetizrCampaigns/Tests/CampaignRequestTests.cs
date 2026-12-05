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
    /// and call the game's onRequestComplete, instead of throwing out of an async void method.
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
    }
}
