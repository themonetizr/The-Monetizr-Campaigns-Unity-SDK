using System.Collections.Generic;
using Monetizr.SDK;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Core;
using Monetizr.SDK.Missions;
using Monetizr.SDK.UI;
using NUnit.Framework;
using UnityEngine;

namespace Monetizr.Tests
{
    /// <summary>
    /// Mission chains and rewards when the SDK holds several campaigns. Every campaign numbers its missions from the
    /// server (1, 2...), so a lookup by mission id alone mixes campaigns. Seen on the Android emulator on 05/12/2026 with
    /// a key of 5 campaigns: one brand's video opened another brand's endcard, and an endcard already claimed paid again.
    /// </summary>
    public class MissionClaimTests
    {
        private const ulong Reward = 100;

        private MonetizrInstance instance;
        private MissionsManager manager;
        private ulong paid;

        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            instance = TestManager.CreateBareMonetizrInstance();
            manager = instance.missionsManager;
            paid = 0;
            MonetizrManager.gameRewards[RewardType.Coins] = new GameReward
            {
                title = "Coins",
                maximumAmount = 1000,
                _GetCurrencyFunc = () => paid,
                _AddCurrencyAction = amount => paid += amount,
            };
        }

        [TearDown]
        public void TearDown ()
        {
            TestManager.End();
        }

        [Test]
        public void AutoStart_PicksTheNextMissionOfTheSameCampaign ()
        {
            ServerCampaign kroger = Campaign("kroger"), visuFarma = Campaign("visufarma");
            AddMission(kroger, 1);
            AddMission(kroger, 2, autoStartAfter: 1);
            Mission visuFarmaVideo = AddMission(visuFarma, 1);
            Mission visuFarmaEndcard = AddMission(visuFarma, 2, autoStartAfter: 1);

            Assert.AreSame(visuFarmaEndcard, manager.FindAutoStartMission(visuFarmaVideo));
        }

        [Test]
        public void AutoStart_NothingWhenTheCampaignHasNoNextMission ()
        {
            ServerCampaign cox = Campaign("cox"), visuFarma = Campaign("visufarma");
            AddMission(cox, 1);
            AddMission(cox, 2, autoStartAfter: 1);
            Mission visuFarmaVideo = AddMission(visuFarma, 1);

            Assert.IsNull(manager.FindAutoStartMission(visuFarmaVideo));
        }

        [Test]
        public void AutoStart_SkipsAMissionAlreadyClaimed ()
        {
            ServerCampaign kroger = Campaign("kroger");
            Mission video = AddMission(kroger, 1);
            Mission endcard = AddMission(kroger, 2, autoStartAfter: 1);
            endcard.isClaimed = ClaimState.Claimed;

            Assert.IsNull(manager.FindAutoStartMission(video));
        }

        [Test]
        public void AutoStart_NeverTheMissionItself ()
        {
            Mission odd = AddMission(Campaign("kroger"), 1, autoStartAfter: 1);

            Assert.IsNull(manager.FindAutoStartMission(odd));
        }

        [Test]
        public void ActivateAfter_WaitsForTheMissionOfTheSameCampaign ()
        {
            ServerCampaign other = Campaign("other"), campaign = Campaign("campaign");
            AddMission(other, 1).isClaimed = ClaimState.Claimed;
            AddMission(campaign, 1);
            Mission second = AddMission(campaign, 2, activateAfter: new[] { 1 });

            manager.UpdateMissionsActivity(null);

            Assert.IsTrue(second.isDisabled, "Mission 1 of another campaign was claimed, not this campaign's.");
        }

        [Test]
        public void ActivateAfter_UnlocksWhenTheMissionOfTheSameCampaignIsClaimed ()
        {
            ServerCampaign other = Campaign("other"), campaign = Campaign("campaign");
            AddMission(other, 1);
            AddMission(campaign, 1).isClaimed = ClaimState.Claimed;
            Mission second = AddMission(campaign, 2, activateAfter: new[] { 1 });

            manager.UpdateMissionsActivity(null);

            Assert.IsFalse(second.isDisabled);
        }

        [Test]
        public void ActivateAfter_ItselfIsIgnored ()
        {
            // UpdateMissionsActivity warns "activate after itself" and drops the condition, but only spotted the id after
            // the first position of the list: a mission listing only itself stayed disabled forever.
            Mission mission = AddMission(Campaign("campaign"), 1, activateAfter: new[] { 1 });

            manager.UpdateMissionsActivity(null);

            Assert.IsFalse(mission.isDisabled);
        }

        [Test]
        public void ClaimingAMission_PaysOnceAndMarksItClaimed ()
        {
            Mission mission = AddMission(Campaign("kroger"), 1);

            instance.OnClaimRewardComplete(mission, false, null, null);

            Assert.AreEqual(Reward, paid);
            Assert.AreEqual(ClaimState.Claimed, mission.isClaimed);
        }

        [Test]
        public void AMissionAlreadyClaimed_IsNotPaidAgain ()
        {
            Mission mission = AddMission(Campaign("kroger"), 1);
            int completed = 0;

            instance.OnClaimRewardComplete(mission, false, null, null);
            instance.OnClaimRewardComplete(mission, false, _ => completed++, null);

            Assert.AreEqual(Reward, paid, "The second claim paid again.");
            Assert.AreEqual(1, completed, "The flow that started the mission must still go on.");
        }

        [Test]
        public void RewardCenter_ClosedBeforeTheMissionEnds_IgnoresTheUpdate ()
        {
            // A mission started from the Reward Center can end after the Reward Center is gone (an endcard that starts by
            // itself after the video): OnCongratsShowed still calls the Reward Center's update.
            GameObject panelObject = new GameObject("Reward Center (Test)");
            panelObject.AddComponent<Animator>();
            panelObject.AddComponent<CanvasGroup>();
            RewardCenterPanel panel = panelObject.AddComponent<RewardCenterPanel>();
            Object.DestroyImmediate(panelObject);
            bool closeAfterEveryMission = MonetizrManager.closeRewardCenterAfterEveryMission;

            try
            {
                MonetizrManager.closeRewardCenterAfterEveryMission = false;
                Assert.DoesNotThrow(panel.AddNewUIMissions);
            }
            finally
            {
                MonetizrManager.closeRewardCenterAfterEveryMission = closeAfterEveryMission;
            }
        }

        private static ServerCampaign Campaign (string id)
        {
            return TestUtils.CreateCampaignWithSettings(id);
        }

        private Mission AddMission (ServerCampaign campaign, int serverId, int autoStartAfter = -1, int[] activateAfter = null)
        {
            Mission mission = new Mission
            {
                campaign = campaign,
                campaignId = campaign.id,
                campaignServerSettings = campaign.serverSettings,
                serverId = serverId,
                autoStartAfter = autoStartAfter,
                activateAfter = new List<int>(activateAfter ?? new int[0]),
                isDisabled = activateAfter != null,
                isSponsored = true,
                isClaimed = ClaimState.NotClaimed,
                type = MissionType.VideoReward,
                rewardType = RewardType.Coins,
                reward = Reward,
                hasCongrats = false,
            };

            manager.missions.Add(mission);
            return mission;
        }
    }
}
