using System.Collections.Generic;
using Monetizr.SDK;
using Monetizr.SDK.Missions;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// Parsing the campaign setting custom_missions, as the server sends it, into server-defined missions.
    /// </summary>
    public class MissionTests
    {
        // The value of custom_missions, as the server sends it: a JSON string written with single quotes.
        private const string ServerCustomMissions =
            "{'missions': [{'type':'VideoReward','percent_amount':'25','id':'1'}," +
            "{'type':'ActionReward','currency':'Coins','reward_image':'Coins','percent_amount':'100','id':'2','auto_start_after':'1','hidden_in_rc':'true'}]}";

        [TestCase("", 0)]
        [TestCase(null, 0)]
        [TestCase("{dwedwedweed", 0)]
        [TestCase("{'missions': [{'type':'VideoReward','percent_amount':'100','id':'0'}]}", 1)]
        [TestCase("{\"missions\": [{\"type\":\"VideoReward\",\"percent_amount\":\"100\",\"id\":\"0\"}]}", 1)]
        [TestCase("{\\\"missions\\\": [{\\\"type\\\":\\\"VideoReward\\\",\\\"percent_amount\\\":\\\"100\\\",\\\"id\\\":\\\"0\\\"}]}", 1)]
        public void CreateFromJson_AcceptsSingleDoubleAndEscapedQuotes (string json, int expectedMissions)
        {
            Assert.AreEqual(expectedMissions, ServerMissionsHelper.CreateFromJson(json).missions.Count);
        }

        [Test]
        public void CreateFromJson_ReadsEveryFieldOfTheServerFormat ()
        {
            List<ServerDefinedMissions> missions = ServerMissionsHelper.CreateFromJson(ServerCustomMissions).missions;

            Assert.AreEqual(2, missions.Count);

            ServerDefinedMissions video = missions[0];
            Assert.AreEqual(MissionType.VideoReward, video.GetMissionType());
            Assert.AreEqual(25f, video.GetRewardAmount());
            Assert.AreEqual(1, video.getId());
            Assert.AreEqual(RewardType.Coins, video.GetRewardType());
            Assert.AreEqual(-1, video.GetAutoStartId());
            Assert.IsFalse(video.IsAlwaysHiddenInRC());

            ServerDefinedMissions action = missions[1];
            Assert.AreEqual(MissionType.ActionReward, action.GetMissionType());
            Assert.AreEqual(100f, action.GetRewardAmount());
            Assert.AreEqual(2, action.getId());
            Assert.AreEqual(1, action.GetAutoStartId());
            Assert.IsTrue(action.IsAlwaysHiddenInRC());
            Assert.AreEqual("Coins", action.reward_image);
        }

        [TestCase("VideoReward", MissionType.VideoReward)]
        [TestCase("SurveyReward", MissionType.SurveyReward)]
        [TestCase("MinigameReward", MissionType.MinigameReward)]
        [TestCase("CodeReward", MissionType.CodeReward)]
        [TestCase("NotAMission", MissionType.Undefined)]
        [TestCase(null, MissionType.Undefined)]
        public void GetMissionType_ParsesTheTypeName (string type, MissionType expected)
        {
            Assert.AreEqual(expected, new ServerDefinedMissions { type = type }.GetMissionType());
        }

        [TestCase("25", 25f)]
        [TestCase("150", 100f)]
        [TestCase("-5", 0f)]
        [TestCase("abc", 0f)]
        [TestCase(null, 0f)]
        public void GetRewardAmount_IsAPercentClampedBetween0And100 (string percent, float expected)
        {
            Assert.AreEqual(expected, new ServerDefinedMissions { percent_amount = percent }.GetRewardAmount());
        }

        [Test]
        public void GetActivateRange_SplitsOnSemicolonsAndSkipsInvalidEntries ()
        {
            CollectionAssert.AreEqual(new[] { 1, 3 }, new ServerDefinedMissions { activate_after = "1;x;3" }.GetActivateRange());
            CollectionAssert.IsEmpty(new ServerDefinedMissions { activate_after = null }.GetActivateRange());
        }

        [Test]
        public void OptionalFields_HaveSafeDefaults ()
        {
            ServerDefinedMissions mission = new ServerDefinedMissions();

            Assert.AreEqual(RewardType.Coins, mission.GetRewardType());
            Assert.AreEqual(-1, mission.getId());
            Assert.AreEqual(-1, mission.GetAutoStartId());
            Assert.IsFalse(mission.IsAlwaysHiddenInRC());
            Assert.IsTrue(mission.HasCongrats());
        }
    }
}
