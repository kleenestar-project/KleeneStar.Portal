using KleeneStar.Core.WebAttribute;
using KleeneStar.Model.Entities;
using System.Reflection;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Portal.Test.WebIdentity
{
    /// <summary>
    /// Tests which endpoints of the portal a personal access token may write through, and with
    /// which scope. That a token without the scope is refused is tested in the core
    /// (<c>UnitTestAccessTokenWriteScope</c>).
    /// </summary>
    public class UnitTestPortalWriteScope
    {
        /// <summary>
        /// The endpoints name the scope of their area; every endpoint not listed is closed to the
        /// writes of a token.
        /// </summary>
        [Fact]
        public void EndpointsNameTheScopeOfTheirArea()
        {
            string[] expected =
            [
                "Issues.Index " + AccessTokenScope.WriteTickets,
                "Issues._issuekey_.Accept " + AccessTokenScope.WriteTickets,
                "Issues._issuekey_.Comments " + AccessTokenScope.WriteTickets,
                "Issues._issuekey_.Conversation " + AccessTokenScope.WriteTickets,
                "Issues._issuekey_.Delete " + AccessTokenScope.WriteTickets,
                "Issues._issuekey_.Reject " + AccessTokenScope.WriteTickets,
                "Issues._issuekey_.Restrict " + AccessTokenScope.WriteTickets,
                "Issues._issuekey_.Share " + AccessTokenScope.WriteTickets,
                "Issues._issuekey_.Watch " + AccessTokenScope.WriteTickets,
                "Knowledge.Like " + AccessTokenScope.WriteTickets,
                "Knowledge.Share " + AccessTokenScope.WriteTickets,
                "RequestWizard.Index " + AccessTokenScope.WriteTickets,
                "Classes._classid_.Forms._formid_.PortalTemplate " + AccessTokenScope.WriteForms
            ];

            var actual = typeof(global::KleeneStar.Portal.KleeneStarPlugin).Assembly.GetTypes()
                .Where(x => x.IsClass && x.IsSealed && x.IsPublic && typeof(IRestApi).IsAssignableFrom(x))
                .Select(x => (Name: x.FullName!.Replace("KleeneStar.Portal.WWW.Api._1_.", string.Empty), x.GetCustomAttribute<WriteScopeAttribute>(false)?.Scope))
                .Where(x => x.Scope is not null)
                .Select(x => $"{x.Name} {x.Scope}")
                .Order(StringComparer.Ordinal);

            Assert.Equal(expected.Order(StringComparer.Ordinal), actual);
        }
    }
}
