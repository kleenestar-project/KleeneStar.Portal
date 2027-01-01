using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebManager;
using KleeneStar.Core.WebParameter;
using KleeneStar.Core.WebPortal;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebDomain;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebIndex.Queries;

namespace KleeneStar.Portal.WebManager
{
    using ObjectEntity = KleeneStar.Model.Entities.Object;

    /// <summary>
    /// The knowledge bases of the portals: what a customer finds and reads there.
    /// </summary>
    /// <remarks>
    /// A customer has no permission in the workspace the articles are written in, so they are read
    /// without the operator-side narrowing and judged by a rule of the portal: the portal is visible
    /// to the caller, the class belongs to its knowledge base, the article is published, and its
    /// security level, if it has one, clears the caller.
    /// </remarks>
    public sealed partial class PortalManager
    {
        /// <summary>
        /// The weight of a word in the title; one in the text counts once.
        /// </summary>
        private const double TitleWeight = 3;

        /// <summary>
        /// The share of the best score a suggestion has to reach; below it the article shares
        /// just a word with the description.
        /// </summary>
        private const double SuggestionThreshold = 0.4;

        /// <summary>
        /// The number of words of a description an article has to mention: a quarter of them, and
        /// never more than these.
        /// </summary>
        private const int MaxLeastWords = 3;

        /// <summary>
        /// The length of the teaser the knowledge base shows of an article, that of the news.
        /// </summary>
        private const int TeaserLength = 320;

        /// <summary>
        /// The number of pictures shown beside a teaser.
        /// </summary>
        private const int MaxImages = 5;

        /// <summary>
        /// The number of articles whose words are remembered.
        /// </summary>
        private const int MaxRememberedTexts = 5000;

        /// <summary>
        /// The words of the articles read so far. Reading the words out of a document is the
        /// expensive part of a search.
        /// </summary>
        private static readonly ConcurrentDictionary<Guid, ArticleText> _articleTexts = new();

        /// <summary>
        /// Determines whether a portal has a knowledge base.
        /// </summary>
        /// <param name="portalKey">The portal.</param>
        /// <returns><see langword="true"/> when the caller sees the portal and it has one.</returns>
        public bool HasKnowledge(string portalKey)
        {
            return VisiblePortals(portalKey).Any(x => CoreHub.ServicePortalManager.GetKnowledgeClasses(x).Count > 0);
        }

        /// <summary>
        /// Searches the knowledge base of a portal.
        /// </summary>
        /// <param name="portalKey">The portal.</param>
        /// <param name="search">The words an article has to contain; nothing lists every article.</param>
        /// <returns>The articles without their text, the best match first, without words the one
        /// changed last.</returns>
        public IReadOnlyList<KnowledgeArticle> SearchKnowledge(string portalKey, string search)
        {
            var terms = KnowledgeText.SearchTerms(search);
            var articles = ReadArticles(VisiblePortals(portalKey));

            return [.. Rank(articles, terms, KnowledgeText.Contains)
                .Where(x => x.Hits == terms.Count)
                .Select(x => ToArticle(x.Article, terms) with { Excerpt = KnowledgeText.Excerpt(x.Article.Text, terms, TeaserLength) })];
        }

        /// <summary>
        /// Suggests the articles that may solve a problem, from every portal the caller sees.
        /// </summary>
        /// <param name="problem">What the caller wrote about the problem.</param>
        /// <returns>The articles, the best match first, without their text; none while the
        /// description says nothing yet.</returns>
        public IReadOnlyList<KnowledgeArticle> SuggestKnowledge(string problem)
        {
            var terms = KnowledgeText.ProblemTerms(problem);

            if (terms.Count == 0)
            {
                return [];
            }

            // the articles found stand in the way of a request, so one that shares a single word
            // with a whole story is none of them
            var least = Math.Min(MaxLeastWords, (terms.Count + 3) / 4);
            var ranked = Rank(ReadArticles(GetVisiblePortals(Viewer.Resolve(null).Id)), terms, KnowledgeText.Mentions)
                .Where(x => x.Hits >= least)
                .ToList();

            return [.. ranked
                .Where(x => x.Score >= ranked[0].Score * SuggestionThreshold)
                .Select(x => ToArticle(x.Article, terms))];
        }

