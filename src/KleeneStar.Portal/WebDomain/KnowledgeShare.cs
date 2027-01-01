using System.Collections.Generic;

namespace KleeneStar.Portal.WebDomain
{
    /// <summary>
    /// What somebody tells others about an article.
    /// </summary>
    public sealed class KnowledgeShare
    {
        /// <summary>
        /// Gets whom they tell, as <see cref="KleeneStar.Core.WebPortal.ShareTarget"/> names them.
        /// </summary>
        public IReadOnlyCollection<string> Targets { get; init; } = [];

        /// <summary>
        /// Gets what they add, or null.
        /// </summary>
        public string Message { get; init; }

        /// <summary>
        /// Gets whether the recipients are written to by e-mail as well.
        /// </summary>
        public bool Mail { get; init; }

        /// <summary>
        /// Gets the address of the article in the portal.
        /// </summary>
        public string Address { get; init; }
    }
}
