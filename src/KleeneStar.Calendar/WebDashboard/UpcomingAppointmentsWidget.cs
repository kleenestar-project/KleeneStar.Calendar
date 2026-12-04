using KleeneStar.Calendar.WebAppointment;
using KleeneStar.Core;
using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebDashboard;
using System;
using System.Collections.Generic;
using System.Linq;

namespace KleeneStar.Calendar.WebDashboard
{
    /// <summary>
    /// The coming entries of the calendars of the board's workspaces - appointments and the
    /// objects the calendar layers place - the soonest first, each with its time and place.
    /// </summary>
    /// <remarks>
    /// Settings: <c>days</c>, how far ahead to look (1 to 90, 14 by default), and <c>limit</c>,
    /// the number of entries (1 to 30, 8 by default). The entries are read in the board's
    /// workspaces whatever kind the board stands for, through
    /// <see cref="WebManager.IAppointmentManager.GetUpcoming"/>; times are written in the
    /// reader's time zone.
    /// </remarks>
    public sealed class UpcomingAppointmentsWidget : IDashboardWidget
    {
        /// <summary>
        /// Gets the type id of the widget.
        /// </summary>
        public string Key => "kleenestar_calendar_upcoming";

        /// <summary>
        /// Gets the position of the widget in the add menu: after the core's widgets.
        /// </summary>
        public int Order => 210;

        /// <summary>
        /// Computes the list of coming entries.
        /// </summary>
        /// <param name="context">The board, the reader and the settings.</param>
        /// <returns>The list.</returns>
        public DashboardWidgetData Load(DashboardWidgetContext context)
        {
            var days = context.Number("days", 14, 1, 90);
            var limit = context.Number("limit", 8, 1, 30);
            var zone = CalendarRequest.Zone(context.Request);
            var culture = context.Culture;
            var today = AppointmentTime.ToLocal(context.Now, zone).Date;
            var entries = new List<(CalendarEntry Entry, string Workspace)>();

            foreach (var workspace in context.Workspaces.Where(x => AppointmentAuthorization.MayRead(x, context.Request)))
            {
                entries.AddRange(CalendarHub.AppointmentManager
                    .GetUpcoming(workspace, context.Now, TimeSpan.FromDays(days), limit)
                    .Select(x => (x, context.SpansWorkspaces ? workspace.Name : null)));
            }

            var items = entries
                .OrderBy(x => x.Entry.Start)
                .Take(limit)
                .Select(x =>
                {
                    var entry = x.Entry;
                    var entity = entry.Object;
                    var day = AppointmentTime.ToLocal(entry.Start, zone).Date;
                    var badge = day <= today
                        ? "kleenestar.calendar:dashboard.widget.upcoming.today"
                        : day == today.AddDays(1) ? "kleenestar.calendar:dashboard.widget.upcoming.tomorrow" : null;

                    return new DashboardWidgetItem
                    {
                        Title = string.IsNullOrWhiteSpace(entity.Summary) ? entity.Key : entity.Summary,
                        Uri = context.Link(entity),
                        Icon = ObjectIcon.Uri(entity),
                        Meta = string.Join(" · ", new[]
                        {
                            CalendarRequest.FormatSpan(entry.Start, entry.End, entry.AllDay, zone, culture),
                            entry.Location,
                            x.Workspace
                        }.Where(s => !string.IsNullOrWhiteSpace(s))),
                        Badge = badge is null ? null : context.Translate(badge),
                        Tone = day <= today ? "primary" : "secondary"
                    };
                })
                .ToList();

            return DashboardWidgetData.List(items, context.Translate("kleenestar.calendar:dashboard.widget.upcoming.empty", days));
        }
    }
}
