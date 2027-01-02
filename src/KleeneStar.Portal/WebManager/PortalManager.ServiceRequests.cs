using KleeneStar.Core.WebPortal;
using WebExpress.WebCore.WebRestApi;
using WebExpress.WebUI.WebIcon;
using WebExpress.WebApp.WebRestApi;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebManager;
using KleeneStar.Core.WebParameter;
using KleeneStar.Core.WebPermissions;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebDomain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using WebExpress.WebIndex.Queries;

namespace KleeneStar.Portal.WebManager
{
    using TemplateEntity = KleeneStar.Model.Entities.Template;
    using TemplateProjection = KleeneStar.Portal.WebDomain.Template;

    /// <summary>
    /// The service requests of the portal: templates marked as
    /// <see cref="TemplateEntity.ServiceRequest"/>, offered under the request type of their
    /// classes and maintained by those who administer the class.
    /// </summary>
    public sealed partial class PortalManager
    {
        /// <summary>
        /// Returns the active service requests serving a class.
        /// </summary>
        /// <param name="classId">The class.</param>
        /// <returns>The templates, ordered by name.</returns>
        private static List<TemplateEntity> GetServiceRequestTemplates(Guid classId)
        {
            if (CoreHub.TemplateManager is null)
            {
                return [];
            }

            var further = CoreHub.TemplateManager.GetFurtherTemplateIds(classId).ToHashSet();

            // what a portal the caller does not see offers does not exist for them
            var viewer = Viewer.Resolve(null);
            var portals = viewer.IsSystem
                ? null
                : CoreHub.ServicePortalManager?.GetVisibleServicePortals(viewer.Id).Select(x => x.Id).ToHashSet() ?? [];

            return [.. CoreHub.TemplateManager
                .GetTemplates(new Query<TemplateEntity>().Where(x => x.ServiceRequest))
                .Where(x => x.State == TemplateState.Active && (x.ClassId == classId || further.Contains(x.Id)))
                .Where(x => x.PortalIds.Count == 0 || portals is null || x.PortalIds.Any(portals.Contains))
                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)];
        }

private static TemplateEntity FindServiceRequest(Guid classId, string templateKey)
        {
            return string.IsNullOrWhiteSpace(templateKey)
                ? null
                : GetServiceRequestTemplates(classId)
                    .FirstOrDefault(x => string.Equals(Slug(x.Name), Slug(templateKey), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Projects a service request onto the template a request type offers.
        /// </summary>
        /// <param name="template">The template.</param>
        /// <returns>The projection.</returns>
        private static ITemplate ToTemplate(TemplateEntity template)
        {
            var presets = CoreHub.TemplateManager.GetStoredPresets(template.Id);

            return new TemplateProjection
            {
                Key = Slug(template.Name),
                Title = template.Name,
                Description = ProseText.ToPlainText(template.Description),
                IsServiceRequest = true,
                Icon = template.Icon,
                PortalIds = [.. template.PortalIds],
                Summary = presets.GetValueOrDefault("Summary"),
                Details = presets.GetValueOrDefault("Description"),
                Priority = presets.GetValueOrDefault("Priority")
            };
        }

        /// <summary>
        /// Returns the security level a new issue gets: the one the service request chose for
        /// the class, else the default of the class.
        /// </summary>
        /// <param name="classId">The class.</param>
        /// <param name="presets">The presets of the service request.</param>
        /// <returns>The level, or <see langword="null"/>.</returns>
        private static Guid? ResolveSecurityLevel(Guid classId, IReadOnlyDictionary<string, string> presets)
        {
            return TemplateSecurityLevels.TryResolve(presets, classId, out var level)
                ? level
                : CoreHub.SecurityLevelManager?.GetDefaultSecurityLevel(classId)?.Id;
        }

        /// <summary>
        /// Writes the preset values of a service request onto a new issue. The title, the
        /// details, the priority and the workflow state are handled by their own paths;
        /// values a field cannot take from a preset are left out, and so is one of a unique field
        /// that another object has.
        /// </summary>
        /// <param name="objectId">The new object.</param>
        /// <param name="context">The class of the object.</param>
        /// <param name="presets">The presets.</param>
        private static void ApplyPresets(Guid objectId, ClassContext context, IReadOnlyDictionary<string, string> presets)
        {
            if (presets.Count == 0)
            {
                return;
            }

            var fields = CoreHub.FieldManager
                .GetFields(new ClassIdParameter(context.Class.Id))
                .Where(f => !f.Deprecated && f.State == FieldState.Active)
                .Where(f => f.FieldType is not (FieldType.Workflow or FieldType.Priority or FieldType.Attachment or FieldType.Avatar or FieldType.Password));

            foreach (var field in fields)
            {
                if (presets.TryGetValue(field.Name, out var value) && !string.IsNullOrWhiteSpace(value) && !ObjectWriteRules.IsTaken(field, value, objectId))
                {
                    SetFieldValue(objectId, field.Id, value);
                }
            }
        }
    }
}
