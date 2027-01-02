using KleeneStar.Portal.WebPage;
using KleeneStar.Core.WebPortal;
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

namespace KleeneStar.Portal.WWW.Issues._issuekey_.Reject
{
    /// <summary>
    /// Reject-resolution page — the form that returns the issue to
    /// <see cref="PortalIssueState.InProgress"/> with a mandatory rejection reason.
    /// </summary>
    /// <remarks>
    /// The page lives at <c>/portal/issues/{key}/reject</c>; the concept document
    /// abbreviates the path to <c>/t/{key}/reject</c>.
    /// </remarks>
    [WebIcon<IconBan>]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
        /// <summary>Resource key for the headline.</summary>
        public const string HeadlineResource = "kleenestar.portal:reject.headline";

        /// <summary>Resource key for the description.</summary>
        public const string DescriptionResource = "kleenestar.portal:reject.description";

        /// <summary>Resource key for the reason input label.</summary>
        public const string ReasonLabelResource = "kleenestar.portal:reject.reason.label";

        /// <summary>Resource key for the not-found message.</summary>
        public const string NotFoundResource = "kleenestar.portal:reject.not-found";

        /// <summary>Resource key for the conflict message shown when no resolution is pending.</summary>
        public const string ConflictResource = "kleenestar.portal:reject.conflict";

        /// <summary>Resource key for the cancel button.</summary>
        public const string CancelResource = "kleenestar.portal:reject.cancel";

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
            var action = _portalManager.GetCapabilities(keyParameter?.Value).Reject;

            visualTree.Title = action?.Name ?? HeadlineResource;

            if (issue is null || action is null)
            {
                var message = issue is null ? NotFoundResource : ConflictResource;

                visualTree.Content.MainPanel.AddPrimary(new ControlText()
                {
                    Text = _ => message,
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary)
                });
                return;
            }

            var form = PortalDataForm.Create
            (
                "portal-reject-form",
                PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Issues._issuekey_.Reject>()?.BindParameters(new IssueKeyParameter(keyParameter?.Value))?.ToString()
            );

            form.Add(new PortalFormTitle(action.Name));

            form.Add(new ControlFormItemStaticText() { Text = _ => I18N.Translate(renderContext.Request, DescriptionResource, action.State) });
            form.Add(new ControlFormItemInputText("portal-reject-reason")
            {
                Name = _ => "reason",
                Label = _ => ReasonLabelResource,
                Format = _ => TypeEditTextFormat.Multiline,
                Rows = _ => 3,
                Required = _ => true
            });
            form.AddPrimaryButton(new ControlFormItemButtonSubmit() { Text = _ => action.Name, Icon = _ => new IconTriangleExclamation() });
            visualTree.Content.MainPanel.AddPrimary(form);
        }
    }
}
