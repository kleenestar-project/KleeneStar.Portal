using KleeneStar.Core;
using KleeneStar.Core.WebManager;
using KleeneStar.Model;
using KleeneStar.Model.Settings;
using KleeneStar.Portal.WebManager;
using System.Reflection;
using WebExpress.WebCore;
using WebExpress.WebCore.WebComponent;

namespace KleeneStar.Portal.Test
{
    /// <summary>
    /// Test fixture that wires <see cref="CoreHub"/> and <see cref="ModelHub"/> to an
    /// isolated in-memory database, pre-populates the private manager backing fields so
    /// that <see cref="CoreHub.ClassManager"/> and siblings resolve without a real
    /// <see cref="IComponentHub"/>, and constructs a <see cref="PortalManager"/>
    /// instance for direct use in tests.
    /// </summary>
    internal static class PortalHubFixture
    {
        private static readonly (string FieldName, Type ManagerType)[] _managers =
        [
            ("_workspaceManager", typeof(WorkspaceManager)),
            ("_workspaceTemplateManager", typeof(WorkspaceTemplateManager)),
            ("_classManager",     typeof(ClassManager)),
            ("_fieldManager",     typeof(FieldManager)),
            ("_securityLevelManager", typeof(SecurityLevelManager)),
            ("_formManager",      typeof(FormManager)),
            ("_priorityManager",  typeof(PriorityManager)),
            ("_workflowManager",  typeof(WorkflowManager)),
            ("_statusManager",    typeof(StatusManager)),
            ("_objectManager",    typeof(ObjectManager)),
            ("_insightManager", typeof(InsightManager)),
            ("_kanbanBoardManager", typeof(KanbanBoardManager)),
            ("_kindDashboardManager", typeof(KindDashboardManager)),
            ("_tenantManager",    typeof(TenantManager)),
            ("_navigatorLinkManager", typeof(NavigatorLinkManager)),
            ("_maintenanceManager", typeof(MaintenanceManager)),
            ("_brandingManager", typeof(BrandingManager)),
            ("_workspaceTransferManager", typeof(WorkspaceTransferManager)),
            ("_objectKindManager", typeof(ObjectKindManager)),
            ("_objectRendererManager", typeof(ObjectRendererManager)),
            ("_authenticationSourceManager", typeof(AuthenticationSourceManager)),
            ("_insightViewTypeManager", typeof(InsightViewTypeManager)),
            ("_dashboardWidgetManager", typeof(DashboardWidgetManager)),
            ("_objectExportManager", typeof(ObjectExportManager)),
            ("_importSourceManager", typeof(ImportSourceManager)),
            ("_importManager", typeof(ImportManager)),
            ("_notificationMailManager", typeof(NotificationMailManager)),
            ("_requestDetailManager", typeof(RequestDetailManager)),
            ("_hierarchyRuleManager", typeof(HierarchyRuleManager)),
            ("_databaseSeedManager", typeof(DatabaseSeedManager)),
            ("_customQuickfilterManager", typeof(CustomQuickfilterManager)),
            ("_hierarchyPathManager", typeof(HierarchyPathManager)),
            ("_servicePortalManager", typeof(ServicePortalManager)),
            ("_organizationManager", typeof(OrganizationManager)),
            ("_permissionManager", typeof(PermissionManager)),
            ("_identityManager",  typeof(IdentityManager)),
            ("_groupManager",     typeof(GroupManager)),
            ("_slaManager",       typeof(SlaManager)),
            ("_calendarManager",  typeof(CalendarManager)),
            ("_commentManager",   typeof(CommentManager)),
            ("_attachmentManager",typeof(AttachmentManager)),
            ("_watcherManager",   typeof(WatcherManager)),
            ("_shareManager",     typeof(ShareManager)),
            ("_objectTagManager", typeof(ObjectTagManager)),
            ("_objectDraftManager", typeof(ObjectDraftManager)),
            ("_appearanceManager", typeof(AppearanceManager)),
            ("_valueManager",     typeof(ValueManager)),
            ("_commitManager",    typeof(CommitManager)),
            ("_templateManager",  typeof(TemplateManager)),
            ("_templateHierarchyManager", typeof(TemplateHierarchyManager)),
            ("_objectViewManager",typeof(ObjectViewManager)),
            ("_objectRelationManager",typeof(ObjectRelationManager)),
            ("_objectImpactManager",  typeof(ObjectImpactManager)),
            ("_objectOperationManager", typeof(ObjectOperationManager)),
            ("_objectProgressManager",typeof(ObjectProgressManager)),
            ("_blueprintManager",   typeof(BlueprintManager)),
            ("_approvalManager",    typeof(ApprovalManager)),
            ("_approverSourceManager", typeof(ApproverSourceManager)),
            ("_pluginSettingManager", typeof(PluginSettingManager)),
            ("_flowFunctionManager", typeof(FlowFunctionManager)),
            ("_workflowGuardManager", typeof(WorkflowGuardManager)),
            ("_workflowValidatorManager",typeof(WorkflowValidatorManager)),
            ("_workflowPostFunctionManager",typeof(WorkflowPostFunctionManager)),
            ("_objectRelationTypeManager",typeof(ObjectRelationTypeManager)),
            ("_sessionManager",   typeof(SessionManager)),
            ("_wqlHistoryManager", typeof(WqlHistoryManager)),
            ("_notificationCenterManager", typeof(NotificationCenterManager)),
            ("_identitySessionManager", typeof(IdentitySessionManager)),
            ("_accessTokenManager", typeof(AccessTokenManager)),
            ("_credentialManager", typeof(CredentialManager)),
            ("_secondFactorManager", typeof(SecondFactorManager)),
            ("_savedSearchManager",typeof(SavedSearchManager)),
            ("_sprintManager",    typeof(SprintManager)),
            ("_auditManager",     typeof(AuditManager)),
        ];

