using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using MitCue.Core;
using MitCue.Core.Fights;
using MitCue.Core.Plans;
using MitCue.Plans;
using MitCue.Runtime;
using MitCue.UI.Kit;
using MitCue.Util;

namespace MitCue.UI;

/// <summary>
/// Settings window: the General, Overlay, Plans, Debug and About pages, laid out as the Unified UI spec's shell
/// (docs/UI.md). Values apply immediately (the runtime watches <see cref="Configuration.Revision"/>) and are saved once
/// no widget is being edited.
/// </summary>
internal sealed class ConfigWindow : Window
{
    /// <summary>
    /// Whether "Make an imported share code my active plan" starts ticked: no. A share code is often taken to look at
    /// it (the co-healer's plan), and the bundled plan stays the job's until the player chooses another
    /// (<see cref="PlanStore.ActivePlanFor(string, Job)"/>); the import's message says how to use the plan.
    /// </summary>
    internal const bool ShareCodeMakesActiveByDefault = false;

    /// <summary>Byte limit of the share-code box (the default 512 bytes is far too small).</summary>
    private const int ShareCodeMaxBytes = 512 * 1024;

    private const string DeleteDialog = "##deletePlan";

    private const string PlansPage = "Plans";

    private static readonly NavItem[] Places =
    [
        new("General", Icon.Gear),
        new("Overlay", Icon.Overlay),
        new(PlansPage, Icon.List),
        new("Debug", Icon.Pulse),
        new("About", Icon.Info),
    ];

    private readonly Plugin plugin;
    private readonly Ui ui;
    private readonly Action[] pages;
    private int place;
    private WindowClass windowClass;
    private float pageHeight;
    private bool showProblems;
    private Job? plansJob;
    private string shareCode = string.Empty;
    private bool shareMakeActive = ShareCodeMakesActiveByDefault;
    private string shareMessage = string.Empty;
    private bool shareMessageIsError;
    private string shareError = string.Empty;
    private string? confirmDeleteId;
    private bool askDelete;
    private string debugText = string.Empty;
    private double debugBuiltAt = double.NegativeInfinity;
    private bool dirty;

    /// <summary>Creates the window (closed).</summary>
    public ConfigWindow(Plugin plugin)
        : base("MitCue###MitCueConfig")
    {
        this.plugin = plugin;
        this.ui = plugin.Ui;
        this.pages = [this.DrawGeneral, this.DrawOverlay, this.DrawPlans, this.DrawDebug, this.DrawAbout];
        this.Size = new Vector2(720, 560);
        this.SizeCondition = ImGuiCond.FirstUseEver;
        this.SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(480, 360),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    /// <summary>Opens the window on the Debug page.</summary>
    public void OpenDebug()
    {
        this.IsOpen = true;
        this.place = Array.FindIndex(Places, p => p.Name == "Debug");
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
            this.DrawContent();
        }
        catch (Exception ex)
        {
            this.plugin.Errors.Report("ui.config", "Drawing the settings window", ex);
        }
        finally
        {
            this.ui.EndTheme();
        }

        // Save once editing is over (not every frame while a slider is dragged).
        if (this.dirty && !ImGui.IsAnyItemActive())
        {
            this.dirty = false;
            this.plugin.SaveConfig();
        }
    }

    /// <inheritdoc/>
    public override void OnClose()
    {
        if (this.dirty)
        {
            this.dirty = false;
            this.plugin.SaveConfig();
        }
    }

    private static string AssigneeLabel(Assignee a)
    {
        var details = new List<string>(2);
        if (!string.IsNullOrWhiteSpace(a.Slot))
            details.Add(a.Slot);
        if (a.Job is { } job && job != Job.None)
            details.Add(job.ToString());
        return details.Count > 0 && !details.Contains(a.Key, StringComparer.OrdinalIgnoreCase)
            ? $"{a.Key} ({string.Join(", ", details)})"
            : a.Key;
    }

    /// <summary>A column choice for the menu: the column's label, or "Any column for my job" (in slot H2, when set).</summary>
    private static string ColumnLabel(MitPlan plan, PlayerMapping mapping)
    {
        if (mapping.AssigneeKey == null)
            return mapping.Slot != null ? $"Any column for my job in slot {mapping.Slot}" : "Any column for my job";
        return plan.Assignees.FirstOrDefault(a => string.Equals(a.Key, mapping.AssigneeKey, StringComparison.OrdinalIgnoreCase)) is { } a
            ? AssigneeLabel(a)
            : mapping.AssigneeKey;
    }

