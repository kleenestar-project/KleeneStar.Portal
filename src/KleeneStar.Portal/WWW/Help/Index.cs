using KleeneStar.Portal.WebPage;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;

namespace KleeneStar.Portal.WWW.Help
{
    /// <summary>
    /// How the portal works.
    /// </summary>
    [WebIcon<IssueIcon>]
    [Title("kleenestar.portal:help.title")]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
        private static readonly string[] Topics = ["create", "knowledge", "follow", "resolve", "share", "notifications"];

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
            visualTree.Title = "kleenestar.portal:help.title";
            visualTree.Content.MainPanel.Headline.Title = "kleenestar.portal:help.title";

            foreach (var topic in Topics)
            {
                visualTree.Content.MainPanel.AddPrimary(new ControlText()
                {
                    Text = _ => $"kleenestar.portal:help.{topic}.heading",
                    Format = _ => TypeFormatText.H5
                });
                visualTree.Content.MainPanel.AddPrimary(new ControlText()
                {
                    Text = _ => $"kleenestar.portal:help.{topic}.text",
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Three, PropertySpacing.Space.None)
                });
            }
        }
    }
}
