using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility.Raii;
using MitCue.Core;
using MitCue.Core.Actions;
using MitCue.Core.Fights;
using MitCue.Core.Import;
using MitCue.Core.Plans;
using MitCue.Import;
using MitCue.Runtime;
using MitCue.UI.Kit;

namespace MitCue.UI;

/// <summary>
/// Step 3 of the import window: a table of the entries and, beside it (below it in a small window), a form for the
/// selected one, where everything about it can be changed (a note the importer could not resolve replaced by the action it
/// stands for, which can be remembered as a personal alias for later imports). The notes about the whole import and the
/// phase times are two more tabs of that pane.
/// </summary>
internal sealed partial class ImportWindow
{
    private const string MineFilter = "\u0001mine";

    private readonly Dictionary<int, RowLabels> labels = [];
    private readonly List<ReviewRow> visible = [];
    private ReviewModel? review;
    private int visibleRevision = -1;
    private string visibleFilterKey = string.Empty;
    private bool visibleDirty = true;
    private string filterText = string.Empty;
    private bool problemsOnly;
    private string columnFilter = string.Empty;
    private bool sortByTime;
    private int selectedUid = -1;
    private string mechanicFilter = string.Empty;
    private string actionFilter = string.Empty;
    private Pane pane = Pane.Entry;

    // A note replaced by an action in the details panel, offered as a personal alias (row uid, alias, saved yet).
    private (int Uid, UserAliasEntry Alias, bool Saved)? aliasOffer;

    private enum Pane
    {
        Entry,
        Notes,
        PhaseTimes,
    }

    private static string FormatClock(double seconds)
    {
        var sign = seconds < 0 ? "-" : string.Empty;
        var tenths = (long)Math.Round(Math.Abs(seconds) * 10, MidpointRounding.AwayFromZero);
        var minutes = tenths / 600;
        var rest = (tenths % 600) / 10.0;
        return sign + minutes.ToString(CultureInfo.InvariantCulture) + ":" + rest.ToString("00.0", CultureInfo.InvariantCulture);
    }

    private static string FormatOffset(double offset) => offset.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + " s";

    private static string WhoText(WhoSpec? who)
    {
        if (who == null)
            return "everyone";
        var parts = new List<string>(2);
        if (!string.IsNullOrWhiteSpace(who.Slot))
            parts.Add(who.Slot.Trim());
        if (who.Job is { } job && job != Job.None)
            parts.Add(job.ToString());
        var text = string.Join(" ", parts);
        if (!string.IsNullOrWhiteSpace(who.Assignee) && !string.Equals(who.Assignee.Trim(), text, StringComparison.OrdinalIgnoreCase))
            text = text.Length > 0 ? $"{text} ({who.Assignee.Trim()})" : who.Assignee.Trim();
        return text.Length > 0 ? text : "everyone";
    }

    private static string ShortSource(string? src)
    {
        if (string.IsNullOrWhiteSpace(src))
            return string.Empty;
        if (CellRef.TryParse(src) is not { } cell)
            return src;
        var tab = cell.Tab.Length > 14 ? cell.Tab[..13] + "." : cell.Tab;
        return tab + "!" + cell.Address;
    }

    private void StartReview(ReviewModel model, string name)
    {
        this.review = model;
        this.labels.Clear();
        this.visible.Clear();
        this.visibleRevision = -1;
        this.visibleDirty = true;
        this.filterText = string.Empty;
        this.problemsOnly = false;
        this.columnFilter = string.Empty;
        this.sortByTime = false;
        this.selectedUid = model.Rows.Count > 0 ? model.Rows[0].Uid : -1;
        this.aliasOffer = null;

        // An error of the whole import comes first: it explains the entries' own.
        this.pane = model.GlobalIssues.Any(i => i.Severity == DiagnosticSeverity.Error) ? Pane.Notes : Pane.Entry;
        model.Plan.Name = string.IsNullOrWhiteSpace(model.Plan.Name) ? name : model.Plan.Name;
        this.replaceId = DefaultReplacement(this.plugin.Plans, model.Plan);
        var job = this.plugin.Frame.Job;
        this.setActive = job != Job.None && this.ColumnChoiceFor(model).Seat > 0; // notes for everyone alone are no call of the player's
        this.step = Step.Review;
    }

    /// <summary>The page's title with the entries and how many need a look.</summary>
    private void DrawReviewTitle(ReviewModel model)
    {
        var errors = model.CountWorst(DiagnosticSeverity.Error);
        var warnings = model.CountWorst(DiagnosticSeverity.Warning);
        using var row = this.ui.Row(height: TypeSpec.Of(TextStyle.Title1).Line);
        this.ui.Text("Review", TextStyle.Title1);
        this.ui.Muted($"{Plural(model.Rows.Count, "entry", "entries")} for {model.Fight.Name}");
        if (errors > 0)
            this.ui.Status(Tone.Danger, Plural(errors, "with errors", "with errors"), Icon.Alert);
        if (warnings > 0)
            this.ui.Status(Tone.Warning, Plural(warnings, "with warnings", "with warnings"), Icon.Warning);

        // What was found about the whole import (a column left out, a tab skipped) is on no entry.
        var noted = model.GlobalIssues.Where(i => i.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error).ToList();
        if (noted.Any(i => i.Severity == DiagnosticSeverity.Error))
            this.ui.Status(Tone.Danger, $"{Plural(noted.Count, "problem")} in Notes", Icon.Alert);
        else if (noted.Count > 0)
            this.ui.Status(Tone.Warning, $"{Plural(noted.Count, "warning")} in Notes", Icon.Warning);
        if (errors + warnings + noted.Count == 0 && model.Rows.Count > 0)
            this.ui.Status(Tone.Success, "No problems found", Icon.Check);
    }

