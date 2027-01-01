using KleeneStar.Core.WebManager;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebScope;
using System.Linq;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebFragment;
using WebExpress.WebUI.WebIcon;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebFragment
{
    /// <summary>
    /// The bell of the portal header: the latest notifications of the caller and the way to
    /// all of them.
    /// </summary>
    [Section<SectionAppNotificationPrimary>]
    [Condition<global::WebExpress.WebApp.WebCondition.ConditionLogin>]
    [Scope<IScopePortal>]
    public sealed class PortalNotificationBellFragment : FragmentControlDropdownItemLink
    {
        private const int PreviewCount = 10;
        private readonly INotificationCenterManager _notifications;
        private readonly IPortalManager _portalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The fragment context.</param>
        /// <param name="notifications">The notification center.</param>
        /// <param name="portalManager">The portal manager.</param>
        public PortalNotificationBellFragment(IFragmentContext fragmentContext, INotificationCenterManager notifications, IPortalManager portalManager)
            : base(fragmentContext)
        {
            _notifications = notifications;
            _portalManager = portalManager;
        }

        /// <summary>
        /// Renders the entries of the bell.
        /// </summary>
        /// <param name="renderContext">The context in which the control is rendered.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>The entries.</returns>
        public override IHtmlNode Render(IRenderControlContext renderContext, IVisualTreeControl visualTree)
        {
            if (!FragmentContext.Conditions.Check(renderContext?.Request))
            {
                return null;
            }

            var nodes = new HtmlList();
            var all = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Notifications.Index>();

            foreach (var notification in _notifications.GetNotifications(renderContext.Request, limit: PreviewCount))
            {
                var issue = PortalNotifications.IssueUri(_portalManager, notification);

                nodes.Add(new ControlDropdownItemLink($"portal-notification-{notification.Id:N}")
                {
                    Text = _ => PortalNotifications.Describe(renderContext.Request, notification),
                    Icon = _ => new IconBell(),
                    Uri = _ => issue ?? all
                }.Render(renderContext, visualTree));
            }

            var unread = _notifications.GetUnreadCount(renderContext.Request);
            var label = I18N.Translate(renderContext, "kleenestar.portal:notifications.showall");

            nodes.Add(new ControlDropdownItemLink("portal-notification-center")
            {
                Text = _ => unread > 0 ? $"{label} ({unread})" : label,
                Icon = _ => new IconBell(),
                Uri = _ => all
            }.Render(renderContext, visualTree));

            return nodes;
        }
    }
}
