using KleeneStar.Core.WebPortal;
using KleeneStar.Core.WebControl;
using KleeneStar.Core;
using KleeneStar.Core.WebManager;
using KleeneStar.Core.WebParameter;
using KleeneStar.Core.WebPermission;
using KleeneStar.Core.WebPermissions;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Core.WebWorkflow;
using KleeneStar.Core.WebWorkflow.PostFunctions;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebDomain;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using WebExpress.WebCore;
using WebExpress.WebCore.WebComponent;
using WebExpress.WebIndex.Queries;

namespace KleeneStar.Portal.WebManager
{
    // The entity type Object collides with System.Object and the entity type Template
    // with the portal's Template projection; alias both so the projection code reads
    // naturally.
    using ObjectEntity = KleeneStar.Model.Entities.Object;
    using TemplateProjection = KleeneStar.Portal.WebDomain.Template;

    /// <summary>
    /// Default <see cref="IPortalManager"/> implementation. The manager owns no data of
    /// its own — it composes the operator-side managers exposed on <see cref="CoreHub"/>
    /// (<c>ClassManager</c>, <c>ObjectManager</c>, <c>FormManager</c>, <c>ValueManager</c>,
    /// <c>CommentManager</c>, <c>WatcherManager</c>, <c>ShareManager</c>,
    /// <c>IdentityManager</c>, …) into the portal-specific use cases: browsing the
    /// request-type catalog, listing and opening issues, commenting, sharing, watching,
    /// and accepting/rejecting a proposed resolution.
    /// </summary>
    /// <remarks>
    /// The portal-visible projection follows <c>docs/kleenestar.portal.md</c>:
    /// request types are <see cref="Class"/> entities flagged
    /// <see cref="Class.PortalVisible"/>, templates are <see cref="Form"/> entities
    /// flagged <see cref="Form.PortalTemplate"/>, issues are <see cref="ObjectEntity"/>
    /// rows of portal-visible classes, and the collapsed
    /// <see cref="PortalIssueState"/> is derived from the object's workflow-field value
    /// via the status's <see cref="StatusCategory"/>.
    /// <para>
    /// <b>Who acts is the session's caller.</b> Every use case answers for the identity
    /// <c>ISessionManager.GetCurrentIdentityId</c> names on this call chain - the signed-in
    /// user of the request, or the identity a <c>BeginIdentity</c> scope stands in with. There
    /// is no stand-in identity: an anonymous caller sees no issue and changes nothing. Only
    /// with nobody acting at all (start-up, background work) does the manager answer as the
    /// system, which sees every issue.
    /// </para>
    /// <para>
    /// <b>The portal has its own access rule</b> (<see cref="IssueAccess"/>), so its reads of
    /// the objects lift the operator-side narrowing and apply that rule instead: the requester
    /// and the identities an issue was shared with always see it; the members of the
    /// requester's organization (tenant) see it while it is not restricted to its participants
    /// and its security level clears them; an operator-side account (no tenant) sees what the
    /// operator side lets it read. The workspace grants of the operator side are no answer
    /// here - a customer is not given read access to a service desk, yet must see the request
    /// they filed in it.
    /// </para>
    /// </remarks>
    public sealed partial class PortalManager : IPortalManager
    {
        private readonly IComponentHub _componentHub;
        private readonly IHttpServerContext _httpServerContext;

        /// <summary>
        /// Serializes issue creation so the per-workspace key allocation cannot hand out the
        /// same key twice.
        /// </summary>
        private readonly object _gate = new();

        /// <summary>
        /// Whether <see cref="Connect"/> has subscribed to the operator-side events already.
        /// </summary>
        private bool _connected;

        /// <inheritdoc/>
        public event EventHandler<IIssue> IssueCreated;
        /// <inheritdoc/>
        public event EventHandler<IIssue> IssueUpdated;
        /// <inheritdoc/>
        public event EventHandler<IssueComment> IssueCommented;
        /// <inheritdoc/>
        public event EventHandler<IIssue> IssueShared;
        /// <inheritdoc/>
        public event EventHandler<IIssue> IssueUnshared;
        /// <inheritdoc/>
        public event EventHandler<IIssue> IssueWatched;
        /// <inheritdoc/>
        public event EventHandler<IIssue> IssueUnwatched;
        /// <inheritdoc/>
        // Raised when the operator side proposes a resolution: the underlying object
        // is stamped with a Done-category, non-terminal status (e.g. "Resolved",
        // "Awaiting Confirmation") and the issue becomes the user-facing "Resolved"
        // state. The portal itself only accepts or rejects, so this event follows the
        // operator-side workflow: Connect() listens to the workflow manager's
        // TransitionExecuted and hands every completed move to
        // NotifyResolutionProposed, which decides whether it was a proposal.
        public event EventHandler<IIssue> IssueResolutionProposed;
        /// <inheritdoc/>
        public event EventHandler<IIssue> IssueResolutionAccepted;
        /// <inheritdoc/>
        public event EventHandler<IIssue> IssueResolutionRejected;
        /// <inheritdoc/>
        public event EventHandler<IIssue> IssueClosed;

        /// <summary>
        /// Initializes a new instance of the class. Invoked by WebExpress via reflection.
        /// </summary>
        /// <param name="componentHub">The component hub.</param>
        /// <param name="httpServerContext">The reference to the context of the host.</param>
        [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Used via Reflection.")]
        private PortalManager(IComponentHub componentHub, IHttpServerContext httpServerContext)
        {
            _componentHub = componentHub;
            _httpServerContext = httpServerContext;
        }

        /// <inheritdoc/>
        public IssueParticipant CurrentUser
        {
            get
            {
                var caller = Caller;

                return caller == Guid.Empty ? null : ToParticipant(CoreHub.IdentityManager.GetIdentity(caller));
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IssueParticipant> GetOrganizationMembers()
        {
            return GetOrganizationMembers(null);
        }

        /// <summary>
        /// Lists the active members of the caller's organization.
        /// </summary>
        /// <param name="callerId">The caller or <see langword="null"/> for the current identity.</param>
        /// <returns>The directory or an empty list for callers without an active tenant account.</returns>
        public IReadOnlyList<IssueParticipant> GetOrganizationMembers(Guid? callerId)
        {
            if (Viewer.Resolve(callerId).TenantId is not Guid tenantId)
            {
                return [];
            }

            return [.. CoreHub.IdentityManager
                .GetIdentities(new Query<Identity>())
                .Where(i => i.State == IdentityState.Active && i.TenantId == tenantId)
                .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .Select(ToParticipant)];
        }

        /// <inheritdoc/>
        public IReadOnlyList<ShareTarget> GetShareTargets()
        {
            return GetShareTargets(null);
        }

        /// <summary>
        /// Lists what the caller may share a request with: the accounts of the own tenant and
        /// of the own organizations, the groups the caller is a member of and the own
        /// organizations. An administrator is offered all of them.
        /// </summary>
        /// <param name="callerId">The caller or <see langword="null"/> for the current identity.</param>
        /// <returns>The targets, organizations first, then groups, then accounts.</returns>
        public IReadOnlyList<ShareTarget> GetShareTargets(Guid? callerId)
        {
            var viewer = Viewer.Resolve(callerId);
            if (viewer.Id == Guid.Empty)
            {
                return [];
            }

            var administrator = AccountAuthorization.IsAdministrator(viewer.Id);
            var organizations = administrator
                ? CoreHub.OrganizationManager.GetOrganizations()
                : [.. CoreHub.OrganizationManager.GetOrganizationsOf(viewer.Id)
                    // who belongs to an organization may also share with its sub-organizations
                    .SelectMany(x => CoreHub.OrganizationManager.GetDescendantsOf(x.Id).Prepend(x))
                    .DistinctBy(x => x.Id)];
            var own = CoreHub.OrganizationManager.GroupsOf(viewer.Id).ToHashSet();
            var circle = organizations.SelectMany(CoreHub.OrganizationManager.MembersOf).ToHashSet();

            var groups = CoreHub.GroupManager.GetGroups(new Query<Group>())
                .Where(g => g.Id != Group.AuthenticatedId && g.Id != Group.AnonymousId)
                .Where(g => administrator || own.Contains(g.Id))
                .OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase);

            var persons = CoreHub.IdentityManager.GetIdentities(new Query<Identity>())
                .Where(i => i.State == IdentityState.Active && i.Id != viewer.Id)
                .Where(i => administrator || (viewer.TenantId is Guid tenantId && i.TenantId == tenantId) || circle.Contains(i.Id))
                .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase);

            return
            [
                .. organizations.Select(o => new ShareTarget(ShareTarget.Organization(o.Id), o.Name)),
                .. groups.Select(g => new ShareTarget(ShareTarget.Group(g.Id), g.Name)),
                .. persons.Select(i => new ShareTarget(ShareTarget.Person(i.Id), i.Name))
            ];
        }

        /// <summary>
        /// Names the groups and organizations a request is shared with.
        /// </summary>
        /// <param name="objectId">The request.</param>
        /// <returns>The entries as participants without an address.</returns>
        private static IEnumerable<IssueParticipant> SharedAudiences(Guid objectId)
        {
            var shares = CoreHub.ShareManager.GetAudienceShares().Where(x => x.ObjectId == objectId).ToList();
            if (shares.Count == 0)
            {
                return [];
            }

            var organizations = CoreHub.OrganizationManager.GetOrganizations().ToDictionary(x => x.Id, x => x.Name);
            var groups = CoreHub.GroupManager.GetGroups(new Query<Group>()).ToDictionary(x => x.Id, x => x.Name);

            return shares.Select(x => x.OrganizationId is Guid organizationId
                    ? (organizations.TryGetValue(organizationId, out var organization)
                        ? new IssueParticipant { Id = ShareTarget.Organization(organizationId), Name = organization }
                        : null)
                    : (x.GroupId is Guid groupId && groups.TryGetValue(groupId, out var group)
                        ? new IssueParticipant { Id = ShareTarget.Group(groupId), Name = group }
                        : null))
                .Where(x => x is not null);
        }

        /// <inheritdoc/>
        public IReadOnlyList<IRequestType> GetRequestTypes()
        {
            var viewer = Viewer.Resolve(null);

            return [.. GetOfferedClasses(viewer).Select(BuildRequestType)];
        }

        /// <inheritdoc/>
        public IRequestType GetRequestType(string requestTypeKey)
        {
            if (string.IsNullOrWhiteSpace(requestTypeKey))
            {
                return null;
            }

            return GetRequestTypes()
                .FirstOrDefault(r => string.Equals(r.Key, requestTypeKey, StringComparison.OrdinalIgnoreCase));
        }

        /// <inheritdoc/>
        public IReadOnlyList<IIssue> GetIssues(IssueScope scope)
        {
            return GetIssues(scope, null);
        }

        /// <summary>
        /// Lists the issues visible to the caller in the selected scope.
        /// </summary>
        /// <param name="scope">The issue list to return.</param>
        /// <param name="callerId">The caller or <see langword="null"/> for the current identity.</param>
        /// <returns>The visible issues ordered by their most recent update.</returns>
        public IReadOnlyList<IIssue> GetIssues(IssueScope scope, Guid? callerId)
        {
            var viewer = Viewer.Resolve(callerId);

            if (!viewer.IsSystem && viewer.Id == Guid.Empty)
            {
                return [];
            }

            // the organization is a tenant: an operator-side account belongs to none and has no
            // organization scope to list
            if (scope == IssueScope.Organization && !viewer.IsSystem && viewer.TenantId is null)
            {
                return [];
            }

            // operator grants and clearance evaluated by the core for the explicit caller
            using var acting = callerId.HasValue ? CoreHub.SessionManager.BeginIdentity(viewer.Id) : null;

            var classes = GetPortalClasses();
            var requestTypes = classes.ToDictionary(cls => cls.Id, BuildRequestType);

            // load the share/watch relations once and group them by object so the
            // per-issue projection does not issue one query per row.
            var sharesByObject = CoreHub.ShareManager
                .GetShares(new Query<ObjectShare>())
                .GroupBy(s => s.ObjectId)
                .ToDictionary(g => g.Key, g => g.ToList());
            var watchersByObject = CoreHub.WatcherManager
                .GetWatchers(new Query<ObjectWatcher>())
                .GroupBy(w => w.ObjectId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var issues = new List<IIssue>();

            foreach (var cls in classes)
            {
                var context = BuildClassContext(cls);
                var objects = ReadObjects(new Query<ObjectEntity>().WhereEquals(x => x.ClassId, cls.Id));
                var operatorReadable = viewer.IsOperator ? viewer.ReadableIds(cls.Id) : null;

                foreach (var entity in objects)
                {
                    sharesByObject.TryGetValue(entity.Id, out var shares);
                    watchersByObject.TryGetValue(entity.Id, out var watchers);

                    var access = viewer.AccessTo(entity, shares, operatorReadable);

                    if (access == IssueAccess.None)
                    {
                        continue;
                    }

                    if (scope == IssueScope.Mine && !viewer.IsSystem)
                    {
                        var isMine = access is IssueAccess.Requester or IssueAccess.Participant
                            || (watchers?.Any(w => w.IdentityId == viewer.Id) ?? false);

                        if (!isMine)
                        {
                            continue;
                        }
                    }
                    else if (scope == IssueScope.Organization && !viewer.IsSystem)
                    {
                        // the organization's issues are the ones its members filed; a request of
                        // another tenant in a workspace both are served by is not part of it
                        if (viewer.TenantOf(entity.CreatorId) != viewer.TenantId)
                        {
                            continue;
                        }
                    }

                    issues.Add(BuildIssue(entity, context, requestTypes[cls.Id], shares, watchers, comments: null, viewer: viewer));
                }
            }

            return [.. issues.OrderByDescending(i => i.Updated)];
        }

        /// <inheritdoc/>
        public IIssue GetIssue(string issueKey)
        {
            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out var cls, out _);

            return entity is null ? null : BuildIssue(entity, cls, viewer);
        }

        /// <inheritdoc/>
        public IssueCapabilities GetCapabilities(string issueKey)
        {
            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out var cls, out var access);

            if (entity is null || viewer.Id == Guid.Empty)
            {
                return IssueCapabilities.None;
            }

            var owner = access is IssueAccess.Requester or IssueAccess.System;
            var watching = CoreHub.WatcherManager.GetWatchers(entity.Id).Any(w => w.IdentityId == viewer.Id);

            // the request of an archived workspace can be read and followed, nothing more
            if (WorkspaceArchive.IsArchived(entity.WorkspaceId))
            {
                return new IssueCapabilities { IsWatching = watching };
            }

            var context = owner ? BuildClassContext(cls) : null;

            return new IssueCapabilities
            {
                CanComment = true,
                CanWriteInternal = CommentAudienceOf(entity, viewer).MayWriteInternal,
                CanShare = owner || access == IssueAccess.Participant,
                CanDelete = owner,
                Accept = ToAction(OfferedTransition(entity, context, PortalAcceptPostFunction.RuleKey, viewer)),
                Reject = ToAction(OfferedTransition(entity, context, PortalRejectPostFunction.RuleKey, viewer)),
                CanRestrict = owner
                    || (access == IssueAccess.ServiceTeam
                        && CoreHub.PermissionManager?.IsGranted(viewer.Id, typeof(ObjectUpdatePermission), PageAuthorization.ChainOf(entity)) != false),
                IsWatching = watching
            };
        }

