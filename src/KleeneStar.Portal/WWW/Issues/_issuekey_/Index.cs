using KleeneStar.Portal.WebPage;
using KleeneStar.Core.WebPortal;
using KleeneStar.Core.WebControl;
using KleeneStar.Model.Entities;
using WebExpress.WebApp.WebControl;
using WebExpress.WebUI.WebIcon;
using KleeneStar.Portal.WebAttribute;
using KleeneStar.Portal.WebDomain;
using KleeneStar.Portal.WebIcon;
using KleeneStar.Portal.WebManager;
using KleeneStar.Portal.WebParameter;
using KleeneStar.Portal.WebScope;
using System;
using System.Globalization;
using System.Linq;
using WebExpress.WebApp.WebPage;
using WebExpress.WebCore.Internationalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPage;
using WebExpress.WebUI.WebControl;

namespace KleeneStar.Portal.WWW.Issues._issuekey_
{
    /// <summary>
    /// Issue detail page — shows the description, the conversation timeline, and a side
    /// panel with participants. Mirrors the "Issue Detail (Drawer)" mockup in
    /// <c>kleenestar.portal.md</c>.
    /// </summary>
    /// <remarks>
    /// Every string the page renders is composed here rather than handed to the controls
    /// as a resource key, because the headings and the header strip interpolate issue data
    /// into their text. The page therefore resolves the keys through
    /// <see cref="I18N.Translate(IRenderContext, string, object[])"/> itself and shares the
    /// state and timestamp wording with the list views through
    /// <see cref="PortalFormatter"/>.
    /// </remarks>
    [WebIcon<IssueIcon>]
    [IssueKeySegment]
    [Scope<IScopePortal>]
    public sealed class Index : IPage<VisualTreePortal>, IScopePortal
    {
        /// <summary>Resource key for the message shown when the issue is not visible.</summary>
        public const string NotFoundResource = "kleenestar.portal:issue.not-found";

        /// <summary>Resource key for the header strip summarising the issue.</summary>
        public const string HeaderSummaryResource = "kleenestar.portal:issue.header.summary";

        /// <summary>Resource key for the banner shown while a resolution awaits confirmation.</summary>
        public const string ResolutionBannerResource = "kleenestar.portal:issue.resolution.banner";

        /// <summary>Resource key for the description heading.</summary>
        public const string DescriptionHeadingResource = "kleenestar.portal:issue.description.heading";

        /// <summary>Resource key for the history heading.</summary>
        public const string HistoryHeadingResource = "kleenestar.portal:issue.history.heading";

        /// <summary>Resource key for the singular noun of a history entry.</summary>
        public const string HistoryEntrySingularResource = "kleenestar.portal:issue.history.entry.singular";

        /// <summary>Resource key for the plural noun of a history entry.</summary>
        public const string HistoryEntryPluralResource = "kleenestar.portal:issue.history.entry.plural";

        /// <summary>Resource key for the author label of a machine-narrated entry.</summary>
        public const string SystemResource = "kleenestar.portal:issue.system";

        /// <summary>Resource key for the audience marker of an internal timeline entry.</summary>
        public const string InternalCommentResource = "kleenestar.portal:issue.comment.internal";

        /// <summary>Resource key for the details heading.</summary>
        public const string DetailsHeadingResource = "kleenestar.portal:issue.details.heading";

        /// <summary>Resource key for the request-type row label.</summary>
        public const string TypeLabelResource = "kleenestar.portal:issue.type.label";

        /// <summary>Resource key for the assignee row label.</summary>
        public const string AssigneeLabelResource = "kleenestar.portal:issue.assignee.label";

        /// <summary>Resource key for the creation row label.</summary>
        public const string CreatedLabelResource = "kleenestar.portal:issue.created.label";

        /// <summary>Resource key for the last-update row label.</summary>
        public const string UpdatedLabelResource = "kleenestar.portal:issue.updated.label";

        /// <summary>Resource key for the note row label.</summary>
        public const string NoteLabelResource = "kleenestar.portal:issue.note.label";

        /// <summary>Resource key for the approval-required note.</summary>
        public const string ApprovalRequiredResource = "kleenestar.portal:issue.approval-required.label";

        /// <summary>Resource key for the shared-with heading.</summary>
        public const string SharedWithHeadingResource = "kleenestar.portal:issue.shared-with.heading";

        /// <summary>Resource key for the related-issues heading.</summary>
        public const string RelationsHeadingResource = "kleenestar.portal:issue.relations.heading";

