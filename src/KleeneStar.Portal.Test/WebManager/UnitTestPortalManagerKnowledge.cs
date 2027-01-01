using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebPortal;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebManager;
using ObjectEntity = KleeneStar.Model.Entities.Object;

namespace KleeneStar.Portal.Test.WebManager
{
    /// <summary>
    /// Provides unit tests for the knowledge bases of the portals. What a customer reads there
    /// stands in a workspace they have no permission in, so what the rule refuses counts as much as
    /// what it opens.
    /// </summary>
    public partial class UnitTestPortalManager
    {
        private static readonly Guid KnowledgeClassId = Guid.Parse("1E0E0E0E-0E0E-4E0E-8E0E-0E0E0E0E0E01");
        private static readonly Guid KnowledgeFieldId = Guid.Parse("1E0E0E0E-0E0E-4E0E-8E0E-0E0E0E0E0E02");

        /// <summary>
        /// Verifies that the articles reach everybody who sees the portal and nobody else, also when
        /// the workspace is closed to them.
        /// </summary>
        [Fact]
        public void Knowledge_ReachesWhoeverSeesThePortal()
        {
            // arrange
            const string database = nameof(Knowledge_ReachesWhoeverSeesThePortal);
            var manager = SeedKnowledge(database, "acme", AcmeTenantId);
            AddArticle(database, "KB-1", "Reset the password", "Open the profile.");
            CloseDesk(database);

            // act & validation
            Assert.Equal(["KB-1"], Find(manager, ActingIdentityId, "acme", null));
            Assert.Equal("Reset the password", Read(manager, ActingIdentityId, "acme", "KB-1")?.Title);

            foreach (var stranger in new[] { GlobexMemberIdentityId, TenantlessIdentityId, Guid.Empty })
            {
                Assert.Empty(Find(manager, stranger, "acme", null));
                Assert.Null(Read(manager, stranger, "acme", "KB-1"));
                Assert.Empty(Suggest(manager, stranger, "password"));
                Assert.False(Has(manager, stranger, "acme"));
            }
        }

        /// <summary>
        /// Verifies that only what is published is an article: not a draft, not one without a state
        /// or in a state nobody knows, not an archived one.
        /// </summary>
        [Fact]
        public void Knowledge_ShowsPublishedArticlesOnly()
        {
            // arrange
            const string database = nameof(Knowledge_ShowsPublishedArticlesOnly);
            var manager = SeedKnowledge(database, "open");
            AddArticle(database, "KB-1", "Published", "Text", "Published");
            AddArticle(database, "KB-2", "Draft", "Text", "Draft");
            AddArticle(database, "KB-3", "Stateless", "Text", null);
            AddArticle(database, "KB-4", "Unknown", "Text", "Something else");
            AddArticle(database, "KB-5", "Archived", "Text", "Published", x => x.State = WorkspaceState.Archived);

            // act & validation
            Assert.Equal(["KB-1"], Find(manager, ActingIdentityId, "open", null));
            Assert.NotNull(Read(manager, ActingIdentityId, "open", "KB-1"));

            foreach (var key in new[] { "KB-2", "KB-3", "KB-4", "KB-5", "KB-99", null })
            {
                Assert.Null(Read(manager, ActingIdentityId, "open", key));
            }
        }

        /// <summary>
        /// Verifies that the objects of a class without a workflow are articles as they are, and that
        /// the workflow of a base class counts like one of the class itself.
        /// </summary>
        [Fact]
        public void Knowledge_FollowsTheWorkflowOfTheClassAndItsBase()
        {
            // arrange
            const string database = nameof(Knowledge_FollowsTheWorkflowOfTheClassAndItsBase);
            var manager = SeedKnowledge(database, "open");
            var plain = Guid.NewGuid();
            var derived = Guid.NewGuid();

            using (var db = PortalHubFixture.CreateDbContext(database))
            {
                db.Classes.Add(new Class { Id = plain, Name = "Notes", Kind = ObjectKind.Document, WorkspaceId = WorkspaceId });
                db.Classes.Add(new Class { Id = derived, Name = "Guide", Kind = ObjectKind.Document, WorkspaceId = WorkspaceId, InheritedId = KnowledgeClassId, AccessModifier = AccessModifier.Public });
                db.Classes.Single(x => x.Id == KnowledgeClassId).AccessModifier = AccessModifier.Public;
                db.Fields.Single(x => x.Id == KnowledgeFieldId).AccessModifier = AccessModifier.Public;
                db.ServicePortals.Single(x => x.Key == "open").KnowledgeClassIds = [KnowledgeClassId, plain, derived];
                db.SaveChanges();
            }

            AddArticle(database, "KB-1", "Without workflow", "Text", null, x => x.ClassId = plain);
            AddArticle(database, "KB-2", "Derived draft", "Text", "Draft", x => x.ClassId = derived);
            AddArticle(database, "KB-3", "Derived published", "Text", "Published", x => x.ClassId = derived);

            // act & validation
            Assert.Equal(["KB-1", "KB-3"], Find(manager, ActingIdentityId, "open", null).Order());
            Assert.Null(Read(manager, ActingIdentityId, "open", "KB-2"));
        }

