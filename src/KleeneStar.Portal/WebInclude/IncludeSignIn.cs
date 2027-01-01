using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebInclude;

namespace KleeneStar.Portal.WebInclude
{
    /// <summary>
    /// Offers the identity providers in the sign-in of the portal when the installation accepts no
    /// other.
    /// </summary>
    /// <remarks>
    /// The script is the core's, embedded into this plugin by the project file: an include reaches
    /// the pages of its own application only. Its texts come with <see cref="IncludeSecondFactor"/>.
    /// </remarks>
    [Asset("/assets/js/kleenestar.core.signin.js")]
    public sealed class IncludeSignIn : IInclude
    {
    }
}
