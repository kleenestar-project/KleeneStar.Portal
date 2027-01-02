using KleeneStar.Core;
using KleeneStar.Core.WebManager;
using KleeneStar.Core.WebPortal;
using KleeneStar.Core.WebWorkflow;
using KleeneStar.Core.WebWorkflow.PostFunctions;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebManager;
using ObjectEntity = KleeneStar.Model.Entities.Object;

namespace KleeneStar.Portal.Test.WebManager
{
    /// <summary>
    /// Unit tests of the answer of a requester: it follows the workflow, whatever its states are
    /// called.
    /// </summary>
    public partial class UnitTestPortalManager
    {
        /// <summary>
        /// The states of the workflows the templates ship: the work, the result, the refusal -
        /// which is finished as well and comes before the confirmation -, the confirmation, and the
        /// state after it.
        /// </summary>
        public static TheoryData<string, string, string, string, string> Lifecycles => new()
        {
            { "Reserved", "Issued", "Cancelled", "Completed", "Returned" },
            { "Reserviert", "Ausgegeben", "Abgelehnt", "Abgeschlossen", "Zurückgegeben" },
            { "In Progress", "Resolved", "Cancelled", "Closed", "Archived" },
            { "In Bearbeitung", "Gelöst", "Abgebrochen", "Geschlossen", "Archiviert" }
        };

        /// <summary>
        /// Replaces the lifecycle of the Incident class and puts SD-1 into the result.
        /// </summary>
        /// <param name="connectionString">The per-test database.</param>
        /// <param name="names">The names of the states, as in <see cref="Lifecycles"/>.</param>
        /// <param name="guard">The guard of the marked transitions, or <see langword="null"/>.</param>
        /// <param name="validator">Their validator, or <see langword="null"/>.</param>
        /// <param name="marked">Whether the requester answers at all.</param>
        /// <returns>The manager.</returns>
        private static IPortalManager SeedLifecycle(string connectionString, string[] names, string? guard = null, string? validator = null, bool marked = true)
        {
            var manager = Seed(connectionString);

            using (var db = PortalHubFixture.CreateDbContext(connectionString))
            {
                db.Statuses.RemoveRange(db.Statuses.Where(x => x.ClassId == IncidentClassId));

                var statuses = names.Select((x, i) => new Status
                {
                    Id = Guid.NewGuid(),
                    Name = x,
                    State = StatusState.Active,
                    CategoryId = i == 0 ? CategoryInProgressId : CategoryDoneId,
                    ClassId = IncidentClassId
                }).ToArray();
                var workflow = new Workflow
                {
                    Id = Guid.NewGuid(),
                    Name = "Lifecycle",
                    ClassId = IncidentClassId,
                    State = WorkflowState.Active,
                    WorkflowStatuses = [.. statuses.Select((x, i) => new WorkflowStatus { StatusId = x.Id, IsStart = i == 0 })]
                };

                void add(string name, int from, int to, string? mark) => db.Transitions.Add(new Transition
                {
                    Name = name,
                    WorkflowId = workflow.Id,
                    SourceId = statuses[from].Id,
                    TargetId = statuses[to].Id,
                    State = TransitionState.Active,
                    PostFunctionKeys = mark is null || !marked ? [] : [mark],
                    GuardExpression = mark is null ? null : guard,
                    ValidatorExpression = mark is null ? null : validator
                });

                // the way nobody may take by mistake comes first
                add("give back", 1, 4, null);
                add("finish", 0, 1, null);
                add("refuse", 0, 2, null);
                add("confirm", 1, 3, PortalAcceptPostFunction.RuleKey);
                add("complain", 1, 0, PortalRejectPostFunction.RuleKey);
                add("return", 3, 4, null);

                db.Statuses.AddRange(statuses);
                db.Workflows.Add(workflow);
                db.Fields.First(x => x.Id == WorkflowFieldId).WorkflowId = workflow.Id;
                db.SaveChanges();
            }

            StampStatus(connectionString, MineObjectId, names[1]);

            return manager;
        }

        /// <summary>
        /// Returns the name of the state SD-1 is in.
        /// </summary>
        private static string? StatusOfMine(string connectionString)
        {
            using var db = PortalHubFixture.CreateDbContext(connectionString);
            var data = db.Values.First(x => x.ObjectId == MineObjectId && x.FieldId == WorkflowFieldId).Data;

            return db.Statuses.AsEnumerable().FirstOrDefault(x => x.Name == data || x.Id.ToString() == data)?.Name;
        }

