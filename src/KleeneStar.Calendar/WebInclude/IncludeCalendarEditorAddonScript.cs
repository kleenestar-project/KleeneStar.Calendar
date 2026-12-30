using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebInclude;

namespace KleeneStar.Calendar.WebInclude
{
    /// <summary>
    /// Includes the editor add-on <c>ks-calendar</c> and the client translations it registers with.
    /// </summary>
    /// <remarks>
    /// Every page, like the add-ons of the core (<c>IncludeEditorAddonsScript</c>), whose helpers
    /// the script uses: the includes of a plugin follow those of the plugins it depends on. The
    /// translation files are declared by <see cref="IncludeCalendarDashboardWidgetsScript"/> too;
    /// registering them twice merges.
    /// </remarks>
    [Asset("/assets/js/i18n/en.js")]
    [Asset("/assets/js/i18n/de.js")]
    [Asset("/assets/js/editor/addons/calendar.js")]
    public sealed class IncludeCalendarEditorAddonScript : IInclude
    {
    }
}
