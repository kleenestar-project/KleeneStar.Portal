using KleeneStar.Core;
using KleeneStar.Portal.WebControl;
using KleeneStar.Portal.WebDomain;
using System;
using System.Collections.Generic;
using System.Linq;
using WebExpress.WebApp.WebRestApi;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebIndex;
using WebExpress.WebIndex.Queries;
using WebExpress.WebIndex.Wql;
using WebExpress.WebUI.WebIcon;
using ObjectEntity = KleeneStar.Model.Entities.Object;

namespace KleeneStar.Portal.WWW.Api._1_.Knowledge
{
    /// <summary>
    /// The articles of the knowledge base of a portal as a feed, <c>/api/1/knowledge</c>:
    /// <c>portal</c> names the portal, <c>q</c> the words to find. A portal the caller does not see
    /// has no articles.
    /// </summary>
    [Title("kleenestar.portal:api.knowledge.title")]
    [Cache]
    public sealed class Index : RestApiFeed<ObjectEntity>
    {
        /// <summary>
        /// The number of articles on a page when the request names none.
        /// </summary>
        public const int PageSize = 5;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Index()
        {
        }

        /// <summary>
        /// Gets the query mode; the hits are ranked by the portal manager.
        /// </summary>
        protected override WqlQueryMode QueryMode => WqlQueryMode.Translatable;

        /// <summary>
        /// Returns the page of articles asked for.
        /// </summary>
        /// <param name="query">The query of the base class, which the articles do not come from.</param>
        /// <param name="context">The query context.</param>
        /// <param name="request">The request.</param>
        /// <returns>The entries.</returns>
        protected override IEnumerable<RestApiFeedItem> RetrieveItems(IQuery<ObjectEntity> query, IQueryContext context, IRequest request)
        {
            var size = int.TryParse(request.GetParameter("l")?.Value, out var l) && l > 0 ? l : PageSize;
            var page = int.TryParse(request.GetParameter("p")?.Value, out var p) && p > 0 ? p : 0;
            var readerId = CoreHub.SessionManager.GetCurrentIdentityId(request);

            return [.. Find(request)
                .Skip((int)Math.Min((long)page * size, int.MaxValue))
                .Take(size)
                .Select(x => new RestApiFeedItem
                {
                    Id = x.Key,
                    Title = x.Title,
                    Meta = KnowledgeLinks.Updated(x, request.Culture),
                    Text = x.Excerpt,
                    Images = x.Images,
                    Uri = KnowledgeLinks.Article(x.PortalKey, x.Key)?.ToString(),
                    Metrics =
                    [
                        new RestApiFeedMetric
                        {
                            Icon = new IconThumbsUp().Class,
                            Value = CoreHub.ObjectManager.GetLikeCount(x.Id).ToString(),
                            Label = I18N.Translate(request, "kleenestar.portal:knowledge.likes"),
                            Uri = KnowledgeLinks.Like(readerId)?.ToString(),
                            Payload = KnowledgeLinks.LikePayload(x),
                            Active = readerId != Guid.Empty && CoreHub.ObjectManager.IsLiked(readerId, x.Id)
                        }
                    ]
                })];
        }

        /// <summary>
        /// Counts the articles.
        /// </summary>
        /// <param name="query">The query of the base class.</param>
        /// <param name="context">The query context.</param>
        /// <param name="request">The request.</param>
        /// <returns>The count.</returns>
        protected override int RetrieveTotal(IQuery<ObjectEntity> query, IQueryContext context, IRequest request)
        {
            return Find(request).Count;
        }

        /// <summary>
        /// Runs the search of a request.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The articles.</returns>
        private static IReadOnlyList<KnowledgeArticle> Find(IRequest request)
        {
            return PortalHub.PortalManager.SearchKnowledge(request.GetParameter("portal")?.Value, request.GetParameter("q")?.Value);
        }
    }
}
