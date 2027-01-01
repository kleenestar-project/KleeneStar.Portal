using KleeneStar.Core.WebInclude;
using KleeneStar.Portal.WebInclude;
using System.Reflection;
using WebExpress.WebCore.WebAttribute;

namespace KleeneStar.Portal.Test.WebInclude
{
    /// <summary>
    /// Tests that the sign-in of the portal offers the identity providers when the installation
    /// accepts no other: a script belongs to one application, so the portal ships its own copy.
    /// </summary>
    public class UnitTestPortalSignIn
    {
        /// <summary>
        /// The script that arranges the sign-in is embedded, and it is the core's.
        /// </summary>
        [Fact]
        public void PortalShipsTheScriptOfTheCore()
        {
            static byte[] Read(Assembly assembly)
            {
                var name = Assert.Single(assembly.GetManifestResourceNames(), x => x.EndsWith("kleenestar.core.signin.js", StringComparison.OrdinalIgnoreCase));

                using var stream = assembly.GetManifestResourceStream(name)!;
                using var memory = new MemoryStream();
                stream.CopyTo(memory);

                return memory.ToArray();
            }

            Assert.Single(typeof(IncludeSignIn).GetCustomAttributes<AssetAttribute>());
            Assert.Equal(Read(typeof(IncludeSignInScript).Assembly), Read(typeof(IncludeSignIn).Assembly));
        }
    }
}
