using Monetizr.SDK.Analytics;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Core;
using Monetizr.SDK.Debug;
using Monetizr.SDK.Missions;
using Monetizr.SDK.Rewards;
using Monetizr.SDK.Utils;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using EventType = Monetizr.SDK.Core.EventType;

namespace Monetizr.SDK.UI
{
    internal class RewardCenterPanel : PanelController
    {
        public Transform contentRoot;
        public RectTransform contentRect;
        public MonetizrRewardedItem itemUI;
        public Text headerText;
        public Text moneyText;
        public Image background;
        public Image mainBanner;
        public Image mainLogo;
        public GameObject banner;
        public RectTransform scrollViewRect;
        public ScrollRect scrollViewElement;
        public GameObject termsAndCondPrefab;

        private List<MonetizrRewardedItem> missionItems = new List<MonetizrRewardedItem>();
        private int amountOfItems = 0;
        private bool scrollListHasBanner;
        private float bannerHeight = 1150;
        private bool showNotClaimedDisabled = false;
        private List<Mission> missionsForRewardCenter;
        private ServerCampaign currentCampaign;
        private GameObject bannerObject;
        private RectTransform bannerObjectRect;

        public GameObject bannerLayoutElement;

        private new void Awake()
        {
            base.Awake();

        }

        internal override AdPlacement? GetAdPlacement()
        {
            return AdPlacement.RewardsCenterScreen;
        }

        internal void UpdateUI()
        {
            MonetizrLogger.Print("UpdateUI");

            CleanListView();

            if (MonetizrInstance.Instance.HasActiveCampaign())
            {
                AddSponsoredChallenges();
            }
        }

        internal override void PreparePanel(PanelId id, Action<bool> onComplete, Mission m)
        {
            currentMission = m;
            currentCampaign = MonetizrInstance.Instance.GetActiveCampaign();

            string uiItemPrefab = "MonetizrRewardedItem2";

            itemUI = (Resources.Load(uiItemPrefab) as GameObject).GetComponent<MonetizrRewardedItem>();

            MonetizrInstance.Instance.HideTeaser();

            this._onComplete = onComplete;

            UpdateUI();
        }

        private void AddSponsoredChallenges()
        {
            var campaign = MonetizrInstance.Instance.GetActiveCampaign();

            if (campaign == null)
            {
                MonetizrLogger.PrintWarning("No active campaigns for RC!");
                return;
            }

            if (!MobileUtils.IsInLandscapeMode())
            {
                var r = campaign.serverSettings.GetRectParam("RewardCenter.transform", new List<float> { 30, 0, 0, 0 });
                scrollViewRect.offsetMin = new Vector2(r[0], r[3]);
                scrollViewRect.offsetMax = new Vector2(-r[2], r[1]);
            }

            showNotClaimedDisabled = campaign.serverSettings.GetBoolParam("RewardCenter.show_disabled_missions", true);
            var activeCampaign = MonetizrInstance.Instance.GetActiveCampaign();
            missionsForRewardCenter = MonetizrInstance.Instance.missionsManager.GetMissionsForRewardCenter(activeCampaign, true);

            if (missionsForRewardCenter.Count == 0)
            {
                MonetizrLogger.PrintWarning("No sponsored challenges for RC!");
                return;
            }

            var camp = missionsForRewardCenter[0].campaign;
            amountOfItems = 0;
            var hasBanner = camp.HasAsset(AssetsType.BrandBannerSprite);

            if (MobileUtils.IsInLandscapeMode())
            {
                if (hasBanner)
                {
                    mainBanner.sprite = camp.GetAsset<Sprite>(AssetsType.BrandBannerSprite);

                    bool hasLogo = camp.HasAsset(AssetsType.BrandRewardLogoSprite);

                    if (hasLogo)
                    {
                        mainLogo.sprite = camp.GetAsset<Sprite>(AssetsType.BrandRewardLogoSprite);
                    }
                }
                else
                {
                    bannerLayoutElement.SetActive(false);
                }
            }

            scrollListHasBanner = MobileUtils.IsInLandscapeMode() ? false : hasBanner;

            if (scrollListHasBanner)
            {
                bannerObject = GameObject.Instantiate<GameObject>(banner, contentRoot);

                bannerObjectRect = bannerObject.GetComponent<RectTransform>();

                var images = bannerObject.GetComponentsInChildren<Image>();

                images[0].sprite = camp.GetAsset<Sprite>(AssetsType.BrandBannerSprite);

                bool hasLogo = camp.HasAsset(AssetsType.BrandRewardLogoSprite);

                images[1].gameObject.SetActive(hasLogo);

                if (hasLogo)
                    images[1].sprite = camp.GetAsset<Sprite>(AssetsType.BrandRewardLogoSprite);

                bannerHeight = 1250;
            }

            foreach (var m in missionsForRewardCenter)
            {
                var ch = m.campaignId;

                m.showHidden = m.isDisabled;

                if (ch == missionsForRewardCenter[0].campaignId)
                {
                    var bgSprite = m.campaign.GetAsset<Sprite>(AssetsType.TiledBackgroundSprite);

                    if (bgSprite != default(Sprite))
                        background.sprite = bgSprite;
                }

                m.rewardCenterItem = null;

                if (m.state == MissionUIState.Hidden)
                    continue;

                AddSponsoredChallenge(m, amountOfItems);
                amountOfItems++;
            }

            UpdateStatusBar();
        }

