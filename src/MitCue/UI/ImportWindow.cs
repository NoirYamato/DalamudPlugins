using System.Globalization;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using MitCue.Core;
using MitCue.Core.Actions;
using MitCue.Core.Fights;
using MitCue.Core.Import;
using MitCue.Core.Plans;
using MitCue.Import;
using MitCue.Plans;
using MitCue.Runtime;
using MitCue.UI.Kit;
using MitCue.Util;

namespace MitCue.UI;

/// <summary>
/// The import window (DESIGN §6, milestone 4), step by step:
/// 1. Source: a Google Sheets/Docs link (downloaded on "Fetch"), cells pasted from Google Sheets, or plan YAML pasted back
///    from an AI chat (with a "Copy AI prompt" button for that route);
/// 2. Options: fight, tabs, columns, plan name, calibration preset, what "/" between actions means (defaults from a
///    trial import);
/// 3. Review: every entry with its mechanic, timing, actions, who, flags, problems and source cell; mechanic, offset,
///    flags and what to press can be edited (a fixed note can be remembered as a personal alias) and entries deleted;
/// 4. Save: stored with <see cref="PlanStore.Save"/>, optionally made the active plan for the current job, with the
///    column choice that shows every call of the player's columns (<see cref="ImportColumns"/>).
/// The steps stand above the page as a breadcrumb and its actions below it in a bar, so both stay while it scrolls
/// (docs/UI.md). Downloads, workbook parsing and imports run on background tasks (<see cref="BackgroundJobs"/>); results come back on
/// the framework thread, and the options cannot change while a job runs. Nothing here throws out of <see cref="Draw"/>.
/// </summary>
internal sealed partial class ImportWindow : Window, IDisposable
{
    /// <summary>Byte capacity of the paste boxes (the ImGui default of 512 bytes is far too small for a sheet).</summary>
    private const int PasteBoxBytes = 1024 * 1024;

    /// <summary>Height of the paste boxes.</summary>
    private const float PasteBoxHeight = 160;

    /// <summary>Label of the trial import job (the Options step's tab check).</summary>
    private const string AnalysisLabel = "Looking at the tabs...";

    /// <summary>ID of the "replace the review?" dialog.</summary>
    private const string ReplaceDialog = "##replaceReview";

    private static readonly string[] StepNames = ["Source", "Options", "Review", "Save"];
    private static readonly string[] SourceModes = ["Google Sheets or Docs link", "Paste cells", "AI route"];

    private readonly Plugin plugin;
    private readonly Ui ui;
    private readonly BackgroundJobs jobs;
    private readonly SheetFetcher fetcher = new();
    private readonly TextBox pasteBox = new(PasteBoxBytes);
    private readonly TextBox yamlBox = new(PasteBoxBytes);

    private Step step = Step.Source;
    private SourceMode mode = SourceMode.Link;
    private string? drawError;
    private WindowClass windowClass;
    private Step? shownStep;
    private bool stepChanged;
    private string status = string.Empty;
    private Tone statusTone;

    // "Replace the review?" confirmation.
    private Action? pendingReplace;
    private string pendingReplaceWhat = string.Empty;
    private bool openReplacePopup;

    // Source step.
    private string linkText = string.Empty;
    private char separator = '\t';
    private string pasteTabName = string.Empty;
    private LoadedSource? source;
    private int sourceVersion;

    // AI route.
    private string promptFightKey = string.Empty;
    private readonly SortedSet<Job> promptJobs = [];
    private bool promptIncludeSource = true;
    private string promptMessage = string.Empty;

    // Options step.
    private string fightKey = string.Empty;
    private ImportAnalysis? analysis;
    private readonly TrialImportTracker trial = new();
    private readonly HashSet<string> selectedTabs = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> selectedColumns = new(StringComparer.OrdinalIgnoreCase);
    private bool tabsTouched;
    private bool columnsTouched;
    private string planName = string.Empty;
    private bool planNameTouched;
    private string calibrationKey = string.Empty;
    private SlashReading slashes = SlashReading.Auto;
    private string? defaultTabsBasis;

    // Save step.
    private bool setActive = true;
    private string? replaceId;
    private ColumnChoice? columnChoice;
    private (ReviewModel? Model, int Revision, Job Job, string? ReplaceId, int StoreRevision, string? Slot, ulong Party) columnChoiceKey;