        /// <summary>
        /// Returns an article of the knowledge base of a portal.
        /// </summary>
        /// <param name="portalKey">The portal.</param>
        /// <param name="articleKey">The key of the article.</param>
        /// <returns>The article with its text, or null when the caller finds none there.</returns>
        public KnowledgeArticle GetKnowledgeArticle(string portalKey, string articleKey)
        {
            return FindArticle(portalKey, articleKey, out var portal) is not { } entity
                ? null
                : new KnowledgeArticle
                {
                    Id = entity.Id,
                    PortalKey = portal.Key,
                    Key = entity.Key,
                    Title = entity.Summary,
                    Excerpt = KnowledgeText.Excerpt(ProseText.ToPlainText(entity.Description), []),
                    Content = ProseText.ToDocument(entity.Description),
                    Updated = entity.Updated
                };
        }

        /// <summary>
        /// Tells others about an article. A share opens nothing: whoever does not see the portal
        /// or is not cleared for the article is left out.
        /// </summary>
        /// <param name="portalKey">The portal.</param>
        /// <param name="articleKey">The key of an article the caller reads there.</param>
        /// <param name="share">Whom they tell and what they add.</param>
        /// <param name="request">The request.</param>
        /// <returns>The i18n key of what stands against it, or null when they were told.</returns>
        public string ShareKnowledgeArticle(string portalKey, string articleKey, KnowledgeShare share, IRequest request)
        {
            ArgumentNullException.ThrowIfNull(share);

            if (FindArticle(portalKey, articleKey, out var portal) is not { } entity)
            {
                return "kleenestar.portal:knowledge.article.not-found";
            }

            if (share.Message?.Trim().Length > ObjectShareNotices.MaxMessage)
            {
                return "kleenestar.core:object.share.message.toolong";
            }

            // the article is published, which the caller sees; the rest of the rule asks who reads
            bool Reads(Guid id) => GetVisiblePortals(id).Any(x => x.Id == portal.Id)
                && CoreHub.SecurityLevelManager.IsCleared(id, entity.SecurityLevelId);

            // what the dialog did not offer is not accepted from a hand-made request either
            var viewer = Viewer.Resolve(null);
            var offered = GetShareTargets(viewer.Id).Select(x => x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var chosen = new List<(char Kind, Guid Id)>();

            foreach (var target in share.Targets.Where(offered.Contains))
            {
                if (ShareTarget.TryParse(target, out var kind, out var id))
                {
                    chosen.Add((kind, id));
                }
            }

            IEnumerable<Guid> Chosen(char kind) => chosen.Where(x => x.Kind == kind).Select(x => x.Id);

            var readers = ObjectShareNotices
                .AccountsOf(Chosen(ShareTarget.PersonKind), Chosen(ShareTarget.GroupKind), Chosen(ShareTarget.OrganizationKind))
                .Where(x => x.Id != viewer.Id && Reads(x.Id))
                .ToList();
            var written = share.Mail ? readers.Where(ObjectShareNotices.HasAddress).ToList() : [];
            var refusal = readers.Count == 0 ? "kleenestar.portal:knowledge.share.nobody"
                : !share.Mail ? null
                : !ObjectShareNotices.CanMail ? "kleenestar.core:object.share.mail.off"
                : written.Count == 0 ? "kleenestar.core:object.share.mail.nobody"
                : written.Count > ObjectShareNotices.MaxRecipients ? "kleenestar.core:object.share.mail.toomany"
                : null;

            if (refusal is not null)
            {
                return refusal;
            }

            var place = new SharePlace(entity.Summary, share.Address, Reads);

            ObjectShareNotices.Notify(entity, viewer.Id, written, share.Message, mailed: true, place);
            ObjectShareNotices.Notify(entity, viewer.Id, readers.Except(written), share.Message, mailed: false, place);

            if (share.Mail)
            {
                ObjectShareNotices.Mail(entity, viewer.Id, written, [], share.Message, request, place);
            }

            return null;
        }

        /// <summary>
        /// Returns the object an article is.
        /// </summary>
        /// <param name="portalKey">The portal.</param>
        /// <param name="articleKey">The key of the article.</param>
        /// <param name="portal">The portal, or null when the caller does not see it.</param>
        /// <returns>The object, or null when the caller finds no such article there.</returns>
        private ObjectEntity FindArticle(string portalKey, string articleKey, out ServicePortal portal)
        {
            portal = VisiblePortals(portalKey).FirstOrDefault();

            if (portal is null || string.IsNullOrWhiteSpace(articleKey))
            {
                return null;
            }

            ObjectEntity entity;

            // a customer holds no grant in the workspace; IsKnowledgeOf judges instead
            using (CoreHub.SecurityLevelManager?.BeginUnrestricted())
            {
                entity = CoreHub.ObjectManager.GetObjectByKey(articleKey.Trim());
            }

            return IsKnowledgeOf(entity, [portal]) ? entity : null;
        }

        /// <summary>
        /// Returns a portal when the caller sees it.
        /// </summary>
        /// <param name="portalKey">The key of the portal.</param>
        /// <returns>The portal, or none.</returns>
        private List<ServicePortal> VisiblePortals(string portalKey)
        {
            return [.. GetVisiblePortals(Viewer.Resolve(null).Id)
                .Where(x => string.Equals(x.Key, portalKey, StringComparison.OrdinalIgnoreCase))];
        }

        /// <summary>
        /// Determines whether the caller reads an object as an article of one of the portals.
        /// </summary>
        /// <param name="entity">The object, read without the operator-side narrowing.</param>
        /// <param name="portals">Portals the caller sees.</param>
        /// <returns><see langword="true"/> when they do.</returns>
        private static bool IsKnowledgeOf(ObjectEntity entity, IEnumerable<ServicePortal> portals)
        {
            if (entity is null || entity.State != WorkspaceState.Active
                || !CoreHub.SecurityLevelManager.IsCleared(Viewer.Resolve(null).Id, entity.SecurityLevelId))
            {
                return false;
            }

            var cls = portals
                .SelectMany(CoreHub.ServicePortalManager.GetKnowledgeClasses)
                .FirstOrDefault(x => x.Id == entity.ClassId);

            return cls is not null
                && CoreHub.WorkspaceManager.GetWorkspace(cls.WorkspaceId)?.HomeId != entity.Id
                && PublishedIds(cls, [entity.Id]).Contains(entity.Id);
        }

        /// <summary>
        /// Reads the published articles of portals, each once.
        /// </summary>
        /// <param name="portals">Portals the caller sees.</param>
        /// <returns>The articles, the one changed last first.</returns>
        private static List<ArticleText> ReadArticles(IEnumerable<ServicePortal> portals)
        {
            var portalOf = new Dictionary<Guid, string>();
            var classes = new List<Class>();

            foreach (var portal in portals)
            {
                foreach (var cls in CoreHub.ServicePortalManager.GetKnowledgeClasses(portal).Where(x => portalOf.TryAdd(x.Id, portal.Key)))
                {
                    classes.Add(cls);
                }
            }

            if (classes.Count == 0)
            {
                return [];
            }

            var classIds = classes.Select(x => x.Id).ToList();

            // a home page is the cover of its workspace, not an article
            var homeIds = classes
                .Select(x => CoreHub.WorkspaceManager.GetWorkspace(x.WorkspaceId)?.HomeId ?? Guid.Empty)
                .Where(x => x != Guid.Empty)
                .Distinct()
                .ToList();

            // the clearance is asked for before the narrowing is lifted, which would lift it too
            var query = CoreHub.SecurityLevelManager.Restrict
            (
                new Query<ObjectEntity>()
                    .Where(x => classIds.Contains(x.ClassId) && x.State == WorkspaceState.Active && !homeIds.Contains(x.Id)),
                Viewer.Resolve(null).Id
            );

            using var unrestricted = CoreHub.SecurityLevelManager.BeginUnrestricted();

            var texts = CoreHub.ObjectManager.GetTexts(query).ToLookup(x => x.ClassId);

            return [.. classes
                .SelectMany(cls =>
                {
                    var published = PublishedIds(cls, [.. texts[cls.Id].Select(x => x.Id)]);

                    return texts[cls.Id]
                        .Where(x => published.Contains(x.Id))
                        .Select(x => Remember(x.Id, x.Key, x.Summary, x.Description) with { PortalKey = portalOf[cls.Id], Updated = x.Updated });
                })
                .OrderByDescending(x => x.Updated)
                .ThenBy(x => x.Title, StringComparer.CurrentCultureIgnoreCase)];
        }

        /// <summary>
        /// Returns which objects of a class are published: those in a state of the category done,
        /// or every one of a class without a workflow. One without a state, or in a state nobody
        /// knows, is still being written.
        /// </summary>
        /// <param name="cls">The class.</param>
        /// <param name="objectIds">The objects.</param>
        /// <returns>The ids of the published ones.</returns>
        private static HashSet<Guid> PublishedIds(Class cls, IReadOnlyCollection<Guid> objectIds)
        {
            // the workflow may come from a base class
            var workflow = ClassFields.Active(cls.Id).FirstOrDefault(x => x.FieldType == FieldType.Workflow);

            if (workflow is null)
            {
                return [.. objectIds];
            }

            var context = new ClassContext
            {
                Class = cls,
                WorkflowField = workflow,
                Statuses = [.. new[] { cls.Id, workflow.ClassId }
                    .Distinct()
                    .SelectMany(x => CoreHub.StatusManager.GetStatuses(new ClassIdParameter(x)))
                    .Where(x => x.State == StatusState.Active)],
                Categories = CoreHub.StatusManager
                    .GetStatusCategories(new Query<StatusCategory>())
                    .ToDictionary(x => x.Id)
            };

            return [.. CoreHub.ValueManager
                .GetData(objectIds, [workflow.Id])
                .Where(x => ResolveStatus(context, x.Value) is { } status && MapCategoryName(context, status) == "done")
                .Select(x => x.Key.ObjectId)];
        }

        /// <summary>
        /// Returns the words of an article, read again only when its title or text changed.
        /// </summary>
        /// <param name="id">The id of the object.</param>
        /// <param name="key">The key.</param>
        /// <param name="title">The title.</param>
        /// <param name="description">The stored text.</param>
        /// <returns>The article.</returns>
        private static ArticleText Remember(Guid id, string key, string title, string description)
        {
            if (_articleTexts.TryGetValue(id, out var known)
                && known.Key == key && known.Title == title && known.Description == description)
            {
                return known;
            }

            // articles that are gone are never asked for again; starting over drops them
            if (_articleTexts.Count >= MaxRememberedTexts)
            {
                _articleTexts.Clear();
            }

            var text = ProseText.ToPlainText(description) ?? string.Empty;

            return _articleTexts[id] = new ArticleText
            {
                Id = id,
                Key = key,
                Title = title,
                Description = description,
                Text = text,
                Images = [.. ProseText.Images(description).Take(MaxImages)],
                FoldedTitle = KnowledgeText.Fold($"{key} {title}"),
                FoldedText = KnowledgeText.Fold(text)
            };
        }

        /// <summary>
        /// Orders articles by how well they match. A word few articles have tells more than one
        /// most of them have, and one in the title more than one in the text.
        /// </summary>
        /// <param name="articles">The articles, in the order that decides between equals.</param>
        /// <param name="terms">The stems searched for.</param>
        /// <param name="matches">Determines whether a folded text has a stem.</param>
        /// <returns>The articles with their score and the number of stems found in them.</returns>
        private static IEnumerable<(ArticleText Article, double Score, int Hits)> Rank
        (
            IReadOnlyCollection<ArticleText> articles,
            IReadOnlyList<string> terms,
            Func<string, string, bool> matches
        )
        {
            var found = terms
                .Select(term => articles
                    .Select(x => (Title: matches(x.FoldedTitle, term), Text: matches(x.FoldedText, term)))
                    .ToList())
                .ToList();
            var weights = found
                .Select(x => Math.Log(1 + ((double)articles.Count / Math.Max(1, x.Count(y => y.Title || y.Text)))))
                .ToList();

            return articles
                .Select((article, i) =>
                {
                    var score = 0d;
                    var hits = 0;

                    for (var t = 0; t < terms.Count; t++)
                    {
                        var (title, text) = found[t][i];

                        score += weights[t] * ((title ? TitleWeight : 0) + (text ? 1 : 0));
                        hits += title || text ? 1 : 0;
                    }

                    return (article, score, hits);
                })
                .OrderByDescending(x => x.score);
        }

        /// <summary>
        /// Projects an article for a list.
        /// </summary>
        /// <param name="article">The article.</param>
        /// <param name="terms">The stems searched for.</param>
        /// <returns>The projection, without the text.</returns>
        private static KnowledgeArticle ToArticle(ArticleText article, IReadOnlyList<string> terms)
        {
            return new KnowledgeArticle
            {
                Id = article.Id,
                PortalKey = article.PortalKey,
                Key = article.Key,
                Title = article.Title,
                Excerpt = KnowledgeText.Excerpt(article.Text, terms),
                Images = article.Images,
                Updated = article.Updated
            };
        }

        /// <summary>
        /// The words of an article.
        /// </summary>
        private sealed record ArticleText
        {
            /// <summary>Gets the id of the object.</summary>
            public Guid Id { get; init; }

            /// <summary>Gets the key of the portal the article was found in.</summary>
            public string PortalKey { get; init; }

            /// <summary>Gets the key.</summary>
            public string Key { get; init; }

            /// <summary>Gets the title.</summary>
            public string Title { get; init; }

            /// <summary>Gets the text as it is stored.</summary>
            public string Description { get; init; }

            /// <summary>Gets the plain text.</summary>
            public string Text { get; init; }

            /// <summary>Gets the addresses of the first pictures.</summary>
            public IReadOnlyList<string> Images { get; init; }

            /// <summary>Gets when the article was changed last.</summary>
            public DateTime Updated { get; init; }

            /// <summary>Gets key and title in the form they are searched in.</summary>
            public string FoldedTitle { get; init; }

            /// <summary>Gets the text in the form it is searched in.</summary>
            public string FoldedText { get; init; }
        }
    }
}
