using KleeneStar.Core;
using KleeneStar.Core.WebPermission;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebPermission;

namespace KleeneStar.Portal.Test.WebManager
{
    /// <summary>
    /// Provides unit tests for the pictures of a request: whom the portal shows a file to is an
    /// access rule, so what it refuses counts as much as what it opens.
    /// </summary>
    public partial class UnitTestPortalManager
    {
        /// <summary>
        /// Verifies that the picture of a description reaches whoever sees the request, and
        /// nobody else.
        /// </summary>
        [Fact]
        public void ShowsAttachment_OfTheDescription_ToWhoeverSeesTheRequest()
        {
            // arrange
            const string database = nameof(ShowsAttachment_OfTheDescription_ToWhoeverSeesTheRequest);
            var manager = Seed(database);
            var picture = AddPicture(database, MineObjectId, TenantlessIdentityId);
            Describe(database, MineObjectId, Document(picture));

            // act & validation
            Assert.True(Shows(manager, ActingIdentityId, picture));
            Assert.True(Shows(manager, MemberIdentityId, picture));
            Assert.False(Shows(manager, GlobexMemberIdentityId, picture));
            Assert.False(Shows(manager, Guid.Empty, picture));

            // kept to its participants, the request and its picture leave the colleague
            using (ActAs(ActingIdentityId))
            {
                manager.SetRestricted("SD-1", true);
            }

            Assert.True(Shows(manager, ActingIdentityId, picture));
            Assert.False(Shows(manager, MemberIdentityId, picture));
        }

        /// <summary>
        /// Verifies that seeing a request opens none of its files by itself: not one no text
        /// shows, not one of another object, not one held back or deleted.
        /// </summary>
        [Fact]
        public void ShowsAttachment_ThatNoTextOfTheRequestShows_IsRefused()
        {
            // arrange
            const string database = nameof(ShowsAttachment_ThatNoTextOfTheRequestShows_IsRefused);
            var manager = Seed(database);
            var loose = AddPicture(database, MineObjectId, TenantlessIdentityId);
            var foreign = AddPicture(database, GlobexObjectId, GlobexMemberIdentityId);
            var problem = AddPicture(database, InternalObjectId, TenantlessIdentityId);
            var held = AddPicture(database, MineObjectId, TenantlessIdentityId, AttachmentState.Quarantined);
            var deleted = AddPicture(database, MineObjectId, TenantlessIdentityId, AttachmentState.Deleted);
            Describe(database, MineObjectId, Document(foreign, problem, held, deleted));
            Describe(database, InternalObjectId, Document(problem));

            // act & validation
            Assert.All([loose, foreign, problem, held, deleted], x => Assert.False(Shows(manager, ActingIdentityId, x)));
            Assert.False(Shows(manager, ActingIdentityId, null!));
        }

        /// <summary>
        /// Verifies that the picture of a comment reaches the customer with the comment: a public
        /// one does, an internal or a deleted one does not.
        /// </summary>
        [Fact]
        public void ShowsAttachment_OfAComment_FollowsTheAudienceOfTheComment()
        {
            // arrange
            const string database = nameof(ShowsAttachment_OfAComment_FollowsTheAudienceOfTheComment);
            var manager = Seed(database);
            var shown = AddPicture(database, MineObjectId, TenantlessIdentityId);
            var note = AddPicture(database, MineObjectId, TenantlessIdentityId);
            var gone = AddPicture(database, MineObjectId, TenantlessIdentityId);
            Write(database, TenantlessIdentityId, CommentVisibility.Public, CommentState.Active, shown);
            Write(database, TenantlessIdentityId, CommentVisibility.InternalTeam, CommentState.Active, note);
            Write(database, TenantlessIdentityId, CommentVisibility.Public, CommentState.Deleted, gone);

            // act & validation
            Assert.True(Shows(manager, ActingIdentityId, shown));
            Assert.False(Shows(manager, ActingIdentityId, note));
            Assert.False(Shows(manager, ActingIdentityId, gone));
            Assert.False(Shows(manager, GlobexMemberIdentityId, shown));
        }

        /// <summary>
        /// Verifies that a customer does not open a file by writing its address into a comment of
        /// their own, while a file they uploaded themselves is shown.
        /// </summary>
        [Fact]
        public void ShowsAttachment_ACustomerOnlyNames_IsRefused()
        {
            // arrange
            const string database = nameof(ShowsAttachment_ACustomerOnlyNames_IsRefused);
            var manager = Seed(database);
            var note = AddPicture(database, MineObjectId, TenantlessIdentityId);
            var own = AddPicture(database, MineObjectId, ActingIdentityId);
            Write(database, TenantlessIdentityId, CommentVisibility.InternalTeam, CommentState.Active, note);
            Write(database, ActingIdentityId, CommentVisibility.Public, CommentState.Active, note, own);

            // act & validation
            Assert.False(Shows(manager, ActingIdentityId, note));
            Assert.False(Shows(manager, MemberIdentityId, note));
            Assert.True(Shows(manager, ActingIdentityId, own));
        }

