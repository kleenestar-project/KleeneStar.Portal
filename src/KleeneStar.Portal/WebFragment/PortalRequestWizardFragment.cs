using KleeneStar.Portal.WebControl;
using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Portal.WebManager;
using System.Linq;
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
    /// The wizard for a new request: say what the problem is, look at the articles that may solve
    /// it, choose a service request from cards with a search, fill in the details, say who may see
    /// it. The submit creates the issue and opens its page.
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
            portals.Add(_portal);

            // what can be requested depends on the portal, so the step behind it is rendered for it
            Add
            (
                RequestWizardSteps.AskProblem("kleenestar.portal:types.picker.title"),
                portals,
                RequestWizardSteps.ChooseRequest(),
                RequestWizardSteps.EnterDetails(),
                RequestWizardSteps.ChooseAudience()
            );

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
