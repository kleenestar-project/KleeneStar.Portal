using KleeneStar.Core.WebFragment;
using KleeneStar.Portal.WebFragment;
using KleeneStar.Portal.WebInclude;
using KleeneStar.Portal.WebScope;
using System.Reflection;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.Test.WebInclude
{
    /// <summary>
    /// Tests that a dialog of the portal shows an icon in front of its title: script and fragment
    /// belong to one application, so the portal ships its own.
    /// </summary>
    public class UnitTestPortalModalIcon
    {
        /// <summary>
        /// The script that lends a dialog the icon of its page is embedded, and it is the core's.
        /// </summary>
        [Fact]
        public void PortalShipsTheScriptOfTheCore()
        {
            static byte[] Read(Assembly assembly)
            {
                var name = Assert.Single(assembly.GetManifestResourceNames(), x => x.EndsWith("kleenestar.core.modal.icon.js", StringComparison.OrdinalIgnoreCase));

                using var stream = assembly.GetManifestResourceStream(name)!;
                using var memory = new MemoryStream();
                stream.CopyTo(memory);

                return memory.ToArray();
            }

            Assert.Single(typeof(IncludeModalIcon).GetCustomAttributes<AssetAttribute>());
            Assert.Equal(Read(typeof(PageIconFragmentBase).Assembly), Read(typeof(IncludeModalIcon).Assembly));
        }

        /// <summary>
        /// Every page of the portal names its icon, the ones that act with the icon of the action.
        /// </summary>
        /// <param name="page">The page.</param>
        /// <param name="icon">The icon.</param>
        [Theory]
        [InlineData(typeof(global::KleeneStar.Portal.WWW.NewRequest.Index), typeof(IconPlus))]
        [InlineData(typeof(global::KleeneStar.Portal.WWW.Issues._issuekey_.Accept.Index), typeof(IconCheck))]
        [InlineData(typeof(global::KleeneStar.Portal.WWW.Issues._issuekey_.Reject.Index), typeof(IconBan))]
        [InlineData(typeof(global::KleeneStar.Portal.WWW.Issues._issuekey_.Delete.Index), typeof(IconTrash))]
        [InlineData(typeof(global::KleeneStar.Portal.WWW.Issues._issuekey_.Share.Index), typeof(IconShareNodes))]
        [InlineData(typeof(global::KleeneStar.Portal.WWW.Issues._issuekey_.Visibility.Index), typeof(IconEye))]
        public void PageShowsTheIconOfItsAction(Type page, Type icon)
        {
            Assert.Equal(icon, IconOf(page));
        }

        /// <summary>
        /// No page a dialog may load is without an icon.
        /// </summary>
        [Fact]
        public void EveryPageDeclaresAnIcon()
        {
            var pages = typeof(IncludeModalIcon).Assembly.GetTypes().Where(x => !x.IsAbstract && x.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IPage<>))).ToList();

            Assert.NotEmpty(pages);
            Assert.Empty(pages.Where(x => IconOf(x) is null).Select(x => x.FullName));
            Assert.Contains(typeof(PortalPageIconFragment).GetCustomAttributes().Select(x => x.GetType()), x => x == typeof(ScopeAttribute<IScopePortal>));
        }

        /// <summary>
        /// Returns the icon a page declares.
        /// </summary>
        /// <param name="page">The page.</param>
        /// <returns>The type of the icon, or <c>null</c>.</returns>
        private static Type? IconOf(Type page)
        {
            return page.GetCustomAttributes().Select(x => x.GetType())
                .FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(WebIconAttribute<>))?.GetGenericArguments()[0];
        }
    }
}
