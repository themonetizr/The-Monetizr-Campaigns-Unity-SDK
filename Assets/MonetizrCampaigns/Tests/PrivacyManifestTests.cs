#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;

namespace Monetizr.Tests
{
    /// <summary>
    /// The SDK's iOS privacy manifest (Plugins/PrivacyInfo.xcprivacy), which Unity merges into every game's Xcode project.
    /// </summary>
    public class PrivacyManifestTests
    {
        private const string ManifestGuid = "827938a9714f4bd4193de10fe5146890";

        // iOS 17 and later block the requests to declared tracking domains while the player has not allowed tracking (ATT).
        // With themonetizr.com declared, those players never got settings or campaigns. Subdomains count here, to be safe.
        [TestCase("api.themonetizr.com")]
        [TestCase("api-test.themonetizr.com")]
        [TestCase("image.themonetizr.com")]
        public void HostsTheSdkNeeds_AreNotUnderATrackingDomain (string host)
        {
            foreach (string domain in TrackingDomains())
            {
                bool covered = host == domain || host.EndsWith("." + domain);
                Assert.IsFalse(covered, $"{host} is under the declared tracking domain {domain}");
            }
        }

        private static List<string> TrackingDomains ()
        {
            string path = AssetDatabase.GUIDToAssetPath(ManifestGuid);
            Assert.IsNotEmpty(path, "The SDK's privacy manifest was not found.");

            string manifest = File.ReadAllText(Path.GetFullPath(path));
            List<string> domains = new List<string>();
            Match list = Regex.Match(manifest, @"<key>NSPrivacyTrackingDomains</key>\s*<array>(.*?)</array>", RegexOptions.Singleline);
            if (!list.Success) return domains;

            foreach (Match domain in Regex.Matches(list.Groups[1].Value, @"<string>\s*([^<]*?)\s*</string>"))
            {
                domains.Add(domain.Groups[1].Value.ToLowerInvariant());
            }

            return domains;
        }
    }
}
#endif
