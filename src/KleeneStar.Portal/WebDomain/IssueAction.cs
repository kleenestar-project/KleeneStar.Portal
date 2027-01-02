namespace KleeneStar.Portal.WebDomain
{
    /// <summary>
    /// A transition of the workflow the portal offers to the requester.
    /// </summary>
    /// <param name="Name">The name of the transition, as the workflow calls it.</param>
    /// <param name="State">The name of the state it leads to.</param>
    public sealed record IssueAction(string Name, string State);
}
