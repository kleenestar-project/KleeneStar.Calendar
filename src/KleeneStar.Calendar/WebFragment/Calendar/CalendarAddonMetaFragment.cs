using KleeneStar.Core;
using WebExpress.WebApp.WebScope;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebUI.WebFragment;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Calendar.WebFragment.Calendar
{
    /// <summary>
    /// Tells the editor add-on <c>ks-calendar</c> (<c>Assets/js/editor/addons/calendar.js</c>) where to read
    /// the coming entries: the address of <c>/api/1/editor/upcoming</c> in
    /// <c>&lt;meta name="kleenestar.calendar.upcoming"&gt;</c>. The fragment itself renders nothing.
    /// </summary>
    /// <remarks>
    /// On every page, as the core names the addresses of its add-ons
    /// (<c>EditorAddonMetaFragment</c>): a document is read and edited on all of them.
    /// </remarks>
    [Section<SectionContentPrimary>]
    [Scope<IScopeGeneral>]
    [Scope<IScopeAdmin>]
    [Cache]
    public sealed class CalendarAddonMetaFragment : FragmentControlPanel
    {
        /// <summary>
        /// The name of the meta element carrying the address.
        /// </summary>
        public const string MetaName = "kleenestar.calendar.upcoming";

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The context of the fragment.</param>
        public CalendarAddonMetaFragment(IFragmentContext fragmentContext)
            : base(fragmentContext)
        {
        }

        /// <summary>
        /// Writes the meta element and renders nothing.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>Always <see langword="null"/>.</returns>
        public override IHtmlNode Render(IRenderControlContext renderContext, IVisualTreeControl visualTree)
        {
            var uri = CoreHub.GetUri<global::KleeneStar.Calendar.WWW.Api._1_.Editor.Upcoming>()?.ToString();

            if (!string.IsNullOrEmpty(uri))
            {
                visualTree?.AddMeta(MetaName, uri);
            }

            return null;
        }
    }
}
