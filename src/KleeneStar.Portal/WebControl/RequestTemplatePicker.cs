using WebExpress.WebApp.WebControl;
using WebExpress.WebApp.WebData;
using WebExpress.WebCore.WebUri;
using WebExpress.WebUI.WebControl;

namespace KleeneStar.Portal
{
    /// <summary>
    /// The choice of a new request: a search box over the cards of the templates.
    /// </summary>
    internal static class RequestTemplatePicker
    {
        /// <summary>
        /// Creates the picker.
        /// </summary>
        /// <param name="requestTypeKey">The request type to offer, or <see langword="null"/>
        /// for all of them.</param>
        /// <returns>The picker.</returns>
        public static ControlPanel Create(string requestTypeKey = null, string portalKey = null)
        {
            var endpoint = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.RequestTemplates.Index>();

            if (!string.IsNullOrWhiteSpace(requestTypeKey))
            {
                endpoint = endpoint?.Add(new UriQuery("type", requestTypeKey));
            }

            if (!string.IsNullOrWhiteSpace(portalKey))
            {
                endpoint = endpoint?.Add(new UriQuery("portal", portalKey));
            }

            // the id is what the dialog of the home page takes over from the request type's page
            var picker = new ControlPanel("portal-type-picker");

            picker.Add
            (
                new ControlSearch("portal-template-search")
                {
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Three, PropertySpacing.Space.None)
                },
                new ControlDataTile("portal-template-tiles")
                {
                    ServiceFactory = _ => DataServiceDescriptor.Data(endpoint?.ToString()),
                    Bind = _ => new Binding().Add(new BindSearch() { Source = "portal-template-search" })
                }
            );

            return picker;
        }
    }
}
