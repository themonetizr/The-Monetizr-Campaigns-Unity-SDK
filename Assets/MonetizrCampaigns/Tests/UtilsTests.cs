using System.Collections.Generic;
using Monetizr.SDK.Missions;
using Monetizr.SDK.Utils;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// The parsing helpers the SDK runs on every server response: versions, JSON, content strings and settings.
    /// Most cases come from the retired Tests/Old/UtilsTests.cs.
    /// </summary>
    public class UtilsTests
    {
        [TestCase("0.0.15", "0.0.14", 1)]
        [TestCase("0.0.11", "0.0.11", 0)]
        [TestCase("0.0.1", "0.0.11", -1)]
        [TestCase("1.1.9", "1.2.0", -1)]
        [TestCase("1.10.0", "1.9.9", 1)]
        [TestCase("1.2", "1.2.0", 0)]
        public void CompareVersions_ComparesEachNumber (string first, string second, int expected)
        {
            Assert.AreEqual(expected, MonetizrUtils.CompareVersions(first, second));
        }

        [Test]
        public void ConvertToIntArray_SplitsOnTheDelimiter ()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, MonetizrUtils.ConvertToIntArray("1.2.3"));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, MonetizrUtils.ConvertToIntArray("1,2,3", ','));
            CollectionAssert.AreEqual(new[] { 1, 0 }, MonetizrUtils.ConvertToIntArray("1.x"));
        }

        [TestCase("", "")]
        [TestCase(null, "")]
        [TestCase("Hello World", "Hello World")]
        [TestCase("H\u00e9ll\u00f8 W\u00f8rld", "H\\u00e9ll\\u00f8 W\\u00f8rld")]
        [TestCase("\u00c4\u00d6\u00dc", "\\u00c4\\u00d6\\u00dc")]
        public void EncodeStringIntoAscii_EscapesNonAsciiCharacters (string input, string expected)
        {
            Assert.AreEqual(expected, MonetizrUtils.EncodeStringIntoAscii(input));
        }

        [Test]
        public void ParseJson_ReadsStringsNumbersAndBooleans ()
        {
            CollectionAssert.IsEmpty(MonetizrUtils.ParseJson(null));

            Assert.AreEqual(new Dictionary<string, string> { { "key1", "value1" } }, MonetizrUtils.ParseJson("{\"key1\": \"value1\"}"));
            Assert.AreEqual(new Dictionary<string, string> { { "key1", "0" }, { "key2", "value2" }, { "key3", "true" } },
                MonetizrUtils.ParseJson("{\"key1\": 0, \"key2\": \"value2\", \"key3\": true}"));
        }

        [TestCase("{\"test_key\": \"${TEST_MACRO}\"}")]
        [TestCase("{\\\"test_key\\\": \\\"${TEST_MACRO}\\\"}")]
        [TestCase("{\\\\\"test_key\\\\\": \\\\\"${TEST_MACRO}\\\\\"}")]
        [TestCase("{\\\\\\\"test_key\\\\\\\": \\\\\\\"${TEST_MACRO}\\\\\\\"}")]
        public void ParseJson_UnescapesAnyEscapeLevelAndKeepsMacros (string json)
        {
            Assert.AreEqual("${TEST_MACRO}", MonetizrUtils.ParseJson(json)["test_key"]);
        }

        [Test]
        public void ParseJson_ReadsCampaignContentNestedInACampaign ()
        {
            const string campaignJson =
                "{\"id\": \"c1\", \"title\": \"title\", \"content\": \"{\\\"bg_color\\\": \\\"#478EEB\\\", " +
                "\\\"custom_missions\\\": \\\"{'missions': [{'type':'VideoReward','percent_amount':'100','id':'0'}]}\\\", " +
                "\\\"min_sdk_version\\\": \\\"1.0.1\\\"}\", \"testmode\": false}";

            Dictionary<string, string> campaign = MonetizrUtils.ParseJson(campaignJson);
            Assert.AreEqual("title", campaign["title"]);

            Dictionary<string, string> content = MonetizrUtils.ParseJson(campaign["content"]);
            Assert.AreEqual("{'missions': [{'type':'VideoReward','percent_amount':'100','id':'0'}]}", content["custom_missions"]);
            Assert.AreEqual("1.0.1", content["min_sdk_version"]);
        }

        [Test]
        public void ParseContentString_WithNoContent_IsEmpty ()
        {
            CollectionAssert.IsEmpty(MonetizrUtils.ParseContentString(""));
            CollectionAssert.IsEmpty(MonetizrUtils.ParseContentString(null));
        }

        [TestCase("{\"key1\":\"value1\",\"key2\":\"value2\"}", "value1", "value2")]
        [TestCase("{\"key1\":\"value1\",\"key2\":\"%key1%\"}", "value1", "value1")]
        [TestCase("{\"key1\":\"value1\",\"key2\":\"%key3%\"}", "value1", "%key3%")]
        [TestCase("{\"key1\":\"value1\",\"key2\":\"%key1\"}", "value1", "%key1")]
        [TestCase("{\"key1\":\"%key2%\",\"key2\":\"%key1%\"}", "%key1%", "%key2%")]
        public void ParseContentString_ReplacesVariableReferences (string json, string expectedKey1, string expectedKey2)
        {
            Dictionary<string, string> result = MonetizrUtils.ParseContentString(json);

            Assert.AreEqual(expectedKey1, result["key1"]);
            Assert.AreEqual(expectedKey2, result["key2"]);
        }

        [Test]
        public void ParseContentString_FollowsChainedReferences ()
        {
            Dictionary<string, string> result = MonetizrUtils.ParseContentString(
                "{\"key1\":\"Hello %key2%\",\"key2\":\"world with %key3%\",\"key3\":\"additional %key4%\",\"key4\":\"content\"}");

            Assert.AreEqual("Hello world with additional content", result["key1"]);
            Assert.AreEqual("world with additional content", result["key2"]);
            Assert.AreEqual("additional content", result["key3"]);

            result = MonetizrUtils.ParseContentString("{\"key1\":\"%key2%\",\"key2\":\"%key3% value\",\"key3\":\"Hello\"}");
            Assert.AreEqual("Hello value", result["key1"]);
        }

        [TestCase(5d, "5")]
        [TestCase(123d, "123")]
        [TestCase(0d, "0")]
        [TestCase(1234.5, "1.2k")]
        [TestCase(1234.5678, "1.2k")]
        [TestCase(1000000d, "1M")]
        [TestCase(1123000d, "1.1M")]
        [TestCase(1e+30, "1af")]
        [TestCase(-1500d, "-1.5k")]
        public void ScoresToString_UsesShortSuffixes (double score, string expected)
        {
            Assert.AreEqual(expected, MonetizrUtils.ScoresToString(score));
        }

        [TestCase("{\"a\": \"text\", \"b\": 1}", "a", "text")]
        [TestCase("{\"a\": true, \"b\": 1}", "a", "true")]
        [TestCase("{\"a\": 12}", "a", "12")]
        [TestCase("{\"a\": \"https:\\/\\/x.com\"}", "a", "https://x.com")]
        [TestCase("{\"a\": 1}", "missing", null)]
        public void ExtractValueFromJSON_ReadsOneValue (string json, string parameter, string expected)
        {
            Assert.AreEqual(expected, MonetizrUtils.ExtractValueFromJSON(json, parameter));
        }

        [Test]
        public void SettingsDictionary_TypedGetters_FallBackToTheDefault ()
        {
            SettingsDictionary<string, string> settings = new SettingsDictionary<string, string>
            {
                { "text", "value" },
                { "flag", "true" },
                { "badFlag", "maybe" },
                { "number", "42" },
                { "rect", "1;2;3;4" },
                { "shortRect", "1,2,3" },
            };

            Assert.AreEqual("value", settings.GetParam("text"));
            Assert.AreEqual("default", settings.GetParam("missing", "default"));
            Assert.IsNull(settings.GetParam(null));

            Assert.IsTrue(settings.GetBoolParam("flag", false));
            Assert.IsTrue(settings.GetBoolParam("badFlag", true));
            Assert.IsFalse(settings.GetBoolParam("missing", false));

            Assert.AreEqual(42, settings.GetIntParam("number"));
            Assert.AreEqual(7, settings.GetIntParam("text", 7));
            Assert.AreEqual(42, settings.GetIntParam(new List<string> { "missing", "number" }));
            Assert.AreEqual(42f, settings.GetFloatParam("number"));

            CollectionAssert.AreEqual(new[] { 1f, 2f, 3f, 4f }, settings.GetRectParam("rect", null));
            Assert.IsNull(settings.GetRectParam("shortRect", null));
        }

        [Test]
        public void ConvertNewParameters_RenamesNewKeysToTheOldKeysTheSDKReads ()
        {
            SettingsDictionary<string, string> settings = new SettingsDictionary<string, string>
            {
                { "campaign.missions", "{'missions': []}" },
                { "campaign.minSdkVersion", "1.0.0" },
                { "bg_color", "#FFFFFF" },
            };

            SettingsDictionary<string, string> converted = ParameterChecker.TEMPORARY_ConvertNewParameters(settings);

            Assert.AreEqual("{'missions': []}", converted.GetParam("custom_missions"));
            Assert.AreEqual("1.0.0", converted.GetParam("min_sdk_version"));
            Assert.AreEqual("#FFFFFF", converted.GetParam("bg_color"));
            Assert.IsFalse(converted.ContainsKey("campaign.missions"));
            Assert.IsFalse(converted.ContainsKey("campaign.minSdkVersion"));
            Assert.IsTrue(settings.ContainsKey("campaign.missions"), "The input dictionary must not be modified.");
        }

        [Test]
        public void ConvertNewParameters_KeepsOldKeysAndPassesEmptyInputThrough ()
        {
            SettingsDictionary<string, string> settings = new SettingsDictionary<string, string> { { "custom_missions", "old" } };

            Assert.AreEqual("old", ParameterChecker.TEMPORARY_ConvertNewParameters(settings).GetParam("custom_missions"));
            Assert.IsNull(ParameterChecker.TEMPORARY_ConvertNewParameters(null));
            CollectionAssert.IsEmpty(ParameterChecker.TEMPORARY_ConvertNewParameters(new SettingsDictionary<string, string>()));
        }

        [TestCase("localtest_video1", true)]
        [TestCase("localtest", false)]
        [TestCase("https://cdn.monetizr.com/a.mp4", false)]
        [TestCase(null, false)]
        public void IsLocalAsset_MatchesTheLocalTestPrefix (string url, bool expected)
        {
            Assert.AreEqual(expected, LocalTestCampaignManager.IsLocalAsset(url));
        }

        // The SDK reads an asset's file type from its URL: an html asset is unzipped only when the URL ends in ".zip". The
        // local html asset ("localtest_html1", no extension) was saved as "video." and never unzipped, so the LOCAL_TESTING
        // video mission stopped on the loading screen (05/12/2026). Its URL now carries the extension, which Resources.Load
        // doesn't take.
        [TestCase("localtest_html1.zip", "LocalTestCampaign/localtest_html1")]
        [TestCase("localtest_reward_center", "LocalTestCampaign/localtest_reward_center")]
        public void LocalAssetResourcePath_LeavesOutTheExtension (string url, string expected)
        {
            Assert.AreEqual(expected, LocalTestCampaignManager.GetResourcePath(url));
        }
    }
}
