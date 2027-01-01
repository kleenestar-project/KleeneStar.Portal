namespace KleeneStar.Portal.WebDomain
{
    /// <summary>
    /// A pre-bound form that lets a customer create an issue without choosing every field
    /// from scratch. Templates carry a title, a short description, and (after selection)
    /// prefilled defaults for the underlying <c>Form</c>.
    /// </summary>
    public interface ITemplate
    {
        /// <summary>
        /// Gets the stable key of the template — used in URIs.
        /// </summary>
        string Key { get; }

        /// <summary>
        /// Gets the human-readable title of the template.
        /// </summary>
        string Title { get; }

        /// <summary>
        /// Gets a short description shown beneath the title.
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Gets a value indicating whether the template is a service request, which carries
        /// preset values; otherwise it is a form flagged as portal template.
        /// </summary>
        bool IsServiceRequest { get; }

        /// <summary>
        /// Gets the title a new issue starts with, or <see langword="null"/>.
        /// </summary>
        string Summary { get; }

        /// <summary>
        /// Gets the details a new issue starts with, as plain text, or <see langword="null"/>.
        /// </summary>
        string Details { get; }

        /// <summary>
        /// Gets the name of the priority a new issue starts with, or <see langword="null"/>.
        /// </summary>
        string Priority { get; }
    
        /// <summary>Gets the portal of a service request; null offers it in every portal.</summary>
        System.Collections.Generic.IReadOnlyList<System.Guid> PortalIds { get; }

        /// <summary>Gets the icon of a service request, or null.</summary>
        WebExpress.WebCore.WebIcon.IIcon Icon { get; }
    }
}