    private void DrawReview(Vector2 size)
    {
        var model = this.review!;
        this.RefreshVisible(model);

        // Two panes from the expanded class: 8 columns for the entries, 4 for the one selected.
        var pad = this.ui.S(Space.X200);
        var height = size.Y - (2 * pad);
        if (this.windowClass >= WindowClass.Expanded && height >= this.ui.S(TableMinHeight))
        {
            this.revealPane = false;
            var (start, width) = this.ui.Content(size.X, this.windowClass);
            var gutter = this.ui.S(this.windowClass.Gutter());
            var column = (width - (11 * gutter)) / 12f;
            var table = MathF.Floor((8 * column) + (7 * gutter));
            var details = width - table - gutter;
            var origin = ImGui.GetCursorScreenPos() + new Vector2(start, pad);
            ImGui.SetCursorScreenPos(origin);
            using (this.ui.Region(table))
                this.DrawEntries(model, height);

            // The pane's scroll bar stands in the window's margin; the room on the left is for the outline of a focused field.
            var edge = this.ui.S(Space.X050);
            ImGui.SetCursorScreenPos(origin + new Vector2(table + gutter - edge, 0));
            using var pane = ImRaii.Child("##pane", new Vector2(edge + details + this.ui.S(Space.X200), height), false);
            if (!pane)
                return;
            ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vector2(edge, 0));
            using (this.ui.Region(details))
                this.DrawPane(model);
            return;
        }

        using var page = this.ui.Page("##review", size, this.windowClass, Space.X200, this.stepChanged);
        if (!page)
            return;
        this.DrawEntries(model, Math.Max(this.ui.S(StackedTableMinHeight), MathF.Floor(size.Y * 0.65f)));
        this.ui.Gap(Space.X300);

