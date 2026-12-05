using Monetizr.SDK.Debug;
using Monetizr.SDK.Networking;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Monetizr.SDK.Campaigns
{
    internal abstract class LocalSerializer<T> where T: BaseCollection
    {
        internal T data = default(T);
        internal abstract string GetDataKey();

        // Saved missions and campaign settings remember the API key they belong to: mask it in the log.
        private static readonly Regex ApiKeyRx = new Regex("\"apiKey\":\"([^\"]*)\"", RegexOptions.Compiled);

        private static string ForLog (string json)
        {
            return ApiKeyRx.Replace(json, m => $"\"apiKey\":\"{NetworkingUtils.MaskKey(m.Groups[1].Value)}\"");
        }

        internal void LoadData()
        {
            data?.Clear();

            var jsonString = PlayerPrefs.GetString(GetDataKey(), "");

            if (jsonString.Length == 0)
                return;

            MonetizrLogger.Print($"Loading {GetDataKey()}: {ForLog(jsonString)}");

            data = JsonUtility.FromJson<T>(jsonString);
        }

        internal void SaveData()
        {
            string jsonString = JsonUtility.ToJson(data);

            MonetizrLogger.Print($"Saving {GetDataKey()}: {ForLog(jsonString)}");

            PlayerPrefs.SetString(GetDataKey(), jsonString);
        }

        internal void ResetData()
        {
            data?.Clear();

            PlayerPrefs.SetString(GetDataKey(), "");
        }

    }

}