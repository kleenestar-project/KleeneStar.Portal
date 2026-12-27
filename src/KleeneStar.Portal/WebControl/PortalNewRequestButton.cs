using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WebControl
{
    /// <summary>
    /// The button of a page for a new request. It opens the create wizard in the dialog of
    /// the header's create button, so it carries no address of its own: with one the
    /// browser would follow it and the page would replace the dialog.
    /// </summary>
    public static class PortalNewRequestButton
    {
        /// <summary>
        /// Creates the button.
        /// </summary>
        /// <param name="id">The id of the control.</param>
        /// <param name="text">The i18n key of the label.</param>
        /// <returns>The button.</returns>
        public static ControlButton Create(string id, string text)
        {
            return new ControlButton(id)
            {
                Text = _ => text,
                Icon = _ => new IconPlus(),
                BackgroundColor = _ => new PropertyColorButton(TypeColorButton.Primary),
                PrimaryAction = _ => new ActionModal
                (
                    "modal-form",
                    PortalHub.GetUri<global::KleeneStar.Portal.WWW.NewRequest.Index>(),
                    TypeModalSize.ExtraLarge
                )
            };
        }
    }
}
