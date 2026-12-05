using System.Collections.Generic;
using System.Globalization;
using Monetizr.SDK.Missions;
using NUnit.Framework;

namespace Monetizr.Tests
{
    /// <summary>
    /// Server values always use a dot as the decimal separator. They must parse the same on a device whose language
    /// uses a comma (pt-BR, de-DE, fr-FR...), where float.Parse("12.5") would give 125.
    /// </summary>
    public class DecimalParsingTests
    {
        private CultureInfo previousCulture;

        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            previousCulture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
        }

        [TearDown]
        public void TearDown ()
        {
            CultureInfo.CurrentCulture = previousCulture;
            TestManager.End();
        }

        [Test]
        public void MissionRewardPercent_WithDecimals ()
        {
            Assert.AreEqual(12.5f, new ServerDefinedMissions { percent_amount = "12.5" }.GetRewardAmount());
        }

        [Test]
        public void FloatSetting_WithDecimals ()
        {
            SettingsDictionary<string, string> settings = new SettingsDictionary<string, string> { { "teaser_scale", "1.5" } };

            Assert.AreEqual(1.5f, settings.GetFloatParam("teaser_scale"));
        }

        [Test]
        public void RectSetting_WithDecimals ()
        {
            SettingsDictionary<string, string> settings = new SettingsDictionary<string, string> { { "rect", "0.1,0.2;0.3,0.4" } };

            CollectionAssert.AreEqual(new List<float> { 0.1f, 0.2f, 0.3f, 0.4f }, settings.GetRectParam("rect", null));
        }
    }
}
