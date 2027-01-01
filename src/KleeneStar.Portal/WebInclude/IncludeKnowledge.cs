using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebInclude;

namespace KleeneStar.Portal.WebInclude
{
    /// <summary>
    /// Shows the articles of a knowledge base, and those that may solve the problem of a new request.
    /// </summary>
    [Asset("/assets/js/kleenestar.portal.knowledge.feed.js")]
    [Asset("/assets/js/kleenestar.portal.knowledge.solutions.js")]
    public sealed class IncludeKnowledge : IInclude
    {
    }
}
