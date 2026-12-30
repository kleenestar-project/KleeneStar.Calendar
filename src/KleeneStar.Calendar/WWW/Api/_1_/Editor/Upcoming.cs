using KleeneStar.Calendar.WebAppointment;
using KleeneStar.Core.WebRestApi;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Calendar.WWW.Api._1_.Editor
{
    /// <summary>
    /// Endpoint of the editor add-on <c>ks-calendar</c>: the coming entries of the calendar of a
    /// workspace (<see cref="EditorUpcoming"/>).
    /// </summary>
    /// <remarks>
    /// <c>GET ?workspace=TEAM&amp;object=&amp;days=14&amp;max=8</c>; without a workspace that of the
    /// object.
    /// </remarks>
    [Title("kleenestar.calendar:editor.upcoming.api.title")]
    [Cache]
    public sealed class Upcoming : IRestApi
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        public Upcoming()
        {
        }

        /// <summary>
        /// Answers the coming entries.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns><c>{ items: [{ key, summary, uri, icon, meta, day, isToday }], truncated, days, available }</c>.</returns>
        [Method(RequestMethod.GET)]
        public IResponse Get(IRequest request)
        {
            return EditorAddonApi.Json(EditorUpcoming.Read
            (
                EditorAddonApi.Workspace(request),
                EditorAddonApi.Number(request, "days", UpcomingEntries.DefaultDays, UpcomingEntries.MaxDays),
                EditorAddonApi.Number(request, "max", UpcomingEntries.DefaultCount, UpcomingEntries.MaxCount),
                request
            ));
        }
    }
}
