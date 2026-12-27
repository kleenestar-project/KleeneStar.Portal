using KleeneStar.Core;
using KleeneStar.Core.WebRestApi;
using System.Linq;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebComponent;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebCore.WebPage;
using WebExpress.WebCore.WebSettingPage;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebPage
{
    /// <summary>
    /// The layout of the portal's pages. The portal has no settings of its own, so the cog of the
    /// header leads to the settings of KleeneStar, for those who may change them.
    /// </summary>
    public sealed class VisualTreePortal : VisualTreeWebApp
    {
        private const string SettingsId = "wx-header-settings";

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="componentHub">The component hub.</param>
        /// <param name="pageContext">The page.</param>
        public VisualTreePortal(IComponentHub componentHub, IPageContext pageContext)
            : base(componentHub, pageContext)
        {
        }

        /// <summary>
        /// Renders the header with the settings of KleeneStar in place of the framework's.
        /// </summary>
        /// <param name="renderContext">The context.</param>
        /// <returns>The header.</returns>
        protected override IHtmlNode RenderHeader(IRenderControlContext renderContext)
        {
            var header = base.RenderHeader(renderContext);

            if (header is IHtmlElement element)
            {
                Replace(element, Settings(renderContext)?.Render(renderContext, this));
            }

            return header;
        }

        /// <summary>
        /// Creates the menu of the KleeneStar settings.
        /// </summary>
        /// <param name="renderContext">The context.</param>
        /// <returns>The menu, or null for somebody who is no administrator.</returns>
        private static ControlDropdown Settings(IRenderControlContext renderContext)
        {
            var request = renderContext.Request;
            var application = CoreHub.ApplicationContext;
            var caller = CoreHub.SessionManager.GetCurrentIdentityId(request);

            if (application is null || !CoreHub.ServicePortalManager.MayManage(caller))
            {
                return null;
            }

            var items = WebEx.ComponentHub.SettingPageManager.GetSettingCategories(application)
                .OrderBy(x => x.Section)
                .Select(x => (Category: x, Page: WebEx.ComponentHub.SettingPageManager.GetSettingPages(application, x)
                    .Where(page => page.Conditions?.All(condition => condition.Fulfillment(request)) ?? true)
                    .OrderBy(page => page.Section)
                    .ThenBy(page => page.PageTitle)
                    .FirstOrDefault()))
                .Where(x => x.Page is not null)
                .Select(x => (IControlDropdownItem)new ControlDropdownItemLink()
                {
                    Text = _ => I18N.Translate(renderContext, x.Category.Name),
                    Icon = _ => x.Category.Icon,
                    Uri = _ => x.Page.Route.ToUri()
                })
                .ToArray();

            if (items.Length == 0)
            {
                return null;
            }

            var menu = new ControlDropdown(SettingsId)
            {
                Classes = ["wx-app-dropdown", "ms-2"],
                Icon = _ => new IconCog(),
                Tooltip = _ => I18N.Translate(renderContext, "webexpress.webapp:header.setting.label"),
                AlignmentMenu = _ => TypeAlignmentDropdownMenu.Right
            };
            menu.Add(items);

            return menu;
        }

        /// <summary>
        /// Puts a node where the framework's settings menu stands, or removes that menu.
        /// </summary>
        /// <param name="parent">The element to search beneath.</param>
        /// <param name="replacement">The new node, or null.</param>
        /// <returns><see langword="true"/> once the menu was found.</returns>
        private static bool Replace(IHtmlElement parent, IHtmlNode replacement)
        {
            if (parent is not HtmlElement element)
            {
                return false;
            }

            var children = element.Elements.ToList();
            var index = children.FindIndex(x => x is IHtmlElement child && child.Id == SettingsId);

            if (index < 0)
            {
                return children.OfType<IHtmlElement>().Any(x => Replace(x, replacement));
            }

            if (replacement is null)
            {
                children.RemoveAt(index);
            }
            else
            {
                children[index] = replacement;
            }

            element.Clear();
            element.Add(children);

            return true;
        }
    }
}