        /// <summary>Resource key for the watchers heading.</summary>
        public const string WatchersHeadingResource = "kleenestar.portal:issue.watchers.heading";

        /// <summary>Resource key for the placeholder shown in place of a missing value.</summary>
        public const string NotAvailableResource = "kleenestar.portal:common.na";

        /// <summary>Resource key for the label of the visibility row.</summary>
        public const string VisibilityLabelResource = "kleenestar.portal:issue.visibility.label";

        /// <summary>Resource key for an issue kept to its participants.</summary>
        public const string VisibilityRestrictedResource = "kleenestar.portal:issue.visibility.restricted";

        /// <summary>Resource key for an issue the organization sees.</summary>
        public const string VisibilityOrganizationResource = "kleenestar.portal:issue.visibility.organization";

        /// <summary>Resource key for the link to the visibility page.</summary>
        public const string VisibilityChangeResource = "kleenestar.portal:issue.visibility.change";

        /// <summary>Resource key for the share action.</summary>
        public const string ShareResource = "kleenestar.portal:share.submit";

        /// <summary>Resource key for watching.</summary>
        public const string WatchResource = "kleenestar.portal:issue.watch";

        /// <summary>Resource key for leaving the watch list.</summary>
        public const string UnwatchResource = "kleenestar.portal:issue.unwatch";

        /// <summary>Resource key for the composer label.</summary>
        public const string CommentLabelResource = "kleenestar.portal:issue.comment.label";

        /// <summary>Resource key for the public audience.</summary>
        public const string CommentPublicResource = "kleenestar.portal:issue.comment.public";

        /// <summary>Resource key for sending a comment.</summary>
        public const string CommentSendResource = "kleenestar.portal:issue.comment.send";

        /// <summary>Resource key of the " · {0}" separator used to append byline segments.</summary>
        private const string SeparatorResource = "kleenestar.portal:common.separator.value";

        private readonly IPortalManager _portalManager;

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="portalManager">The portal manager used to resolve the issue.</param>
        public Index(IPortalManager portalManager)
        {
            _portalManager = portalManager;
        }

        /// <summary>
        /// Adds what the caller may do with the issue: decide a proposed resolution, share it,
        /// change who sees it, and watch it.
        /// </summary>
        /// <param name="renderContext">The context for rendering the page.</param>
        /// <param name="visualTree">The visual tree of the web application.</param>
        /// <param name="issue">The issue.</param>
        /// <param name="capabilities">What the caller may do.</param>
        private static void AddActions(IRenderContext renderContext, VisualTreePortal visualTree, IIssue issue, IssueCapabilities capabilities)
        {
            var key = new IssueKeyParameter(issue.Key);
            var bar = new ControlPanel("portal-issue-actions")
            {
                Direction = _ => TypeDirection.Horizontal,
                Classes = ["d-flex", "flex-wrap", "gap-2", "align-items-start", "justify-content-end"]
            };

            ControlButton Action(string id, string label, WebExpress.WebCore.WebIcon.IIcon icon, WebExpress.WebCore.WebUri.IUri page, TypeColorButton color)
            {
                return new ControlButton(id)
                {
                    Text = _ => label,
                    Icon = _ => icon,
                    BackgroundColor = _ => new PropertyColorButton(color),
                    PrimaryAction = _ => new ActionModal("modal-form", page)
                };
            }

            // named as the workflow names them: what "done" means is its matter
            if (capabilities.Accept is { } accept)
            {
                bar.Add(Action("portal-action-accept", accept.Name, new IconCheck(), PortalHub.GetUri<Accept.Index>()?.BindParameters(key), TypeColorButton.Success));
            }

            if (capabilities.Reject is { } reject)
            {
                bar.Add(Action("portal-action-reject", reject.Name, new IconTriangleExclamation(), PortalHub.GetUri<Reject.Index>()?.BindParameters(key), TypeColorButton.Danger));
            }

            visualTree.Content.MainPanel.Headline.AddPrimary(bar);

            var more = visualTree.Content.MainPanel.Headline.More;

            if (capabilities.CanRestrict)
            {
                var visibility = PortalHub.GetUri<Visibility.Index>()?.BindParameters(key);

                more.AddPrimary(new ControlDropdownItemLink("portal-action-visibility")
                {
                    Text = _ => "kleenestar.portal:issue.visibility.menu",
                    Icon = _ => new IconEye(),
                    PrimaryAction = _ => new ActionModal("modal-form", visibility)
                });
            }

            if (capabilities.CanDelete)
            {
                var delete = PortalHub.GetUri<Delete.Index>()?.BindParameters(key);

                more.AddSecondary(new ControlDropdownItemLink("portal-action-delete")
                {
                    Text = _ => "kleenestar.portal:delete.submit",
                    Icon = _ => new IconTrash(),
                    Color = _ => TypeColorText.Danger,
                    PrimaryAction = _ => new ActionModal("modal-form", delete)
                });
            }
        }

