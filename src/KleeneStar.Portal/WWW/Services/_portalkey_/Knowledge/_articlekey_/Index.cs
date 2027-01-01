using KleeneStar.Core;
using KleeneStar.Portal.WebAttribute;
using KleeneStar.Portal.WebControl;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebPage;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using System;
using WebExpress.WebApp.WebControl;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Portal.WWW.Services._portalkey_.Knowledge._articlekey_
{
    /// <summary>
    /// The reading view of an article: title, text and when it was changed, with a like and a way to
    /// tell others. Comments, labels, properties and every way to edit stay in KleeneStar.
    /// </summary>
    [WebIcon<IconBookOpen>]
    [Title("kleenestar.portal:knowledge.article.title")]
    [ArticleKeySegment]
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
        /// Builds the page.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        public void Process(IRenderContext renderContext, VisualTreePortal visualTree)
        {
            var portalKey = renderContext.Request.GetParameter<PortalKeyParameter>()?.Value;
            var article = _portalManager.GetKnowledgeArticle(portalKey, renderContext.Request.GetParameter<ArticleKeyParameter>()?.Value);
            var panel = visualTree.Content.MainPanel;

            // one that is not published, not for this reader or not of this portal does not exist here
            if (article is null)
            {
                visualTree.Title = "kleenestar.portal:knowledge.article.not-found";
                panel.AddPrimary(new ControlText() { Text = _ => "kleenestar.portal:knowledge.article.not-found" });
                return;
            }

            var parameter = new PortalKeyParameter(article.PortalKey);
            var overview = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Services._portalkey_.Knowledge.Index>()?.BindParameters(parameter);
            var portal = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Services._portalkey_.Index>()?.BindParameters(parameter);
            var share = PortalHub.GetUri<global::KleeneStar.Portal.WWW.Services._portalkey_.Knowledge._articlekey_.Share.Index>()
                ?.BindParameters(parameter)
                ?.BindParameters(new ArticleKeyParameter(article.Key));
            var readerId = CoreHub.SessionManager.GetCurrentIdentityId(renderContext.Request);
            var content = KnowledgeLinks.Resolve(_portalManager, article.PortalKey, article.Content);
            var updated = KnowledgeLinks.Updated(article, renderContext.Request.Culture);

            visualTree.Title = article.Title;
            panel.Headline.Title = article.Title;
            panel.Headline.AddPrologue(new ControlButtonLink("portal-article-overview")
            {
                Text = _ => "kleenestar.portal:knowledge.title",
                Icon = _ => new IconArrowLeft(),
                BackgroundColor = _ => new PropertyColorButton(TypeColorButton.Secondary),
                Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.Two),
                Outline = _ => true,
                Uri = _ => overview
            });

            // a visitor neither likes nor shares: both are done in somebody's name
            if (readerId != Guid.Empty)
            {
                panel.Headline.AddSecondary(new ControlButton("portal-article-share")
                {
                    Text = _ => "kleenestar.portal:share.submit",
                    Icon = _ => new IconShareNodes(),
                    BackgroundColor = _ => new PropertyColorButton(TypeColorButton.Secondary),
                    Outline = _ => true,
                    PrimaryAction = _ => new ActionModal("modal-form", share)
                });
            }

            panel.AddPrimary
            (
                new ControlText()
                {
                    Text = _ => updated,
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary),
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Three, PropertySpacing.Space.None)
                },
                new ControlContent("portal-article-content")
                {
                    Content = _ => content,
                    Format = _ => TypeFormatContent.RichText,
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Four, PropertySpacing.Space.None)
                },
                new ControlFlex
                (
                    "portal-article-foot",
                    new ControlLink("portal-article-request")
                    {
                        Text = _ => "kleenestar.portal:knowledge.article.request",
                        Icon = _ => new IconPlus(),
                        Uri = _ => portal
                    },
                    new ControlLike("portal-article-like")
                    {
                        Value = _ => CoreHub.ObjectManager.GetLikeCount(article.Id),
                        Active = _ => CoreHub.ObjectManager.IsLiked(readerId, article.Id),
                        Label = _ => "kleenestar.portal:knowledge.likes",
                        Uri = _ => KnowledgeLinks.Like(readerId),
                        Payload = _ => KnowledgeLinks.LikePayload(article)
                    }
                )
                {
                    Layout = _ => TypeLayoutFlex.Default,
                    Align = _ => TypeAlignFlex.Center,
                    Justify = _ => TypeJustifiedFlex.Between,
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Four, PropertySpacing.Space.None)
                }
            );
        }
    }
}
