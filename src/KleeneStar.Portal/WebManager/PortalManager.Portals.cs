using KleeneStar.Core;
using KleeneStar.Core.WebManager;
using KleeneStar.Core.WebPortal;
using KleeneStar.Model.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace KleeneStar.Portal.WebManager
{
    /// <summary>
    /// The customer's side of the service portals.
    /// </summary>
    public sealed partial class PortalManager
    {
        /// <summary>
        /// Returns the portals the account sees.
        /// </summary>
        /// <param name="callerId">The account.</param>
        /// <returns>The portals, ordered by name.</returns>
        public IReadOnlyList<ServicePortal> GetVisiblePortals(Guid callerId)
        {
            return CoreHub.ServicePortalManager?.GetVisibleServicePortals(callerId) ?? [];
        }

        /// <summary>
        /// Returns what the portal form of a request type and service request shows.
        /// </summary>
        /// <param name="requestTypeKey">The request type.</param>
        /// <param name="templateKey">The service request, or null for a blank request.</param>
        /// <returns>The definition, or null when the caller is not offered the request type.</returns>
        public RequestFormDefinition GetRequestForm(string requestTypeKey, string templateKey)
        {
            var viewer = Viewer.Resolve(null);
            var cls = GetPortalClasses()
                .Where(viewer.Offers)
                .FirstOrDefault(c => string.Equals(RequestTypeKey(c), Slug(requestTypeKey), StringComparison.OrdinalIgnoreCase));

            return cls is null ? null : ServicePortalManager.FormOf(cls, FindServiceRequest(cls.Id, templateKey));
        }

        /// <summary>
        /// Adds what the requester entered to the presets, as far as the form asks for it, and
        /// refuses a missing required value and one another object has in a unique field. An optional field that was not sent at all keeps
        /// its preset; one that was sent empty loses it.
        /// </summary>
        private static void TakeOver(RequestFormDefinition definition, IReadOnlyDictionary<string, string> entered, Dictionary<string, string> presets)
        {
            foreach (var field in definition.Fields)
            {
                if (field.Mode is not (PortalFieldSetting.Optional or PortalFieldSetting.Required))
                {
                    continue;
                }

                string given = null;
                var sent = entered is not null && entered.TryGetValue(field.Field.Name, out given);
                var value = sent ? ServicePortalManager.Normalize(field.Field, given) : null;

                if (value is null && field.Mode == PortalFieldSetting.Required)
                {
                    throw new PortalConflictException("kleenestar.portal:create.refused.required");
                }

                if (!sent)
                {
                    continue;
                }

                if (ObjectWriteRules.IsTaken(field.Field, value, Guid.Empty))
                {
                    throw new PortalConflictException("kleenestar.portal:create.refused.unique", field.Field.DisplayName ?? field.Field.Name);
                }

                // what the form asked for is what was entered, an emptied preset included
                Set(presets, field.Field.Name, value);
            }
        }

        /// <summary>
        /// Sets a preset, or removes it when the value is empty.
        /// </summary>
        private static void Set(Dictionary<string, string> presets, string name, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                presets.Remove(name);
            }
            else
            {
                presets[name] = value;
            }
        }
    }
}
