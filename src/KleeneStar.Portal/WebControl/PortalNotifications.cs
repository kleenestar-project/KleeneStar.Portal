using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebParameter;
using System.Text.RegularExpressions;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebUri;
using WebExpress.WebCore.WebMessage;

namespace KleeneStar.Portal
{
    /// <summary>
    /// How the portal shows a notification of the core's notification center.
    /// </summary>
    internal static partial class PortalNotifications
    {
        /// <summary>
        /// Tells what a notification is about.
        /// </summary>
        /// <param name="request">The request whose language is used.</param>
        /// <param name="notification">The notification.</param>
        /// <returns>The text.</returns>
        public static string Describe(IRequest request, UserNotification notification)
        {
            var message = I18N.Translate(request, notification.MessageKey);

            return string.IsNullOrWhiteSpace(notification.Subject) ? message : $"{message} · {notification.Subject}";
        }

        /// <summary>
        /// Returns the portal page of the issue a notification is about. The center stores the
        /// address of the operator side, which a customer is not sent to.
        /// </summary>
        /// <param name="portalManager">The portal manager.</param>
        /// <param name="notification">The notification.</param>
        /// <returns>The address, or <see langword="null"/> when it names no issue the caller sees.</returns>
        public static IUri IssueUri(IPortalManager portalManager, UserNotification notification)
        {
            var match = IssueKey().Match($"{notification.TargetUri} {notification.Subject}");
            var issue = match.Success ? portalManager.GetIssue(match.Value) : null;

            return issue is null
                ? null
                : PortalHub.GetUri<global::KleeneStar.Portal.WWW.Issues._issuekey_.Index>()
                    ?.BindParameters(new IssueKeyParameter(issue.Key));
        }

        /// <summary>
        /// Matches an object key such as <c>SD-12</c>.
        /// </summary>
        [GeneratedRegex(@"\b[A-Z][A-Z0-9]*-\d+\b")]
        private static partial Regex IssueKey();
    }
}
