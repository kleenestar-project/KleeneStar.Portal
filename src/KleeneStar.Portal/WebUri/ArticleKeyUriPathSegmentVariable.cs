using KleeneStar.Portal.WebParameter;
using WebExpress.WebCore.WebPage;
using WebExpress.WebCore.WebParameter;
using WebExpress.WebCore.WebUri;

namespace KleeneStar.Portal.WebUri
{
    /// <summary>
    /// The path segment naming an article of a knowledge base by the key of its object.
    /// </summary>
    /// <typeparam name="TParameter">The parameter the segment binds.</typeparam>
    public class ArticleKeyUriPathSegmentVariable<TParameter> : UriPathSegmentVariableRegex<TParameter>
        where TParameter : IParameterStatic, new()
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="tag">An optional tag.</param>
        public ArticleKeyUriPathSegmentVariable(object tag = null)
            : base(@"^[A-Za-z0-9-]{1,10}-[0-9]+$", tag)
        {
        }

        /// <summary>
        /// Copies the segment.
        /// </summary>
        /// <returns>The copy.</returns>
        public override IUriPathSegment Copy()
        {
            return new ArticleKeyUriPathSegmentVariable<TParameter>()
            {
                Expression = Expression,
                Value = Value,
                IsHidden = IsHidden,
                Uri = Uri
            };
        }

        /// <summary>
        /// Returns the title of the article.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <returns>The title, or the key when the reader finds no such article.</returns>
        public override string GetDisplayText(IRenderContext renderContext)
        {
            var portalKey = renderContext?.Request?.GetParameter<PortalKeyParameter>()?.Value;

            return PortalHub.PortalManager?.GetKnowledgeArticle(portalKey, Value)?.Title ?? Value;
        }
    }
}