        /// <summary>
        /// Points <see cref="ModelHub"/> at an isolated in-memory database, seeds
        /// <see cref="CoreHub"/>'s private manager backing fields, and constructs the
        /// <see cref="PortalManager"/> under test.
        /// </summary>
        /// <param name="connectionString">
        /// A unique per-test connection string so parallel-phase state does not leak
        /// between cases in the same <c>[Collection("NonParallelTests")]</c> collection.
        /// </param>
        /// <returns>The portal manager under test.</returns>
        public static PortalManager Initialize(string connectionString)
        {
            ModelHub.DatabaseSettings = new DatabaseSettings
            {
                Assembly = "KleeneStar.Portal.Test",
                ConnectionString = connectionString
            };

            foreach (var (fieldName, managerType) in _managers)
            {
                var instance = Construct(managerType);

                var field = typeof(CoreHub).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static)
                    ?? throw new InvalidOperationException($"Backing field {fieldName} not found on CoreHub.");

                field.SetValue(null, instance);
            }

            return (PortalManager)Construct(typeof(PortalManager));
        }

        /// <summary>
        /// Creates a DbContext against the same in-memory database that
        /// <see cref="ModelHub"/> is routed to, for use in the <c>arrange</c> phase
        /// when seeding entities.
        /// </summary>
        /// <param name="connectionString">The in-memory database name.</param>
        /// <returns>A configured KleeneStarDbContext instance.</returns>
        public static KleeneStarDbContext CreateDbContext(string connectionString)
        {
            return InMemoryDbContextFactory.Create(connectionString);
        }

        /// <summary>
        /// Invokes the private WebExpress-style constructor
        /// <c>(IComponentHub, IHttpServerContext)</c> of the supplied manager type.
        /// </summary>
        /// <param name="managerType">The manager type to construct.</param>
        /// <returns>The constructed instance.</returns>
        private static object Construct(Type managerType)
        {
            var ctor = managerType.GetConstructor
            (
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                [typeof(IComponentHub), typeof(IHttpServerContext)],
                null
            ) ?? throw new InvalidOperationException($"Private ctor not found on {managerType.FullName}.");

            return ctor.Invoke([null, null]);
        }
    }
}
