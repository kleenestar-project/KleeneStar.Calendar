using KleeneStar.Calendar.WebAppointment;
using KleeneStar.Calendar.WebDashboard;
using KleeneStar.Core.WebDashboard;
using KleeneStar.Core.WebPermission;
using KleeneStar.Model.Entities;
using AppointmentEntity = KleeneStar.Model.Entities.Appointment;
using ObjectEntity = KleeneStar.Model.Entities.Object;

namespace KleeneStar.Calendar.Test.WebAppointment
{
    /// <summary>
    /// Tests what the editor add-on <c>ks-calendar</c> shows (<see cref="EditorUpcoming"/>): the entries within
    /// the days ahead, as many as asked for, nothing the reader may not see, and the same as the
    /// dashboard widget.
    /// </summary>
    [Collection("NonParallelTests")]
    public class UnitTestEditorUpcoming
    {
        private static readonly Guid WorkspaceId = Guid.Parse("CA1E0000-0000-4000-8000-000000000001");
        private static readonly Guid ClassId = Guid.Parse("CA1E0000-0000-4000-8000-000000000003");
        private static readonly Guid LevelId = Guid.Parse("CA1E0000-0000-4000-8000-000000000004");

        private static readonly Guid ReaderId = Guid.Parse("CA1E0000-0000-4000-8000-000000000005");

