using KleeneStar.Core;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebParameter;
using System.Globalization;
using WebExpress.WebApp.WebControl;
using WebExpress.WebApp.WebData;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebFragment;
using WebExpress.WebUI.WebIcon;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebFragment
{
    /// <summary>
    /// The comments at the foot of a request, folded like those of an object on the operator
    /// side: the thread, and the editor for a new comment.
    /// </summary>
    [Section<SectionContentSecondary>]
    [Scope<global::KleeneStar.Portal.WWW.Issues._issuekey_.Index>]
    [Scope<global::KleeneStar.Portal.WWW.Issues._issuekey_.Preview.Index>]
    [Order(int.MaxValue)]
    public sealed class PortalCommentDockFragment : FragmentControlPanel
    {
        private readonly IPortalManager _portalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The context of the fragment.</param>
        /// <param name="portalManager">The portal manager.</param>
        public PortalCommentDockFragment(IFragmentContext fragmentContext, IPortalManager portalManager)
            : base(fragmentContext)
        {
            _portalManager = portalManager;
        }

        /// <summary>
        /// Renders the comments of the request.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>The dock, or null when there is no request to show.</returns>
        public override IHtmlNode Render(IRenderControlContext renderContext, IVisualTreeControl visualTree)
        {
            var key = renderContext?.Request?.GetParameter<IssueKeyParameter>()?.Value;
            var conversation = _portalManager.GetThread(key);

            if (conversation is null)
            {
                return null;
            }

            var endpoint = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Issues._issuekey_.Conversation>()?
                .BindParameters(new IssueKeyParameter(key))?
                .ToString();
            var name = CoreHub.IdentityManager.GetIdentity(conversation.CallerId)?.Name ?? string.Empty;
            var count = conversation.Count.ToString(CultureInfo.InvariantCulture);

            var thread = new ControlSection("object-comments-section")
            {
                Header = _ => "kleenestar.portal:issue.comments.heading",
                HeaderIcon = _ => new IconComments(),
                Expanded = _ => false,
                Layout = _ => TypeLayoutSection.Rule,
                Badge = _ => count
            };
            thread.Add(new ControlDataComment("object-comments")
            {
                ServiceFactory = _ => DataServiceDescriptor.QueryData(endpoint),
                CurrentUser = _ => name
            });

            var composer = new ControlSection("object-comment-composer-section")
            {
                Header = _ => "kleenestar.portal:issue.comments.add",
                HeaderIcon = _ => new IconPenToSquare(),
                Expanded = _ => false,
                Layout = _ => TypeLayoutSection.Rule
            };
            composer.Add(new ControlDataCommentComposer("object-comment-composer")
            {
                Expanded = _ => true,
                Classes = ["ks-comment-composer-open"],
                Placeholder = context => I18N.Translate(context, "kleenestar.portal:issue.comments.placeholder"),
                ServiceFactory = _ => DataServiceDescriptor.QueryData(endpoint),
                CurrentUser = _ => name,
                DefaultCategory = _ => CommentVisibilityExtensions.PublicToken
            });

            var dock = new ControlPanel("object-comment-dock")
            {
                Classes = ["ks-comment-dock"]
            };
            dock.Add(thread, composer);

            return dock.Render(renderContext, visualTree);
        }
    }
}
