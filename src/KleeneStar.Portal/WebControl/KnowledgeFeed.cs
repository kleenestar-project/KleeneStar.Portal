using WebExpress.WebApp.WebControl;
using WebExpress.WebApp.WebData;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebCore.WebUri;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// The articles of a knowledge base, shown the way the start page of KleeneStar shows its news:
    /// one below the other, with a button that adds the next ones, and a search above them.
    /// </summary>
    /// <remarks>
    /// A feed only ever grows, so each search starts a new one from the template rendered here
    /// (<c>kleenestar.portal.knowledge.feed.js</c>).
    /// </remarks>
    internal sealed class KnowledgeFeed : Control
    {
        private readonly string _portalKey;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="portalKey">The portal the articles belong to.</param>
        public KnowledgeFeed(string portalKey)
            : base("portal-knowledge")
        {
            _portalKey = portalKey;
        }

        /// <summary>
        /// Renders the search and the template of the feed.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>The element.</returns>
        public override IHtmlNode Render(IRenderControlContext renderContext, IVisualTreeControl visualTree)
        {
            var endpoint = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Knowledge.Index>()?.Add(new UriQuery("portal", _portalKey));

            var search = new ControlSearch(Id + "-search")
            {
                Placeholder = _ => "kleenestar.portal:knowledge.search",
                Classes = ["mb-4"]
            };
            var feed = new ControlDataFeed(Id + "-feed")
            {
                PageSize = _ => global::KleeneStar.Portal.WWW.Api._1_.Knowledge.Index.PageSize,
                MoreLabel = _ => "kleenestar.portal:knowledge.more",
                EmptyText = _ => "kleenestar.portal:knowledge.empty",
                OpenLabel = _ => "kleenestar.portal:knowledge.open",
                ServiceFactory = _ => DataServiceDescriptor.QueryData(endpoint?.ToString())
            };

            return new HtmlElementTextContentDiv
            (
                search.Render(renderContext, visualTree),
                new HtmlElementTextContentP() { Class = "visually-hidden", Role = "status" },
                new HtmlElementWebFragmentsTemplate(feed.Render(renderContext, visualTree))
            )
            {
                Id = Id,
                Class = "wx-kleenestar-portal-knowledge"
            }
                .AddUserAttribute("data-found", I18N.Translate(renderContext, "kleenestar.portal:knowledge.found"));
        }
    }
}
