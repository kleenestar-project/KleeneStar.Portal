using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebFragment;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;

namespace KleeneStar.Portal.WebFragment
{
    /// <summary>
    /// The dialog the portal's actions load their form into: accepting or rejecting a
    /// resolution, sharing, visibility and the maintenance of service requests.
    /// </summary>
    [Section<SectionBodySecondary>]
    [Scope<IScopePortal>]
    [Cache]
    public sealed class PortalModalFormFragment : FragmentControlModalRemoteForm
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The context of the fragment.</param>
        public PortalModalFormFragment(IFragmentContext fragmentContext)
            : base(fragmentContext, "modal-form")
        {
        }
    }
}