        private void UpdateStatusBar()
        {
            var camp = MonetizrInstance.Instance.GetActiveCampaign();

            if (camp == null) return;

            var statusText = camp.serverSettings.GetParam("RewardCenter.missions_num_text", "%claimed_missions%/%total_missions%");
            int claimed = 0;
            var missions = MonetizrInstance.Instance.missionsManager.GetAllMissions(camp);

            double totalRewardsValue = 0;
            double claimedRewardsValue = 0;
            double possibleRewardsValue = 0;

            foreach (var m in missions)
            {
                totalRewardsValue += m.reward;
                if (m.isClaimed == ClaimState.Claimed)
                {
                    claimed++;
                    claimedRewardsValue += m.reward;
                }
                else
                {
                    possibleRewardsValue += m.reward;
                }
            }

            statusText = new StringBuilder(statusText)
                .Replace("%claimed_missions%", claimed.ToString())
                .Replace("%total_missions%", missions.Count.ToString())
                .ToString();

            var money = camp.serverSettings.GetParam("RewardCenter.money_num_text", "%claimed_reward_value%/%possible_reward_value%");
            var playerMoney = MonetizrManager.gameRewards[RewardType.Coins].GetCurrencyFunc();

            //MonetizrLogger.Print("\n| PlayerMoney: " + playerMoney + " \n| TotalRewards: " + totalRewardsValue + " \n| ClaimedRewards: " + claimedRewardsValue + " \n| PossibleRewards: " + possibleRewardsValue);

            money = new StringBuilder(money)
                .Replace("%total_money%", $"{MonetizrUtils.ScoresToString(playerMoney)}")
                .Replace("%total_rewards_value%", $"{MonetizrUtils.ScoresToString(totalRewardsValue)}")
                .Replace("%claimed_reward_value%", $"{MonetizrUtils.ScoresToString(claimedRewardsValue)}")
                .Replace("%possible_reward_value%", $"{MonetizrUtils.ScoresToString(possibleRewardsValue)}")
                .ToString();

            money = MonetizrUtils.ScoresToString(claimedRewardsValue) + "/" + MonetizrUtils.ScoresToString(totalRewardsValue);

            //MonetizrLogger.Print(money);

            headerText.text = statusText;
            moneyText.text = money;
        }

