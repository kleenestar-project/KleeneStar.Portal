using KleeneStar.Portal.WebControl;
using KleeneStar.Core;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebPage;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using System;
using System.Linq;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WWW.Services._portalkey_.Knowledge
{
    /// <summary>
    /// The knowledge base of a portal: a search over its articles.
    /// </summary>
    [WebIcon<IconBookOpen>]
    [Title("kleenestar.portal:knowledge.title")]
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
            var portal = _portalManager
                .GetVisiblePortals(CoreHub.SessionManager.GetCurrentIdentityId(renderContext.Request))
                .FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
            var panel = visualTree.Content.MainPanel;

            visualTree.Title = "kleenestar.portal:knowledge.title";

            if (portal is null || !_portalManager.HasKnowledge(portal.Key))
            {
                panel.Headline.Title = "kleenestar.portal:knowledge.title";
                panel.AddPrimary(new ControlText() { Text = _ => "kleenestar.portal:knowledge.not-found" });
                return;
            }

            ServicePortalHead.Add(visualTree, _portalManager, portal, articles: true);

            panel.AddPrimary
            (
                new ControlText()
                {
                    Text = _ => "kleenestar.portal:knowledge.description",
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary),
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Three)
                },
                new KnowledgeFeed(portal.Key)
            );
        }
    }
}
