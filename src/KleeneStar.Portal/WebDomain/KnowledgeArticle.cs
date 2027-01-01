using System;
using System.Collections.Generic;

namespace KleeneStar.Portal.WebDomain
{
    /// <summary>
    /// An article of the knowledge base of a portal, as a customer reads it.
    /// </summary>
    public sealed record KnowledgeArticle
    {
        /// <summary>
        /// Gets the id of the object the article is.
        /// </summary>
        public Guid Id { get; init; }

        /// <summary>
        /// Gets the key of the portal the article was found in.
        /// </summary>
        public string PortalKey { get; init; }

        /// <summary>
        /// Gets the key of the article.
        /// </summary>
        public string Key { get; init; }

        /// <summary>
        /// Gets the title.
        /// </summary>
        public string Title { get; init; }

        /// <summary>
        /// Gets a short passage of the text: around the first word found, else its beginning.
        /// </summary>
        public string Excerpt { get; init; }

        /// <summary>
        /// Gets the text, an editor document; null in a list of articles.
        /// </summary>
        public string Content { get; init; }

        /// <summary>
        /// Gets the addresses of the first pictures in the text.
        /// </summary>
        public IReadOnlyList<string> Images { get; init; } = [];

        /// <summary>
        /// Gets when the article was changed last (UTC).
        /// </summary>
        public DateTime? Updated { get; init; }
    }
}
