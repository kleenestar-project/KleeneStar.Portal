using WebExpress.WebCore.WebHtml;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// The first question of a new request: what the problem is, in the words of the requester.
    /// </summary>
    internal sealed class RequestProblemInput : ControlFormItemInputText
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public RequestProblemInput()
            : base("portal-wizard-problem")
        {
            Name = _ => RequestWizardSteps.Problem;
            Label = _ => "kleenestar.portal:create.problem.label";
            Help = _ => "kleenestar.portal:create.problem.help";
            Format = _ => TypeEditTextFormat.Multiline;
            Rows = _ => 5;
            Required = _ => true;
        }

        /// <summary>
        /// Renders the input. The framework writes the rules of an input of one line only, so the
        /// field is told here that it must be filled and how much it takes.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>The element.</returns>
        public override IHtmlNode Render(IRenderControlFormContext renderContext, IVisualTreeControl visualTree)
        {
            var node = base.Render(renderContext, visualTree);

            if (node is HtmlElementFormTextarea field)
            {
                field.AddUserAttribute("required", "required");
                field.AddUserAttribute("maxlength", RequestProblem.MaxLength.ToString());
            }

            return node;
        }
    }
}