        /// <summary>
        /// Creates a section of the property pane.
        /// </summary>
        /// <param name="id">The id of the section.</param>
        /// <param name="header">The key of the header.</param>
        /// <param name="icon">The icon of the header.</param>
        /// <returns>The section.</returns>
        private static ControlSection Section(string id, string header, WebExpress.WebCore.WebIcon.IIcon icon)
        {
            return new ControlSection(id)
            {
                Header = _ => header,
                HeaderIcon = _ => icon,
                Layout = _ => TypeLayoutSection.Rule
            };
        }

        /// <summary>
        /// Builds a section a plugin adds, one list of label and value for each of its entries.
        /// </summary>
        /// <param name="section">What the plugin tells.</param>
        /// <param name="index">The place among the sections, for the ids.</param>
        /// <param name="translate">Translates a key; a plain text stays as it is.</param>
        /// <param name="culture">The culture of the reader.</param>
        /// <returns>The section.</returns>
        private static ControlSection Details(RequestDetailSection section, int index, Func<string, string> translate, CultureInfo culture)
        {
            var control = Section($"portal-issue-extra-{index}", section.Title, section.Icon ?? new IconCircleInfo());

            foreach (var (entry, number) in section.Entries.Select((x, i) => (x, i)))
            {
                var list = new ControlPanel($"portal-issue-extra-{index}-{number}") { Classes = ["ks-detail-list"] };

                foreach (var detail in entry)
                {
                    var label = translate(detail.Label);
                    var value = detail.Moment?.ToString("d", culture) ?? translate(detail.Value ?? string.Empty);

                    list.Add(new ControlText() { Text = _ => label, Classes = ["ks-detail-label"] });
                    list.Add(new ControlText() { Text = _ => value, Classes = ["ks-detail-value"] });
                }

                control.Add(list);
            }

            return control;
        }

        /// <summary>
        /// Builds the people of an issue: who takes care of it, who asked and who watches.
        /// </summary>
        /// <param name="issue">The issue.</param>
        /// <param name="capabilities">What the viewer may do.</param>
        /// <returns>The section.</returns>
        private static ControlSection People(IIssue issue, IssueCapabilities capabilities)
        {
            var people = new ControlPanel("portal-issue-people-list") { Classes = ["ks-people"] };

            people.Add(new ObjectPersonRow("portal-issue-assignee")
            {
                Caption = AssigneeLabelResource,
                Name = issue.AssigneeLabel
            });

            if (issue.Requester is not null)
            {
                people.Add(new ObjectPersonRow("portal-issue-requester")
                {
                    Caption = "kleenestar.portal:issue.requester.label",
                    Name = issue.Requester.Name
                });
            }

            people.Add(new ControlText()
            {
                Text = _ => "kleenestar.portal:issue.watchers.label",
                Format = _ => TypeFormatText.Small,
                Classes = ["ks-people-heading"]
            });

            foreach (var watcher in issue.Watchers)
            {
                people.Add(new ObjectPersonRow($"portal-issue-watcher-{watcher.Id}") { Name = watcher.Name });
            }

            if (capabilities.CanComment)
            {
                var watch = PortalDataForm.Create
                (
                    "portal-watch-form",
                    PortalHub.GetUri<global::KleeneStar.Portal.WWW.Api._1_.Issues._issuekey_.Watch>()?.BindParameters(new IssueKeyParameter(issue.Key))?.ToString()
                );

                watch.Add(new PresetHiddenInput("portal-watch-value")
                {
                    Name = _ => "watch",
                    Value = _ => capabilities.IsWatching ? "false" : "true"
                });
                watch.AddPrimaryButton(new ControlFormItemButtonSubmit()
                {
                    Text = _ => capabilities.IsWatching ? UnwatchResource : WatchResource,
                    Icon = _ => capabilities.IsWatching ? new IconEyeSlash() : new IconEye(),
                    Color = _ => new PropertyColorButton(TypeColorButton.Secondary),
                    Outline = _ => true,
                    Size = _ => TypeSizeButton.Small
                });

                people.Add(watch);
            }

            var section = Section("portal-issue-people", "kleenestar.portal:issue.section.people", new IconUsers());
            section.Add(people);

            return section;
        }

