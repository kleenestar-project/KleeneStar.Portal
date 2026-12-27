using KleeneStar.Core;
using KleeneStar.Core.WebPortal;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebManager;
using System.Text.Json;

namespace KleeneStar.Portal.Test.WebManager
{
    /// <summary>
    /// The service portals and the portal forms of the service requests.
    /// </summary>
    public partial class UnitTestPortalManager
    {
        private static Guid SeedPortal(string connectionString, string key, params Guid[] tenants)
        {
            using var db = PortalHubFixture.CreateDbContext(connectionString);

            var portal = new ServicePortal
            {
                Key = key,
                Name = key,
                TenantIds = [.. tenants],
                Created = DateTime.UtcNow,
                Updated = DateTime.UtcNow
            };

            db.ServicePortals.Add(portal);
            db.SaveChanges();

            return portal.Id;
        }

        private static void Configure(string connectionString, Guid templateId, Guid? portalId, params (string Field, string Mode)[] fields)
        {
            using var db = PortalHubFixture.CreateDbContext(connectionString);
            var template = db.Templates.Single(x => x.Id == templateId);

            template.PortalIds = portalId is { } portal ? [portal] : [];
            template.PortalFields = JsonSerializer.Serialize(fields.Select(x => new PortalFieldSetting { Field = x.Field, Mode = x.Mode }));
            db.SaveChanges();
        }

        /// <summary>
        /// A portal of another tenant is not seen, and its service requests are not offered.
        /// </summary>
        [Fact]
        public void Portal_OfAnotherTenant_IsNotOffered()
        {
            var connectionString = nameof(Portal_OfAnotherTenant_IsNotOffered);
            var manager = Seed(connectionString);
            var open = SeedPortal(connectionString, "open");
            var foreign = SeedPortal(connectionString, "foreign", Guid.NewGuid());
            Configure(connectionString, SeedServiceRequest(connectionString, "Laptop"), open);
            Configure(connectionString, SeedServiceRequest(connectionString, "Secret"), foreign);

            using var scope = ActAs(ActingIdentityId);

            Assert.Equal(open, Assert.Single(manager.GetVisiblePortals(ActingIdentityId)).Id);
            Assert.Equal("laptop", Assert.Single(manager.GetRequestType("sd-incident").Templates, x => x.IsServiceRequest).Key);
        }

        /// <summary>
        /// A required description is refused when it is missing.
        /// </summary>
        [Fact]
        public void CreateIssue_RefusesAMissingRequiredValue()
        {
            var connectionString = nameof(CreateIssue_RefusesAMissingRequiredValue);
            var manager = Seed(connectionString);
            Configure(connectionString, SeedServiceRequest(connectionString, "Laptop"), null, ("Description", PortalFieldSetting.Required));

            using var scope = ActAs(ActingIdentityId);

            Assert.Throws<PortalConflictException>(() => manager.CreateIssue("sd-incident", "laptop", "My laptop", null, null));
        }

        /// <summary>
        /// What the form does not ask for cannot be sent: the preset applies.
        /// </summary>
        [Fact]
        public void CreateIssue_IgnoresHiddenValues()
        {
            var connectionString = nameof(CreateIssue_IgnoresHiddenValues);
            var manager = Seed(connectionString);
            Configure(connectionString, SeedServiceRequest(connectionString, "Laptop"), null,
                ("Description", PortalFieldSetting.Hidden), ("Priority", PortalFieldSetting.ReadOnly));

            using var scope = ActAs(ActingIdentityId);
            var issue = manager.CreateIssue("sd-incident", "laptop", "My laptop", "Sent anyway", "P1");

            Assert.Equal("Model and reason:", KleeneStar.Core.WebControl.ProseText.ToPlainText(issue.Description));
            Assert.Equal("P2", issue.Priority);
        }

        /// <summary>
        /// Portals are managed by administrators only.
        /// </summary>
        [Fact]
        public void Portals_RefuseWhoDoesNotAdminister()
        {
            var connectionString = nameof(Portals_RefuseWhoDoesNotAdminister);
            Seed(connectionString);
            var id = SeedPortal(connectionString, "open");

            using var scope = ActAs(ActingIdentityId);

            Assert.Empty(CoreHub.ServicePortalManager.GetServiceRequests(ActingIdentityId));
            Assert.False(CoreHub.ServicePortalManager.DeletePortal(ActingIdentityId, id));
            Assert.Throws<ServicePortalRefusal>(() => CoreHub.ServicePortalManager.SavePortal(ActingIdentityId, new ServicePortal { Name = "Mine" }, null));
        }
    }
}
