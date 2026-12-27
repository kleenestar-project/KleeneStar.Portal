using KleeneStar.Portal.WebPage;
using KleeneStar.Core.WebPortal;
using KleeneStar.Core.WebManager;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebScope;
using System.Globalization;
using System.Linq;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WWW.Notifications
{
    /// <summary>
    /// The notifications of the caller.
    /// </summary>
    [WebIcon<IssueIcon>]
    [Title("kleenestar.portal:notifications.title")]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
        private readonly INotificationCenterManager _notifications;
        private readonly IPortalManager _portalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="notifications">The notification center.</param>
        /// <param name="portalManager">The portal manager.</param>
        public Index(INotificationCenterManager notifications, IPortalManager portalManager)
        {
            _notifications = notifications;
            _portalManager = portalManager;
        }

        /// <summary>
        /// Processing of the resource.
        /// </summary>
        /// <param name="renderContext">The context for rendering the page.</param>
        /// <param name="visualTree">The visual tree of the web application.</param>
        public void Process(IRenderContext renderContext, VisualTreePortal visualTree)
        {
            visualTree.Title = "kleenestar.portal:notifications.title";
            visualTree.Content.MainPanel.Headline.Title = "kleenestar.portal:notifications.title";

            var items = _notifications.GetNotifications(renderContext.Request, limit: 100).ToList();

            if (items.Count == 0)
            {
                visualTree.Content.MainPanel.AddPrimary(new ControlText() { Text = _ => "kleenestar.portal:notifications.empty" });
                return;
            }

            if (items.Any(x => !x.Read))
            {
                var form = PortalDataForm.Create
                (
                    "portal-notifications-read-form",
                    PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Notifications.Index>()?.ToString()
                );

                form.AddPrimaryButton(new ControlFormItemButtonSubmit()
                {
                    Text = _ => "kleenestar.portal:notifications.readall",
                    Icon = _ => new IconCheck()
                });
                visualTree.Content.MainPanel.AddPrimary(form);
            }

            var culture = renderContext.Request?.Culture ?? CultureInfo.CurrentCulture;
            var table = new ControlTable() { Striped = _ => TypeStripedTable.Row }
                .AddColumn(I18N.Translate(renderContext, "kleenestar.portal:notifications.when"))
                .AddColumn(I18N.Translate(renderContext, "kleenestar.portal:notifications.what"));

            foreach (var notification in items)
            {
                var when = notification.Created.ToString("g", culture) + " UTC";
                var what = PortalNotifications.Describe(renderContext.Request, notification);
                var uri = PortalNotifications.IssueUri(_portalManager, notification);
                var unread = !notification.Read;
                var cell = new ControlTableCellPanel();

                if (uri is null)
                {
                    cell.Add(new ControlText() { Text = _ => what, Classes = unread ? ["fw-bold"] : [] });
                }
                else
                {
                    cell.Add(new ControlLink() { Text = _ => what, Uri = _ => uri, Classes = unread ? ["fw-bold"] : [] });
                }

                table = table.AddRow(new ControlTableCell() { Text = _ => when }, cell);
            }

            visualTree.Content.MainPanel.AddPrimary(table);
        }
    }
}