    private void Changed()
    {
        this.plugin.Config.Touch();
        this.dirty = true;
    }

    /// <summary>A numeric setting changed: clamp every value into its range, then mark the change.</summary>
    private void ChangedValues()
    {
        this.plugin.Config.ClampValues();
        this.Changed();
    }

    private void DrawContent()
    {
        this.windowClass = WindowClasses.Of(ImGui.GetWindowWidth() / this.ui.Scale);
        this.ui.Nav(Places, ref this.place, this.windowClass, out var size);
        var name = Places[this.place].Name;

        // What the last plan action did.
        if (name == PlansPage && this.shareMessage.Length > 0 && this.ui.PinnedBanner("##dismissShare", this.shareMessageIsError ? Tone.Danger : Tone.Success, this.shareMessage, this.windowClass, ref size))
            this.shareMessage = string.Empty;

        this.pageHeight = size.Y;
        using var page = this.ui.Page("##page" + name, size, this.windowClass);
        if (!page)
            return;

        try
        {
            this.pages[this.place]();
        }
        catch (Exception ex)
        {
            this.plugin.Errors.Report("ui.config." + name, $"Drawing the {name} page", ex);
            this.ui.Banner(Tone.Danger, "This page hit an error", ErrorReporter.Describe(ex)).Dispose();
        }
    }

    /// <summary>The page's title, the session's status, and what needs attention.</summary>
    private void Header(string title)
    {
        this.ui.PageTitle(title, this.plugin.Sessions.Status);
        this.Notices();
    }

    private void Notices()
    {
        if (this.plugin.Preview.IsActive)
        {
            this.ui.Gap(Space.X300);
            this.ui.Banner(Tone.Info, "Preview running", $"{this.plugin.Preview.Description}. Type /mitcue preview to stop it.").Dispose();
        }

        var problems = this.plugin.Errors.Snapshot();
        if (problems.Length == 0)
            return;
        this.ui.Gap(Space.X300);
        using (this.ui.Banner(Tone.Warning, $"Problems ({problems.Length})", "Something did not load or stopped working."))
        {
            if (this.showProblems)
            {
                foreach (var p in problems)
                {
                    this.ui.Gap(Space.X100);
                    this.ui.Text($"{p.Context}: {p.Message}", TextStyle.Subhead);
                }
            }

            this.ui.Gap(Space.X150);
            if (this.ui.Button(this.showProblems ? "Hide problems" : "Show problems", compact: true))
                this.showProblems = !this.showProblems;
        }
    }

    /// <summary>A setting that is on or off.</summary>
    private void Switch(string label, bool value, Action<bool> set, string? hint = null)
    {
        if (this.ui.Switch(label, ref value, hint))
        {
            set(value);
            this.Changed();
        }
    }

    // ---- General ------------------------------------------------------------------------

    private void DrawGeneral()
    {
        this.Header("General");
        this.ui.Section(this.windowClass, "Timing", null, this.DrawTiming);
        this.ui.Section(this.windowClass, "Sound", null, this.DrawSound);
        this.ui.Section(this.windowClass, "Reminders", null, this.DrawReminders);
        this.ui.Section(this.windowClass, "Recording", "An event log of each pull, for tuning the sync.", this.DrawRecording);
    }

    private void DrawTiming()
    {
        var cfg = this.plugin.Config;

        // Every edit is clamped (Ctrl+click lets ImGui take any typed value); the due lead never exceeds the
        // lookahead, since uses before the lookahead do not count for a reminder.
        var lookahead = cfg.Lookahead;
        if (this.ui.Slider("Show reminders this early", ref lookahead, Configuration.MinLookahead, Configuration.MaxLookahead, "%.0f s"))
        {
            cfg.Lookahead = lookahead;
            this.ChangedValues();
        }

        this.ui.Gap(Space.X100);
        var dueLead = cfg.DueLead;
        var maxDueLead = Math.Min(Configuration.MaxDueLead, cfg.Lookahead);
        if (this.ui.Slider("Turn \"Now\" this early", ref dueLead, 0f, maxDueLead, "%.1f s", "Before the planned press. Ctrl+click a slider to type a value."))
        {
            cfg.DueLead = dueLead;
            this.ChangedValues();
        }
    }

