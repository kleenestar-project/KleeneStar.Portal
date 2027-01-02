using KleeneStar.Core;
using KleeneStar.Core.WebPortal;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebManager;

namespace KleeneStar.Portal.Test.WebManager
{
    /// <summary>
    /// Unit tests of the service requests and of the actions a portal page offers.
    /// </summary>
    public partial class UnitTestPortalManager
    {
        /// <summary>
        /// Stores a service request of the Incident class.
        /// </summary>
        /// <param name="connectionString">The per-test database.</param>
        /// <param name="name">The name.</param>
        /// <param name="state">The state.</param>
        /// <returns>The id of the template.</returns>
        private static Guid SeedServiceRequest(string connectionString, string name, TemplateState state = TemplateState.Active)
        {
            using var db = PortalHubFixture.CreateDbContext(connectionString);

            var template = new KleeneStar.Model.Entities.Template
            {
                Id = Guid.NewGuid(),
                Name = name,
                Description = "Order a laptop.",
                ClassId = IncidentClassId,
                State = state,
                ServiceRequest = true,
                Presets = """{"Summary":"New laptop","Description":"Model and reason:","Priority":"P2"}""",
                Created = DateTime.UtcNow,
                Updated = DateTime.UtcNow
            };

            db.Templates.Add(template);
            db.SaveChanges();

            return template.Id;
        }

        /// <summary>
        /// Verifies that a request type offers the active service requests of its class.
        /// </summary>
        [Fact]
        public void RequestType_OffersActiveServiceRequests()
        {
            var connectionString = nameof(RequestType_OffersActiveServiceRequests);
            var manager = Seed(connectionString);
            SeedServiceRequest(connectionString, "Laptop");
            SeedServiceRequest(connectionString, "Retired", TemplateState.Archived);

            using var scope = ActAs(ActingIdentityId);
            var templates = manager.GetRequestType("sd-incident").Templates;

            var offered = Assert.Single(templates, x => x.IsServiceRequest);
            Assert.Equal("laptop", offered.Key);
            Assert.Equal("New laptop", offered.Summary);
            Assert.Equal("P2", offered.Priority);
        }

        /// <summary>
        /// Verifies that an issue ordered from a service request takes its preset values where
        /// the requester supplied none.
        /// </summary>
        [Fact]
        public void CreateIssue_AppliesTheServiceRequest()
        {
            var connectionString = nameof(CreateIssue_AppliesTheServiceRequest);
            var manager = Seed(connectionString);
            SeedServiceRequest(connectionString, "Laptop");

            using var scope = ActAs(ActingIdentityId);
            var issue = manager.CreateIssue("sd-incident", "laptop", "My laptop", null, null);

            Assert.NotNull(issue);
            Assert.Equal("Model and reason:", KleeneStar.Core.WebControl.ProseText.ToPlainText(issue.Description));
            Assert.Equal("P2", issue.Priority);
        }

        /// <summary>
        /// Verifies that only those who administer a class maintain its service requests.
        /// </summary>
        [Fact]
        public void ServiceRequests_RefuseWhoDoesNotAdminister()
        {
            var connectionString = nameof(ServiceRequests_RefuseWhoDoesNotAdminister);
            var manager = Seed(connectionString);
            var id = SeedServiceRequest(connectionString, "Laptop");

            using var scope = ActAs(ActingIdentityId);

            Assert.Empty(CoreHub.ServicePortalManager.GetServiceRequestClasses(ActingIdentityId));
            Assert.Empty(CoreHub.ServicePortalManager.GetServiceRequests(ActingIdentityId));
            Assert.False(CoreHub.ServicePortalManager.DeleteServiceRequest(ActingIdentityId, id));
            Assert.Throws<ServicePortalRefusal>(() => CoreHub.ServicePortalManager.SaveServiceRequest(ActingIdentityId, new ServiceRequest
            {
                Id = id,
                ClassId = IncidentClassId,
                Name = "Changed"
            }));
            Assert.Empty(CoreHub.ServicePortalManager.GetServiceRequestClasses(Guid.Empty));
        }

        /// <summary>
        /// Verifies that the requester is offered sharing and visibility, but no decision
        /// while nothing is resolved, and that a stranger is offered nothing.
        /// </summary>
        [Fact]
        public void Capabilities_FollowTheAccess()
        {
            var manager = Seed(nameof(Capabilities_FollowTheAccess));

            using (ActAs(ActingIdentityId))
            {
                var own = manager.GetCapabilities("SD-1");

                Assert.True(own.CanComment);
                Assert.True(own.CanShare);
                Assert.True(own.CanRestrict);
                Assert.Null(own.Accept);
                Assert.Null(own.Reject);
                Assert.False(own.CanWriteInternal);
            }

            using (ActAs(GlobexMemberIdentityId))
            {
                Assert.False(manager.GetCapabilities("SD-1").CanComment);
            }
        }

        /// <summary>
        /// Verifies that a request of an archived workspace is still read, but takes neither a
        /// comment nor a sharing, and that the workspace offers no request types any more.
        /// </summary>
        [Fact]
        public void ArchivedWorkspace_IsReadOnly()
        {
            var connectionString = nameof(ArchivedWorkspace_IsReadOnly);
            var manager = Seed(connectionString);

            using var scope = ActAs(ActingIdentityId);

            Assert.NotNull(manager.GetRequestType("sd-incident"));

            var workspace = CoreHub.WorkspaceManager.GetWorkspace(WorkspaceId);
            workspace.State = WorkspaceState.Archived;
            CoreHub.WorkspaceManager.Update(workspace);

            var capabilities = manager.GetCapabilities("SD-1");

            Assert.False(capabilities.CanComment);
            Assert.False(capabilities.CanShare);
            Assert.False(capabilities.CanRestrict);
            Assert.True(manager.GetThread("SD-1").ReadOnly);

            Assert.NotNull(manager.GetIssue("SD-1"));
            Assert.Throws<PortalForbiddenException>(() => manager.AddThreadComment("SD-1", "Any news?", null, null));
            Assert.Throws<PortalForbiddenException>(() => manager.SetRestricted("SD-1", true));

            Assert.Null(manager.GetRequestType("sd-incident"));
            Assert.DoesNotContain(manager.GetRequestTypes(), x => x.Key == "sd-incident");
        }
    }
}
