using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebInclude;

namespace KleeneStar.Portal.WebInclude
{
    /// <summary>
    /// Closes the accessibility gaps of the framework's controls in the portal: keyboard
    /// operation, names, focus and contrast (WCAG 2.1 AA).
    /// </summary>
    /// <remarks>
    /// Script and stylesheet are the core's, embedded into this plugin by the project file: an
    /// include reaches the pages of its own application only. The texts come with
    /// <see cref="IncludeSecondFactor"/>.
    /// </remarks>
    [Asset("/assets/css/kleenestar.accessibility.css")]
    [Asset("/assets/js/kleenestar.core.accessibility.js")]
    public sealed class IncludeAccessibility : IInclude
    {
    }
}
