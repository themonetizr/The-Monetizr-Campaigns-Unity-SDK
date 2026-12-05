using Monetizr.SDK;
using Monetizr.SDK.Core;
using Monetizr.SDK.Utils;
using UnityEngine;
using UnityEngine.Serialization;
using EventType = Monetizr.SDK.Core.EventType;

#if UNITY_IOS
using UnityEngine.iOS;
using Unity.Advertisement.IosSupport; // iOS 14 Advertising Support package (com.unity.ads.ios-support)
#endif

namespace Monetizr.Sample
{
    /// <summary>
    /// A complete Monetizr integration. A game only talks to <see cref="MonetizrManager"/>, and every call below is safe
    /// before the SDK has finished loading, or when it could not start at all (for example, no API key yet).
    ///
    /// 1. Start: consent, advertising ID, rewards and teaser position, then Initialize.
    /// 2. Main menu: a <see cref="TeaserHelper"/> on the menu object shows the campaign teaser while the menu is open.
    /// 3. Buttons: wire the public On...Button methods to the game's UI.
    ///
    /// The API key and bundle ID come from Project Settings > Monetizr. Keep them out of code.
    /// </summary>
    public class SponsoredMissionsManager : MonoBehaviour
    {
        [Tooltip("Square, at least 128 px.")]
        public Sprite defaultRewardIcon;
        public Sprite gemsRewardIcon;

        [Tooltip("The game's main menu, with a TeaserHelper component on it.")]
        [FormerlySerializedAs("dummyUI")]
        public GameObject mainMenu;

        // Stand-ins for the game's own currencies.
        private ulong coins = 0;
        private ulong gems = 0;

        private void Start ()
        {
            // SDK logs start with "Monetizr SDK:".
            MonetizrManager.EnableLogger();

            // Privacy: pass what the game's consent flow collected, before Initialize.
            MonetizrManager.SetUserConsentParameters(coppa: false, gdpr: false, us_privacy: false, uoo: false, consent: "");

            GetAdvertisingId(out string advertisingId, out bool limitAdTracking);
            MonetizrManager.SetAdvertisingIds(advertisingId, limitAdTracking);

            // The currencies campaigns can reward. At least one is required. Mission rewards are a percentage of maxAmount.
            MonetizrManager.SetGameCoinAsset(RewardType.Reward1, defaultRewardIcon, "Coins", () => coins, (ulong amount) => coins += amount, 10000);
            MonetizrManager.SetGameCoinAsset(RewardType.Reward2, gemsRewardIcon, "Gems", () => gems, (ulong amount) => gems += amount, 100);

            // Where the teaser sits on the main menu (offset from the screen center).
            MonetizrManager.SetTeaserPosition(MobileUtils.IsInLandscapeMode() ? new Vector2(700, 300) : new Vector2(-230, -765));

            // soundSwitch: null pauses the AudioListener while a sponsored video plays. Pass your own to mute your mixer instead.
            MonetizrManager.Initialize(onRequestComplete: OnCampaignsLoaded, soundSwitch: null, onUIVisible: OnMonetizrUIVisible, userEvent: OnMonetizrEvent);

            // The menu does not have to wait for the SDK: the teaser appears once a campaign is ready.
            if (mainMenu != null) mainMenu.SetActive(true);
        }

        // Without a TeaserHelper, call MonetizrManager.OnMainMenuShow() when the menu opens and OnMainMenuHide() when it closes.

        /// <summary>A "Sponsored rewards" button: opens the Reward Center of the current campaign.</summary>
        public void OnRewardCenterButton ()
        {
            if (!MonetizrManager.IsActiveAndEnabled()) return; // Or hide the button while this is false.

            MonetizrManager.ShowRewardCenter((OnCompleteStatus status) => Debug.Log($"Reward Center closed: {status}"));
        }

        /// <summary>
        /// A rewarded placement (double coins, a revive...): offers the sponsored campaign first, and falls back to the
        /// game's regular rewarded ad when there is no campaign, the SDK is not running, or the player skipped.
        /// </summary>
        public void OnRewardedVideoButton ()
        {
            MonetizrManager.EngagedUserAction((OnCompleteStatus status) =>
            {
                if (status == OnCompleteStatus.Completed)
                {
                    GivePlacementReward();
                }
                else
                {
                    ShowRegularRewardedAd();
                }
            });
        }

        /// <summary>
        /// A hidden debug button (QA builds): opens the panel to pick an API key and reset local data. On a device it opens
        /// on the 10th tap. It also works when the SDK could not start, so a key can be chosen on a clean install.
        /// </summary>
        public void OnDebugButton ()
        {
            MonetizrManager.ShowDebug();
        }

        private void OnCampaignsLoaded ()
        {
            // Called when the campaign request ends, with or without campaigns (also offline).
            Debug.Log($"Monetizr campaigns available: {MonetizrManager.IsActiveAndEnabled()}");
        }

        private void OnMonetizrUIVisible (bool isVisible)
        {
            // True while a Monetizr panel covers the game (Reward Center, video, survey): pause gameplay here.
        }

        private void OnMonetizrEvent (string campaignId, string placement, EventType eventType)
        {
            // Campaign events (impressions, clicks...) for the game's own analytics.
            Debug.Log($"Monetizr event: {eventType} on {placement} ({campaignId})");
        }

        private void GivePlacementReward ()
        {
            coins += 100;
        }

        private void ShowRegularRewardedAd ()
        {
            Debug.Log("No sponsored campaign: show the game's regular rewarded ad here.");
        }

        private static void GetAdvertisingId (out string advertisingId, out bool limitAdTracking)
        {
            advertisingId = "";
            limitAdTracking = false;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaClass client = new AndroidJavaClass("com.google.android.gms.ads.identifier.AdvertisingIdClient");
                AndroidJavaObject adInfo = client.CallStatic<AndroidJavaObject>("getAdvertisingIdInfo", activity);
                advertisingId = adInfo.Call<string>("getId");
                limitAdTracking = adInfo.Call<bool>("isLimitAdTrackingEnabled");
            }
            catch (System.Exception e)
            {
                // No Google Play Services (some devices and emulators): continue without an ad ID.
                Debug.LogWarning($"Advertising ID unavailable: {e.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            // Ask for App Tracking Transparency (ATTrackingStatusBinding.RequestAuthorizationTracking) before this runs.
            limitAdTracking = ATTrackingStatusBinding.GetAuthorizationTrackingStatus() != ATTrackingStatusBinding.AuthorizationTrackingStatus.AUTHORIZED;
            advertisingId = Device.advertisingIdentifier;
#endif
        }
    }
}
