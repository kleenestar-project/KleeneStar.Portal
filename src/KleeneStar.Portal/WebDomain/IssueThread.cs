using System;

namespace KleeneStar.Portal.WebDomain
{
    /// <summary>
    /// Who the caller is in the conversation of a request.
    /// </summary>
    /// <param name="ObjectId">The request.</param>
    /// <param name="CallerId">The caller.</param>
    /// <param name="SeesInternal">Whether the caller reads the service team's notes.</param>
    /// <param name="MayWriteInternal">Whether the caller writes such notes.</param>
    /// <param name="Count">How many comments the caller reads.</param>
    /// <param name="ReadOnly">Whether nobody writes, because the workspace is archived.</param>
    public sealed record IssueThread(Guid ObjectId, Guid CallerId, bool SeesInternal, bool MayWriteInternal, int Count, bool ReadOnly);
}
