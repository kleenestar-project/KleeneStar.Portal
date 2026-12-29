using KleeneStar.Portal.WebInclude;
using System.Reflection;
using WebExpress.WebCore.WebAttribute;

namespace KleeneStar.Portal.Test.WebInclude
{
    /// <summary>
    /// Tests that the portal ships the core's script and stylesheet for an accessible interface.
    /// </summary>
    public class UnitTestPortalAccessibility
    {
        /// <summary>
        /// The two files are embedded into the portal, because an include belongs to one
        /// application, and they are the core's, byte for byte.
        /// </summary>
        /// <param name="path">The end of the path of the asset.</param>
        [Theory]
        [InlineData("js/kleenestar.core.accessibility.js")]
        [InlineData("css/kleenestar.accessibility.css")]
        public void PortalShipsTheAssetsOfTheCore(string path)
        {
            static byte[] Read(Assembly assembly, string path)
            {
                var name = Assert.Single(assembly.GetManifestResourceNames(), x => x.Replace('\\', '/').EndsWith(path, StringComparison.OrdinalIgnoreCase));

                using var stream = assembly.GetManifestResourceStream(name)!;
                using var memory = new MemoryStream();
                stream.CopyTo(memory);

                return memory.ToArray();
            }

            Assert.Equal(2, typeof(IncludeAccessibility).GetCustomAttributes<AssetAttribute>().Count());
            Assert.Equal(Read(typeof(global::KleeneStar.Core.WebInclude.IncludeAccessibility).Assembly, path), Read(typeof(IncludeAccessibility).Assembly, path));
        }
    }
}
