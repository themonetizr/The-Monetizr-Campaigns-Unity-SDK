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
using System.Net.Http;
using System.Net.Http.Headers;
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

        public static HttpRequestMessage GenerateHttpRequestMessage(string userAgent, string uri, bool isPost = false)
        {
            var httpMethod = isPost ? HttpMethod.Post : HttpMethod.Get;

            var output = new HttpRequestMessage
            {
                Method = httpMethod,
                RequestUri = new Uri(uri),
                Headers =
                {
                    {"player-id", MonetizrMobileAnalytics.deviceIdentifier},
                    {"app-bundle-id", MonetizrManager.GetBundleId()},
                    {"sdk-version", MonetizrSettings.SDKVersion},
                    {"os-group", AnalyticsUtils.GetOsGroup()},
                    {"ad-id", MonetizrMobileAnalytics.advertisingID},
                    {"screen-width", Screen.width.ToString()},
                    {"screen-height", Screen.height.ToString()},
                    {"screen-dpi", Screen.dpi.ToString(CultureInfo.InvariantCulture)},
                    {"device-group",AnalyticsUtils.GetDeviceGroup().ToString().ToLower()},
                    {"device-memory",SystemInfo.systemMemorySize.ToString()},
                    {"device-model",MonetizrUtils.EncodeStringIntoAscii(SystemInfo.deviceModel)},
                    {"device-name",MonetizrUtils.EncodeStringIntoAscii(SystemInfo.deviceName)},
                    {"internet-connection",GetInternetConnectionType()},
                    {"local-time-stamp",((DateTimeOffset)DateTime.Now).ToUnixTimeSeconds().ToString()},
                    {"coppa", MonetizrManager.s_coppa.ToString()},
                    {"gdpr", MonetizrManager.s_gdpr.ToString()},
                    {"us_privacy", MonetizrManager.s_us_privacy.ToString()},
                    {"uoo", MonetizrManager.s_uoo.ToString()},
                    {"consent", MonetizrManager.s_consent}
                }
            };

            output.Headers.Authorization = new AuthenticationHeaderValue("Bearer", MonetizrInstance.Instance.ConnectionsClient.currentApiKey);
            output.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (string.IsNullOrEmpty(userAgent)) return output;
            output.Headers.Add("User-Agent", userAgent);
            return output;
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
            Ensure("device.make", SystemInfo.deviceName);
            Ensure("device.os", Application.platform.ToString());
            Ensure("device.osv", SystemInfo.operatingSystem);
            Ensure("device.ifa", MonetizrMobileAnalytics.advertisingID);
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
            MonetizrLogger.Print($"Endpoint - Built URL: {finalUrl}");
            return finalUrl;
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