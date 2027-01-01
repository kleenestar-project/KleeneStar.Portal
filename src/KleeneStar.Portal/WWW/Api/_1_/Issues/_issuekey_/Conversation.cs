using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Core.WebAttribute;
using KleeneStar.Model.Entities;
using KleeneStar.Portal.WebDomain;
using System;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;

namespace KleeneStar.Portal.WWW.Api._1_.Issues._issuekey_
{
    /// <summary>
    /// The comment thread of a request in the portal. Who sees the request reads and writes it;
    /// only the author edits or deletes a comment, and nothing is pinned here.
    /// </summary>
    [Title("kleenestar.portal:api.issue.comments.title")]
    [IncludeSubPaths(true)]
    [Cache]
    [WriteScope(AccessTokenScope.WriteTickets)]
    public sealed class Conversation : RestApiObjectComment
    {
        /// <summary>
        /// Reads the conversation the request addresses.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The conversation, or null.</returns>
        private static IssueThread Thread(IRequest request)
        {
            return PortalHub.PortalManager.GetThread(PortalApi.GetIssueKey(request));
        }

        /// <summary>
        /// Resolves the request the address names.
        /// </summary>
        protected override Guid ResolveObjectId(IRequest request)
        {
            return Thread(request)?.ObjectId ?? Guid.Empty;
        }

        /// <summary>
        /// Tells whether the caller reads the internal notes.
        /// </summary>
        protected override bool SeesInternal(Guid objectId, IRequest request)
        {
            return Thread(request) is { } thread && thread.ObjectId == objectId && thread.SeesInternal;
        }

        /// <summary>
        /// Tells whether the caller may write an internal note.
        /// </summary>
        protected override bool MayWriteInternal(Guid objectId, IRequest request)
        {
            return Thread(request) is { ReadOnly: false } thread && thread.ObjectId == objectId && thread.MayWriteInternal;
        }

        /// <summary>
        /// Tells whether the caller may comment.
        /// </summary>
        protected override bool MayCommentOn(Guid objectId, IRequest request)
        {
            return Thread(request) is { ReadOnly: false } thread && thread.ObjectId == objectId;
        }

        /// <summary>
        /// Tells whether the caller may change a comment.
        /// </summary>
        protected override bool MayChange(Comment comment, IRequest request)
        {
            return Thread(request) is { ReadOnly: false } thread && thread.ObjectId == comment.ObjectId && thread.CallerId == comment.AuthorId;
        }

        /// <summary>
        /// Returns the body of a comment. The add-ons of the core's editor are unknown in the
        /// portal, so an object a comment references is told by its key.
        /// </summary>
        protected override string BodyOf(Comment comment)
        {
            return ObjectReferences.ToLinks(base.BodyOf(comment));
        }

        /// <summary>
        /// Refuses pinning.
        /// </summary>
        protected override bool MayPin(Comment comment, IRequest request)
        {
            return false;
        }

        /// <summary>
        /// Stores a comment through the portal, which touches the request and tells its followers.
        /// </summary>
        protected override Guid Store(Comment comment, IRequest request)
        {
            return PortalHub.PortalManager.AddThreadComment
            (
                PortalApi.GetIssueKey(request),
                comment.Content,
                comment.Visibility == CommentVisibility.InternalTeam
                    ? CommentVisibilityExtensions.InternalTeamToken
                    : CommentVisibilityExtensions.PublicToken,
                comment.ParentCommentId
            );
        }
    }
}
