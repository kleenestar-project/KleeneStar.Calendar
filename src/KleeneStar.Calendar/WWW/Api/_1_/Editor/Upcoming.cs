using KleeneStar.Calendar.WebAppointment;
using KleeneStar.Core.WebRestApi;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebCore.WebRestApi;

namespace KleeneStar.Calendar.WWW.Api._1_.Editor
{
    /// <summary>
    /// Endpoint of the editor add-on <c>ks-calendar</c>: the coming entries of the calendar of a
    /// workspace, or of the objects a filter selects (<see cref="EditorUpcoming"/>).
    /// </summary>
    /// <remarks>
    /// <c>GET ?wql=&amp;object=&amp;days=14&amp;max=8</c>; without a WQL statement the calendar of the
    /// workspace of the object. <c>workspace</c> names another one, as documents written before the
    /// statement do. A statement that does not parse is refused with 400 and the parser's reason.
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
        /// <returns><c>{ items: [{ key, summary, uri, icon, meta, day, isToday, date: { weekday, day, month } }], truncated, days, available }</c>.</returns>
        [Method(RequestMethod.GET)]
        public IResponse Get(IRequest request)
        {
            var wql = EditorAddonApi.Parameter(request, "wql");
            var days = EditorAddonApi.Number(request, "days", UpcomingEntries.DefaultDays, UpcomingEntries.MaxDays);
            var count = EditorAddonApi.Number(request, "max", UpcomingEntries.DefaultCount, UpcomingEntries.MaxCount);

            if (EditorAddonApi.RefuseInvalid(request, wql) is { } refusal)
            {
                return refusal;
            }

            return EditorAddonApi.Json(wql is null
                ? EditorUpcoming.Read(EditorAddonApi.Workspace(request), days, count, request)
                : EditorUpcoming.Read(wql, days, count, request));
        }
    }
}
