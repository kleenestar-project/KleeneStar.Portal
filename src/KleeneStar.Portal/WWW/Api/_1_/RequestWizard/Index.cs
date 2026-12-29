using KleeneStar.Core.WebAttribute;
using KleeneStar.Portal.WebControl;
using KleeneStar.Core.WebPortal;
using KleeneStar.Core.WebControl;
using KleeneStar.Model.Entities;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Portal.WebManager;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WWW.Api._1_.RequestWizard
{
    /// <summary>
    /// Renders the details step of the request wizard, <c>POST /api/1/requestwizard</c> with
    /// the answers so far: title, description and urgency as the chosen service request
    /// presets them, or as they were entered before for the same choice.
    /// </summary>
    [Title("kleenestar.portal:api.requestwizard.title")]
    [Cache]
    [WriteScope(AccessTokenScope.WriteTickets)]
    public sealed class Index : IRestApi
    {
        private const string Context = "wizardContext";

        private static IPortalManager _portalManager => PortalHub.PortalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Index()
        {
        }

        /// <summary>
        /// Renders the step that offers the requests of the chosen portal.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="portalKey">The chosen portal.</param>
        /// <param name="selected">The request chosen before.</param>
        /// <returns>The markup of the step.</returns>
        private static IResponse Choices(IRequest request, string portalKey, string selected)
        {
            FormPartIds.Begin(1);

            var renderContext = new RenderControlFormContext(null, null, request as Request, null);
            var (tiles, value) = RequestWizardChoices.Create(request, portalKey, selected);

            if (value is not null)
            {
                renderContext.SetValue(tiles, new ControlFormInputValueString(value));
            }

            var group = new ControlFormItemGroupVertical();
            group.Items.Add(tiles);

            return new ResponseOK { Content = group.Render(renderContext, null)?.ToString() ?? string.Empty }
                .AddHeaderContentType("text/html; charset=utf-8");
        }

        /// <summary>
        /// Renders the step.
        /// </summary>
        /// <param name="request">The answers collected so far.</param>
        /// <returns>The markup of the step, or <c>204</c> when the choice is unknown.</returns>
        [Method(RequestMethod.POST)]
        public IResponse Load(IRequest request)
        {
            var payload = JsonApi.Read<Dictionary<string, JsonElement>>(request) ?? [];
            string Value(string key) => payload.TryGetValue(key, out var value) ? PortalFields.Text(value) : null;

            var choice = Value("choice") ?? string.Empty;

            if (request.GetParameter("part")?.Value == "choice")
            {
                return Choices(request, Value("portal"), choice);
            }

            var parts = choice.Split(':', 2);
            var requestType = _portalManager.GetRequestType(parts[0]);

            if (requestType is null)
            {
                return new ResponseNoContent();
            }

            var template = parts.Length < 2
                ? null
                : requestType.Templates.FirstOrDefault(x => string.Equals(x.Key, parts[1], StringComparison.OrdinalIgnoreCase));

            // what was entered for the same choice wins over the presets, so going back and
            // forth keeps it
            var entered = string.Equals(Value(Context), choice, StringComparison.Ordinal);

            FormPartIds.Begin(2);

            var renderContext = new RenderControlFormContext(null, null, request as Request, null);
            var priorities = _portalManager.GetPriorities(requestType.ClassId);

            var title = new ControlFormItemInputText("portal-wizard-title")
            {
                Name = _ => "title",
                Label = _ => "kleenestar.portal:create.title.label",
                Required = _ => true,
                MaxLength = _ => 256
            };
            var definition = _portalManager.GetRequestForm(requestType.Key, template?.Key);
            var inputs = PortalRequestInputs.RequestInputs(definition, template?.Details, entered ? Value : null, "portal-wizard");
            var items = new List<IControlFormItem> { title };

            items.AddRange(inputs.Select(x => x.Item));

            if (priorities.Count > 0 && definition.PriorityMode is PortalFieldSetting.Optional or PortalFieldSetting.Required)
            {
                var urgency = new PresetInputSelection("portal-wizard-priority", (entered ? Value("priority") : null)
                    ?? PortalPriorities.Default(priorities, template?.Priority))
                {
                    Name = _ => "priority",
                    Label = _ => "kleenestar.portal:create.urgency.label",
                    StickySelection = _ => true
                };

                foreach (var priority in priorities)
                {
                    urgency.Add(PortalPriorities.Item(priority));
                }

                items.Add(urgency);
            }

            items.Add(new PresetHiddenInput { Name = _ => Context, Value = _ => choice });

            renderContext.SetValue(title, new ControlFormInputValueString((entered ? Value("title") : null) ?? template?.Summary ?? string.Empty));

            foreach (var (item, value) in inputs)
            {
                if (value is not null && item is IControlFormItemInput input)
                {
                    renderContext.SetValue(input, new ControlFormInputValueString(value));
                }
            }

            var group = new ControlFormItemGroupVertical();

            foreach (var item in items)
            {
                group.Items.Add(item);
            }

            return new ResponseOK { Content = group.Render(renderContext, null)?.ToString() ?? string.Empty }
                .AddHeaderContentType("text/html; charset=utf-8");
        }
    }
}