        /// <summary>
        /// Verifies that a security level keeps an article from everybody its groups do not name.
        /// </summary>
        [Fact]
        public void Knowledge_RespectsTheSecurityLevel()
        {
            // arrange
            const string database = nameof(Knowledge_RespectsTheSecurityLevel);
            var manager = SeedKnowledge(database, "open");
            var cleared = Guid.NewGuid();
            var closed = Guid.NewGuid();

            using (var db = PortalHubFixture.CreateDbContext(database))
            {
                db.SecurityLevels.Add(new SecurityLevel { Id = cleared, Name = "Signed in", ClassId = KnowledgeClassId, State = SecurityLevelState.Active, PermittedGroupIds = [Group.AuthenticatedId] });
                db.SecurityLevels.Add(new SecurityLevel { Id = closed, Name = "Closed", ClassId = KnowledgeClassId, State = SecurityLevelState.Active, PermittedGroupIds = [] });
                db.SaveChanges();
            }

            var article = AddArticle(database, "KB-1", "Everybody signed in", "Text", "Published", x => x.SecurityLevelId = cleared);
            var secret = AddArticle(database, "KB-2", "Nobody", "Text", "Published", x => x.SecurityLevelId = closed);
            var picture = AddPicture(database, secret, TenantlessIdentityId);
            Describe(database, secret, Document(picture));

            // act & validation
            Assert.NotEqual(article, secret);
            Assert.Equal(["KB-1"], Find(manager, ActingIdentityId, "open", null));
            Assert.Empty(Suggest(manager, ActingIdentityId, "nobody"));
            Assert.NotNull(Read(manager, ActingIdentityId, "open", "KB-1"));
            Assert.Null(Read(manager, ActingIdentityId, "open", "KB-2"));
            Assert.False(Shows(manager, ActingIdentityId, picture));
        }

        /// <summary>
        /// Verifies that a portal shows the articles of its own classes: nothing of another portal,
        /// no request, and neither the home page nor an archived workspace.
        /// </summary>
        [Fact]
        public void Knowledge_KeepsToTheClassesOfThePortal()
        {
            // arrange
            const string database = nameof(Knowledge_KeepsToTheClassesOfThePortal);
            var manager = SeedKnowledge(database, "open");
            SeedPortal(database, "bare");
            AddArticle(database, "KB-1", "Article", "Text");
            var home = AddArticle(database, "KB-2", "Home", "Text");

            using (var db = PortalHubFixture.CreateDbContext(database))
            {
                db.Workspaces.Single(x => x.Id == WorkspaceId).HomeId = home;
                db.SaveChanges();
            }

            // act & validation
            Assert.Equal(["KB-1"], Find(manager, ActingIdentityId, "open", null));
            Assert.Null(Read(manager, ActingIdentityId, "open", "KB-2"));
            Assert.Null(Read(manager, ActingIdentityId, "open", "SD-1"));
            Assert.False(Has(manager, ActingIdentityId, "bare"));
            Assert.Null(Read(manager, ActingIdentityId, "bare", "KB-1"));

            using (var db = PortalHubFixture.CreateDbContext(database))
            {
                db.Workspaces.Single(x => x.Id == WorkspaceId).State = WorkspaceState.Archived;
                db.SaveChanges();
            }

            Assert.False(Has(manager, ActingIdentityId, "open"));
            Assert.Null(Read(manager, ActingIdentityId, "open", "KB-1"));
        }

