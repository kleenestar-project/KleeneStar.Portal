using KleeneStar.Portal.WebPage;
using KleeneStar.Core.WebPortal;
using KleeneStar.Core.WebControl;
using KleeneStar.Model.Entities;
using WebExpress.WebApp.WebControl;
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
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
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

            // the load of the form asks the endpoint for what the template presets
            var endpoint = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Issues.Index>()
                ?.Add(new WebExpress.WebCore.WebUri.UriQuery("type", requestType.Key))
                ?.Add(new WebExpress.WebCore.WebUri.UriQuery("template", template?.Key ?? string.Empty));
            var form = PortalDataForm.Create("portal-create-issue-form", endpoint?.ToString(), TypeRestFormSuccess.FollowUri);

            form.Add(new PortalFormTitle(template?.Icon ?? requestType.Icon ?? new IconPlus(), template?.Title ?? requestType.Title));

            form.Add(new ControlFormItemInputText("portal-create-title")
            {
                Name = _ => "title",
                Label = _ => TitleLabelResource,
                Required = _ => true,
                MaxLength = _ => 256
            });
            var definition = portalManager.GetRequestForm(requestType.Key, template?.Key);

            // the load of the form brings the values
            foreach (var (item, _) in PortalRequestInputs.RequestInputs(definition, template?.Details, null, "portal-create"))
            {
                form.Add(item);
            }

            var priorities = portalManager.GetPriorities(requestType.ClassId);

            if (priorities.Count > 0 && definition.PriorityMode is PortalFieldSetting.Optional or PortalFieldSetting.Required)
            {
                var urgency = new PresetInputSelection("portal-create-priority", PortalPriorities.Default(priorities, template?.Priority))
                {
                    Name = _ => "priority",
                    Label = _ => UrgencyLabelResource,
                    StickySelection = _ => true
                };

                foreach (var priority in priorities)
                {
                    urgency.Add(PortalPriorities.Item(priority));
                }

                form.Add(urgency);
            }

            // a request about a person - a dismissal, a complaint, a salary question - must not
            // be shown to the whole organization; the requester decides when submitting and
            // can change it later on the visibility page
            var audience = new PresetInputSelection("portal-create-audience", "organization")
            {
                Name = _ => "audience",
                Label = _ => AudienceLabelResource,
                StickySelection = _ => true
            };

            audience.Add
            (
                new ControlFormItemInputSelectionItem("organization") { Text = _ => I18N.Translate(renderContext, AudienceOrganizationResource) },
                new ControlFormItemInputSelectionItem("participants") { Text = _ => I18N.Translate(renderContext, AudienceParticipantsResource) }
            );
            form.Add(audience);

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

            visualTree.Content.MainPanel.AddPrimary(form);
        }
    }
}
