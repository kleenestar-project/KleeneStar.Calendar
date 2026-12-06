/**
 * Registers the dashboard widget of the calendar with the client widget registry. The board
 * computes its content (WebDashboard/UpcomingAppointmentsWidget) and the core draws it
 * (kleenestar.core.DashboardWidget); this file declares the title and the settings.
 */
webexpress.webui.DashboardWidgets.register("kleenestar_calendar_upcoming", {
    title: webexpress.webui.I18N.translate("kleenestar.calendar:dashboard.widget.upcoming.title"),
    description: webexpress.webui.I18N.translate("kleenestar.calendar:dashboard.widget.upcoming.description"),
    icon: "fas fa-calendar-days",

    settings: [
        {
            key: "days",
            label: webexpress.webui.I18N.translate("kleenestar.calendar:dashboard.widget.upcoming.days"),
            type: "number",
            default: "14",
            min: 1,
            max: 90
        },
        {
            key: "limit",
            label: webexpress.webui.I18N.translate("kleenestar.calendar:dashboard.widget.upcoming.limit"),
            type: "number",
            default: "8",
            min: 1,
            max: 30
        }
    ],

    /**
     * Draws the coming entries the board computed.
     * @param {HTMLElement} container - The widget body element.
     * @param {object} data - The widget of the board.
     */
    render: function (container, data) {
        kleenestar.core.DashboardWidget.render(container, data);
    }
});
