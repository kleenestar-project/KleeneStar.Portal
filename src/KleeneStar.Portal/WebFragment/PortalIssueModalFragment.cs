using KleeneStar.Core.WebParameter;
using KleeneStar.Portal.WebParameter;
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
    /// The dialog the lists of the portal open an issue in.
    /// </summary>
    [Section<SectionBodySecondary>]
    [Scope<IScopePortal>]
    [Cache]
    public sealed class PortalIssueModalFragment : ControlModalRemotePage, IFragmentControl<ControlModalRemotePage>
    {
        /// <summary>
        /// The id of the dialog.
        /// </summary>
        public const string ModalId = "portal-issue-modal";

        /// <summary>
        /// Gets the context of the fragment.
        /// </summary>
        public IFragmentContext FragmentContext { get; }

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The context of the fragment.</param>
        public PortalIssueModalFragment(IFragmentContext fragmentContext)
            : base(ModalId)
        {
            FragmentContext = fragmentContext;
            Selector = _ => "#wx-content-main";
            Size = _ => TypeModalSize.ExtraLarge;
        }

        /// <summary>
        /// Returns the action that opens an issue in the dialog.
        /// </summary>
        /// <param name="issueKey">The key of the issue.</param>
        /// <returns>The action.</returns>
        public static ActionModal Open(string issueKey)
        {
            return new ActionModal
            (
                ModalId,
                PortalHub.GetUri<global::KleeneStar.Portal.WWW.Issues._issuekey_.Preview.Index>()?.BindParameters(new IssueKeyParameter(issueKey)),
                TypeModalSize.ExtraLarge
            );
        }
    }
}
