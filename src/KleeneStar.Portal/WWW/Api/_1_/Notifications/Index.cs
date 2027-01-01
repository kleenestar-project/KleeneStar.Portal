using KleeneStar.Core;
using KleeneStar.Core.WebRestApi;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.WWW.Api._1_.Notifications
{
    /// <summary>
    /// Marks the caller's notifications as read, <c>POST /api/1/notifications</c>.
    /// </summary>
    [Title("kleenestar.portal:notifications.title")]
    [Cache]
    public sealed class Index : IRestApi
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Index()
        {
        }

        /// <summary>
        /// Answers the load of the page's form, which opens on no record.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The empty form.</returns>
        [Method(RequestMethod.GET)]
        public IResponse Retrieve(IRequest request)
        {
            return JsonApi.EmptyForm();
        }

        /// <summary>
        /// Marks all notifications of the caller as read.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>No content.</returns>
        [Method(RequestMethod.POST)]
        public IResponse ReadAll(IRequest request)
        {
            CoreHub.NotificationCenterManager?.MarkAllRead(request);

            return new ResponseNoContent();
        }
    }
}
