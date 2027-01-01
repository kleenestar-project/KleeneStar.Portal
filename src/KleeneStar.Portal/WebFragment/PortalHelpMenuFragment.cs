using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebUI.WebFragment;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WebFragment
{
    /// <summary>
    /// The help entry of the portal header.
    /// </summary>
    [Section<SectionAppHelpPrimary>]
    [Scope<IScopePortal>]
    [Cache]
    public sealed class PortalHelpMenuFragment : FragmentControlDropdownItemLink
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The fragment context.</param>
        public PortalHelpMenuFragment(IFragmentContext fragmentContext)
            : base(fragmentContext)
        {
            Text = _ => "kleenestar.portal:help.title";
            Icon = _ => new IconCircleQuestion();
            Uri = _ => PortalHub.GetUri<global::KleeneStar.Portal.WWW.Help.Index>();
        }
    }
}
