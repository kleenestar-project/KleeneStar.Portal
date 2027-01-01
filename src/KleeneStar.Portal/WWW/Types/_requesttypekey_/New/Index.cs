using KleeneStar.Portal.WebPage;
using KleeneStar.Core;
using KleeneStar.Core.WebPortal;
using KleeneStar.Core.WebControl;
using KleeneStar.Model.Entities;
using WebExpress.WebApp.WebControl;
using KleeneStar.Portal.WebAttribute;
using KleeneStar.Portal.WebControl;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using System;
using System.Linq;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WWW.Types._requesttypekey_.New
{
    /// <summary>
    /// The page of a request that was already chosen, by a card for example: what the problem is,
    /// the articles that may solve it, the details and who may see the request. It goes through the
    /// steps of the wizard (<see cref="RequestWizardSteps"/>) without the two that choose.
    /// </summary>
    [WebIcon<RequestTypeIcon>]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
        /// <summary>Resource key for the request-type unavailable message.</summary>
        public const string NotAvailableResource = "kleenestar.portal:create.unavailable";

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
            Render(renderContext, visualTree, _portalManager, templateKey: null);
        }

        /// <summary>
        /// Renders the create form of a request type, opened on a template if one is named.
        /// </summary>
        /// <param name="renderContext">The context for rendering the page.</param>
        /// <param name="visualTree">The visual tree of the web application.</param>
        /// <param name="portalManager">The portal manager.</param>
        /// <param name="templateKey">The template, or <see langword="null"/> for a blank request.</param>
        internal static void Render(IRenderContext renderContext, VisualTreePortal visualTree, IPortalManager portalManager, string templateKey)
        {
            var keyParameter = renderContext.Request.GetParameter<RequestTypeKeyParameter>();
            var requestType = portalManager.GetRequestType(keyParameter?.Value);

            visualTree.Title = requestType?.Title ?? keyParameter?.Value;

            if (requestType is null)
            {
                visualTree.Content.MainPanel.Headline.Title = keyParameter?.Value;

                visualTree.Content.MainPanel.AddPrimary(new ControlText()
                {
                    Text = _ => NotAvailableResource,
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary)
                });
                return;
            }

            var template = string.IsNullOrWhiteSpace(templateKey)
                ? null
                : requestType.Templates.FirstOrDefault(t =>
                    string.Equals(t.Key, templateKey, StringComparison.OrdinalIgnoreCase));

            if (template is not null)
            {
                if (!ProseText.IsEmpty(template.Description))
                {
                    visualTree.Content.MainPanel.AddPrimary(new ControlText()
                    {
                        Text = _ => ProseText.ToPlainText(template.Description),
                        TextColor = _ => new PropertyColorText(TypeColorText.Secondary),
                        Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Three, PropertySpacing.Space.None)
                    });
                }
            }

            // the card made the choice the wizard asks for, so its steps are left out
            var choice = $"{requestType.Key}:{template?.Key}";
            var wizard = new ControlDataWizard("portal-create-issue-form")
            {
                Mode = _ => TypeRestFormMode.Add,
                SuccessAction = _ => TypeRestFormSuccess.FollowUri,
                FinishLabel = _ => "kleenestar.portal:create.submit",
                FinishIcon = _ => new IconPaperPlane()
            };

            wizard.DataService<global::KleeneStar.Portal.WWW.Api._1_.Issues.Index>();
            wizard.Add
            (
                RequestWizardSteps.AskProblem
                (
                    template?.Title ?? requestType.Title,
                    new PresetHiddenInput("portal-create-choice") { Name = _ => "choice", Value = _ => choice }
                ),
                RequestWizardSteps.EnterDetails(),
                RequestWizardSteps.ChooseAudience()
            );

            visualTree.Content.MainPanel.AddPrimary(wizard);
        }
    }
}
