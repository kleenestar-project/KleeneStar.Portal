using KleeneStar.Portal.WebPage;
using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Portal.WebAttribute;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using System;
using System.Linq;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;

namespace KleeneStar.Portal.WWW.Services._portalkey_
{
    /// <summary>
    /// A service portal: its icon, description and service requests.
    /// </summary>
    [WebIcon<RequestTypeIcon>]
    [PortalKeySegment]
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
        /// Builds the page.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        public void Process(IRenderContext renderContext, VisualTreePortal visualTree)
        {
            var key = renderContext.Request.GetParameter<PortalKeyParameter>()?.Value;
            var caller = CoreHub.SessionManager.GetCurrentIdentityId(renderContext.Request);

            // a portal the caller does not see does not exist for them
            var portal = _portalManager.GetVisiblePortals(caller)
                .FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
            var panel = visualTree.Content.MainPanel;

            if (portal is null)
            {
                visualTree.Title = "kleenestar.portal:portals.not-found";
                panel.AddPrimary(new ControlText() { Text = _ => "kleenestar.portal:portals.not-found" });
                return;
            }

            visualTree.Title = portal.Name;
            panel.Headline.Title = portal.Name;

            if (!ProseText.IsEmpty(portal.Description))
            {
                panel.AddPrimary(new ControlContent()
                {
                    Content = _ => ObjectReferences.ToLinks(ProseText.ToDocument(portal.Description)),
                    Format = _ => TypeFormatContent.RichText
                });
            }

            panel.AddPrimary(RequestTemplatePicker.Create(portalKey: portal.Key));
        }
    }
}
