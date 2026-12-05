using System;
using System.IO;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.UI;
using NUnit.Framework;
using UnityEngine;

namespace Monetizr.Tests
{
    /// <summary>
    /// The HTML Reward Center: the campaign model is injected into a copy of the cached template (index_runtime.html),
    /// and the template itself keeps its placeholder for the next build.
    /// </summary>
    public class RewardCenterHTMLBuilderTests
    {
        private const string Placeholder = "${MNTZR_MODEL_JSON}";
        private const string Template = "<html><script>window.model = " + Placeholder + ";</script></html>";

        private string templateDirectory;
        private string templatePath;

        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            templateDirectory = Path.Combine(Application.temporaryCachePath, "MonetizrTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(templateDirectory);
            templatePath = Path.Combine(templateDirectory, "index.html");
        }

        [TearDown]
        public void TearDown ()
        {
            if (Directory.Exists(templateDirectory)) Directory.Delete(templateDirectory, true);
            TestManager.End();
        }

        [Test]
        public void BuildHTML_WritesTheModelNextToTheTemplate ()
        {
            File.WriteAllText(templatePath, Template);
            TestManager.CreateBareMonetizrInstance();

            string runtimePath = RewardCenterHTMLBuilder.BuildHTML(new ServerCampaign { id = "campaign-1" }, templatePath);

            Assert.AreEqual(Path.GetFullPath(Path.Combine(templateDirectory, "index_runtime.html")), Path.GetFullPath(runtimePath));
            string html = File.ReadAllText(runtimePath);
            StringAssert.Contains("{\"campaignId\":\"campaign-1\",\"missions\":[]}", html);
            StringAssert.DoesNotContain(Placeholder, html);
        }

        [Test]
        public void BuildHTML_LeavesTheTemplateUntouched_SoItCanBeBuiltAgain ()
        {
            File.WriteAllText(templatePath, Template);
            TestManager.CreateBareMonetizrInstance();

            RewardCenterHTMLBuilder.BuildHTML(new ServerCampaign { id = "campaign-1" }, templatePath);
            string secondRuntimePath = RewardCenterHTMLBuilder.BuildHTML(new ServerCampaign { id = "campaign-2" }, templatePath);

            Assert.AreEqual(Template, File.ReadAllText(templatePath));
            StringAssert.Contains("campaign-2", File.ReadAllText(secondRuntimePath));
        }

        [Test]
        public void BuildHTML_WithoutPlaceholder_ReturnsNull ()
        {
            File.WriteAllText(templatePath, "<html></html>");
            TestManager.CreateBareMonetizrInstance();

            Assert.IsNull(RewardCenterHTMLBuilder.BuildHTML(new ServerCampaign { id = "campaign-1" }, templatePath));
            Assert.IsFalse(File.Exists(Path.Combine(templateDirectory, "index_runtime.html")));
        }

        [Test]
        public void BuildHTML_WithoutCampaignOrTemplate_ReturnsNull ()
        {
            Assert.IsNull(RewardCenterHTMLBuilder.BuildHTML(null, templatePath));
            Assert.IsNull(RewardCenterHTMLBuilder.BuildHTML(new ServerCampaign { id = "campaign-1" }, ""));
            Assert.IsNull(RewardCenterHTMLBuilder.BuildHTML(new ServerCampaign { id = "campaign-1" }, templatePath));
        }
    }
}
