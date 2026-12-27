using KleeneStar.Core.WebAttribute;
using KleeneStar.Core.WebParameter;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Portal.WebManager;
using System;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.WWW.Api._1_.Classes._classid_
{
    /// <summary>
    /// REST endpoint flipping the <c>PortalVisible</c> flag of a class. The
    /// toggle is a <c>POST</c> with no body — the server derives the new state
    /// from the current one.
    /// </summary>
    [Title("kleenestar.portal:api.admin.class.portalvisible.title")]
    [Cache]
    public sealed class PortalVisible : IRestApi
    {
        private static IPortalManager _portalManager => PortalHub.PortalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public PortalVisible()
        {
        }

        /// <summary>
        /// Answers the load of the page's form, which opens on no record.
        /// </summary>
        /// <param name="request">The incoming request.</param>
        /// <returns>The empty form.</returns>
        [Method(RequestMethod.GET)]
        public IResponse Retrieve(IRequest request)
        {
            return JsonApi.EmptyForm();
        }

        /// <summary>
        /// Handles <c>POST /api/1/portal/classes/{classid}/portalvisible</c>.
        /// </summary>
        /// <param name="request">The incoming request.</param>
        /// <returns>The updated class, or 404 when the class is unknown.</returns>
        [Method(RequestMethod.POST)]
        public IResponse Toggle(IRequest request)
        {
            var classIdParameter = request?.GetParameter<ClassIdParameter>();
            if (classIdParameter is null || !Guid.TryParse(classIdParameter.Value, out var classId))
            {
                return PortalAdminApi.BadRequest("Invalid class id.");
            }

            if (!PortalAdminApi.MayAdminister(classId, request))
            {
                return PortalAdminApi.Forbidden();
            }

            var cls = _portalManager.TogglePortalVisible(classId);
            if (cls is null)
            {
                return PortalAdminApi.NotFound();
            }

            return PortalAdminApi.Json(new
            {
                id = cls.Id,
                portalVisible = cls.PortalVisible
            });
        }
    }
}