    /// <summary>Creates the (closed) window.</summary>
    public ImportWindow(Plugin plugin)
        : base("MitCue: import a plan###MitCueImport")
    {
        this.plugin = plugin;
        this.ui = plugin.Ui;
        this.jobs = new BackgroundJobs(this.PostToFramework, ex => plugin.Errors.Report("import.callback", "Finishing an import step", ex));
        this.Size = new Vector2(980, 700);
        this.SizeCondition = ImGuiCond.FirstUseEver;
        this.SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(640, 420),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    private enum Step
    {
        Source,
        Options,
        Review,
        Save,
    }

    private enum SourceMode
    {
        Link,
        Paste,
        Yaml,
    }

    /// <summary>Opens the window (and brings it to the front).</summary>
    public void Open()
    {
        this.IsOpen = true;
        this.BringToFront();
    }

    /// <inheritdoc/>
    public override void OnOpen()
    {
        try
        {
            this.plugin.Data.EnsureLoaded();
            this.plugin.Plans.EnsureLoaded();
            if (this.promptJobs.Count == 0 && this.plugin.Frame.Job != Job.None)
                this.promptJobs.Add(this.plugin.Frame.Job);
        }
        catch (Exception ex)
        {
            this.plugin.Errors.Report("ui.import.open", "Opening the import window", ex);
        }
    }

    /// <inheritdoc/>
    public override void OnClose()
    {
        // No background work while the window is closed; what was loaded stays for the next time (a cancelled tab check
        // runs again when the window opens).
        if (this.jobs.Busy && !this.trial.Running)
            this.SetStatus($"\"{this.jobs.Current?.TrimEnd('.')}\" was cancelled when the window closed.", true);
        this.CancelJob(byPlayer: false);
    }

    /// <inheritdoc/>
    public override void PreDraw() => this.ui.PushTheme(this.WindowName);

    /// <inheritdoc/>
    public override void PostDraw() => this.ui.PopTheme();

    /// <inheritdoc/>
    public override void Draw()
    {
        try
        {
            // Returns at once when loaded; reloads after Debug > Reload data while the window is open.
            this.plugin.Data.EnsureLoaded();
            this.plugin.Plans.EnsureLoaded();
            this.DrawContent();
            this.drawError = null;
        }
        catch (Exception ex)
        {
            this.plugin.Errors.Report("ui.import", "Drawing the import window", ex);
            this.drawError = ErrorReporter.Describe(ex);
        }

        if (this.drawError != null)
            this.ui.Banner(Tone.Danger, "Something went wrong in this window", this.drawError).Dispose();
        this.ui.EndTheme();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this.jobs.Dispose();
        this.fetcher.Dispose();
    }

    private static string Plural(int count, string singular, string? plural = null) =>
        count.ToString(CultureInfo.InvariantCulture) + " " + (count == 1 ? singular : plural ?? singular + "s");

    private void PostToFramework(Action action)
    {
        var queued = Plugin.Framework.RunOnFrameworkThread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                this.plugin.Errors.Report("import.callback", "Finishing an import step", ex);
            }
        });

        // The action never throws; a queue that fails (the plugin unloading) must not leave an unobserved task exception.
        queued.ContinueWith(t => _ = t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }

    private void SetStatus(string message, bool isError)
    {
        this.status = message;
        this.statusTone = isError ? Tone.Danger : Tone.Info;
    }

    private void SetWarning(string message)
    {
        this.status = message;
        this.statusTone = Tone.Warning;
    }

    /// <summary>Cancels the running job; a cancelled tab check runs again (see <see cref="TrialImportTracker"/>).</summary>
    private void CancelJob(bool byPlayer)
    {
        this.jobs.Cancel();
        this.trial.JobCancelled(byPlayer);
    }

    /// <summary>
    /// Runs <paramref name="action"/>, which replaces the review, after asking when the review has changes the player
    /// would lose (going back to Options and importing again starts a new review).
    /// </summary>
    private void ConfirmReplaceReview(string what, Action action)
    {
        if (this.review is not { EditCount: > 0 })
        {
            action();
            return;
        }

        this.pendingReplace = action;
        this.pendingReplaceWhat = what;
        this.openReplacePopup = true;
    }

    private void DrawReplaceDialog()
    {
        // Opened here, at the window's top level: a popup belongs to the ids it is opened under.
        if (this.openReplacePopup)
        {
            this.openReplacePopup = false;
            ImGui.OpenPopup(ReplaceDialog);
        }

        using var dialog = this.ui.Dialog(ReplaceDialog, "Replace the review?");
        if (!dialog)
            return;

        var edits = this.review?.EditCount ?? 0;
        this.ui.Text($"{this.pendingReplaceWhat} starts a new review. Your changes to {Plural(edits, "entry", "entries")} in the current review would be lost.");
        switch (this.ui.DialogActions("Keep my review", "Replace the review", ButtonKind.Danger))
        {
            case true:
                var action = this.pendingReplace;
                this.pendingReplace = null;
                action?.Invoke();
                break;
            case false:
                this.pendingReplace = null;
                if (this.review != null)
                    this.step = Step.Review;
                break;
        }
    }

    // ---- The window: steps, page, actions --------------------------------------------------

    private void DrawContent()
    {
        this.windowClass = WindowClasses.Of(ImGui.GetWindowWidth() / this.ui.Scale);
        if (!this.CanGoTo(this.step))
            this.step = Step.Source;

        // A button of the page or the bar changes the step for the next frame.
        var shown = this.step;
        this.stepChanged = shown != this.shownStep;
        if (this.stepChanged && this.shownStep == Step.Save)
            this.SetStatus(string.Empty, false); // why the plan was not saved: only of interest there
        this.shownStep = shown;
        var origin = ImGui.GetCursorScreenPos();
        var area = ImGui.GetContentRegionAvail();
        this.DrawHeader(shown, area.X);

        var bar = this.HasActions(shown) ? this.ui.ActionBarHeight : 0;
        ImGui.SetCursorScreenPos(new Vector2(origin.X, ImGui.GetCursorScreenPos().Y));
        var size = new Vector2(area.X, Math.Max(1, origin.Y + area.Y - bar - ImGui.GetCursorScreenPos().Y));
        if (this.status.Length > 0 && this.ui.PinnedBanner("##dismissStatus", this.statusTone, this.status, this.windowClass, ref size))
            this.status = string.Empty;

        switch (shown)
        {
            case Step.Source:
                this.DrawSource(size);
                break;
            case Step.Options:
                this.DrawOptions(size);
                break;
            case Step.Review:
                this.DrawReview(size);
                break;
            default:
                this.DrawSave(size);
                break;
        }

        if (bar > 0)
        {
            ImGui.SetCursorScreenPos(new Vector2(origin.X, origin.Y + area.Y - bar));
            using (this.ui.ActionBar(this.windowClass))
                this.DrawActions(shown);
        }

        this.DrawReplaceDialog();
    }

    /// <summary>Space above a page: its first line belongs to the title, unless a banner stands between them.</summary>
    private float PageTop => this.status.Length > 0 ? Space.X200 : Space.X050;

    private bool CanGoTo(Step target) => target switch
    {
        Step.Source => true,
        Step.Options => this.source != null,
        Step.Review or Step.Save => this.review != null,
        _ => false,
    };

    /// <summary>The path through the steps with the running job at its end, and the step's title.</summary>
    private void DrawHeader(Step shown, float available)
    {
        var (start, width) = this.ui.Content(available, this.windowClass);
        ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vector2(start, this.ui.S(Space.X200)));
        using (this.ui.Region(width))
        {
            var line = ImGui.GetCursorScreenPos();
            Span<bool> open = stackalloc bool[StepNames.Length];
            for (var i = 0; i < open.Length; i++)
                open[i] = !this.jobs.Busy && this.CanGoTo((Step)i);
            var next = this.ui.Steps(StepNames, (int)shown, open);
            if (next != (int)shown)
                this.step = (Step)next;
            this.DrawJob(line + new Vector2(width, 0));
            this.ui.Gap(Space.X050);
            if (shown == Step.Review)
            {
                this.DrawReviewTitle(this.review!);
            }
            else
            {
                this.ui.Text(
                    shown switch
                    {
                        Step.Source => "Import a plan",
                        Step.Options => "Choose what to import",
                        _ => "Save the plan",
                    },
                    TextStyle.Title1);
            }
        }
    }

    /// <summary>What runs in the background, with a way to stop it. Short jobs are over before anyone could read it.</summary>
    /// <param name="end">The top right corner of its place.</param>
    private void DrawJob(Vector2 end)
    {
        var elapsed = this.jobs.Busy ? (DateTime.UtcNow - this.jobs.StartedUtc).TotalSeconds : 0;
        if (elapsed < 0.3)
            return;

        const string cancel = "Cancel";
        var text = $"{this.jobs.Current} ({elapsed.ToString("0", CultureInfo.InvariantCulture)} s)";
        var gap = this.ui.S(Space.X200);
        var button = this.ui.ButtonWidth(cancel);
        var inset = this.ui.S(Space.X200); // the button's own room, so that its word ends at the page's edge
        var after = ImGui.GetCursorScreenPos();
        this.ui.TextAt(end - new Vector2(button - (2 * inset) + gap + this.ui.Measure(text, TextStyle.Subhead).X, 0), text, TextStyle.Subhead, this.ui.Colors.InkSecondary);
        ImGui.SetCursorScreenPos(end + new Vector2(inset - button, -this.ui.S((Sizes.ControlCompact - 20) / 2)));
        bool pressed;
        using (this.ui.Region(button))
            pressed = this.ui.Button(cancel, ButtonKind.Plain, compact: true);
        if (pressed)
        {
            var wasTabCheck = this.trial.Running;
            this.CancelJob(byPlayer: true);
            if (wasTabCheck)
                this.SetWarning("The tab check was cancelled, so your tabs and columns were not chosen for you. Press \"Check the tabs\" below to run it.");
            else
                this.SetStatus("Cancelled.", false);
        }

        ImGui.SetCursorScreenPos(after);
    }

    private bool HasActions(Step shown) => shown switch
    {
        Step.Options => this.plugin.Data.FightList.Count > 0,
        _ => true,
    };

    private void DrawActions(Step shown)
    {
        switch (shown)
        {
            case Step.Source:
                this.DrawSourceActions();
                break;
            case Step.Options:
                this.DrawOptionsActions();
                break;
            case Step.Review:
                this.DrawReviewActions();
                break;
            default:
                this.DrawSaveActions();
                break;
        }
    }

    // ---- Step 1: source ------------------------------------------------------------------

    private void DrawSource(Vector2 size)
    {
        using var page = this.ui.Page("##source", size, this.windowClass, this.PageTop, this.stepChanged);
        if (!page)
            return;

        using var form = this.ui.Region(Math.Min(this.ui.Width, this.ui.S(Sizes.Measure)));
        this.ui.Muted(this.source == null || this.mode == SourceMode.Yaml
            ? "Import your raid's mitigation plan. You check every entry before it is saved, and can fix its mechanic, its timing and what to press."
            : $"Loaded: {this.source.Describe()}. Continue to its options, or load another source.");
        this.ui.Gap(Space.X300);
        this.mode = (SourceMode)this.ui.Tabs("##sourceMode", SourceModes, (int)this.mode);
        this.ui.Gap(Space.X300);
        switch (this.mode)
        {
            case SourceMode.Link:
                this.DrawLinkSource();
                break;
            case SourceMode.Paste:
                this.DrawPasteSource();
                break;
            default:
                this.DrawYamlSource();
                break;
        }
    }

    private void DrawSourceActions()
    {
        // What was loaded before is one press away; loading something else is then the second choice.
        var load = ButtonKind.Primary;
        if (this.source != null && this.mode != SourceMode.Yaml)
        {
            load = ButtonKind.Secondary;
            using (this.ui.Disabled(this.jobs.Busy))
            {
                if (this.ui.Button("Continue to options", ButtonKind.Primary))
                    this.step = Step.Options;
            }
        }

        switch (this.mode)
        {
            case SourceMode.Link:
                using (this.ui.Disabled(this.jobs.Busy || !GoogleLinks.TryParse(this.linkText, out _, out _)))
                {
                    if (this.ui.Button("Fetch", load))
                        this.Fetch();
                }

                break;
            case SourceMode.Paste:
                using (this.ui.Disabled(this.pasteBox.IsBlank || this.jobs.Busy))
                {
                    if (this.ui.Button("Read the cells", load))
                        this.ConfirmReplaceReview("Reading the cells", () => this.StartReadPaste(null));
                    if (this.source is { Kind: "paste" } pasted && this.ui.Button("Add as another tab"))
                        this.ConfirmReplaceReview("Adding a tab", () => this.StartReadPaste(pasted));
                }

                break;
            default:
                using (this.ui.Disabled(this.yamlBox.IsBlank || this.jobs.Busy))
                {
                    if (this.ui.Button("Check the YAML and review", load))
                        this.ConfirmReplaceReview("Reading the YAML", this.StartParseYaml);
                }

                break;
        }
    }

    private void Fetch()
    {
        if (!this.jobs.Busy && GoogleLinks.TryParse(this.linkText, out var link, out _) && link != null)
            this.ConfirmReplaceReview("Loading the link", () => this.StartFetch(link));
    }

    private void DrawLinkSource()
    {
        var blank = string.IsNullOrWhiteSpace(this.linkText);
        var parsed = GoogleLinks.TryParse(this.linkText, out var link, out var linkError);
        this.ui.Label("Link");
        if (this.ui.Input("##link", ref this.linkText, 4096, "https://docs.google.com/spreadsheets/d/…", invalid: !blank && !parsed, flags: ImGuiInputTextFlags.EnterReturnsTrue))
            this.Fetch();
        if (parsed && link != null)
        {
            var what = link.IsSheet
                ? "The whole workbook is downloaded as .xlsx, with its colours (grey = optional is kept)."
                : "The document is downloaded as a web page: its tables become tabs, the rest a \"Text\" tab (its plain text when the page is too large).";
            this.ui.Hint(GoogleLinks.Describe(link) + ". " + what);
        }
        else if (blank)
        {
            this.ui.Hint("From the browser's address bar, or Share > Copy link. The sheet or doc must be shared as \"Anyone with the link\" (Viewer).");
        }
        else
        {
            this.ui.Error(linkError ?? "This is not a Google Sheets or Docs link.");
        }

        this.ui.Gap(Space.X200);
        using (this.ui.Row())
        {
            if (this.ui.Button("Paste link"))
                this.linkText = (ImGui.GetClipboardText() ?? string.Empty).Trim();
            if (parsed && link != null)
            {
                if (this.ui.Button("Open in browser", ButtonKind.Plain))
                    Dalamud.Utility.Util.OpenLink(link.BrowserUrl);
                if (ImGui.IsItemHovered())
                    this.ui.Tooltip("Check the sharing settings or which tabs hold the plan.");
            }
        }

        this.ui.Gap(Space.X300);
        this.ui.Muted("MitCue downloads it only when you press Fetch, and only from docs.google.com.");
        this.ui.Gap(Space.X050);
        this.ui.Muted("Not shared publicly? Copy the cells in Google Sheets and use \"Paste cells\" instead.");
    }

    private void DrawPasteSource()
    {
        this.ui.Text(
            "In Google Sheets, select the plan's cells including the header row (the row with the column names, e.g. MT, OT, H1 WHM) " +
            "and copy them (Ctrl+C). Then press \"Paste from clipboard\", or click into the box and press Ctrl+V.",
            TextStyle.Subhead);
        this.ui.Gap(Space.X200);
        using (this.ui.Row())
        {
            if (this.ui.Button("Paste from clipboard"))
            {
                var text = (ImGui.GetClipboardText() ?? string.Empty).ReplaceLineEndings("\n");
                this.pasteBox.Set(text);
                this.separator = ImportPipeline.GuessSeparator(text);
            }

            if (this.ui.Button("Clear##paste", ButtonKind.Plain))
                this.pasteBox.Set(string.Empty);
        }

        this.ui.Gap(Space.X200);
        this.ui.Label("Cells");
        if (this.ui.TextArea(this.ui.S(PasteBoxHeight), size => this.pasteBox.Draw("##pasteBox", size, ImGuiInputTextFlags.AllowTabInput), this.pasteBox.Truncated))
            this.separator = ImportPipeline.GuessSeparator(this.pasteBox.Text);
        if (this.pasteBox.Truncated)
            this.ui.Error("The text is cut: it is too long for the box.");
        else if (this.pasteBox.Lines > 0)
            this.ui.Hint($"{Plural(this.pasteBox.Lines, "line")}, {(this.pasteBox.Bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture)} KB");

        this.ui.Gap(Space.X300);
        this.Pair(
            () =>
            {
                this.ui.Label("Columns separated by");
                using var menu = this.ui.Select("##separator", this.separator == ',' ? "Comma (CSV)" : "Tab (copied from Google Sheets)");
                if (!menu)
                    return;
                if (this.ui.Option("Tab (copied from Google Sheets)", this.separator == '\t'))
                    this.separator = '\t';
                if (this.ui.Option("Comma (CSV)", this.separator == ','))
                    this.separator = ',';
            },
            () =>
            {
                this.ui.Label("Tab name (optional)", "The name of the tab these cells come from. The review shows it with each entry's cell; a phase name such as P3 also helps to find the phase.");
                this.ui.Input("##pasteTab", ref this.pasteTabName, 64, "P3");
            });

        this.ui.Gap(Space.X200);
        this.ui.Muted(
            this.source is { Kind: "paste" } pasted
                ? $"\"Add as another tab\" adds these cells to the {Plural(pasted.Document.Tabs.Count, "tab")} read before ({string.Join(", ", pasted.Document.Tabs.Select(t => t.Name))}). \"Read the cells\" starts over."
                : "A plan over several tabs: paste one tab at a time, \"Read the cells\" for the first and \"Add as another tab\" for the others.",
            TextStyle.Caption);
    }

    /// <summary>Two short fields side by side.</summary>
    private void Pair(Action first, Action second)
    {
        var gap = this.ui.S(Space.X200);
        var width = MathF.Floor((this.ui.Width - gap) / 2f);
        var origin = ImGui.GetCursorScreenPos();
        using (this.ui.Region(width))
            first();
        var bottom = ImGui.GetItemRectMax().Y;
        ImGui.SetCursorScreenPos(origin + new Vector2(width + gap, 0));
        using (this.ui.Region(width))
            second();
        ImGui.SetCursorScreenPos(new Vector2(origin.X, Math.Max(bottom, ImGui.GetItemRectMax().Y)));
        ImGui.Dummy(Vector2.Zero);
    }

    private void StartFetch(GoogleLink link)
    {
        this.SetStatus(string.Empty, false);
        var fetcher = this.fetcher;
        this.jobs.Run(
            link.IsSheet ? "Downloading the sheet..." : "Downloading the document...",
            ct => ImportPipeline.LoadLinkAsync(fetcher, link, ct),
            this.OnSourceLoaded,
            ex => this.SetStatus(ImportPipeline.Explain(ex, "Downloading"), true));
    }

    private void StartReadPaste(LoadedSource? addTo)
    {
        this.SetStatus(string.Empty, false);
        var text = this.pasteBox.Text;
        var sep = this.separator;
        var name = this.pasteTabName;
        this.jobs.RunSync(
            addTo != null ? "Adding the pasted tab..." : "Reading the pasted cells...",
            _ => ImportPipeline.LoadPasted(text, sep, addTo, name),
            loaded =>
            {
                this.pasteTabName = string.Empty;
                this.OnSourceLoaded(loaded);
            },
            ex => this.SetStatus(ImportPipeline.Explain(ex, "Reading pasted cells"), true));
    }

    private void OnSourceLoaded(LoadedSource loaded)
    {
        this.source = loaded;
        this.sourceVersion++;
        this.analysis = null;
        this.trial.Retry();
        this.selectedTabs.Clear();
        this.selectedColumns.Clear();
        this.tabsTouched = false;
        this.columnsTouched = false;
        this.planNameTouched = false;
        this.planName = DefaultPlanName(loaded, null);
        this.review = null;
        this.replaceId = null;

        var data = this.plugin.Data;
        var fight = data.FightForTerritory(this.plugin.Frame.Territory) ?? data.GetFight(this.fightKey) ?? data.GetFight("top") ?? data.FightList.FirstOrDefault();
        this.fightKey = fight?.Key ?? string.Empty;
        this.calibrationKey = fight != null ? ImportPipeline.GuessCalibration(fight, loaded.Document.Title) ?? string.Empty : string.Empty;
        this.slashes = SlashReading.Auto;
        foreach (var tab in loaded.Document.Tabs)
            this.selectedTabs.Add(tab.Name);

        var message = $"Loaded {loaded.Describe()}.";
        if (loaded.LinkedTab != null && loaded.Document.Tabs.Count > 1)
            message += $" Your link points at the tab \"{loaded.LinkedTab}\".";
        if (loaded.Warning != null)
            this.SetWarning(message + " " + loaded.Warning);
        else
            this.SetStatus(string.Empty, false); // the Options step says what was loaded
        this.step = Step.Options;
    }

    private static string DefaultPlanName(LoadedSource loaded, string? column)
    {
        var title = loaded.Kind == "paste"
            ? "Pasted plan " + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : loaded.Document.Title;
        return string.IsNullOrWhiteSpace(column) ? title : $"{title} ({column})";
    }

    // ---- AI route ------------------------------------------------------------------------

    private void DrawYamlSource()
    {
        var data = this.plugin.Data;
        this.ui.Text(
            "For layouts MitCue cannot read: let any AI chat (ChatGPT, Claude, Gemini, …) convert the plan, then paste its answer here. " +
            "The answer is checked like an import: unknown mechanics or actions, and actions your job cannot use at the fight's level, are flagged in the review.",
            TextStyle.Subhead);
        this.ui.Gap(Space.X400);
        this.ui.SectionTitle("1. Copy the prompt");
        this.ui.Gap(Space.X200);

        if (this.promptFightKey.Length == 0 || data.GetFight(this.promptFightKey) == null)
        {
            var fight = (this.fightKey.Length > 0 ? data.GetFight(this.fightKey) : null)
                        ?? data.FightForTerritory(this.plugin.Frame.Territory) ?? data.GetFight("top") ?? data.FightList.FirstOrDefault();
            this.promptFightKey = fight?.Key ?? string.Empty;
        }

        this.Pair(
            () =>
            {
                this.ui.Label("Fight");
                this.DrawFightMenu("##promptFight", ref this.promptFightKey);
            },
            () =>
            {
                this.ui.Label("Jobs");
                this.DrawJobPicker();
            });

        this.ui.Gap(Space.X100);
        if (this.source != null)
        {
            this.ui.Checkbox(
                $"Include the text of {this.source.Describe()}##promptSource",
                ref this.promptIncludeSource,
                "The prompt then contains the plan itself (the tabs chosen in Options), so you only paste one thing into the chat. Otherwise paste the plan into the chat after the prompt.");
        }
        else
        {
            this.ui.Muted("Tip: load the sheet first (link or paste) to include its text in the prompt. Otherwise paste the plan into the chat after the prompt.", TextStyle.Caption);
        }

        this.ui.Gap(Space.X200);
        var promptFight = data.GetFight(this.promptFightKey);
        using (this.ui.Disabled(promptFight == null || this.promptJobs.Count == 0))
        {
            if (this.ui.Button("Copy AI prompt") && promptFight != null && this.promptJobs.Count > 0)
                this.CopyPrompt(promptFight);
        }

        if (promptFight == null)
        {
            this.ui.Error(data.FightList.Count == 0 ? "Fight data is not available in this build." : "Choose a fight.");
        }
        else if (this.promptJobs.Count == 0)
        {
            this.ui.Error("Choose at least one job.");
        }
        else if (this.promptMessage.Length > 0)
        {
            this.ui.Gap(Space.X100);
            this.ui.Notice(Icon.Check, this.promptMessage, this.ui.Colors.Success);
        }

        this.ui.Gap(Space.X600);
        this.ui.SectionTitle("2. Paste the answer");
        this.ui.Gap(Space.X200);
        using (this.ui.Row())
        {
            if (this.ui.Button("Paste from clipboard##yaml"))
                this.yamlBox.Set((ImGui.GetClipboardText() ?? string.Empty).ReplaceLineEndings("\n"));
            if (this.ui.Button("Clear##yaml", ButtonKind.Plain))
                this.yamlBox.Set(string.Empty);
        }

        this.ui.Gap(Space.X200);
        this.ui.Label("The AI's answer");
        this.ui.TextArea(this.ui.S(PasteBoxHeight), size => this.yamlBox.Draw("##yamlBox", size, ImGuiInputTextFlags.AllowTabInput), this.yamlBox.Truncated);
        if (this.yamlBox.Truncated)
            this.ui.Error("The text is cut: it is too long for the box.");
        this.ui.Hint("Text around the ```yaml block of the answer is ignored. MitCue plan files (YAML or JSON) can be pasted here too.");
    }

    private void DrawJobPicker()
    {
        var label = this.promptJobs.Count == 0 ? "Choose jobs" : string.Join(", ", this.promptJobs);
        using var menu = this.ui.Select("##promptJobs", label);
        if (!menu)
            return;

        foreach (var role in new[] { Role.Healer, Role.Tank, Role.Melee, Role.PhysicalRanged, Role.Caster })
        {
            this.ui.OptionGroup(role switch
            {
                Role.PhysicalRanged => "Physical ranged",
                Role.Caster => "Caster",
                _ => role.ToString(),
            });
            foreach (var job in Jobs.All.Where(j => Jobs.RoleOf(j) == role && j is not (Job.BLU or Job.BST)).OrderBy(j => j.ToString(), StringComparer.Ordinal))
            {
                var on = this.promptJobs.Contains(job);
                if (this.ui.OptionCheck($"{job} ({Jobs.FullName(job)})##pj{(int)job}", ref on))
                {
                    if (on)
                        this.promptJobs.Add(job);
                    else
                        this.promptJobs.Remove(job);
                    this.promptMessage = string.Empty;
                }
            }
        }
    }

    private void CopyPrompt(FightDefinition fight)
    {
        var data = this.plugin.Data;
        var jobsList = this.promptJobs.ToList();
        var notes = new List<string>();

        IReadOnlyList<PromptAction> actions = [];
        if (data.ActionsLoaded)
        {
            try
            {
                actions = LlmPrompt.ActionsFor(data.Actions, jobsList, fight.SyncLevel);
            }
            catch (Exception ex)
            {
                notes.Add("(The action list is not available: " + ImportPipeline.Explain(ex, "The action list") + ")");
            }
        }

        IReadOnlyList<PromptAlias> aliases = [];
        if (data.Aliases != null)
        {
            try
            {
                aliases = LlmPrompt.AliasesFor(data.Aliases, jobsList);
            }
            catch (Exception ex)
            {
                notes.Add("(The alias list is not available: " + ImportPipeline.Explain(ex, "The alias list") + ")");
            }
        }
        else
        {
            notes.Add("(The alias list is not available in this build: use the action names.)");
        }

        string? sourceText = null;
        if (this.source != null && this.promptIncludeSource)
        {
            var tabs = this.selectedTabs.Count > 0 ? this.selectedTabs.ToList() : null;
            sourceText = SheetText.ForPrompt(this.source.Document, tabs);
        }

        // With the sheet's text, the reading of "/" and of a plain "Seraph" MitCue's importer uses for it, so the AI reads the
        // sheet the same way.
        var (slashes, slashesChosen) = sourceText != null ? PromptSlashes(this.slashes, this.analysis) : (null, false);
        var prompt = LlmPrompt.Build(new LlmPromptInput
        {
            Fight = fight,
            Jobs = jobsList,
            Actions = actions,
            Aliases = aliases,
            SourceText = sourceText,
            SourceUrl = this.source?.Url,
            PlanName = this.source != null ? DefaultPlanName(this.source, null) : null,
            Slot = this.plugin.Config.DefaultSlot,
            DataNote = notes.Count > 0 ? string.Join(' ', notes) : null,
            Slashes = slashes,
            SlashesChosen = slashesChosen,
            SeraphNumbered = sourceText != null && PromptSeraph(this.analysis),
        });

        ImGui.SetClipboardText(prompt);
        var kb = (Encoding.UTF8.GetByteCount(prompt) / 1024.0).ToString("0", CultureInfo.InvariantCulture);
        var tokens = (prompt.Length / 4000.0).ToString("0", CultureInfo.InvariantCulture);
        this.promptMessage = sourceText != null
            ? $"Copied ({kb} KB, about {tokens}k tokens, plan included). Paste it into an AI chat."
            : $"Copied ({kb} KB, about {tokens}k tokens). Paste it into an AI chat, then paste your plan after it.";
        if (notes.Count > 0)
            this.promptMessage += " Some data was missing: " + string.Join(' ', notes);
    }

    /// <summary>
    /// What MitCue's importer reads "/" between two actions of one job as in the loaded sheet, for the AI prompt
    /// (<see cref="LlmPromptInput.Slashes"/>): the Options step's Slashes choice, else the sheet's own reading from the
    /// trial import (every tab counts, so it is the same for the tabs in the prompt); null when neither is known (the trial
    /// import has not run, or could not).
    /// </summary>
    internal static (SlashReading? Reading, bool Chosen) PromptSlashes(SlashReading choice, ImportAnalysis? analysis) =>
        choice != SlashReading.Auto ? (choice, true) : (analysis is { Available: true } ? analysis.DocumentSlashes : null, false);

    /// <summary>
    /// Whether the AI prompt says that a plain "Seraph" means "Seraph1" in the loaded sheet
    /// (<see cref="LlmPromptInput.SeraphNumbered"/>): the trial import found that the sheet numbers its Seraph calls (every
    /// tab counts, so it holds for the tabs in the prompt); false when it did not, or did not run.
    /// </summary>
    internal static bool PromptSeraph(ImportAnalysis? analysis) => analysis is { Available: true, SeraphNumbered: true };

    private void StartParseYaml()
    {
        this.SetStatus(string.Empty, false);
        var text = this.yamlBox.Text;
        this.jobs.RunSync(
            "Reading the YAML...",
            _ => ImportPipeline.ParseYaml(text),
            this.OnYamlParsed,
            ex => this.SetStatus(ImportPipeline.Explain(ex, "Reading plan YAML"), true));
    }

    private void OnYamlParsed(MitPlan plan)
    {
        var data = this.plugin.Data;
        var fromPlan = string.IsNullOrWhiteSpace(plan.Fight) ? null : data.GetFight(plan.Fight);
        var fight = fromPlan ?? data.GetFight(this.promptFightKey);
        if (fight == null)
        {
            this.SetStatus(
                data.FightList.Count == 0
                    ? "Fight data is not available in this build, so the plan cannot be checked."
                    : $"The plan is for an unknown fight \"{plan.Fight}\". Choose the fight under \"1. Copy the prompt\" and try again.",
                true);
            return;
        }

        var model = new ReviewModel(plan, fight, data.Actions, data.ActionsLoaded, ReviewOrigin.Yaml);
        plan.Fight = fight.Key;
        if (string.IsNullOrWhiteSpace(plan.Name))
            plan.Name = $"AI-converted plan ({fight.Key.ToUpperInvariant()})";
        plan.Source ??= new PlanSource();
        if (string.IsNullOrWhiteSpace(plan.Source.Kind) || plan.Source.Kind == "paste")
            plan.Source.Kind = "llm";
        plan.Source.Url ??= this.promptIncludeSource ? this.source?.Url : null;
        plan.Source.Imported ??= DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        this.StartReview(model, plan.Name);
        this.SetStatus(string.Empty, false); // the review's title has the counts
    }

    // ---- Step 2: options -----------------------------------------------------------------

    private void DrawOptions(Vector2 size)
    {
        var src = this.source!;
        var data = this.plugin.Data;
        var doc = src.Document;
        using var page = this.ui.Page("##options", size, this.windowClass, this.PageTop, this.stepChanged);
        if (!page)
            return;

        this.ui.Muted("Source: " + src.Describe());
        if (src.Note != null)
            this.ui.Muted(src.Note, TextStyle.Caption);

        if (data.FightList.Count == 0)
        {
            this.ui.Gap(Space.X300);
            this.ui.Banner(Tone.Danger, null, "Fight data (data/fights) is not available in this build, so plans cannot be imported yet. See Problems in /mitcue.").Dispose();
            return;
        }

        if (data.GetFight(this.fightKey) == null)
            this.fightKey = (data.GetFight("top") ?? data.FightList[0]).Key;

        // While a job runs (the tab check or the import), the options stay as they are: an import uses the options it
        // started with, and its result would not match changed ones.
        var busy = this.jobs.Busy;
        var key = string.Empty;
        this.ui.Section(this.windowClass, "Fight", null, () =>
        {
            var fight = data.GetFight(this.fightKey)!;
            using (this.ui.Disabled(busy))
            {
                this.ui.Label("Fight");
                if (this.DrawFightMenu("##fight", ref this.fightKey))
                {
                    fight = data.GetFight(this.fightKey)!;
                    this.calibrationKey = ImportPipeline.GuessCalibration(fight, doc.Title) ?? string.Empty;
                }
            }

            this.ui.Hint($"Level {fight.SyncLevel.ToString(CultureInfo.InvariantCulture)}, {Plural(fight.Mechanics.Count, "mechanic")}");

            // Trial import of everything, for the tab and column lists (again when the fight changes).
            key = fight.Key + "|" + this.sourceVersion.ToString(CultureInfo.InvariantCulture);
            if (this.trial.ShouldStart(key, busy))
                this.StartAnalysis(src, fight, key);
        });

        this.ui.Section(this.windowClass, "Tabs", "The tabs of the source that hold your plan.", () =>
        {
            using (this.ui.Disabled(this.jobs.Busy))
                this.DrawTabChoices(doc, key);
        });

        this.ui.Section(this.windowClass, "Columns", "Whose calls to import. In game you pick which column is yours.", () =>
        {
            using (this.ui.Disabled(this.jobs.Busy))
                this.DrawColumnChoices();
        });

        this.ui.Section(this.windowClass, "Plan", null, () =>
        {
            using (this.ui.Disabled(this.jobs.Busy))
                this.DrawPlanOptions(data.GetFight(this.fightKey)!);
        });

        this.ui.Section(this.windowClass, "Not reading it right?", null, () =>
        {
            this.ui.Text("An AI chat can convert layouts that MitCue cannot read. The prompt it needs is ready to copy.", TextStyle.Subhead);
            this.ui.Gap(Space.X200);
            using (this.ui.Disabled(this.jobs.Busy))
            {
                if (this.ui.Button("Use the AI route"))
                {
                    this.mode = SourceMode.Yaml;
                    this.promptFightKey = this.fightKey;
                    this.promptIncludeSource = true;
                    this.step = Step.Source;
                }
            }
        });
    }

    private void DrawOptionsActions()
    {
        var data = this.plugin.Data;
        if (data.GetFight(this.fightKey) is not { } fight || this.source is not { } src)
            return;

        var (canImport, why) = this.CanImport(data);
        using (this.ui.Disabled(!canImport || this.jobs.Busy))
        {
            if (this.ui.Button("Import and review", ButtonKind.Primary) && canImport)
                this.ConfirmReplaceReview("Importing again", () => this.StartImport(src, fight));
        }

        if (!canImport && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            this.ui.Tooltip(why);

        using (this.ui.Disabled(this.jobs.Busy))
        {
            if (this.review is { Origin: ReviewOrigin.Importer } && this.ui.Button("Back to the review"))
                this.step = Step.Review;
            if (this.ui.Button("Change source", ButtonKind.Plain))
                this.step = Step.Source;
        }
    }

    private void DrawPlanOptions(FightDefinition fight)
    {
        this.ui.Label("Plan name");
        if (this.ui.Input("##planName", ref this.planName, 200))
            this.planNameTouched = true;

        this.ui.Gap(Space.X300);
        this.ui.Label("Calibration preset");
        using (var menu = this.ui.Select("##calibration", this.calibrationKey.Length == 0 ? "Automatic" : this.calibrationKey))
        {
            if (menu)
            {
                if (this.ui.Option("Automatic", this.calibrationKey.Length == 0))
                    this.calibrationKey = string.Empty;
                foreach (var preset in fight.Calibration.Keys.OrderBy(k => k, StringComparer.Ordinal))
                {
                    if (this.ui.Option(preset, this.calibrationKey == preset))
                        this.calibrationKey = preset;
                }
            }
        }

        this.ui.Hint(
            "Sheets write times from the pull or from each phase's start. MitCue fits each phase's start from the rows it recognises; " +
            "for known sheets (e.g. carry_the_clear) measured start times are used when the fit is not possible. Leave it on automatic unless the review shows odd times.");

        this.ui.Gap(Space.X300);
        this.ui.Label("Slashes", SlashesHelp);
        using (var menu = this.ui.Select("##slashes", SlashLabel(this.slashes)))
        {
            if (menu)
            {
                foreach (var reading in new[] { SlashReading.Auto, SlashReading.Either, SlashReading.All })
                {
                    if (this.ui.Option(SlashLabel(reading), this.slashes == reading))
                        this.slashes = reading;
                }
            }
        }

        this.ui.Hint("What \"X/Y\" between two actions of one job means.");
    }

    /// <summary>
    /// The Slashes choice's help: the importer's automatic reading exactly (PlanImporter's "slash-reading" diagnostic says
    /// the same with the cells it counted).
    /// </summary>
    internal const string SlashesHelp =
        "What \"X/Y\" between two actions of one job means. Automatic: all of them when no cell joins actions another way " +
        "(\"+\", \",\", \"&\", \";\", \"|\", an arrow, a spaced \" / \", a line break or a gap of three or more spaces) " +
        "and at least two cells list several actions of one job with \"/\", one of them three or more (Soil/Reci/Deploy/Whisper); " +
        "else either one (TBN/Oblation next to \"Living Dead + ...\"). " +
        "The cells of every tab count, whichever tabs and columns you import. The review's notes about the whole import say " +
        "which reading was used.";

    /// <summary>The Slashes choice as the menu shows it.</summary>
    internal static string SlashLabel(SlashReading reading) => reading switch
    {
        SlashReading.Either => "Either one (TBN/Oblation)",
        SlashReading.All => "All of them (Soil/Succor)",
        _ => "Automatic",
    };

    private (bool Ok, string Why) CanImport(Data.CoreData data)
    {
        if (data.Aliases == null)
            return (false, "The alias dictionary did not load (see Problems in /mitcue).");
        if (this.analysis == null)
            return (false, this.trial.Running ? "Looking at the tabs first..." : "Check the tabs first (\"Check the tabs\" above).");
        if (this.selectedTabs.Count == 0)
            return (false, "Choose at least one tab.");
        if (this.analysis is { Available: true } a && a.ColumnsIn(this.selectedTabs).Count > 0 && this.ChosenColumns().Count == 0)
            return (false, "Choose at least one column.");
        return (true, string.Empty);
    }

    private List<string> ChosenColumns()
    {
        if (this.analysis is not { Available: true } a)
            return [];
        return a.ColumnsIn(this.selectedTabs).Where(c => this.selectedColumns.Contains(c.Key)).Select(c => c.Key).ToList();
    }

    private void DrawTabChoices(SheetDocument doc, string key)
    {
        var c = this.ui.Colors;
        var a = this.analysis;
        if (a == null)
        {
            if (this.trial.Running)
            {
                this.ui.Muted(AnalysisLabel);
            }
            else
            {
                using var notice = this.ui.Banner(
                    this.trial.CancelledByPlayer(key) ? Tone.Warning : Tone.Info,
                    null,
                    this.trial.CancelledByPlayer(key) ? "The tab check was cancelled: your tabs and columns were not chosen for you." : "The tabs have not been checked yet.");
                this.ui.Gap(Space.X150);
                if (this.ui.Button("Check the tabs", compact: true))
                    this.trial.Retry();
            }

            this.ui.Gap(Space.X200);
        }
        else if (!a.Available)
        {
            this.ui.Banner(Tone.Warning, null, a.Reason ?? "The tabs could not be analysed.").Dispose();
            this.ui.Gap(Space.X200);
            if (!this.tabsTouched)
            {
                this.ui.Muted(this.defaultTabsBasis != null
                    ? $"Chosen from the tabs' header rows: {this.defaultTabsBasis}. Tick other tabs if your plan continues there."
                    : "Every tab with content is ticked: untick the tabs that are not part of your plan, so the AI prompt holds each call once.");
                this.ui.Gap(Space.X200);
            }
        }

        var repeated = a is { Available: true } ? a.RepeatedTabs(this.selectedTabs) : new Dictionary<string, string>();
        using (this.ui.Card(this.windowClass, flush: true))
        {
            // Tab, rows, entries, columns: the numbers end at their column's end.
            var pad = this.ui.S(Space.X200);
            var gap = this.ui.S(Space.X200);
            var inner = this.ui.Width - (2 * pad);
            var rows = MathF.Ceiling(this.ui.Measure("Rows", TextStyle.Label).X);
            var entries = MathF.Ceiling(this.ui.Measure("Entries", TextStyle.Label).X);
            var name = MathF.Floor((inner - rows - entries - (3 * gap)) * 0.48f);
            var rowsAt = name + gap;
            var entriesAt = rowsAt + rows + gap;
            var foundAt = entriesAt + entries + gap;
            var found = inner - foundAt;
            this.ui.TableHeader(pad, [("Tab", 0), ("Rows", rowsAt), ("Entries", entriesAt), ("Columns found", foundAt)], first: true);
            for (var i = 0; i < doc.Tabs.Count; i++)
            {
                var tab = doc.Tabs[i];
                var stats = a?.Tabs.FirstOrDefault(t => string.Equals(t.Name, tab.Name, StringComparison.OrdinalIgnoreCase));
                using var id = ImRaii.PushId(i);
                if (i > 0)
                    this.ui.Hairline();
                var at = ImGui.GetCursorScreenPos() + new Vector2(pad, this.ui.S(Space.X050));
                ImGui.SetCursorScreenPos(at);
                var on = this.selectedTabs.Contains(tab.Name);
                var linked = this.source?.LinkedTab != null && doc.Tabs.Count > 1 && string.Equals(this.source.LinkedTab, tab.Name, StringComparison.OrdinalIgnoreCase);
                using (this.ui.Region(name))
                {
                    if (this.ui.Checkbox(tab.Name + "##tab", ref on, linked ? "Your link points here" : null))
                    {
                        if (on)
                            this.selectedTabs.Add(tab.Name);
                        else
                            this.selectedTabs.Remove(tab.Name);
                        this.tabsTouched = true;
                        this.ApplyDefaultColumns();
                    }
                }

                // Every cell starts beside the first line of the tab's name, which stands 2 lower with a hint, and 6 higher
                // when it needs more lines. A list of columns that needs more lines makes the row higher.
                var bottom = ImGui.GetItemRectMax().Y;
                var wrapped = !linked && bottom - at.Y > this.ui.S(Sizes.Control) + 1;
                var first = at.Y + this.ui.S(linked ? Space.X150 + 2 : wrapped ? Space.X050 + 2 : Space.X150);
                var known = stats != null && a!.Available;
                Number(rowsAt + rows, (stats?.NonEmptyRows ?? SheetText.NonEmptyRows(tab)).ToString(CultureInfo.InvariantCulture), c.Ink);
                Number(entriesAt + entries, known ? stats!.Entries.ToString(CultureInfo.InvariantCulture) : "?", known ? c.Ink : c.InkSecondary);
                var text = stats is { Columns.Count: > 0 } ? string.Join(", ", stats.Columns) : a is { Available: true } ? "No plan rows found" : string.Empty;
                if (text.Length > 0)
                {
                    var height = this.ui.Measure(text, TextStyle.Subhead, found).Y;
                    this.ui.Block(new Vector2(at.X + foundAt, first), text, TextStyle.Subhead, stats is { Columns.Count: > 0 } ? c.Ink : c.InkSecondary, found);
                    bottom = Math.Max(bottom, first + height + this.ui.S(Space.X100));
                }

                ImGui.SetCursorScreenPos(new Vector2(at.X, bottom));
                if (on && repeated.TryGetValue(tab.Name, out var other))
                {
                    using (this.ui.Region(inner))
                        this.ui.Notice(Icon.Warning, $"Repeats most calls of \"{other}\": choose one of them to avoid duplicates.", c.Warning);
                    bottom = ImGui.GetItemRectMax().Y + this.ui.S(Space.X100);
                }

                ImGui.SetCursorScreenPos(new Vector2(at.X - pad, bottom));
                this.ui.Gap(Space.X050);

                void Number(float end, string value, Vector4 color) =>
                    this.ui.TextAt(new Vector2(at.X + end - this.ui.Measure(value, TextStyle.Subhead).X, first), value, TextStyle.Subhead, color);
            }
        }

        if (this.selectedTabs.Count == 0)
            this.ui.Error("Choose at least one tab.");
    }

    private void DrawColumnChoices()
    {
        var a = this.analysis;
        if (a is not { Available: true })
        {
            this.ui.Muted("Columns are found during the import; every column is imported.");
            return;
        }

        var columns = a.ColumnsIn(this.selectedTabs);
        var anyone = a.AnyoneColumnsIn(this.selectedTabs);
        if (columns.Count == 0 && anyone.Count == 0)
        {
            this.ui.Muted("No columns with calls in the chosen tabs.");
            return;
        }

        this.ui.Muted("The number is how many entries a column has. Tip: also import your co-healer's column to see their calls, dimmed.", TextStyle.Caption);
        this.ui.Gap(Space.X100);
        var job = this.plugin.Frame.Job;
        var mine = ImportAnalysis.PlayerColumns(columns, job, this.plugin.Config.DefaultSlot).Select(c => c.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Side by side when there are many: LPDU's sheet for TOP has 26.
        var gap = this.ui.S(Space.X400);
        var origin = ImGui.GetCursorScreenPos();
        var across = columns.Count > 4 && this.ui.Width >= this.ui.S(520) ? 2 : 1;
        var cell = MathF.Floor((this.ui.Width - ((across - 1) * gap)) / across);
        var bottom = origin.Y;
        var top = origin.Y;
        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            if (i % across == 0)
                top = bottom;
            var at = new Vector2(origin.X + ((i % across) * (cell + gap)), top);
            var count = a.EntriesOf(column.Key, this.selectedTabs).ToString(CultureInfo.InvariantCulture);
            var countWidth = this.ui.Measure(count, TextStyle.Subhead).X;
            var isMine = mine.Contains(column.Key);
            var end = countWidth + this.ui.S(Space.X150) + (isMine ? this.ui.StatusWidth("You", null) + this.ui.S(Space.X100) : 0);
            var on = this.selectedColumns.Contains(column.Key);
            ImGui.SetCursorScreenPos(at);
            using (this.ui.Region(cell - end))
            {
                if (this.ui.Checkbox(AssigneeLabel(column) + "##col" + column.Key, ref on))
                {
                    if (on)
                        this.selectedColumns.Add(column.Key);
                    else
                        this.selectedColumns.Remove(column.Key);
                    this.columnsTouched = true;
                    this.UpdateDefaultPlanName();
                }
            }

            bottom = Math.Max(bottom, ImGui.GetItemRectMax().Y);
            var middle = MathF.Floor((ImGui.GetItemRectMin().Y + ImGui.GetItemRectMax().Y - this.ui.S(20)) / 2f);
            this.ui.TextAt(new Vector2(at.X + cell - countWidth, middle), count, TextStyle.Subhead, this.ui.Colors.InkSecondary);
            if (isMine)
                this.ui.StatusAt(new Vector2(at.X + cell - end + this.ui.S(Space.X150), middle), Tone.Info, "You");
        }

        ImGui.SetCursorScreenPos(new Vector2(origin.X, bottom));
        ImGui.Dummy(Vector2.Zero);
        if (columns.Count > 0 && this.ChosenColumns().Count == 0)
            this.ui.Error("Choose at least one column.");

        // A column for anyone ("Extras") is no player's: its calls are for the jobs they name, always imported.
        foreach (var (header, entries) in anyone)
        {
            this.ui.Gap(Space.X100);
            this.ui.Muted($"Always imported: {header}, {Plural(entries, "call")} for the jobs they name");
        }
    }

    private static string AssigneeLabel(Assignee a)
    {
        var details = new List<string>(2);
        if (!string.IsNullOrWhiteSpace(a.Slot))
            details.Add(a.Slot);
        if (a.Job is { } job && job != Job.None)
            details.Add(job.ToString());
        return details.Count > 0 && !string.Equals(string.Join(" ", details), a.Key, StringComparison.OrdinalIgnoreCase)
            ? $"{a.Key} ({string.Join(", ", details)})"
            : a.Key;
    }

    private void StartAnalysis(LoadedSource src, FightDefinition fight, string key)
    {
        this.trial.Start(key);
        this.analysis = null;
        var data = this.plugin.Data;
        if (data.Aliases == null)
        {
            this.OnAnalysis(src, key, ImportAnalysis.Unavailable(src.Document, "The alias dictionary did not load, so the importer cannot run (see Problems in /mitcue)."));
            return;
        }

        var options = OptionsFor(fight, data.Actions, data.Aliases, src.Url, this.calibrationKey, this.slashes, DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        this.jobs.RunSync(
            AnalysisLabel,
            _ => ImportPipeline.Analyze(src.Document, options),
            result => this.OnAnalysis(src, key, result),
            ex => this.OnAnalysis(src, key, ImportAnalysis.Unavailable(src.Document, ImportPipeline.Explain(ex, "The sheet importer"))));
    }

    private void OnAnalysis(LoadedSource src, string key, ImportAnalysis result)
    {
        if (!ReferenceEquals(this.source, src) || !this.trial.IsCurrent(key))
            return;
        this.trial.Finished(key);
        this.analysis = result;
        this.ApplyDefaults(result);
    }

    private void ApplyDefaults(ImportAnalysis result)
    {
        var job = this.plugin.Frame.Job;
        var slot = this.plugin.Config.DefaultSlot;
        if (!this.tabsTouched)
        {
            this.selectedTabs.Clear();
            string? basis = null;
            var tabs = result.Available
                ? result.DefaultTabs(job, slot, this.source?.LinkedTab)
                : result.HeaderDefaultTabs(job, slot, this.source?.LinkedTab, out basis);
            this.defaultTabsBasis = basis;
            foreach (var name in tabs)
                this.selectedTabs.Add(name);
        }

        if (!this.columnsTouched)
            this.ApplyDefaultColumns();
    }

    private void ApplyDefaultColumns()
    {
        if (this.columnsTouched || this.analysis is not { Available: true } a)
            return;
        this.selectedColumns.Clear();
        foreach (var key in a.DefaultColumns(this.selectedTabs, this.plugin.Frame.Job, this.plugin.Config.DefaultSlot))
            this.selectedColumns.Add(key);
        this.UpdateDefaultPlanName();
    }

    private void UpdateDefaultPlanName()
    {
        if (this.planNameTouched || this.source == null)
            return;
        var chosen = this.ChosenColumns();
        this.planName = DefaultPlanName(this.source, chosen.Count == 1 ? chosen[0] : null);
    }

    private void StartImport(LoadedSource src, FightDefinition fight)
    {
        var data = this.plugin.Data;
        var doc = src.Document;
        var tabs = doc.Tabs.Where(t => this.selectedTabs.Contains(t.Name)).Select(t => t.Name).ToList();
        var columns = this.analysis is { Available: true } a && a.ColumnsIn(this.selectedTabs).Count > 0 ? this.ChosenColumns() : null;
        var name = this.planName.Trim().Length > 0 ? this.planName.Trim() : DefaultPlanName(src, null);
        var date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var options = OptionsFor(fight, data.Actions, data.Aliases!, src.Url, this.calibrationKey, this.slashes, date, name, tabs, columns);

        var choices = this.OptionsKey();
        this.SetStatus(string.Empty, false);
        this.jobs.RunSync(
            "Importing...",
            _ => ImportPipeline.Import(doc, options),
            result =>
            {
                if (!ReferenceEquals(this.source, src))
                    return;
                if (this.OptionsKey() != choices)
                {
                    // Cannot happen through the window (the options are locked while importing): never show a review
                    // for other options than the ones on screen.
                    this.SetStatus("The options changed while importing, so that import was dropped: press \"Import and review\" again.", true);
                    return;
                }

                var plan = result.Plan;
                plan.Fight = fight.Key;
                if (string.IsNullOrWhiteSpace(plan.Name))
                    plan.Name = name;
                plan.Source ??= new PlanSource();
                if (string.IsNullOrWhiteSpace(plan.Source.Kind) || (plan.Source.Kind == "paste" && src.Kind != "paste"))
                    plan.Source.Kind = src.Kind;
                plan.Source.Url ??= src.Url;
                if (plan.Source.Tabs == null || plan.Source.Tabs.Count == 0)
                    plan.Source.Tabs = tabs;
                plan.Source.Imported ??= date;

                var model = new ReviewModel(plan, fight, data.Actions, data.ActionsLoaded, ReviewOrigin.Importer, result.Diagnostics, result.PhaseZeros, result.PhaseSpread);
                this.StartReview(model, plan.Name);
            },
            ex => this.SetStatus(ImportPipeline.Explain(ex, "The sheet importer"), true));
    }

    /// <summary>
    /// The importer's options for the Options step's choices. The trial import (every tab and column, no plan name) and the
    /// real import (the chosen tabs and columns) read the sheet alike: same fight, data, calibration preset and slashes.
    /// </summary>
    internal static ImportOptions OptionsFor(
        FightDefinition fight,
        IActionCatalog actions,
        AliasDictionary aliases,
        string? url,
        string calibrationKey,
        SlashReading slashes,
        string date,
        string? planName = null,
        IReadOnlyList<string>? tabs = null,
        IReadOnlyList<string>? columns = null) => new()
    {
        Fight = fight,
        Actions = actions,
        Aliases = aliases,
        PlanName = planName,
        SourceUrl = url,
        CalibrationKey = calibrationKey.Length > 0 ? calibrationKey : null,
        Slashes = slashes,
        Tabs = tabs,
        Assignees = columns,
        ImportedDate = date,
    };

    /// <summary>The Options step's choices as one string, to tell whether they changed while an import ran.</summary>
    private string OptionsKey() => OptionsKey(this.fightKey, this.calibrationKey, this.slashes, this.planName, this.selectedTabs, this.ChosenColumns());

    /// <summary>The Options step's choices as one string (tabs and columns in any order).</summary>
    internal static string OptionsKey(string fightKey, string calibrationKey, SlashReading slashes, string planName, IEnumerable<string> tabs, IEnumerable<string> columns) => string.Join(
        '\u0001',
        fightKey,
        calibrationKey,
        slashes.ToString(),
        planName,
        string.Join('\u0002', tabs.Order(StringComparer.OrdinalIgnoreCase)),
        string.Join('\u0002', columns.Order(StringComparer.OrdinalIgnoreCase)));

    private bool DrawFightMenu(string id, ref string key)
    {
        var fights = this.plugin.Data.FightList;
        var currentKey = key;
        var current = fights.FirstOrDefault(f => string.Equals(f.Key, currentKey, StringComparison.OrdinalIgnoreCase));
        var changed = false;
        using var menu = this.ui.Select(id, current?.Name ?? "Choose a fight");
        if (!menu)
            return false;
        var here = this.plugin.Data.FightForTerritory(this.plugin.Frame.Territory);
        foreach (var fight in fights)
        {
            var text = fight == here ? $"{fight.Name} (this zone)" : fight.Name;
            if (this.ui.Option($"{text}##{fight.Key}", fight == current) && fight != current)
            {
                key = fight.Key;
                changed = true;
            }
        }

        return changed;
    }

    // ---- Step 4: save --------------------------------------------------------------------

    private void DrawSave(Vector2 size)
    {
        var model = this.review!;
        var plan = model.Plan;
        var fight = model.Fight;
        using var page = this.ui.Page("##save", size, this.windowClass, this.PageTop, this.stepChanged);
        if (!page)
            return;

        this.ui.Muted($"{Plural(plan.Entries.Count, "entry", "entries")} for {fight.Name}");
        var errors = model.CountWorst(DiagnosticSeverity.Error);
        if (errors > 0)
        {
            this.ui.Gap(Space.X300);
            this.ui.Banner(
                Tone.Warning,
                null,
                $"{Plural(errors, "entry has", "entries have")} errors: entries with an unknown mechanic are skipped and unknown actions are not tracked. " +
                "Fix them in the review, or save anyway.").Dispose();
        }

        // The calls first: whether the plan has any for the player should be seen before it is saved.
        this.ui.Section(this.windowClass, "Your calls", null, () => this.DrawSaveCalls(model));
        this.ui.Section(this.windowClass, "Plan", null, () => this.DrawSavePlan(model));
    }

    private void DrawSaveActions()
    {
        var model = this.review!;
        using (this.ui.Disabled(this.jobs.Busy || model.Plan.Entries.Count == 0))
        {
            if (this.ui.Button("Save plan", ButtonKind.Primary))
            {
                this.SavePlan(model, this.plugin.Frame.Job);
                return;
            }
        }

        if (this.ui.Button("Back to the review", ButtonKind.Plain))
            this.step = Step.Review;
    }

    private void DrawSavePlan(ReviewModel model)
    {
        var plan = model.Plan;
        this.ui.Label("Plan name");
        var name = plan.Name;
        if (this.ui.Input("##saveName", ref name, 200))
            plan.Name = name;

        // Replace an earlier import of the same source, so re-imports keep the active-plan and column settings.
        var replaceable = this.plugin.Plans.All
            .Where(p => !p.IsReadOnly && string.Equals(p.Plan.Fight, model.Fight.Key, StringComparison.OrdinalIgnoreCase) && SameSource(p.Plan.Source, plan.Source))
            .ToList();
        if (this.replaceId != null && replaceable.All(p => p.Id != this.replaceId))
            this.replaceId = null;
        if (replaceable.Count > 0)
        {
            var current = replaceable.FirstOrDefault(p => p.Id == this.replaceId);
            this.ui.Gap(Space.X300);
            this.ui.Label("Save as");
            using (var menu = this.ui.Select("##saveAs", current == null ? "A new plan" : $"Replace \"{current.DisplayName}\""))
            {
                if (menu)
                {
                    if (this.ui.Option("A new plan", current == null))
                        this.replaceId = null;
                    foreach (var p in replaceable)
                    {
                        if (this.ui.Option($"Replace \"{p.DisplayName}\" ({Plural(p.Plan.Entries.Count, "entry", "entries")})##{p.Id}", current == p))
                            this.replaceId = p.Id;
                    }
                }
            }

            this.ui.Hint("You imported this sheet before. Replacing that plan keeps its place as your active plan and your column choice.");
        }

        this.ui.Gap(Space.X300);
        this.ui.Label("Columns");
        this.ui.Text(plan.Assignees.Count > 0 ? string.Join(", ", plan.Assignees.Select(AssigneeLabel)) : "None (by job and slot only)", TextStyle.Subhead);
    }

    private void DrawSaveCalls(ReviewModel model)
    {
        var job = this.plugin.Frame.Job;
        if (job == Job.None)
        {
            this.ui.Text("Switch to a combat job to make it your active plan right away (or choose it later in /mitcue > Plans).", TextStyle.Subhead);
            return;
        }

        // Counted the way the overlay selects them, with the column choice the plan is saved with.
        var c = this.ui.Colors;
        var choice = this.ColumnChoiceFor(model);
        var (applies, warning) = AppliesLine(choice, job);
        this.ui.Notice(warning ? Icon.Warning : Icon.Check, applies, warning ? c.Warning : c.Success, TextStyle.Subhead);
        if (choice.Save)
        {
            this.ui.Gap(Space.X100);
            this.ui.Muted(
                $"Your calls are in the columns {string.Join(", ", choice.Columns)}, so the plan is saved with \"{ImportColumns.Describe(choice.Mapping, job)}\" as your column " +
                "(change it in /mitcue > Plans).");
        }
        else if (choice.Missed > 0)
        {
            // A kept choice, or the job's column when no single choice has every call without another column's (a
            // general column of the job next to several tank-pair columns: the pair's calls are left out rather than
            // showing every pair's calls).
            var whose = choice.Kept ? "Your column choice for the plan this replaces" : "The column the plan gets for you";
            this.ui.Gap(Space.X100);
            this.ui.Notice(
                Icon.Warning,
                $"{whose} ({ImportColumns.Describe(choice.Mapping, job)}) leaves out {Plural(choice.Missed, "of your calls", "of your calls")} " +
                $"(in {string.Join(", ", choice.MissedIn)}): after saving, check \"My column\" in /mitcue > Plans.",
                c.Warning,
                TextStyle.Subhead);
        }

        this.ui.Gap(Space.X200);
        this.ui.Checkbox($"Make it my active plan for {model.Fight.Name} as {job}", ref this.setActive);
    }

    /// <summary>
    /// The Save step's line about the entries the overlay will show the player, and whether it is a warning: it is when
    /// none of them is a call of the player's (<see cref="ColumnChoice.Seat"/>), as the imported columns are then not
    /// theirs. Notes for everyone ("Use Personals") are shown to every player of the plan, so they alone are no such call.
    /// </summary>
    internal static (string Text, bool Warning) AppliesLine(ColumnChoice choice, Job job) =>
        choice.Seat > 0 ? ($"{Plural(choice.Mine, "entry applies", "entries apply")} to you as {job}.", false)
        : choice.Mine > 0 ? ($"Only {Plural(choice.Mine, "note for everyone applies", "notes for everyone apply")} to you as {job}: check the columns you imported.", true)
        : ($"{Plural(0, "entry applies", "entries apply")} to you as {job}: check the columns you imported.", true);

    /// <summary>
    /// The column choice the plan gets for the player's job and the entries the overlay will then show, for the party
    /// the player is in, as the overlay chooses (cached until the review, the replaced plan, the job, the store, the
    /// usual slot or the party changes).
    /// </summary>
    private ColumnChoice ColumnChoiceFor(ReviewModel model)
    {
        var job = this.plugin.Frame.Job;
        var store = this.plugin.Plans;
        var slot = this.plugin.Config.DefaultSlot;
        var party = this.plugin.Frame.PartyJobMask;
        var key = (model, model.Revision, job, this.replaceId, store.Revision, slot, party);
        if (this.columnChoice != null && this.columnChoiceKey.Equals(key))
            return this.columnChoice;

        // The replaced plan's choice, its column named as this import names it: PlanStore.Save carries the saved choices over
        // the same way ("WARDRK WAR" of an import that kept the xlsx export's tab names is "WAR/DRK WAR" here).
        var kept = this.replaceId != null && store.Get(this.replaceId) is { } replaced ? PlanStore.CarryOver(model.Plan, store.SavedMapping(replaced.Plan, job)) : null;
        this.columnChoice = ImportColumns.Choose(model.Plan, job, model.Fight.SyncLevel, slot, kept, PartyJobs.Of(party));
        this.columnChoiceKey = key;
        return this.columnChoice;
    }

    /// <summary>
    /// The earlier import of the same sheet, tabs and columns, if there is exactly one: replaced by default. Column keys
    /// compare in their xlsx-export form, like tab names (<see cref="SameSource"/>): LPDU's "WAR/DRK WAR" is "WARDRK WAR"
    /// in an import that kept the export's tab names.
    /// </summary>
    internal static string? DefaultReplacement(PlanStore store, MitPlan plan)
    {
        var columns = plan.Assignees.Select(a => ImportPipeline.WithoutExcelInvalidCharacters(a.Key)).ToHashSet(StringComparer.Ordinal);
        var same = store.All
            .Where(p => !p.IsReadOnly && string.Equals(p.Plan.Fight, plan.Fight, StringComparison.OrdinalIgnoreCase) && SameSource(p.Plan.Source, plan.Source))
            .Where(p => p.Plan.Source?.Tabs is { Count: > 0 } && plan.Source?.Tabs is { Count: > 0 })
            .Where(p => columns.SetEquals(p.Plan.Assignees.Select(a => ImportPipeline.WithoutExcelInvalidCharacters(a.Key))))
            .ToList();
        return same.Count == 1 ? same[0].Id : null;
    }

    /// <summary>
    /// True for two imports of the same file and tabs. Tab names compare as the xlsx export has them
    /// (<see cref="ImportPipeline.ExcelTabName"/>): the link import restores Google's names ("P1/P2") when it can read the
    /// sheet's tab list, and keeps the export's ("P1P2") when it cannot or the plan was imported before it could.
    /// </summary>
    internal static bool SameSource(PlanSource? a, PlanSource? b)
    {
        if (a?.Url is not { Length: > 0 } ua || b?.Url is not { Length: > 0 } ub)
            return false;
        var la = GoogleLinks.Parse(ua);
        var lb = GoogleLinks.Parse(ub);
        var sameFile = la != null && lb != null ? la.Kind == lb.Kind && la.Id == lb.Id : string.Equals(ua, ub, StringComparison.Ordinal);
        if (!sameFile)
            return false;
        var ta = a.Tabs ?? [];
        var tb = b.Tabs ?? [];
        return ta.Count == 0 || tb.Count == 0 || ta.Select(ImportPipeline.ExcelTabName).ToHashSet(StringComparer.Ordinal).SetEquals(tb.Select(ImportPipeline.ExcelTabName));
    }

    private void SavePlan(ReviewModel model, Job job)
    {
        var plan = model.Plan;
        var store = this.plugin.Plans;
        var choice = job != Job.None ? this.ColumnChoiceFor(model) : null;
        if (string.IsNullOrWhiteSpace(plan.Name))
            plan.Name = "Imported plan";
        plan.Fight = model.Fight.Key;
        plan.Format = MitPlan.CurrentFormat;
        if (this.replaceId != null)
            plan.Id = this.replaceId;
        else if (store.Get(plan.Id) != null)
            plan.Id = Guid.NewGuid().ToString("D"); // never overwrite an unrelated plan that happens to share the id

        if (!store.Save(plan, out var error))
        {
            this.SetStatus(
                "The plan was not saved: " + (error ?? "unknown error") +
                (error != null && error.StartsWith("Not implemented", StringComparison.Ordinal) ? " Saving plans is not available in this build yet." : string.Empty),
                true);
            return;
        }

        // The automatic column suggestion would leave out some of the player's calls: save the choice that has them all.
        if (choice is { Save: true } && store.SavedMapping(plan, job) == null)
            store.SetMapping(plan, job, choice.Mapping);

        if (this.setActive && job != Job.None)
            store.SetActive(model.Fight.Key, job, plan.Id);

        // Say which plan the job gets now: an unticked import of a fight with a bundled plan for the job leaves that one active.
        var where = string.Empty;
        if (job != Job.None)
        {
            var active = store.ActivePlanFor(model.Fight.Key, job);
            var fightName = model.Fight.Key.ToUpperInvariant();
            where = active?.Id == plan.Id
                ? $", active for {fightName} as {job}"
                : $"; your active plan for {fightName} as {job} stays \"{active?.DisplayName ?? "none"}\", choose this one in /mitcue > Plans to use it";
        }

        if (choice is { Save: true })
            where += $", your column: {ImportColumns.Describe(choice.Mapping, job)}";
        Plugin.Chat.Print($"[MitCue] Saved plan \"{plan.Name}\" ({Plural(plan.Entries.Count, "entry", "entries")}{where}).");
        this.ResetAfterSave();
        this.IsOpen = false;
    }

    private void ResetAfterSave()
    {
        this.jobs.Cancel();
        this.review = null;
        this.source = null;
        this.analysis = null;
        this.trial.Retry();
        this.selectedTabs.Clear();
        this.selectedColumns.Clear();
        this.replaceId = null;
        this.promptMessage = string.Empty;
        this.columnChoice = null;
        this.defaultTabsBasis = null;
        this.yamlBox.Set(string.Empty);
        this.SetStatus(string.Empty, false);
        this.step = Step.Source;
    }
}
