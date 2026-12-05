using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Debug;
using Monetizr.SDK.Missions;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Monetizr.SDK.Utils
{
    public static class LocalTestCampaignManager
    {
        public static SettingsDictionary<string, string> GetGlobalSettings ()
        {
            TextAsset textFile = Resources.Load<TextAsset>("LocalTestCampaign/global_settings");
            MonetizrLogger.Print("LocalTestCampaign - Global Settings: " + textFile.ToString());
            return new SettingsDictionary<string, string>(MonetizrUtils.ParseContentString(textFile.ToString()));
        }

        public static async Task<List<ServerCampaign>> GetCampaigns ()
        {
            TextAsset textFile = Resources.Load<TextAsset>("LocalTestCampaign/campaigns");
            MonetizrLogger.Print("LocalTestCampaign - Campaigns: " + textFile.ToString());
            Campaigns.Campaigns campaigns = JsonUtility.FromJson<Campaigns.Campaigns>("{\"campaigns\":" + textFile.ToString() + "}");
            if (campaigns == null) return new List<ServerCampaign>();
            campaigns.campaigns = await CampaignManager.Instance.ProcessCampaigns(campaigns.campaigns);
            return campaigns.campaigns;
        }

        public static bool IsLocalAsset (string assetURL)
        {
            if (string.IsNullOrEmpty(assetURL) || assetURL.Length < 10) return false;
            return assetURL.StartsWith("localtest_", StringComparison.Ordinal);
        }

        public static byte[] LoadLocalAsset (string assetName)
        {
            TextAsset asset = Resources.Load<TextAsset>(GetResourcePath(assetName));
            return asset ? asset.bytes : null;
        }

        /// <summary>
        /// A local asset URL can carry the file's extension, like a server URL ("localtest_html1.zip"): the SDK reads the
        /// asset's file type from it (an html asset is unzipped only when its URL ends in .zip). Resources.Load takes the
        /// name without it.
        /// </summary>
        internal static string GetResourcePath (string assetName)
        {
            return "LocalTestCampaign/" + Path.GetFileNameWithoutExtension(assetName);
        }
    }
}