        // Choosing an entry brings its form into view when too little of it is.
        if (this.revealPane && ImGui.GetCursorScreenPos().Y + this.ui.S(160) > ImGui.GetWindowPos().Y + ImGui.GetWindowHeight())
            ImGui.SetScrollHereY(0);
        this.revealPane = false;
        using (this.ui.Region(Math.Min(this.ui.Width, this.ui.S(Sizes.Measure))))
            this.DrawPane(model);
    }

    private void DrawReviewActions()
    {
        if (this.ui.Button("Continue to save", ButtonKind.Primary))
            this.step = Step.Save;
        if (this.ui.Button("Back", ButtonKind.Plain))
            this.step = this.review!.Origin == ReviewOrigin.Importer && this.source != null ? Step.Options : Step.Source;
    }

    // ---- The table ------------------------------------------------------------------------

    /// <summary>The least height for the table and the form side by side.</summary>
    private const float TableMinHeight = 300;

    /// <summary>The filters, the table's header and foot, and two rows.</summary>
    private const float StackedTableMinHeight = 250;

    private bool revealPane;

    /// <summary>Search and filters, then the entries in <paramref name="height"/> screen pixels together.</summary>
    private void DrawEntries(ReviewModel model, float height)
    {
        this.DrawFilters(model);
        this.ui.Gap(Space.X150);
        height -= this.ui.S(Sizes.ControlCompact) + this.ui.S(Space.X150);
        using var card = this.ui.Card(this.windowClass, flush: true);
        var line = this.ui.Stroke();
        var columns = EntryColumns.For(this.ui, this.ui.Width - (2 * line) - ImGui.GetStyle().ScrollbarSize);
        List<(string, float)> header = [("Time", columns.Time.X), ("Mechanic", columns.Mechanic.X), ("Press", columns.Press.X), (columns.Check.Width > this.ui.S(Sizes.IconLarge) ? "Check" : string.Empty, columns.Check.X)];
        if (columns.Source.Width > 0)
            header.Add(("Source", columns.Source.X));
        this.ui.TableHeader(line, CollectionsMarshal.AsSpan(header), first: true);

        // The rows stay inside the card's edge.
        var foot = this.ui.S(Sizes.Control);
        var at = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(at + new Vector2(line, 0));
        using (var body = ImRaii.Child("##rows", new Vector2(this.ui.Width - line, Math.Max(this.ui.S(80), height - this.ui.S(Sizes.Control) - foot - line)), false))
        {
            if (body)
                this.DrawRows(model, columns);
        }

        ImGui.SetCursorScreenPos(new Vector2(at.X, ImGui.GetItemRectMax().Y));
        this.ui.Hairline();
        this.DrawTableFoot(model);
    }

    private void DrawFilters(ReviewModel model)
    {
        // Search takes half the row, the filters a quarter each.
        var origin = ImGui.GetCursorScreenPos();
        var gap = this.ui.S(Space.X100);
        var search = MathF.Floor((this.ui.Width - gap) / 2f);
        var filter = MathF.Floor((this.ui.Width - search - (2 * gap)) / 2f);
        this.ui.Input("##reviewFilter", ref this.filterText, 128, "Search mechanic, action, column…", compact: true, width: search);
        ImGui.SetCursorScreenPos(origin + new Vector2(search + gap, 0));
        var job = this.plugin.Frame.Job;
        using (var menu = this.ui.Select("##columnFilter", this.columnFilter.Length == 0 ? "All columns" : this.columnFilter == MineFilter ? $"My calls ({job})" : this.columnFilter, compact: true, width: filter))
        {
            if (menu)
            {
                if (this.ui.Option("All columns", this.columnFilter.Length == 0))
                    this.columnFilter = string.Empty;
                if (job != Job.None && this.ui.Option($"My calls ({job})", this.columnFilter == MineFilter))
                    this.columnFilter = MineFilter;
                var keys = model.Plan.Assignees.Select(a => a.Key)
                    .Concat(model.Rows.Select(r => ImportAnalysis.ColumnKey(r.Entry)))
                    .Where(k => k.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase);
                foreach (var key in keys)
                {
                    if (this.ui.Option(key + "##colf", string.Equals(this.columnFilter, key, StringComparison.OrdinalIgnoreCase)))
                        this.columnFilter = key;
                }
            }
        }

        ImGui.SetCursorScreenPos(origin + new Vector2(search + filter + (2 * gap), 0));
        using (var menu = this.ui.Select("##problemFilter", this.problemsOnly ? "Only problems" : "All entries", compact: true))
        {
            if (menu)
            {
                if (this.ui.Option("All entries", !this.problemsOnly))
                    this.problemsOnly = false;
                if (this.ui.Option("Only problems", this.problemsOnly))
                    this.problemsOnly = true;
            }
        }
    }

    private void RefreshVisible(ReviewModel model)
    {
        // "My calls" are the entries the overlay will show: with the column choice the plan is saved with.
        var job = this.plugin.Frame.Job;
        var mineMapping = this.columnFilter == MineFilter && job != Job.None ? this.ColumnChoiceFor(model).Mapping : null;
        var filterKey = string.Join(
            '\u0002',
            this.filterText,
            this.problemsOnly,
            this.columnFilter,
            this.sortByTime,
            mineMapping?.AssigneeKey ?? "*",
            mineMapping?.Slot ?? "*",
            job);

        // Do not reorder rows under the mouse while a value is being dragged; structural changes always refresh.
        var stale = model.Revision != this.visibleRevision && !ImGui.IsAnyItemActive();
        if (!this.visibleDirty && filterKey == this.visibleFilterKey && !stale)
            return;

        this.visibleDirty = false;
        this.visibleFilterKey = filterKey;
        this.visibleRevision = model.Revision;
        this.visible.Clear();

        var text = this.filterText.Trim().ToLowerInvariant();
        var me = mineMapping != null ? ImportColumns.Context(mineMapping, job, model.Fight.SyncLevel, this.plugin.Config.DefaultSlot) : null;
        foreach (var row in model.Rows)
        {
            if (this.problemsOnly && row.Worst is not (DiagnosticSeverity.Warning or DiagnosticSeverity.Error))
                continue;
            if (this.columnFilter == MineFilter)
            {
                if (me == null || !PlanSelection.Applies(row.Entry, me))
                    continue;
            }
            else if (this.columnFilter.Length > 0 && !string.Equals(ImportAnalysis.ColumnKey(row.Entry), this.columnFilter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (text.Length > 0 && !this.Labels(model, row).Search.Contains(text, StringComparison.Ordinal))
                continue;
            this.visible.Add(row);
        }

        if (this.sortByTime)
        {
            var order = model.Rows.Select((r, i) => (r, i)).ToDictionary(x => x.r.Uid, x => x.i);
            this.visible.Sort((a, b) =>
            {
                var ta = this.Labels(model, a).Press ?? double.MaxValue;
                var tb = this.Labels(model, b).Press ?? double.MaxValue;
                var c = ta.CompareTo(tb);
                return c != 0 ? c : order[a.Uid].CompareTo(order[b.Uid]);
            });
        }
    }

    private void DrawRows(ReviewModel model, EntryColumns columns)
    {
        if (this.visible.Count == 0)
        {
            using (this.ui.Region(ImGui.GetContentRegionAvail().X))
            {
                if (model.Rows.Count == 0)
                    this.ui.Empty(Icon.List, "No entries", "Go back to import other tabs or columns, or undo a delete below.");
                else
                    this.ui.Empty(Icon.List, "No entry matches", "Change the search or the filters to see entries.");
            }

            return;
        }

        // Every row is as high as the others, so only the ones on screen are drawn.
        ReviewRow? deleted = null;
        var size = new Vector2(ImGui.GetContentRegionAvail().X, (2 * this.ui.S(20)) + (2 * this.ui.S(Space.X100)));
        var clipper = ImGui.ImGuiListClipper();
        try
        {
            clipper.Begin(this.visible.Count, size.Y);
            while (clipper.Step())
            {
                for (var i = clipper.DisplayStart; i < clipper.DisplayEnd; i++)
                {
                    if (i < 0 || i >= this.visible.Count)
                        continue;
                    if (this.DrawEntryRow(model, this.visible[i], columns, size))
                        deleted = this.visible[i];
                }
            }

            clipper.End();
        }
        finally
        {
            clipper.Destroy();
        }

        if (deleted != null)
        {
            var index = this.visible.IndexOf(deleted);
            model.Delete(deleted);
            this.labels.Remove(deleted.Uid);
            this.visibleDirty = true;
            if (this.selectedUid == deleted.Uid)
            {
                var next = index + 1 < this.visible.Count ? this.visible[index + 1] : index > 0 ? this.visible[index - 1] : null;
                this.selectedUid = next?.Uid ?? -1;
            }
        }
    }

    /// <summary>Draws one row; returns true when its delete button was pressed.</summary>
    private bool DrawEntryRow(ReviewModel model, ReviewRow row, EntryColumns columns, Vector2 size)
    {
        var c = this.ui.Colors;
        var l = this.Labels(model, row);
        using var id = ImRaii.PushId(row.Uid);
        var at = ImGui.GetCursorScreenPos();
        if (this.ui.TableRow("##select", size, this.selectedUid == row.Uid))
        {
            this.selectedUid = row.Uid;
            this.pane = Pane.Entry;
            this.revealPane = true;
        }

        // Two lines: what the entry is, and under it the details.
        var line = this.ui.S(20);
        var first = at.Y + this.ui.S(Space.X100);
        var second = first + line;
        var middle = first + MathF.Floor(line / 2f);

        void Cell((float X, float Width) column, float y, string text, TextStyle style, Vector4 color, float indent = 0) =>
            this.ui.TextAt(new Vector2(at.X + column.X + indent, y), text, style, color, column.Width - indent);

        Cell(columns.Time, first, l.Press is { } press ? FormatClock(press) : "?", TextStyle.Subhead, c.Ink);
        Cell(columns.Time, second, l.PhaseName.Length > 0 ? l.Phase : string.Empty, TextStyle.Caption, c.InkSecondary);

        Cell(columns.Mechanic, first, l.Mechanic, TextStyle.Label, l.MechanicKnown ? c.Ink : c.Danger);
        Cell(columns.Mechanic, second, l.Details, TextStyle.Caption, c.InkSecondary);

        var icon = this.ui.S(Sizes.IconLarge);
        var indent = 0f;
        foreach (var texture in l.Icons)
        {
            this.DrawIcon(texture, new Vector2(at.X + columns.Press.X + indent, middle + MathF.Floor((line - icon) / 2f)), icon);
            indent += icon + this.ui.S(2);
        }

        if (indent > 0)
            indent += this.ui.S(Space.X100) - this.ui.S(2);
        var alone = l.Flags.Length == 0;
        Cell(columns.Press, alone ? middle : first, l.Items, TextStyle.Subhead, l.OnlyNotes ? c.InkSecondary : c.Ink, indent);
        if (!alone)
            Cell(columns.Press, second, l.Flags, TextStyle.Caption, c.InkSecondary, indent);

        if (l.Worst is { } worst)
        {
            var (glyph, ink) = this.Severity(worst);
            var small = this.ui.S(Sizes.Icon);
            var corner = new Vector2(at.X + columns.Check.X, middle);
            glyph.Draw(ImGui.GetWindowDrawList(), corner, small, ink);
            var room = columns.Check.Width - small - this.ui.S(Space.X050);
            if (room > small)
                this.ui.TextAt(new Vector2(corner.X + small + this.ui.S(Space.X050), corner.Y), l.Problems, TextStyle.Subhead, c.Ink, room, tooltip: false);
            if (ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) && ImGui.IsMouseHoveringRect(corner, corner + new Vector2(columns.Check.Width, line)))
                this.ui.Tooltip(l.ProblemsLong);
        }

        if (columns.Source.Width > 0)
            Cell(columns.Source, middle, l.Src, TextStyle.Caption, c.InkSecondary);

        ImGui.SetCursorScreenPos(new Vector2(at.X + columns.Delete, at.Y + MathF.Floor((size.Y - this.ui.S(Sizes.ControlCompact)) / 2f)));
        var delete = this.ui.IconButton("##delete", Icon.Bin, "Delete this entry (Undo brings it back)", compact: true);
        ImGui.SetCursorScreenPos(at + new Vector2(0, size.Y));
        return delete;
    }

    /// <summary>How many entries are shown, the way back from a delete, and their order.</summary>
    private void DrawTableFoot(ReviewModel model)
    {
        var at = ImGui.GetCursorScreenPos();
        var pad = this.ui.S(Space.X200);
        var end = this.ui.S(Space.X100);
        var height = this.ui.S(Sizes.Control);
        var order = this.ui.S(150);
        var right = this.ui.Right;
        ImGui.SetCursorScreenPos(at + new Vector2(pad, MathF.Floor((height - this.ui.S(Sizes.ControlCompact)) / 2f)));
        using (this.ui.Region(right - at.X - pad - order - end - this.ui.S(Space.X100)))
        using (this.ui.Row(Space.X050, Sizes.ControlCompact))
        {
            this.ui.Muted(this.visible.Count < model.Rows.Count
                ? $"Showing {this.visible.Count.ToString(CultureInfo.InvariantCulture)} of {model.Rows.Count.ToString(CultureInfo.InvariantCulture)}"
                : Plural(model.Rows.Count, "entry", "entries"));
            if (model.UndoCount > 0 && this.ui.Button($"Undo delete ({model.UndoCount.ToString(CultureInfo.InvariantCulture)})##undo", ButtonKind.Plain, compact: true))
            {
                model.UndoDelete();
                this.visibleDirty = true;
            }
        }

        ImGui.SetCursorScreenPos(new Vector2(right - order - end, at.Y + MathF.Floor((height - this.ui.S(Sizes.ControlCompact)) / 2f)));
        using (var menu = this.ui.Select("##order", this.sortByTime ? "Sort by time" : "Sheet order", compact: true, width: order))
        {
            if (menu)
            {
                if (this.ui.Option("Sheet order", !this.sortByTime))
                    this.sortByTime = false;
                if (this.ui.Option("Sort by time", this.sortByTime))
                    this.sortByTime = true;
            }
        }

        ImGui.SetCursorScreenPos(at);
        ImGui.Dummy(new Vector2(right - at.X, height));
    }

    private void DrawIcon(uint icon, Vector2 at, float size)
    {
        // Fetched every frame, never cached or disposed.
        var wrap = Plugin.TextureProvider.GetFromGameIcon(new GameIconLookup(icon)).GetWrapOrEmpty();
        ImGui.GetWindowDrawList().AddImageRounded(wrap.Handle, at, at + new Vector2(size), Vector2.Zero, Vector2.One, ImGui.GetColorU32(Vector4.One), this.ui.S(Radius.X050));
    }

    private (Icon Icon, Vector4 Color) Severity(DiagnosticSeverity severity) => severity switch
    {
        DiagnosticSeverity.Error => (Icon.Alert, this.ui.Colors.Danger),
        DiagnosticSeverity.Warning => (Icon.Warning, this.ui.Colors.Warning),
        _ => (Icon.Info, this.ui.Colors.Accent),
    };

    /// <summary>
    /// The table's columns: where each starts and its width, in screen pixels. A wider table spells the problem out next to
    /// its icon, and then shows the sheet's cell too; both are always in the pane.
    /// </summary>
    private readonly record struct EntryColumns(
        (float X, float Width) Time,
        (float X, float Width) Mechanic,
        (float X, float Width) Press,
        (float X, float Width) Check,
        (float X, float Width) Source,
        float Delete)
    {
        public static EntryColumns For(Ui ui, float width)
        {
            var gap = ui.S(Space.X150);
            var time = ui.S(56);
            var delete = width - ui.S(Sizes.ControlCompact) - ui.S(Space.X100);
            var source = width >= ui.S(900) ? ui.S(112) : 0;
            var spelled = width >= ui.S(720);
            var fixedCheck = spelled ? 0 : ui.S(Sizes.Icon);
            var x = ui.S(Space.X200);
            var free = delete - x - time - source - fixedCheck - ((source > 0 ? 5 : 4) * gap);
            var mechanic = MathF.Floor(free * (spelled ? 0.32f : 0.46f));
            var press = MathF.Floor(free * (spelled ? 0.38f : 0.54f));
            var check = spelled ? free - mechanic - press : fixedCheck;
            var mechanicAt = x + time + gap;
            var pressAt = mechanicAt + mechanic + gap;
            var checkAt = pressAt + press + gap;
            return new((x, time), (mechanicAt, mechanic), (pressAt, press), (checkAt, check), (checkAt + check + gap, source), delete);
        }
    }

    // ---- The pane: the selected entry, the import's notes, the phase times ----------------

    private void DrawPane(ReviewModel model)
    {
        var tabs = new List<(string Name, Pane Pane)> { ("Entry", Pane.Entry) };
        if (model.GlobalIssues.Count > 0)
            tabs.Add(($"Notes ({model.GlobalIssues.Count.ToString(CultureInfo.InvariantCulture)})", Pane.Notes));
        if (model.PhaseZeros.Count > 0 || model.PhaseSpread.Count > 0)
            tabs.Add(("Phase times", Pane.PhaseTimes));
        if (tabs.Count > 1)
        {
            var current = Math.Max(0, tabs.FindIndex(t => t.Pane == this.pane));
            this.pane = tabs[this.ui.Tabs("##pane", tabs.Select(t => t.Name).ToArray(), current)].Pane;
            this.ui.Gap(Space.X200);
        }
        else
        {
            this.pane = Pane.Entry;
        }

        switch (this.pane)
        {
            case Pane.Notes:
                this.DrawGlobalIssues(model);
                break;
            case Pane.PhaseTimes:
                this.DrawPhaseTimes(model);
                break;
            default:
                this.DrawEntry(model, model.Rows.FirstOrDefault(r => r.Uid == this.selectedUid));
                break;
        }

        this.ui.Gap(Space.X200);
    }

    private void DrawGlobalIssues(ReviewModel model)
    {
        this.ui.Muted("About the whole import");
        foreach (var issue in model.GlobalIssues)
        {
            var (icon, color) = this.Severity(issue.Severity);
            var where = string.IsNullOrWhiteSpace(issue.Src) ? string.Empty : $" [{ShortSource(issue.Src)}]";
            this.ui.Gap(Space.X150);
            this.ui.Notice(icon, issue.Message + where, color, TextStyle.Subhead);
        }
    }

    private void DrawPhaseTimes(ReviewModel model)
    {
        var fight = model.Fight;
        var preset = this.calibrationKey.Length > 0 && fight.Calibration.TryGetValue(this.calibrationKey, out var values) ? values : null;
        this.ui.Muted(
            "Where each phase's 0:00 of the sheet falls on the fight timeline, and the largest misfit of its rows." +
            (preset != null ? $" Preset: {this.calibrationKey}." : string.Empty));
        var phases = model.PhaseZeros.Keys.Union(model.PhaseSpread.Keys, StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => fight.GetPhase(p)?.Start ?? double.MaxValue)
            .ToList();
        foreach (var phase in phases)
        {
            this.ui.Gap(Space.X150);
            this.ui.Hairline();
            this.ui.Gap(Space.X150);
            this.ui.Text(fight.GetPhase(phase)?.Name ?? phase, TextStyle.Label);
            var line = "0:00 at " + (model.PhaseZeros.TryGetValue(phase, out var zero) ? FormatClock(zero) : "?");
            if (preset != null)
                line += ", preset " + (preset.TryGetValue(phase, out var p) ? FormatClock(p) : "none");
            this.ui.Muted(line);
            if (!model.PhaseSpread.TryGetValue(phase, out var spread))
                continue;
            var misfit = $"Largest misfit {spread.ToString("0.0", CultureInfo.InvariantCulture)} s";
            this.ui.Notice(spread > 3 ? Icon.Warning : Icon.Check, misfit, spread > 3 ? this.ui.Colors.Warning : this.ui.Colors.Success, TextStyle.Subhead);
        }
    }

    private void DrawMechanicChoices(ReviewModel model, ReviewRow row)
    {
        this.MenuSearch("Search mechanics…", ref this.mechanicFilter);
        var filter = this.mechanicFilter.Trim();
        var fight = model.Fight;
        string? lastPhase = null;
        foreach (var m in fight.Mechanics)
        {
            if (filter.Length > 0 && !MechanicMatches(m, filter))
                continue;
            if (!string.Equals(m.Phase, lastPhase, StringComparison.OrdinalIgnoreCase))
            {
                lastPhase = m.Phase;
                this.ui.OptionGroup(fight.GetPhase(m.Phase)?.Name ?? m.Phase);
            }

            var selected = string.Equals(m.Id, row.Entry.Mechanic, StringComparison.OrdinalIgnoreCase);
            if (this.ui.Option($"{FormatClock(m.Hit)}  {m.Name}##{m.Id}", selected))
                model.SetMechanic(row, m.Id);
            if (ImGui.IsItemHovered())
            {
                var aliases = m.Aliases.Count > 0 ? "\nAlso called: " + string.Join("; ", m.Aliases.Take(8)) : string.Empty;
                this.ui.Tooltip($"{m.Id} ({LlmPrompt.KindName(m.Kind)}){aliases}");
            }
        }
    }

    private static bool MechanicMatches(Mechanic m, string filter) =>
        m.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
        m.Id.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
        m.Aliases.Any(a => a.Contains(filter, StringComparison.OrdinalIgnoreCase));

    /// <summary>The form for the selected entry; every change applies to the review at once.</summary>
    private void DrawEntry(ReviewModel model, ReviewRow? row)
    {
        if (row == null)
        {
            this.ui.Muted("Choose an entry in the table to see and change it.");
            return;
        }

        using var id = ImRaii.PushId(row.Uid);
        var entry = row.Entry;
        var l = this.Labels(model, row);
        foreach (var issue in row.Issues)
        {
            var (icon, color) = this.Severity(issue.Severity);
            this.ui.Notice(icon, (issue.FromImporter ? "Import: " : "Check: ") + issue.Message, color, TextStyle.Subhead);
            this.ui.Gap(Space.X150);
        }

        this.ui.Muted("For " + l.Who);
        this.ui.Gap(Space.X200);
        this.DrawMechanicField(model, row, l);
        this.ui.Gap(Space.X200);
        this.DrawTimingFields(model, row, l);
        this.ui.Gap(Space.X200);
        this.DrawItemEditor(model, row);
        if (l.LaterItems.Length > 0)
            this.ui.Hint("Pressed later: " + l.LaterItems);

        this.ui.Gap(Space.X200);
        this.ui.Label("Target");
        var target = entry.Target ?? string.Empty;
        if (this.ui.Input("##target", ref target, 128, compact: true))
            model.SetTarget(row, target);
        this.ui.Gap(Space.X200);
        this.ui.Label("Note");
        var note = entry.Note ?? string.Empty;
        if (this.ui.Input("##note", ref note, 256, compact: true))
            model.SetNote(row, note);

        this.ui.Gap(Space.X100);
        var optional = entry.Optional;
        if (this.ui.Checkbox("Optional", ref optional, "Shown, but never counted as missed."))
            model.SetOptional(row, optional);
        var whenReady = entry.WhenReady;
        if (this.ui.Checkbox("When ready", ref whenReady, "Press at the planned time, or as soon as it comes off cooldown."))
            model.SetWhenReady(row, whenReady);
        var atPhaseEnd = entry.AtPhaseEnd;
        if (this.ui.Checkbox("Phase end", ref atPhaseEnd, "For a call such as \"as P3 dies\" at the end of its phase. If the phase is pushed early, it is shown at the transition instead of being skipped."))
            model.SetAtPhaseEnd(row, atPhaseEnd);

        if (!string.IsNullOrWhiteSpace(entry.Detail))
        {
            this.ui.Gap(Space.X200);
            this.ui.Label("Notes from the sheet");
            this.ui.Text(entry.Detail, TextStyle.Subhead);
        }

        if (entry.Src is { Length: > 0 } src)
        {
            this.ui.Gap(Space.X200);
            this.ui.Label("Source");
            var text = SheetText.CellText(this.source?.Document, src);
            this.ui.Muted(text != null ? $"{src}: {text.ReplaceLineEndings(" / ")}" : src);
        }
    }

    private void DrawMechanicField(ReviewModel model, ReviewRow row, RowLabels l)
    {
        var entry = row.Entry;
        var mechanic = model.MechanicOf(row);
        this.ui.Label("Mechanic");
        using (var menu = this.ui.Select("##mechanic", mechanic?.Name ?? (string.IsNullOrWhiteSpace(entry.Mechanic) ? "Choose a mechanic" : entry.Mechanic), compact: true, invalid: mechanic == null))
        {
            if (menu)
                this.DrawMechanicChoices(model, row);
        }

        if (mechanic == null)
        {
            this.ui.Error(string.IsNullOrWhiteSpace(entry.Mechanic) ? "No mechanic: choose one." : $"Unknown mechanic \"{entry.Mechanic}\": choose one.");
            return;
        }

        var hits = mechanic.Hits.Count > 0 ? mechanic.Hits : [mechanic.Hit];
        this.ui.Hint($"{l.PhaseName}, {LlmPrompt.KindName(mechanic.Kind)}; hit{(hits.Count > 1 ? "s" : string.Empty)} at {string.Join(", ", hits.Select(FormatClock))}");
        if (hits.Count < 2)
            return;

        var hitIndex = Math.Clamp(entry.HitIndex ?? 0, 0, hits.Count - 1);
        this.ui.Gap(Space.X200);
        this.ui.Label("Hit");
        using (var menu = this.ui.Select("##hit", HitLabel(hitIndex), compact: true))
        {
            if (!menu)
                return;
            for (var i = 0; i < hits.Count; i++)
            {
                if (this.ui.Option($"{HitLabel(i)}##hit{i}", i == hitIndex))
                    model.SetHitIndex(row, i == 0 ? null : i);
            }
        }

        string HitLabel(int i) => $"Hit {(i + 1).ToString(CultureInfo.InvariantCulture)} ({FormatClock(hits[i])})";
    }

    private void DrawTimingFields(ReviewModel model, ReviewRow row, RowLabels l)
    {
        var entry = row.Entry;
        var automatic = entry.Offset == null;
        var offset = entry.Offset ?? l.AutoOffset;
        this.ui.Label("Seconds from the hit");
        var origin = ImGui.GetCursorScreenPos();
        var gap = this.ui.S(Space.X100);
        var number = MathF.Floor((this.ui.Width - gap) * 0.42f);
        var value = (float)offset;
        if (this.ui.Number("##offset", ref value, 0.1f, -300f, 300f, "%+.1f s", compact: true, width: number))
            model.SetOffset(row, value);
        ImGui.SetCursorScreenPos(origin + new Vector2(number + gap, 0));
        using (var menu = this.ui.Select("##timing", automatic ? "Automatic" : offset == 0 ? "At the hit" : "Own timing", compact: true))
        {
            if (menu)
            {
                if (this.ui.Option("Automatic (from the action)", automatic))
                    model.SetOffset(row, null);
                if (this.ui.Option("At the hit (0 s)", !automatic && offset == 0))
                    model.SetOffset(row, 0);
                if (this.ui.Option("Own timing", !automatic && offset != 0) && automatic)
                    model.SetOffset(row, offset);
            }
        }

        this.ui.Hint((l.Press is { } press ? $"Press at {FormatClock(press)} on the fight timeline. " : string.Empty) + "Negative is before the hit. Drag the number, or Ctrl+click it to type.");
    }

    /// <summary>
    /// What to press, item by item: an action can be changed, a note replaced by the action it stands for (and then
    /// remembered as a personal alias), items removed and actions added, from the actions of the entry's job.
    /// </summary>
    private void DrawItemEditor(ReviewModel model, ReviewRow row)
    {
        var entry = row.Entry;
        var job = model.JobOf(row, this.plugin.Frame.Job);
        var actions = model.ActionsFor(job);
        var gameData = this.plugin.GameData;
        this.ui.Label(entry.Seq && entry.Do.Count > 1 ? "Press, in this order" : "Press");
        if (entry.Do.Count == 0)
        {
            this.ui.Muted("Nothing yet");
            this.ui.Gap(Space.X100);
        }

        var side = this.ui.S(Sizes.ControlCompact);
        var gap = this.ui.S(Space.X100);
        for (var i = 0; i < entry.Do.Count; i++)
        {
            var item = entry.Do[i];
            using var id = ImRaii.PushId(i);
            var at = ImGui.GetCursorScreenPos();
            var x = 0f;
            if (ReminderText.ItemIcon(item, gameData) is not 0 and var icon)
            {
                this.DrawIcon(icon, at, side);
                x = side + gap;
            }

            // The field changes the action; without a list to choose from it is only its name.
            var name = item.IsNote ? $"\"{item.Note}\"" : ReminderText.ItemName(item, gameData);
            var width = this.ui.Width - x - side - this.ui.S(Space.X050);
            ImGui.SetCursorScreenPos(at + new Vector2(x, 0));
            if (actions.Count == 0)
            {
                this.ui.TextAt(at + new Vector2(x, this.ui.S(6)), name, TextStyle.Subhead, this.ui.Colors.Ink, width);
            }
            else if (this.DrawActionPicker("##item", name, item.Action, width, actions, out var chosen))
            {
                model.SetItem(row, i, PlanItem.ForAction(chosen.Id, chosen.Name));
                this.aliasOffer = item.IsNote && PersonalAliases.From(item.Note, chosen.Name, job) is { } alias ? (row.Uid, alias, false) : null;
            }

            ImGui.SetCursorScreenPos(new Vector2(this.ui.Right - side, at.Y));
            var remove = this.ui.IconButton("##remove", Icon.Close, "Remove", compact: true);
            ImGui.SetCursorScreenPos(at + new Vector2(0, side));
            ImGui.Dummy(Vector2.Zero);
            if (item.IsNote)
            {
                this.ui.Gap(Space.X050);
                this.ui.Notice(Icon.Info, "A note is shown but not tracked. Choose an action to replace it.", this.ui.Colors.Accent);
            }

            this.ui.Gap(Space.X100);
            if (remove)
            {
                model.RemoveItem(row, i);
                break;
            }
        }

        if (actions.Count == 0)
        {
            this.ui.Muted(
                job == Job.None
                    ? "Unknown job: switch to the job whose calls these are to pick its actions."
                    : "The action list did not load: see Problems in /mitcue.",
                TextStyle.Caption);
        }
        else if (this.DrawActionPicker("##add", "Add an action…", null, 0, actions, out var added))
        {
            model.AddItem(row, PlanItem.ForAction(added.Id, added.Name));
        }

        this.DrawAliasOffer(row);
    }

    /// <summary>A menu of <paramref name="actions"/> with a search box; true when one was picked.</summary>
    private bool DrawActionPicker(string id, string current, uint? selected, float width, IReadOnlyList<ActionInfo> actions, out ActionInfo chosen)
    {
        chosen = null!;
        using var menu = this.ui.Select(id, current, compact: true, width: width);
        if (!menu)
            return false;

        this.MenuSearch("Search actions…", ref this.actionFilter);
        var filter = this.actionFilter.Trim();
        var picked = false;
        foreach (var action in actions)
        {
            if (filter.Length > 0 && !action.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                continue;
            if (this.ui.Option($"{action.Name}  ({LlmPrompt.KindName(action.Kind)})##{action.Id.ToString(CultureInfo.InvariantCulture)}", action.Id == selected))
            {
                chosen = action;
                picked = true;
            }
        }

        return picked;
    }

    /// <summary>The search box at the top of an open menu, empty and ready to type in when the menu opens.</summary>
    private void MenuSearch(string example, ref string filter)
    {
        if (ImGui.IsWindowAppearing())
        {
            filter = string.Empty;
            ImGui.SetKeyboardFocusHere();
        }

        this.ui.Input("##search", ref filter, 64, example, compact: true);
        this.ui.Gap(Space.X050);
    }

    /// <summary>After a note was replaced: offer to remember the shorthand, then say it was saved (with an undo).</summary>
    private void DrawAliasOffer(ReviewRow row)
    {
        if (this.aliasOffer is not { } offer || offer.Uid != row.Uid)
            return;

        var alias = offer.Alias;
        var meaning = $"\"{alias.Token}\" = {string.Join(" + ", alias.Actions)}{(alias.Job != null ? $" for {alias.Job}" : string.Empty)}";
        var aliases = this.plugin.Config.UserAliases;
        this.ui.Gap(Space.X150);
        if (!offer.Saved)
        {
            this.ui.Notice(Icon.Info, $"Read {meaning} in later imports too?", this.ui.Colors.Accent);
            this.ui.Gap(Space.X100);
            if (this.ui.Button("Remember it", compact: true))
            {
                PersonalAliases.Upsert(aliases, alias);
                this.ApplyPersonalAliases();
                this.aliasOffer = (offer.Uid, alias, true);
            }

            return;
        }

        this.ui.Notice(Icon.Check, $"Remembered {meaning}: later imports read it.", this.ui.Colors.Success);
        this.ui.Gap(Space.X100);
        if (this.ui.Button("Forget it", compact: true))
        {
            PersonalAliases.Remove(aliases, alias);
            this.plugin.Data.Aliases?.RemoveUser(alias.Token);
            this.ApplyPersonalAliases();
            this.aliasOffer = (offer.Uid, alias, false);
        }
    }

    private void ApplyPersonalAliases()
    {
        this.plugin.SaveConfig();
        this.plugin.Data.ApplyUserAliases();
    }

    private RowLabels Labels(ReviewModel model, ReviewRow row)
    {
        if (this.labels.TryGetValue(row.Uid, out var cached) && cached.Version == row.Version)
            return cached;

        var entry = row.Entry;
        var gameData = this.plugin.GameData;
        var mechanic = model.MechanicOf(row);
        var names = entry.Do.Select(i => ReminderText.ItemName(i, gameData)).Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
        var joiner = entry.Seq ? " → " : " + ";
        var issues = row.Issues.OrderByDescending(i => i.Severity).ToList();
        var who = WhoText(entry.Who);
        var phaseName = mechanic != null ? model.Fight.GetPhase(mechanic.Phase)?.Name ?? mechanic.Phase : string.Empty;

        var mechanicText = mechanic?.Name ?? (string.IsNullOrWhiteSpace(entry.Mechanic) ? "No mechanic" : "? " + entry.Mechanic);
        var hitText = mechanic != null && entry.HitIndex is > 0 ? $"hit {(entry.HitIndex.Value + 1).ToString(CultureInfo.InvariantCulture)}" : null;

        // The column by its name alone; the form has the job and slot too.
        var column = entry.Who?.Assignee is { } assignee && !string.IsNullOrWhiteSpace(assignee) ? assignee.Trim() : who;

        var flags = new List<string>(4);
        if (entry.Optional)
            flags.Add("Optional");
        if (entry.WhenReady)
            flags.Add("When ready");
        if (entry.AtPhaseEnd)
            flags.Add("Phase end");
        if (ReminderText.TargetAndNote(entry) is { } extras)
            flags.Add(extras);

        var autoOffset = model.AutoOffset(row);
        var hit = mechanic?.HitAt(entry.HitIndex ?? 0);

        // Items pressed later than the entry (TimingRules.ForEntry): a series floor or a later hit of their own, or last.
        var laterItems = string.Empty;
        if (hit is { } at && model.ItemPressTimes(row) is { } presses)
        {
            var press = at + (entry.Offset ?? autoOffset);
            laterItems = string.Join("; ", entry.Do.Select((item, i) => (Item: item, At: presses[i]))
                .Where(x => x.At > press + 0.005)
                .GroupBy(x => Math.Round(x.At, 2))
                .Select(g => $"{string.Join(", ", g.Select(x => ReminderText.ItemName(x.Item, gameData)))} at {FormatClock(g.Key)} ({FormatOffset(g.Key - at)})"));
        }

        var labels = new RowLabels
        {
            Version = row.Version,
            Phase = mechanic?.Phase.ToUpperInvariant() ?? "?",
            PhaseName = phaseName,
            Mechanic = mechanicText,
            MechanicKnown = mechanic != null,
            Details = string.Join(" · ", new[] { FormatOffset(entry.Offset ?? autoOffset) + (entry.Offset == null ? " auto" : string.Empty), hitText, row.Edited ? "edited" : null, column }.OfType<string>()),
            Items = names.Count > 0 ? string.Join(joiner, names) : "Nothing to press",
            Flags = string.Join(" · ", flags),
            OnlyNotes = entry.Do.Count > 0 && entry.Do.All(i => i.IsNote),
            Icons = entry.Do.Select(i => ReminderText.ItemIcon(i, gameData)).Where(i => i != 0).Distinct().Take(3).ToList(),
            Who = who,
            Src = ShortSource(entry.Src),
            Worst = row.Worst,
            Problems = issues.Count == 0 ? string.Empty : issues[0].Message + (issues.Count > 1 ? $" (+{(issues.Count - 1).ToString(CultureInfo.InvariantCulture)})" : string.Empty),
            ProblemsLong = string.Join("\n", issues.Select(i => $"{i.Severity}: {i.Message}{(i.FromImporter ? " (import)" : string.Empty)}")),
            AutoOffset = autoOffset,
            Press = hit is { } h ? h + (entry.Offset ?? autoOffset) : null,
            LaterItems = laterItems,
            Search = string.Join(
                '\n',
                mechanicText,
                hitText ?? string.Empty,
                entry.Mechanic,
                phaseName,
                string.Join(' ', names),
                who,
                entry.Src ?? string.Empty,
                entry.Target ?? string.Empty,
                entry.Note ?? string.Empty,
                string.Join(' ', issues.Select(i => i.Message))).ToLowerInvariant(),
        };
        this.labels[row.Uid] = labels;
        return labels;
    }

    /// <summary>Display strings of one review row, rebuilt when the row changes.</summary>
    private sealed class RowLabels
    {
        public int Version { get; init; }

        public string Phase { get; init; } = string.Empty;

        public string PhaseName { get; init; } = string.Empty;

        public string Mechanic { get; init; } = string.Empty;

        /// <summary>The line under <see cref="Mechanic"/>: the offset from the hit, a later hit, whether the entry was edited, and whose it is.</summary>
        public string Details { get; init; } = string.Empty;

        public bool MechanicKnown { get; init; }

        public string Items { get; init; } = string.Empty;

        /// <summary>The line under <see cref="Items"/>: the entry's flags, target and note.</summary>
        public string Flags { get; init; } = string.Empty;

        public bool OnlyNotes { get; init; }

        public List<uint> Icons { get; init; } = [];

        public string Who { get; init; } = string.Empty;

        public string Src { get; init; } = string.Empty;

        public DiagnosticSeverity? Worst { get; init; }

        public string Problems { get; init; } = string.Empty;

        public string ProblemsLong { get; init; } = string.Empty;

        public double AutoOffset { get; init; }

        public double? Press { get; init; }

        /// <summary>The items pressed later than the entry, with their press times ("" when none is).</summary>
        public string LaterItems { get; init; } = string.Empty;

        public string Search { get; init; } = string.Empty;
    }
}
