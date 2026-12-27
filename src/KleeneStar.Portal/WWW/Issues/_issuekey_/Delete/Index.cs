using KleeneStar.Core.WebPortal;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebPage;
using KleeneStar.Portal.WebParameter;
using WebExpress.WebApp.WebControl;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebScope;
using System;
using System.Linq;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.Internationalization;

namespace KleeneStar.Portal.WWW.Issues._issuekey_.Delete
{
    /// <summary>
    /// The dialog that asks before a requester deletes their issue.
    /// </summary>
    [WebIcon<IssueIcon>]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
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
        /// Renders the confirmation.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        public void Process(IRenderContext renderContext, VisualTreePortal visualTree)
        {
            var key = renderContext.Request.GetParameter<IssueKeyParameter>()?.Value;
            var issue = _portalManager.GetIssue(key);

            visualTree.Title = "kleenestar.portal:delete.headline";

            if (issue is null || !_portalManager.GetCapabilities(issue.Key).CanDelete)
            {
                visualTree.Content.MainPanel.AddPrimary(new ControlText()
                {
                    Text = _ => "kleenestar.portal:delete.not-allowed"
                });

                return;
            }

            var form = PortalDataForm.Create
            (
                "portal-delete-form",
                PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Issues._issuekey_.Delete>()?.BindParameters(new IssueKeyParameter(issue.Key))?.ToString(),
                TypeRestFormSuccess.FollowUri
            );

            form.Add(new PortalFormTitle(null, "kleenestar.portal:delete.headline"));
            form.Add(new ControlFormItemStaticText() { Text = _ => $"{issue.Key} · {issue.Title}" });
            form.Add(new ControlFormItemStaticText() { Text = _ => "kleenestar.portal:delete.description" });
            form.AddPrimaryButton(new ControlFormItemButtonSubmit()
            {
                Text = _ => "kleenestar.portal:delete.submit",
                Icon = _ => new IconTrash(),
                Color = _ => new PropertyColorButton(TypeColorButton.Danger)
            });

            visualTree.Content.MainPanel.AddPrimary(form);
        }
    }
}
