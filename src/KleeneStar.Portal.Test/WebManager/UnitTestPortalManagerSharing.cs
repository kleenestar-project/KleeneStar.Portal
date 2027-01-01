using KleeneStar.Core.WebPortal;
using KleeneStar.Core;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebManager;

namespace KleeneStar.Portal.Test.WebManager
{
    /// <summary>
    /// Provides unit tests for sharing a request with organizations and groups: who may see
    /// it afterwards is an access rule.
    /// </summary>
    public partial class UnitTestPortalManager
    {
        /// <summary>
        /// Verifies that an organization reaches its members across tenants, and nobody
        /// after the share is ended.
        /// </summary>
        [Fact]
        public void ShareIssue_Organization_ReachesMembersAcrossTenantsUntilEnded()
        {
            // arrange
            var manager = Seed(nameof(ShareIssue_Organization_ReachesMembersAcrossTenantsUntilEnded));
            var organization = new Organization
            {
                Name = "Joint project",
                IdentityIds = [ActingIdentityId],
                TenantIds = [GlobexTenantId]
            };
            CoreHub.OrganizationManager.Add(organization);
            using (ActAs(GlobexMemberIdentityId))
            {
                Assert.Null(manager.GetIssue("SD-1"));
            }

            // act
            using (ActAs(ActingIdentityId))
            {
                manager.ShareIssue("SD-1", [ShareTarget.Organization(organization.Id)]);
            }

            // validation
            using (ActAs(GlobexMemberIdentityId))
            {
                Assert.NotNull(manager.GetIssue("SD-1"));
                Assert.Contains(manager.GetIssues(IssueScope.Mine), x => x.Key == "SD-1");
            }

            using (ActAs(ActingIdentityId))
            {
                Assert.Contains(manager.GetIssue("SD-1").SharedWith, x => x.Name == "Joint project");
                manager.UnshareIssue("SD-1", ShareTarget.Organization(organization.Id));
            }

            using (ActAs(GlobexMemberIdentityId))
            {
                Assert.Null(manager.GetIssue("SD-1"));
            }
        }

        /// <summary>
        /// Verifies that an organization the caller does not belong to is not accepted.
        /// </summary>
        [Fact]
        public void ShareIssue_ForeignOrganization_IsSkipped()
        {
            // arrange
            var manager = Seed(nameof(ShareIssue_ForeignOrganization_IsSkipped));
            var organization = new Organization { Name = "Elsewhere", TenantIds = [GlobexTenantId] };
            CoreHub.OrganizationManager.Add(organization);

            // act
            using (ActAs(ActingIdentityId))
            {
                Assert.DoesNotContain(manager.GetShareTargets(), x => x.Id == ShareTarget.Organization(organization.Id));
                manager.ShareIssue("SD-1", [ShareTarget.Organization(organization.Id), ShareTarget.Person(GlobexMemberIdentityId)]);
            }

            // validation
            using (ActAs(GlobexMemberIdentityId))
            {
                Assert.Null(manager.GetIssue("SD-1"));
            }
        }

        /// <summary>
        /// Verifies that a group reaches its members of the requester's tenant and not those
        /// of another one.
        /// </summary>
        [Fact]
        public void ShareIssue_Group_StaysWithinTheCircleOfTheRequester()
        {
            // arrange
            const string database = nameof(ShareIssue_Group_StaysWithinTheCircleOfTheRequester);
            var manager = Seed(database);
            var groupId = Guid.NewGuid();
            using (var db = PortalHubFixture.CreateDbContext(database))
            {
                var group = new Group(groupId) { Name = "Project team" };
                db.Groups.Add(group);
                foreach (var id in new[] { ActingIdentityId, MemberIdentityId, GlobexMemberIdentityId })
                {
                    var identity = db.Identities.Single(x => x.Id == id);
                    db.Add(new IdentityGroupMembership { Identity = identity, Group = group });
                }
                db.SaveChanges();
            }
            using (ActAs(ActingIdentityId))
            {
                manager.SetRestricted("SD-1", true);

                // act
                manager.ShareIssue("SD-1", [ShareTarget.Group(groupId)]);
            }

            // validation
            using (ActAs(MemberIdentityId))
            {
                Assert.NotNull(manager.GetIssue("SD-1"));
            }

            using (ActAs(GlobexMemberIdentityId))
            {
                Assert.Null(manager.GetIssue("SD-1"));
            }
        }

        /// <summary>
        /// Only the requester deletes a request; somebody it was shared with cannot.
        /// </summary>
        [Fact]
        public void DeleteIssue_OnlyTheRequester()
        {
            // arrange
            var manager = Seed(nameof(DeleteIssue_OnlyTheRequester));
            using (ActAs(ActingIdentityId))
            {
                manager.ShareIssue("SD-1", [ShareTarget.Person(MemberIdentityId)]);
            }

            using (ActAs(MemberIdentityId))
            {
                Assert.False(manager.GetCapabilities("SD-1").CanDelete);
                Assert.Throws<PortalForbiddenException>(() => manager.DeleteIssue("SD-1"));
            }

            // act
            using (ActAs(ActingIdentityId))
            {
                Assert.True(manager.DeleteIssue("SD-1"));

                // validation
                Assert.Null(manager.GetIssue("SD-1"));
            }
        }

        /// <summary>
        /// Who belongs to a sub-organization belongs to the organization above it, and no
        /// organization is placed beneath itself.
        /// </summary>
        [Fact]
        public void ShareIssue_Organization_ReachesItsSubOrganizations()
        {
            // arrange
            var manager = Seed(nameof(ShareIssue_Organization_ReachesItsSubOrganizations));
            var parent = new Organization { Name = "Holding", IdentityIds = [ActingIdentityId] };
            CoreHub.OrganizationManager.Add(parent);
            var child = new Organization { Name = "Subsidiary", ParentId = parent.Id, TenantIds = [GlobexTenantId] };
            CoreHub.OrganizationManager.Add(child);

            // act
            using (ActAs(ActingIdentityId))
            {
                manager.ShareIssue("SD-1", [ShareTarget.Organization(parent.Id)]);
            }

            // validation
            using (ActAs(GlobexMemberIdentityId))
            {
                Assert.NotNull(manager.GetIssue("SD-1"));
            }

            parent.ParentId = child.Id;
            Assert.Throws<InvalidOperationException>(() => CoreHub.OrganizationManager.Update(parent));

            CoreHub.OrganizationManager.Remove(child.Id);
            using (ActAs(GlobexMemberIdentityId))
            {
                Assert.Null(manager.GetIssue("SD-1"));
            }
        }
    }
}