        // The brand name comes from the campaign's "text" asset, which many campaigns don't have (none of DEV 05's on
        // 05/12/2026): leave the brand out instead of showing "Watch video by  and earn".
        internal static string BrandPart (string preposition, string brandName)
        {
            return string.IsNullOrEmpty(brandName) ? "" : $" {preposition} {brandName}";
        }

        internal static string BrandTitle (string brandName, string missionKind)
        {
            return string.IsNullOrEmpty(brandName) ? char.ToUpperInvariant(missionKind[0]) + missionKind.Substring(1) : $"{brandName} {missionKind}";
        }

        private void AddRewardedVideoChallenge(MonetizrRewardedItem item, Mission m, int missionId)
        {
            string campaignId = m.campaignId;

            string brandName = m.campaign.GetAsset<string>(AssetsType.BrandTitleString);
            string rewardTitle = MonetizrManager.gameRewards[m.rewardType].title;

            if (m.rewardType == RewardType.Coins && m.campaign.HasAsset(AssetsType.CustomCoinString))
            {
                rewardTitle = m.campaign.GetAsset<string>(AssetsType.CustomCoinString);
            }

            m.missionTitle = BrandTitle(brandName, "video");
            m.missionDescription = $"Watch video{BrandPart("by", brandName)} and earn {MonetizrUtils.ScoresToString(m.reward)} {rewardTitle}";
            m.progress = 1;
            m.brandName = brandName;
            m.claimButtonText = "Watch video";
            m.onClaimButtonPress = MonetizrInstance.Instance.missionsManager.ClaimAction(m, null, AddNewUIMissions);
        }

        private void AddMultiplyCoinsChallenge(MonetizrRewardedItem item, Mission m, int missionId)
        {
            string campaignId = m.campaignId;
            string brandName = m.campaign.GetAsset<string>(AssetsType.BrandTitleString);
            string rewardTitle = MonetizrManager.gameRewards[m.rewardType].title;

            if (m.rewardType == RewardType.Coins && m.campaign.HasAsset(AssetsType.CustomCoinString))
            {
                rewardTitle = m.campaign.GetAsset<string>(AssetsType.CustomCoinString);
            }

            Func<ulong> getCurrencyFunc = MonetizrManager.gameRewards[m.rewardType].GetCurrencyFunc;

            m.missionTitle = BrandTitle(brandName, "multiply");
            m.missionDescription = $"Earn {MonetizrUtils.ScoresToString(m.reward)} {rewardTitle} and double it{BrandPart("with", brandName)}";
            m.progress = ((float)(getCurrencyFunc() - m.startMoney)) / (float)m.reward;
            m.brandName = brandName;
            m.claimButtonText = "Claim reward";
            m.onClaimButtonPress = MonetizrInstance.Instance.missionsManager.ClaimAction(m, null, AddNewUIMissions);

            item.currectProgress = getCurrencyFunc() - m.startMoney;
            item.maxProgress = m.reward;
        }

        private void AddSurveyChallenge(MonetizrRewardedItem item, Mission m, int missionId)
        {
            string campaignId = m.campaignId;

            string brandName = m.campaign.GetAsset<string>(AssetsType.BrandTitleString);

            string rewardTitle = MonetizrManager.gameRewards[m.rewardType].title;


            if (m.rewardType == RewardType.Coins && m.campaign.HasAsset(AssetsType.CustomCoinString))
            {
                rewardTitle = m.campaign.GetAsset<string>(AssetsType.CustomCoinString);
            }

            Func<ulong> getCurrencyFunc = MonetizrManager.gameRewards[m.rewardType].GetCurrencyFunc;

            m.missionTitle = BrandTitle(brandName, "survey");
            m.missionDescription = $"Complete survey and earn {MonetizrUtils.ScoresToString(m.reward)} {rewardTitle}{BrandPart("with", brandName)}";
            m.progress = 1.0f;
            m.brandName = brandName;
            m.claimButtonText = "Start survey";
            m.onClaimButtonPress = MonetizrInstance.Instance.missionsManager.ClaimAction(m, null, AddNewUIMissions);
        }

