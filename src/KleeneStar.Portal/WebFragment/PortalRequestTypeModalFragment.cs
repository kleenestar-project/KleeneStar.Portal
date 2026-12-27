using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebFragment;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WebFragment
{
    /// <summary>
    /// The template picker dialog the request type cards of the home page open.
    /// </summary>
    [Section<SectionBodySecondary>]
    [Scope<global::KleeneStar.Portal.WWW.Index>]
    [Cache]
    public sealed class PortalRequestTypeModalFragment : ControlModalRemotePage, IFragmentControl<ControlModalRemotePage>
    {
        /// <summary>
        /// Gets the context of the fragment.
        /// </summary>
        public IFragmentContext FragmentContext { get; }

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The context of the fragment.</param>
        public PortalRequestTypeModalFragment(IFragmentContext fragmentContext)
            : base("modal-request-type")
        {
            FragmentContext = fragmentContext;
            Header = _ => "kleenestar.portal:types.picker.title";
            Selector = _ => "#portal-type-picker";
            Icon = _ => new IconPlus();
            Size = _ => TypeModalSize.Large;
        }
    }
}
