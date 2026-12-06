using KleeneStar.Calendar.WebDashboard;
using KleeneStar.Core.WebDashboard;
using KleeneStar.Model.Entities;
using AppointmentEntity = KleeneStar.Model.Entities.Appointment;
using ObjectEntity = KleeneStar.Model.Entities.Object;

namespace KleeneStar.Calendar.Test.WebDashboard
{
    /// <summary>
    /// Tests the dashboard widget of the coming appointments
    /// (<see cref="UpcomingAppointmentsWidget"/>): it lists the coming entries of the board's
    /// workspaces within the horizon, the soonest first, and marks those of today.
    /// </summary>
    [Collection("NonParallelTests")]
    public class UnitTestUpcomingAppointmentsWidget
    {
        private static readonly Guid WorkspaceId = Guid.Parse("CA1F0000-0000-4000-8000-000000000001");
        private static readonly Guid OtherWorkspaceId = Guid.Parse("CA1F0000-0000-4000-8000-000000000002");
        private static readonly Guid ClassId = Guid.Parse("CA1F0000-0000-4000-8000-000000000003");
        private static readonly Guid OtherClassId = Guid.Parse("CA1F0000-0000-4000-8000-000000000004");

        private static readonly DateTime Monday = new(2030, 3, 4, 9, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Seeds two workspaces with an appointment class each.
        /// </summary>
        /// <param name="database">The per-test in-memory database name.</param>
        /// <returns>The workspace the board stands for.</returns>
        private static Workspace Seed(string database)
        {
            CalendarHubFixture.Initialize(database);

            using var db = CalendarHubFixture.CreateDbContext(database);

            var workspace = new Workspace { Id = WorkspaceId, Key = "TEAM", Name = "Team", State = WorkspaceState.Active };

            db.Workspaces.Add(workspace);
            db.Workspaces.Add(new Workspace { Id = OtherWorkspaceId, Key = "OPS", Name = "Operations", State = WorkspaceState.Active });
            db.Classes.Add(new Class { Id = ClassId, Name = "Meeting", WorkspaceId = WorkspaceId, Kind = ObjectKind.Appointment });
            db.Classes.Add(new Class { Id = OtherClassId, Name = "Meeting", WorkspaceId = OtherWorkspaceId, Kind = ObjectKind.Appointment });
            db.SaveChanges();

            return workspace;
        }

        /// <summary>
        /// Creates an appointment of an hour.
        /// </summary>
        private static void Appointment(string database, Guid workspaceId, string summary, DateTime start)
        {
            var id = Guid.NewGuid();

            using (var db = CalendarHubFixture.CreateDbContext(database))
            {
                db.Objects.Add(new ObjectEntity(id)
                {
                    Key = "T-" + Random.Shared.Next(1000, 99999),
                    Summary = summary,
                    WorkspaceId = workspaceId,
                    ClassId = workspaceId == WorkspaceId ? ClassId : OtherClassId,
                    Kind = ObjectKind.Appointment
                });
                db.SaveChanges();
            }

            CalendarHub.AppointmentManager.SaveSchedule(new AppointmentEntity
            {
                ObjectId = id,
                Start = start,
                End = start.AddHours(1),
                TimeZone = "UTC"
            }, Guid.Empty);
        }

        /// <summary>
        /// The coming appointments of the workspace within the horizon are listed, the soonest
        /// first; those of today carry a chip, those of another workspace or past the horizon
        /// are left out.
        /// </summary>
        [Fact]
        public void ListsTheComingAppointmentsOfTheBoard()
        {
            // arrange
            var database = nameof(ListsTheComingAppointmentsOfTheBoard);
            var workspace = Seed(database);
            Appointment(database, WorkspaceId, "Review", Monday.AddDays(2));
            Appointment(database, WorkspaceId, "Standup", Monday);
            Appointment(database, WorkspaceId, "Retro", Monday.AddDays(30));
            Appointment(database, OtherWorkspaceId, "Release", Monday.AddDays(1));

            var context = new DashboardWidgetContext
            {
                Workspaces = [workspace],
                Kind = ObjectKind.Issue,
                Now = Monday.AddHours(-1),
                Link = x => "/" + x.Key,
                Settings = new Dictionary<string, string> { ["days"] = "7" }
            };

            // act
            var data = new UpcomingAppointmentsWidget().Load(context);

            // validation
            Assert.Equal(DashboardWidgetData.ListShape, data.Shape);
            Assert.Equal(["Standup", "Review"], data.Items.Select(x => x.Title));
            Assert.NotNull(data.Items[0].Badge);
            Assert.Null(data.Items[1].Badge);
        }
    }
}