        private void AddVideoGiveawayChallenge(MonetizrRewardedItem item, Mission m, int missionId)
        {
            string campaignId = m.campaignId;

            string brandName = m.campaign.GetAsset<string>(AssetsType.BrandTitleString);

            string rewardTitle = MonetizrManager.gameRewards[m.rewardType].title;


            if (m.rewardType == RewardType.Coins && m.campaign.HasAsset(AssetsType.CustomCoinString))
            {
                rewardTitle = m.campaign.GetAsset<string>(AssetsType.CustomCoinString);
            }

            Func<ulong> getCurrencyFunc = MonetizrManager.gameRewards[m.rewardType].GetCurrencyFunc;

            m.missionTitle = BrandTitle(brandName, "giveaway");

            bool needToPlayVideo = !(m.campaignServerSettings.GetParam("email_giveaway_mission_without_video") == "true");

#if UNITY_EDITOR_WIN
            needToPlayVideo = false;
#endif

            if (needToPlayVideo)
                m.missionDescription = $"Watch video and get $3 OFF Coupon{BrandPart("from", brandName)}";
            else
                m.missionDescription = $"Get {MonetizrUtils.ScoresToString(m.reward)} {rewardTitle}{BrandPart("from", brandName)}";

            m.progress = 1;
            m.brandName = brandName;
            m.claimButtonText = needToPlayVideo ? "Watch video!" : "Claim reward!";
            m.onClaimButtonPress = MonetizrInstance.Instance.missionsManager.ClaimAction(m, null, AddNewUIMissions);

            item.showGift = true;
            item.currectProgress = getCurrencyFunc() - m.startMoney;
            item.maxProgress = m.reward;
            item.giftIcon.sprite = MissionsManager.GetMissionRewardImage(m);
        }

        private void AddMission(MonetizrRewardedItem item, Mission m, int missionId)
        {
            string campaignId = m.campaignId;

            string brandName = m.campaign.GetAsset<string>(AssetsType.BrandTitleString);

            string rewardTitle = MonetizrManager.gameRewards[m.rewardType].title;


            if (m.rewardType == RewardType.Coins && m.campaign.HasAsset(AssetsType.CustomCoinString))
            {
                rewardTitle = m.campaign.GetAsset<string>(AssetsType.CustomCoinString);
            }

            Func<ulong> getCurrencyFunc = MonetizrManager.gameRewards[m.rewardType].GetCurrencyFunc;

            m.missionTitle = BrandTitle(brandName, "challenge");
            m.missionDescription = $"Complete challenge and get {MonetizrUtils.ScoresToString(m.reward)} {rewardTitle}{BrandPart("from", brandName)}";
            m.progress = 1;
            m.brandName = brandName;
            m.claimButtonText = "Play!";
            m.onClaimButtonPress = MonetizrInstance.Instance.missionsManager.ClaimAction(m, null, AddNewUIMissions);
        }

        private void AddSponsoredChallenge(Mission m, int missionId)
        {
            var go = GameObject.Instantiate<GameObject>(itemUI.gameObject, contentRoot);
            go.name = $"MonetizrRewardedItem{missionId}";

            var item = go.GetComponent<MonetizrRewardedItem>();

            m.rewardCenterItem = item;

            missionItems.Add(item);

            switch (m.type)
            {
                case MissionType.VideoReward: AddRewardedVideoChallenge(item, m, missionId); break;
                case MissionType.MutiplyReward: AddMultiplyCoinsChallenge(item, m, missionId); break;
                case MissionType.SurveyReward: AddSurveyChallenge(item, m, missionId); break;
                case MissionType.VideoWithEmailGiveaway: AddVideoGiveawayChallenge(item, m, missionId); break;
                case MissionType.MinigameReward:
                case MissionType.MemoryMinigameReward:
                case MissionType.ActionReward:
                case MissionType.CodeReward: AddMission(item, m, missionId); break;
            }

            MonetizrLogger.Print(m.missionTitle);
            item.UpdateWithDescription(this, m, missionId);
            item.gameObject.SetActive(m.state != MissionUIState.Hidden);
        }

