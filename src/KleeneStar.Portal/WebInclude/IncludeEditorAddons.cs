using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebInclude;

namespace KleeneStar.Portal.WebInclude
{
    /// <summary>
    /// Shows the add-ons of a text in the portal: one whose plugin does not draw it here by the picture or
    /// the formula it has stored.
    /// </summary>
    /// <remarks>
    /// Scripts and style are the core's, embedded into this plugin by the project file: an include
    /// reaches the pages of its own application only. The add-ons of the core itself are not among
    /// them, they read from endpoints the portal does not have. A plugin that names the portal's
    /// application as well as the core's draws its add-ons here itself, with the same helpers
    /// (<c>common.js</c>). The texts come with <see cref="IncludeSecondFactor"/>.
    /// </remarks>
    [Asset("/assets/css/kleenestar.addon.css")]
    [Asset("/assets/js/editor/addons/common.js")]
    [Asset("/assets/js/editor/addons/missing.js")]
    public sealed class IncludeEditorAddons : IInclude
    {
    }
}
