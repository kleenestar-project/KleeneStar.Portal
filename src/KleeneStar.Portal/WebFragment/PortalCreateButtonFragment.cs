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
    /// The create button of the portal header: it opens the wizard for a new request.
    /// </summary>
    [Section<SectionAppQuickcreatePreferences>]
    [Condition<global::WebExpress.WebApp.WebCondition.ConditionLogin>]
    [Scope<IScopePortal>]
    [Cache]
    public sealed class PortalCreateButtonFragment : FragmentControlSplitButtonItemLink
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The fragment context.</param>
        public PortalCreateButtonFragment(IFragmentContext fragmentContext)
            : base(fragmentContext)
        {
            Text = _ => "kleenestar.portal:create.label";
            Icon = _ => new IconPlus();
            Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.Two);
            BackgroundColor = _ => new PropertyColorBackground(TypeColorBackground.Highlight);
            PrimaryAction = _ => new ActionModal
            (
                "modal-form",
                PortalHub.GetUri<global::KleeneStar.Portal.WWW.NewRequest.Index>(),
                TypeModalSize.ExtraLarge
            );
        }
    }
}