        /// <summary>
        /// Builds the sharing of an issue: whom it is shared with and the way to share it.
        /// </summary>
        /// <param name="issue">The issue.</param>
        /// <param name="capabilities">What the viewer may do.</param>
        /// <returns>The section.</returns>
        private static ControlSection Sharing(IIssue issue, IssueCapabilities capabilities)
        {
            var section = Section("portal-issue-sharing", "kleenestar.portal:issue.section.sharing", new IconShareNodes());
            var list = new ControlPanel("portal-issue-shared") { Classes = ["ks-people"] };

            foreach (var participant in issue.SharedWith)
            {
                // a group or an organization carries its kind in front of the id
                list.Add(new ObjectPersonRow($"portal-issue-share-{participant.Id.Replace(':', '-')}")
                {
                    Name = participant.Name,
                    Group = participant.Id.Contains(':')
                });
            }

            if (issue.SharedWith.Count == 0)
            {
                list.Add(new ControlText()
                {
                    Text = _ => "kleenestar.portal:issue.share.empty",
                    Format = _ => TypeFormatText.Small,
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary)
                });
            }

            section.Add(list);

            if (capabilities.CanShare)
            {
                var share = PortalHub.GetUri<Share.Index>()?.BindParameters(new IssueKeyParameter(issue.Key));

                section.Add(new ControlButton("portal-action-share")
                {
                    Text = _ => ShareResource,
                    Icon = _ => new IconShareNodes(),
                    BackgroundColor = _ => new PropertyColorButton(TypeColorButton.Secondary),
                    Outline = _ => true,
                    Size = _ => TypeSizeButton.Small,
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Two, PropertySpacing.Space.None),
                    PrimaryAction = _ => new ActionModal("modal-form", share)
                });
            }