        /// <summary>
        /// Verifies that a search asks for every word, whatever its case, accents and ending, and
        /// ranks a word in the title first.
        /// </summary>
        [Fact]
        public void SearchKnowledge_FindsEveryWord()
        {
            // arrange
            const string database = nameof(SearchKnowledge_FindsEveryWord);
            var manager = SeedKnowledge(database, "open");
            AddArticle(database, "KB-1", "Drucker einrichten", "Den Netzwerkdrucker hinzuf\u00fcgen.");
            AddArticle(database, "KB-2", "Passwort zur\u00fccksetzen", "\u00d6ffne das Profil. Der Drucker spielt keine Rolle.");
            AddArticle(database, "KB-3", "VPN", ProseText.ForStorage("Verbindung & Zertifikat"));

            // act & validation
            IEnumerable<string> Keys(string search) => Find(manager, ActingIdentityId, "open", search);

            Assert.Equal(["KB-1", "KB-2"], Keys("DRUCKERN"));
            Assert.Equal(["KB-2"], Keys("passw\u00f6rter profil"));
            Assert.Equal(["KB-2"], Keys("Wie kann ich mein Passwort zurucksetzen?"));
            Assert.Equal(["KB-3"], Keys("zertif"));
            Assert.Equal(["KB-3"], Keys("kb-3"));
            Assert.Empty(Keys("passwort zertifikat"));
            Assert.Equal(3, Keys("  ").Count());
        }

        /// <summary>
        /// Verifies that the articles are listed the one changed last first, each with the date and
        /// its first pictures, and that a search puts the best match first instead.
        /// </summary>
        [Fact]
        public void SearchKnowledge_ListsTheNewestFirst()
        {
            // arrange
            const string database = nameof(SearchKnowledge_ListsTheNewestFirst);
            const string picture = "{\"type\":\"image\",\"attrs\":{\"src\":\"/preview?id=1\"}}";
            var manager = SeedKnowledge(database, "open");
            var changed = new DateTime(2026, 5, 4, 12, 0, 0, DateTimeKind.Utc);
            AddArticle(database, "KB-1", "Printer", "Old", change: x => x.Updated = changed);
            AddArticle(database, "KB-2", "Network", "{\"version\":1,\"doc\":{\"type\":\"doc\",\"children\":[" + picture + "]}}", change: x => x.Updated = changed.AddDays(2));
            AddArticle(database, "KB-3", "Mail", "About a printer", change: x => x.Updated = changed.AddDays(1));

            using var acting = ActAs(ActingIdentityId);

            // act
            var listed = manager.SearchKnowledge("open", null);
            var found = manager.SearchKnowledge("open", "printer");

            // validation
            Assert.Equal(["KB-2", "KB-3", "KB-1"], listed.Select(x => x.Key));
            Assert.Equal(["KB-1", "KB-3"], found.Select(x => x.Key));
            Assert.Equal(changed, listed[2].Updated);
            Assert.Equal(["/preview?id=1"], listed[0].Images);
            Assert.Empty(listed[1].Images);
        }

        /// <summary>
        /// Verifies that the excerpt shows the place a word was found at, as plain text.
        /// </summary>
        [Fact]
        public void SearchKnowledge_ShowsThePassage()
        {
            // arrange
            const string database = nameof(SearchKnowledge_ShowsThePassage);
            var manager = SeedKnowledge(database, "open");
            AddArticle(database, "KB-1", "Long", string.Join(' ', Enumerable.Repeat("filler", 200)) + " certificate at the end");

            using var acting = ActAs(ActingIdentityId);

            // act
            var hit = Assert.Single(manager.SearchKnowledge("open", "certificates"));
            var listed = Assert.Single(manager.SearchKnowledge("open", null));

            // validation
            Assert.StartsWith("\u2026", hit.Excerpt);
            Assert.EndsWith("certificate at the end", hit.Excerpt);
            Assert.StartsWith("filler", listed.Excerpt);
            Assert.EndsWith("\u2026", listed.Excerpt);
            Assert.InRange(listed.Excerpt.Length, 300, 321);
            Assert.Null(hit.Content);
        }

