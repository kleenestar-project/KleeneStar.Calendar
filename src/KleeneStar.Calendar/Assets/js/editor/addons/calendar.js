var kleenestar = kleenestar || {}
kleenestar.calendar = kleenestar.calendar || {}

/**
 * Registers ks-calendar as an editor add-on: the coming appointments and dated objects of the
 * calendar of a workspace, by default that of the page, or those a filter selects, the soonest
 * first. It shows what the dashboard widget kleenestar_calendar_upcoming shows, and to each
 * reader only what they may see. As tiles every entry carries the leaf of its day.
 */
webexpress.webui.EditorAddOns.register("ks-calendar", {
    label: webexpress.webui.I18N.translate("kleenestar.calendar:editor.addon.calendar.label"),
    description: webexpress.webui.I18N.translate("kleenestar.calendar:editor.addon.calendar.description"),
    icon: "calendar",
    type: "block",
    category: kleenestar.core.EditorAddons.category,
    properties: [
        kleenestar.core.EditorAddons.filterProperty("filter.wql.hint.own"),
        kleenestar.core.EditorAddons.layoutProperty(),
        { name: "days", label: webexpress.webui.I18N.translate("kleenestar.calendar:editor.addon.calendar.days"), type: "number", default: 14 },
        { name: "max", label: webexpress.webui.I18N.translate("kleenestar.calendar:editor.addon.calendar.max"), type: "number", default: 8 }
    ],
    upgrade: (data) => kleenestar.core.EditorAddons.upgradeFilter(data),
    build: (data) => kleenestar.core.EditorAddons.el("div", {
        class: "ks-addon-list wx-kleenestar-addon-calendar",
        ...kleenestar.core.EditorAddons.filterAttributes(data || {}),
        ...kleenestar.core.EditorAddons.layoutAttributes(data),
        "data-days": data?.days || 14, "data-max": data?.max || 8
    }, kleenestar.core.EditorAddons.note(kleenestar.core.EditorAddons.t("loading")))
});

/**
 * The coming entries of a calendar.
 */
kleenestar.calendar.CalendarAddonCtrl = class extends webexpress.webui.Ctrl {
    /**
     * Constructor
     * @param {HTMLElement} element - The DOM element associated with the instance.
     */
    constructor(element) {
        super(element);

        this._load();
    }

    /**
     * Returns a text of the add-on.
     * @param {string} key - The key below editor.addon.calendar.
     * @returns {string} The text.
     */
    _t(key) {
        return webexpress.webui.I18N.translate("kleenestar.calendar:editor.addon.calendar." + key);
    }

    /**
     * Reads the entries and draws them.
     */
    async _load() {
        const addons = kleenestar.core.EditorAddons;
        const { workspace, wql } = addons.filterOf(this._element);
        const object = workspace || wql ? null : addons.currentObject(this._element);

        if (!workspace && !wql && !object) {
            addons.quiet(this._element, this._t("unsaved"));
            return;
        }

        try {
            const data = await addons.query({
                workspace, wql, object,
                days: addons.number(this._element.dataset.days, 14, 90),
                max: addons.number(this._element.dataset.max, 8, 30)
            }, "kleenestar.calendar.upcoming");
            const items = data.items || [];

            if (items.length === 0) {
                addons.quiet(this._element, data.available ? this._t("none").replace("{0}", String(data.days)) : this._t("unavailable"));
                return;
            }

            const day = (item) => addons.chip(item.day ? { label: item.day, tone: item.isToday ? "primary" : "secondary" } : null);

            this._element.replaceChildren(
                addons.showsTiles(this._element)
                    ? addons.tiles(items, (item) => ({ emblem: addons.leaf(item.date, item.isToday), above: day(item), text: item.meta }))
                    : addons.el("ul", { class: "ks-addon-rows" }, ...items.map((item) => addons.row(item,
                        addons.icon(item),
                        addons.el("a", { href: item.uri, class: "ks-addon-row-title" }, item.summary),
                        day(item),
                        addons.el("span", { class: "ks-addon-row-meta" }, item.meta)))),
                ...(data.truncated ? [addons.note(this._t("truncated").replace("{0}", String(items.length)))] : []));
        } catch (error) {
            addons.quiet(this._element, error && error.reason ? error.reason : addons.t("error"));
        }
    }
};

// register the class in the controller
webexpress.webui.Controller.registerClass("wx-kleenestar-addon-calendar", kleenestar.calendar.CalendarAddonCtrl);
