using KleeneStar.Core.WebInclude;
using KleeneStar.Portal.WebInclude;
using System.Reflection;
using WebExpress.WebCore.WebAttribute;

namespace KleeneStar.Portal.Test.WebInclude
{
    /// <summary>
    /// Tests that the portal shows an add-on its plugin does not draw there as the core does.
    /// </summary>
    public class UnitTestPortalEditorAddons
    {
        /// <summary>
        /// The files are embedded into the portal, because an include belongs to one application, and
        /// they are the core's, byte for byte. The helpers come before the script that uses them.
        /// </summary>
        [Fact]
        public void PortalShipsTheAssetsOfTheCore()
        {
            static byte[] Read(Assembly assembly, string path)
            {
                var name = Assert.Single(assembly.GetManifestResourceNames(), x => x.Replace('\\', '/').EndsWith(path, StringComparison.OrdinalIgnoreCase));

                using var stream = assembly.GetManifestResourceStream(name)!;
                using var memory = new MemoryStream();
                stream.CopyTo(memory);

                return memory.ToArray();
            }

            var paths = typeof(IncludeEditorAddons).GetCustomAttributesData()
                .Where(x => x.AttributeType == typeof(AssetAttribute))
                .Select(x => ((string)x.ConstructorArguments[0].Value!)["/assets/".Length..])
                .ToList();

            Assert.Equal(["css/kleenestar.addon.css", "js/editor/addons/common.js", "js/editor/addons/missing.js"], paths);
            Assert.All(paths, x => Assert.Equal(Read(typeof(IncludeEditorAddonsScript).Assembly, x), Read(typeof(IncludeEditorAddons).Assembly, x)));
        }
    }
}
