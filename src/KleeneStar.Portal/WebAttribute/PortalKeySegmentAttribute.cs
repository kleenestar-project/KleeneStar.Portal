using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebUri;
using System;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebUri;

namespace KleeneStar.Portal.WebAttribute
{
    /// <summary>
    /// Declares the <c>{portalkey}</c> path segment.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class PortalKeySegmentAttribute : Attribute, IEndpointAttribute, ISegmentAttribute
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public PortalKeySegmentAttribute()
        {
        }

        /// <summary>
        /// Returns the path segment.
        /// </summary>
        /// <returns>The segment.</returns>
        public IUriPathSegment ToPathSegment()
        {
            return new PortalKeyUriPathSegmentVariable<PortalKeyParameter>();
        }
    }
}
