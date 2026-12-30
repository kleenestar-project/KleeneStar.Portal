using KleeneStar.Core.WebQuickfilter;
using System.Collections.Generic;
using System.Linq;
using WebExpress.WebApp.WebRestApi;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebIndex.Wql;

// The entity type Object collides with System.Object; alias it so the
// prompt type argument reads naturally.
using ObjectEntity = KleeneStar.Model.Entities.Object;

namespace KleeneStar.Portal.WWW.Api._1_.Issues
{
    /// <summary>
    /// Shared base for the issue-list advanced-search prompt endpoints
    /// (<c>Mine/Wql</c> and <c>Org/Wql</c>). The control fetches its history and
    /// lookahead suggestions from this endpoint while the plain-text query is
    /// forwarded to the table endpoint as the <c>q</c> parameter.
    /// </summary>
    public abstract class IssueWqlBase : RestApiWqlPrompt<ObjectEntity>
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        protected IssueWqlBase()
        {
        }

        /// <summary>
        /// Creates the parser the prompt reads with: the framework's without the fields of
        /// the classes, whose names belong to the service team, not to the customers, and without
        /// the text search, the labels and the conditions for open and done, which the list of
        /// requests does not know: it searches what is typed as plain text.
        /// </summary>
        /// <returns>The parser.</returns>
        protected override WqlParser<ObjectEntity> CreateWqlParser()
        {
            var parser = base.CreateWqlParser();

            foreach (var attribute in parser.RegisteredAttributes.Where(ObjectFieldAttributes.IsField).ToList())
            {
                parser.RemoveAttribute(attribute.Name);
            }

            parser.RemovePredicate(WqlFulltext.Name);
            parser.RemovePredicate(WqlLabel.Name);
            parser.RemovePredicate(WqlState.Open);
            parser.RemovePredicate(WqlState.Done);
            parser.Ranking = null;

            return parser;
        }

        /// <summary>
        /// Provides a small set of example queries shown in the prompt history.
        /// </summary>
        /// <param name="request">The request for which to retrieve history.</param>
        /// <returns>The example query history entries.</returns>
        protected override IEnumerable<string> GetHistory(IRequest request)
        {
            yield return "Summary ~ \"Login\"";
            yield return "Key ~ \"SD\"";
        }
    }
}
