using KleeneStar.Calendar.WebAppointment;
using KleeneStar.Core.WebControl;
using KleeneStar.Core.WebDashboard;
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
    /// <see cref="UpcomingEntries"/>; times are written in the reader's time zone.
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
            var days = context.Number("days", UpcomingEntries.DefaultDays, 1, UpcomingEntries.MaxDays);
            var limit = context.Number("limit", UpcomingEntries.DefaultCount, 1, UpcomingEntries.MaxCount);
            var items = UpcomingEntries.Read(context.Workspaces, context.Now, days, limit, context.Request)
                .Select(x =>
                {
                    var entity = x.Entry.Object;

                    return new DashboardWidgetItem
                    {
                        Title = string.IsNullOrWhiteSpace(entity.Summary) ? entity.Key : entity.Summary,
                        Uri = context.Link(entity),
                        Icon = ObjectIcon.Uri(entity),
                        Meta = string.Join(" · ", new[]
                        {
                            x.Span,
                            x.Entry.Location,
                            context.SpansWorkspaces ? x.Workspace.Name : null
                        }.Where(s => !string.IsNullOrWhiteSpace(s))),
                        Badge = x.Day is null ? null : context.Translate(x.Day),
                        Tone = x.IsToday ? "primary" : "secondary"
                    };
                })
                .ToList();

            return DashboardWidgetData.List(items, context.Translate("kleenestar.calendar:dashboard.widget.upcoming.empty", days));
        }
    }
}
