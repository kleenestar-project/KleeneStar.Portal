using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebPortal;
using WebExpress.WebApp.WebControl;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebUri;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// The steps every new request goes through, whether the service request is chosen in the
    /// wizard or was already chosen by a card.
    /// </summary>
    /// <remarks>
    /// The first question is always what the problem is. The knowledge bases are searched for it while
    /// it is written, and the step is left only when nothing fits or none of the articles helps
    /// (<see cref="KnowledgeSolutions"/>).
    /// </remarks>
    internal static class RequestWizardSteps
    {
        /// <summary>
        /// The name of the field that holds the problem. The names of the wizard share the payload
        /// with the fields of the class, so they are none a class would use.
        /// </summary>
        public const string Problem = "wizardProblem";

        /// <summary>
        /// Creates the step that asks for the problem and shows the articles that may solve it.
        /// </summary>
        /// <param name="title">The title of the dialog or its resource key.</param>
        /// <param name="items">Further items of the step, such as the choice already made.</param>
        /// <returns>The step.</returns>
        public static IControlDataWizardPage AskProblem(string title, params IControlFormItem[] items)
        {
            return new ControlDataWizardPage("portal-step-problem")
            {
                Title = _ => "kleenestar.portal:create.step.problem"
            }
                .Add(new PortalFormTitle(title), new RequestProblemInput(), new KnowledgeSolutions())
                .Add(items);
        }

        /// <summary>
        /// Creates the step that offers the requests of the chosen portal.
        /// </summary>
        /// <returns>The step.</returns>
        public static IControlDataWizardPage ChooseRequest()
        {
            return Load("choice", "choice");
        }

        /// <summary>
        /// Creates the step with the form of the chosen request.
        /// </summary>
        /// <returns>The step.</returns>
        public static IControlDataWizardPage EnterDetails()
        {
            return Load("details", "title");
        }

        /// <summary>
        /// Creates the step that asks who may see the request. One about a person - a dismissal, a
        /// complaint, a salary question - must not be shown to the whole organization; the requester
        /// can change it later on the visibility page.
        /// </summary>
        /// <returns>The step.</returns>
        public static IControlDataWizardPage ChooseAudience()
        {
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

            return new ControlDataWizardPage("portal-step-visibility")
            {
                Title = _ => "kleenestar.portal:create.step.visibility"
            }
                .Add(audience);
        }

        /// <summary>
        /// Creates a step the server renders from the answers so far.
        /// </summary>
        /// <param name="part">The name of the step.</param>
        /// <param name="summary">The field the indicator shows the value of, or null.</param>
        /// <returns>The step.</returns>
        private static ControlDataWizardPage Load(string part, string summary)
        {
            return new ControlDataWizardPage("portal-step-" + part)
            {
                Title = _ => "kleenestar.portal:create.step." + part,
                SummarySource = _ => summary,
                Uri = _ => PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.RequestWizard.Index>()?.Add(new UriQuery("part", part))
            };
        }
    }
}
