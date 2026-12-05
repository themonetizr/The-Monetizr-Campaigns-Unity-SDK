using Monetizr.SDK.Analytics;
using Monetizr.SDK.Core;
using Monetizr.SDK.Debug;
using Monetizr.SDK.Missions;
using Monetizr.SDK.UI;
using Monetizr.SDK.Utils;
using System;
using System.Collections.Generic;
using System.Text;

namespace Monetizr.SDK.Campaigns
{
    public static class CampaignUtils
    {
        public static List<ServerCampaign> FilterInvalidCampaigns (List<ServerCampaign> result)
        {
            RemoveCampaignsWithNoAssets(result);
            RemoveCampaignsWithWrongSDKVersion(result);
            CheckAllowedDevices(result);
            return result;
        }

        private static void RemoveCampaignsWithNoAssets (List<ServerCampaign> result)
        {
            result.RemoveAll((System.Predicate<ServerCampaign>)(e =>
            {
                bool noAssets = e.assets.Count == 0;
                if (noAssets) MonetizrLogger.Print($"Removing campaign {e.id} with no assets");
                return noAssets;
            }));
        }

        private static void RemoveCampaignsWithWrongSDKVersion (List<ServerCampaign> result)
        {
            result.RemoveAll((System.Predicate<ServerCampaign>)(e =>
            {
                string minSdkVersion = e.serverSettings.GetParam("min_sdk_version");

                if (minSdkVersion != null)
                {
                    bool sdkVersionCheck = MonetizrUtils.CompareVersions(MonetizrSettings.SDKVersion, minSdkVersion) < 0;
                    if (sdkVersionCheck) MonetizrLogger.Print($"Removing campaign {e.id} because SDK version {MonetizrSettings.SDKVersion} less then required SDK version {minSdkVersion}");
                    return sdkVersionCheck;
                }

                return false;
            }));
        }

        private static void CheckAllowedDevices (List<ServerCampaign> result)
        {
#if !UNITY_EDITOR

            var hasAdId = !string.IsNullOrEmpty(MonetizrMobileAnalytics.advertisingID);

            if (hasAdId)
            {
                result.RemoveAll(e =>
                {
                    string allowed_device_id = e.serverSettings.GetParam("allowed_ad_id", "");

                    // Most campaigns have no list: nothing to log. A list holds other people's advertising IDs: not logged.
                    if (allowed_device_id.Length == 0)
                    {
                        return false;
                    }
                    else
                    {
                        MonetizrLogger.Print($"Campaign {e.id} is only for the advertising IDs on its allowed list.");

                        bool isKeyFound = false;

                        Array.ForEach(allowed_device_id.Split(';'), id =>
                        {
                            if (id == MonetizrMobileAnalytics.advertisingID)
                                isKeyFound = true;
                        });

                        if (!isKeyFound)
                        {
                            MonetizrLogger.Print($"This device's advertising ID ({MonetizrMobileAnalytics.DescribeAdvertisingId(MonetizrMobileAnalytics.advertisingID)}) isn't on the allowed list of campaign {e.id}: campaign skipped.");
                            return true;
                        }
                        else
                        {
                            MonetizrLogger.Print($"This device's advertising ID is on the allowed list of campaign {e.id}.");
                            return false;
                        }
                    }
                });
            }
            else
            {
                MonetizrLogger.Print($"No ad id defined to filter campaigns. Please allow ad tracking!");
            }
#endif
        }

        public static void SetupCampaignType (ServerCampaign campaign)
        {
            if (GetBoolParameter(campaign, "is_fallback_campaign") || GetBoolParameter(campaign, "campaign.isFallback"))
            {
                campaign.campaignType = CampaignType.Fallback;
                return;
            }

            campaign.campaignType = CampaignType.MonetizrBackend;
        }

        public static bool GetBoolParameter (ServerCampaign campaign, string parameter)
        {
            if (String.IsNullOrEmpty(campaign.content))
            {
                MonetizrLogger.Print("CampaignID " + campaign.id + " - Content is empty.");
                return false;
            }

            string extractedValue = MonetizrUtils.ExtractValueFromJSON(campaign.content, parameter);
            if (String.IsNullOrEmpty(extractedValue))
            {
                MonetizrLogger.Print("CampaignID " + campaign.id + " - Parameter " + parameter + " is not present or was not parsed correctly.");
                return false;
            }

            extractedValue = extractedValue.Trim().Trim('"');
            if (bool.TryParse(extractedValue, out bool result))
            {
                MonetizrLogger.Print($"CampaignID {campaign.id} - Parameter {parameter} value is: {result}");
                return result;
            }

            MonetizrLogger.Print($"CampaignID {campaign.id} - Parameter {parameter} could not be parsed as bool (value='{extractedValue}')");
            return false;
        }

        public static string PrintAssetsTypeList (ServerCampaign serverCampaign)
        {
            StringBuilder result = new StringBuilder();

            foreach (Asset asset in serverCampaign.assets)
            {
                result.AppendLine($"{serverCampaign.id}: {asset.type}");
            }

            return result.ToString();
        }

        public static bool IsCampaignHTML (Mission mission)
        {
            if (mission.campaign.serverSettings.TryGetValue("is_campaign_html", out string value) && bool.TryParse(value, out bool isHtml) && isHtml)
            {
                return true;
            }
            return false;
        }

    }
}