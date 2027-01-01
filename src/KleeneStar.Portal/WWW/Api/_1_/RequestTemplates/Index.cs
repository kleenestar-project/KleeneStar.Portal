using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebManager;
using System;
using System.Collections.Generic;
using System.Linq;
using WebExpress.WebApp.WebRestApi;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebIcon;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebIndex;
using WebExpress.WebIndex.Wql;
using WebExpress.WebIndex.Queries;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;
using TemplateEntity = KleeneStar.Model.Entities.Template;

namespace KleeneStar.Portal.WWW.Api._1_.RequestTemplates
{
    /// <summary>
    /// The cards a new request is chosen from, <c>/api/1/requesttemplates</c>: the service
    /// requests and portal templates of the request types the caller is offered, and a blank
    /// request per type. <c>type</c> narrows to one request type, <c>q</c> searches name,
    /// description and request type.
    /// </summary>
    [Title("kleenestar.portal:api.requesttemplates.title")]
    [Cache]
    public sealed class Index : RestApiTile<TemplateEntity>
    {
        private static IPortalManager _portalManager => PortalHub.PortalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Index()
        {
        }

        /// <summary>
        /// Gets the query mode; the cards are composed in memory.
        /// </summary>
        protected override WqlQueryMode QueryMode => WqlQueryMode.Translatable;

        /// <summary>
        /// Returns the page of cards asked for.
        /// </summary>
        /// <param name="query">The query of the base class, which the cards do not come from.</param>
        /// <param name="context">The query context.</param>
        /// <param name="request">The request.</param>
        /// <returns>The cards.</returns>
        protected override IEnumerable<RestApiTileItem> RetrieveItems(IQuery<TemplateEntity> query, IQueryContext context, IRequest request)
        {
            var size = int.TryParse(request.GetParameter("l")?.Value, out var l) && l > 0 ? l : 50;
            var page = int.TryParse(request.GetParameter("p")?.Value, out var p) && p > 0 ? p : 0;

            return Cards(request).Skip((int)Math.Min((long)page * size, int.MaxValue)).Take(size);
        }

        /// <summary>
        /// Counts the cards the search finds.
        /// </summary>
        /// <param name="query">The query of the base class.</param>
        /// <param name="context">The query context.</param>
        /// <param name="request">The request.</param>
        /// <returns>The count.</returns>
        protected override int RetrieveTotal(IQuery<TemplateEntity> query, IQueryContext context, IRequest request)
        {
            return Cards(request).Count();
        }

        /// <summary>
        /// Composes the cards: the templates first, the blank requests after them.
        /// </summary>
        /// <param name="request">The request, naming the request type and the search.</param>
        /// <returns>The cards.</returns>
        private static IEnumerable<RestApiTileItem> Cards(IRequest request)
        {
            var type = request.GetParameter("type")?.Value;
            var search = request.GetParameter("q")?.Value?.Trim();
            var types = _portalManager.GetRequestTypes()
                .Where(x => string.IsNullOrWhiteSpace(type) || string.Equals(x.Key, type, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var single = !string.IsNullOrWhiteSpace(type);

            // a portal offers its own service requests and those of every portal; blank
            // requests and forms are no part of it
            var portalKey = request.GetParameter("portal")?.Value;
            var offered = string.IsNullOrWhiteSpace(portalKey)
                ? null
                : OfferedBy(request, portalKey);
            var blank = I18N.Translate(request, "kleenestar.portal:types.picker.blank");
            var blankHint = I18N.Translate(request, "kleenestar.portal:types.picker.blank.hint");

            var cards = types
                .SelectMany(requestType => requestType.Templates
                    .Where(template => offered is null || offered(template))
                    .Select(template => (
                        requestType,
                        key: template.Key,
                        title: template.Title,
                        text: ProseText.ToPlainText(template.Description),
                        icon: template.Icon)))
                .Concat(offered is null
                    ? types.Select(requestType => (requestType, key: (string)null, title: blank, text: blankHint, icon: (IIcon)null))
                    : []);

            return cards
                .Where(x => string.IsNullOrEmpty(search)
                    || Contains(x.title, search)
                    || Contains(x.text, search)
                    || Contains(x.requestType.Title, search))
                .Select(x => ToItem(x.requestType, x.key, x.title, single ? x.text : $"{x.requestType.Title} · {x.text}", x.icon));
        }

        /// <summary>
        /// Builds one card; choosing it opens the create form in the portal's dialog.
        /// </summary>
        /// <param name="requestType">The request type.</param>
        /// <param name="templateKey">The template, or <see langword="null"/> for a blank request.</param>
        /// <param name="title">The title of the card.</param>
        /// <param name="text">The text of the card.</param>
        /// <returns>The card.</returns>
        private static Func<ITemplate, bool> OfferedBy(IRequest request, string portalKey)
        {
            var portal = _portalManager
                .GetVisiblePortals(CoreHub.SessionManager.GetCurrentIdentityId(request))
                .FirstOrDefault(x => string.Equals(x.Key, portalKey, StringComparison.OrdinalIgnoreCase));

            return portal is null
                ? _ => false
                : template => template.IsServiceRequest && (template.PortalIds.Count == 0 || template.PortalIds.Any(x => x == portal.Id));
        }

        private static RestApiTileItem ToItem(IRequestType requestType, string templateKey, string title, string text, IIcon icon)
        {
            var parameter = new WebParameter.RequestTypeKeyParameter(requestType.Key);
            var uri = templateKey is null
                ? PortalHub.GetUri<global::KleeneStar.Portal.WWW.Types._requesttypekey_.New.Index>()?.BindParameters(parameter)
                : PortalHub.GetUri<global::KleeneStar.Portal.WWW.Types._requesttypekey_.New._templatekey_.Index>()
                    ?.BindParameters(parameter)
                    ?.BindParameters(new WebParameter.TemplateKeyParameter(templateKey));

            return new RestApiTileItem
            {
                Id = $"{requestType.Key}:{templateKey}",
                Title = title,
                Text = text,
                Image = (icon as ImageIcon)?.Uri?.ToString() ?? (requestType.Icon as ImageIcon)?.Uri?.ToString(),
                // as wide as the wizard the header opens, since an article is read in it too
                PrimaryAction = new ActionModal("modal-form", uri, TypeModalSize.ExtraLarge).ToJson()
            };
        }

        /// <summary>
        /// Determines whether a text contains the search, ignoring case.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="search">The search.</param>
        /// <returns><see langword="true"/> when it does.</returns>
        private static bool Contains(string text, string search)
        {
            return text?.Contains(search, StringComparison.CurrentCultureIgnoreCase) == true;
        }
    }
}
