using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebInclude;

namespace KleeneStar.Calendar.WebInclude
{
    /// <summary>
    /// Includes <c>Assets/js/widgets/calendar.js</c>, the dashboard widget of the coming
    /// appointments, and the client translations it registers with.
    /// </summary>
    /// <remarks>
    /// Every page, like the core's widgets (<c>IncludeDashboardWidgetsScript</c>): the widgets
    /// register with the client registry before the controls of the page are built, and a
    /// board finds only the types registered by then.
    /// </remarks>
    [Asset("/assets/js/i18n/en.js")]
    [Asset("/assets/js/i18n/de.js")]
    [Asset("/assets/js/widgets/calendar.js")]
    public sealed class IncludeCalendarDashboardWidgetsScript : IInclude
    {
    }
}
