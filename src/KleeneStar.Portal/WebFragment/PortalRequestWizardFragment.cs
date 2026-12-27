using KleeneStar.Portal.WebControl;
using KleeneStar.Core;
using KleeneStar.Core.WebPortal;
using KleeneStar.Core.WebControl;
using KleeneStar.Portal.WebManager;
using System.Linq;
using WebExpress.WebCore.WebUri;
using WebExpress.WebApp.WebControl;
using WebExpress.WebApp.WebData;
using WebExpress.WebApp.WebFragment;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebFragment
{
    /// <summary>
    /// The wizard for a new request: choose a service request from cards with a search, fill
    /// in the details, say who may see it. The details step is rendered by the server, since
    /// it depends on the choice. The submit creates the issue and opens its page.
    /// </summary>
    [Section<SectionContentPreferences>]
    [Scope<global::KleeneStar.Portal.WWW.NewRequest.Index>]
    public sealed class PortalRequestWizardFragment : FragmentControlDataWizard
    {
        private readonly IPortalManager _portalManager;

        private readonly ControlFormItemInputTile _portal = new()
        {
            Name = _ => "portal",
            Columns = _ => 2,
            Required = _ => true
        };

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The fragment context.</param>
        /// <param name="portalManager">The portal manager.</param>
        public PortalRequestWizardFragment(IFragmentContext fragmentContext, IPortalManager portalManager)
            : base(fragmentContext)
        {
            _portalManager = portalManager;

            SuccessAction = _ => TypeRestFormSuccess.FollowUri;
            Mode = _ => TypeRestFormMode.Add;
            FinishLabel = _ => "kleenestar.portal:create.submit";
            FinishIcon = _ => new IconPaperPlane();

            var portals = new ControlDataWizardPage("portal-step-portal")
            {
                Title = _ => "kleenestar.portal:create.step.portal",
                SummarySource = _ => "portal"
            };
            portals.Add(new PortalFormTitle(null, "kleenestar.portal:create.portal.title"), _portal);

            // what can be requested depends on the portal, so the step is rendered for it
            var choose = new ControlDataWizardPage("portal-step-choice")
            {
                Title = _ => "kleenestar.portal:create.step.choice",
                SummarySource = _ => "choice",
                Uri = _ => PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.RequestWizard.Index>()?.Add(new UriQuery("part", "choice"))
            };

            var details = new ControlDataWizardPage("portal-step-details")
            {
                Title = _ => "kleenestar.portal:create.step.details",
                SummarySource = _ => "title",
                Uri = _ => PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.RequestWizard.Index>()
            };

            var audience = new PresetInputSelection("portal-wizard-audience", "organization")
            {
                Name = _ => "audience",
                Label = _ => "kleenestar.portal:create.audience.label",
                StickySelection = _ => true
            };
            audience.Add
            (
                new ControlFormItemInputSelectionItem("organization") { Text = x => I18N.Translate(x, "kleenestar.portal:create.audience.organization"), Icon = _ => new IconUsers() },
                new ControlFormItemInputSelectionItem("participants") { Text = x => I18N.Translate(x, "kleenestar.portal:create.audience.participants"), Icon = _ => new IconLock() }
            );
            var visibility = new ControlDataWizardPage("portal-step-visibility")
            {
                Title = _ => "kleenestar.portal:create.step.visibility",
                SummarySource = _ => "audience"
            };
            visibility.Add(audience);

            Add(portals, choose, details, visibility);

            this.DataService<global::KleeneStar.Portal.WWW.Api._1_.Issues.Index>();
        }

        /// <summary>
        /// Renders the wizard with the cards the caller is offered.
        /// </summary>
        /// <param name="renderContext">The context in which the control is rendered.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>The node.</returns>
        public override IHtmlNode Render(IRenderControlContext renderContext, IVisualTreeControl visualTree)
        {
            var caller = CoreHub.SessionManager.GetCurrentIdentityId(renderContext.Request);

            foreach (var portal in _portalManager.GetVisiblePortals(caller))
            {
                var icon = portal.Icon;
                var card = new ControlTileCard(portal.Key)
                {
                    Header = _ => portal.Name,
                    Icon = icon is null ? null : (_ => icon)
                };
                card.Add(new ControlText() { Text = _ => ProseText.ToPlainText(portal.Description) ?? string.Empty });
                _portal.Add(card);
            }

            // blank requests and request forms belong to no portal
            var other = new ControlTileCard(RequestWizardChoices.NoPortal)
            {
                Header = x => I18N.Translate(x, "kleenestar.portal:create.portal.other")
            };
            other.Add(new ControlText() { Text = _ => I18N.Translate(renderContext, "kleenestar.portal:create.portal.other.hint") });
            _portal.Add(other);

            return base.Render(renderContext, visualTree);
        }
    }
}
