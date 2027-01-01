using KleeneStar.Core;
using KleeneStar.Core.WebPermission;
using KleeneStar.Model.Entities;
using System;
using System.Linq;

namespace KleeneStar.Portal.WebManager
{
    using ObjectEntity = KleeneStar.Model.Entities.Object;

    /// <summary>
    /// The files of a request: what the portal shows of them to somebody who may not open the
    /// object in KleeneStar.
    /// </summary>
    public sealed partial class PortalManager
    {
        /// <summary>
        /// Determines whether the portal shows a file to the caller: it belongs to a request they
        /// see, and it stands in the description or in a comment that reaches them, or it stands in
        /// the text of an article of a knowledge base they read.
        /// </summary>
        /// <remarks>
        /// Seeing the request is not enough. Its files also hold what the service team keeps to
        /// itself - a diagram in an internal note, a file nobody wrote into a text - so a file is
        /// shown only where the caller reads its address already. One held back for a scan or
        /// deleted is shown to nobody here.
        /// <para>
        /// Customers write comments as well, and an address somebody typed must not open a file
        /// they only know the id of. A comment therefore counts when its author uploaded the file
        /// or belongs to the service team, who may hand a file out. The description needs no such
        /// check: a customer writes it once, with the request, before any file can hang on it.
        /// </para>
        /// </remarks>
        /// <param name="attachment">The file.</param>
        /// <returns><see langword="true"/> when a text the caller reads shows the file.</returns>
        public bool ShowsAttachment(Attachment attachment)
        {
            if (attachment is null || !attachment.State.IsAvailable())
            {
                return false;
            }

            ObjectEntity entity;

            using (CoreHub.SecurityLevelManager?.BeginUnrestricted())
            {
                entity = CoreHub.ObjectManager.GetObject(attachment.ObjectId);
            }

            var viewer = Viewer.Resolve(null);

            // the one form every surface writes the address in, whatever stands before it
            var address = $"attachments/preview?id={attachment.Id}";
            var described = entity?.Description?.Contains(address, StringComparison.OrdinalIgnoreCase) == true;

            if (Admit(entity, viewer, out _, out _) is null)
            {
                // the comments of an article stay with its authors
                return described && IsKnowledgeOf(entity, GetVisiblePortals(Viewer.Resolve(null).Id));
            }

            if (described)
            {
                return true;
            }

            var audience = CommentAudienceOf(entity, viewer);

            return CoreHub.CommentManager.GetComments(entity.Id)
                .Where(x => x.State != CommentState.Deleted && CommentAudience.Reaches(x, audience.SeesInternal))
                .Where(x => x.Content?.Contains(address, StringComparison.OrdinalIgnoreCase) == true)
                .Any(x => x.AuthorId == attachment.UploaderId || CommentAudience.SeesInternal(entity, x.AuthorId));
        }
    }
}
