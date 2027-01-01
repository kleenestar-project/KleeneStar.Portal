using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebControl;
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
        /// Returns the portal page a notification leads to: that of an article somebody shared, or
        /// that of an issue. Of an issue the center stores the address of the operator side, which a
        /// customer is not sent to.
        /// </summary>
        /// <param name="portalManager">The portal manager.</param>
        /// <param name="notification">The notification.</param>
        /// <returns>The address, or <see langword="null"/> when it names nothing the caller sees.</returns>
        public static IUri PageUri(IPortalManager portalManager, UserNotification notification)
        {
            var shared = Article().Match(notification.TargetUri ?? string.Empty);

            if (shared.Success)
            {
                return portalManager.GetKnowledgeArticle(shared.Groups[1].Value, shared.Groups[2].Value) is { } article
                    ? KnowledgeLinks.Article(article.PortalKey, article.Key)
                    : null;
            }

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

        /// <summary>
        /// Matches the address of an article of a knowledge base.
        /// </summary>
        [GeneratedRegex("/services/([^/?#]+)/knowledge/([^/?#]+)$")]
        private static partial Regex Article();
    }
}
