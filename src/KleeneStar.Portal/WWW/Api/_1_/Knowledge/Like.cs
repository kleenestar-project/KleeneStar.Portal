using KleeneStar.Core;
using KleeneStar.Core.WebAttribute;
using KleeneStar.Core.WebRestApi;
using System;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.WWW.Api._1_.Knowledge
{
    /// <summary>
    /// Flips the caller's like on an article, <c>POST /api/1/knowledge/like</c>. It is the same like
    /// the service team sees on the document; the endpoint of KleeneStar asks for a right on the
    /// workspace, which a customer does not have.
    /// </summary>
    [Title("kleenestar.portal:knowledge.likes")]
    [Cache]
    [WriteScope(Model.Entities.AccessTokenScope.WriteTickets)]
    public sealed class Like : IRestApi
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Like()
        {
        }

        /// <summary>
        /// Flips the like.
        /// </summary>
        /// <param name="request">The request with the portal and the article.</param>
        /// <returns>The new count and whether the caller is among it, <c>401</c> for a visitor, or
        /// <c>404</c> when the caller finds no such article there.</returns>
        [Method(RequestMethod.POST)]
        public IResponse Toggle(IRequest request)
        {
            var readerId = CoreHub.SessionManager.GetCurrentIdentityId(request);

            if (readerId == Guid.Empty)
            {
                return new ResponseUnauthorized();
            }

            var payload = JsonApi.Read<Payload>(request);

            if (PortalHub.PortalManager.GetKnowledgeArticle(payload?.Portal, payload?.Article) is not { } article)
            {
                return new ResponseNotFound();
            }

            var active = !CoreHub.ObjectManager.IsLiked(readerId, article.Id);

            CoreHub.ObjectManager.SetLike(readerId, article.Id, active);

            return JsonApi.Json(new { value = CoreHub.ObjectManager.GetLikeCount(article.Id).ToString(), active });
        }

        /// <summary>
        /// The body of the request.
        /// </summary>
        private sealed class Payload
        {
            /// <summary>
            /// Gets or sets the key of the portal.
            /// </summary>
            public string Portal { get; set; }

            /// <summary>
            /// Gets or sets the key of the article.
            /// </summary>
            public string Article { get; set; }
        }
    }
}