        /// <inheritdoc/>
        public IIssue CreateIssue(string requestTypeKey, string templateKey, string title, string description, string priority, bool restricted = false, IReadOnlyDictionary<string, string> values = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(requestTypeKey);
            ArgumentException.ThrowIfNullOrWhiteSpace(title);

            var viewer = Viewer.Resolve(null);

            if (!viewer.IsSystem && viewer.Id == Guid.Empty)
            {
                throw new PortalForbiddenException("Sign in to submit a request.");
            }

            lock (_gate)
            {
                // a request type the caller is not offered does not exist for them, whatever its
                // key - a customer cannot file into a workspace that does not serve their tenant
                var cls = GetOfferedClasses(viewer)
                    .FirstOrDefault(c => string.Equals(RequestTypeKey(c), Slug(requestTypeKey), StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidOperationException($"Request type '{requestTypeKey}' not found.");

                var context = BuildClassContext(cls);

                // a service request presets values; a portal-flagged form contributes its
                // description as a prefill when none was supplied
                var serviceRequest = FindServiceRequest(cls.Id, templateKey);
                var form = string.IsNullOrWhiteSpace(templateKey) || serviceRequest is not null
                    ? null
                    : context.Templates.FirstOrDefault(f => string.Equals(Slug(f.Name), Slug(templateKey), StringComparison.OrdinalIgnoreCase));

                // a named template that is gone (archived, deleted, not offered to the caller)
                // must not turn into a blank request without its fields and security level
                if (!string.IsNullOrWhiteSpace(templateKey) && serviceRequest is null && form is null)
                {
                    throw new InvalidOperationException($"Template '{templateKey}' not found.");
                }

                var presets = serviceRequest is null
                    ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string>(CoreHub.TemplateManager.GetPresets(serviceRequest.Id), StringComparer.OrdinalIgnoreCase);

                // a service request decides which fields the requester fills
                var definition = ServicePortalManager.FormOf(cls, serviceRequest);
                var describes = definition.DescriptionMode is PortalFieldSetting.Optional or PortalFieldSetting.Required;

                if (!describes || ProseText.IsEmpty(description))
                {
                    if (definition.DescriptionMode == PortalFieldSetting.Required)
                    {
                        throw new PortalConflictException("kleenestar.portal:create.refused.required");
                    }

                    description = null;
                }

                if (definition.PriorityMode is PortalFieldSetting.Hidden or PortalFieldSetting.ReadOnly)
                {
                    priority = null;
                }
                else if (definition.PriorityMode == PortalFieldSetting.Required
                    && string.IsNullOrWhiteSpace(priority)
                    && ResolvePriority(cls.Id, null) is not null)
                {
                    // a class without priorities offers no choice, so none can be demanded
                    throw new PortalConflictException("kleenestar.portal:create.refused.required");
                }

                using var held = ObjectWriteRules.HoldUnique(cls.Id);

                TakeOver(definition, values, presets);
                priority = string.IsNullOrWhiteSpace(priority) ? presets.GetValueOrDefault("Priority") : priority;

                var workspace = CoreHub.WorkspaceManager.GetWorkspace(cls.WorkspaceId);
                Guid? me = viewer.Id == Guid.Empty ? null : viewer.Id;
                var now = DateTime.UtcNow;

                var entity = new ObjectEntity
                {
                    Key = CoreHub.ObjectManager.NextObjectKey(cls.WorkspaceId) ?? NextFallbackKey(workspace),
                    Summary = title,
                    Description = !string.IsNullOrWhiteSpace(description)
                        ? ProseText.ForStorage(description)
                        : presets.GetValueOrDefault("Description") ?? form?.Description ?? string.Empty,
                    Icon = cls.Icon,
                    State = WorkspaceState.Active,
                    WorkspaceId = cls.WorkspaceId,
                    Workspace = null,
                    ClassId = cls.Id,
                    SecurityLevelId = ResolveSecurityLevel(cls.Id, presets),
                    PortalRestricted = restricted,
                    CreatorId = me,
                    UpdaterId = me,
                    Created = now,
                    Updated = now
                };

                // the request is created with everything it says in one commit: an approval its
                // first state asks for, and every rule that reacts, finds it complete
                using (CoreHub.CommitManager.BeginCommit(entity.Id, CommitType.Created, viewer.Id))
                {
                    CoreHub.ObjectManager.Add(entity);

                    if (serviceRequest is not null)
                    {
                        CoreHub.ServicePortalManager.RecordServiceRequest(entity.Id, serviceRequest);
                    }

                    if (context.WorkflowField is not null && InitialStatus(context) is { } initialStatus)
                    {
                        SetFieldValue(entity.Id, context.WorkflowField.Id, initialStatus.Name);
                    }

                    // stamp the requested priority (resolved against the class's priorities)
                    var resolvedPriority = ResolvePriority(cls.Id, priority);

                    if (context.PriorityField is not null && resolvedPriority is not null)
                    {
                        SetFieldValue(entity.Id, context.PriorityField.Id, resolvedPriority.Name);
                    }

                    ApplyPresets(entity.Id, context, presets);
                }

                // the requester always watches their own submission
                if (me is Guid requesterId)
                {
                    CoreHub.WatcherManager.Add(entity.Id, requesterId);
                }

                var issue = BuildIssue(ReadObject(entity.Id) ?? entity, cls, viewer);

                IssueCreated?.Invoke(this, issue);

                return issue;
            }
        }

        /// <summary>
        /// Returns the state a new request starts in: where its workflow starts, as an object
        /// created anywhere else does. Guessed by its category, a request could start behind the
        /// approval its workflow begins with.
        /// </summary>
        /// <param name="context">The class of the request.</param>
        /// <returns>The state, or <see langword="null"/> when the class has none.</returns>
        private static Status InitialStatus(ClassContext context)
        {
            var workflow = context.WorkflowField?.WorkflowId is Guid workflowId
                ? CoreHub.WorkflowManager.GetWorkflowWithStructure(workflowId)
                : null;

            return (workflow is null ? null : CoreHub.WorkflowManager.GetTargetStatuses(workflow, null).FirstOrDefault())
                ?? context.Statuses.FirstOrDefault(s => MapCategory(context, s) == PortalIssueState.Open)
                ?? context.Statuses.FirstOrDefault();
        }

        /// <inheritdoc/>
        public IIssue AddComment(string issueKey, string text, string visibility)
        {
            return Comment(issueKey, text, visibility, null, out _);
        }

        /// <summary>
        /// Stores a comment or a reply of the caller on a request.
        /// </summary>
        /// <param name="issueKey">The request.</param>
        /// <param name="text">The text.</param>
        /// <param name="visibility">The audience token.</param>
        /// <param name="parentId">The comment answered, or null.</param>
        /// <param name="commentId">The identifier of the stored comment.</param>
        /// <returns>The request, or null when the caller may not see it.</returns>
        private IIssue Comment(string issueKey, string text, string visibility, Guid? parentId, out Guid commentId)
        {
            commentId = Guid.Empty;
            ArgumentException.ThrowIfNullOrWhiteSpace(text);

            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out var cls, out _);
            if (entity is null)
            {
                return null;
            }

            if (viewer.Id == Guid.Empty)
            {
                throw new PortalForbiddenException("A comment needs an author.");
            }

            RefuseArchived(entity);

            // an unknown token widens rather than narrows: CommentVisibilityExtensions.Parse
            // reads anything it does not recognise as Public, so a client that misspells the
            // flag never gets a comment that is quietly hidden from the requester. The REST
            // endpoint rejects a malformed token before it reaches here.
            var audience = CommentVisibilityExtensions.Parse(visibility);

            // a customer cannot address the service team's notes - they would not see what
            // they wrote; the composer offers the internal audience to the service team only
            if (audience == CommentVisibility.InternalTeam && !CommentAudienceOf(entity, viewer).MayWriteInternal)
            {
                throw new PortalForbiddenException("Only the service team writes internal notes.");
            }

            var now = DateTime.UtcNow;

            var comment = new global::KleeneStar.Model.Entities.Comment
            {
                ObjectId = entity.Id,
                AuthorId = viewer.Id,
                ParentCommentId = parentId,
                Content = text,
                State = CommentState.Active,
                Visibility = audience,
                Created = now,
                Updated = now
            };

            CoreHub.CommentManager.Add(comment);
            commentId = comment.Id;
            Touch(entity, now, viewer);

            var issue = BuildIssue(entity, cls, viewer);
            var projected = issue.Comments.LastOrDefault(c => c.Id == comment.Id.ToString())
                ?? ToIssueComment(comment, issue.Requester);

            IssueCommented?.Invoke(this, projected);
            IssueUpdated?.Invoke(this, issue);

            return issue;
        }

        /// <summary>
        /// Stores a comment or a reply of the conversation of a request.
        /// </summary>
        /// <param name="issueKey">The request.</param>
        /// <param name="text">The text.</param>
        /// <param name="visibility">The audience token.</param>
        /// <param name="parentId">The comment answered, or null.</param>
        /// <returns>The identifier of the comment, or an empty one when the caller may not see the request.</returns>
        public Guid AddThreadComment(string issueKey, string text, string visibility, Guid? parentId)
        {
            Comment(issueKey, text, visibility, parentId, out var commentId);

            return commentId;
        }

        /// <summary>
        /// Reads who the caller is in the conversation of a request.
        /// </summary>
        /// <param name="issueKey">The request.</param>
        /// <returns>The conversation, or null when the caller may not see the request.</returns>
        public IssueThread GetThread(string issueKey)
        {
            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out _, out _);

            if (entity is null || viewer.Id == Guid.Empty)
            {
                return null;
            }

            var audience = CommentAudienceOf(entity, viewer);
            var count = CoreHub.CommentManager.GetComments(entity.Id)
                .Count(x => x.State != CommentState.Deleted && KleeneStar.Core.WebPermission.CommentAudience.Reaches(x, audience.SeesInternal));

            return new IssueThread(entity.Id, viewer.Id, audience.SeesInternal, audience.MayWriteInternal, count, WorkspaceArchive.IsArchived(entity.WorkspaceId));
        }