        private void CleanListView()
        {
            foreach (var c in contentRoot.GetComponentsInChildren<Transform>())
            {
                if (c != contentRoot)
                    Destroy(c.gameObject);
            }
        }

        public void OnButtonPress()
        {
            isSkipped = true;
            SetActive(false);
        }

        public void OnDebugMenuPress()
        {
            MonetizrInstance.Instance.ShowDebug();
        }

        internal void ButtonPressed(ButtonController buttonController, Mission missionDescription)
        {
            if (!missionDescription.isSponsored) MonetizrInstance.Instance.CleanUserDefinedMissions();
            MonetizrMobileAnalytics.TrackEvent(currentMission, this, EventType.ButtonPressOk);
            missionDescription.onClaimButtonPress.Invoke();
            if (!missionDescription.isSponsored) UpdateUI();
        }

        public void OnClaimRewardComplete(Mission mission, bool isSkipped, Action updateUIDelegate)
        {
            MonetizrInstance.Instance.OnClaimRewardComplete(mission, isSkipped, null, updateUIDelegate);
        }

        public void AddNewUIMissions()
        {
            // A mission started here can end after this Reward Center is gone (an endcard that starts by itself after the
            // video), and its update still lands here.
            if (this == null) return;

            if (MonetizrManager.closeRewardCenterAfterEveryMission)
            {
                OnButtonPress();
                return;
            }

            var activeCampaign = MonetizrInstance.Instance.GetActiveCampaign();
            var ml = MonetizrInstance.Instance.missionsManager.GetMissionsForRewardCenter(activeCampaign, true);

            foreach (var m in ml)
            {
                if (m.state == MissionUIState.ToBeShown && m.isClaimed != ClaimState.Claimed)
                {
                    m.state = MissionUIState.Visible;
                    m.isDisabled = false;
                    m.showHidden = m.isDisabled;

                    if (m.rewardCenterItem == null)
                    {
                        AddSponsoredChallenge(m, amountOfItems);
                        amountOfItems++;
                    }
                    else
                    {
                        m.rewardCenterItem.hideOverlay.SetActive(false);
                    }
                }
            }

            if (ml.Count == 0) OnButtonPress();
            UpdateStatusBar();
        }

        public void OnVideoPlayPress(Mission m, Action<bool> onComplete)
        {
            MonetizrInstance.Instance.missionsManager.OnVideoPlayPress(m, onComplete);
        }

        internal override void FinalizePanel(PanelId id)
        {
            if (MonetizrInstance.Instance.canTeaserBeVisible) MonetizrInstance.Instance.ShowTeaser(null);
        }

        void UpdateList()
        {
            if (MobileUtils.IsInLandscapeMode())
                bannerHeight = 0;
            else if (!scrollListHasBanner)
                bannerHeight = 260;

            Vector2 pos = new Vector2(510, -bannerHeight);

            foreach (var it in missionItems)
            {
                if (it.mission == null)
                    continue;

                if (it.mission.state == MissionUIState.Hidden)
                    continue;

                if (it.mission.state == MissionUIState.ToBeHidden)
                {
                    if (it.gameObject.activeSelf)
                    {
                        it.gameObject.SetActive(false);
                        it.mission.isDisabled = true;
                        it.mission.state = MissionUIState.Hidden;
                    }

                    continue;
                }

                it.rect.anchoredPosition = pos;

                pos.y -= it.rect.sizeDelta.y;
            }

            contentRect.sizeDelta = -pos;
        }

        void Update()
        {
            UpdateList();
        }

    }

}