        /// <summary>
        /// Verifies that a member of the service team hands out a file a colleague uploaded, and
        /// an internal account that may not read the service desk does not.
        /// </summary>
        /// <param name="member">Whether the author of the comment reads the service desk.</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ShowsAttachment_OfAColleague_TakesTheServiceTeam(bool member)
        {
            // arrange
            var database = nameof(ShowsAttachment_OfAColleague_TakesTheServiceTeam) + member;
            var manager = Seed(database);
            var picture = AddPicture(database, MineObjectId, Guid.NewGuid());
            Write(database, TenantlessIdentityId, CommentVisibility.Public, CommentState.Active, picture);

            if (!member)
            {
                CloseDesk(database);
            }

            // act
            var shown = Shows(manager, ActingIdentityId, picture);

            // validation
            Assert.Equal(member, shown);
        }

        /// <summary>
        /// Verifies that the core finds the audience: public, sealed and built without arguments.
        /// </summary>
        [Fact]
        public void AttachmentAudience_IsFindable()
        {
            var type = typeof(PortalAttachmentAudience);

            Assert.True(type.IsPublic && type.IsSealed);
            Assert.NotNull(type.GetConstructor(Type.EmptyTypes));
            Assert.False(new PortalAttachmentAudience().Reaches(new Attachment()));
        }

        /// <summary>
        /// Keeps the service desk, which every internal account reads without a grant, to a group
        /// nobody belongs to.
        /// </summary>
        private static void CloseDesk(string database)
        {
            using var db = PortalHubFixture.CreateDbContext(database);
            var group = new Group { Name = "Desk members" };
            db.Groups.Add(group);
            db.PermissionAssignments.Add(new PermissionAssignment
            {
                Scope = PermissionScope.Workspace,
                ScopeId = WorkspaceId.ToString(),
                GroupId = group.Id,
                Policy = "workspace_view_policy",
                Created = DateTime.UtcNow
            });

            db.SaveChanges();
        }

        /// <summary>
        /// Asks the manager as an identity.
        /// </summary>
        private static bool Shows(PortalManager manager, Guid identityId, Attachment attachment)
        {
            using var acting = ActAs(identityId);

            return manager.ShowsAttachment(attachment);
        }

        /// <summary>
        /// Stores a picture on an object.
        /// </summary>
        private static Attachment AddPicture(string database, Guid objectId, Guid uploaderId, AttachmentState state = AttachmentState.Active)
        {
            var attachment = new Attachment
            {
                Id = Guid.NewGuid(),
                ObjectId = objectId,
                UploaderId = uploaderId,
                FileName = Guid.NewGuid() + ".png",
                ContentType = "image/png",
                State = state,
                Created = DateTime.UtcNow,
                Updated = DateTime.UtcNow
            };

            using var db = PortalHubFixture.CreateDbContext(database);
            db.Attachments.Add(attachment);
            db.SaveChanges();

            return attachment;
        }

        /// <summary>
        /// Writes the description of an object.
        /// </summary>
        private static void Describe(string database, Guid objectId, string text)
        {
            using var db = PortalHubFixture.CreateDbContext(database);
            db.Objects.First(x => x.Id == objectId).Description = text;
            db.SaveChanges();
        }

        /// <summary>
        /// Writes a comment on the request of the acting customer.
        /// </summary>
        private static void Write(string database, Guid authorId, CommentVisibility visibility, CommentState state, params Attachment[] pictures)
        {
            using var db = PortalHubFixture.CreateDbContext(database);
            db.Comments.Add(new Comment
            {
                Id = Guid.NewGuid(),
                ObjectId = MineObjectId,
                AuthorId = authorId,
                Content = Document(pictures),
                Visibility = visibility,
                State = state,
                Created = DateTime.UtcNow,
                Updated = DateTime.UtcNow
            });
            db.SaveChanges();
        }

        /// <summary>
        /// Returns a text showing the pictures as an add-on keeps them.
        /// </summary>
        private static string Document(params Attachment[] pictures)
        {
            return string.Concat(pictures.Select(x => $"{{\"data\":{{\"image\":\"/kleenestar/attachments/preview?id={x.Id}\"}}}}"));
        }
    }
}
