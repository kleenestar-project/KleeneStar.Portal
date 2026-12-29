using KleeneStar.Core.WebAttribute;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Portal.WebManager;
using System;
using System.Collections.Generic;
using System.Text.Json;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.WWW.Api._1_.Issues._issuekey_
{
    /// <summary>
    /// REST endpoint over the calling identity's watch subscription on an issue. The
    /// URL is <c>/api/1/issues/{issuekey}/watch</c> below the portal application; the
    /// <c>{issuekey}</c> segment is declared by the sibling <see cref="Index"/>
    /// endpoint, so this class must NOT carry the segment attribute itself.
    /// </summary>
    [Title("kleenestar.portal:api.issue.watch.title")]
    [Cache]
    [WriteScope(Model.Entities.AccessTokenScope.WriteTickets)]
    public sealed class Watch : IRestApi
    {
        /// <summary>
        /// Gets the portal manager resolved through the <see cref="PortalHub"/> facade.
        /// REST endpoints are constructed by the framework without dependency
        /// injection, so the manager is reached the same way the existing core
        /// endpoints reach <c>CoreHub</c>.
        /// </summary>
        private static IPortalManager _portalManager => PortalHub.PortalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Watch()
        {
        }

        /// <summary>
        /// Handles <c>GET {base}</c>: answers the load of the page's form, which opens on no
        /// record.
        /// </summary>
        /// <param name="request">The incoming request.</param>
        /// <returns>The empty form.</returns>
        [Method(RequestMethod.GET)]
        public IResponse Retrieve(IRequest request)
        {
            return JsonApi.EmptyForm();
        }

        /// <summary>
        /// Handles <c>POST {base}</c>: subscribes the calling identity to the issue's
        /// notifications.
        /// </summary>
        /// <param name="request">The incoming request.</param>
        /// <returns><c>204 No Content</c>, or <c>404</c> when the issue is not visible.</returns>
        [Method(RequestMethod.POST)]
        public IResponse Create(IRequest request)
        {
            // the page's form posts watch=false to leave; a client sends no body, or DELETE
            if (PortalApi.TryReadBody<Dictionary<string, JsonElement>>(request, out var body)
                && body.TryGetValue("watch", out var value)
                && string.Equals(value.ToString(), "false", StringComparison.OrdinalIgnoreCase))
            {
                return Delete(request);
            }

            return PortalApi.RunWithConflictMapping(request, () =>
            {
                var issue = _portalManager.Watch(PortalApi.GetIssueKey(request));

                return issue is null ? PortalApi.NotFound() : PortalApi.NoContent();
            });
        }

        /// <summary>
        /// Handles <c>DELETE {base}</c>: unsubscribes the calling identity.
        /// </summary>
        /// <param name="request">The incoming request.</param>
        /// <returns><c>204 No Content</c>, or <c>404</c> when the issue is not visible.</returns>
        [Method(RequestMethod.DELETE)]
        public IResponse Delete(IRequest request)
        {
            return PortalApi.RunWithConflictMapping(request, () =>
            {
                var issue = _portalManager.Unwatch(PortalApi.GetIssueKey(request));
                return issue is null ? PortalApi.NotFound() : PortalApi.NoContent();
            });
        }
    }
}
