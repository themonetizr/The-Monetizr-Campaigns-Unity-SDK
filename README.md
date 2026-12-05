[![GitHub license](https://img.shields.io/badge/license-MIT-lightgrey.svg)]()
![GitHub release](https://img.shields.io/badge/release-1.2.0-blue.svg)

# The Monetizr Campaigns SDK for Unity

Campaigns are the main ad units created by advertisers inside the Monetizr platform. Campaigns can include several branded missions, by accomplishing them players receive in-game rewards. 

Missions can be interconnected with game events. For example, mission can be locked until player reaches the specific game level or participates in a game quest. If a mission (game event) is completed, then players can be awarded with in-game or brand-sponsored rewards.

### Quick start

1. Add the package, then set the API key and bundle ID in **Project Settings > Monetizr**. Keep keys out of code.
2. At startup, before `Initialize`:
   ```csharp
   MonetizrManager.SetUserConsentParameters(coppa, gdpr, usPrivacy, uoo, consentString);
   MonetizrManager.SetAdvertisingIds(advertisingId, limitAdTracking);
   MonetizrManager.SetGameCoinAsset(RewardType.Reward1, coinIcon, "Coins", () => coins, amount => coins += amount, 10000);
   MonetizrManager.SetTeaserPosition(new Vector2(-230, -765));
   MonetizrManager.Initialize(onRequestComplete, soundSwitch: null, onUIVisible, userEvent);
   ```
3. Put a `TeaserHelper` component on the main menu object (or call `MonetizrManager.OnMainMenuShow()` / `OnMainMenuHide()`). The campaign teaser shows while the menu is open.
4. Call the SDK from your UI:
   - `MonetizrManager.ShowRewardCenter(onComplete)`: a "sponsored rewards" button.
   - `MonetizrManager.EngagedUserAction(onComplete)`: a rewarded placement. `Completed`: give the reward. `Skipped`: no campaign or the player skipped, so show your regular rewarded ad.
   - `MonetizrManager.ShowDebug()`: a hidden QA button (opens on the 10th tap on a device), also when the SDK could not start.

Every `MonetizrManager` call is safe before the SDK has loaded, and when it could not start. Callbacks report `Skipped` then. A complete example is in [`Sample/Scripts/SponsoredMissionsManager.cs`](Assets/Sample/Scripts/SponsoredMissionsManager.cs).

### iOS

- **Tracking permission (ATT):** ask for it before `SetAdvertisingIds`, then pass the IDFA and `limitAdTracking = true` unless the player allowed tracking. The Sample does this with Unity's iOS 14 Advertising Support package (`com.unity.ads.ios-support`). Campaigns load either way: without permission the IDFA is all zeros and ads are less targeted.
- **`NSUserTrackingUsageDescription`:** iOS closes the app when it asks for tracking without this `Info.plist` entry. Add it with a build post-processor or with the setting of the package you use for ATT.
- **No location permission:** the SDK doesn't use the device location, so no Location Usage Description is needed.
- **Privacy manifest:** the SDK's `Plugins/PrivacyInfo.xcprivacy` is merged into your app by Unity. It declares no tracking domains, so iOS doesn't block the SDK's requests when the player denies tracking.
- **Build target:** the SDK embeds the Prebid frameworks with an iOS-only build post-processor. When you build from a script or CI, switch the active build target to iOS and let the scripts recompile before you build. A build that switches the target in the same step runs without the post-processor, and the app comes out without the frameworks.
- **Devices only:** the Prebid frameworks ship only for devices (`ios-arm64`), so a build for the iOS Simulator doesn't link. Test on an iPhone or iPad.

### Documentation
Integration documentation can be found at the [Wiki pages](https://github.com/themonetizr/The-Monetizr-Campaigns-Unity-SDK/wiki/Unity-Campaigns-SDK).
