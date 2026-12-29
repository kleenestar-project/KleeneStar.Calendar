using KleeneStar.Core;
using KleeneStar.Core.WebContent;
using KleeneStar.Core.WebManager;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Model.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using WebExpress.WebCore.WebMessage;
using ObjectEntity = KleeneStar.Model.Entities.Object;

namespace KleeneStar.Calendar.WebAppointment
{
    /// <summary>
    /// Lets an appointment be planned by a caller that has no dialog, such as the MCP server,
    /// under the rules of the dialog: the caller attends, a participant who is busy is told
    /// about, and a resource booked twice is refused unless it is booked anyway.
    /// </summary>
    public sealed class AppointmentCreator : IObjectKindCreator
    {
        private const string Start = "start";
        private const string End = "end";
        private const string Zone = "timeZone";
        private const string Location = "location";
        private const string Recurrence = "recurrence";
        private const string Participants = "participants";
        private const string Guests = "guests";
        private const string Resources = "resources";
        private const string IgnoreConflicts = "ignoreConflicts";

        /// <summary>
        /// Gets the persisted kind key of appointments.
        /// </summary>
        public string Kind => ObjectKind.Appointment;

        /// <summary>
        /// Gets what is created.
        /// </summary>
        public string Description => "Plans an appointment in the calendar of a workspace, a single one or a series. The caller organizes and attends it. "
            + "The answer names participants who are busy at the time.";

        /// <summary>
        /// Gets the arguments an appointment takes: its time, place, series, participants and
        /// resources.
        /// </summary>
        public IReadOnlyList<ObjectArgument> Arguments { get; } =
        [
            new(Start, ObjectArgumentType.Text, $"The start: {ObjectArgumentTime.Notation}. A day alone (2027-01-15) plans whole days.", true),
            new(End, ObjectArgumentType.Text, "The end, written like the start; for whole days the last day. Without it the appointment lasts an hour, or the one day."),
            new(Zone, ObjectArgumentType.Text, "The time zone of the times, in which a series repeats, for example Europe/Berlin. The caller's own when left out."),
            new(Location, ObjectArgumentType.Text, "The place."),
            new(Recurrence, ObjectArgumentType.Text, "The rule of a series after RFC 5545, for example FREQ=WEEKLY;BYDAY=MO;COUNT=10."),
            new(Participants, ObjectArgumentType.List, "The accounts to invite besides the caller, by name, user name or e-mail address."),
            new(Guests, ObjectArgumentType.List, "People without an account, each a name, an e-mail address or 'Name <address>'. They are listed; no invitation is sent."),
            new(Resources, ObjectArgumentType.List, "The keys of the assets to book, for example a room."),
            new(IgnoreConflicts, ObjectArgumentType.Flag, "Books the resources although they are taken at the time. Ask the user first.")
        ];

        /// <summary>
        /// Checks the time, the people and the resources, and what they collide with.
        /// </summary>
        /// <param name="arguments">The arguments.</param>
        /// <param name="request">The request.</param>
        /// <param name="identityId">Who plans the appointment.</param>
        /// <returns>What writes the schedule, the participants and the bookings.</returns>
        /// <exception cref="ObjectWriteException">An argument is refused.</exception>
        public Func<ObjectEntity, object> Prepare(IObjectArguments arguments, IRequest request, Guid identityId)
        {
            var zone = ObjectArgumentTime.Zone(arguments, Zone, CalendarHub.AppointmentManager.GetDisplayZone(identityId));
            var draft = new AppointmentDraft
            {
                TimeZone = zone.Id,
                Location = arguments.Text(Location),
                Recurrence = ReadRecurrence(arguments.Text(Recurrence)),
                IgnoreConflicts = arguments.Flag(IgnoreConflicts)
            };

            ReadTime(arguments, zone, draft);
            ReadPeople(arguments, identityId, draft);

            var resources = arguments.List(Resources).Select(Resource).ToList();

            draft.ResourceIds.AddRange(resources.Select(x => x.Id));

            var conflicts = AppointmentPlanning.Conflicts(draft, null);
            var taken = conflicts.Where(x => x.Kind == AppointmentConflictKind.Resource).Take(5).ToList();

            if (taken.Count > 0 && !draft.IgnoreConflicts)
            {
                throw new ObjectWriteException("Already booked: "
                    + string.Join("; ", taken.Select(x => $"'{x.SubjectName}' {Write(x.Start, zone, x.AllDay, false)} to {Write(x.End, zone, x.AllDay, true)}"))
                    + $". Choose another time or resource, or set '{IgnoreConflicts}' to book it anyway.");
            }

            return entity =>
            {
                AppointmentPlanning.Schedule(entity, draft, identityId);

                return new
                {
                    start = Write(draft.Start, zone, draft.AllDay, false),
                    end = Write(draft.End, zone, draft.AllDay, true),
                    timeZone = zone.Id,
                    location = draft.Location,
                    recurrence = draft.Recurrence,
                    participants = CalendarHub.AppointmentManager.GetParticipants(entity.Id).Select(x => x.Name).ToList(),
                    resources = resources.Select(x => x.Key).ToList(),
                    conflicts = conflicts.Select(x => new
                    {
                        subject = x.SubjectName,
                        start = Write(x.Start, zone, x.AllDay, false),
                        end = Write(x.End, zone, x.AllDay, true),
                        appointment = x.Other?.Key
                    }).ToList()
                };
            };
        }

