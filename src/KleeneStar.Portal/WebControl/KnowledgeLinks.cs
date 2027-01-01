using KleeneStar.Core.WebControl;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebParameter;
using System;
using System.Globalization;
using System.Text.Json;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebUri;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// The addresses of the knowledge base of a portal.
    /// </summary>
    internal static class KnowledgeLinks
    {
        /// <summary>
        /// Returns the address of an article.
        /// </summary>
        /// <param name="portalKey">The portal.</param>
        /// <param name="articleKey">The key of the article.</param>
        /// <returns>The address.</returns>
        public static IUri Article(string portalKey, string articleKey)
        {
            return PortalHub.GetUri<global::KleeneStar.Portal.WWW.Services._portalkey_.Knowledge._articlekey_.Index>()
                ?.BindParameters(new PortalKeyParameter(portalKey))
                ?.BindParameters(new ArticleKeyParameter(articleKey));
        }

        /// <summary>
        /// Returns the address a reader likes an article at.
        /// </summary>
        /// <param name="readerId">The reader.</param>
        /// <returns>The address; null for a visitor, since a like belongs to somebody.</returns>
        public static IUri Like(Guid readerId)
        {
            return readerId == Guid.Empty ? null : PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Knowledge.Like>();
        }

        /// <summary>
        /// Returns what a like sends to that address.
        /// </summary>
        /// <param name="article">The article.</param>
        /// <returns>The body.</returns>
        public static string LikePayload(KnowledgeArticle article)
        {
            return JsonSerializer.Serialize(new { portal = article.PortalKey, article = article.Key });
        }

        /// <summary>
        /// Writes the references of an article as links to other articles of the same knowledge
        /// base. Any other object is named by its key: the reader has no page for it.
        /// </summary>
        /// <param name="manager">The portal manager.</param>
        /// <param name="portalKey">The portal.</param>
        /// <param name="content">The text of the article, an editor document.</param>
        /// <returns>The document.</returns>
        public static string Resolve(IPortalManager manager, string portalKey, string content)
        {
            return ObjectReferences.ToLinks(content, key => manager.GetKnowledgeArticle(portalKey, key) is { } article
                ? Article(portalKey, article.Key)?.ToString()
                : null);
        }

        /// <summary>
        /// Returns the line that says which article this is and when it was changed last.
        /// </summary>
        /// <param name="article">The article.</param>
        /// <param name="culture">The culture of the reader.</param>
        /// <returns>The line.</returns>
        public static string Updated(KnowledgeArticle article, CultureInfo culture)
        {
            culture ??= CultureInfo.CurrentCulture;

            return string.Format
            (
                culture,
                I18N.Translate(culture, "kleenestar.portal:knowledge.article.updated"),
                article.Key,
                article.Updated?.ToString("d", culture)
            );
        }
    }
}
