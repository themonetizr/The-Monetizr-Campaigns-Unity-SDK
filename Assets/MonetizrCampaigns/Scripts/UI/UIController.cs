using Monetizr.SDK.Analytics;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Core;
using Monetizr.SDK.Missions;
using Monetizr.SDK.Utils;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;
using EventType = Monetizr.SDK.Core.EventType;

namespace Monetizr.SDK.UI
{
    internal class UIController
    {
        private GameObject rootUIObject;
        private Canvas mainCanvas;
        private PanelId previousPanel;
        private Dictionary<PanelId, PanelController> panels = null;

        internal UIController()
        {
            var resCanvas = Resources.Load("MonetizrCanvas");
            Assert.IsNotNull(resCanvas);
            rootUIObject = GameObject.Instantiate<GameObject>(resCanvas as GameObject);
            mainCanvas = rootUIObject.GetComponent<Canvas>();
            GameObject.DontDestroyOnLoad(rootUIObject);
            Assert.IsNotNull(rootUIObject);
            previousPanel = PanelId.Unknown;
            panels = new Dictionary<PanelId, PanelController>();
        }

        internal Canvas GetMainCanvas()
        {
            return mainCanvas;
        }

        /// <summary>Removes the canvas and every panel on it.</summary>
        internal void Destroy(bool immediately = false)
        {
            panels.Clear();
            if (rootUIObject == null) return;
            if (immediately) GameObject.DestroyImmediate(rootUIObject);
            else GameObject.Destroy(rootUIObject);
        }

        internal bool HasActivePanel(PanelId panel)
        {
            return panels.ContainsKey(panel);
        }

        internal PanelController ShowLoadingScreen()
        {
            GameObject go = GameObject.Instantiate<GameObject>(Resources.Load("MonetizrLoadingScreen") as GameObject, rootUIObject.transform);
            PanelController ctrlPanel = go.GetComponent<PanelController>();
            ctrlPanel.SetActive(true);
            return ctrlPanel;      
        }

        internal void ShowPanelFromPrefab(String prefab, PanelId id = PanelId.Unknown, Action<bool> onComplete = null, bool rememberPrevious = false, Mission m = null)
        {
            PanelController ctrlPanel = null;
            GameObject panel = null;

            Action<bool> complete = (bool isSkipped) =>
            {                                
                panels.Remove(id);
                onComplete?.Invoke(isSkipped);
                GameObject.Destroy(panel.gameObject);

                if (panels.Count == 1 && panels.ContainsKey(PanelId.TinyMenuTeaser))
                {
                    MonetizrInstance.Instance?.onUIVisible?.Invoke(false);
                }
            };

            if ((panels.Count == 1 && panels.ContainsKey(PanelId.TinyMenuTeaser)) || panels.Count == 0) MonetizrInstance.Instance?.onUIVisible?.Invoke(true);

            if (panels.ContainsKey(id))
            {
                ctrlPanel = panels[id];
                panel = ctrlPanel.gameObject;
            }
            else
            {
                string prefabLandscape = prefab + "_landscape";
                GameObject asset = null;
                             
                if (MobileUtils.IsInLandscapeMode()) asset = Resources.Load(prefabLandscape) as GameObject;
                if (asset == null) asset = Resources.Load(prefab) as GameObject;

                panel = GameObject.Instantiate<GameObject>(asset, rootUIObject.transform);
                ctrlPanel = panel.GetComponent<PanelController>();

                if(id != PanelId.DebugPanel && m != null) PrepareCustomColors(ctrlPanel.backgroundImage, ctrlPanel.backgroundBorderImage, m.campaignServerSettings, id);
                
                ctrlPanel.uiController = this;
                ctrlPanel.uiVersion = 0;

                foreach (PanelTextItem t in ctrlPanel.gameObject.GetComponents<PanelTextItem>())
                {
                    t.InitializeByParent(id, m);
                }

                ctrlPanel.PreparePanel(id, complete, m);
                if(!ctrlPanel.SendImpressionEventManually()) MonetizrMobileAnalytics.TrackEvent(m, ctrlPanel, EventType.Impression);
                panels.Add(id, ctrlPanel);
            }

            ctrlPanel.transform.SetAsLastSibling();
            ctrlPanel.SetActive(true);

            if (rememberPrevious) previousPanel = id;
        }

