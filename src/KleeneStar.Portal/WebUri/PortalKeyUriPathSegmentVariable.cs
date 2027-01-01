using WebExpress.WebCore.WebParameter;
using WebExpress.WebCore.WebUri;

namespace KleeneStar.Portal.WebUri
{
    /// <summary>
    /// The path segment naming a portal; a key is the slug of a name and may carry letters of
    /// any alphabet.
    /// </summary>
    /// <typeparam name="TParameter">The parameter the segment binds.</typeparam>
    public class PortalKeyUriPathSegmentVariable<TParameter> : UriPathSegmentVariableRegex<TParameter>
        where TParameter : IParameterStatic, new()
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="tag">An optional tag.</param>
        public PortalKeyUriPathSegmentVariable(object tag = null)
            : base(@"^[^/?#]+$", tag)
        {
        }

        /// <summary>
        /// Copies the segment.
        /// </summary>
        /// <returns>The copy.</returns>
        public override IUriPathSegment Copy()
        {
            return new PortalKeyUriPathSegmentVariable<TParameter>()
            {
                Expression = Expression,
                Value = Value,
                IsHidden = IsHidden,
                Uri = Uri
            };
        }
    }
}
