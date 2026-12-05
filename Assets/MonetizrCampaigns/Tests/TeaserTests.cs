using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Monetizr.SDK;
using Monetizr.SDK.Analytics;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Core;
using Monetizr.SDK.Missions;
using Monetizr.SDK.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using EventType = Monetizr.SDK.Core.EventType;

namespace Monetizr.Tests
{
    /// <summary>
    /// The teaser when a game asks for it more than once (seen in the code on 05/12/2026). Each impression is an analytics
    /// event and counts against the campaign's <c>amount_of_teasers</c>, so asking again must not repeat either, and must
    /// not leave the teaser hidden while the menu is open. Uses the real teaser prefab and its animations.
    /// </summary>
    public class TeaserTests
    {
        private const string TeaserPlacement = "TinyTeaser";
        private const float AnimationTimeout = 10f;

        private static readonly FieldInfo AnalyticsUrlField =
            typeof(MonetizrMobileAnalytics).GetField("currentEndpointURL", BindingFlags.Static | BindingFlags.NonPublic);

        private MonetizrInstance instance;
        private ServerCampaign campaign;
        private readonly List<EventType> teaserEvents = new List<EventType>();
        private string savedAnalyticsUrl;

        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            teaserEvents.Clear();

            // Every impression posts an analytics event: port 1 refuses the connection, so nothing leaves the machine.
            savedAnalyticsUrl = (string)AnalyticsUrlField.GetValue(null);
            AnalyticsUrlField.SetValue(null, "https://127.0.0.1:1/");

            instance = TestManager.CreateBareMonetizrInstance();
            TestManager.AddConnectionsClient(instance);
            instance.uiController = new UIController();
            instance.localSettings = new LocalSettingsManager();
            instance.canTeaserBeVisible = true;

            MonetizrManager.gameRewards[RewardType.Coins] = new GameReward
            {
                title = "Coins",
                icon = TestUtils.CreateMockSprite(),
                maximumAmount = 1000,
                _GetCurrencyFunc = () => 0,
                _AddCurrencyAction = amount => { },
            };

            campaign = TestUtils.CreateCampaignWithSettings("teaser-campaign",
                ("amount_of_teasers", "100"),
                ("amount_of_notifications", "100"),
                ("no_main_menu_notifications", "true"));
            campaign.SetAsset<Sprite>(AssetsType.BrandRewardLogoSprite, TestUtils.CreateMockSprite());

            instance.missionsManager.missions.Add(new Mission
            {
                campaign = campaign,
                campaignId = campaign.id,
                campaignServerSettings = campaign.serverSettings,
                serverId = 1,
                autoStartAfter = -1,
                activateAfter = new List<int>(),
                isSponsored = true,
                isClaimed = ClaimState.NotClaimed,
                isServerCampaignActive = true,
                activateTime = DateTime.MinValue,
                deactivateTime = DateTime.MaxValue,
                type = MissionType.VideoReward,
                rewardType = RewardType.Coins,
                reward = 100,
            });

            instance.localSettings.AddCampaign(campaign);
            SetPrivateField("campaigns", new List<ServerCampaign> { campaign });
            SetPrivateField("_isActive", true);
            // The campaign is active and its missions are current: OnMainMenuShow would otherwise reload them from PlayerPrefs.
            instance.SetActiveCampaign(campaign);
            SetPrivateField("_isMissionsIsOutdated", false);
            SetPrivateField("userEvent", (MonetizrManager.UserDefinedEvent)((campaignId, placement, eventType) =>
            {
                if (placement == TeaserPlacement) teaserEvents.Add(eventType);
            }));
        }

        [TearDown]
        public void TearDown ()
        {
            instance.uiController?.Destroy(true);
            AnalyticsUrlField.SetValue(null, savedAnalyticsUrl);
            TestManager.End();
        }

        [UnityTest]
        public IEnumerator ShowTeaser_WhileItIsOnScreen_IsNotCountedAgain ()
        {
            instance.ShowTeaser();
            yield return WaitForTheAnimation();
            Assert.IsTrue(Teaser.IsVisible());

            instance.ShowTeaser();

            Assert.AreEqual(1, TeasersShown, "The teaser was already on screen: amount_of_teasers must not go down.");
            Assert.AreEqual(1, Count(EventType.Impression));
        }

        [UnityTest]
        public IEnumerator ShowTeaser_DuringItsShowAnimation_TracksOneImpression ()
        {
            instance.ShowTeaser();
            instance.ShowTeaser();
            yield return WaitForTheAnimation();

            Assert.IsTrue(Teaser.IsVisible());
            Assert.AreEqual(1, Count(EventType.Impression));
            Assert.AreEqual(1, TeasersShown);
        }

        [UnityTest]
        public IEnumerator MainMenuShow_WithTheTeaserOnScreen_LeavesItOnScreen ()
        {
            instance.ShowTeaser();
            yield return WaitForTheAnimation();

            // Hides the teaser (hide animation), skips the start notification (no_main_menu_notifications), shows the teaser.
            instance.OnMainMenuShow(true);
            yield return WaitForTheAnimation();

            Assert.IsTrue(Teaser.IsVisible(), "The menu is open: the teaser must be on screen.");
            Assert.AreEqual(1, Count(EventType.Impression) - Count(EventType.ImpressionEnds), "Every impression but the open one has ended.");
        }

        [UnityTest]
        public IEnumerator ShowTeaser_AfterTheMenuClosed_ShowsItAgain ()
        {
            instance.ShowTeaser();
            yield return WaitForTheAnimation();
            instance.OnMainMenuHide();
            yield return WaitForTheAnimation();
            Assert.IsTrue(Teaser.IsHidden());

            instance.OnMainMenuShow(false);
            yield return WaitForTheAnimation();

            Assert.IsTrue(Teaser.IsVisible());
            Assert.AreEqual(2, Count(EventType.Impression));
            Assert.AreEqual(1, Count(EventType.ImpressionEnds));
            Assert.AreEqual(2, TeasersShown);
        }

        private PanelController Teaser
        {
            get
            {
                var panels = (Dictionary<PanelId, PanelController>)typeof(UIController)
                    .GetField("panels", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance.uiController);
                return panels[PanelId.TinyMenuTeaser];
            }
        }

        private int TeasersShown => instance.localSettings.GetSetting(campaign.id).amountTeasersShown;

        private int Count (EventType eventType) => teaserEvents.Count(e => e == eventType);

        /// <summary>Waits for the teaser's show or hide animation to end (the animation events set its state).</summary>
        private IEnumerator WaitForTheAnimation ()
        {
            float timeout = Time.realtimeSinceStartup + AnimationTimeout;
            yield return null;

            while (!Teaser.IsVisible() && !Teaser.IsHidden())
            {
                if (Time.realtimeSinceStartup > timeout) Assert.Fail("The teaser animation did not end.");
                yield return null;
            }
        }

        private void SetPrivateField (string name, object value)
        {
            typeof(MonetizrInstance).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
        }
    }
}
