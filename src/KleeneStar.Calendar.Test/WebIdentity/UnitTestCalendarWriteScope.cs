using KleeneStar.Core.WebAttribute;
using KleeneStar.Model.Entities;
using System.Reflection;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Calendar.Test.WebIdentity
{
    /// <summary>
    /// Tests which endpoints of the calendar a personal access token may write through, and with
    /// which scope. That a token without the scope is refused is tested in the core
    /// (<c>UnitTestAccessTokenWriteScope</c>).
    /// </summary>
    public class UnitTestCalendarWriteScope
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
                "Appointments._objectkey_.Exclude " + AccessTokenScope.WriteTickets,
                "Appointments._objectkey_.Index " + AccessTokenScope.WriteTickets,
                "Appointments._objectkey_.Respond " + AccessTokenScope.WriteTickets,
                "Calendar._workspacekey_.Appointment " + AccessTokenScope.WriteTickets,
                "Calendar._workspacekey_.Conflicts " + AccessTokenScope.WriteTickets,
                "Calendar._workspacekey_.Import " + AccessTokenScope.WriteTickets,
                "Calendar._workspacekey_.Index " + AccessTokenScope.WriteTickets
            ];

            var actual = typeof(global::KleeneStar.Calendar.CalendarHub).Assembly.GetTypes()
                .Where(x => x.IsClass && x.IsSealed && x.IsPublic && typeof(IRestApi).IsAssignableFrom(x))
                .Select(x => (Name: x.FullName.Replace("KleeneStar.Calendar.WWW.Api._1_.", string.Empty), x.GetCustomAttribute<WriteScopeAttribute>(false)?.Scope))
                .Where(x => x.Scope is not null)
                .Select(x => $"{x.Name} {x.Scope}")
                .Order(StringComparer.Ordinal);

            Assert.Equal(expected.Order(StringComparer.Ordinal), actual);
        }
    }
}