        private static readonly DateTime Monday = new(2030, 3, 4, 9, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Seeds a workspace with an appointment class that has a security level nobody belongs to.
        /// </summary>
        /// <param name="database">The per-test in-memory database name.</param>
        /// <returns>The workspace.</returns>
        private static Workspace Seed(string database)
        {
            CalendarHubFixture.Initialize(database);

            using var db = CalendarHubFixture.CreateDbContext(database);

            var workspace = new Workspace { Id = WorkspaceId, Key = "TEAM", Name = "Team", State = WorkspaceState.Active };

            db.Workspaces.Add(workspace);
            db.Classes.Add(new Class { Id = ClassId, Name = "Meeting", WorkspaceId = WorkspaceId, Kind = ObjectKind.Appointment });
            db.SecurityLevels.Add(new SecurityLevel { Id = LevelId, Name = "Closed", ClassId = ClassId });
            db.SaveChanges();

            return workspace;
        }

        /// <summary>
        /// Creates an appointment of an hour.
        /// </summary>
        private static void Appointment(string database, string summary, DateTime start, Guid? level = null, Guid? workspaceId = null, Guid? classId = null)
        {
            var id = Guid.NewGuid();

            using (var db = CalendarHubFixture.CreateDbContext(database))
            {
                db.Objects.Add(new ObjectEntity(id)
                {
                    Key = "T-" + summary,
                    Summary = summary,
                    WorkspaceId = workspaceId ?? WorkspaceId,
                    ClassId = classId ?? ClassId,
                    Kind = ObjectKind.Appointment,
                    SecurityLevelId = level
                });
                db.SaveChanges();
            }

            using (CoreHub.SecurityLevelManager.BeginUnrestricted())
            {
                CalendarHub.AppointmentManager.SaveSchedule(new AppointmentEntity
                {
                    ObjectId = id,
                    Start = start,
                    End = start.AddHours(1),
                    TimeZone = "UTC"
                }, Guid.Empty);
            }
        }

        /// <summary>
        /// Reads the add-on an hour before the first appointment of the tests.
        /// </summary>
        private static EditorUpcomingResult Read(Workspace workspace, int days = 14, int count = 8)
        {
            return EditorUpcoming.Read(workspace, days, count, null, Monday.AddHours(-1), x => "/" + x.Key);
        }

        /// <summary>
        /// Tests that the days ahead bound the entries, at most ninety, and that the entries carry
        /// their time, their day and their address.
        /// </summary>
        [Fact]
        public void Horizon()
        {
            const string Database = "EditorUpcomingHorizon";
            var workspace = Seed(Database);

            Appointment(Database, "Later", Monday.AddDays(60));
            Appointment(Database, "Next", Monday.AddDays(1));
            Appointment(Database, "Now", Monday);
            Appointment(Database, "Past", Monday.AddDays(-1));
            Appointment(Database, "Far", Monday.AddDays(120));

            Assert.Equal(["Now", "Next"], Read(workspace).Items.Select(x => x.Summary));
            Assert.Equal(["Now"], Read(workspace, 1).Items.Select(x => x.Summary));

            var result = Read(workspace, 5000);

            Assert.Equal(["Now", "Next", "Later"], result.Items.Select(x => x.Summary));
            Assert.Equal(90, result.Days);
            Assert.Equal([true, false, false], result.Items.Select(x => x.IsToday));
            Assert.Equal([true, true, false], result.Items.Select(x => x.Day is not null));
            Assert.Equal("/T-Now", result.Items[0].Uri);
            Assert.Equal(["4", "5", "3"], result.Items.Select(x => x.Date.Day));
            Assert.All(result.Items, x => Assert.False(string.IsNullOrWhiteSpace(x.Date.Month) || string.IsNullOrWhiteSpace(x.Date.Weekday)));
            Assert.All(result.Items, x => Assert.NotEmpty(x.Meta));
            Assert.False(result.Truncated);
        }

        /// <summary>
        /// Tests that the number of entries is bounded, the soonest staying, and that the answer
        /// says there are more.
        /// </summary>
        [Fact]
        public void Limit()
        {
            const string Database = "EditorUpcomingLimit";
            var workspace = Seed(Database);

            foreach (var hour in Enumerable.Range(0, 35).Reverse())
            {
                Appointment(Database, hour.ToString("00"), Monday.AddHours(hour));
            }

            var result = Read(workspace, count: 3);

            Assert.Equal(["00", "01", "02"], result.Items.Select(x => x.Summary));
            Assert.True(result.Truncated);
            Assert.Equal(30, Read(workspace, count: 500).Items.Count);
            Assert.Single(Read(workspace, count: 0).Items);
        }

        /// <summary>
        /// Tests that a calendar without coming entries is available and empty, and that a
        /// workspace that does not exist is neither an error nor a calendar.
        /// </summary>
        [Fact]
        public void Empty()
        {
            const string Database = "EditorUpcomingEmpty";
            var workspace = Seed(Database);

            Appointment(Database, "Past", Monday.AddDays(-3));

            var result = Read(workspace);

            Assert.Empty(result.Items);
            Assert.True(result.Available);
            Assert.False(result.Truncated);
            Assert.False(Read(null).Available);
        }

        /// <summary>
        /// Tests that an appointment of a security level the reader does not belong to is neither
        /// shown nor hinted at, and that a workspace closed to the reader answers like one that does
        /// not exist.
        /// </summary>
        [Fact]
        public void Permission()
        {
            const string Database = "EditorUpcomingPermission";
            var workspace = Seed(Database);

            Appointment(Database, "Open", Monday);
            Appointment(Database, "Secret", Monday.AddHours(2), LevelId);

            var result = Read(workspace, count: 1);

            Assert.Equal(["Open"], result.Items.Select(x => x.Summary));
            Assert.False(result.Truncated);

            using (var db = CalendarHubFixture.CreateDbContext(Database))
            {
                // one grant closes the workspace to everybody it does not name
                db.PermissionAssignments.Add(new PermissionAssignment(Guid.NewGuid())
                {
                    Scope = PermissionScope.Workspace,
                    ScopeId = WorkspaceId.ToString(),
                    IdentityId = Guid.NewGuid(),
                    Policy = "workspace_view_policy"
                });
                db.Identities.Add(new Identity { Id = ReaderId, Name = "Reader", UserName = "reader", Email = "reader@example.com", PasswordHash = "x" });
                db.SaveChanges();
            }

            using var identity = CoreHub.SessionManager.BeginIdentity(ReaderId);

            var closed = Read(workspace);
            var missing = Read(null);

            Assert.Empty(closed.Items);
            Assert.False(closed.Available);
            Assert.Equal((missing.Available, missing.Truncated, missing.Days), (closed.Available, closed.Truncated, closed.Days));
        }

        /// <summary>
        /// Tests that a filter selects among the coming entries of the calendars of its objects:
        /// the number is cut after it, a layer shows none twice, its order is not regarded, and it
        /// reveals nothing the reader may not see.
        /// </summary>
        [Fact]
        public void Filter()
        {
            const string Database = "EditorUpcomingFilter";
            var other = Guid.Parse("CA1E0000-0000-4000-8000-000000000011");
            var otherClass = Guid.Parse("CA1E0000-0000-4000-8000-000000000013");

            Seed(Database);

            using (var db = CalendarHubFixture.CreateDbContext(Database))
            {
                db.Workspaces.Add(new Workspace { Id = other, Key = "OPS", Name = "Operations", State = WorkspaceState.Active });
                db.Classes.Add(new Class { Id = otherClass, Name = "Duty", WorkspaceId = other, Kind = ObjectKind.Appointment });
                db.AppointmentCalendarSources.Add(new AppointmentCalendarSource { Id = Guid.NewGuid(), WorkspaceId = other, Kind = AppointmentCalendarSource.WorkspaceKind, SourceWorkspaceId = WorkspaceId, Enabled = true, Name = "Team" });
                db.SaveChanges();
            }

            Appointment(Database, "Standup one", Monday);
            Appointment(Database, "Review", Monday.AddHours(2));
            Appointment(Database, "Standup two", Monday.AddDays(1));
            Appointment(Database, "Standup secret", Monday.AddDays(1), LevelId);
            Appointment(Database, "Standup late", Monday.AddDays(40));
            Appointment(Database, "Duty", Monday.AddHours(1), workspaceId: other, classId: otherClass);

            Assert.Equal(["Standup one", "Standup two"], Select("Summary ~ \"standup\" order by Summary desc"));
            Assert.Equal(["Standup one"], Select("Summary ~ \"standup\"", 1));
            Assert.Equal(["Standup one", "Duty", "Review", "Standup two"], Select("Kind = \"appointment\""));
            Assert.Equal(["Duty"], Select("Workspace.Key = \"OPS\""));
            Assert.Equal(["Standup one", "Review", "Standup two"], Select("Workspace.Key = \"TEAM\" take 1"));
            Assert.Empty(Select("Summary = \"nothing like that\""));
            Assert.Empty(Select("Summary ="));

            var result = EditorUpcoming.Read("Summary ~ \"standup\"", 14, 1, null, Monday.AddHours(-1), x => "/" + x.Key);

            Assert.True(result.Available);
            Assert.True(result.Truncated);
        }

        /// <summary>
        /// Returns the summaries of the entries a filter selects.
        /// </summary>
        private static IEnumerable<string> Select(string wql, int count = 8)
        {
            return EditorUpcoming.Read(wql, 14, count, null, Monday.AddHours(-1), x => "/" + x.Key).Items.Select(x => x.Summary);
        }

        /// <summary>
        /// Tests that the add-on and the dashboard widget show the same entries in the same order.
        /// </summary>
        [Fact]
        public void MatchesTheWidget()
        {
            const string Database = "EditorUpcomingWidget";
            var workspace = Seed(Database);

            Appointment(Database, "C", Monday.AddDays(3));
            Appointment(Database, "A", Monday);
            Appointment(Database, "B", Monday.AddDays(1));
            Appointment(Database, "Secret", Monday.AddHours(1), LevelId);

            var widget = new UpcomingAppointmentsWidget().Load(new DashboardWidgetContext
            {
                Workspaces = [workspace],
                Kind = ObjectKind.Issue,
                Now = Monday.AddHours(-1),
                Link = x => "/" + x.Key,
                Settings = new Dictionary<string, string>()
            });
            var addon = Read(workspace);

            Assert.Equal(["A", "B", "C"], addon.Items.Select(x => x.Summary));
            Assert.Equal(widget.Items.Select(x => (x.Title, x.Uri, x.Meta, x.Badge)), addon.Items.Select(x => (x.Summary, x.Uri, x.Meta, x.Day)));
        }
    }
}