    private void DrawSound()
    {
        var cfg = this.plugin.Config;
        this.Switch("Play a sound when a reminder turns \"Now\"", cfg.SoundEnabled, v => cfg.SoundEnabled = v);
        this.ui.Gap(Space.X200);
        var effect = cfg.SoundEffect;
        if (this.ui.Slider("Sound effect", ref effect, Configuration.MinSoundEffect, Configuration.MaxSoundEffect, "<se.%d>"))
        {
            cfg.SoundEffect = Math.Clamp(effect, Configuration.MinSoundEffect, Configuration.MaxSoundEffect);
            this.Changed();
        }

        this.ui.Gap(Space.X100);
        if (this.ui.Button("Test sound"))
            this.plugin.RequestTestSound();
    }

    private void DrawReminders()
    {
        var cfg = this.plugin.Config;
        this.Switch("Track done and missed calls", cfg.TrackDoneMissed, v => cfg.TrackDoneMissed = v, "Calls you used or missed stay listed for a moment, marked Done or Missed.");
        using (this.ui.Disabled(!cfg.TrackDoneMissed))
            this.Switch("Print a summary after each pull", cfg.PostPullSummary, v => cfg.PostPullSummary = v, "How many calls were done and missed, in the chat log. Needs the setting above.");
        this.Switch("Show my co-healer's calls", cfg.ShowOtherAssignees, v => cfg.ShowOtherAssignees = v, "The plan's other columns for my role, dimmed.");
        this.Switch("Show skipped calls", cfg.ShowSkipped, v => cfg.ShowSkipped = v, "Reminders that a phase push skipped.");
        this.Switch("Run previews at 4x speed", cfg.PreviewFast, v => cfg.PreviewFast = v, "For /mitcue preview.");

        this.ui.Gap(Space.X300);
        this.ui.Label("My usual party slot");
        using (var menu = this.ui.Select("##slot", cfg.DefaultSlot ?? "Not set"))
        {
            if (menu)
            {
                if (this.ui.Option("Not set", cfg.DefaultSlot == null))
                {
                    cfg.DefaultSlot = null;
                    this.Changed();
                }

                foreach (var slot in Configuration.SlotChoices)
                {
                    if (this.ui.Option(slot, cfg.DefaultSlot == slot))
                    {
                        cfg.DefaultSlot = slot;
                        this.Changed();
                    }
                }
            }
        }

        this.ui.Hint(
            "Suggests which column of a plan is yours when your job alone is not enough. It only counts on a job of the " +
            "slot's role: MT and OT for tanks, H1 and H2 for healers, M1 and M2 for melee, R1 and R2 for ranged.");
    }

    private void DrawRecording()
    {
        var cfg = this.plugin.Config;
        this.Switch("Record pulls", cfg.RecordPulls, v => cfg.RecordPulls = v, "Contains no player names.");
        this.ui.Gap(Space.X100);
        this.ui.Muted("Folder: " + this.plugin.Recorder.Directory, TextStyle.Caption);
        if (this.plugin.Recorder.CurrentFile is { } file)
        {
            this.ui.Gap(Space.X100);
            this.ui.Status(Tone.Success, $"Recording to {Path.GetFileName(file)} ({this.plugin.Recorder.LinesWritten} lines)", Icon.Check);
        }
    }

    // ---- Overlay ------------------------------------------------------------------------

    private void DrawOverlay()
    {
        this.Header("Overlay");
        this.ui.Section(this.windowClass, "Window", "Drag the overlay to move it; the position is remembered.", this.DrawOverlayWindow);
        this.ui.Section(this.windowClass, "Size and look", null, this.DrawOverlayLook);
        this.ui.Section(this.windowClass, "Shown in the overlay", null, this.DrawOverlayContent);
    }

    private void DrawOverlayWindow()
    {
        var cfg = this.plugin.Config;
        this.Switch("Show the overlay", cfg.OverlayEnabled, v => cfg.OverlayEnabled = v, "Also: /mitcue overlay.");
        this.Switch("Lock the position", cfg.OverlayLocked, v => cfg.OverlayLocked = v);
        this.Switch("Click-through", cfg.OverlayClickThrough, v => cfg.OverlayClickThrough = v, "Mouse clicks pass through the overlay, which also locks it.");
        this.Switch("Always show", cfg.AlwaysShowOverlay, v => cfg.AlwaysShowOverlay = v, "With sample rows while there is nothing to show, so that you can position it.");
        this.ui.Gap(Space.X200);
        if (this.ui.Button("Reset position"))
            this.plugin.ResetOverlayPosition();
    }