        /// <summary>
        /// Confirming takes the transition the workflow marks and no other, as a move of the
        /// workflow: with an author in the history and told to whoever listens.
        /// </summary>
        [Theory]
        [MemberData(nameof(Lifecycles))]
        public void AcceptResolution_FollowsTheMarkedTransition(string work, string result, string refused, string confirmed, string after)
        {
            var connectionString = nameof(AcceptResolution_FollowsTheMarkedTransition) + result;
            var manager = SeedLifecycle(connectionString, [work, result, refused, confirmed, after]);
            using var acting = ActAs(ActingIdentityId);
            var moves = new List<WorkflowTransitionResult>();

            CoreHub.WorkflowManager.TransitionExecuted += (_, x) => moves.Add(x);

            Assert.Equal(PortalIssueState.Resolved, manager.GetIssue("SD-1").PortalState);
            Assert.Equal(new IssueAction("confirm", confirmed), manager.GetCapabilities("SD-1").Accept);

            var issue = manager.AcceptResolution("SD-1");

            Assert.Equal(confirmed, StatusOfMine(connectionString));
            Assert.Equal(PortalIssueState.Closed, issue.PortalState);
            Assert.Contains(issue.Comments, x => x.Text == $"confirm: {result} → {confirmed}");
            Assert.Equal((confirmed, ActingIdentityId), (Assert.Single(moves).Target.Name, moves[0].IdentityId));

            var commit = CoreHub.CommitManager.GetHistory(MineObjectId).First(x => x.Changes.Any(y => y.FieldId == WorkflowFieldId));

            Assert.Equal((CommitType.Transitioned, (Guid?)ActingIdentityId), (commit.Type, commit.CreatedById));
            Assert.Null(manager.GetCapabilities("SD-1").Accept);
            Assert.Null(manager.GetCapabilities("SD-1").Reject);
        }

        /// <summary>
        /// Saying that something is open takes the transition the workflow marks for it, and the
        /// reason stands in the discussion.
        /// </summary>
        [Theory]
        [MemberData(nameof(Lifecycles))]
        public void RejectResolution_FollowsTheMarkedTransition(string work, string result, string refused, string confirmed, string after)
        {
            var connectionString = nameof(RejectResolution_FollowsTheMarkedTransition) + result;
            var manager = SeedLifecycle(connectionString, [work, result, refused, confirmed, after]);
            using var acting = ActAs(ActingIdentityId);

            Assert.Equal(new IssueAction("complain", work), manager.GetCapabilities("SD-1").Reject);

            var issue = manager.RejectResolution("SD-1", " The display is broken. ");

            Assert.Equal(work, StatusOfMine(connectionString));
            Assert.Equal(PortalIssueState.InProgress, issue.PortalState);
            Assert.Contains(issue.Comments, x => x.Text == "complain: The display is broken.");
        }

        /// <summary>
        /// A refused request is finished: there is nothing to confirm and nothing to complain
        /// about, and asking for it changes nothing.
        /// </summary>
        [Theory]
        [MemberData(nameof(Lifecycles))]
        public void Resolution_OfARefusedRequest_OffersNothing(string work, string result, string refused, string confirmed, string after)
        {
            var connectionString = nameof(Resolution_OfARefusedRequest_OffersNothing) + result;
            var manager = SeedLifecycle(connectionString, [work, result, refused, confirmed, after]);
            using var acting = ActAs(ActingIdentityId);

            StampStatus(connectionString, MineObjectId, refused);

            Assert.Equal(PortalIssueState.Closed, manager.GetIssue("SD-1").PortalState);
            Assert.Null(manager.GetCapabilities("SD-1").Accept);
            Assert.Null(manager.GetCapabilities("SD-1").Reject);

            manager.AcceptResolution("SD-1");

            Assert.Throws<PortalConflictException>(() => manager.RejectResolution("SD-1", "No."));
            Assert.Equal(refused, StatusOfMine(connectionString));
        }

        /// <summary>
        /// A workflow that marks nothing asks the requester nothing, whatever its states are called.
        /// </summary>
        [Fact]
        public void Resolution_WithoutAMark_OffersNothing()
        {
            var connectionString = nameof(Resolution_WithoutAMark_OffersNothing);
            var manager = SeedLifecycle(connectionString, ["In Progress", "Resolved", "Cancelled", "Closed", "Archived"], marked: false);
            using var acting = ActAs(ActingIdentityId);

            Assert.Equal(PortalIssueState.Closed, manager.GetIssue("SD-1").PortalState);
            Assert.Null(manager.GetCapabilities("SD-1").Accept);
            Assert.Null(manager.GetCapabilities("SD-1").Reject);

            manager.AcceptResolution("SD-1");

            Assert.Equal("Resolved", StatusOfMine(connectionString));
        }

