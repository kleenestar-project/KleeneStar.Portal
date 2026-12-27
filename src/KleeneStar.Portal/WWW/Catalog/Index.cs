using KleeneStar.Portal.WebPage;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;

namespace KleeneStar.Portal.WWW.Catalog
{
    /// <summary>
    /// "New request": the choice among the service requests of every request type, as cards
    /// with a search.
    /// </summary>
    [WebIcon<RequestTypeIcon>]
    [Title("kleenestar.portal:types.picker.title")]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Index()
        {
        }

        /// <summary>
        /// Processing of the resource.
        /// </summary>
        /// <param name="renderContext">The context for rendering the page.</param>
        /// <param name="visualTree">The visual tree of the web application.</param>
        public void Process(IRenderContext renderContext, VisualTreePortal visualTree)
        {
            visualTree.Title = "kleenestar.portal:types.picker.title";
            visualTree.Content.MainPanel.Headline.Title = "kleenestar.portal:types.picker.title";

            visualTree.Content.MainPanel.AddPrimary(new ControlText()
            {
                Text = _ => "kleenestar.portal:types.picker.hint",
                TextColor = _ => new PropertyColorText(TypeColorText.Secondary)
            });
            visualTree.Content.MainPanel.AddPrimary(RequestTemplatePicker.Create());
        }
    }
}
