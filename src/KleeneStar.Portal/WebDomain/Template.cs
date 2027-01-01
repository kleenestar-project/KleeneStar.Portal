namespace KleeneStar.Portal.WebDomain
{
    /// <summary>
    /// Default <see cref="ITemplate"/> implementation backed by the underlying
    /// <c>Form</c> projection.
    /// </summary>
    public sealed class Template : ITemplate
    {
        /// <inheritdoc/>
        public string Key { get; init; }

        /// <inheritdoc/>
        public string Title { get; init; }

        /// <inheritdoc/>
        public string Description { get; init; }

        /// <inheritdoc/>
        public bool IsServiceRequest { get; init; }

        /// <inheritdoc/>
        public string Summary { get; init; }

        /// <inheritdoc/>
        public string Details { get; init; }

        /// <inheritdoc/>
        public string Priority { get; init; }
    
        /// <summary>Gets or sets the portal of a service request.</summary>
        public System.Collections.Generic.IReadOnlyList<System.Guid> PortalIds { get; set; } = [];

        /// <summary>Gets or sets the icon of a service request, or null.</summary>
        public WebExpress.WebCore.WebIcon.IIcon Icon { get; set; }
    }
}
