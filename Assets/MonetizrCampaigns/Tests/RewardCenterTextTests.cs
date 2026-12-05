using Monetizr.SDK.UI;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// The Reward Center's mission texts name the brand, which comes from the campaign's "text" asset. No DEV 05 campaign
    /// had one on 05/12/2026, and the Reward Center showed "Watch video by  and earn".
    /// </summary>
    public class RewardCenterTextTests
    {
        [TestCase("Kroger", "Watch video by Kroger and earn 1k Coins")]
        [TestCase("", "Watch video and earn 1k Coins")]
        [TestCase(null, "Watch video and earn 1k Coins")]
        public void Sentence_LeavesOutAMissingBrand (string brandName, string expected)
        {
            Assert.AreEqual(expected, $"Watch video{RewardCenterPanel.BrandPart("by", brandName)} and earn 1k Coins");
        }

        [TestCase("Kroger", "Kroger video")]
        [TestCase("", "Video")]
        [TestCase(null, "Video")]
        public void Title_WithoutABrand_IsJustTheMissionKind (string brandName, string expected)
        {
            Assert.AreEqual(expected, RewardCenterPanel.BrandTitle(brandName, "video"));
        }
    }
}