        /// <summary>
        /// Verifies that a description in whole sentences finds the article about its problem, and
        /// that words every sentence has find nothing.
        /// </summary>
        [Fact]
        public void SuggestKnowledge_FindsTheArticleOfTheProblem()
        {
            // arrange
            const string database = nameof(SuggestKnowledge_FindsTheArticleOfTheProblem);
            var manager = SeedKnowledge(database, "open");
            AddArticle(database, "KB-1", "Drucker druckt Streifen", "Die Trommel reinigen.");
            AddArticle(database, "KB-2", "Passwort vergessen", "Das Kennwort selbst \u00e4ndern.");
            AddArticle(database, "KB-3", "Urlaub beantragen", "Der Antrag geht an die Leitung.");

            // act & validation
            Assert.Equal("KB-1", Suggest(manager, ActingIdentityId, "Hallo, unsere Drucker haben seit gestern schwarze Streifen").First());
            Assert.Equal(["KB-2"], Suggest(manager, ActingIdentityId, "Ich habe mein Passwort vergessen"));
            Assert.Empty(Suggest(manager, ActingIdentityId, "Hallo, ich habe ein Problem, bitte um Hilfe"));
            Assert.Empty(Suggest(manager, ActingIdentityId, "Kaffeemaschine"));
            Assert.Empty(Suggest(manager, ActingIdentityId, null));
        }

        /// <summary>
        /// Verifies that the suggestions come from every portal the caller sees, each article once,
        /// and from no other.
        /// </summary>
        [Fact]
        public void SuggestKnowledge_LooksInEveryVisiblePortal()
        {
            // arrange
            const string database = nameof(SuggestKnowledge_LooksInEveryVisiblePortal);
            var manager = SeedKnowledge(database, "globex", GlobexTenantId);
            SeedPortal(database, "bare");
            AddArticle(database, "KB-1", "Passwort vergessen", "Text");

            // act & validation
            Assert.Empty(Suggest(manager, ActingIdentityId, "Passwort"));
            Assert.Equal(["KB-1"], Suggest(manager, GlobexMemberIdentityId, "Passwort"));

            Name(database, SeedPortal(database, "first"));
            Name(database, SeedPortal(database, "second"));

            Assert.Equal(["KB-1"], Suggest(manager, ActingIdentityId, "Passwort"));
        }

        /// <summary>
        /// Verifies that an article which shares a single word with a longer description is not
        /// suggested: what is found stands in the way of the request.
        /// </summary>
        [Fact]
        public void SuggestKnowledge_LeavesOutAChanceHit()
        {
            // arrange
            const string database = nameof(SuggestKnowledge_LeavesOutAChanceHit);
            var manager = SeedKnowledge(database, "open");
            AddArticle(database, "KB-1", "Urlaub beantragen", "Der Antrag liegt beim Drucker im Flur.");

            // act & validation
            Assert.Equal(["KB-1"], Suggest(manager, ActingIdentityId, "Drucker"));
            Assert.Empty(Suggest(manager, ActingIdentityId, "Unser Drucker meldet Papierstau, obwohl Fach zwei leer wirkt"));
        }

        /// <summary>
        /// Verifies that a changed article is searched by its new words.
        /// </summary>
        [Fact]
        public void SearchKnowledge_FollowsAChange()
        {
            // arrange
            const string database = nameof(SearchKnowledge_FollowsAChange);
            var manager = SeedKnowledge(database, "open");
            var article = AddArticle(database, "KB-1", "Title", "Before");

            Assert.Single(Find(manager, ActingIdentityId, "open", "before"));

            // act
            Describe(database, article, "Afterwards");

            // validation
            Assert.Empty(Find(manager, ActingIdentityId, "open", "before"));
            Assert.Single(Find(manager, ActingIdentityId, "open", "afterwards"));
        }

        /// <summary>
        /// Verifies that the picture in the text of an article reaches its readers, a file its text
        /// does not show and the picture of a draft do not.
        /// </summary>
        [Fact]
        public void ShowsAttachment_OfAnArticle_ToItsReaders()
        {
            // arrange
            const string database = nameof(ShowsAttachment_OfAnArticle_ToItsReaders);
            var manager = SeedKnowledge(database, "acme", AcmeTenantId);
            var article = AddArticle(database, "KB-1", "Article", "Text");
            var draft = AddArticle(database, "KB-2", "Draft", "Text", "Draft");
            var picture = AddPicture(database, article, TenantlessIdentityId);
            var loose = AddPicture(database, article, TenantlessIdentityId);
            var unpublished = AddPicture(database, draft, TenantlessIdentityId);
            Describe(database, article, Document(picture));
            Describe(database, draft, Document(unpublished));
            CloseDesk(database);

            // act & validation
            Assert.True(Shows(manager, ActingIdentityId, picture));
            Assert.False(Shows(manager, ActingIdentityId, loose));
            Assert.False(Shows(manager, ActingIdentityId, unpublished));
            Assert.False(Shows(manager, GlobexMemberIdentityId, picture));
            Assert.False(Shows(manager, Guid.Empty, picture));
        }

