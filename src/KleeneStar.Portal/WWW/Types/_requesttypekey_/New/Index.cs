using KleeneStar.Core.WebControl;
using KleeneStar.Portal.WebAttribute;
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
    /// Create-issue form — the page that gathers the title, details, and urgency
    /// for a new issue and submits it through the portal's JSON REST endpoint.
    /// Mirrors the "Create Issue (Modal)" mockup in <c>kleenestar.portal.md</c>.
    /// </summary>
    [WebIcon<RequestTypeIcon>]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreeWebApp>, IScopePortal
    {
        /// <summary>Resource key for the title input label.</summary>
        public const string TitleLabelResource = "kleenestar.portal:create.title.label";

        /// <summary>Resource key for the description input label.</summary>
        public const string DescriptionLabelResource = "kleenestar.portal:create.description.label";

        /// <summary>Resource key for the urgency input label.</summary>
        public const string UrgencyLabelResource = "kleenestar.portal:create.urgency.label";

        /// <summary>Resource key for the submit button.</summary>
        public const string SubmitResource = "kleenestar.portal:create.submit";

        /// <summary>Resource key for the cancel button.</summary>
        public const string CancelResource = "kleenestar.portal:create.cancel";

        /// <summary>Resource key for the request-type unavailable message.</summary>
        public const string NotAvailableResource = "kleenestar.portal:create.unavailable";

        /// <summary>Resource key for the audience input label.</summary>
        public const string AudienceLabelResource = "kleenestar.portal:create.audience.label";

        /// <summary>Resource key for the audience of the whole organization.</summary>
        public const string AudienceOrganizationResource = "kleenestar.portal:create.audience.organization";

        /// <summary>Resource key for the audience of the participants only.</summary>
        public const string AudienceParticipantsResource = "kleenestar.portal:create.audience.participants";

        /// <summary>Resource key for the priority label pattern (P1..P4); takes the level.</summary>
        public const string PriorityPrefixResource = "kleenestar.portal:create.priority";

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
        public void Process(IRenderContext renderContext, VisualTreeWebApp visualTree)
        {
            var keyParameter = renderContext.Request.GetParameter<RequestTypeKeyParameter>();
            var requestType = _portalManager.GetRequestType(keyParameter?.Value);

            visualTree.Title = requestType?.Title ?? keyParameter?.Value;
            visualTree.Content.MainPanel.Headline.Title = requestType?.Title ?? keyParameter?.Value;

            if (requestType is null)
            {
                visualTree.Content.MainPanel.AddPrimary(new ControlText()
                {
                    Text = _ => NotAvailableResource,
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary)
                });
                return;
            }

            // optional ?template=… query parameter names the template to prefill;
            // the template only contributes its description to the issue body, see
            // PortalManager.CreateIssue.
            var templateKey = renderContext.Request.GetParameter("template")?.Value;
            var template = string.IsNullOrWhiteSpace(templateKey)
                ? null
                : requestType.Templates.FirstOrDefault(t =>
                    string.Equals(t.Key, templateKey, StringComparison.OrdinalIgnoreCase));

            if (template is not null)
            {
                visualTree.Content.MainPanel.AddPrimary(new ControlText()
                {
                    Text = _ => template.Title,
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary)
                });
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

            // the create form posts to the JSON REST endpoint of the portal; the
            // control renders the standard layout (label, input, validation, submit).
            var form = new ControlModalForm("portal-create-issue-form")
            {
                Icon = _ => new IconPlus(),
                Uri = _ => PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Issues.Index>()
            };

            form.Add(new ControlFormItemInputText("title")
            {
                Label = _ => TitleLabelResource,
                Required = _ => true
            });
            form.Add(new ControlFormItemInputText("description")
            {
                Label = _ => DescriptionLabelResource,
                Required = _ => false
            });

            var urgency = new PresetInputSelection("priority", "P1")
            {
                Label = _ => UrgencyLabelResource,
                StickySelection = _ => true
            };
            // the label is resolved and formatted here rather than composed from the key:
            // appending the level to the key produced a string no resource matched, so the
            // combo listed the raw "kleenestar.portal:create.priority 1" to the customer.
            string Priority(int level) => I18N.Translate(renderContext, PriorityPrefixResource, level);

            urgency.Add
            (
                new ControlFormItemInputSelectionItem("P1") { Text = _ => Priority(1) },
                new ControlFormItemInputSelectionItem("P2") { Text = _ => Priority(2) },
                new ControlFormItemInputSelectionItem("P3") { Text = _ => Priority(3) },
                new ControlFormItemInputSelectionItem("P4") { Text = _ => Priority(4) }
            );
            form.Add(urgency);

            // a request about a person - a dismissal, a complaint, a salary question - must not
            // be shown to the whole organization; the requester decides when submitting and
            // can change it later on the visibility page
            var audience = new PresetInputSelection("audience", "organization")
            {
                Label = _ => AudienceLabelResource,
                StickySelection = _ => true
            };

            audience.Add
            (
                new ControlFormItemInputSelectionItem("organization") { Text = _ => I18N.Translate(renderContext, AudienceOrganizationResource) },
                new ControlFormItemInputSelectionItem("participants") { Text = _ => I18N.Translate(renderContext, AudienceParticipantsResource) }
            );
            form.Add(audience);

            // the endpoint is the request type's own address only by convention of this page;
            // the payload has to say which request type and template it is for
            form.Add(new PresetHiddenInput("portal-create-request-type")
            {
                Name = _ => "requestTypeKey",
                Value = _ => requestType.Key
            });
            form.Add(new PresetHiddenInput("portal-create-template")
            {
                Name = _ => "templateKey",
                Value = _ => template?.Key ?? string.Empty
            });

            form.AddPrimaryButton(new ControlFormItemButtonSubmit() { Text = _ => SubmitResource, Icon = _ => new IconPaperPlane() });
            form.AddPrimaryButton(new ControlFormItemButton() { Text = _ => CancelResource, Icon = _ => new IconXmark() });

            visualTree.Content.MainPanel.AddPrimary(form);
        }
    }
}
