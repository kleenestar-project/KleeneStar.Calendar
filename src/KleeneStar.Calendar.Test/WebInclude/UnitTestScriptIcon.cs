using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using WebExpress.WebUI.WebIcon;
using Xunit;

namespace KleeneStar.Calendar.Test.WebInclude
{
    /// <summary>
    /// Tests that the scripts name icons the icon set has. A name it does not have is no error in the
    /// browser: the icon is drawn as a filled square.
    /// </summary>
    public class UnitTestScriptIcon
    {
        /// <summary>
        /// Tests the icons the add-ons of the editor are offered with.
        /// </summary>
        [Fact]
        public void EditorAddons()
        {
            var known = Regex.Matches(Read(typeof(IconCalendar).Assembly, "webexpress.webui.icon.css").Single().Text, @"\.wx-icon-light-([a-z0-9-]+)")
                .Select(x => x.Groups[1].Value)
                .ToHashSet();

            var used = Read(typeof(global::KleeneStar.Calendar.CalendarHub).Assembly, ".js")
                .Where(x => x.Name.Contains("addons"))
                .SelectMany(x => Regex.Matches(x.Text, @"\bicon: ""([^""]+)""").Select(y => (x.Name, Icon: y.Groups[1].Value)))
                .ToList();

            Assert.NotEmpty(used);
            Assert.DoesNotContain(used, x => !known.Contains(x.Icon));
        }

        /// <summary>
        /// Reads the embedded files whose names end as given.
        /// </summary>
        /// <param name="assembly">The assembly holding the files.</param>
        /// <param name="ending">The end of the names.</param>
        /// <returns>The names and the texts.</returns>
        private static (string Name, string Text)[] Read(Assembly assembly, string ending)
        {
            return
            [
                .. assembly.GetManifestResourceNames().Where(x => x.EndsWith(ending)).Select(x =>
                {
                    using var reader = new StreamReader(assembly.GetManifestResourceStream(x));

                    return (x, reader.ReadToEnd());
                })
            ];
        }
    }
}
