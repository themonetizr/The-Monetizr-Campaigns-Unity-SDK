using Monetizr.SDK.Analytics;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Core;
using Monetizr.SDK.Debug;
using Monetizr.SDK.Missions;
using Monetizr.SDK.Prebid;
using Monetizr.SDK.Utils;
using SimpleJSON;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Monetizr.SDK.Networking
{
    public static class NetworkingUtils
    {
        public static string GetInternetConnectionType ()
        {
            switch (Application.internetReachability)
            {
                case NetworkReachability.NotReachable:
                    return "no_connection";
                case NetworkReachability.ReachableViaCarrierDataNetwork:
                    return "mobile";
                case NetworkReachability.ReachableViaLocalAreaNetwork:
                    return "lan";
                default:
                    return "unknown";
            }
        }

        public static bool IsInternetReachable()
        {
            return Application.internetReachability != NetworkReachability.NotReachable;
        }

        /// <summary>
        /// The headers of every request to the Monetizr API. No value is null (UnityWebRequest refuses null).
        /// The User-Agent is empty on purpose: the API answers /api/campaigns at once without one, but with any User-Agent
        /// at all it hangs ~30 s and answers 500 (seen 05/12/2026). UnityWebRequest sends its own User-Agent unless the
        /// request sets one, and an empty value drops the header. The web view's User-Agent still goes to the ad requests
        /// (device.ua, VAST macros).
        /// </summary>
        internal static List<KeyValuePair<string, string>> GenerateRequestHeaders (string apiKey)
        {
            List<KeyValuePair<string, string>> headers = new List<KeyValuePair<string, string>>
            {
                Header("player-id", MonetizrMobileAnalytics.deviceIdentifier),
                Header("app-bundle-id", MonetizrManager.GetBundleId()),
                Header("sdk-version", MonetizrSettings.SDKVersion),
                Header("os-group", AnalyticsUtils.GetOsGroup()),
                Header("ad-id", MonetizrMobileAnalytics.advertisingID),
                Header("screen-width", Screen.width.ToString()),
                Header("screen-height", Screen.height.ToString()),
                Header("screen-dpi", Screen.dpi.ToString(CultureInfo.InvariantCulture)),
                Header("device-group", AnalyticsUtils.GetDeviceGroup().ToString().ToLower()),
                Header("device-memory", SystemInfo.systemMemorySize.ToString()),
                Header("device-model", MonetizrUtils.EncodeStringIntoAscii(SystemInfo.deviceModel)),
                Header("device-name", MonetizrUtils.EncodeStringIntoAscii(SystemInfo.deviceName)),
                Header("internet-connection", GetInternetConnectionType()),
                Header("local-time-stamp", ((DateTimeOffset)DateTime.Now).ToUnixTimeSeconds().ToString()),
                Header("coppa", MonetizrManager.s_coppa.ToString()),
                Header("gdpr", MonetizrManager.s_gdpr.ToString()),
                Header("us_privacy", MonetizrManager.s_us_privacy.ToString()),
                Header("uoo", MonetizrManager.s_uoo.ToString()),
                Header("consent", MonetizrManager.s_consent),
                Header("Authorization", "Bearer " + apiKey),
                Header("Accept", "application/json"),
                Header("User-Agent", "")
            };

            return headers;
        }

        private static KeyValuePair<string, string> Header (string name, string value)
        {
            return new KeyValuePair<string, string>(name, value ?? "");
        }

        public static string BuildEndpointURL (ServerCampaign campaign, string baseUrlOverride = "")
        {
            SettingsDictionary<string, string> settings = campaign.serverSettings;
            string baseUrl = !string.IsNullOrEmpty(baseUrlOverride) ? baseUrlOverride : settings.GetParam("endpoint_base", "");

            if (string.IsNullOrEmpty(baseUrl))
            {
                MonetizrLogger.PrintError("Endpoint base URL missing.");
                return null;
            }

            // The base URL often carries its own query, with SSP macros such as [IFA] or [LMT].
            baseUrl = MacroUtils.ExpandBracketMacrosInUrl(baseUrl, campaign);

            Dictionary<string, string> queryParams = new Dictionary<string, string>();
            string rawParams = settings.GetParam("endpoint_params", "");
            if (!string.IsNullOrEmpty(rawParams))
            {
                try
                {
                    JSONNode json = JSON.Parse(rawParams);
                    if (json != null && json.IsObject)
                    {
                        foreach (KeyValuePair<string, JSONNode> kv in json.AsObject)
                            queryParams[kv.Key] = kv.Value.Value;
                    }
                }
                catch (Exception e)
                {
                    MonetizrLogger.PrintError($"Failed to parse endpoint_params JSON: {e}");
                }
            }

            Dictionary<string, string> resolvedParams = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> kv in queryParams)
            {
                // The server may send values already URL-encoded ("LandSlice%20%28Monetizr%29"). Decode them, since every value is encoded once below.
                resolvedParams[kv.Key] = MacroUtils.ExpandMacrosInText(Uri.UnescapeDataString(kv.Value ?? ""), campaign);
            }

            void Ensure(string key, string value)
            {
                if (!resolvedParams.ContainsKey(key) || string.IsNullOrEmpty(resolvedParams[key]))
                    resolvedParams[key] = value;
            }

            Ensure("app.bundle", MonetizrSettings.bundleID);
            Ensure("app.name", Application.productName);
            Ensure("device.model", SystemInfo.deviceModel);
            Ensure("device.make", MacroUtils.GetDeviceMake());
            Ensure("device.os", Application.platform.ToString());
            Ensure("device.osv", SystemInfo.operatingSystem);

            // Always the advertising ID the game gave (zeros when the player denied tracking), never the server's value:
            // the server fills "device.ifa" with the SDK's player id, which must not reach an ad partner as an IFA.
            resolvedParams["device.ifa"] = MonetizrMobileAnalytics.advertisingID ?? "";
            Ensure("device.ua", MonetizrInstance.Instance.ConnectionsClient.userAgent);
            Ensure("site.domain", Application.identifier);
            Ensure("site.page", $"https://{Application.identifier}");
            Ensure("regs.gdpr", MonetizrManager.s_gdpr ? "1" : "0");
            Ensure("regs.coppa", MonetizrManager.s_coppa ? "1" : "0");
            Ensure("regs.us_privacy", settings.GetParam("us_privacy", PrebidConsentBridge.GetIabUsPrivacySafe()));

            string consent = MonetizrManager.s_consent ?? PrebidManager.GetIabConsentString() ?? "";
            Ensure("gdpr_consent", consent);

            StringBuilder builder = new StringBuilder();
            foreach (KeyValuePair<string, string> kv in resolvedParams)
            {
                if (builder.Length > 0) builder.Append("&");
                builder.Append(Uri.EscapeDataString(kv.Key));
                builder.Append("=");
                builder.Append(Uri.EscapeDataString(kv.Value ?? ""));
            }

            string separator = !baseUrl.Contains("?") ? "?" : baseUrl.EndsWith("?") || baseUrl.EndsWith("&") ? "" : "&";
            string finalUrl = baseUrl + separator + builder.ToString();
            MonetizrLogger.Print($"Endpoint - Built URL: {WithoutQuery(finalUrl)} ({resolvedParams.Count} parameters, values not logged)");
            return finalUrl;
        }

        /// <summary>
        /// The URL without its query, for logs: ad request and tracker URLs carry the player's IP, location and advertising ID there.
        /// Test builds show the log on screen, and testers share screenshots of it.
        /// </summary>
        internal static string WithoutQuery (string url)
        {
            if (string.IsNullOrEmpty(url)) return url;
            int query = url.IndexOf('?');
            return query < 0 ? url : url.Substring(0, query);
        }

        /// <summary>The first characters of an API key, for logs: enough to tell keys apart without showing them.</summary>
        internal static string MaskKey (string key)
        {
            if (string.IsNullOrEmpty(key)) return key;
            return key.Length <= 8 ? "..." : key.Substring(0, 4) + "...";
        }

        public static bool IsExternalURL (string url)
        {
            if (string.IsNullOrEmpty(url)) return false;

            if (url.StartsWith("file://", StringComparison.OrdinalIgnoreCase)) return false;
            if (url.StartsWith("about:", StringComparison.OrdinalIgnoreCase)) return false;
            if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return false;
            if (url.StartsWith("uniwebview://", StringComparison.OrdinalIgnoreCase)) return false;
            if (url.Contains("monetizr") || url.Contains("mntzr")) return false;

            return true;
        }

    }
}