        /// <summary>
        /// Seeds the portal world with a document class that has a workflow and a portal whose
        /// knowledge base it is.
        /// </summary>
        private static PortalManager SeedKnowledge(string database, string portalKey, params Guid[] tenants)
        {
            var manager = Seed(database);

            using (var db = PortalHubFixture.CreateDbContext(database))
            {
                db.Classes.Add(new Class { Id = KnowledgeClassId, Name = "Knowledge", Kind = ObjectKind.Document, WorkspaceId = WorkspaceId });
                db.Fields.Add(new Field { Id = KnowledgeFieldId, Name = "State", ClassId = KnowledgeClassId, FieldType = FieldType.Workflow, State = FieldState.Active });
                db.Statuses.Add(new Status { Id = Guid.NewGuid(), Name = "Draft", ClassId = KnowledgeClassId, CategoryId = CategoryTodoId, State = StatusState.Active });
                db.Statuses.Add(new Status { Id = Guid.NewGuid(), Name = "Published", ClassId = KnowledgeClassId, CategoryId = CategoryDoneId, State = StatusState.Active });
                db.SaveChanges();
            }

            Name(database, SeedPortal(database, portalKey, tenants));

            return manager;
        }

        /// <summary>
        /// Makes the knowledge class the knowledge base of a portal.
        /// </summary>
        private static void Name(string database, Guid portalId)
        {
            using var db = PortalHubFixture.CreateDbContext(database);
            db.ServicePortals.Single(x => x.Id == portalId).KnowledgeClassIds = [KnowledgeClassId];
            db.SaveChanges();
        }

        /// <summary>
        /// Stores an article.
        /// </summary>
        private static Guid AddArticle(string database, string key, string title, string text, string? state = "Published", Action<ObjectEntity>? change = null)
        {
            var article = new ObjectEntity(Guid.NewGuid())
            {
                Key = key,
                Summary = title,
                Description = text,
                WorkspaceId = WorkspaceId,
                ClassId = KnowledgeClassId,
                CreatorId = TenantlessIdentityId,
                Created = DateTime.UtcNow,
                Updated = DateTime.UtcNow
            };

            change?.Invoke(article);

            using var db = PortalHubFixture.CreateDbContext(database);
            db.Objects.Add(article);

            if (state is not null)
            {
                db.Values.Add(new Value { Id = Guid.NewGuid(), ObjectId = article.Id, FieldId = KnowledgeFieldId, Data = state });
            }

            db.SaveChanges();

            return article.Id;
        }

        /// <summary>
        /// Verifies that a share tells the colleagues who read the article in the portal, with a
        /// link to it there, although the workspace is closed to them.
        /// </summary>
        [Fact]
        public void ShareKnowledgeArticle_TellsWhoeverReadsIt()
        {
            // arrange
            const string database = nameof(ShareKnowledgeArticle_TellsWhoeverReadsIt);
            const string address = "/portal/services/acme/knowledge/KB-1";
            var manager = SeedKnowledge(database, "acme", AcmeTenantId);
            AddArticle(database, "KB-1", "Reset the password", "Open the profile.");
            CloseDesk(database);

            // act
            var told = Share(manager, "KB-1", "Please read.", address, MemberIdentityId);
            var missing = Share(manager, "KB-2", null, address, MemberIdentityId);

            // validation
            Assert.Null(told);
            Assert.Equal("kleenestar.portal:knowledge.article.not-found", missing);

            using var acting = ActAs(MemberIdentityId);
            var notification = Assert.Single(CoreHub.NotificationCenterManager.GetNotifications(null));

            Assert.Equal("Please read.", notification.MessageKey);
            Assert.Equal("Reset the password", notification.Subject);
            Assert.Equal(address, notification.TargetUri);
            Assert.Equal(ActingIdentityId, notification.ActorId);
        }

