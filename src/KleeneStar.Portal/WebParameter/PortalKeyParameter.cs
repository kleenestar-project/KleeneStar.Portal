using WebExpress.WebCore.WebParameter;

namespace KleeneStar.Portal.WebParameter
{
    /// <summary>
    /// The key of a portal of a request type, as the <c>{portalkey}</c> path segment.
    /// </summary>
    public sealed class PortalKeyParameter : IParameterStatic
    {
        /// <summary>Gets the key of the parameter.</summary>
        public static string Key => "portalkey";

        /// <summary>Gets or sets the scope.</summary>
        public ParameterScope Scope { get; set; }

        /// <summary>Gets or sets the value.</summary>
        public string Value { get; set; }

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public PortalKeyParameter()
        {
        }

        /// <summary>
        /// Initializes a new instance of the class with a value.
        /// </summary>
        /// <param name="value">The portal key.</param>
        public PortalKeyParameter(string value)
        {
            Value = value;
        }

        /// <summary>
        /// Returns the key of the parameter.
        /// </summary>
        /// <returns>The key.</returns>
        public string GetKey()
        {
            return Key;
        }
    }
}
