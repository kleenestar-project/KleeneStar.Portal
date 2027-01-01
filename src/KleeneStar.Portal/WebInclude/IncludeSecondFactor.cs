using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebInclude;

namespace KleeneStar.Portal.WebInclude
{
    /// <summary>
    /// Adds the question for the second factor to the sign-in of the portal.
    /// </summary>
    /// <remarks>
    /// The portal signs in at the core's endpoint, so script, texts and style are the core's,
    /// embedded into this plugin by the project file: an include reaches the pages of its own
    /// application only.
    /// </remarks>
    [Asset("/assets/css/kleenestar.secondfactor.css")]
    [Asset("/assets/js/i18n/core/en.js")]
    [Asset("/assets/js/i18n/core/de.js")]
    [Asset("/assets/js/kleenestar.core.secondfactor.dialog.js")]
    [Asset("/assets/js/kleenestar.core.secondfactor.js")]
    public sealed class IncludeSecondFactor : IInclude
    {
    }
}