    private void DrawOverlayLook()
    {
        var cfg = this.plugin.Config;
        var scale = cfg.OverlayScale;
        if (this.ui.Slider("Size", ref scale, Configuration.MinOverlayScale, Configuration.MaxOverlayScale, "%.2fx"))
        {
            cfg.OverlayScale = scale;
            this.ChangedValues();
        }

        this.ui.Gap(Space.X100);
        var opacity = cfg.OverlayOpacity;
        if (this.ui.Slider("Background opacity", ref opacity, 0f, 1f, "%.2f"))
        {
            cfg.OverlayOpacity = opacity;
            this.ChangedValues();
        }

        this.ui.Gap(Space.X100);
        var rows = cfg.MaxRows;
        if (this.ui.Slider("Maximum rows", ref rows, Configuration.MinRows, Configuration.MaxRowsLimit, "%d"))
        {
            cfg.MaxRows = rows;
            this.ChangedValues();
        }
    }

    private void DrawOverlayContent()
    {
        var cfg = this.plugin.Config;
        this.Switch("Action icons", cfg.ShowIcons, v => cfg.ShowIcons = v);
        this.Switch("Mechanic name", cfg.ShowMechanic, v => cfg.ShowMechanic = v);
        this.Switch("Target and notes", cfg.ShowTargetAndNotes, v => cfg.ShowTargetAndNotes = v);
        this.Switch("Cooldown and resource warnings", cfg.ShowCooldownWarnings, v => cfg.ShowCooldownWarnings = v, "\"Ready in 6 s\", \"No Lily\".");
        this.Switch("Header line", cfg.ShowHeader, v => cfg.ShowHeader = v, "Fight, phase and clock.");
    }

    // ---- Plans --------------------------------------------------------------------------

    private void DrawPlans()
    {
        var store = this.plugin.Plans;
        var data = this.plugin.Data;

        this.Header("Plans");
        this.ui.Gap(Space.X300);
        if (this.ui.Button("Import from sheet…", ButtonKind.Primary))
            this.plugin.OpenImport();
        this.ui.Hint(
            "From a Google Sheets or Docs link shared as \"Anyone with the link\", from cells copied out of a sheet, or from " +
            "YAML that an AI chat converted for you. You check every entry before it is saved. Also: /mitcue import.");

        // Draw runs on the framework thread: load on first use (both calls do nothing once loaded).
        data.EnsureLoaded();
        store.EnsureLoaded();
        this.ui.Gap(Space.X600);
        if (!store.Loaded || !data.Loaded)
        {
            this.ui.Muted("Loading…");
            return;
        }

        this.ui.SectionTitle("Active plans", "The plan and the column your reminders come from, per fight and job.");
        this.ui.Gap(Space.X200);
        if (data.FightList.Count == 0)
            this.ui.Text("No fight definitions are loaded yet, so plans cannot be activated. See Problems above.", TextStyle.Subhead);
        else
            this.DrawActivePlans(store, data.FightList);

        this.ui.Gap(Space.X600);
        this.ui.SectionTitle($"All plans ({store.All.Count})", null);
        this.ui.Gap(Space.X200);
        this.DrawPlanList(store);

        this.ui.Section(this.windowClass, "Import a share code", "A plan as text, copied by another player.", () => this.DrawShareCode(store));
    }

    private void DrawActivePlans(PlanStore store, IReadOnlyList<FightDefinition> fights)
    {
        // The jobs that have plans, and the one the player is on. The menu follows the player's job until they pick one.
        var currentJob = this.plugin.Frame.Job;
        var jobs = new SortedSet<Job>(store.All.SelectMany(p => PlanStore.JobsOf(p.Plan)));
        if (currentJob != Job.None)
            jobs.Add(currentJob);
        if (jobs.Count == 0)
        {
            this.ui.Text("There are no plans yet.", TextStyle.Subhead);
            return;
        }

        if (this.plansJob is { } picked && !jobs.Contains(picked))
            this.plansJob = null;
        var job = this.plansJob ?? (currentJob != Job.None ? currentJob : jobs.Min);

        var compact = this.windowClass == WindowClass.Compact;
        var pad = this.ui.S(this.windowClass.Gutter());
        using var card = this.ui.Card(this.windowClass, flush: true);
        ImGui.Dummy(new Vector2(0, pad));
        ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vector2(pad, 0));
        using (this.ui.Region(this.ui.Width - pad))
        {
            this.ui.Label("Job");
            using (var menu = this.ui.Select("##job", JobLabel(job, currentJob), width: this.ui.S(240)))
            {
                if (menu)
                {
                    foreach (var j in jobs.OrderBy(j => j == currentJob ? 0 : 1).ThenBy(j => j))
                    {
                        if (this.ui.Option(JobLabel(j, currentJob), j == job))
                            this.plansJob = j == currentJob ? null : j;
                    }
                }
            }

            this.ui.Gap(Space.X200);
        }

