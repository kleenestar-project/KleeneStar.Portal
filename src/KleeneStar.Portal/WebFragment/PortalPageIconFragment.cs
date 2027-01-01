using KleeneStar.Core.WebFragment;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using System;
using System.Linq;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebCore.WebIcon;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Portal.WebFragment
{
    /// <summary>
    /// Names the icon of every portal page for the dialog that loads it; the behaviour is the
    /// core's <see cref="PageIconFragmentBase"/>. A fragment is registered per application, so
    /// the core's own does not reach the portal.
    /// </summary>
    [Section<SectionBodyPreferences>]
    [Scope<IScopePortal>]
    [Cache]
    public sealed class PortalPageIconFragment : PageIconFragmentBase
    {
        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The context of the fragment.</param>
        public PortalPageIconFragment(IFragmentContext fragmentContext)
            : base(fragmentContext)
        {
        }

        /// <summary>
        /// Returns the icon of the page. The page of a request type or of one of its templates
        /// shows the icon the type or the template carries in the catalog, so the dialog keeps
        /// the picture of the tile that opened it.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <returns>The icon, or <c>null</c> when the page has none.</returns>
        protected override IIcon GetIcon(IRenderControlContext renderContext)
        {
            var typeKey = renderContext?.Request?.GetParameter<RequestTypeKeyParameter>()?.Value;

            if (string.IsNullOrWhiteSpace(typeKey) || PortalHub.PortalManager.GetRequestType(typeKey) is not { } requestType)
            {
                return base.GetIcon(renderContext);
            }

            var templateKey = renderContext.Request.GetParameter<TemplateKeyParameter>()?.Value;
            var template = string.IsNullOrWhiteSpace(templateKey)
                ? null
                : requestType.Templates.FirstOrDefault(x => string.Equals(x.Key, templateKey, StringComparison.OrdinalIgnoreCase));

            return template?.Icon ?? requestType.Icon ?? base.GetIcon(renderContext);
        }
    }
}
