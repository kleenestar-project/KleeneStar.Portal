using WebExpress.WebCore.WebParameter;

namespace KleeneStar.Portal.WebParameter
{
    /// <summary>
    /// The key of an article of a knowledge base, as the <c>{articlekey}</c> path segment.
    /// </summary>
    public sealed class ArticleKeyParameter : IParameterStatic
    {
        /// <summary>Gets the key of the parameter.</summary>
        public static string Key => "articlekey";

        /// <summary>Gets or sets the scope.</summary>
        public ParameterScope Scope { get; set; }

        /// <summary>Gets or sets the value.</summary>
        public string Value { get; set; }

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public ArticleKeyParameter()
        {
        }

        /// <summary>
        /// Initializes a new instance of the class with a value.
        /// </summary>
        /// <param name="value">The key of the article.</param>
        public ArticleKeyParameter(string value)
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