        /// <summary>
        /// A guard that is not met takes the action away, also from whoever calls it directly.
        /// </summary>
        [Fact]
        public void Resolution_AgainstAGuard_IsRefused()
        {
            var connectionString = nameof(Resolution_AgainstAGuard_IsRefused);
            var manager = SeedLifecycle(connectionString, ["In Progress", "Resolved", "Cancelled", "Closed", "Archived"], guard: Refusal.RuleKey);
            using var acting = ActAs(ActingIdentityId);

            CoreHub.WorkflowGuardManager.Register(new Refusal());

            Assert.Null(manager.GetCapabilities("SD-1").Accept);
            Assert.Null(manager.GetCapabilities("SD-1").Reject);
            Assert.Throws<PortalConflictException>(() => manager.AcceptResolution("SD-1"));
            Assert.Throws<PortalConflictException>(() => manager.RejectResolution("SD-1", "No."));
            Assert.Equal("Resolved", StatusOfMine(connectionString));
        }

        /// <summary>
        /// What a validator demands is demanded of the requester as well, and the refusal says what
        /// is missing. Without a host the sentence stays the key of the one that lists the reasons.
        /// </summary>
        [Fact]
        public void Resolution_AgainstAValidator_SaysWhy()
        {
            var connectionString = nameof(Resolution_AgainstAValidator_SaysWhy);
            var manager = SeedLifecycle(connectionString, ["In Progress", "Resolved", "Cancelled", "Closed", "Archived"], validator: Refusal.RuleKey);
            using var acting = ActAs(ActingIdentityId);
            var accepted = 0;

            CoreHub.WorkflowValidatorManager.Register(new Refusal());
            manager.IssueResolutionAccepted += (_, _) => accepted++;

            Assert.NotNull(manager.GetCapabilities("SD-1").Accept);
            Assert.EndsWith("transition.invalid.reasons", Assert.Throws<PortalConflictException>(() => manager.AcceptResolution("SD-1")).Message);
            Assert.EndsWith("transition.invalid.reasons", Assert.Throws<PortalConflictException>(() => manager.RejectResolution("SD-1", "No.")).Message);
            Assert.Equal("Resolved", StatusOfMine(connectionString));
            Assert.Empty(manager.GetIssue("SD-1").Comments);
            Assert.Equal(0, accepted);
        }

        /// <summary>
        /// What a plugin tells about a request reaches its requester, and nobody who merely finds
        /// the request among those of the organization. A plugin that fails costs its part only.
        /// </summary>
        [Fact]
        public void GetDetails_ReachTheRequesterOnly()
        {
            var manager = Seed(nameof(GetDetails_ReachTheRequesterOnly));

            CoreHub.RequestDetailManager.Register(new Told());
            CoreHub.RequestDetailManager.Register(new Broken());

            try
            {
                using (ActAs(ActingIdentityId))
                {
                    Assert.Equal("SD-1", Assert.Single(manager.GetDetails("SD-1")).Entries[0][0].Value);
                    Assert.NotNull(manager.GetIssue("SD-2"));
                    Assert.Empty(manager.GetDetails("SD-2"));
                }

                using (ActAs(GlobexMemberIdentityId))
                {
                    Assert.Empty(manager.GetDetails("SD-1"));
                }
            }
            finally
            {
                CoreHub.RequestDetailManager.Unregister(nameof(Told));
                CoreHub.RequestDetailManager.Unregister(nameof(Broken));
            }
        }

        /// <summary>
        /// A rule that is never met.
        /// </summary>
        private sealed class Refusal : IWorkflowGuard, IWorkflowValidator
        {
            public const string RuleKey = "test.refusal";

            public string Key => RuleKey;
            public string Label => "Refusal";
            public string Description => "Never met.";
            public string Message => "The serial number is missing.";
            public bool Evaluate(WorkflowRuleContext context) => false;
        }

        /// <summary>
        /// Tells the key of the request.
        /// </summary>
        private sealed class Told : IRequestDetailSource
        {
            public string Key => nameof(Told);
            public IEnumerable<RequestDetailSection> Read(ObjectEntity request) => [new("Device", null, [[new("Key", request.Key)]])];
        }

        /// <summary>
        /// Fails.
        /// </summary>
        private sealed class Broken : IRequestDetailSource
        {
            public string Key => nameof(Broken);
            public int Order => 1;
            public IEnumerable<RequestDetailSection> Read(ObjectEntity request) => throw new InvalidOperationException();
        }
    }
}
