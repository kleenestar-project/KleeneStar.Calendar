using KleeneStar.Core;
using KleeneStar.Model.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebIndex.Queries;

namespace KleeneStar.Calendar.WebAppointment
{
    /// <summary>
    /// A coming entry of a calendar as a list shows it.
    /// </summary>
    /// <param name="Entry">The entry.</param>
    /// <param name="Workspace">The workspace whose calendar it was read from.</param>
    /// <param name="Span">The time in the reader's zone and format.</param>
    /// <param name="Day">The i18n key naming its day, today or tomorrow, else <see langword="null"/>.</param>
    /// <param name="IsToday">Whether it is under way or begins today.</param>
    public sealed record UpcomingEntry(CalendarEntry Entry, Workspace Workspace, string Span, string Day, bool IsToday);

    /// <summary>
    /// The coming entries of the calendars of workspaces, read for a person: the source of the
    /// dashboard widget <c>kleenestar_calendar_upcoming</c> and of the editor add-on
    /// <c>ks-calendar</c>, so both show the same.
    /// </summary>
    /// <remarks>
    /// A workspace whose calendar the reader may not open contributes nothing; the entries themselves
    /// are narrowed by <see cref="WebManager.IAppointmentManager.GetUpcoming"/>.
    /// </remarks>
    public static class UpcomingEntries
    {
        /// <summary>
        /// The days ahead when nothing else is asked for.
        /// </summary>
        public const int DefaultDays = 14;

        /// <summary>
        /// The most days ahead.
        /// </summary>
        public const int MaxDays = 90;

        /// <summary>
        /// The number of entries when nothing else is asked for.
        /// </summary>
        public const int DefaultCount = 8;

        /// <summary>
        /// The most entries of a list.
        /// </summary>
        public const int MaxCount = 30;

        /// <summary>
        /// Reads the coming entries, the soonest first.
        /// </summary>
        /// <param name="workspaces">The workspaces.</param>
        /// <param name="now">The present moment in UTC.</param>
        /// <param name="days">The days ahead.</param>
        /// <param name="count">The number of entries.</param>
        /// <param name="request">The request of the reader.</param>
        /// <param name="selection">The condition the objects of the entries have to meet, without an
        /// order and a paging, or <see langword="null"/> for every entry. An entry the calendars of
        /// several workspaces show is then listed once.</param>
        /// <returns>The entries.</returns>
        public static IReadOnlyList<UpcomingEntry> Read(IEnumerable<Workspace> workspaces, DateTime now, int days, int count, IRequest request, IQuery<Model.Entities.Object> selection = null)
        {
            var zone = CalendarRequest.Zone(request);
            var culture = CalendarRequest.Culture(request);
            var today = AppointmentTime.ToLocal(now, zone).Date;

            // the number of entries is cut only after the selection
            var entries = workspaces
                .Where(x => AppointmentAuthorization.MayRead(x, request))
                .SelectMany(workspace => CalendarHub.AppointmentManager
                    .GetUpcoming(workspace, now, TimeSpan.FromDays(days), selection is null ? count : int.MaxValue)
                    .Select(entry => (Entry: entry, Workspace: workspace)))
                .ToList();

            if (selection is not null)
            {
                var ids = entries.Select(x => x.Entry.Object.Id).Distinct().ToList();
                var selected = CoreHub.ObjectManager.GetObjectIds(selection.Where(x => ids.Contains(x.Id))).ToHashSet();

                entries = [.. entries.Where(x => selected.Contains(x.Entry.Object.Id)).DistinctBy(x => x.Entry.Id)];
            }

            return [.. entries
                .OrderBy(x => x.Entry.Start)
                .Take(count)
                .Select(x =>
                {
                    var day = AppointmentTime.ToLocal(x.Entry.Start, zone).Date;

                    return new UpcomingEntry
                    (
                        x.Entry,
                        x.Workspace,
                        CalendarRequest.FormatSpan(x.Entry.Start, x.Entry.End, x.Entry.AllDay, zone, culture),
                        day <= today
                            ? "kleenestar.calendar:dashboard.widget.upcoming.today"
                            : day == today.AddDays(1) ? "kleenestar.calendar:dashboard.widget.upcoming.tomorrow" : null,
                        day <= today
                    );
                })];
        }
    }
}
