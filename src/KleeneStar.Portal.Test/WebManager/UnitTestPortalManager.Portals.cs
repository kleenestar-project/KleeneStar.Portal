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
        /// A required urgency is refused when it is missing, whatever the preset says.
        /// </summary>
        [Fact]
        public void CreateIssue_RefusesAMissingRequiredPriority()
        {
            var connectionString = nameof(CreateIssue_RefusesAMissingRequiredPriority);
            var manager = Seed(connectionString);
            Configure(connectionString, SeedServiceRequest(connectionString, "Laptop"), null, ("Priority", PortalFieldSetting.Required));

            using var scope = ActAs(ActingIdentityId);

            Assert.Throws<PortalConflictException>(() => manager.CreateIssue("sd-incident", "laptop", "My laptop", null, null));
            Assert.Equal("P1", manager.CreateIssue("sd-incident", "laptop", "My laptop", null, "P1").Priority);
        }

        /// <summary>
        /// A template that is no longer offered is not replaced by a blank request.
        /// </summary>
        [Fact]
        public void CreateIssue_RefusesAnUnavailableTemplate()
        {
            var connectionString = nameof(CreateIssue_RefusesAnUnavailableTemplate);
            var manager = Seed(connectionString);
            SeedServiceRequest(connectionString, "Retired", TemplateState.Archived);

            using var scope = ActAs(ActingIdentityId);

            Assert.Throws<InvalidOperationException>(() => manager.CreateIssue("sd-incident", "retired", "My laptop", null, null));
            Assert.Throws<InvalidOperationException>(() => manager.CreateIssue("sd-incident", "unknown", "My laptop", null, null));
        }

        /// <summary>
        /// A request with sub-objects is refused as a conflict and stays.
        /// </summary>
        [Fact]
        public void DeleteIssue_RefusesAnIssueWithSubObjects()
        {
            var connectionString = nameof(DeleteIssue_RefusesAnIssueWithSubObjects);
            var manager = Seed(connectionString);

            using (var db = PortalHubFixture.CreateDbContext(connectionString))
            {
                var parent = db.Objects.Single(x => x.Key == "SD-1");
                db.Objects.Single(x => x.Key == "SD-3").ParentId = parent.Id;
                db.SaveChanges();
            }

            using var scope = ActAs(ActingIdentityId);

            Assert.Throws<PortalConflictException>(() => manager.DeleteIssue("SD-1"));
            Assert.NotNull(manager.GetIssue("SD-1"));
        }

        /// <summary>
        /// A value somebody else has in a unique field is refused by name before a request exists;
        /// a preset of such a field serves the first request only.
        /// </summary>
        [Fact]
        public void CreateIssue_KeepsUniqueValuesApart()
        {
            const string connectionString = nameof(CreateIssue_KeepsUniqueValuesApart);
            var manager = Seed(connectionString);
            var templateId = SeedServiceRequest(connectionString, "Laptop");
            var fieldId = Guid.NewGuid();
            Configure(connectionString, templateId, null, ("Number", PortalFieldSetting.Optional));

            using (var db = PortalHubFixture.CreateDbContext(connectionString))
            {
                db.Fields.Add(new Field { Id = fieldId, Name = "Number", ClassId = IncidentClassId, FieldType = FieldType.Text, State = FieldState.Active, Unique = true });
                db.Templates.Single(x => x.Id == templateId).Presets = """{"Number":"N-1"}""";
                db.SaveChanges();
            }

            using var scope = ActAs(ActingIdentityId);

            string? Create(string? number)
            {
                var values = number is null ? null : new Dictionary<string, string> { ["Number"] = number };
                var issue = manager.CreateIssue("sd-incident", "laptop", "My laptop", null, null, values: values);

                return CoreHub.ValueManager.GetValue(CoreHub.ObjectManager.GetObjectByKey(issue.Key).Id, fieldId)?.Data;
            }

            int Count()
            {
                using var db = PortalHubFixture.CreateDbContext(connectionString);

                return db.Objects.Count();
            }

            Assert.Equal("N-1", Create(null));
            Assert.Null(Create(null));
            Assert.Equal("N-2", Create("N-2"));

            var before = Count();
            var refused = Assert.Throws<PortalConflictException>(() => Create("N-2"));

            Assert.Equal("kleenestar.portal:create.refused.unique", refused.Message);
            Assert.Equal(["Number"], refused.Arguments);
            Assert.Equal(before, Count());
        }

        /// <summary>
        /// An optional field that is not sent keeps its preset, one sent empty loses it.
        /// </summary>
        [Theory]
        [InlineData(null, "X200")]
        [InlineData("", null)]
        [InlineData("T14", "T14")]
        public void CreateIssue_KeepsThePresetOfAFieldThatIsNotSent(string? sent, string? expected)
        {
            var connectionString = nameof(CreateIssue_KeepsThePresetOfAFieldThatIsNotSent) + (sent ?? "none");
            var manager = Seed(connectionString);
            var templateId = SeedServiceRequest(connectionString, "Laptop");
            var fieldId = Guid.NewGuid();
            Configure(connectionString, templateId, null, ("Model", PortalFieldSetting.Optional));

            using (var db = PortalHubFixture.CreateDbContext(connectionString))
            {
                db.Fields.Add(new Field
                {
                    Id = fieldId,
                    Name = "Model",
                    ClassId = IncidentClassId,
                    FieldType = FieldType.Text,
                    State = FieldState.Active,
                    Created = DateTime.UtcNow,
                    Updated = DateTime.UtcNow
                });
                db.Templates.Single(x => x.Id == templateId).Presets = """{"Model":"X200"}""";
                db.SaveChanges();
            }

            using var scope = ActAs(ActingIdentityId);
            var values = sent is null ? null : new Dictionary<string, string> { ["Model"] = sent };
            var issue = manager.CreateIssue("sd-incident", "laptop", "My laptop", null, null, values: values);

            using var check = PortalHubFixture.CreateDbContext(connectionString);
            var objectId = check.Objects.Single(x => x.Key == issue.Key).Id;

            Assert.Equal(expected, check.Values.SingleOrDefault(x => x.ObjectId == objectId && x.FieldId == fieldId)?.Data);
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
