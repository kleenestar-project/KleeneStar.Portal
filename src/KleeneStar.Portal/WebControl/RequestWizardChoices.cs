using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Portal.WebDomain;
using System;
using System.Linq;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebUI.WebControl;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// The requests the second step of the create wizard offers for the chosen portal.
    /// </summary>
    internal static class RequestWizardChoices
    {
        /// <summary>
        /// The value of the portal step that stands for the requests of no portal.
        /// </summary>
        public const string NoPortal = "-";

        /// <summary>
        /// Builds the tiles of the requests a portal offers: its service requests and those of
        /// every portal, or, without a portal, the blank requests and the request forms.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="portalKey">The chosen portal or <see cref="NoPortal"/>.</param>
        /// <param name="selected">The request chosen before, which stays chosen.</param>
        /// <returns>The input and the value it starts with.</returns>
        public static (ControlFormItemInputTile Item, string Value) Create(IRequest request, string portalKey, string selected)
        {
            var manager = PortalHub.PortalManager;
            var portal = manager.GetVisiblePortals(CoreHub.SessionManager.GetCurrentIdentityId(request))
                .FirstOrDefault(x => string.Equals(x.Key, portalKey, StringComparison.OrdinalIgnoreCase));
            var none = portalKey == NoPortal;
            var tiles = new ControlFormItemInputTile("portal-wizard-choice")
            {
                Name = _ => "choice",
                Searchable = _ => true,
                SearchPlaceholder = _ => "kleenestar.portal:create.search",
                Columns = _ => 2,
                Required = _ => true
            };
            string value = null;

            foreach (var type in manager.GetRequestTypes())
            {
                var offered = type.Templates
                    .Where(x => none ? !x.IsServiceRequest : portal is not null && x.IsServiceRequest && (x.PortalIds.Count == 0 || x.PortalIds.Contains(portal.Id)))
                    .Select(x => (key: x.Key, title: x.Title, text: ProseText.ToPlainText(x.Description)))
                    .ToList();

                if (none)
                {
                    offered.Add((string.Empty,
                        I18N.Translate(request, "kleenestar.portal:types.picker.blank"),
                        I18N.Translate(request, "kleenestar.portal:types.picker.blank.hint")));
                }

                foreach (var (key, title, text) in offered)
                {
                    var id = $"{type.Key}:{key}";
                    var card = new ControlTileCard(id)
                    {
                        Header = _ => title,
                        Icon = type.Icon is null ? null : (_ => type.Icon),
                        Badge = _ => type.Title
                    };

                    card.Add(new ControlText() { Text = _ => text });
                    tiles.Add(card);
                    value = id == selected ? id : value;
                }
            }

            return (tiles, value);
        }
    }
}
