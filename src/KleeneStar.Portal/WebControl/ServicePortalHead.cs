using KleeneStar.Core.WebControl;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebPage;
using KleeneStar.Portal.WebParameter;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// The head the views of a service portal share: its name, its description and, when it has a
    /// knowledge base, the tabs that lead from its requests to its articles.
    /// </summary>
    /// <remarks>
    /// Each tab is a page of its own, so it keeps its address and loads only its own view.
    /// </remarks>
    internal static class ServicePortalHead
    {
        /// <summary>
        /// Adds the head to a page.
        /// </summary>
        /// <param name="visualTree">The visual tree of the page.</param>
        /// <param name="manager">The portal manager.</param>
        /// <param name="portal">The portal, one the caller sees.</param>
        /// <param name="articles">Whether the page shows the articles rather than the requests.</param>
        public static void Add(VisualTreePortal visualTree, IPortalManager manager, ServicePortal portal, bool articles)
        {
            var panel = visualTree.Content.MainPanel;

            panel.Headline.Title = portal.Name;

            if (!ProseText.IsEmpty(portal.Description))
            {
                panel.AddPrimary(new ControlContent()
                {
                    Content = _ => ObjectReferences.ToLinks(ProseText.ToDocument(portal.Description)),
                    Format = _ => TypeFormatContent.RichText
                });
            }

            // one tab alone is no choice
            if (!manager.HasKnowledge(portal.Key))
            {
                return;
            }

            var parameter = new PortalKeyParameter(portal.Key);
            var requestsUri = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Services._portalkey_.Index>()?.BindParameters(parameter);
            var articlesUri = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Services._portalkey_.Knowledge.Index>()?.BindParameters(parameter);

            panel.AddPrimary(new ControlNavigation
            (
                "portal-tabs",
                new ControlNavigationItemLink("portal-tab-requests")
                {
                    Text = _ => "kleenestar.portal:portals.requests",
                    Icon = _ => new IconPaperPlane(),
                    Uri = _ => requestsUri,
                    Active = _ => articles ? TypeActive.None : TypeActive.Active
                },
                new ControlNavigationItemLink("portal-tab-knowledge")
                {
                    Text = _ => "kleenestar.portal:knowledge.title",
                    Icon = _ => new IconBookOpen(),
                    Uri = _ => articlesUri,
                    Active = _ => articles ? TypeActive.Active : TypeActive.None
                }
            )
            {
                Layout = _ => TypeLayoutTab.Underline,
                // without a role the page indents the entries as a list in running text
                Role = _ => "list",
                Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.Three)
            });
        }
    }
}
