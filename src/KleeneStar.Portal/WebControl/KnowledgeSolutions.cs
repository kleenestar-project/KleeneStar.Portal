using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// The articles that may solve the problem of a new request, below the question what it is. They
    /// are looked up while the requester writes, shown page by page and read without leaving the
    /// dialog. Whoever still wants to make the request says that none of them helps; the step is not
    /// left before.
    /// </summary>
    /// <remarks>
    /// The behaviour is that of <c>kleenestar.portal.knowledge.solutions.js</c>, which finds its
    /// parts by the classes given here.
    /// </remarks>
    internal sealed class KnowledgeSolutions : ControlFormItem
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public KnowledgeSolutions()
            : base("portal-wizard-solutions")
        {
        }

        /// <summary>
        /// Initializes the item; there is nothing to prepare.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        public override void Initialize(IRenderControlFormContext renderContext)
        {
        }

        /// <summary>
        /// Renders the empty frame of the articles.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>The element.</returns>
        public override IHtmlNode Render(IRenderControlFormContext renderContext, IVisualTreeControl visualTree)
        {
            string Translate(string key) => I18N.Translate(renderContext, "kleenestar.portal:create.solutions." + key);

            var hintId = Id + "-hint";
            var checkId = Id + "-unsolved";

            var pager = new ControlPagination(Id + "-pager") { Classes = ["ks-solutions-pager"] };
            var back = new ControlButton(Id + "-back")
            {
                Text = _ => "kleenestar.portal:create.solutions.back",
                Icon = _ => new IconChevronLeft(),
                BackgroundColor = _ => new PropertyColorButton(TypeColorButton.Secondary),
                Classes = ["ks-solutions-back"]
            };

            var found = new HtmlElementTextContentDiv
            (
                new HtmlElementTextContentP(new HtmlText(Translate("hint"))) { Id = hintId },
                new HtmlElementTextContentUl() { Class = "ks-solutions-list" },
                pager.Render(renderContext, visualTree),
                new HtmlElementTextContentDiv
                (
                    // without a name it is no answer of the form; it only opens the way
                    new HtmlElementFieldInput { Id = checkId, Type = "checkbox", Class = "form-check-input ks-solutions-unsolved" }
                        .AddUserAttribute("aria-describedby", hintId),
                    new HtmlElementFieldLabel(new HtmlText(Translate("unsolved"))) { Class = "form-check-label", For = checkId }
                )
                { Class = "form-check" }
            )
            { Class = "ks-solutions-found" };

            var article = new HtmlElementTextContentDiv
            (
                back.Render(renderContext, visualTree),
                new HtmlElementSectionH2() { Class = "h4 ks-solutions-title" },
                new HtmlElementTextContentP() { Class = "text-secondary ks-solutions-updated" },
                new HtmlElementTextContentDiv() { Class = "ks-solutions-content" }
            )
            { Class = "ks-solutions-article" };

            found.AddUserAttribute("hidden", "hidden");
            article.AddUserAttribute("hidden", "hidden");

            return new HtmlElementTextContentDiv
            (
                new HtmlElementTextContentP() { Class = "text-secondary ks-solutions-status", Role = "status" },
                found,
                article
            )
            {
                Id = Id,
                Class = "wx-kleenestar-portal-solutions ks-solutions"
            }
                .AddUserAttribute("data-problem", RequestWizardSteps.Problem)
                .AddUserAttribute("data-uri", PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Knowledge.Solutions>()?.ToString())
                .AddUserAttribute("data-article-uri", PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Knowledge.Article>()?.ToString())
                .AddUserAttribute("data-searching", Translate("searching"))
                .AddUserAttribute("data-failed", Translate("failed"));
        }
    }
}
