using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebPortal;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebAttribute;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebPage;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using System.Collections.Generic;
using System.Linq;
using System;
using WebExpress.WebApp.WebControl;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WWW.Issues._issuekey_.Preview
{
    /// <summary>
    /// The issue as the dialog of the issue lists shows it: the content of the issue page with
    /// its properties in a second column instead of the property pane.
    /// </summary>
    [WebIcon<IssueIcon>]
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
        /// Renders the issue.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        public void Process(IRenderContext renderContext, VisualTreePortal visualTree)
        {
            var main = new ControlPanel("portal-preview-main") { Classes = ["col-12", "col-lg-8"] };
            var side = new ControlPanel("portal-preview-side") { Classes = ["col-12", "col-lg-4"] };

            global::KleeneStar.Portal.WWW.Issues._issuekey_.Index.Build
            (
                _portalManager,
                renderContext,
                visualTree,
                x => main.Add(x),
                x => side.Add(x)
            );

            // the dialog puts the page's title in its header, right above the headline that
            // carries the summary: the header names the key instead
            visualTree.Title = renderContext.Request.GetParameter<IssueKeyParameter>()?.Value;

            visualTree.Content.MainPanel.AddPrimary(new ControlPanel("portal-preview", main, side) { Classes = ["row", "g-3"] });
        }
    }
}