        /// <summary>
        /// Deletes an issue. Only the requester decides that their request goes; the service
        /// team removes an object in KleeneStar.
        /// </summary>
        /// <param name="issueKey">The issue key.</param>
        /// <returns><see langword="false"/> for an issue the caller does not see.</returns>
        /// <exception cref="PortalForbiddenException">The caller is not the requester.</exception>
        /// <exception cref="PortalConflictException">The issue has sub-objects.</exception>
        public bool DeleteIssue(string issueKey)
        {
            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out _, out var access);

            if (entity is null)
            {
                return false;
            }

            if (access is not (IssueAccess.Requester or IssueAccess.System))
            {
                throw new PortalForbiddenException("Only the requester deletes a request.");
            }

            RefuseArchived(entity);

            // the portal's own access rule has decided: a customer holds no grant on the
            // workspace, so the manager's read would not find their own request
            using (CoreHub.SecurityLevelManager.BeginUnrestricted())
            {
                try
                {
                    CoreHub.ObjectManager.Remove(entity.Id);
                }
                catch (HierarchyConflictException)
                {
                    throw new PortalConflictException("kleenestar.portal:delete.refused.children");
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public IIssue ShareIssue(string issueKey, IEnumerable<string> identityIds)
        {
            ArgumentNullException.ThrowIfNull(identityIds);

            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out var cls, out var access);
            if (entity is null)
            {
                return null;
            }

            // sharing widens the audience of somebody's request, so it is the participants'
            // decision: the requester and those it was already shared with
            if (access is not (IssueAccess.Requester or IssueAccess.Participant or IssueAccess.System))
            {
                throw new PortalForbiddenException("Only the participants of an issue share it.");
            }

            RefuseArchived(entity);

            var added = 0;

            // what the share dialog did not offer is not accepted from a hand-made request
            // either: a target outside the caller's reach is skipped, not shared
            var offered = GetShareTargets(viewer.Id)
                .Select(x => x.Id)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var raw in identityIds)
            {
                // a plain identifier names an account
                var value = Guid.TryParse(raw, out var plain) ? ShareTarget.Person(plain) : raw;
                if (value is null || !offered.Contains(value) || !ShareTarget.TryParse(value, out var kind, out var targetId))
                {
                    continue;
                }

                if (kind == ShareTarget.PersonKind)
                {
                    var before = CoreHub.ShareManager.GetShares(entity.Id).Any(s => s.IdentityId == targetId);
                    if (!before && CoreHub.ShareManager.Add(entity.Id, targetId) is not null)
                    {
                        added++;
                    }
                }
                else if (CoreHub.ShareManager.AddAudience
                (
                    entity.Id,
                    kind == ShareTarget.GroupKind ? targetId : null,
                    kind == ShareTarget.OrganizationKind ? targetId : null
                ))
                {
                    added++;
                }
            }

            if (added > 0)
            {
                Touch(entity, DateTime.UtcNow, viewer);
            }

            var issue = BuildIssue(entity, cls, viewer);

            if (added > 0)
            {
                IssueShared?.Invoke(this, issue);
                IssueUpdated?.Invoke(this, issue);
            }

            return issue;
        }

        /// <inheritdoc/>
        public IIssue UnshareIssue(string issueKey, string identityId)
        {
            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out var cls, out var access);
            if (entity is null)
            {
                return null;
            }

            Guid parsed;
            var audienceKind = default(char);
            if (!Guid.TryParse(identityId, out parsed) && ShareTarget.TryParse(identityId, out var kind, out var targetId))
            {
                audienceKind = kind == ShareTarget.PersonKind ? default : kind;
                parsed = targetId;
            }

            // the requester decides who shares their request; anyone it was shared with may
            // leave it, but not show somebody else the door
            var allowed = access is IssueAccess.Requester or IssueAccess.System
                || (access == IssueAccess.Participant && parsed == viewer.Id);

            if (!allowed)
            {
                throw new PortalForbiddenException("Only the requester revokes a share of somebody else.");
            }

            var removed = parsed != Guid.Empty && (audienceKind == default
                ? CoreHub.ShareManager.Remove(entity.Id, parsed)
                : CoreHub.ShareManager.RemoveAudience
                (
                    entity.Id,
                    audienceKind == ShareTarget.GroupKind ? parsed : null,
                    audienceKind == ShareTarget.OrganizationKind ? parsed : null
                ));

            if (removed)
            {
                Touch(entity, DateTime.UtcNow, viewer);
            }

            // a participant who just left no longer sees the issue: they are answered with its
            // head data, which they saw a moment ago, and not with its timeline
            var issue = removed && parsed == viewer.Id && access == IssueAccess.Participant
                ? BuildIssue(entity, BuildClassContext(cls), BuildRequestType(cls), shares: null, watchers: null, comments: null, viewer: Viewer.System)
                : BuildIssue(entity, cls, viewer);

            if (removed)
            {
                IssueUnshared?.Invoke(this, issue);
                IssueUpdated?.Invoke(this, issue);
            }

            return issue;
        }

        /// <inheritdoc/>
        public IIssue SetRestricted(string issueKey, bool restricted)
        {
            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out var cls, out var access);
            if (entity is null)
            {
                return null;
            }

            // the requester decides whether their organization sees their request; the service
            // team may change it on the operator's word when it may change the object at all
            var allowed = access is IssueAccess.Requester or IssueAccess.System
                || (access == IssueAccess.ServiceTeam
                    && CoreHub.PermissionManager?.IsGranted(viewer.Id, typeof(ObjectUpdatePermission), PageAuthorization.ChainOf(entity)) != false);

            if (!allowed)
            {
                throw new PortalForbiddenException("Only the requester changes who sees the issue.");
            }

            RefuseArchived(entity);

            if (entity.PortalRestricted == restricted)
            {
                return BuildIssue(entity, cls, viewer);
            }

            entity.PortalRestricted = restricted;
            Touch(entity, DateTime.UtcNow, viewer);

            var issue = BuildIssue(entity, cls, viewer);

            IssueUpdated?.Invoke(this, issue);

