using KleeneStar.Core.WebRestApi;
using KleeneStar.Portal.WebControl;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.WWW.Api._1_.Knowledge
{
    /// <summary>
    /// Answers the text of an article, <c>GET /api/1/knowledge/article?portal=&amp;article=</c>, for
    /// a reader who does not leave the dialog of a new request.
    /// </summary>
    [Title("kleenestar.portal:knowledge.article.title")]
    [Cache]
    public sealed class Article : IRestApi
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Article()
        {
        }

        /// <summary>
        /// Returns the article.
        /// </summary>
        /// <param name="request">The request naming the portal and the article.</param>
        /// <returns>The article, or <c>404</c> when the caller finds none there.</returns>
        [Method(RequestMethod.GET)]
        public IResponse Read(IRequest request)
        {
            var manager = PortalHub.PortalManager;

            return manager.GetKnowledgeArticle(request.GetParameter("portal")?.Value, request.GetParameter("article")?.Value) is { } article
                ? JsonApi.Json(new
                {
                    title = article.Title,
                    updated = KnowledgeLinks.Updated(article, request.Culture),
                    content = KnowledgeLinks.Resolve(manager, article.PortalKey, article.Content)
                })
                : new ResponseNotFound();
        }
    }
}