            return section;
        }

        /// <summary>
        /// Processing of the resource.
        /// </summary>
        /// <param name="renderContext">The context for rendering the page.</param>
        /// <param name="visualTree">The visual tree of the web application.</param>
        public void Process(IRenderContext renderContext, VisualTreePortal visualTree)
        {
            Build
            (
                _portalManager,
                renderContext,
                visualTree,
                x => visualTree.Content.MainPanel.AddPrimary(x),
                x => visualTree.Content.Property.AddPrimary(x)
            );
        }

        /// <summary>
        /// Builds the issue. The page places its parts in the main column and the property
        /// pane; the preview in the dialog places them in two columns of its own.
        /// </summary>
        /// <param name="portalManager">The portal manager.</param>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree, which carries the title and the actions.</param>
        /// <param name="main">Takes what stands in the main column.</param>
        /// <param name="side">Takes what stands beside it.</param>
        internal static void Build
        (
            IPortalManager portalManager,
            IRenderContext renderContext,
            VisualTreePortal visualTree,
            Action<IControl> main,
            Action<IControl> side
        )
        {
            string Translate(string key) => I18N.Translate(renderContext, key);
            string Format(string key, params object[] args) => I18N.Translate(renderContext, key, args);

            var keyParameter = renderContext.Request.GetParameter<IssueKeyParameter>();
            var issue = portalManager.GetIssue(keyParameter?.Value);

            visualTree.Title = issue?.Title ?? keyParameter?.Value;
            visualTree.Content.MainPanel.Headline.Title = issue?.Title ?? keyParameter?.Value;

            if (issue is null)
            {
                var notFound = Format(NotFoundResource, keyParameter?.Value ?? string.Empty);

                main(new ControlText()
                {
                    Text = _ => notFound,
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary)
                });
                return;
            }

            var na = Translate(NotAvailableResource);

            // header strip — key, status, priority, request type, requester, assignee
            var header = Format
            (
                HeaderSummaryResource,
                issue.Key,
                PortalFormatter.FormatPortalState(issue.PortalState, Translate),
                issue.Priority,
                issue.RequestTypeName,
                issue.Requester?.Name ?? na,
                issue.AssigneeLabel
            );

            main(new ControlText()
            {
                Text = _ => header,
                TextColor = _ => new PropertyColorText(TypeColorText.Secondary),
                Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Three, PropertySpacing.Space.None)
            });

            var capabilities = portalManager.GetCapabilities(issue.Key);

            // told to whoever can answer it
            if (capabilities.Accept is not null)
            {
                main(new ControlText()
                {
                    Text = _ => ResolutionBannerResource,
                    TextColor = _ => new PropertyColorText(TypeColorText.Primary),
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Three, PropertySpacing.Space.None)
                });
            }

            AddActions(renderContext, visualTree, issue, capabilities);

            // description
            main(new ControlText()
            {
                Text = _ => DescriptionHeadingResource,
                TextColor = _ => new PropertyColorText(TypeColorText.Secondary),
                Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.One, PropertySpacing.Space.None)
            });
            // the description is written in the prose editor and stored as its document, so it
            // is handed to the framework's reading view rather than printed as text
            main(new ControlContent()
            {
                Content = _ => ObjectReferences.ToLinks(ProseText.ToDocument(issue.Description)),
                Format = _ => TypeFormatContent.RichText,
                Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.None, PropertySpacing.Space.None, PropertySpacing.Space.Three, PropertySpacing.Space.None)
            });

            // property pane — sections as beside an object in KleeneStar
            var detailsSection = Section("portal-issue-details", "kleenestar.portal:issue.section.details", new IconCircleInfo());

            var updated = PortalFormatter.FormatRelative(issue.Updated, Translate);

            // ControlTableCell emits its text verbatim — unlike ControlText it does not resolve
            // a resource key — so the row labels are translated here. Handing it the key put
            // "kleenestar.portal:issue.type.label" on the page.
            var typeLabel = Translate(TypeLabelResource);
            var createdLabel = Translate(CreatedLabelResource);
            var updatedLabel = Translate(UpdatedLabelResource);

            // who sees the issue is part of what it is; a request about a person may be kept
            // to its participants, which the requester changes on the visibility page
            var visibilityLabel = Translate(VisibilityLabelResource);
            var visibilityText = Translate(issue.Restricted ? VisibilityRestrictedResource : VisibilityOrganizationResource);

            // a quiet list of label and value, as the properties beside an object are written
            var details = new ControlPanel("portal-issue-fields") { Classes = ["ks-detail-list"] };
            var culture = renderContext.Request?.Culture ?? CultureInfo.CurrentCulture;

            void Detail(string label, string value)
            {
                details.Add(new ControlText() { Text = _ => label, Classes = ["ks-detail-label"] });
                details.Add(new ControlText() { Text = _ => value, Classes = ["ks-detail-value"] });
            }

            Detail(typeLabel, issue.RequestTypeName);
            Detail(createdLabel, issue.Created.ToString("d", culture));
            Detail(updatedLabel, updated);
            Detail(visibilityLabel, visibilityText);

            if (issue.RequiresApproval)
            {
                Detail(Translate(NoteLabelResource), Translate(ApprovalRequiredResource));
            }

            detailsSection.Add(details);
            side(detailsSection);

            // what plugins know about the request, such as the device handed out for it
            foreach (var (section, index) in portalManager.GetDetails(issue.Key).Select((x, i) => (x, i)))
            {
                side(Details(section, index, Translate, culture));
            }

            side(People(issue, capabilities));

            if (capabilities.CanShare || issue.SharedWith.Count > 0)
            {
                side(Sharing(issue, capabilities));
            }

            // related issues - only the ones the portal lets the caller open, see
            // PortalManager.BuildRelations
            if (issue.Relations.Count > 0)
            {
                var relationsHeading = Format(RelationsHeadingResource, issue.Relations.Count);

                main(new ControlText()
                {
                    Text = _ => relationsHeading,
                    TextColor = _ => new PropertyColorText(TypeColorText.Secondary),
                    Margin = _ => new PropertySpacingMargin(PropertySpacing.Space.Three, PropertySpacing.Space.None, PropertySpacing.Space.One, PropertySpacing.Space.None)
                });

                var relations = new ControlTable() { Striped = _ => TypeStripedTable.Row, SuppressHeaders = _ => true }
                    .AddColumn("")
                    .AddColumn("")
                    .AddColumn("");
                foreach (var relation in issue.Relations)
                {
                    // the caption is an i18n key for a seeded relation type and free text for
                    // one an administrator wrote; Translate hands the latter back unchanged,
                    // and a table cell would print either verbatim
                    var label = Translate(relation.Label);
                    var text = $"{relation.Key} · {relation.Title}";
                    var state = PortalFormatter.FormatPortalState(relation.PortalState, Translate);
                    var uri = PortalHub.GetUri<Index>()?.BindParameters(new IssueKeyParameter(relation.Key));

                    relations = relations.AddRow
                    (
                        new ControlTableCell() { Text = _ => label },
                        new ControlTableCellPanel().Add(new ControlLink() { Text = _ => text, Uri = _ => uri }),
                        new ControlTableCell() { Text = _ => state }
                    );
                }
                main(relations);
            }
        }
    }
}
