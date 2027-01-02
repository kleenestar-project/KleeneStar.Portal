namespace KleeneStar.Portal.WebDomain
{
    /// <summary>
    /// What the calling identity may do with an issue.
    /// </summary>
    public sealed class IssueCapabilities
    {
        /// <summary>
        /// Gets the capabilities of a caller who does not see the issue.
        /// </summary>
        public static IssueCapabilities None { get; } = new();

        /// <summary>Gets whether the caller may comment.</summary>
        public bool CanComment { get; init; }

        /// <summary>Gets whether the caller may write notes of the service team.</summary>
        public bool CanWriteInternal { get; init; }

        /// <summary>Gets whether the caller may share the issue.</summary>
        public bool CanShare { get; init; }

        /// <summary>
        /// Gets how the caller confirms what was done, or <see langword="null"/> while there is
        /// nothing to confirm.
        /// </summary>
        public IssueAction Accept { get; init; }

        /// <summary>
        /// Gets how the caller says that something is still open, or <see langword="null"/> when
        /// the workflow has no way for it from here.
        /// </summary>
        public IssueAction Reject { get; init; }

        /// <summary>
        /// Gets a value indicating whether the viewer may delete the issue.
        /// </summary>
        public bool CanDelete { get; init; }

        /// <summary>Gets whether the caller may change who sees the issue.</summary>
        public bool CanRestrict { get; init; }

        /// <summary>Gets whether the caller watches the issue.</summary>
        public bool IsWatching { get; init; }
    }
}
