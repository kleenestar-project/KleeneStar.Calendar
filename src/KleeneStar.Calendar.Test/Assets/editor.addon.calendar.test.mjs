import assert from "node:assert/strict";
import test from "node:test";

// the page and the helpers are the core's, whose repository stands beside this one
import { load } from "../../../../KleeneStar.Core/src/KleeneStar.Core.Test/Assets/editor.addon.stub.mjs";

const scripts = ["i18n/en.js", "i18n/de.js", "editor/addons/calendar.js"].map((x) => new URL("../../KleeneStar.Calendar/Assets/js/" + x, import.meta.url));

test("the calendar asks for days and entries within their limits and draws the entries", async () => {
    for (const language of ["en", "de"]) {
        const page = load({
            language, scripts,
            answer: () => ({
                items: [
                    { key: "T-1", summary: "Standup <i>", uri: "/t1", meta: "Mon 09:00 · Room 1", day: "today", isToday: true },
                    { key: "T-2", summary: "Review", uri: "/t2", meta: "Thu 09:00", day: null, isToday: false }
                ], truncated: true, days: 90, available: true
            })
        });
        const calendar = await page.draw("ks-calendar", { days: 400, max: 400 });

        assert.deepEqual(["object", "workspace", "days", "max"].map((x) => page.requests[0].searchParams.get(x)), ["page-1", null, "90", "30"]);
        assert.deepEqual(calendar.querySelectorAll("li").map((x) => x.textContent), ["Standup <i>todayMon 09:00 · Room 1", "ReviewThu 09:00"]);
        assert.equal(calendar.querySelector("a").attributes.href, "/t1");
        assert.match(calendar.children.at(-1).textContent, /2/);
        assert.deepEqual([...page.missing], []);
    }
});

test("the calendar tells an empty horizon from a calendar that is not available", async () => {
    let answer = { items: [], days: 14, available: true };
    const page = load({ scripts, answer: () => answer });

    assert.match((await page.draw("ks-calendar", { workspace: "TEAM" })).textContent, /14/);
    assert.deepEqual(["workspace", "object", "days", "max"].map((x) => page.requests[0].searchParams.get(x)), ["TEAM", null, "14", "8"]);

    answer = { items: [], days: 14, available: false };
    assert.equal((await page.draw("ks-calendar", { workspace: "OPS" })).textContent, page.texts["kleenestar.calendar:editor.addon.calendar.unavailable"]);

    answer = { status: 500 };
    assert.equal((await page.draw("ks-calendar", { workspace: "X" })).textContent, page.texts["kleenestar.core:editor.addon.error"]);

    const unsaved = load({ scripts, page: null });
    assert.equal((await unsaved.draw("ks-calendar")).textContent, unsaved.texts["kleenestar.calendar:editor.addon.calendar.unsaved"]);
    assert.equal(unsaved.requests.length, 0);
});

test("a filter selects the entries, and why it cannot be read is told", async () => {
    let answer = { items: [], days: 14, available: true };
    const page = load({ scripts, answer: () => answer });
    const definition = page.addons.get("ks-calendar");

    assert.equal(definition.properties.find((x) => x.name === "wql").default, "");
    assert.deepEqual(JSON.parse(JSON.stringify(definition.upgrade({ workspace: "TEAM", days: "7" }))), { days: "7", wql: 'Workspace.Key = "TEAM"' });

    await page.draw("ks-calendar", { wql: "isOpen()" });
    assert.deepEqual(["workspace", "wql", "object"].map((x) => page.requests[0].searchParams.get(x)), [null, "isOpen()", null]);

    answer = { status: 400, error: "A value is expected." };
    assert.equal((await page.draw("ks-calendar", { wql: "Key =" })).textContent, "A value is expected.");
    assert.deepEqual([...page.missing], []);
});

test("the calendar as tiles shows every entry with the leaf of its day", async () => {
    const page = load({
        scripts,
        answer: () => ({
            items: [
                { key: "T-1", summary: "Standup", uri: "/t1", meta: "Mon, 3/4/2030 09:00", day: "today", isToday: true, date: { weekday: "Mon", day: "4", month: "Mar" } },
                { key: "T-2", summary: "Review", uri: "/t2", meta: "Thu, 3/7/2030 09:00", day: null, isToday: false, date: { weekday: "Thu", day: "7", month: "Mar" } }
            ], truncated: false, days: 14, available: true
        })
    });
    const calendar = await page.draw("ks-calendar", { layout: "tiles" });
    const [today, later] = calendar.querySelectorAll("li");

    assert.deepEqual(today.querySelector(".ks-addon-tile-leaf").children.map((x) => x.textContent), ["Mar", "4", "Mon"]);
    assert.equal(today.querySelector(".ks-addon-tile-leaf").attributes["aria-hidden"], "true");
    assert.ok(today.querySelector(".ks-addon-tile-leaf-today") && !later.querySelector(".ks-addon-tile-leaf-today"));
    assert.equal(today.querySelector(".ks-co-chip").textContent, "today");
    assert.equal(later.querySelectorAll(".ks-co-chip").length, 0);
    assert.equal(later.querySelector(".ks-addon-tile-text").textContent, "Thu, 3/7/2030 09:00");
    assert.deepEqual([...page.missing], []);
});
