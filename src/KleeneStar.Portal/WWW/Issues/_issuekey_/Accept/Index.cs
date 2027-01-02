using KleeneStar.Portal.WebPage;
using KleeneStar.Core.WebPortal;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WWW.Issues._issuekey_.Accept
{
    /// <summary>
    /// Accept-resolution page — the confirmation view that closes an issue whose
    /// service team has proposed a resolution. Idempotent (concept §API: repeated
    /// calls have no further effect on a closed issue).
    /// </summary>
    /// <remarks>
    /// The page lives at <c>/portal/issues/{key}/accept</c>; the concept document
    /// abbreviates the path to <c>/t/{key}/accept</c>.
    /// </remarks>
    [WebIcon<IconCheck>]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
        /// <summary>Resource key for the headline.</summary>
        public const string HeadlineResource = "kleenestar.portal:accept.headline";

        /// <summary>Resource key for the description.</summary>
        public const string DescriptionResource = "kleenestar.portal:accept.description";

        /// <summary>Resource key for the not-found message.</summary>
        public const string NotFoundResource = "kleenestar.portal:accept.not-found";

        /// <summary>Resource key for the conflict message shown when no resolution is pending.</summary>
        public const string ConflictResource = "kleenestar.portal:accept.conflict";

        /// <summary>Resource key for the idempotent message when the issue is already closed.</summary>
        public const string AlreadyClosedResource = "kleenestar.portal:accept.already-closed";

        /// <summary>Resource key for the cancel button.</summary>
        public const string CancelResource = "kleenestar.portal:accept.cancel";

        private readonly IPortalManager _portalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="portalManager">The portal manager.</param>
        public Index(IPortalManager portalManager)
        {
            _portalManager = portalManager;
        }

        /// <summary>
        /// Processing of the resource.
        /// </summary>
        /// <param name="renderContext">The context for rendering the page.</param>
        /// <param name="visualTree">The visual tree of the web application.</param>
        public void Process(IRenderContext renderContext, VisualTreePortal visualTree)
        {
            var keyParameter = renderContext.Request.GetParameter<IssueKeyParameter>();
            var issue = _portalManager.GetIssue(keyParameter?.Value);
            var action = _portalManager.GetCapabilities(keyParameter?.Value).Accept;

            visualTree.Title = action?.Name ?? HeadlineResource;

            // what the workflow does not offer cannot be confirmed: an issue that is not known,
            // one that is closed already, and one without a result
            if (issue is null || action is null)
            {
                var message = issue is null ? NotFoundResource : issue.PortalState == PortalIssueState.Closed ? AlreadyClosedResource : ConflictResource;

                visualTree.Content.MainPanel.AddPrimary(new ControlText()
                {
                    Text = _ => message,
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary)
                });
                return;
            }

            var form = PortalDataForm.Create
            (
                "portal-accept-form",
                PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Issues._issuekey_.Accept>()?.BindParameters(new IssueKeyParameter(keyParameter?.Value))?.ToString()
            );

            form.Add(new PortalFormTitle(action.Name));

            // a dialog takes over the form alone, so what the reader is told belongs into it
            form.Add(new ControlFormItemStaticText() { Text = _ => I18N.Translate(renderContext.Request, DescriptionResource, action.State) });
            form.AddPrimaryButton(new ControlFormItemButtonSubmit() { Text = _ => action.Name, Icon = _ => new IconCheck() });
            visualTree.Content.MainPanel.AddPrimary(form);
        }
    }
}
