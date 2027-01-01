using KleeneStar.Core.WebPermission;
using KleeneStar.Model.Entities;

namespace KleeneStar.Portal.WebPermission
{
    /// <summary>
    /// Opens the pictures of a request to those the portal shows the request to. A customer has
    /// no right on the workspace of the service desk, so KleeneStar would refuse them the
    /// pictures and diagrams of their own request.
    /// </summary>
    public sealed class PortalAttachmentAudience : IAttachmentAudience
    {
        /// <summary>
        /// Gets the key the audience is filed under.
        /// </summary>
        public string Key => "kleenestar.portal";

        /// <summary>
        /// Determines whether the portal shows the file to the caller.
        /// </summary>
        /// <param name="attachment">The file.</param>
        /// <returns><see langword="true"/> when a text the caller reads in the portal shows it.</returns>
        public bool Reaches(Attachment attachment)
        {
            return PortalHub.ComponentHub is not null
                && PortalHub.PortalManager?.ShowsAttachment(attachment) == true;
        }
    }
}
