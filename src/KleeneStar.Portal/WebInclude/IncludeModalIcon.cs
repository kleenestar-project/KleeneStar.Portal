using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebInclude;

namespace KleeneStar.Portal.WebInclude
{
    /// <summary>
    /// Gives a dialog of the portal the icon of the page it loaded when the button that opened it
    /// lent none.
    /// </summary>
    /// <remarks>
    /// The script is the core's, embedded into this plugin by the project file: an include reaches
    /// the pages of its own application only. The page names its icon through
    /// <see cref="WebFragment.PortalPageIconFragment"/>.
    /// </remarks>
    [Asset("/assets/js/kleenestar.core.modal.icon.js")]
    public sealed class IncludeModalIcon : IInclude
    {
    }
}
