using KleeneStar.Core.WebParameter;
using KleeneStar.Core.WebAttribute;
using KleeneStar.Portal.WebManager;
using System;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.WWW.Api._1_.Classes._classid_.Fields._fieldid_
{
    /// <summary>
    /// REST endpoint copying a field with a unique new name. The source field
    /// stays active; the copy is created in the same class and starts active
    /// as well.
    /// </summary>
    [Title("kleenestar.portal:api.admin.field.copy.title")]
    [Cache]
    public sealed class Copy : IRestApi
    {
        private static IPortalManager _portalManager => PortalHub.PortalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Copy()
        {
        }

        /// <summary>
        /// Handles <c>POST /api/1/portal/classes/{classid}/fields/{fieldid}/copy</c>.
        /// </summary>
        /// <param name="request">The incoming request.</param>
        /// <returns>201 Created with the copy, or 404 when the source is unknown.</returns>
        [Method(RequestMethod.POST)]
        public IResponse CopyField(IRequest request)
        {
            var fieldIdParameter = request?.GetParameter<FieldIdParameter>();
            if (fieldIdParameter is null || !Guid.TryParse(fieldIdParameter.Value, out var fieldId))
            {
                return PortalAdminApi.BadRequest("Invalid field id.");
            }

            if (!PortalAdminApi.MayAdministerField(fieldId, request))
            {
                return PortalAdminApi.Forbidden();
            }

            var copy = _portalManager.CopyField(fieldId);
            if (copy is null)
            {
                return PortalAdminApi.NotFound();
            }

            return global::KleeneStar.Portal.WWW.Api._1_.PortalApi.Created(new
            {
                id = copy.Id,
                name = copy.Name
            });
        }
    }
}