            return issue;
        }

        /// <inheritdoc/>
        public IIssue Watch(string issueKey)
        {
            return SetWatching(issueKey, true);
        }

        /// <inheritdoc/>
        public IIssue Unwatch(string issueKey)
        {
            return SetWatching(issueKey, false);
        }

        /// <inheritdoc/>
        public IIssue AcceptResolution(string issueKey)
        {
            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out var cls, out var access);
            if (entity is null)
            {
                return null;
            }

            RequireRequester(access);
            RefuseArchived(entity);

            var context = BuildClassContext(cls);
            var transition = OfferedTransition(entity, context, PortalAcceptPostFunction.RuleKey, viewer);

            if (transition is null)
            {
                var current = BuildIssue(entity, cls, viewer);

                // closed issues are an idempotent no-op: re-accepting after the issue has
                // been closed is allowed (concept §API: "Accepting is idempotent on closed
                // issues — repeated calls have no further effect"). From any other state the
                // workflow lets nobody confirm anything, which is a 409
                return current.PortalState == PortalIssueState.Closed
                    ? current
                    : throw new PortalConflictException("kleenestar.portal:accept.conflict");
            }

            var moved = Follow(entity, context, transition, viewer);

            AddSystemComment(entity.Id, $"{transition.Name}: {moved.Source?.Name} → {moved.Target?.Name}", DateTime.UtcNow, viewer);

            var issue = BuildIssue(entity, cls, viewer);

            IssueResolutionAccepted?.Invoke(this, issue);

            if (issue.PortalState == PortalIssueState.Closed)
            {
                IssueClosed?.Invoke(this, issue);
            }

            IssueUpdated?.Invoke(this, issue);

            return issue;
        }

        /// <inheritdoc/>
        public IIssue RejectResolution(string issueKey, string reason)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reason);

            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out var cls, out var access);
            if (entity is null)
            {
                return null;
            }

            RequireRequester(access);
            RefuseArchived(entity);

            var context = BuildClassContext(cls);
            var transition = OfferedTransition(entity, context, PortalRejectPostFunction.RuleKey, viewer)
                ?? throw new PortalConflictException("kleenestar.portal:reject.conflict");

            Follow(entity, context, transition, viewer);
            AddSystemComment(entity.Id, $"{transition.Name}: {reason.Trim()}", DateTime.UtcNow, viewer);

            var issue = BuildIssue(entity, cls, viewer);

            IssueResolutionRejected?.Invoke(this, issue);
            IssueUpdated?.Invoke(this, issue);

            return issue;
        }

        /// <summary>
        /// Returns what plugins tell about an issue, such as the device handed out for it.
        /// </summary>
        /// <param name="issueKey">The issue.</param>
        /// <returns>The sections; empty for everybody but the requester, whom the issue is shared
        /// with and the service team.</returns>
        public IReadOnlyList<RequestDetailSection> GetDetails(string issueKey)
        {
            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out _, out var access);

            // a colleague who finds the request in the list of the organization does not need to
            // know which device somebody got
            return entity is null || access is IssueAccess.None or IssueAccess.Organization
                ? []
                : CoreHub.RequestDetailManager.Read(entity);
        }

        /// <summary>
        /// Returns the transition the workflow marks for an action of the requester and lets them
        /// take from the current state.
        /// </summary>
        /// <param name="entity">The object.</param>
        /// <param name="context">The class projection context, or <see langword="null"/>.</param>
        /// <param name="mark">The key of the mark.</param>
        /// <param name="viewer">Who would take it.</param>
        /// <returns>The transition, or <see langword="null"/>.</returns>
        private static Transition OfferedTransition(ObjectEntity entity, ClassContext context, string mark, Viewer viewer)
        {
            if (context?.Workflow is not { } workflow)
            {
                return null;
            }

            var data = CoreHub.ValueManager.GetValue(entity.Id, context.WorkflowField.Id)?.Data;

            if (CoreHub.WorkflowManager.ResolveStatus(workflow, data) is not { } source)
            {
                return null;
            }

            var marked = Marked(workflow, mark).Where(x => x.SourceId == source.Id).ToList();

            if (marked.Count == 0)
            {
                return null;
            }

            // the guards decide for the requester as they do for everybody else
            var offered = CoreHub.WorkflowManager
                .GetOfferedStatuses(workflow, source, entity, context.WorkflowField, viewer.Id)
                .Select(x => x.Id)
                .ToHashSet();

            return marked.FirstOrDefault(x => offered.Contains(x.TargetId));
        }

        /// <summary>
        /// Returns the active transitions that carry a mark of the portal.
        /// </summary>
        /// <param name="workflow">The workflow with its structure, or <see langword="null"/>.</param>
        /// <param name="mark">The key of the mark.</param>
        /// <returns>The transitions.</returns>
        private static IEnumerable<Transition> Marked(Workflow workflow, string mark)
        {
            return (workflow?.Transitions ?? [])
                .Where(x => x.State == TransitionState.Active && x.PostFunctionKeys?.Contains(mark, StringComparer.OrdinalIgnoreCase) == true)
                .OrderBy(x => x.RawId);
        }

        /// <summary>
        /// Describes a transition to the page that offers it.
        /// </summary>
        /// <param name="transition">The transition, or <see langword="null"/>.</param>
        /// <returns>The action, or <see langword="null"/>.</returns>
        private static IssueAction ToAction(Transition transition)
        {
            return transition is null ? null : new IssueAction(transition.Name, transition.Target?.Name);
        }

        /// <summary>
        /// Takes a transition on behalf of the requester, as the workflow demands it: with its
        /// guards, validators and post functions, in one commit that names who acted.
        /// </summary>
        /// <param name="entity">The object.</param>
        /// <param name="context">The class projection context.</param>
        /// <param name="transition">The transition.</param>
        /// <param name="viewer">Who takes it.</param>
        /// <returns>The executed move.</returns>
        /// <exception cref="PortalConflictException">The workflow refuses it; the message says why.</exception>
        private static WorkflowTransitionResult Follow(ObjectEntity entity, ClassContext context, Transition transition, Viewer viewer)
        {
            var result = CoreHub.WorkflowManager.ExecuteTransition(entity.Id, context.WorkflowField.Id, transition.TargetId, viewer.Id);

            return result.Succeeded
                ? result
                : throw new PortalConflictException(WorkflowTransitionNotice.Explain(result, WebEx.CurrentRequest));
        }

        /// <summary>
        /// Release of unmanaged resources reserved during use.
        /// </summary>
        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }

        /// <inheritdoc/>
        public IReadOnlyList<Workspace> GetWorkspaces()
        {
            return GetWorkspaces(null);
        }

        /// <summary>
        /// Lists the active concrete workspaces serving the caller or readable by the operator.
        /// </summary>
        /// <param name="callerId">The caller or <see langword="null"/> for the current identity.</param>
        /// <returns>The visible workspaces ordered by name.</returns>
        public IReadOnlyList<Workspace> GetWorkspaces(Guid? callerId)
        {
            var viewer = Viewer.Resolve(callerId);

            if (!viewer.IsSystem && viewer.Id == Guid.Empty)
            {
                return [];
            }

            // operator grants and clearance evaluated by the core for the explicit caller
            using var acting = callerId.HasValue ? CoreHub.SessionManager.BeginIdentity(viewer.Id) : null;

            // an abstract workspace holds no requests: it is a base for other workspaces
            var workspaces = ReadWorkspaces()
                .Where(w => w.State == WorkspaceState.Active && !w.Abstract);

            // tenant-scoped: an identity with a tenant only sees workspaces that
            // serve it. Operator-side identities (no tenant) see every active workspace
            // the operator side lets them read - useful for an internal "Settings" view
            // of the portal.
            if (viewer.TenantId is { } callerTenantId)
            {
                workspaces = workspaces
                    .Where(w => w.Tenants != null && w.Tenants.Any(t => t.Id == callerTenantId));
            }
            else if (!viewer.IsSystem)
            {
                workspaces = workspaces.Where(w => ContentVisibility.MayRead(w.Id));
            }

            return [.. workspaces.OrderBy(w => w.Name, StringComparer.OrdinalIgnoreCase)];
        }

        /// <inheritdoc/>
        public Workspace GetWorkspace(string workspaceKey)
        {
            if (string.IsNullOrWhiteSpace(workspaceKey))
            {
                return null;
            }

            return CoreHub.WorkspaceManager
                .GetWorkspaces(new Query<Workspace>())
                .FirstOrDefault(w => string.Equals(w.Key, workspaceKey, StringComparison.OrdinalIgnoreCase));
        }

        /// <inheritdoc/>
        public IReadOnlyList<Class> GetClasses(Guid workspaceId)
        {
            return [.. CoreHub.ClassManager
                .GetClasses(new Query<Class>().WhereEquals(x => x.WorkspaceId, workspaceId))
                .Where(c => c.State == ClassState.Active)
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)];
        }

        /// <inheritdoc/>
        public Class GetClass(Guid classId)
        {
            return CoreHub.ClassManager.GetClass(classId);
        }

        /// <inheritdoc/>
        public Class TogglePortalVisible(Guid classId)
        {
            var cls = CoreHub.ClassManager.GetClass(classId);
            if (cls is null)
            {
                return null;
            }

            cls.PortalVisible = !cls.PortalVisible;
            cls.Updated = DateTime.UtcNow;
            CoreHub.ClassManager.Update(cls);

            return cls;
        }

        /// <inheritdoc/>
        public IReadOnlyList<Field> GetFields(Guid classId)
        {
            return [.. CoreHub.FieldManager
                .GetFields(new ClassIdParameter(classId))
                .Where(f => !f.Deprecated && f.State == FieldState.Active)
                .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)];
        }

        /// <inheritdoc/>
        public IReadOnlyList<Status> GetStatuses(Guid classId)
        {
            return [.. CoreHub.StatusManager
                .GetStatuses(new ClassIdParameter(classId))
                .Where(s => s.State == StatusState.Active)
                .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)];
        }

        /// <inheritdoc/>
        public IReadOnlyList<Priority> GetPriorities(Guid classId)
        {
            return [.. CoreHub.PriorityManager
                .GetPriorities(new ClassIdParameter(classId))
                .Where(p => p.State == PriorityState.Active)
                .OrderBy(p => p.Order)
                .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)];
        }

        /// <inheritdoc/>
        public IReadOnlyList<Form> GetForms(Guid classId)
        {
            return [.. CoreHub.FormManager
                .GetForms(new ClassIdParameter(classId))
                .Where(f => f.State == FormState.Active)
                .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)];
        }

        /// <inheritdoc/>
        public IReadOnlyList<Form> GetPortalTemplates(Guid classId)
        {
            return GetPortalTemplatesList(classId);
        }

        /// <inheritdoc/>
        public Form TogglePortalTemplate(Guid formId)
        {
            var form = CoreHub.FormManager
                .GetForms(new Query<Form>())
                .FirstOrDefault(f => f.Id == formId);
            if (form is null)
            {
                return null;
            }

            form.PortalTemplate = !form.PortalTemplate;
            form.Updated = DateTime.UtcNow;
            CoreHub.FormManager.Update(form);

            return form;
        }

        /// <inheritdoc/>
        public Field AddField(Guid classId, string name, string description, FieldType fieldType, FieldCardinality cardinality, bool required, bool uniqueConstraint)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            var cls = CoreHub.ClassManager.GetClass(classId)
                ?? throw new InvalidOperationException($"Class '{classId}' not found.");

            if (FieldManager.ReservedFieldNames.Any(r => string.Equals(r, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"Field name '{name}' is reserved.");
            }

            var now = DateTime.UtcNow;
            var field = new Field
            {
                Name = name,
                Description = description ?? string.Empty,
                ClassId = cls.Id,
                FieldType = fieldType,
                Cardinality = cardinality,
                Required = required,
                Unique = uniqueConstraint,
                Deprecated = false,
                State = FieldState.Active,
                Created = now,
                Updated = now
            };

            CoreHub.FieldManager.Add(field);
            return field;
        }

        /// <inheritdoc/>
        public Field UpdateField(Guid fieldId, string name, string description, FieldType fieldType, FieldCardinality cardinality, bool required, bool uniqueConstraint)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            var field = CoreHub.FieldManager.GetField(fieldId);
            if (field is null)
            {
                return null;
            }

            field.Name = name;
            field.Description = description ?? string.Empty;
            field.FieldType = fieldType;
            field.Cardinality = cardinality;
            field.Required = required;
            field.Unique = uniqueConstraint;
            field.Updated = DateTime.UtcNow;

            CoreHub.FieldManager.Update(field);
            return field;
        }

        /// <inheritdoc/>
        public Field CopyField(Guid fieldId)
        {
            var source = CoreHub.FieldManager.GetField(fieldId);
            if (source is null)
            {
                return null;
            }

            var baseName = source.Name;
            var candidate = baseName + " (copy)";
            var suffix = 2;
            while (CoreHub.FieldManager.GetFields(new ClassIdParameter(source.ClassId)).Any(f => string.Equals(f.Name, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                candidate = $"{baseName} (copy {suffix++})";
            }

            return AddField(source.ClassId, candidate, source.Description, source.FieldType, source.Cardinality, source.Required, source.Unique);
        }

        /// <inheritdoc/>
        public bool DeleteField(Guid fieldId)
        {
            var field = CoreHub.FieldManager.GetField(fieldId);
            if (field is null)
            {
                return false;
            }

            field.Deprecated = true;
            field.Updated = DateTime.UtcNow;
            CoreHub.FieldManager.Update(field);

            return true;
        }

        /// <summary>
        /// Adds or removes the watch relationship between the current identity and the
        /// addressed issue and raises the corresponding events.
        /// </summary>
        /// <param name="issueKey">The issue key.</param>
        /// <param name="watch"><see langword="true"/> to watch, <see langword="false"/> to unwatch.</param>
        /// <returns>The updated issue projection, or <see langword="null"/> when the issue does not exist.</returns>
        /// <exception cref="PortalConflictException">
        /// Thrown when <paramref name="watch"/> is <see langword="false"/> and the calling
        /// identity is not subscribed to the issue (concept §API: 409 Conflict on
        /// <c>DELETE</c> of a non-existent subscription).
        /// </exception>
        private IIssue SetWatching(string issueKey, bool watch)
        {
            var viewer = Viewer.Resolve(null);
            var entity = ResolveIssueObject(issueKey, viewer, out var cls, out _);

            if (entity is null)
            {
                return null;
            }

            if (viewer.Id == Guid.Empty)
            {
                throw new PortalForbiddenException("Sign in to watch an issue.");
            }

            var me = viewer.Id;

            // the unwatch path is a state conflict when the caller has nothing to
            // unsubscribe from — the REST layer maps this to 409.
            if (!watch && !CoreHub.WatcherManager.GetWatchers(entity.Id).Any(w => w.IdentityId == me))
            {
                throw new PortalConflictException("You are not watching this issue.");
            }

            var changed = watch
                ? CoreHub.WatcherManager.Add(entity.Id, me) is not null
                : CoreHub.WatcherManager.Remove(entity.Id, me);

            if (changed)
            {
                Touch(entity, DateTime.UtcNow, viewer);
            }

            var issue = BuildIssue(entity, cls, viewer);

            if (changed)
            {
                if (watch) { IssueWatched?.Invoke(this, issue); }
                else { IssueUnwatched?.Invoke(this, issue); }
                IssueUpdated?.Invoke(this, issue);
            }

            return issue;
        }

        /// <summary>
        /// Refuses to change a request whose workspace is archived. A customer holds no grant on
        /// the workspace, so the permission check that protects its content is not asked here.
        /// </summary>
        /// <param name="entity">The request.</param>
        /// <exception cref="PortalForbiddenException">The workspace is archived.</exception>
        private static void RefuseArchived(ObjectEntity entity)
        {
            if (WorkspaceArchive.IsArchived(entity.WorkspaceId))
            {
                throw new PortalForbiddenException("kleenestar.portal:archived.refused");
            }
        }

        /// <summary>
        /// Refuses an action that belongs to the requester alone - accepting or rejecting the
        /// resolution of their request.
        /// </summary>
        /// <param name="access">The caller's access to the issue.</param>
        /// <exception cref="PortalForbiddenException">The caller is not the requester.</exception>
        private static void RequireRequester(IssueAccess access)
        {
            if (access is not (IssueAccess.Requester or IssueAccess.System))
            {
                throw new PortalForbiddenException("Only the requester accepts or rejects a resolution.");
            }
        }

        /// <summary>
        /// Fires the <see cref="IssueResolutionProposed"/> event for an issue whose
        /// workflow status has just been stamped with a Done-category, non-terminal
        /// status by the operator workflow. The portal REST layer never reaches this
        /// helper directly; it is intended to be called from the operator workflow
        /// code the moment a status transitions to the "awaiting requester
        /// confirmation" station of a portal-visible class.
        /// </summary>
        /// <param name="objectId">The underlying object id.</param>
        /// <returns>The projected issue when the event was raised, <see langword="null"/> otherwise.</returns>
        public IIssue NotifyResolutionProposed(Guid objectId)
        {
            // the event announces what happened to the issue, not what the operator who moved
            // it may read - the subscribers address the requester
            var entity = ReadObject(objectId);
            if (entity is null)
            {
                return null;
            }

            var cls = CoreHub.ClassManager.GetClass(entity.ClassId);
            if (cls is null || !cls.PortalVisible)
            {
                return null;
            }

            var context = BuildClassContext(cls);
            var issue = BuildIssue(entity, context, requestType: null, shares: null, watchers: null, comments: null, viewer: Viewer.System);

            if (issue.PortalState == PortalIssueState.Resolved)
            {
                IssueResolutionProposed?.Invoke(this, issue);
                return issue;
            }

            return null;
        }

        /// <inheritdoc/>
        public void Connect()
        {
            lock (_gate)
            {
                if (_connected)
                {
                    return;
                }

                _connected = true;
            }

            // every completed move is offered; NotifyResolutionProposed keeps the ones that
            // brought a portal-visible object where its requester confirms the result
            CoreHub.WorkflowManager.TransitionExecuted += (_, result) => OnTransitionExecuted(result);
        }

        /// <summary>
        /// Derives the portal's resolution event from a completed workflow transition.
        /// </summary>
        /// <remarks>
        /// The handler runs inside the operator's transition, so a failure here must not
        /// reach the workflow: the move was legitimate, and the portal not being told is the
        /// smaller fault. It is logged and the transition completes.
        /// </remarks>
        /// <param name="result">The completed transition.</param>
        private void OnTransitionExecuted(WorkflowTransitionResult result)
        {
            if (result?.Outcome != WorkflowTransitionOutcome.Executed)
            {
                return;
            }

            try
            {
                NotifyResolutionProposed(result.ObjectId);
            }
            catch (Exception ex)
            {
                _httpServerContext?.Log?.Exception(ex);
            }
        }

        /// <summary>
        /// Gets the identity acting on this call chain, or <see cref="Guid.Empty"/> for an
        /// anonymous caller and for the system.
        /// </summary>
        private static Guid Caller => CoreHub.SessionManager?.GetCurrentIdentityId(null) ?? Guid.Empty;

        /// <summary>
        /// Reads an object by id the way the portal's own rule needs it - without the
        /// operator-side narrowing, which <see cref="Viewer.AccessTo"/> replaces.
        /// </summary>
        /// <param name="objectId">The object id.</param>
        /// <returns>The object, or <see langword="null"/> when it does not exist.</returns>
        private static ObjectEntity ReadObject(Guid objectId)
        {
            using var unrestricted = CoreHub.SecurityLevelManager?.BeginUnrestricted();

            return CoreHub.ObjectManager.GetObject(objectId);
        }

        /// <summary>
        /// Reads objects without the operator-side narrowing, for the portal's own rule.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The materialized objects.</returns>
        private static List<ObjectEntity> ReadObjects(IQuery<ObjectEntity> query)
        {
            using var unrestricted = CoreHub.SecurityLevelManager?.BeginUnrestricted();

            return [.. CoreHub.ObjectManager.GetObjects(query)];
        }

        /// <summary>
        /// Reads the workspaces without the operator-side narrowing: which workspaces serve a
        /// tenant is a fact of the installation, not of the caller's grants.
        /// </summary>
        /// <returns>The workspaces.</returns>
        private static List<Workspace> ReadWorkspaces()
        {
            using var unrestricted = CoreHub.SecurityLevelManager?.BeginUnrestricted();

            return [.. CoreHub.WorkspaceManager.GetWorkspaces(new Query<Workspace>())];
        }

        /// <summary>
        /// Returns the active, non-abstract classes flagged portal-visible, ordered by
        /// name so the catalog (and the palette assignment) is stable.
        /// </summary>
        /// <returns>The portal-visible classes.</returns>
        private static List<Class> GetPortalClasses()
        {
            return [.. CoreHub.ClassManager
                .GetClasses(new Query<Class>().Where(x => x.PortalVisible))
                .Where(c => c.State == ClassState.Active && !c.IsAbstract)

                // a class of an abstract workspace takes no requests there
                .Where(c => CoreHub.WorkspaceManager.GetWorkspace(c.WorkspaceId)?.Abstract != true)
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)];
        }

        /// <summary>
        /// Returns the classes a caller may file a request in. The requests of an archived
        /// workspace stay readable, but it takes no new ones.
        /// </summary>
        /// <param name="viewer">The caller.</param>
        /// <returns>The classes.</returns>
        private static IEnumerable<Class> GetOfferedClasses(Viewer viewer)
        {
            return GetPortalClasses().Where(viewer.Offers).Where(x => !WorkspaceArchive.IsArchived(x.WorkspaceId));
        }

        /// <summary>
        /// Projects a portal-visible class to its request-type representation,
        /// including the portal-flagged forms as templates.
        /// </summary>
        /// <param name="cls">The class to project.</param>
        /// <returns>The request-type projection.</returns>
        private static RequestType BuildRequestType(Class cls)
        {
            // the service requests come first: they are what a customer is meant to order from
            var templates = GetServiceRequestTemplates(cls.Id)
                .Select(ToTemplate)
                .Concat(GetPortalTemplatesList(cls.Id).Select(f => (ITemplate)new TemplateProjection
                {
                    Key = Slug(f.Name),
                    Title = f.Name,
                    Description = f.Description
                }))
                .ToList();

            return new RequestType
            {
                ClassId = cls.Id,
                Key = RequestTypeKey(cls),
                Title = cls.Name,
                Description = cls.Description,
                Icon = cls.Icon,
                Templates = templates
            };
        }

        /// <summary>
        /// Derives the stable key of the request type a class is offered as.
        /// </summary>
        /// <remarks>
        /// A class name is unique per workspace, not per installation - two service desks may
        /// both offer an <c>Incident</c> - so the key carries the workspace key in front of the
        /// class name: <c>sd-incident</c>. The workspace key is unique across the installation,
        /// which makes the pair unique; a class whose workspace is gone or carries no key falls
        /// back to the class name alone, so it can still be addressed.
        /// </remarks>
        /// <param name="cls">The portal-visible class.</param>
        /// <returns>The request-type key.</returns>
        internal static string RequestTypeKey(Class cls)
        {
            var workspaceKey = CoreHub.WorkspaceManager.GetWorkspace(cls.WorkspaceId)?.Key;
            var prefix = Slug(workspaceKey);

            return string.IsNullOrEmpty(prefix)
                ? Slug(cls.Name)
                : Slug(prefix + "-" + cls.Name);
        }

        /// <summary>
        /// Returns the active forms of the given class that are flagged as portal
        /// templates. Internal helper used by the request-type projection.
        /// </summary>
        /// <param name="classId">The class id.</param>
        /// <returns>The portal-template forms.</returns>
        private static List<Form> GetPortalTemplatesList(Guid classId)
        {
            return [.. CoreHub.FormManager
                .GetForms(new ClassIdParameter(classId))
                .Where(f => f.PortalTemplate && f.State == FormState.Active)
                .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)];
        }

        /// <summary>
        /// Resolves the object behind an issue key, verifies that its class is portal-visible
        /// and that the viewer may see it.
        /// </summary>
        /// <remarks>
        /// An issue the viewer may not see is answered exactly like one that does not exist,
        /// so a guessed key discloses nothing.
        /// </remarks>
        /// <param name="issueKey">The issue key (e.g. <c>SD-17</c>).</param>
        /// <param name="viewer">The viewer.</param>
        /// <param name="cls">When the method returns, the portal-visible class of the object.</param>
        /// <param name="access">When the method returns, the viewer's access to the issue.</param>
        /// <returns>The object entity, or <see langword="null"/>.</returns>
        private static ObjectEntity ResolveIssueObject(string issueKey, Viewer viewer, out Class cls, out IssueAccess access)
        {
            cls = null;
            access = IssueAccess.None;

            if (string.IsNullOrWhiteSpace(issueKey))
            {
                return null;
            }

            ObjectEntity entity;

            using (CoreHub.SecurityLevelManager?.BeginUnrestricted())
            {
                entity = CoreHub.ObjectManager.GetObjectByKey(issueKey);
            }

            return Admit(entity, viewer, out cls, out access);
        }

        /// <summary>
        /// Hands out an object that was read without the operator-side narrowing when it is an
        /// issue of the portal the viewer may see.
        /// </summary>
        /// <param name="entity">The object, or <see langword="null"/>.</param>
        /// <param name="viewer">The viewer.</param>
        /// <param name="cls">When the method returns, the portal-visible class of the object.</param>
        /// <param name="access">When the method returns, the viewer's access to the issue.</param>
        /// <returns>The object entity, or <see langword="null"/>.</returns>
        private static ObjectEntity Admit(ObjectEntity entity, Viewer viewer, out Class cls, out IssueAccess access)
        {
            cls = null;
            access = IssueAccess.None;

            if (entity is null)
            {
                return null;
            }

            cls = CoreHub.ClassManager.GetClass(entity.ClassId);
            if (cls is null || !cls.PortalVisible)
            {
                cls = null;
                return null;
            }

            access = viewer.AccessTo(entity, CoreHub.ShareManager.GetShares(entity.Id).ToList(), operatorReadable: null);

            if (access == IssueAccess.None)
            {
                cls = null;
                return null;
            }

            return entity;
        }

        /// <summary>
        /// Captures the per-class lookup data needed by the issue projection — the
        /// workflow and priority fields, the class statuses, and the status categories.
        /// </summary>
        /// <param name="cls">The class to capture.</param>
        /// <returns>The class projection context.</returns>
        private static ClassContext BuildClassContext(Class cls)
        {
            var fields = CoreHub.FieldManager
                .GetFields(new ClassIdParameter(cls.Id))
                .Where(f => !f.Deprecated && f.State == FieldState.Active)
                .ToList();

            var statuses = CoreHub.StatusManager
                .GetStatuses(new ClassIdParameter(cls.Id))
                .Where(s => s.State == StatusState.Active)
                .ToList();

            var categories = CoreHub.StatusManager
                .GetStatusCategories(new Query<StatusCategory>())
                .ToDictionary(c => c.Id, c => c);

            var workflowField = fields.FirstOrDefault(f => f.FieldType == FieldType.Workflow);
            var workflow = workflowField?.WorkflowId is { } workflowId ? CoreHub.WorkflowManager.GetWorkflowWithStructure(workflowId) : null;

            // an archived workflow moves nothing any more
            workflow = workflow?.State == WorkflowState.Active ? workflow : null;

            return new ClassContext
            {
                Class = cls,
                WorkflowField = workflowField,
                Workflow = workflow,
                Confirmable = Marked(workflow, PortalAcceptPostFunction.RuleKey).Select(x => x.SourceId).ToHashSet(),
                PriorityField = fields.FirstOrDefault(f => f.FieldType == FieldType.Priority),
                Statuses = statuses,
                Categories = categories,
                Templates = GetPortalTemplatesList(cls.Id)
            };
        }

        /// <summary>
        /// Builds the full issue projection for a single object, loading the
        /// participants and the comment timeline.
        /// </summary>
        /// <param name="entity">The underlying object.</param>
        /// <param name="cls">The portal-visible class of the object.</param>
        /// <param name="viewer">The viewer the timeline and the relations are narrowed for.</param>
        /// <returns>The issue projection.</returns>
        private static Issue BuildIssue(ObjectEntity entity, Class cls, Viewer viewer)
        {
            var context = BuildClassContext(cls);
            var requestType = BuildRequestType(cls);
            var shares = CoreHub.ShareManager.GetShares(entity.Id).ToList();
            var watchers = CoreHub.WatcherManager.GetWatchers(entity.Id).ToList();
            var comments = CoreHub.CommentManager.GetComments(entity.Id).ToList();
            var relations = BuildRelations(entity, viewer);

            return BuildIssue(entity, context, requestType, shares, watchers, comments, viewer, relations);
        }

        /// <summary>
        /// Projects the relations of an object onto the links a portal reader is shown.
        /// </summary>
        /// <remarks>
        /// The portal is a constrained view, so a relation is projected only when its far
        /// end is itself a portal issue the viewer could open by key: an object of a
        /// portal-visible class that the portal's own rule lets the viewer see. A link to an
        /// internal record - a problem, a change, a bug in the development workspace - or to an
        /// external address stays on the operator side: its key, title and state are the
        /// service team's working material, not the requester's. Obsolete relations are
        /// history and are left out as well. The caption is read from this issue's side, the
        /// inverse label where it is the target.
        /// </remarks>
        /// <param name="entity">The object whose relations are projected.</param>
        /// <param name="viewer">The viewer.</param>
        /// <returns>The projected relations, ordered by caption and key.</returns>
        private static List<IssueRelation> BuildRelations(ObjectEntity entity, Viewer viewer)
        {
            var contexts = new Dictionary<Guid, ClassContext>();
            var relations = new List<IssueRelation>();

            foreach (var relation in CoreHub.ObjectRelationManager.GetRelations(entity.Id))
            {
                if (relation.Status == WebExpress.WebApp.WebRelation.RelationStatus.Obsolete
                    || relation.TargetObjectId is null)
                {
                    continue;
                }

                var outgoing = relation.SourceObjectId == entity.Id;
                var otherId = outgoing ? relation.TargetObjectId.Value : relation.SourceObjectId;

                if (otherId == entity.Id)
                {
                    continue;
                }

                var other = ReadObject(otherId);
                if (other is null)
                {
                    continue;
                }

                if (!contexts.TryGetValue(other.ClassId, out var context))
                {
                    var cls = CoreHub.ClassManager.GetClass(other.ClassId);
                    context = cls is not null && cls.PortalVisible ? BuildClassContext(cls) : null;
                    contexts[other.ClassId] = context;
                }

                // the far end exists for the viewer only when the portal would open it for them
                if (context is null
                    || viewer.AccessTo(other, CoreHub.ShareManager.GetShares(other.Id).ToList(), operatorReadable: null) == IssueAccess.None)
                {
                    continue;
                }

                var type = CoreHub.ObjectRelationTypeManager.GetRelationType(relation.TypeKey);
                var label = type is null
                    ? relation.TypeKey
                    : outgoing || type.Symmetric || string.IsNullOrWhiteSpace(type.InverseLabel)
                        ? type.Label
                        : type.InverseLabel;

                relations.Add(new IssueRelation
                {
                    Id = relation.Id.ToString(),
                    TypeKey = relation.TypeKey,
                    Label = string.IsNullOrWhiteSpace(label) ? relation.TypeKey : label,
                    IsOutgoing = outgoing,
                    Key = other.Key,
                    Title = other.Summary,
                    PortalState = ResolvePortalState(other.Id, context)
                });
            }

            return [.. relations
                .OrderBy(r => r.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.Key, StringComparer.OrdinalIgnoreCase)];
        }

        /// <summary>
        /// Builds the issue projection from pre-loaded relations. Pass
        /// <see langword="null"/> for <paramref name="comments"/> to skip the timeline
        /// (used by list projections where only the head data is rendered).
        /// </summary>
        /// <param name="entity">The underlying object.</param>
        /// <param name="context">The class projection context.</param>
        /// <param name="requestType">The request-type projection of the object's class.</param>
        /// <param name="shares">The share relations of the object, or <see langword="null"/>.</param>
        /// <param name="watchers">The watch relations of the object, or <see langword="null"/>.</param>
        /// <param name="comments">The comments of the object, or <see langword="null"/> to omit.</param>
        /// <param name="viewer">The viewer the timeline is narrowed for.</param>
        /// <param name="relations">The projected relations, or <see langword="null"/> to omit.</param>
        /// <returns>The issue projection.</returns>
        private static Issue BuildIssue
        (
            ObjectEntity entity,
            ClassContext context,
            IRequestType requestType,
            IReadOnlyList<ObjectShare> shares,
            IReadOnlyList<ObjectWatcher> watchers,
            IReadOnlyList<Comment> comments,
            Viewer viewer,
            IReadOnlyList<IssueRelation> relations = null
        )
        {
            var requester = ToParticipant(ResolveIdentity(entity.CreatorId, entity.Creator));
            var sharedWith = (shares ?? [])
                .OrderBy(s => s.Created)
                .Select(s => ToParticipant(ResolveIdentity(s.IdentityId, s.Identity)))
                .Where(p => p is not null)
                .Concat(shares is null ? [] : SharedAudiences(entity.Id))
                .ToList();
            var watching = (watchers ?? [])
                .OrderBy(w => w.Created)
                .Select(w => ToParticipant(ResolveIdentity(w.IdentityId, w.Identity)))
                .Where(p => p is not null)
                .ToList();

            // the portal timeline is narrowed by the same audience rule as the operator
            // thread: the service team's notes reach the service team, never the customer
            var audience = comments is null ? default : CommentAudienceOf(entity, viewer);
            var timeline = comments is null
                ? []
                : comments
                    .Where(c => c.State != CommentState.Deleted)
                    .Where(c => CommentAudience.Reaches(c, audience.SeesInternal))
                    .OrderBy(c => c.Created)
                    .Select(c => ToIssueComment(c, requester))
                    .ToList();

            var assignee = ResolveIdentity(entity.AssigneeId, entity.Assignee);

            return new Issue
            {
                Key = entity.Key,
                Title = entity.Summary,
                Description = entity.Description,
                RequestType = requestType,
                RequestTypeName = context.Class.Name,
                Priority = ResolvePriorityCode(entity.Id, context),
                PortalState = ResolvePortalState(entity.Id, context),
                Requester = requester,
                AssigneeLabel = assignee?.Name ?? entity.Workspace?.Name ?? string.Empty,
                RequiresApproval = false,
                Restricted = entity.PortalRestricted,
                Created = entity.Created,
                Updated = entity.Updated,
                SharedWith = sharedWith,
                Watchers = watching,
                Comments = timeline,
                Relations = relations ?? []
            };
        }

        /// <summary>
        /// Answers what the viewer may do with the notes of an issue.
        /// </summary>
        /// <param name="entity">The issue's object.</param>
        /// <param name="viewer">The viewer.</param>
        /// <returns>Whether internal notes reach the viewer, and whether the viewer may write one.</returns>
        private static (bool SeesInternal, bool MayWriteInternal) CommentAudienceOf(ObjectEntity entity, Viewer viewer)
        {
            if (viewer.IsSystem)
            {
                return (true, true);
            }

            return (CommentAudience.SeesInternal(entity, viewer.Id), CommentAudience.MayWriteInternal(entity));
        }

        /// <summary>
        /// Resolves the collapsed portal state of an object from its workflow-field
        /// value. Objects without a stamped status read as <see cref="PortalIssueState.Open"/>;
        /// an unresolvable status value collapses to <see cref="PortalIssueState.InProgress"/>.
        /// </summary>
        /// <param name="objectId">The object id.</param>
        /// <param name="context">The class projection context.</param>
        /// <returns>The collapsed portal state.</returns>
        private static PortalIssueState ResolvePortalState(Guid objectId, ClassContext context)
        {
            if (context.WorkflowField is null)
            {
                return PortalIssueState.Open;
            }

            var data = CoreHub.ValueManager.GetValue(objectId, context.WorkflowField.Id)?.Data;
            if (string.IsNullOrWhiteSpace(data))
            {
                return PortalIssueState.Open;
            }

            var status = ResolveStatus(context, data);

            return status is null ? PortalIssueState.InProgress : MapCategory(context, status);
        }

        /// <summary>
        /// Resolves a persisted workflow-field payload to a class status — first by
        /// normalized name, then by status id. Mirrors the operator-side resolution in
        /// <c>ObjectMetadataStatusFragment</c>.
        /// </summary>
        /// <param name="context">The class projection context.</param>
        /// <param name="data">The persisted value payload.</param>
        /// <returns>The matching status, or <see langword="null"/>.</returns>
        private static Status ResolveStatus(ClassContext context, string data)
        {
            if (string.IsNullOrWhiteSpace(data))
            {
                return null;
            }

            var normalized = Normalize(data);

            return context.Statuses.FirstOrDefault(s => Normalize(s.Name) == normalized)
                ?? context.Statuses.FirstOrDefault(s => string.Equals(s.Id.ToString(), data, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Maps a status to the collapsed portal state. One the requester confirms from, by a
        /// transition of the workflow, reads as <see cref="PortalIssueState.Resolved"/>; every
        /// other goes by its category, unknown ones as <see cref="PortalIssueState.InProgress"/>.
        /// </summary>
        /// <remarks>
        /// The name of a status decides nothing: it is written in the language of the workspace
        /// and by whoever maintains the workflow.
        /// </remarks>
        /// <param name="context">The class projection context.</param>
        /// <param name="status">The status to map.</param>
        /// <returns>The collapsed portal state.</returns>
        private static PortalIssueState MapCategory(ClassContext context, Status status)
        {
            if (context.Confirmable.Contains(status.Id))
            {
                return PortalIssueState.Resolved;
            }

            return MapCategoryName(context, status) switch
            {
                "todo" => PortalIssueState.Open,
                "inprogress" => PortalIssueState.InProgress,
                "waiting" => PortalIssueState.WaitingOnRequester,
                "done" => PortalIssueState.Closed,
                _ => PortalIssueState.InProgress
            };
        }

        /// <summary>
        /// Returns the normalized category name of a status, or an empty string when
        /// the category cannot be resolved.
        /// </summary>
        /// <param name="context">The class projection context.</param>
        /// <param name="status">The status whose category is resolved.</param>
        /// <returns>The normalized category name.</returns>
        private static string MapCategoryName(ClassContext context, Status status)
        {
            return context.Categories.TryGetValue(status.CategoryId, out var category)
                ? Normalize(category.Name)
                : string.Empty;
        }

        /// <summary>
        /// Resolves the priority code shown in the portal — the leading <c>P</c>-token
        /// of the stamped priority name (e.g. <c>P2</c> from <c>"P2 - High"</c>) or the
        /// full name when the class uses non-coded priorities.
        /// </summary>
        /// <param name="objectId">The object id.</param>
        /// <param name="context">The class projection context.</param>
        /// <returns>The priority display code, or an empty string when none is stamped.</returns>
        private static string ResolvePriorityCode(Guid objectId, ClassContext context)
        {
            if (context.PriorityField is null)
            {
                return string.Empty;
            }

            var data = CoreHub.ValueManager.GetValue(objectId, context.PriorityField.Id)?.Data;
            if (string.IsNullOrWhiteSpace(data))
            {
                return string.Empty;
            }

            return ShortPriority(data);
        }

        /// <summary>
        /// Shortens a priority name to its portal display code: a leading
        /// <c>P&lt;digit&gt;</c> token wins, otherwise the name is shown verbatim.
        /// </summary>
        /// <param name="name">The stamped priority name.</param>
        /// <returns>The display code.</returns>
        private static string ShortPriority(string name)
        {
            var trimmed = name.Trim();

            if (trimmed.Length >= 2
                && (trimmed[0] == 'P' || trimmed[0] == 'p')
                && char.IsDigit(trimmed[1])
                && (trimmed.Length == 2 || !char.IsLetterOrDigit(trimmed[2])))
            {
                return trimmed[..2].ToUpperInvariant();
            }

            return trimmed;
        }

        /// <summary>
        /// Resolves the requested priority code against the priorities defined for the
        /// class: an exact or prefix name match wins, then the positional index of
        /// <c>P&lt;n&gt;</c> codes, then the first (highest-ranked) priority.
        /// </summary>
        /// <param name="classId">The class id.</param>
        /// <param name="priority">The requested code (e.g. <c>P3</c>), or <see langword="null"/>.</param>
        /// <returns>The resolved priority, or <see langword="null"/> when the class has none.</returns>
        private static Priority ResolvePriority(Guid classId, string priority)
        {
            var priorities = CoreHub.PriorityManager
                .GetPriorities(new ClassIdParameter(classId))
                .Where(p => p.State == PriorityState.Active)
                .OrderBy(p => p.Order)
                .ToList();

            if (priorities.Count == 0)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(priority))
            {
                var normalized = Normalize(priority);

                var byName = priorities.FirstOrDefault(p => Normalize(p.Name) == normalized)
                    ?? priorities.FirstOrDefault(p => Normalize(p.Name).StartsWith(normalized, StringComparison.Ordinal));
                if (byName is not null)
                {
                    return byName;
                }

                if (priority.Length >= 2
                    && (priority[0] == 'P' || priority[0] == 'p')
                    && char.IsDigit(priority[1]))
                {
                    var index = priority[1] - '1';
                    if (index >= 0 && index < priorities.Count)
                    {
                        return priorities[index];
                    }
                }
            }

            // default to the mid-range priority so unprioritized submissions do not
            // page anyone (P3-equivalent for a four-step scale)
            return priorities[Math.Min(priorities.Count - 1, priorities.Count / 2)];
        }

        /// <summary>
        /// Inserts or updates the value row of (object, field).
        /// </summary>
        /// <param name="objectId">The object id.</param>
        /// <param name="fieldId">The field id.</param>
        /// <param name="data">The payload to persist.</param>
        private static void SetFieldValue(Guid objectId, Guid fieldId, string data)
        {
            var existing = CoreHub.ValueManager.GetValue(objectId, fieldId);
            var now = DateTime.UtcNow;

            if (existing is null)
            {
                CoreHub.ValueManager.Add(new Value
                {
                    ObjectId = objectId,
                    FieldId = fieldId,
                    Data = data,
                    Created = now,
                    Updated = now
                });

                return;
            }

            existing.Data = data;
            existing.Updated = now;
            CoreHub.ValueManager.Update(existing);
        }

        /// <summary>
        /// Persists a machine-narration comment (status changes, resolution events)
        /// authored by the acting identity so the event is visible in the timeline.
        /// </summary>
        /// <param name="objectId">The object id.</param>
        /// <param name="text">The narration text.</param>
        /// <param name="timestamp">The timestamp of the event.</param>
        /// <param name="viewer">The acting viewer, whose name the narration carries.</param>
        private static void AddSystemComment(Guid objectId, string text, DateTime timestamp, Viewer viewer)
        {
            // a narration is still somebody's act; without anybody to name it is not written,
            // rather than signed with an account that did not act
            if (viewer.Id == Guid.Empty)
            {
                return;
            }

            CoreHub.CommentManager.Add(new Comment
            {
                ObjectId = objectId,
                AuthorId = viewer.Id,
                Content = text,
                State = CommentState.Active,

                // machine narration describes the lifecycle everyone with access already
                // sees, so it is never an internal note
                Visibility = CommentVisibility.Public,
                Created = timestamp,
                Updated = timestamp
            });
        }

        /// <summary>
        /// Bumps the object's update stamp and updater after a portal-side mutation.
        /// </summary>
        /// <param name="entity">The object to touch.</param>
        /// <param name="timestamp">The mutation timestamp.</param>
        /// <param name="viewer">The acting viewer.</param>
        private static void Touch(ObjectEntity entity, DateTime timestamp, Viewer viewer)
        {
            entity.Updated = timestamp;

            // never write the empty guid into an identity reference: the system acting leaves
            // the last updater in place
            if (viewer.Id != Guid.Empty)
            {
                entity.UpdaterId = viewer.Id;
            }

            using var unrestricted = CoreHub.SecurityLevelManager?.BeginUnrestricted();

            CoreHub.ObjectManager.Update(entity);
        }

        /// <summary>
        /// Resolves an identity from a pre-loaded navigation property or, failing that,
        /// from the identity manager.
        /// </summary>
        /// <param name="identityId">The identity id, or <see langword="null"/>.</param>
        /// <param name="loaded">The pre-loaded identity, or <see langword="null"/>.</param>
        /// <returns>The identity, or <see langword="null"/>.</returns>
        private static Identity ResolveIdentity(Guid? identityId, Identity loaded)
        {
            if (loaded is not null)
            {
                return loaded;
            }

            return identityId.HasValue ? CoreHub.IdentityManager.GetIdentity(identityId.Value) : null;
        }

        /// <summary>
        /// Projects an identity to the lightweight participant the portal renders.
        /// </summary>
        /// <param name="identity">The identity to project, or <see langword="null"/>.</param>
        /// <returns>The participant, or <see langword="null"/>.</returns>
        private static IssueParticipant ToParticipant(Identity identity)
        {
            if (identity is null)
            {
                return null;
            }

            return new IssueParticipant
            {
                Id = identity.Id.ToString(),
                Name = identity.Name,
                Email = identity.Email
            };
        }

        /// <summary>
        /// Projects a core comment to the portal timeline entry.
        /// </summary>
        /// <param name="comment">The comment to project.</param>
        /// <param name="requester">The issue requester, used to derive the role label.</param>
        /// <returns>The timeline entry.</returns>
        private static IssueComment ToIssueComment(Comment comment, IssueParticipant requester)
        {
            var author = ToParticipant(ResolveIdentity(comment.AuthorId, comment.Author));
            var isRequester = author is not null
                && requester is not null
                && string.Equals(author.Id, requester.Id, StringComparison.OrdinalIgnoreCase);

            return new IssueComment
            {
                Id = comment.Id.ToString(),
                Author = author,
                IsSystem = false,
                Role = isRequester ? "Requester" : "Service Team",
                Visibility = comment.Visibility.Token(),
                Timestamp = comment.Created,
                Text = ProseText.ToPlainText(comment.Content)
            };
        }

        /// <summary>
        /// Builds the key of a new issue in a workspace that carries no key of its own, so the
        /// operator-side numbering has no prefix to count under.
        /// </summary>
        /// <param name="workspace">The workspace the issue is created in.</param>
        /// <returns>The allocated key.</returns>
        private static string NextFallbackKey(Workspace workspace)
        {
            var existing = ReadObjects(new Query<ObjectEntity>().WhereEquals(x => x.WorkspaceId, workspace?.Id ?? Guid.Empty))
                .Select(o => o.Key)
                .Where(k => !string.IsNullOrWhiteSpace(k) && k.StartsWith("ISSUE-", StringComparison.OrdinalIgnoreCase))
                .Select(k => int.TryParse(k["ISSUE-".Length..], out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();

            return $"ISSUE-{existing + 1}";
        }

        /// <summary>
        /// Reduces a string to its lower-cased alphanumeric characters so loosely
        /// formatted slugs, names, and codes compare reliably.
        /// </summary>
        /// <param name="value">The value to normalize.</param>
        /// <returns>The normalized string.</returns>
        private static string Normalize(string value)
        {
            return new string((value ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        }

        /// <summary>
        /// Builds the URL-safe key of a display name: lower-cased, with every
        /// non-alphanumeric run collapsed to a single dash.
        /// </summary>
        /// <param name="value">The display name.</param>
        /// <returns>The slug.</returns>
        private static string Slug(string value)
        {
            var chars = new List<char>();
            var dash = false;

            foreach (var c in (value ?? string.Empty).Trim().ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c))
                {
                    chars.Add(c);
                    dash = false;
                }
                else if (!dash && chars.Count > 0)
                {
                    chars.Add('-');
                    dash = true;
                }
            }

            while (chars.Count > 0 && chars[^1] == '-')
            {
                chars.RemoveAt(chars.Count - 1);
            }

            return new string([.. chars]);
        }

        /// <summary>
        /// What a viewer may do with an issue, by the role they have in it.
        /// </summary>
        private enum IssueAccess
        {
            /// <summary>The viewer does not see the issue.</summary>
            None,

            /// <summary>A member of the requester's organization; reads and comments.</summary>
            Organization,

            /// <summary>An identity the issue was shared with; reads, comments and shares.</summary>
            Participant,

            /// <summary>The requester; everything the portal offers.</summary>
            Requester,

            /// <summary>An operator-side account the operator side lets read the object.</summary>
            ServiceTeam,

            /// <summary>Nobody acting - start-up and background work - which sees everything.</summary>
            System
        }

        /// <summary>
        /// The caller a portal use case answers for, with what the access rule needs to know
        /// about them resolved once.
        /// </summary>
        private sealed class Viewer
        {
            /// <summary>
            /// The tenant of every requester asked about so far.
            /// </summary>
            private readonly Dictionary<Guid, Guid?> _tenants = [];

            /// <summary>
            /// The workspaces serving the viewer's tenant, resolved on first use.
            /// </summary>
            private HashSet<Guid> _served;

            /// <summary>
            /// Gets the viewer standing for the system: nobody acting.
            /// </summary>
            public static Viewer System { get; } = new() { IsSystem = true };

            /// <summary>
            /// Gets the identity of the viewer, <see cref="Guid.Empty"/> for an anonymous one.
            /// </summary>
            public Guid Id { get; private init; }

            /// <summary>
            /// Gets the tenant of the viewer, or <see langword="null"/> for an operator-side
            /// account.
            /// </summary>
            public Guid? TenantId { get; private init; }

            /// <summary>
            /// Gets a value indicating whether nobody acts and the system sees everything.
            /// </summary>
            public bool IsSystem { get; private init; }

            /// <summary>
            /// Gets a value indicating whether the viewer is a signed-in operator-side account.
            /// </summary>
            public bool IsOperator => !IsSystem && Id != Guid.Empty && TenantId is null;

            /// <summary>
            /// Resolves the viewer of a use case.
            /// </summary>
            /// <param name="callerId">The identity the caller named, or <see langword="null"/>
            /// for the identity acting on this call chain.</param>
            /// <returns>The viewer.</returns>
            public static Viewer Resolve(Guid? callerId)
            {
                if (callerId is null && CoreHub.SessionManager?.HasCaller != true)
                {
                    return System;
                }

                var id = callerId ?? Caller;
                var identity = id == Guid.Empty ? null : CoreHub.IdentityManager.GetIdentity(id);

                // an account that is locked or unknown is nobody: the session resolves such a
                // caller to the empty guid already, a caller-supplied id has to be checked here
                if (identity is null || identity.State != IdentityState.Active)
                {
                    return new Viewer();
                }

                return new Viewer { Id = id, TenantId = identity.TenantId };
            }

            /// <summary>
            /// Determines whether the viewer is offered the request types of a class: the
            /// class's workspace serves the viewer's tenant, or the viewer is an operator-side
            /// account. An anonymous viewer is offered nothing.
            /// </summary>
            /// <param name="cls">The portal-visible class.</param>
            /// <returns><see langword="true"/> when the class is offered.</returns>
            public bool Offers(Class cls)
            {
                if (IsSystem || IsOperator)
                {
                    return true;
                }

                return Id != Guid.Empty && Served().Contains(cls.WorkspaceId);
            }

            /// <summary>
            /// Answers the viewer's access to an issue.
            /// </summary>
            /// <param name="entity">The issue's object, read without the operator-side narrowing.</param>
            /// <param name="shares">The shares of the object, or <see langword="null"/>.</param>
            /// <param name="operatorReadable">The ids an operator-side viewer may read in the
            /// object's class, computed once for a list; <see langword="null"/> to ask the object
            /// manager for this one object.</param>
            /// <returns>The access.</returns>
            public IssueAccess AccessTo(ObjectEntity entity, IReadOnlyCollection<ObjectShare> shares, IReadOnlySet<Guid> operatorReadable)
            {
                if (IsSystem)
                {
                    return IssueAccess.System;
                }

                if (Id == Guid.Empty || entity is null)
                {
                    return IssueAccess.None;
                }

                if (entity.CreatorId == Id)
                {
                    return IssueAccess.Requester;
                }

                if (shares?.Any(s => s.IdentityId == Id) == true || IsReachedByAudience(entity))
                {
                    return IssueAccess.Participant;
                }

                if (TenantId is Guid tenantId)
                {
                    var organization = !entity.PortalRestricted
                        && Served().Contains(entity.WorkspaceId)
                        && TenantOf(entity.CreatorId) == tenantId
                        && CoreHub.SecurityLevelManager?.IsCleared(Id, entity.SecurityLevelId) != false;

                    return organization ? IssueAccess.Organization : IssueAccess.None;
                }

                // an operator-side account sees what the operator side lets it read - its
                // workspace grants and its clearance
                var readable = operatorReadable is not null
                    ? operatorReadable.Contains(entity.Id)
                    : CoreHub.ObjectManager.GetObject(entity.Id) is not null;

                return readable ? IssueAccess.ServiceTeam : IssueAccess.None;
            }

            /// <summary>
            /// Returns the ids of the objects of a class the operator side lets the viewer read.
            /// </summary>
            /// <param name="classId">The class.</param>
            /// <returns>The readable ids.</returns>
            /// <summary>
            /// Tells whether an issue was shared with a group or an organization of the
            /// caller. An organization reaches all who belong to it; a group reaches those of
            /// its members who also belong to the circle of the requester - the same tenant
            /// or a common organization - so that a group spanning customers opens nothing
            /// across them.
            /// </summary>
            /// <param name="entity">The issue.</param>
            /// <returns>True when a share reaches the caller and clearance allows it.</returns>
            private bool IsReachedByAudience(ObjectEntity entity)
            {
                _audience ??= CoreHub.ShareManager.GetAudienceShares().ToLookup(x => x.ObjectId);

                if (!_audience.Contains(entity.Id))
                {
                    return false;
                }

                _groups ??= [.. CoreHub.OrganizationManager.GroupsOf(Id)];
                _organizations ??= [.. CoreHub.OrganizationManager.GetOrganizationsOf(Id)];

                var reached = _audience[entity.Id].Any(share =>
                    (share.OrganizationId is Guid organizationId && _organizations.Any(o => o.Id == organizationId))
                    || (share.GroupId is Guid groupId && _groups.Contains(groupId)
                        && (TenantOf(entity.CreatorId) == TenantId
                            || _organizations.Any(o => entity.CreatorId is Guid creator && CoreHub.OrganizationManager.MembersOf(o).Contains(creator)))));

                return reached && CoreHub.SecurityLevelManager?.IsCleared(Id, entity.SecurityLevelId) != false;
            }

            /// <summary>
            /// The shares with groups and organizations by object, read once.
            /// </summary>
            private ILookup<Guid, ObjectAudienceShare> _audience;

            /// <summary>
            /// The groups of the caller, read once.
            /// </summary>
            private HashSet<Guid> _groups;

            /// <summary>
            /// The organizations of the caller, read once.
            /// </summary>
            private List<Organization> _organizations;

            public IReadOnlySet<Guid> ReadableIds(Guid classId)
            {
                return CoreHub.ObjectManager
                    .GetObjects(new Query<ObjectEntity>().WhereEquals(x => x.ClassId, classId))
                    .Select(x => x.Id)
                    .ToHashSet();
            }

            /// <summary>
            /// Returns the tenant of a requester.
            /// </summary>
            /// <param name="identityId">The requester, or <see langword="null"/>.</param>
            /// <returns>The tenant, or <see langword="null"/>.</returns>
            public Guid? TenantOf(Guid? identityId)
            {
                if (identityId is not Guid id)
                {
                    return null;
                }

                if (!_tenants.TryGetValue(id, out var tenant))
                {
                    tenant = CoreHub.IdentityManager.GetIdentity(id)?.TenantId;
                    _tenants[id] = tenant;
                }

                return tenant;
            }

            /// <summary>
            /// Returns the workspaces serving the viewer's tenant.
            /// </summary>
            /// <returns>The workspace ids; empty for a viewer without a tenant.</returns>
            private HashSet<Guid> Served()
            {
                if (_served is not null)
                {
                    return _served;
                }

                _served = TenantId is Guid tenantId
                    ? [.. ReadWorkspaces()
                        .Where(w => w.Tenants != null && w.Tenants.Any(t => t.Id == tenantId))
                        .Select(w => w.Id)]
                    : [];

                return _served;
            }
        }

        /// <summary>
        /// Per-class lookup data shared by the projection helpers so each issue row
        /// does not re-query fields, statuses, and categories.
        /// </summary>
        private sealed class ClassContext
        {
            /// <summary>Gets or sets the projected class.</summary>
            public Class Class { get; init; }

            /// <summary>Gets or sets the workflow-typed field of the class, or <see langword="null"/>.</summary>
            public Field WorkflowField { get; init; }

            /// <summary>Gets or sets the active workflow of the field with its structure, or <see langword="null"/>.</summary>
            public Workflow Workflow { get; init; }

            /// <summary>Gets or sets the statuses from which the requester confirms the result.</summary>
            public IReadOnlySet<Guid> Confirmable { get; init; }

            /// <summary>Gets or sets the priority-typed field of the class, or <see langword="null"/>.</summary>
            public Field PriorityField { get; init; }

            /// <summary>Gets or sets the active statuses of the class.</summary>
            public IReadOnlyList<Status> Statuses { get; init; }

            /// <summary>Gets or sets the status categories indexed by id.</summary>
            public IReadOnlyDictionary<Guid, StatusCategory> Categories { get; init; }

            /// <summary>Gets or sets the portal-template forms of the class.</summary>
            public IReadOnlyList<Form> Templates { get; init; }
        }
    }
}
