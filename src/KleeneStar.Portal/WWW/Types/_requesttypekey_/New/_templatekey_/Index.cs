using KleeneStar.Portal.WebPage;
using KleeneStar.Portal.WebAttribute;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;

namespace KleeneStar.Portal.WWW.Types._requesttypekey_.New._templatekey_
{
    /// <summary>
    /// The create form of an issue ordered from a template - a service request or a form
    /// flagged as portal template.
    /// </summary>
    [WebIcon<RequestTypeIcon>]
    [TemplateKeySegment]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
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
            New.Index.Render(renderContext, visualTree, _portalManager, renderContext.Request.GetParameter<TemplateKeyParameter>()?.Value);
        }
    }
}
