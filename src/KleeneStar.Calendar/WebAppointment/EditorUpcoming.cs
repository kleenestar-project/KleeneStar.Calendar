using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Model.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebMessage;
using WebExpress.WebIndex.Queries;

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
    /// <param name="Date">The day it begins, as a tile writes it on a calendar leaf.</param>
    public sealed record EditorUpcomingItem(string Key, string Summary, string Uri, string Icon, string Meta, string Day, bool IsToday, EditorUpcomingDate Date);

    /// <summary>
    /// A day in the reader's zone and language, in the parts of a calendar leaf.
    /// </summary>
    /// <param name="Weekday">The short name of the weekday.</param>
    /// <param name="Day">The day of the month.</param>
    /// <param name="Month">The short name of the month.</param>
    public sealed record EditorUpcomingDate(string Weekday, string Day, string Month);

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
    /// The coming entries for the editor add-on <c>ks-calendar</c>, read as the dashboard widget reads
    /// them (<see cref="UpcomingEntries"/>): those of the calendar of a workspace, or those whose
    /// objects a WQL statement selects.
    /// </summary>
    public static class EditorUpcoming
    {
        /// <summary>
        /// Reads the coming entries of the calendar of a workspace.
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
            return AppointmentAuthorization.MayRead(workspace, request)
                ? Read([workspace], null, days, count, request, now, link)
                : new EditorUpcomingResult([], false, Math.Clamp(days, 1, UpcomingEntries.MaxDays), false);
        }

        /// <summary>
        /// Reads the coming entries whose objects a WQL statement selects, from the calendars of the
        /// workspaces these objects belong to.
        /// </summary>
        /// <param name="wql">The statement, not blank. Its order is not regarded: the soonest entry
        /// comes first.</param>
        /// <param name="days">The days ahead, at most <see cref="UpcomingEntries.MaxDays"/>.</param>
        /// <param name="count">The number of entries, at most <see cref="UpcomingEntries.MaxCount"/>.</param>
        /// <param name="request">The request of the reader.</param>
        /// <param name="now">The present moment in UTC; by default the current one.</param>
        /// <param name="link">Returns the address of an object; by default that of its detail page.</param>
        /// <returns>The entries; none for a statement that cannot be read.</returns>
        public static EditorUpcomingResult Read(string wql, int days, int count, IRequest request, DateTime? now = null, Func<Model.Entities.Object, string> link = null)
        {
            if (EditorObjectQuery.Query(new EditorObjectFilter(Wql: wql), Guid.Empty) is not { } query)
            {
                return new EditorUpcomingResult([], false, Math.Clamp(days, 1, UpcomingEntries.MaxDays), true);
            }

            var selection = EditorObjectQuery.Unpaged(query);
            var workspaces = CoreHub.ObjectManager.GetClassIds(selection)
                .Select(x => CoreHub.ClassManager.GetClass(x)?.WorkspaceId)
                .OfType<Guid>()
                .Distinct()
                .Select(x => CoreHub.WorkspaceManager.GetWorkspace(x))
                .Where(x => x is not null)
                .ToList();

            return Read(workspaces, selection, days, count, request, now, link);
        }

        /// <summary>
        /// Reads the coming entries of the calendars of workspaces.
        /// </summary>
        /// <param name="workspaces">The workspaces.</param>
        /// <param name="selection">The condition the objects have to meet, or <see langword="null"/>.</param>
        /// <param name="days">The days ahead.</param>
        /// <param name="count">The number of entries.</param>
        /// <param name="request">The request of the reader.</param>
        /// <param name="now">The present moment in UTC, or <see langword="null"/> for the current one.</param>
        /// <param name="link">Returns the address of an object, or <see langword="null"/> for that of
        /// its detail page.</param>
        /// <returns>The entries.</returns>
        private static EditorUpcomingResult Read(IReadOnlyList<Workspace> workspaces, IQuery<Model.Entities.Object> selection, int days, int count, IRequest request, DateTime? now, Func<Model.Entities.Object, string> link)
        {
            days = Math.Clamp(days, 1, UpcomingEntries.MaxDays);
            count = Math.Clamp(count, 1, UpcomingEntries.MaxCount);
            link ??= x => CoreHub.ObjectKindManager.ResolveDetailUri(x)?.ToString();

            // one more than shown tells that there is more
            var entries = UpcomingEntries.Read(workspaces, now ?? DateTime.UtcNow, days, count + 1, request, selection);
            var zone = CalendarRequest.Zone(request);
            var format = CalendarRequest.Culture(request).DateTimeFormat;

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
                    x.IsToday,
                    DateOf(AppointmentTime.ToLocal(x.Entry.Start, zone), format)
                ))],
                entries.Count > count,
                days,
                true
            );
        }

        /// <summary>
        /// Writes a day in the parts of a calendar leaf.
        /// </summary>
        /// <param name="date">The day in the reader's zone.</param>
        /// <param name="format">The names of the reader's language.</param>
        /// <returns>The parts.</returns>
        private static EditorUpcomingDate DateOf(DateTime date, DateTimeFormatInfo format)
        {
            return new EditorUpcomingDate
            (
                format.AbbreviatedDayNames[(int)date.DayOfWeek],
                date.Day.ToString(CultureInfo.InvariantCulture),
                format.AbbreviatedMonthNames[date.Month - 1]
            );
        }
    }
}
