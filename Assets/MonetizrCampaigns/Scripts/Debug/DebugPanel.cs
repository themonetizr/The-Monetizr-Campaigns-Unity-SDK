using Monetizr.SDK.Analytics;
using Monetizr.SDK.Core;
using Monetizr.SDK.Missions;
using Monetizr.SDK.UI;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Monetizr.SDK.Debug
{
    internal class DebugPanel : PanelController
    {
        public Button closeButton;
        public Dropdown apiKeysList;
        public Toggle keepLocalData;
        public Toggle serverClaims;
        public Toggle claimIfSkipped;
        public Text versionText;
        public Button campaignButton;
        public Button developmentButton;

        private bool isCampaignsList = true;
        private int devButtonTapCount = 0;
        private bool isDevButtonUnlocked = false;

        private new void Awake ()
        {
            base.Awake();
        }

        internal override void PreparePanel (PanelId id, Action<bool> onComplete, Mission m)
        {
            this._onComplete = onComplete;
            panelId = id;

            // Without the SDK (no API key on a clean install) the panel only offers the API key choice.
            bool hasSdk = MonetizrInstance.Instance != null;
            keepLocalData.interactable = hasSdk;
            serverClaims.interactable = hasSdk;
            claimIfSkipped.interactable = hasSdk;

            if (hasSdk)
            {
                keepLocalData.isOn = MonetizrInstance.Instance.keepLocalClaimData;
                serverClaims.isOn = MonetizrInstance.Instance.serverClaimForCampaigns;
                claimIfSkipped.isOn = MonetizrInstance.Instance.claimForSkippedCampaigns;
            }

            keepLocalData.onValueChanged.AddListener(OnToggleChanged);
            serverClaims.onValueChanged.AddListener(OnToggleChanged);
            claimIfSkipped.onValueChanged.AddListener(OnToggleChanged);

            string debugAPIKey = PlayerPrefs.GetString("Debug_MonetizrAPIKey");
            if (!String.IsNullOrEmpty(debugAPIKey))
            {
                bool campaignContainsKey = DebugSettings.campaignKeys != null && DebugSettings.campaignKeys.Contains(debugAPIKey);
                isCampaignsList = campaignContainsKey;
                if (!campaignContainsKey) isDevButtonUnlocked = true;
            }

            UpdateListButtons();
            UpdateAPIKeyList();
            UpdateVersionText();
        }

        /// <summary>
        /// The "Campaigns" button passes true and the "Development" button false (set in the prefab): each one opens the
        /// list it names. They used to be crossed. The development list opens on the tenth tap while it is locked.
        /// </summary>
        public void OnAPIKeyButtonClick (bool showCampaignsList)
        {
            if (!showCampaignsList && !isDevButtonUnlocked)
            {
                devButtonTapCount++;
                if (devButtonTapCount < 10) return;
                isDevButtonUnlocked = true;
            }

            isCampaignsList = showCampaignsList;
            UpdateListButtons();
            UpdateAPIKeyList();
        }

        // The button of the list on screen is the one that can't be tapped (greyed out): the other one opens the other list.
        private void UpdateListButtons ()
        {
            campaignButton.interactable = !isCampaignsList;
            developmentButton.interactable = isCampaignsList;
        }

        public void UpdateAPIKeyList ()
        {
            apiKeysList.ClearOptions();
            Dictionary<string, string> keyDictionary = GetKeyNames();

            apiKeysList.AddOptions(new List<string>(keyDictionary.Values));
            List<string> k = new List<string>(keyDictionary.Values);
            string currentKey = GetCurrentAPIKey();
            apiKeysList.value = k.FindIndex(0, (string v) =>
            {
                if (currentKey == null || !keyDictionary.ContainsKey(currentKey)) return false;
                return v == keyDictionary[currentKey];
            });
        }

        // The game fills DebugSettings; most games leave it empty.
        private List<string> GetKeys ()
        {
            return (isCampaignsList ? DebugSettings.campaignKeys : DebugSettings.devKeys) ?? new List<string>();
        }

        private Dictionary<string, string> GetKeyNames ()
        {
            return (isCampaignsList ? DebugSettings.campaignKeyNames : DebugSettings.devKeyNames) ?? new Dictionary<string, string>();
        }

        private static string GetCurrentAPIKey ()
        {
            if (MonetizrInstance.Instance != null) return MonetizrInstance.Instance.GetCurrentAPIkey();
            string debugAPIKey = PlayerPrefs.GetString("Debug_MonetizrAPIKey");
            return !String.IsNullOrEmpty(debugAPIKey) ? debugAPIKey : MonetizrSettings.apiKey;
        }

        public void UpdateVersionText()
        {
            versionText.text = $"App version: {Application.version} " +
             $"OS: {MonetizrMobileAnalytics.osVersion} " +
             $"SDK: {MonetizrSettings.SDKVersion}\n" +
             $"ADID: {MonetizrMobileAnalytics.advertisingID}\n" +
             $"UserId: {MonetizrMobileAnalytics.GetUserId()}\n" +
             $"Limit ad tracking: {MonetizrMobileAnalytics.limitAdvertising}\n" +
             (MonetizrInstance.Instance != null ? $"Active campaign: {MonetizrInstance.Instance.GetActiveCampaign()?.id}" : "SDK not initialized: choose an API key");
        }

        public void OnToggleChanged(bool _)
        {
            if (MonetizrInstance.Instance == null) return;
            MonetizrInstance.Instance.keepLocalClaimData = keepLocalData.isOn;
            MonetizrInstance.Instance.serverClaimForCampaigns = serverClaims.isOn;
            MonetizrInstance.Instance.claimForSkippedCampaigns = claimIfSkipped.isOn;
        }

        public void DropdownValueChanged()
        {
            MonetizrLogger.Print("Dropdown: " + apiKeysList.value);
        }

        public void ResetLocalClaimData()
        {
            if (MonetizrInstance.Instance == null) return;
            MonetizrInstance.Instance.CleanRewardsClaims();
        }

        public void ResetCampaigns()
        {
            if (MonetizrInstance.Instance == null) return;
            MonetizrInstance.Instance.ResetCampaign();
        }

        public void ResetId()
        {
            MonetizrMobileAnalytics.RandomizeUserId();
            UpdateVersionText();
        }

        public void TurnOnOffColorBg()
        {
            GameObject obj = GameObject.Find("KeyBackgroundCanvas");
            obj.GetComponent<Canvas>().enabled = !obj.GetComponent<Canvas>().enabled;
        }
        
        private void ClosePanel()
        {
            SetActive(false);
        }

        public void OnClosePress()
        {
            ClosePanel();
        }

        internal override void FinalizePanel (PanelId id)
        {
            List<string> keyList = GetKeys();
            Dictionary<string, string> keyDictionary = GetKeyNames();

            // No key list (the game did not fill DebugSettings): nothing to apply.
            if (apiKeysList.value < 0 || apiKeysList.value >= keyList.Count) return;

            string apiKey = keyList[apiKeysList.value];
            if (!keyDictionary.TryGetValue(apiKey, out string bundleId)) bundleId = "";
            PlayerPrefs.SetString("Debug_MonetizrAPIKey", apiKey);

            if (bundleId.Contains("."))
            {
                MonetizrManager.bundleId = bundleId;
            }
            else
            {
                MonetizrManager.bundleId = "com.monetizr.landslice";
            }

            PlayerPrefs.SetString("Debug_MonetizrBundleID", MonetizrManager.bundleId);
            PlayerPrefs.Save();

            // Without the SDK, MonetizrManager runs Initialize again once this panel has closed.
            if (MonetizrInstance.Instance != null) MonetizrInstance.Instance.ChangeAPIKey(apiKey);
        }

    }

}