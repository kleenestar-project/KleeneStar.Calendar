using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Model.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebMessage;

namespace KleeneStar.Calendar.WebAppointment
{
    /// <summary>
    /// An entry of the editor add-on <c>ks-calendar</c>.
    /// </summary>
    /// <param name="Key">The key of the object.</param>
    /// <param name="Summary">The title.</param>
    /// <param name="Uri">The address of its page.</param>
    /// <param name="Icon">The address of its icon.</param>
    /// <param name="Meta">The time and the place.</param>
    /// <param name="Day">Today or tomorrow in the reader's language, else <see langword="null"/>.</param>
    /// <param name="IsToday">Whether it is under way or begins today.</param>
    public sealed record EditorUpcomingItem(string Key, string Summary, string Uri, string Icon, string Meta, string Day, bool IsToday);

    /// <summary>
    /// What the editor add-on <c>ks-calendar</c> shows.
    /// </summary>
    /// <param name="Items">The entries, the soonest first.</param>
    /// <param name="Truncated">Whether there are more within the days asked for.</param>
    /// <param name="Days">The days looked ahead.</param>
    /// <param name="Available">Whether there is a calendar the reader may open. A workspace that does
    /// not exist and one that is closed to the reader look the same.</param>
    public sealed record EditorUpcomingResult(IReadOnlyList<EditorUpcomingItem> Items, bool Truncated, int Days, bool Available);

    /// <summary>
    /// The coming entries of the calendar of a workspace for the editor add-on <c>ks-calendar</c>, read as
    /// the dashboard widget reads them (<see cref="UpcomingEntries"/>).
    /// </summary>
    public static class EditorUpcoming
    {
        /// <summary>
        /// Reads the coming entries.
        /// </summary>
        /// <param name="workspace">The workspace. May be null.</param>
        /// <param name="days">The days ahead, at most <see cref="UpcomingEntries.MaxDays"/>.</param>
        /// <param name="count">The number of entries, at most <see cref="UpcomingEntries.MaxCount"/>.</param>
        /// <param name="request">The request of the reader.</param>
        /// <param name="now">The present moment in UTC; by default the current one.</param>
        /// <param name="link">Returns the address of an object; by default that of its detail page.</param>
        /// <returns>The entries.</returns>
        public static EditorUpcomingResult Read(Workspace workspace, int days, int count, IRequest request, DateTime? now = null, Func<Model.Entities.Object, string> link = null)
        {
            days = Math.Clamp(days, 1, UpcomingEntries.MaxDays);
            count = Math.Clamp(count, 1, UpcomingEntries.MaxCount);
            link ??= x => CoreHub.ObjectKindManager.ResolveDetailUri(x)?.ToString();

            if (!AppointmentAuthorization.MayRead(workspace, request))
            {
                return new EditorUpcomingResult([], false, days, false);
            }

            // one more than shown tells that there is more
            var entries = UpcomingEntries.Read([workspace], now ?? DateTime.UtcNow, days, count + 1, request);

            return new EditorUpcomingResult
            (
                [.. entries.Take(count).Select(x => new EditorUpcomingItem
                (
                    x.Entry.Object.Key,
                    string.IsNullOrWhiteSpace(x.Entry.Object.Summary) ? x.Entry.Object.Key : x.Entry.Object.Summary,
                    link(x.Entry.Object),
                    ObjectIcon.Uri(x.Entry.Object),
                    string.Join(" · ", new[] { x.Span, x.Entry.Location }.Where(s => !string.IsNullOrWhiteSpace(s))),
                    x.Day is null ? null : I18N.Translate(request, x.Day),
                    x.IsToday
                ))],
                entries.Count > count,
                days,
                true
            );
        }
    }
}
