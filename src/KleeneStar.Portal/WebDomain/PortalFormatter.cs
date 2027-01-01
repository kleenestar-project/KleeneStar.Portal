using System.Linq;
using WebExpress.WebCore.WebMessage;
using KleeneStar.Core.WebRestApi;
using KleeneStar.Portal.WebParameter;
using System;
using System.Collections.Generic;
using System.Globalization;
using WebExpress.WebUI.WebControl;

namespace KleeneStar.Portal.WebDomain
{
    /// <summary>
    /// Pure formatting helpers shared by all portal pages and fragments. Resolves the
    /// portal lifecycle states to their localized display labels, builds the standard
    /// issue table, and renders timestamps as coarse relative phrases. Every helper takes
    /// the translation function rather than reaching for the resource manager itself, so
    /// a caller outside a render context can supply its own.
    /// </summary>
    public static class PortalFormatter
    {
        /// <summary>
        /// Maps a <see cref="PortalIssueState"/> to its localized display label.
        /// </summary>
        /// <param name="state">The portal state.</param>
        /// <param name="translate">The translation function.</param>
        /// <returns>The display label.</returns>
        public static string FormatPortalState(PortalIssueState state, Func<string, string> translate)
        {
            return StateKey(state) is { } key ? translate(key) : state.ToString();
        }

        /// <summary>
        /// Returns the i18n key of a state.
        /// </summary>
        /// <param name="state">The state.</param>
        /// <returns>The key, or <see langword="null"/>.</returns>
        public static string StateKey(PortalIssueState state) => state switch
        {
            PortalIssueState.Open => "kleenestar.portal:state.open",
            PortalIssueState.InProgress => "kleenestar.portal:state.in-progress",
            PortalIssueState.WaitingOnRequester => "kleenestar.portal:state.waiting",
            PortalIssueState.Resolved => "kleenestar.portal:state.resolved",
            PortalIssueState.Closed => "kleenestar.portal:state.closed",
            _ => null
        };

        /// <summary>
        /// Returns the color a state is shown in.
        /// </summary>
        /// <param name="state">The state.</param>
        /// <returns>The name of the color.</returns>
        public static string StateColor(PortalIssueState state) => state switch
        {
            PortalIssueState.Open => "primary",
            PortalIssueState.InProgress => "info",
            PortalIssueState.WaitingOnRequester => "warning",
            PortalIssueState.Resolved => "success",
            _ => "secondary"
        };

        /// <summary>
        /// Renders a timestamp as a coarse relative phrase ("2 hrs. ago", "vor 4 Tagen").
        /// </summary>
        /// <remarks>
        /// Each bucket is one whole pattern rather than a shared "ago" token plus a unit,
        /// because the two languages put the marker on opposite sides of the number —
        /// composing them here produced "ago 2 hrs." in English.
        /// </remarks>
        /// <param name="timestamp">The timestamp to format.</param>
        /// <param name="translate">The translation function.</param>
        /// <returns>A short relative string.</returns>
        public static string FormatRelative(DateTime timestamp, Func<string, string> translate)
        {
            string Bucket(string key, int value)
            {
                return string.Format(CultureInfo.CurrentCulture, translate(key) ?? string.Empty, value);
            }

            var delta = DateTime.UtcNow - timestamp;

            if (delta.TotalMinutes < 60) { return Bucket("kleenestar.portal:relative.minutes", Math.Max(1, (int)delta.TotalMinutes)); }
            if (delta.TotalHours < 24) { return Bucket("kleenestar.portal:relative.hours", (int)delta.TotalHours); }
            if (delta.TotalDays < 7) { return Bucket("kleenestar.portal:relative.days", (int)delta.TotalDays); }

            return Bucket("kleenestar.portal:relative.weeks", (int)(delta.TotalDays / 7));
        }

        /// <summary>
        /// Builds the standard issue table (key, title, status, priority, updated). Reused
        /// by the home page (recent issues), <c>Mine/Index</c>, and <c>Org/Index</c> so
        /// changes to the column layout stay in one place.
        /// </summary>
        /// <param name="issues">The issues to render.</param>
        /// <param name="translate">The translation function.</param>
        /// <param name="request">The request, for the time zone and the date format of the reader.</param>
        /// <returns>The populated table control.</returns>
        public static IControlTable BuildIssueTable(IEnumerable<IIssue> issues, Func<string, string> translate, IRequest request)
        {
            var table = new ControlTable()
            {
                Striped = _ => TypeStripedTable.Row
            }.AddColumns
            (
                TableTemplates.PageColumn(translate("kleenestar.portal:table.key"), new ControlTableTemplateCode()),
                TableTemplates.PageColumn(translate("kleenestar.portal:table.title")),
                TableTemplates.PageColumn(translate("kleenestar.portal:table.status"), new ControlTableTemplateChip
                {
                    Items = _ => [.. Enum.GetValues<PortalIssueState>().Select(x => new ControlTableTemplateChipItem(x.ToString(), StateKey(x), StateColor(x)))]
                }),
                TableTemplates.PageColumn(translate("kleenestar.portal:table.priority"), new ControlTableTemplateChip { Color = _ => "secondary" }),
                TableTemplates.PageColumn(translate("kleenestar.portal:table.updated"), TableTemplates.PageMoments(request, relative: true))
            );

            foreach (var issue in issues)
            {
                var capturedKey = issue.Key;
                var capturedAction = global::KleeneStar.Portal.WebFragment.PortalIssueModalFragment.Open(issue.Key);
                var capturedTitle = issue.Title;
                var capturedState = issue.PortalState.ToString();
                var capturedPriority = issue.Priority;
                var capturedUpdated = TableTemplates.Moment(issue.Updated);

                // the table script takes the click action from the row, not from a cell
                var row = new ControlTableRow() { PrimaryAction = _ => capturedAction }.Add
                (
                    new ControlTableCell() { Text = _ => capturedKey },
                    new ControlTableCellPanel().Add(new ControlText() { Text = _ => capturedTitle }),
                    new ControlTableCell() { Text = _ => capturedState },
                    new ControlTableCell() { Text = _ => capturedPriority },
                    new ControlTableCell() { Text = _ => capturedUpdated }
                );

                table = table.AddRows(row);
            }

            return table;
        }
    }
}