        /// <summary>
        /// Verifies that a share is refused when it reaches nobody: one outside the circle of the
        /// caller, one who does not see the portal or is not cleared, the caller alone; and that
        /// neither a comment too long nor a mail nobody sends is swallowed.
        /// </summary>
        [Fact]
        public void ShareKnowledgeArticle_RefusesWhatReachesNobody()
        {
            // arrange
            const string database = nameof(ShareKnowledgeArticle_RefusesWhatReachesNobody);
            const string nobody = "kleenestar.portal:knowledge.share.nobody";
            var manager = SeedKnowledge(database, "acme", AcmeTenantId);
            var level = Guid.NewGuid();
            var group = Guid.NewGuid();
            AddArticle(database, "KB-1", "Open", "Text");
            AddArticle(database, "KB-2", "Classified", "Text", change: x => x.SecurityLevelId = level);

            using (var db = PortalHubFixture.CreateDbContext(database))
            {
                var team = new Group { Id = group, Name = "Cleared", State = GroupState.Active };
                db.Groups.Add(team);
                db.Set<IdentityGroupMembership>().Add(new IdentityGroupMembership { Identity = db.Identities.Single(x => x.Id == ActingIdentityId), Group = team });
                db.SecurityLevels.Add(new SecurityLevel { Id = level, Name = "Cleared", ClassId = KnowledgeClassId, State = SecurityLevelState.Active, PermittedGroupIds = [group] });
                db.SaveChanges();
            }

            // act & validation
            Assert.Equal(nobody, Share(manager, "KB-1", null, null, GlobexMemberIdentityId));
            Assert.Equal(nobody, Share(manager, "KB-1", null, null, ActingIdentityId));
            Assert.Equal(nobody, Share(manager, "KB-1", null, null));
            Assert.Equal(nobody, Share(manager, "KB-2", null, null, MemberIdentityId));
            Assert.Equal("kleenestar.core:object.share.message.toolong", Share(manager, "KB-1", new string('x', 501), null, MemberIdentityId));

            using (ActAs(ActingIdentityId))
            {
                Assert.Equal("kleenestar.core:object.share.mail.off", manager.ShareKnowledgeArticle("acme", "KB-1", new() { Targets = [ShareTarget.Person(MemberIdentityId)], Mail = true }, null));
            }

            using var acting = ActAs(MemberIdentityId);
            Assert.Empty(CoreHub.NotificationCenterManager.GetNotifications(null));
        }

        /// <summary>
        /// Shares an article of the portal "acme" as its member.
        /// </summary>
        private static string? Share(PortalManager manager, string articleKey, string? message, string? address, params Guid[] people)
        {
            using var acting = ActAs(ActingIdentityId);

            return manager.ShareKnowledgeArticle("acme", articleKey, new() { Targets = [.. people.Select(ShareTarget.Person)], Message = message, Address = address }, null);
        }

        /// <summary>
        /// Searches a knowledge base as an identity.
        /// </summary>
        private static List<string> Find(PortalManager manager, Guid identityId, string portalKey, string? search)
        {
            using var acting = ActAs(identityId);

            return [.. manager.SearchKnowledge(portalKey, search).Select(x => x.Key)];
        }

        /// <summary>
        /// Asks for suggestions as an identity.
        /// </summary>
        private static List<string> Suggest(PortalManager manager, Guid identityId, string? problem)
        {
            using var acting = ActAs(identityId);

            return [.. manager.SuggestKnowledge(problem).Select(x => x.Key)];
        }

        /// <summary>
        /// Opens an article as an identity.
        /// </summary>
        private static KleeneStar.Portal.WebDomain.KnowledgeArticle? Read(PortalManager manager, Guid identityId, string portalKey, string? articleKey)
        {
            using var acting = ActAs(identityId);

            return manager.GetKnowledgeArticle(portalKey, articleKey);
        }

        /// <summary>
        /// Asks for a knowledge base as an identity.
        /// </summary>
        private static bool Has(PortalManager manager, Guid identityId, string portalKey)
        {
            using var acting = ActAs(identityId);

            return manager.HasKnowledge(portalKey);
        }
    }
}