        // Fight, plan and column side by side; in a compact window each fight is a record with the two fields under it.
        var inner = this.ui.Width - (2 * pad);
        var gap = this.ui.S(Space.X200);
        var fightWidth = compact ? inner : MathF.Floor((inner - (2 * gap)) * 0.26f);
        var planWidth = compact ? inner : MathF.Floor((inner - (2 * gap)) * 0.38f);
        var columnWidth = compact ? inner : inner - (2 * gap) - fightWidth - planWidth;
        if (!compact)
            this.ui.TableHeader(pad, [("Fight", 0), ("Active plan", fightWidth + gap), ("My column", fightWidth + planWidth + (2 * gap))]);

        var first = compact;
        foreach (var fight in fights)
        {
            using var id = ImRaii.PushId($"{fight.Key}/{job}");
            if (!first)
                this.ui.Hairline();
            first = false;

            var padY = this.ui.S(compact ? Space.X200 : Space.X150);
            var start = ImGui.GetCursorScreenPos() + new Vector2(pad, padY);
            var control = this.ui.S(Sizes.ControlCompact);
            var nameHeight = this.ui.Measure(fight.Name, TextStyle.Label, fightWidth).Y;
            var plansForFight = store.ForFight(fight.Key).ToList();

            // A one-line name stands in the middle of the fields beside it.
            var nameY = compact || nameHeight > control ? 0 : MathF.Floor((control - nameHeight) / 2f);
            this.ui.Block(start + new Vector2(0, nameY), fight.Name, TextStyle.Label, this.ui.Colors.Ink, fightWidth);
            var bottom = start.Y + nameHeight;
            var at = compact ? new Vector2(start.X, bottom + this.ui.S(Space.X100)) : start + new Vector2(fightWidth + gap, 0);
            ImGui.SetCursorScreenPos(at);
            if (plansForFight.Count == 0)
            {
                this.ui.Block(at + new Vector2(0, nameY), "No plans for this fight yet", TextStyle.Subhead, this.ui.Colors.InkSecondary, compact ? inner : planWidth + gap + columnWidth);
                bottom = Math.Max(bottom, at.Y + (compact ? this.ui.S(20) : control));
            }
            else
            {
                StoredPlan? active;
                using (this.ui.Region(planWidth))
                {
                    if (compact)
                        this.ui.Label("Active plan");
                    active = this.DrawActivePlanMenu(store, fight, job, plansForFight, out var note);
                    this.FieldNote(note);
                }

                bottom = Math.Max(bottom, ImGui.GetItemRectMax().Y);
                if (active != null)
                {
                    ImGui.SetCursorScreenPos(compact ? new Vector2(at.X, bottom + this.ui.S(Space.X200)) : at + new Vector2(planWidth + gap, 0));
                    using (this.ui.Region(columnWidth))
                    {
                        if (compact)
                            this.ui.Label("My column");
                        this.DrawColumnMenu(store, active, job, out var note, out var hint);
                        this.FieldNote(note);
                        if (hint != null)
                            this.ui.Notice(Icon.Warning, hint, this.ui.Colors.Warning);
                    }

                    bottom = Math.Max(bottom, ImGui.GetItemRectMax().Y);
                }
            }

            ImGui.SetCursorScreenPos(new Vector2(start.X - pad, bottom));
            ImGui.Dummy(new Vector2(0, padY));
        }
    }

    private void FieldNote(string? note)
    {
        if (note == null)
            return;
        this.ui.Gap(Space.X050);
        this.ui.Muted(note, TextStyle.Caption);
    }

    private static string JobLabel(Job job, Job current) => job == current ? $"{job} (current job)" : job.ToString();

    /// <summary>The menu of the plans for a fight and job.</summary>
    /// <param name="note">How the plan was chosen, for the line under the field; null when the player chose it.</param>
    private StoredPlan? DrawActivePlanMenu(PlanStore store, FightDefinition fight, Job job, List<StoredPlan> plansForFight, out string? note)
    {
        var active = store.ActivePlanFor(fight.Key, job, out var automatic);
        var explicitNone = this.plugin.Config.ActivePlans.TryGetValue(PlanStore.ActiveKey(fight.Key, job), out var chosenId) && chosenId.Length == 0;
        note = explicitNone ? "No reminders for this job" : automatic || active == null ? "Automatic" : null;

        using var menu = this.ui.Select("##plan", active == null || explicitNone ? "No plan" : active.DisplayName, compact: true);
        if (!menu)
            return active;

        if (this.ui.Option("Automatic (the bundled plan for this job, else my own)", automatic && !explicitNone))
            store.SetActive(fight.Key, job, null);
        if (this.ui.Option("No plan (no reminders for this job)", explicitNone))
            store.SetActive(fight.Key, job, string.Empty);
        foreach (var p in plansForFight)
        {
            if (this.ui.Option($"{p.DisplayName} ({p.SourceLabel})###{p.Id}", !automatic && active == p))
                store.SetActive(fight.Key, job, p.Id);
        }

        return active;
    }

    /// <param name="note">How the column was chosen, for the line under the field; null when the player chose it.</param>
    /// <param name="hint">How to say which slot is the player's, when the suggestion is a guess; else null.</param>
    private void DrawColumnMenu(PlanStore store, StoredPlan stored, Job job, out string? note, out string? hint)
    {
        var plan = stored.Plan;

        // The current job's row follows the party, as the live session does (the tank pair it plays); the party says
        // nothing about the player's other jobs.
        var party = job == this.plugin.Frame.Job ? PartyJobs.Of(this.plugin.Frame.PartyJobMask) : null;
        var mapping = store.MappingFor(plan, job, party);

        // A suggestion whose slot is a guess (LPDU TEA's tanks without a usual slot) or not known (its Monk) says so, and
        // how to choose (the status line says the same for the current job).
        var seat = mapping.IsSuggestion ? store.UnknownSeatFor(plan, job, party) : null;
        note = !mapping.IsSuggestion ? null
            : seat == null ? "Suggested"
            : seat.Guess != null ? "Suggested, a guess"
            : "Suggested, no slot";
        hint = seat != null ? store.SeatHint(plan, job, party) : null;

        using var menu = this.ui.Select("##column", ColumnLabel(plan, mapping), compact: true);
        if (!menu)
            return;

        // Saved for this job only: the other jobs keep their own column. The suggestion is the one the overlay
        // uses without a choice (the job's column with the job-less calls of the player's slot, or "any column for my
        // job" when the job's calls are in several columns).
        var suggestion = PlanStore.SuggestedMapping(plan, job, this.plugin.Config.DefaultSlot, party);
        if (this.ui.Option($"Suggested: {ColumnLabel(plan, suggestion)}", mapping.IsSuggestion))
            store.SetMapping(plan, job, null);
        if (this.ui.Option("Any column for my job", !mapping.IsSuggestion && mapping.AssigneeKey == null))
            store.SetMapping(plan, job, new PlayerMapping { AssigneeKey = null, Slot = null });
        foreach (var assignee in plan.Assignees)
        {
            var selected = !mapping.IsSuggestion && string.Equals(mapping.AssigneeKey, assignee.Key, StringComparison.OrdinalIgnoreCase);
            if (this.ui.Option($"{AssigneeLabel(assignee)}###{assignee.Key}", selected))
            {
                var slot = Slots.TryNormalize(assignee.Slot, out var s) ? s : null;
                store.SetMapping(plan, job, new PlayerMapping { AssigneeKey = assignee.Key, Slot = slot });
            }
        }
    }

    private void DrawPlanList(PlanStore store)
    {
        if (store.All.Count == 0)
        {
            using var empty = this.ui.Card(this.windowClass);
            this.ui.Empty(Icon.List, "No plans yet", "Import one from a sheet, or paste a share code below.");
            return;
        }

        var pad = this.ui.S(this.windowClass.Gutter());
        using (this.ui.Card(this.windowClass, flush: true))
        {
            var first = true;
            foreach (var p in store.All)
            {
                using var id = ImRaii.PushId(p.Id);
                if (!first)
                    this.ui.Hairline();
                first = false;
                this.DrawPlanRow(store, p, pad);
            }
        }

        this.ui.Gap(Space.X200);
        if (this.ui.Button("Reload plans"))
        {
            store.Reload();
            this.SetShareMessage($"Reloaded {store.All.Count} plans.", false);
        }

        // Asked here and not in the plan's row: a popup belongs to the ids it is opened under.
        if (this.askDelete)
        {
            this.askDelete = false;
            ImGui.OpenPopup(DeleteDialog);
        }

        this.DrawDeleteDialog(store);
    }

    private void DrawPlanRow(PlanStore store, StoredPlan p, float pad)
    {
        var copy = "Copy share code";
        var actions = this.ui.ButtonWidth(copy) + (p.IsReadOnly ? 0 : this.ui.S(Space.X100 + Sizes.ControlCompact));
        var start = ImGui.GetCursorScreenPos() + new Vector2(pad, this.ui.S(Space.X150));
        var inner = this.ui.Width - (2 * pad);
        var stacked = this.windowClass == WindowClass.Compact;
        var room = stacked ? inner : inner - actions - this.ui.S(Space.X200);

        ImGui.SetCursorScreenPos(start);
        using (this.ui.Region(room))
        {
            this.ui.Text(p.DisplayName, TextStyle.Label);
            this.ui.Muted($"{p.Plan.Fight.ToUpperInvariant()} · {p.SourceLabel} · {Count(p.Plan.Assignees.Count, "column", "columns")} · {Count(p.Plan.Entries.Count, "entry", "entries")}", TextStyle.Caption);
        }

        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        if (ImGui.IsItemHovered())
        {
            var url = p.Plan.Source?.Url is { Length: > 0 } u ? u + "\n" : string.Empty;
            if (url.Length > 0 || p.Plan.Assignees.Count > 0)
                this.ui.Tooltip(url + "Columns: " + string.Join(", ", p.Plan.Assignees.Select(AssigneeLabel)));
        }

        var height = max.Y - min.Y;
        ImGui.SetCursorScreenPos(stacked
            ? new Vector2(start.X, max.Y + this.ui.S(Space.X100))
            : new Vector2(start.X + inner - actions, start.Y + MathF.Floor((height - this.ui.S(Sizes.ControlCompact)) / 2f)));
        using (this.ui.Row(Space.X100))
        {
            if (this.ui.Button(copy, compact: true))
                this.CopyShareCode(store, p);
            if (!p.IsReadOnly && this.ui.IconButton("##delete", Icon.Bin, "Delete plan", compact: true))
            {
                this.confirmDeleteId = p.Id;
                this.askDelete = true;
            }
        }

        ImGui.SetCursorScreenPos(new Vector2(start.X - pad, Math.Max(max.Y, stacked ? ImGui.GetItemRectMax().Y : 0)));
        ImGui.Dummy(new Vector2(0, this.ui.S(Space.X150)));
    }

    private static string Count(int n, string one, string many) => string.Create(CultureInfo.InvariantCulture, $"{n} {(n == 1 ? one : many)}");

    private void CopyShareCode(PlanStore store, StoredPlan p)
    {
        var code = store.ExportShareCode(p.Plan, out var error);
        if (code != null)
        {
            ImGui.SetClipboardText(code);
            this.SetShareMessage($"Share code for \"{p.DisplayName}\" copied to the clipboard ({code.Length} characters).", false);
        }
        else
        {
            this.SetShareMessage("Could not create a share code: " + error, true);
        }
    }

    private void DrawDeleteDialog(PlanStore store)
    {
        using var dialog = this.ui.Dialog(DeleteDialog, "Delete this plan?");
        if (!dialog || store.All.FirstOrDefault(p => p.Id == this.confirmDeleteId) is not { } plan)
            return;

        this.ui.Text($"\"{plan.DisplayName}\" and its file are deleted. This cannot be undone.");
        if (this.ui.DialogActions("Keep plan", "Delete plan", ButtonKind.Danger) == true)
        {
            if (store.Delete(plan.Id, out var error))
                this.SetShareMessage($"Deleted \"{plan.DisplayName}\".", false);
            else
                this.SetShareMessage("Delete failed: " + error, true);
        }
    }

    private void DrawShareCode(PlanStore store)
    {
        this.ui.Label("Share code");
        if (this.ui.TextArea(this.ui.S(2 * Sizes.Control), size => ImGui.InputTextMultiline("##shareCode", ref this.shareCode, ShareCodeMaxBytes, size), this.shareError.Length > 0))
            this.shareError = string.Empty;
        if (this.shareError.Length > 0)
            this.ui.Error(this.shareError);
        var job = this.plugin.Frame.Job;

        // Above the button, so it is seen before importing; unticked until the player ticks it (not saved).
        if (job != Job.None)
        {
            this.ui.Gap(Space.X100);
            this.ui.Checkbox($"Make it my active plan as {job}", ref this.shareMakeActive, "Off: the plan is only saved, for example to look at a co-healer's. Choose it under \"Active plans\" to use it.");
        }

        this.ui.Gap(Space.X200);
        using (this.ui.Row())
        {
            if (this.ui.Button("Import share code"))
            {
                var ok = store.ImportShareCode(this.shareCode, job, this.shareMakeActive && job != Job.None, out _, out var message);
                this.shareError = ok ? string.Empty : message;
                this.SetShareMessage(ok ? message : string.Empty, false);
                if (ok)
                    this.shareCode = string.Empty;
            }

            if (this.ui.Button("Paste from clipboard", ButtonKind.Plain))
            {
                this.shareCode = ImGui.GetClipboardText() ?? string.Empty;
                this.shareError = string.Empty;
            }
        }
    }

    private void SetShareMessage(string message, bool isError)
    {
        this.shareMessage = message;
        this.shareMessageIsError = isError;
    }

    // ---- Debug --------------------------------------------------------------------------

    private void DrawDebug()
    {
        var now = ImGui.GetTime();
        if (now - this.debugBuiltAt > 0.25)
        {
            this.debugBuiltAt = now;
            this.debugText = DebugReport.Build(this.plugin);
        }

        var top = ImGui.GetCursorScreenPos().Y + ImGui.GetScrollY();
        this.Header("Debug");
        this.ui.Gap(Space.X300);
        using (this.ui.Row())
        {
            if (this.ui.Button("Copy to clipboard"))
                ImGui.SetClipboardText(DebugReport.Build(this.plugin));
            if (this.ui.Button("Reset live session"))
                this.plugin.ResetLiveSession();
            if (this.ui.Button("Reload data"))
                this.plugin.ReloadData();
            if (this.ui.Button("Clear problems"))
                this.plugin.Errors.ClearPrefix(string.Empty);
        }

        // The report fills the rest of the page and scrolls by itself.
        this.ui.Gap(Space.X300);
        var used = ImGui.GetCursorScreenPos().Y + ImGui.GetScrollY() - top;
        var margins = this.ui.S(this.windowClass >= WindowClass.Expanded ? Space.X400 + Space.X800 : Space.X300 + Space.X600);
        this.ui.Report("##debugText", this.debugText, Math.Max(this.ui.S(240), this.pageHeight - used - margins));
    }

    // ---- About --------------------------------------------------------------------------

    private void DrawAbout()
    {
        this.Header("About");
        this.ui.Gap(Space.X300);
        using (this.ui.Region(Math.Min(this.ui.Width, this.ui.S(Sizes.Measure))))
        {
            this.ui.Text(
                "MitCue imports your raid's mitigation plan and, during the fight, shows a small window telling you " +
                "which of your actions to press next, synced to the boss using the fight's timeline.");
            this.ui.Gap(Space.X200);
            this.ui.Text(
                "MitCue is reminder-only: it never presses, queues or targets anything, and it never changes your hotbars. " +
                "It only reads what the game shows you (cast bars, resolved actions, your cooldowns) to time its reminders.");
        }

        this.ui.Section(this.windowClass, "Commands", null, this.DrawCommands);
        this.ui.Section(this.windowClass, "Credits", null, () =>
        {
            this.ui.Text("Fight timelines from cactbot, Apache License 2.0.", TextStyle.Subhead);
            this.ui.Gap(Space.X100);
            if (this.ui.Link("https://github.com/OverlayPlugin/cactbot", TextStyle.Subhead))
                Dalamud.Utility.Util.OpenLink("https://github.com/OverlayPlugin/cactbot");
            this.ui.Gap(Space.X200);
            this.ui.Muted($"MitCue version {this.plugin.Version}");
        });
    }

    private void DrawCommands()
    {
        ReadOnlySpan<(string Command, string Text)> commands =
        [
            ("/mitcue", "Open or close this window."),
            ("/mitcue import", "Import a plan from a Google Sheets or Docs link, pasted cells or AI-converted YAML."),
            ("/mitcue overlay", "Show or hide the overlay."),
            ("/mitcue preview [fight] [phase]", "Simulate a pull, for example /mitcue preview top p3. Again to stop."),
            ("/mitcue reset", "Reset the live session."),
            ("/mitcue debug", "Open the Debug page."),
        ];
        var first = true;
        foreach (var (command, text) in commands)
        {
            if (!first)
            {
                this.ui.Gap(Space.X150);
                this.ui.Hairline();
                this.ui.Gap(Space.X150);
            }

            first = false;
            this.ui.Text(command, TextStyle.Label);
            this.ui.Gap(Space.X050);
            this.ui.Muted(text);
        }
    }
}
