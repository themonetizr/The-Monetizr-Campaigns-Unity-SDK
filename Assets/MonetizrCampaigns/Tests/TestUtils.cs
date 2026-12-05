using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Missions;
using UnityEngine;

namespace Monetizr.Tests
{
    internal static class TestUtils
    {
        public static Sprite CreateMockSprite (int width = 256, int height = 256)
        {
            Texture2D texture = new Texture2D(width, height);
            Color[] pixels = new Color[width * height];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
        }

        public static ServerCampaign CreateCampaign (string id, params string[] assetTypes)
        {
            ServerCampaign campaign = new ServerCampaign { id = id };

            foreach (string type in assetTypes)
            {
                campaign.assets.Add(new Asset { type = type, url = "https://example.com/" + type, title = type });
            }

            return campaign;
        }

        public static ServerCampaign CreateCampaignWithSettings (string id, params (string key, string value)[] settings)
        {
            ServerCampaign campaign = CreateCampaign(id, "icon");
            campaign.serverSettings = new SettingsDictionary<string, string>();

            foreach ((string key, string value) in settings)
            {
                campaign.serverSettings[key] = value;
            }

            return campaign;
        }
    }
}
