using KleeneStar.Core.WebRestApi;
using KleeneStar.Core.WebAttribute;
using KleeneStar.Portal.WebManager;
using System;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.WWW.Api._1_.Issues._issuekey_
{
    /// <summary>
    /// Deletes an issue on behalf of its requester.
    /// </summary>
    [Title("kleenestar.portal:api.issue.delete.title")]
    [Cache]
    [WriteScope(Model.Entities.AccessTokenScope.WriteTickets)]
    public sealed class Delete : IRestApi
    {
        private static IPortalManager _portalManager => PortalHub.PortalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Delete()
        {
        }

        /// <summary>
        /// Answers the load of the dialog's form, which has nothing to fill in.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The empty form.</returns>
        [Method(RequestMethod.GET)]
        public IResponse Retrieve(IRequest request)
        {
            return JsonApi.EmptyForm();
        }

        /// <summary>
        /// Deletes the issue and names the page to go on with.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The address of the caller's issues.</returns>
        [Method(RequestMethod.POST)]
        public IResponse Remove(IRequest request)
        {
            return PortalApi.RunWithConflictMapping(request, () =>
            {
                if (!_portalManager.DeleteIssue(PortalApi.GetIssueKey(request)))
                {
                    return PortalApi.NotFound();
                }

                var uri = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Mine.Index>()?.ToString();

                return PortalApi.Json(new { data = new { uri }, uri });
            });
        }
    }
}