        /// <summary>
        /// Reads the start and the end.
        /// </summary>
        /// <param name="arguments">The arguments.</param>
        /// <param name="zone">The zone of the times.</param>
        /// <param name="draft">Receives them.</param>
        private static void ReadTime(IObjectArguments arguments, TimeZoneInfo zone, AppointmentDraft draft)
        {
            DateTime Instant(DateTime value) => value.Kind == DateTimeKind.Utc ? value : AppointmentTime.ToUtc(value, zone);

            var start = ObjectArgumentTime.Read(arguments, Start) ?? throw new ObjectWriteException("A start is required.");
            var end = ObjectArgumentTime.Read(arguments, End);

            if (end is { } given && given.HasTime != start.HasTime)
            {
                throw new ObjectWriteException("Start and end have to be both days or both times.");
            }

            draft.AllDay = !start.HasTime;
            draft.Start = Instant(start.Value);
            draft.End = draft.AllDay
                ? Instant((end?.Value ?? start.Value).AddDays(1))
                : end is { } until ? Instant(until.Value) : draft.Start.AddHours(1);

            // the end of whole days is the midnight after them, so an equal one is before the start
            if (draft.End < draft.Start || (draft.AllDay && draft.End == draft.Start))
            {
                throw new ObjectWriteException("The end lies before the start.");
            }
        }

        /// <summary>
        /// Reads the rule of a series.
        /// </summary>
        /// <param name="text">The rule.</param>
        /// <returns>The rule as it is stored, or <see langword="null"/> for a single appointment.</returns>
        private static string ReadRecurrence(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            return RecurrenceRule.TryParse(text, out var rule, out var error)
                ? rule.ToString()
                : throw new ObjectWriteException($"The recurrence '{text}' is refused. {error}");
        }

        /// <summary>
        /// Reads whom the appointment invites. A member of a tenant reaches the colleagues of the
        /// own tenant only, as in the selection of the dialog.
        /// </summary>
        /// <param name="arguments">The arguments.</param>
        /// <param name="identityId">Who plans the appointment, and attends it.</param>
        /// <param name="draft">Receives the people.</param>
        private static void ReadPeople(IObjectArguments arguments, Guid identityId, AppointmentDraft draft)
        {
            var tenant = identityId == Guid.Empty ? null : CoreHub.IdentityManager.GetIdentity(identityId)?.TenantId;

            if (identityId != Guid.Empty)
            {
                draft.IdentityIds.Add(identityId);
            }

            foreach (var name in arguments.List(Participants))
            {
                var identity = Guid.TryParse(name, out var id) ? CoreHub.IdentityManager.GetIdentity(id) : IdentityResolver.Resolve(name);

                if (identity is not { State: IdentityState.Active } || (tenant is not null && identity.TenantId != tenant))
                {
                    throw new ObjectWriteException($"There is no active account '{name}'. Somebody without an account belongs into '{Guests}'.");
                }

                draft.IdentityIds.Add(identity.Id);
            }

            draft.Guests.AddRange(AppointmentForm.ParseGuests(string.Join('\n', arguments.List(Guests))));
        }

        /// <summary>
        /// Returns an asset the caller may see.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The asset.</returns>
        private static ObjectEntity Resource(string key)
        {
            var resource = ObjectMove.Resolve(key);

            return resource is { State: WorkspaceState.Active } && string.Equals(resource.Kind, ObjectKind.Asset, StringComparison.OrdinalIgnoreCase)
                ? resource
                : throw new ObjectWriteException($"There is no asset '{key}' to book.");
        }

        /// <summary>
        /// Writes a time the way the arguments take it.
        /// </summary>
        /// <param name="utc">The time in UTC.</param>
        /// <param name="zone">The zone.</param>
        /// <param name="allDay">Whether whole days are meant.</param>
        /// <param name="end">Whether it is an end, which for whole days is the midnight after the last one.</param>
        /// <returns>The text.</returns>
        private static string Write(DateTime utc, TimeZoneInfo zone, bool allDay, bool end)
        {
            var local = AppointmentTime.ToLocal(utc, zone);

            return allDay
                ? (end ? local.AddTicks(-1) : local).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : new DateTimeOffset(local, zone.GetUtcOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc))).ToString("yyyy-MM-dd'T'HH:mmzzz", CultureInfo.InvariantCulture);
        }
    }
}
