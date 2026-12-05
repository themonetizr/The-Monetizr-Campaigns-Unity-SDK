#if UNITY_EDITOR
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace Monetizr.Tests
{
    /// <summary>
    /// When a game build uses Unity's location service anywhere, Unity treats the game as a location app: the iOS build fails
    /// without a Location Usage Description, and the Android build declares ACCESS_FINE_LOCATION and ACCESS_COARSE_LOCATION.
    /// The SDK only read the location when the game had started the service, but every game paid that price.
    /// </summary>
    public class LocationTests
    {
        private const string SdkAssemblyGuid = "79a52727f81fd134eb488c579bd2bf7c"; // Scripts/Monetizr.asmdef

        [Test]
        public void SdkCode_DoesNotUseUnitysLocationService ()
        {
            string asmdef = AssetDatabase.GUIDToAssetPath(SdkAssemblyGuid);
            Assert.IsNotEmpty(asmdef, "The SDK's assembly definition was not found.");

            string scripts = Path.GetDirectoryName(Path.GetFullPath(asmdef));
            string[] users = Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories)
                .Where(file =>
                {
                    string code = File.ReadAllText(file);
                    return code.Contains("Input.location") || code.Contains("LocationService");
                })
                .Select(Path.GetFileName)
                .ToArray();

            CollectionAssert.IsEmpty(users);
        }
    }
}
#endif
