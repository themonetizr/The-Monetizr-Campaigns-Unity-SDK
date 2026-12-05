using System.Collections.Generic;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Core;
using Monetizr.SDK.Missions;
using Monetizr.SDK.Utils;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// ServerCampaign assets and settings, and the campaign filters that run after the campaign list is downloaded.
    /// </summary>
    [TestFixture]
    public class CampaignTests
    {
        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
        }

        [TearDown]
        public void TearDown ()
        {
            TestManager.End();
        }

        [Test]
        public void TryGetAssetInList_FindsAPresentAsset ()
        {
            ServerCampaign campaign = TestUtils.CreateCampaign("c1", "icon", "banner");

            Assert.IsTrue(campaign.TryGetAssetInList("icon", out Asset asset));
            Assert.AreSame(campaign.assets[0], asset);
        }

        [Test]
        public void TryGetAssetInList_ReturnsFalseForAMissingAsset ()
        {
            ServerCampaign campaign = TestUtils.CreateCampaign("c1", "icon");

            Assert.IsFalse(campaign.TryGetAssetInList("non_existent_asset", out Asset asset));
            Assert.IsNull(asset);
        }

        [Test]
        public void TryGetAssetInList_WithSeveralTypes_ReturnsTheFirstTypeFound ()
        {
            ServerCampaign campaign = TestUtils.CreateCampaign("c1", "banner", "icon");

            Assert.IsTrue(campaign.TryGetAssetInList(new List<string> { "missing", "icon", "banner" }, out Asset asset));
            Assert.AreEqual("icon", asset.type);
            Assert.IsFalse(campaign.TryGetAssetInList(new List<string> { "missing" }, out asset));
        }

        [Test]
        public void RemoveAssetsByTypeFromList_RemovesEveryAssetOfThatType ()
        {
            ServerCampaign campaign = TestUtils.CreateCampaign("c1", "icon", "icon", "banner");

            campaign.RemoveAssetsByTypeFromList("icon");

            Assert.IsFalse(campaign.TryGetAssetInList("icon", out _));
            Assert.AreEqual(1, campaign.assets.Count);
        }

        [Test]
        public void FilterInvalidCampaigns_RemovesCampaignsWithoutAssets ()
        {
            List<ServerCampaign> campaigns = new List<ServerCampaign>
            {
                TestUtils.CreateCampaign("no-assets"),
                TestUtils.CreateCampaign("with-assets", "icon"),
            };

            List<ServerCampaign> result = CampaignUtils.FilterInvalidCampaigns(campaigns);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("with-assets", result[0].id);
        }

        [Test]
        public void FilterInvalidCampaigns_RemovesCampaignsThatNeedANewerSDK ()
        {
            int[] current = MonetizrUtils.ConvertToIntArray(MonetizrSettings.SDKVersion);
            string newer = $"{current[0] + 1}.0.0";
            string older = "0.0.1";

            List<ServerCampaign> campaigns = new List<ServerCampaign>
            {
                TestUtils.CreateCampaignWithSettings("needs-newer", ("min_sdk_version", newer)),
                TestUtils.CreateCampaignWithSettings("needs-older", ("min_sdk_version", older)),
                TestUtils.CreateCampaignWithSettings("needs-current", ("min_sdk_version", MonetizrSettings.SDKVersion)),
                TestUtils.CreateCampaignWithSettings("no-requirement"),
            };

            List<ServerCampaign> result = CampaignUtils.FilterInvalidCampaigns(campaigns);

            CollectionAssert.AreEquivalent(new[] { "needs-older", "needs-current", "no-requirement" }, result.ConvertAll(c => c.id));
        }

        [TestCase("{\"is_fallback_campaign\": \"true\"}", CampaignType.Fallback)]
        [TestCase("{\"is_fallback_campaign\": true}", CampaignType.Fallback)]
        [TestCase("{\"campaign.isFallback\": \"true\"}", CampaignType.Fallback)]
        [TestCase("{\"is_fallback_campaign\": \"false\"}", CampaignType.MonetizrBackend)]
        [TestCase("{\"bg_color\": \"#FFFFFF\"}", CampaignType.MonetizrBackend)]
        [TestCase("", CampaignType.MonetizrBackend)]
        public void SetupCampaignType_ReadsTheFallbackFlagFromContent (string content, CampaignType expected)
        {
            ServerCampaign campaign = new ServerCampaign { id = "c1", content = content };

            CampaignUtils.SetupCampaignType(campaign);

            Assert.AreEqual(expected, campaign.campaignType);
        }

        [Test]
        public void ParseContentStringIntoSettingsDictionary_ResolvesVariableReferences ()
        {
            ServerCampaign campaign = new ServerCampaign
            {
                id = "c1",
                content = "{\"bg_color2\": \"#F9B703\", \"RewardCenter.bg_color\": \"%bg_color2%\", \"amount_of_teasers\": \"100\"}",
            };

            campaign.ParseContentStringIntoSettingsDictionary();

            Assert.AreEqual("#F9B703", campaign.serverSettings.GetParam("RewardCenter.bg_color"));
            Assert.AreEqual(100, campaign.serverSettings.GetIntParam("amount_of_teasers"));
        }

        [TestCase("true", true)]
        [TestCase("True", true)]
        [TestCase("false", false)]
        [TestCase("yes", false)]
        [TestCase(null, false)]
        public void IsCampaignHTML_ReadsIsCampaignHtml (string value, bool expected)
        {
            ServerCampaign campaign = value == null
                ? TestUtils.CreateCampaignWithSettings("c1")
                : TestUtils.CreateCampaignWithSettings("c1", ("is_campaign_html", value));

            Assert.AreEqual(expected, CampaignUtils.IsCampaignHTML(new Mission { campaign = campaign }));
        }

        // Two DEV 05 campaigns (Amazon, Smart Nanovirus) come with a "logo" asset without a URL (05/12/2026). The campaign was
        // dropped with only "failed loading assets" in the log, and an analytics error with an empty "loading_error".
        [Test]
        public void RequiredAssetWithoutUrl_FailsTheCampaignAndSaysWhy ()
        {
            ServerCampaign campaign = TestUtils.CreateCampaign("c1");

            System.Threading.Tasks.Task load = campaign.AssignAssetTextures(new Asset { type = "logo", url = "" }, AssetsType.Unknown, AssetsType.BrandRewardLogoSprite);

            Assert.IsTrue(load.IsCompleted);
            Assert.IsFalse(campaign.isLoaded);
            StringAssert.Contains("logo", campaign.loadingError);
        }

        [Test]
        public void OptionalAssetWithoutUrl_KeepsTheCampaign ()
        {
            ServerCampaign campaign = TestUtils.CreateCampaign("c1");

            System.Threading.Tasks.Task load = campaign.AssignAssetTextures(new Asset { type = "loading_screen", url = "" }, AssetsType.Unknown, AssetsType.LoadingScreenSprite, true);

            Assert.IsTrue(load.IsCompleted);
            Assert.IsTrue(campaign.isLoaded);
            Assert.IsEmpty(campaign.loadingError);
        }

        // An html asset is a zip with the page in index.html. One that isn't (seen with the LOCAL_TESTING html asset, whose
        // URL had no ".zip", 05/12/2026) loaded fine, and its video mission then left the player on the loading screen with a
        // FileNotFoundException. The files are created beforehand, so nothing is downloaded.
        [Test]
        public void HtmlAssetWithoutAPage_FailsTheCampaignAndSaysWhy ()
        {
            TestManager.CreateBareMonetizrInstance();
            ServerCampaign campaign = TestUtils.CreateCampaign("test-html-" + System.Guid.NewGuid().ToString("N"));
            string folder = CreateCampaignFile(campaign, "creative/video.html");

            try
            {
                System.Threading.Tasks.Task load = campaign.PreloadHtmlAsset(new Asset { type = "html", url = "https://127.0.0.1:1/creative.html" });

                Assert.AreEqual(System.Threading.Tasks.TaskStatus.RanToCompletion, load.Status, load.Exception?.ToString());
                Assert.IsFalse(campaign.isLoaded);
                StringAssert.Contains("index.html", campaign.loadingError);
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }

        [Test]
        public void HtmlAssetWithAPage_KeepsTheCampaign ()
        {
            TestManager.CreateBareMonetizrInstance();
            ServerCampaign campaign = TestUtils.CreateCampaign("test-html-" + System.Guid.NewGuid().ToString("N"));
            string folder = CreateCampaignFile(campaign, "creative/index.html");

            try
            {
                System.Threading.Tasks.Task load = campaign.PreloadHtmlAsset(new Asset { type = "html", url = "https://127.0.0.1:1/creative.zip" });

                Assert.AreEqual(System.Threading.Tasks.TaskStatus.RanToCompletion, load.Status, load.Exception?.ToString());
                Assert.IsTrue(campaign.isLoaded);
                Assert.IsEmpty(campaign.loadingError);
                Assert.AreEqual(folder + "/creative/index.html", campaign.GetAsset<string>(AssetsType.Html5PathString));
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }

        // Creates <persistentDataPath>/<campaign id>/<file> and returns the campaign's folder.
        private static string CreateCampaignFile (ServerCampaign campaign, string file)
        {
            string folder = UnityEngine.Application.persistentDataPath + "/" + campaign.id;
            string path = folder + "/" + file;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            System.IO.File.WriteAllText(path, "<html></html>");
            return folder;
        }
    }
}
