using KleeneStar.Core.WebRestApi;
using KleeneStar.Portal.WebControl;
using System;
using System.Linq;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.WWW.Api._1_.Knowledge
{
    /// <summary>
    /// Finds the articles that may solve the problem of a new request,
    /// <c>POST /api/1/knowledge/solutions</c>. What somebody writes about their problem belongs in
    /// no address, so it is posted; nothing is stored.
    /// </summary>
    [Title("kleenestar.portal:api.knowledge.title")]
    [Cache]
    public sealed class Solutions : IRestApi
    {
        /// <summary>
        /// The number of articles on a page, few enough to keep the confirmation below them in sight.
        /// </summary>
        private const int PageSize = 5;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Solutions()
        {
        }

        /// <summary>
        /// Searches the knowledge bases the caller reads.
        /// </summary>
        /// <param name="request">The request with the problem and the page.</param>
        /// <returns>A page of the articles; none when no article fits.</returns>
        [Method(RequestMethod.POST)]
        public IResponse Find(IRequest request)
        {
            var payload = JsonApi.Read<Payload>(request) ?? new Payload();
            var articles = PortalHub.PortalManager.SuggestKnowledge(payload.Problem);
            var pages = Math.Max(1, (articles.Count + PageSize - 1) / PageSize);
            var page = Math.Clamp(payload.Page, 0, pages - 1);
            var status = articles.Count > 0 ? "create.solutions.found" : "create.solutions.none";

            return JsonApi.Json(new
            {
                items = articles.Skip(page * PageSize).Take(PageSize).Select(x => new
                {
                    title = x.Title,
                    uri = KnowledgeLinks.Article(x.PortalKey, x.Key)?.ToString(),
                    excerpt = x.Excerpt
                }),
                page,
                pages,
                status = string.Format(I18N.Translate(request, "kleenestar.portal:" + status), articles.Count)
            });
        }

        /// <summary>
        /// The JSON body of the search.
        /// </summary>
        public sealed class Payload
        {
            /// <summary>
            /// Gets or sets what the requester wrote about the problem.
            /// </summary>
            public string Problem { get; set; }

            /// <summary>
            /// Gets or sets the page, counted from zero.
            /// </summary>
            public int Page { get; set; }
        }
    }
}
