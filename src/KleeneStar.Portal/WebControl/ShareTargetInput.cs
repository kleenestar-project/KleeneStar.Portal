using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebPortal;
using System;
using System.Collections.Generic;
using System.Linq;
using WebExpress.WebCore.WebIcon;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// The field that asks whom something is shared with: organizations, groups and people, each
    /// kind under its heading.
    /// </summary>
    internal static class ShareTargetInput
    {
        private static readonly (char Kind, string Heading, Func<IIcon> Icon)[] _kinds =
        [
            (ShareTarget.OrganizationKind, "kleenestar.portal:share.group.organizations", () => new IconBuilding()),
            (ShareTarget.GroupKind, "kleenestar.portal:share.group.groups", () => new IconUsers()),
            (ShareTarget.PersonKind, "kleenestar.portal:share.group.people", () => new IconUser())
        ];

        /// <summary>
        /// Creates the field, which posts as <c>identities</c>.
        /// </summary>
        /// <param name="id">The id of the field.</param>
        /// <param name="targets">What is offered.</param>
        /// <returns>The field.</returns>
        public static ControlFormItemInputSelection Create(string id, IReadOnlyList<ShareTarget> targets)
        {
            var input = new ControlFormItemInputSelection(id)
            {
                Name = _ => "identities",
                Label = _ => "kleenestar.portal:share.invite.label",
                Required = _ => true,
                MultiSelect = _ => true
            };

            foreach (var (kind, heading, icon) in _kinds)
            {
                var entries = targets
                    .Where(x => ShareTarget.TryParse(x.Id, out var found, out _) && found == kind)
                    .ToList();

                if (entries.Count == 0)
                {
                    continue;
                }

                input.Add(new SelectionHeader(heading));

                foreach (var target in entries)
                {
                    input.Add(new ControlFormItemInputSelectionItem(target.Id)
                    {
                        Text = _ => target.Name,
                        Icon = _ => icon()
                    });
                }
            }

            return input;
        }
    }
}
