using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebPortal;
using KleeneStar.Model.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal
{
    /// <summary>
    /// The inputs of the customer's request forms.
    /// </summary>
    internal static class PortalRequestInputs
    {
        /// <summary>
        /// Returns the inputs a request form shows beside title and urgency: the description
        /// and the further fields of the service request.
        /// </summary>
        /// <param name="definition">What the form shows.</param>
        /// <param name="description">The description it starts with.</param>
        /// <param name="entered">The values entered before, or null.</param>
        /// <param name="idPrefix">The prefix of the control identifiers.</param>
        /// <returns>The inputs, with the values the read only and input fields start with.</returns>
        public static IReadOnlyList<(IControlFormItem Item, string Value)> RequestInputs(RequestFormDefinition definition, string description, Func<string, string> entered, string idPrefix)
        {
            var items = new List<(IControlFormItem, string)>();

            if (definition.DescriptionMode is PortalFieldSetting.Optional or PortalFieldSetting.Required)
            {
                items.Add((PortalFields.Editor(idPrefix + "-description", "description", "kleenestar.portal:create.description.label",
                    definition.DescriptionMode == PortalFieldSetting.Required), entered?.Invoke("description") ?? description ?? string.Empty));
            }
            else if (definition.DescriptionMode == PortalFieldSetting.ReadOnly && !ProseText.IsEmpty(description))
            {
                items.Add((new PortalReadOnly("kleenestar.portal:create.description.label", description), null));
            }

            foreach (var field in definition.Fields)
            {
                var label = field.Field.DisplayName ?? field.Field.Name;

                if (field.Mode is PortalFieldSetting.Optional or PortalFieldSetting.Required)
                {
                    var value = entered?.Invoke(field.Field.Name) ?? field.Value;

                    items.Add((PortalFields.Field(field.Field, value, definition.WorkspaceId, required: field.Mode == PortalFieldSetting.Required), value));
                }
                else if (field.Mode == PortalFieldSetting.ReadOnly && !string.IsNullOrWhiteSpace(field.Value))
                {
                    items.Add((new PortalReadOnly(label, field.Value), null));
                }
            }

            return items;
        }
    }

    /// <summary>
    /// A value a form shows but does not let be changed. A document of the editor is shown as the page of
    /// the request shows it, with its lists, pictures and formulas.
    /// </summary>
    internal sealed class PortalReadOnly : ControlFormItem
    {
        private readonly string _label;
        private readonly string _value;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="label">The label or its resource key.</param>
        /// <param name="value">The value as it is stored: an editor document, a workbook or text.</param>
        public PortalReadOnly(string label, string value)
            : base(null)
        {
            _label = label;
            _value = value;
        }

        /// <summary>
        /// Initializes the item; there is nothing to prepare.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        public override void Initialize(IRenderControlFormContext renderContext)
        {
        }

        /// <summary>
        /// Renders label and value.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>The element.</returns>
        public override IHtmlNode Render(IRenderControlFormContext renderContext, IVisualTreeControl visualTree)
        {
            var label = new HtmlElementTextContentDiv(new HtmlText(I18N.Translate(renderContext.Request?.Culture, _label)))
            {
                Class = "text-secondary"
            };
            var value = ProseText.IsDocument(_value)
                ? new ControlContent
                {
                    Content = _ => ObjectReferences.ToLinks(_value),
                    Format = _ => TypeFormatContent.RichText
                }.Render(renderContext, visualTree)
                : new HtmlElementTextContentDiv(new HtmlText(ProseText.ToPlainText(_value)))
                {
                    Style = "white-space: pre-wrap;"
                };

            return new HtmlElementTextContentDiv(label, value) { Class = "mb-3" };
        }
    }
}
