using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebFragment;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebFragment
{
    /// <summary>
    /// The portals the caller sees, each as a card with its icon and description.
    /// </summary>
    [Section<SectionContentPrimary>]
    [Scope<WWW.Index>]
    [Order(-5)]
    public sealed class PortalHomePortalsFragment : FragmentControlPanel
    {
        private readonly IPortalManager _portalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The context of the fragment.</param>
        /// <param name="portalManager">The portal manager.</param>
        public PortalHomePortalsFragment(IFragmentContext fragmentContext, IPortalManager portalManager)
            : base(fragmentContext)
        {
            _portalManager = portalManager;
        }

        /// <summary>
        /// Renders the cards for the caller.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>The cards, or null without a portal.</returns>
        public override IHtmlNode Render(IRenderControlContext renderContext, IVisualTreeControl visualTree)
        {
            var portals = _portalManager.GetVisiblePortals(CoreHub.SessionManager.GetCurrentIdentityId(renderContext.Request));

            if (portals.Count == 0)
            {
                return null;
            }

            var grid = new ControlPanel("portal-home-portals") { Classes = ["row", "g-3"] };

            foreach (var portal in portals)
            {
                var icon = portal.Icon;
                var uri = PortalHub.GetUri<WWW.Services._portalkey_.Index>()?.BindParameters(new PortalKeyParameter(portal.Key));
                var card = new ControlPanel("portal-" + portal.Key) { Classes = ["card", "h-100", "p-4", "position-relative", "shadow-sm"] };

                if (portal.Background?.Uri?.ToString() is { Length: > 0 } picture)
                {
                    // a veil of the page colour keeps the text readable on any picture, in every theme
                    card.Styles =
                    [
                        "background-image: linear-gradient(color-mix(in srgb, var(--wx-body-bg) 72%, transparent), var(--wx-body-bg) 92%), "
                            + $"url('{picture.Replace("'", "%27")}');",
                        "background-size: cover;",
                        "background-position: center;"
                    ];
                }

                if (icon is not null)
                {
                    card.Add(new ControlPanel(null, new ControlIcon() { Icon = _ => icon }) { Classes = ["fs-1", "mb-2"] });
                }

                card.Add
                (
                    // the stretched link makes the whole card open the portal
                    new ControlLink() { Text = _ => portal.Name, Uri = _ => uri, Classes = ["stretched-link", "fs-5", "fw-semibold", "text-decoration-none"] },
                    new ControlText()
                    {
                        Text = _ => ProseText.ToPlainText(portal.Description) ?? string.Empty,
                        TextColor = _ => new PropertyColorText(TypeColorText.Secondary)
                    }
                );

                grid.Add(new ControlPanel(null, card) { Classes = ["col-12", "col-md-6", "col-xl-4"] });
            }

            var section = new ControlPanel(null,
                new ControlText() { Text = _ => "kleenestar.portal:home.portals.heading", TextColor = _ => new PropertyColorText(TypeColorText.Secondary) },
                grid)
            {
                Classes = ["mb-4", "px-2"]
            };

            return section.Render(renderContext, visualTree);
        }
    }
}
