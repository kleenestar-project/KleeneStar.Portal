using KleeneStar.Core;
using KleeneStar.Core.WebAttribute;
using KleeneStar.Core.WebPortal;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Portal.WebControl;
using KleeneStar.Portal.WebDomain;
using System;
using System.Collections.Generic;
using System.Text.Json;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.WWW.Api._1_.Knowledge
{
    /// <summary>
    /// Tells others about an article, <c>/api/1/knowledge/share?portal=&amp;article=</c>.
    /// </summary>
    [Title("kleenestar.portal:knowledge.share.title")]
    [Cache]
    [WriteScope(Model.Entities.AccessTokenScope.WriteTickets)]
    public sealed class Share : IRestApi
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Share()
        {
        }

        /// <summary>
        /// Answers the load of the dialog's form, which opens on no record.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The empty form.</returns>
        [Method(RequestMethod.GET)]
        public IResponse Retrieve(IRequest request)
        {
            return JsonApi.EmptyForm();
        }

        /// <summary>
        /// Shares the article.
        /// </summary>
        /// <param name="request">The request with <c>identities</c>, <c>message</c> and <c>mail</c>.</param>
        /// <returns>The outcome, <c>400</c> with the reason of a refusal, or <c>404</c> when the
        /// caller finds no such article there.</returns>
        [Method(RequestMethod.POST)]
        public IResponse Send(IRequest request)
        {
            var manager = PortalHub.PortalManager;

            if (manager.GetKnowledgeArticle(request.GetParameter("portal")?.Value, request.GetParameter("article")?.Value) is not { } article)
            {
                return new ResponseNotFound();
            }

            var payload = JsonApi.Read<Dictionary<string, JsonElement>>(request) ?? [];
            string Text(string name) => payload.TryGetValue(name, out var value) ? PortalFields.Text(value) : null;

            var refusal = manager.ShareKnowledgeArticle(article.PortalKey, article.Key, new KnowledgeShare
            {
                Targets = (Text("identities") ?? string.Empty).Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
                Message = Text("message"),
                Mail = string.Equals(Text("mail"), "true", StringComparison.OrdinalIgnoreCase),
                Address = KnowledgeLinks.Article(article.PortalKey, article.Key)?.ToString()
            }, request);

            if (refusal is not null)
            {
                return JsonApi.Refuse(string.Format(I18N.Translate(request, refusal), null, ObjectShareNotices.MaxRecipients, ObjectShareNotices.MaxMessage));
            }

            CoreHub.AddNotification("kleenestar.core:notification.share.title", "kleenestar.portal:knowledge.share.done", article.Title);

            return JsonApi.Json(new { id = article.Key });
        }
    }
}
