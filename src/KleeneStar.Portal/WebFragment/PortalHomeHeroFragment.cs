using KleeneStar.Core;
using KleeneStar.Portal.WebControl;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebScope;
using System.Linq;
using WebExpress.WebApp.WebControl;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebCore.WebIcon;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebFragment;
using WebExpress.WebUI.WebIcon;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebFragment
{
    /// <summary>
    /// The head of the portal's start page: a greeting, the ways to start and how the
    /// caller's requests stand.
    /// </summary>
    [Section<SectionContentPrimary>]
    [Scope<WWW.Index>]
    [Order(-10)]
    public sealed class PortalHomeHeroFragment : FragmentControlPanel
    {
        private readonly IPortalManager _portalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The context of the fragment.</param>
        /// <param name="portalManager">The portal manager.</param>
        public PortalHomeHeroFragment(IFragmentContext fragmentContext, IPortalManager portalManager)
            : base(fragmentContext)
        {
            _portalManager = portalManager;
        }

        /// <summary>
        /// Renders the head for the caller.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>The head.</returns>
        public override IHtmlNode Render(IRenderControlContext renderContext, IVisualTreeControl visualTree)
        {
            var name = _portalManager.CurrentUser?.Name;
            var heading = name is null
                ? I18N.Translate(renderContext, "kleenestar.portal:home.headline")
                : I18N.Translate(renderContext, "kleenestar.portal:home.headline.with-name", name);
            var mine = _portalManager.GetIssues(IssueScope.Mine);
            var waiting = mine.Count(x => x.PortalState == PortalIssueState.Resolved);
            var open = mine.Count(x => x.PortalState is not (PortalIssueState.Resolved or PortalIssueState.Closed));

            var hero = new ControlPanel("portal-hero")
            {
                Classes = ["p-4", "p-md-5", "mb-4", "rounded-3", "bg-body-tertiary", "border"]
            };

            hero.Add
            (
                new ControlText() { Text = _ => heading, Classes = ["display-6", "fw-semibold"] },
                new ControlText() { Text = _ => "kleenestar.portal:home.lede", Classes = ["fs-5", "text-secondary", "mb-4"] },
                new ControlPanel
                (
                    null,
                    PortalNewRequestButton.Create("portal-hero-new", "kleenestar.portal:home.action.new"),
                    Button("portal-hero-mine", "kleenestar.portal:home.action.mine", new IconClipboardList(), TypeColorButton.Secondary, PortalHub.GetUri<WWW.Mine.Index>()),
                    Button("portal-hero-help", "kleenestar.portal:home.action.help", new IconCircleQuestion(), TypeColorButton.Light, PortalHub.GetUri<WWW.Help.Index>())
                )
                {
                    Classes = ["d-flex", "flex-wrap", "gap-2"]
                }
            );

            if (mine.Count > 0)
            {
                hero.Add(new ControlPanel
                (
                    null,
                    Figure(renderContext, "portal-figure-open", open, "kleenestar.portal:home.figure.open"),
                    Figure(renderContext, "portal-figure-waiting", waiting, "kleenestar.portal:home.figure.waiting")
                )
                {
                    Classes = ["d-flex", "flex-wrap", "gap-4", "mt-4"]
                });
            }

            return hero.Render(renderContext, visualTree);
        }

        private static ControlButtonLink Button(string id, string text, IIcon icon, TypeColorButton color, WebExpress.WebCore.WebUri.IUri uri)
        {
            return new ControlButtonLink(id)
            {
                Text = _ => text,
                Icon = _ => icon,
                BackgroundColor = _ => new PropertyColorButton(color),
                Uri = _ => uri
            };
        }

        private static ControlLink Figure(IRenderControlContext renderContext, string id, int count, string key)
        {
            var text = $"{count} {I18N.Translate(renderContext, key)}";

            return new ControlLink(id)
            {
                Text = _ => text,
                Uri = _ => PortalHub.GetUri<WWW.Mine.Index>()
            };
        }
    }
}