        internal static void SetColorForElement(Graphic i, Dictionary<string, string> additionalParams, string param)
        {
            if (i == null || additionalParams.Count == 0) return;

            if (additionalParams.ContainsKey(param) && ColorUtility.TryParseHtmlString(additionalParams[param], out var c))
            {
                i.color = c;
            }
        }

        internal static void PrepareCustomColors(Image background, Image border, Dictionary<string,string> additionalParams, PanelId id)
        {
            SetColorForElement(background, additionalParams, "bg_color");
            SetColorForElement(border, additionalParams, "bg_border_color");
            SetColorForElement(background, additionalParams, $"{id.ToString()}.bg_color");
            SetColorForElement(border, additionalParams, $"{id.ToString()}.bg_border_color");
        }

        internal void DestroyTeaser()
        {
            if (!panels.ContainsKey(PanelId.TinyMenuTeaser)) return;
            MonetizrMenuTeaser teaser = panels[PanelId.TinyMenuTeaser] as MonetizrMenuTeaser;
            GameObject.Destroy(teaser.gameObject);
            panels.Remove(PanelId.TinyMenuTeaser);
        }

        /// <summary>Shows the teaser for <paramref name="campaign"/>.</summary>
        /// <returns>True when this call put the teaser on screen: one more impression. False when it was already there.</returns>
        internal bool ShowTeaser(Transform root, Vector2? screenPos, Action UpdateGameUI, int designVersion, ServerCampaign campaign)
        {
             MonetizrMenuTeaser teaser;     

            if (!panels.ContainsKey(PanelId.TinyMenuTeaser))
            {
                string teaserPrefab = "MonetizrMenuTeaser2";
                if (designVersion >= 3)
                {
                    teaserPrefab = $"MonetizrMenuTeaser{designVersion}";
                }

                GameObject obj = GameObject.Instantiate<GameObject>(Resources.Load(teaserPrefab) as GameObject, root != null ? root : rootUIObject.transform);
                teaser = obj.GetComponent<MonetizrMenuTeaser>();
                PrepareCustomColors(teaser.backgroundImage, teaser.backgroundBorderImage, campaign.serverSettings, PanelId.TinyMenuTeaser);
                teaser.uiVersion = designVersion;
                teaser.triggersButtonEventsOnDeactivate = false;
                panels.Add(PanelId.TinyMenuTeaser, teaser);
            }
            else
            {
                teaser = panels[PanelId.TinyMenuTeaser] as MonetizrMenuTeaser;
            }

            // On screen, or on its way in: showing it again would only repeat the impression.
            if (teaser.IsShowing()) return false;

            // On its way out (the menu was hidden and shown again in a row): a show during the hide animation is ignored,
            // and the teaser ended hidden with the menu open. End this impression now and start a new one.
            if (teaser.IsHiding()) HideTeaserImmediately();

            List<Mission> missionsList = MonetizrInstance.Instance.missionsManager.GetMissionsForRewardCenter(campaign,false);
            Mission m = missionsList[0];

            foreach (PanelTextItem t in teaser.gameObject.GetComponents<PanelTextItem>())
            {
                t.InitializeByParent(PanelId.TinyMenuTeaser, m);
            }

            teaser.SetActive(true);
            teaser.PreparePanel(PanelId.TinyMenuTeaser, null, m);
            MonetizrMobileAnalytics.TrackEvent(m, teaser, EventType.Impression);

            if (root == null) teaser.rectTransform.SetAsFirstSibling();
            if (screenPos != null) teaser.rectTransform.anchoredPosition = screenPos.Value;
            return true;
        }

        /// <summary>The campaign the teaser shows, or null when no teaser is visible.</summary>
        internal ServerCampaign GetVisibleTeaserCampaign ()
        {
            if (!panels.TryGetValue(PanelId.TinyMenuTeaser, out PanelController teaser) || !teaser.IsVisible()) return null;
            return teaser.currentMission?.campaign;
        }

        /// <summary>Hides the teaser without its animation, so it can be shown again right away for another campaign.</summary>
        internal void HideTeaserImmediately ()
        {
            if (panels.TryGetValue(PanelId.TinyMenuTeaser, out PanelController teaser)) teaser.SetActive(false, true);
        }

        internal void HidePanel(PanelId id = PanelId.Unknown)
        {
            if (id == PanelId.Unknown && previousPanel != PanelId.Unknown) id = previousPanel;
            if(panels.ContainsKey(id)) panels[id].SetActive(false);
        }
      
    }

}