using KleeneStar.Core.WebPortal;
using KleeneStar.Portal.WebControl;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebPage;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebCore.WebUri;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WWW.Services._portalkey_.Knowledge._articlekey_.Share
{
    /// <summary>
    /// The dialog that tells others about an article. Offered are the people, groups and
    /// organizations a request can be shared with; addresses outside are not, since anybody who
    /// sees the portal may share.
    /// </summary>
    [WebIcon<IconShareNodes>]
    [Title("kleenestar.portal:knowledge.share.title")]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
        private readonly IPortalManager _portalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="portalManager">The portal manager.</param>
        public Index(IPortalManager portalManager)
        {
            _portalManager = portalManager;
        }

        /// <summary>
        /// Builds the dialog.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        public void Process(IRenderContext renderContext, VisualTreePortal visualTree)
        {
            var article = _portalManager.GetKnowledgeArticle
            (
                renderContext.Request.GetParameter<PortalKeyParameter>()?.Value,
                renderContext.Request.GetParameter<ArticleKeyParameter>()?.Value
            );
            var targets = _portalManager.GetShareTargets();
            var panel = visualTree.Content.MainPanel;

            visualTree.Title = "kleenestar.portal:knowledge.share.title";

            if (article is null || targets.Count == 0)
            {
                panel.AddPrimary(new ControlForm("portal-article-share-none").Add
                (
                    new ControlFormItemStaticText() { Text = _ => article is null ? "kleenestar.portal:knowledge.article.not-found" : "kleenestar.portal:share.no-colleagues" }
                ));
                return;
            }

            var address = KnowledgeLinks.Article(article.PortalKey, article.Key);
            var form = PortalDataForm.Create
            (
                "portal-article-share-form",
                PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Knowledge.Share>()
                    ?.Add(new UriQuery("portal", article.PortalKey), new UriQuery("article", article.Key))
                    ?.ToString()
            );

            form.Add(new PortalFormTitle("kleenestar.portal:knowledge.share.title"));
            form.Add(new ControlFormItemStaticText() { Text = _ => $"{article.Key} · {article.Title}" });
            form.Add(ShareTargetInput.Create("portal-article-share-identities", targets));
            form.Add(new ControlFormItemInputText("portal-article-share-message")
            {
                Name = _ => "message",
                Label = _ => "kleenestar.core:object.share.message.label",
                Help = _ => "kleenestar.core:object.share.message.help",
                Format = _ => TypeEditTextFormat.Multiline,
                MaxLength = _ => ObjectShareNotices.MaxMessage
            });

            if (ObjectShareNotices.CanMail)
            {
                form.Add(new ControlFormItemInputCheck("portal-article-share-mail")
                {
                    Name = _ => "mail",
                    Label = _ => "kleenestar.core:object.share.mail.label",
                    Help = _ => "kleenestar.core:object.share.mail.help",
                    Layout = _ => TypeLayoutCheck.Switch
                });
            }

            form.Add(new ControlFormItemStaticText()
            {
                Label = _ => "kleenestar.portal:knowledge.share.link",
                Text = _ => address?.ToString()
            });
            form.AddPrimaryButton(new ControlFormItemButtonSubmit() { Text = _ => "kleenestar.portal:share.submit", Icon = _ => new IconShareNodes() });

            panel.AddPrimary(form);
        }
    }
}
