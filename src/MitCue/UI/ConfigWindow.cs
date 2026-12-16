using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using MitCue.Core;
using MitCue.Core.Fights;
using MitCue.Core.Plans;
using MitCue.Plans;
using MitCue.Runtime;
using MitCue.Util;

namespace MitCue.UI;

/// <summary>
/// Settings window: General, Overlay, Plans, Debug and About tabs. Values apply immediately (the runtime
/// watches <see cref="Configuration.Revision"/>) and are saved once no widget is being edited.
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

    private static readonly Vector4 ColorError = new(1f, 0.45f, 0.40f, 1f);
    private static readonly Vector4 ColorWarning = new(1f, 0.75f, 0.30f, 1f);
    private static readonly Vector4 ColorOk = new(0.50f, 0.88f, 0.50f, 1f);

    private readonly Plugin plugin;
    private string shareCode = string.Empty;
    private bool shareMakeActive = ShareCodeMakesActiveByDefault;
    private string shareMessage = string.Empty;
    private bool shareMessageIsError;
    private string? confirmDeleteId;
    private bool selectDebugTab;
    private string debugText = string.Empty;
    private double debugBuiltAt = double.NegativeInfinity;
    private bool dirty;

    /// <summary>Creates the window (closed).</summary>
    public ConfigWindow(Plugin plugin)
        : base("MitCue###MitCueConfig")
    {
        this.plugin = plugin;
        this.Size = new Vector2(720, 560);
        this.SizeCondition = ImGuiCond.FirstUseEver;
        this.SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(480, 360),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    /// <summary>Opens the window on the Debug tab.</summary>
    public void OpenDebug()
    {
        this.IsOpen = true;
        this.selectDebugTab = true;
    }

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

    /// <summary>A column choice for the combo: the column's label, or "any column for my job" (in slot H2, when set).</summary>
    private static string ColumnLabel(MitPlan plan, PlayerMapping mapping)
    {
        if (mapping.AssigneeKey == null)
            return mapping.Slot != null ? $"any column for my job in slot {mapping.Slot}" : "any column for my job";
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
        this.DrawStatus();

        using var tabs = ImRaii.TabBar("##mitcueTabs");
        if (!tabs)
            return;

        this.Tab("General", this.DrawGeneral);
        this.Tab("Overlay", this.DrawOverlay);
        this.Tab("Plans", this.DrawPlans);

        var debugFlags = this.selectDebugTab ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
        this.selectDebugTab = false;
        using (var debug = ImRaii.TabItem("Debug", debugFlags))
        {
            if (debug)
                this.Guarded("ui.config.debug", "Drawing the Debug tab", this.DrawDebug);
        }

        this.Tab("About", this.DrawAbout);
    }

    private void Tab(string label, Action body)
    {
        using var tab = ImRaii.TabItem(label);
        if (tab)
            this.Guarded("ui.config." + label, $"Drawing the {label} tab", body);
    }

    private void Guarded(string key, string context, Action body)
    {
        try
        {
            body();
        }
        catch (Exception ex)
        {
            this.plugin.Errors.Report(key, context, ex);
            ImGui.TextColored(ColorError, "This tab hit an error: " + ErrorReporter.Describe(ex));
        }
    }

    private void DrawStatus()
    {
        var sessions = this.plugin.Sessions;
        ImGui.TextWrapped("Status: " + sessions.Status);
        if (this.plugin.Preview.IsActive)
            ImGui.TextColored(ColorOk, "Preview running: " + this.plugin.Preview.Description + " (/mitcue preview to stop)");

        var problems = this.plugin.Errors.Snapshot();
        if (problems.Length > 0)
        {
            // Only the header is in the warning colour (read the normal text colour before pushing it).
            var normalText = ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
            using var color = ImRaii.PushColor(ImGuiCol.Text, ColorWarning);
            if (ImGui.CollapsingHeader($"Problems ({problems.Length})###mitcueProblems"))
            {
                using var reset = ImRaii.PushColor(ImGuiCol.Text, normalText);
                foreach (var p in problems)
                    ImGui.TextWrapped($"{p.Context}: {p.Message}");
            }
        }

        ImGui.Separator();
    }

    // ---- General ------------------------------------------------------------------------

    private void DrawGeneral()
    {
        var cfg = this.plugin.Config;

        // Every edit is clamped (Ctrl+click lets ImGui take any typed value); the due lead never exceeds the
        // lookahead, since uses before the lookahead do not count for a reminder.
        ImGui.TextDisabled("Timing");
        var lookahead = cfg.Lookahead;
        if (ImGui.SliderFloat("Show reminders this early", ref lookahead, Configuration.MinLookahead, Configuration.MaxLookahead, "%.0f s", ImGuiSliderFlags.AlwaysClamp))
        {
            cfg.Lookahead = lookahead;
            this.ChangedValues();
        }

        var dueLead = cfg.DueLead;
        var maxDueLead = Math.Min(Configuration.MaxDueLead, cfg.Lookahead);
        if (ImGui.SliderFloat("Turn \"NOW\" this early", ref dueLead, 0f, maxDueLead, "%.1f s", ImGuiSliderFlags.AlwaysClamp))
        {
            cfg.DueLead = dueLead;
            this.ChangedValues();
        }

        ImGui.Spacing();
        ImGui.TextDisabled("Sound");
        var sound = cfg.SoundEnabled;
        if (ImGui.Checkbox("Play a sound when a reminder turns NOW", ref sound))
        {
            cfg.SoundEnabled = sound;
            this.Changed();
        }

        var effect = cfg.SoundEffect;
        ImGui.SetNextItemWidth(160 * ImGuiHelpers.GlobalScale);
        if (ImGui.SliderInt("Sound effect <se.N>", ref effect, Configuration.MinSoundEffect, Configuration.MaxSoundEffect))
        {
            cfg.SoundEffect = Math.Clamp(effect, Configuration.MinSoundEffect, Configuration.MaxSoundEffect);
            this.Changed();
        }

        ImGui.SameLine();
        if (ImGui.Button("Test"))
            this.plugin.RequestTestSound();

        ImGui.Spacing();
        ImGui.TextDisabled("Reminders");
        var track = cfg.TrackDoneMissed;
        if (ImGui.Checkbox("Track done/missed (keep used and missed calls listed with a check or a cross)", ref track))
        {
            cfg.TrackDoneMissed = track;
            this.Changed();
        }

        using (ImRaii.Disabled(!cfg.TrackDoneMissed))
        {
            var summary = cfg.PostPullSummary;
            if (ImGui.Checkbox("Print a done/missed summary after each pull", ref summary))
            {
                cfg.PostPullSummary = summary;
                this.Changed();
            }
        }

        var others = cfg.ShowOtherAssignees;
        if (ImGui.Checkbox("Also show my co-healer's calls (the plan's other columns for my role), dimmed", ref others))
        {
            cfg.ShowOtherAssignees = others;
            this.Changed();
        }

        var skipped = cfg.ShowSkipped;
        if (ImGui.Checkbox("Show reminders skipped by a phase push", ref skipped))
        {
            cfg.ShowSkipped = skipped;
            this.Changed();
        }

        var slotLabel = cfg.DefaultSlot ?? "(not set)";
        ImGui.SetNextItemWidth(160 * ImGuiHelpers.GlobalScale);
        using (var combo = ImRaii.Combo("My usual party slot", slotLabel))
        {
            if (combo)
            {
                if (ImGui.Selectable("(not set)", cfg.DefaultSlot == null))
                {
                    cfg.DefaultSlot = null;
                    this.Changed();
                }

                foreach (var slot in Configuration.SlotChoices)
                {
                    if (ImGui.Selectable(slot, cfg.DefaultSlot == slot))
                    {
                        cfg.DefaultSlot = slot;
                        this.Changed();
                    }
                }
            }
        }

        ImGui.SameLine();
        ImGui.TextDisabled("(?)");
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(
                "Used to suggest which column of a plan is yours when your job alone is not enough.\n" +
                "Only on a job of the slot's role: MT/OT for tanks, H1/H2 for healers, M1/M2 for melee, R1/R2 for ranged.");

        var fast = cfg.PreviewFast;
        if (ImGui.Checkbox("Run /mitcue preview at 4x speed", ref fast))
        {
            cfg.PreviewFast = fast;
            this.Changed();
        }

        ImGui.Spacing();
        ImGui.TextDisabled("Actions");
        var auto = cfg.AutoExecute;
        if (ImGui.Checkbox("Automatically execute actions", ref auto))
        {
            cfg.AutoExecute = auto;
            this.Changed();
        }

        ImGui.SameLine();
        ImGui.TextDisabled("(?)");
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(
                "When one of your calls turns NOW in a real pull, MitCue uses its action for you (never in /mitcue preview).\n" +
                "It waits until the game would take the action and you are free to act, and uses each call once.\n" +
                "Placed areas (Asylum, Sacred Soil, Liturgy of the Bell) go at your feet, Reprisal around you.\n" +
                "A call on \"Tank\" or \"MT\" goes to the tank the enemies are attacking, one on \"OT\" or \"Co-Tank\" to the other\n" +
                "tank. A healer's single-target call that names no one goes on your target only if it is in your party.\n" +
                "Yours to press: calls on both tanks, on anyone else (R1, H2) or on a tank while both tanks are being attacked,\n" +
                "optional calls, limit breaks, movement, Rescue, Provoke and Shirk.");

        ImGui.Spacing();
        ImGui.TextDisabled("Recording");
        var record = cfg.RecordPulls;
        if (ImGui.Checkbox("Record pulls (event log for tuning the sync; no player names)", ref record))
        {
            cfg.RecordPulls = record;
            this.Changed();
        }

        ImGui.TextDisabled("Folder: " + this.plugin.Recorder.Directory);
        if (this.plugin.Recorder.CurrentFile is { } file)
            ImGui.TextColored(ColorOk, $"Recording to {Path.GetFileName(file)} ({this.plugin.Recorder.LinesWritten} lines)");
    }

    // ---- Overlay ------------------------------------------------------------------------

    private void DrawOverlay()
    {
        var cfg = this.plugin.Config;

        this.Check("Show the overlay (/mitcue overlay)", cfg.OverlayEnabled, v => cfg.OverlayEnabled = v);
        this.Check("Lock position", cfg.OverlayLocked, v => cfg.OverlayLocked = v);
        this.Check("Click-through (mouse clicks pass through; implies locked)", cfg.OverlayClickThrough, v => cfg.OverlayClickThrough = v);
        this.Check("Always show (sample rows when idle, to position it)", cfg.AlwaysShowOverlay, v => cfg.AlwaysShowOverlay = v);

        var scale = cfg.OverlayScale;
        if (ImGui.SliderFloat("Scale", ref scale, Configuration.MinOverlayScale, Configuration.MaxOverlayScale, "%.2fx", ImGuiSliderFlags.AlwaysClamp))
        {
            cfg.OverlayScale = scale;
            this.ChangedValues();
        }

        var opacity = cfg.OverlayOpacity;
        if (ImGui.SliderFloat("Background opacity", ref opacity, 0f, 1f, "%.2f", ImGuiSliderFlags.AlwaysClamp))
        {
            cfg.OverlayOpacity = opacity;
            this.ChangedValues();
        }

        var rows = cfg.MaxRows;
        if (ImGui.SliderInt("Maximum rows", ref rows, Configuration.MinRows, Configuration.MaxRowsLimit, "%d", ImGuiSliderFlags.AlwaysClamp))
        {
            cfg.MaxRows = rows;
            this.ChangedValues();
        }

        ImGui.Spacing();
        ImGui.TextDisabled("Columns");
        this.Check("Action icons", cfg.ShowIcons, v => cfg.ShowIcons = v);
        this.Check("Mechanic name", cfg.ShowMechanic, v => cfg.ShowMechanic = v);
        this.Check("Target and notes", cfg.ShowTargetAndNotes, v => cfg.ShowTargetAndNotes = v);
        this.Check("Cooldown / resource warnings (\"ready in 6s\", \"no Lily\")", cfg.ShowCooldownWarnings, v => cfg.ShowCooldownWarnings = v);
        this.Check("Header line (fight, phase, clock)", cfg.ShowHeader, v => cfg.ShowHeader = v);

        ImGui.Spacing();
        if (ImGui.Button("Reset position"))
            this.plugin.ResetOverlayPosition();
        ImGui.SameLine();
        ImGui.TextDisabled("Unlock it and drag it anywhere; the position is remembered.");
    }

    private void Check(string label, bool value, Action<bool> set)
    {
        if (ImGui.Checkbox(label, ref value))
        {
            set(value);
            this.Changed();
        }
    }

    // ---- Plans --------------------------------------------------------------------------

    private void DrawPlans()
    {
        var store = this.plugin.Plans;
        var data = this.plugin.Data;

        // Draw runs on the framework thread: load on first use (both calls do nothing once loaded).
        data.EnsureLoaded();
        store.EnsureLoaded();
        if (!store.Loaded || !data.Loaded)
        {
            ImGui.TextDisabled("Loading...");
            return;
        }

        ImGui.TextDisabled("Active plan per fight and job");
        if (data.FightList.Count == 0)
        {
            ImGui.TextWrapped("No fight definitions are loaded yet, so plans cannot be activated. See Problems above.");
        }
        else
        {
            this.DrawActivePlans(store, data.FightList);
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextDisabled($"Plans ({store.All.Count})");
        this.DrawPlanList(store);

        ImGui.Spacing();
        ImGui.Separator();
        this.DrawImport(store);
    }

    private void DrawActivePlans(PlanStore store, IReadOnlyList<FightDefinition> fights)
    {
        var currentJob = this.plugin.Frame.Job;
        using var table = ImRaii.Table("##activePlans", 4, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp);
        if (!table)
            return;

        ImGui.TableSetupColumn("Fight", ImGuiTableColumnFlags.WidthStretch, 1.2f);
        ImGui.TableSetupColumn("Job", ImGuiTableColumnFlags.WidthFixed, 50 * ImGuiHelpers.GlobalScale);
        ImGui.TableSetupColumn("Active plan", ImGuiTableColumnFlags.WidthStretch, 2f);
        ImGui.TableSetupColumn("My column", ImGuiTableColumnFlags.WidthStretch, 1.6f);
        ImGui.TableHeadersRow();

        foreach (var fight in fights)
        {
            var plansForFight = store.ForFight(fight.Key).ToList();
            var jobs = new SortedSet<Job>(plansForFight.SelectMany(p => PlanStore.JobsOf(p.Plan)));
            if (currentJob != Job.None)
                jobs.Add(currentJob);
            if (jobs.Count == 0)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(fight.Name);
                ImGui.TableNextColumn();
                ImGui.TableNextColumn();
                ImGui.TextDisabled("no plans for this fight yet");
                ImGui.TableNextColumn();
                continue;
            }

            foreach (var job in jobs)
            {
                using var id = ImRaii.PushId($"{fight.Key}/{job}");
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(fight.Name);
                ImGui.TableNextColumn();
                if (job == currentJob)
                    ImGui.TextColored(ColorOk, job.ToString());
                else
                    ImGui.TextUnformatted(job.ToString());

                ImGui.TableNextColumn();
                var active = this.DrawActivePlanCombo(store, fight, job, plansForFight);

                ImGui.TableNextColumn();
                if (active != null)
                    this.DrawColumnCombo(store, active, job);
                else
                    ImGui.TextDisabled("-");
            }
        }
    }

    private StoredPlan? DrawActivePlanCombo(PlanStore store, FightDefinition fight, Job job, List<StoredPlan> plansForFight)
    {
        var active = store.ActivePlanFor(fight.Key, job, out var automatic);
        var explicitNone = this.plugin.Config.ActivePlans.TryGetValue(PlanStore.ActiveKey(fight.Key, job), out var chosenId) && chosenId.Length == 0;
        var preview = explicitNone ? "(no plan)"
            : active == null ? "(automatic: none)"
            : automatic ? $"(automatic) {active.DisplayName}"
            : active.DisplayName;

        ImGui.SetNextItemWidth(-1);
        using var combo = ImRaii.Combo("##plan", preview);
        if (!combo)
            return active;

        if (ImGui.Selectable("(automatic: the bundled plan for this job, else my own plan for it)", automatic && !explicitNone))
            store.SetActive(fight.Key, job, null);
        if (ImGui.Selectable("(no plan: no reminders for this job)", explicitNone))
            store.SetActive(fight.Key, job, string.Empty);
        foreach (var p in plansForFight)
        {
            if (ImGui.Selectable($"{p.DisplayName} [{p.SourceLabel}]###{p.Id}", !automatic && active == p))
                store.SetActive(fight.Key, job, p.Id);
        }

        return active;
    }

    private void DrawColumnCombo(PlanStore store, StoredPlan stored, Job job)
    {
        var plan = stored.Plan;

        // The current job's row follows the party, as the live session does (the tank pair it plays); the party says
        // nothing about the player's other jobs.
        var party = job == this.plugin.Frame.Job ? PartyJobs.Of(this.plugin.Frame.PartyJobMask) : null;
        var mapping = store.MappingFor(plan, job, party);
        var current = mapping.AssigneeKey == null ? $"({ColumnLabel(plan, mapping)})" : ColumnLabel(plan, mapping);

        // A suggestion whose slot is a guess (LPDU TEA's tanks without a usual slot) or not known (its Monk) says so, and
        // its tooltip says how to choose (the status line says the same for the current job).
        var seat = mapping.IsSuggestion ? store.UnknownSeatFor(plan, job, party) : null;
        var preview = !mapping.IsSuggestion ? current
            : seat == null ? $"(suggested) {current}"
            : seat.Guess != null ? $"(suggested, a guess) {current}"
            : $"(suggested, no slot) {current}";

        ImGui.SetNextItemWidth(-1);
        using var combo = ImRaii.Combo("##column", preview);
        if (seat != null && ImGui.IsItemHovered() && store.SeatHint(plan, job, party) is { } hint)
            ImGui.SetTooltip(hint);
        if (!combo)
            return;

        // Saved for this job only: the other jobs' rows keep their own column. The suggestion is the one the overlay
        // uses without a choice (the job's column with the job-less calls of the player's slot, or "any column for my
        // job" when the job's calls are in several columns).
        var suggestion = PlanStore.SuggestedMapping(plan, job, this.plugin.Config.DefaultSlot, party);
        if (ImGui.Selectable($"(suggested: {ColumnLabel(plan, suggestion)})", mapping.IsSuggestion))
            store.SetMapping(plan, job, null);
        if (ImGui.Selectable("(any column for my job)", !mapping.IsSuggestion && mapping.AssigneeKey == null))
            store.SetMapping(plan, job, new PlayerMapping { AssigneeKey = null, Slot = null });
        foreach (var assignee in plan.Assignees)
        {
            var selected = !mapping.IsSuggestion && string.Equals(mapping.AssigneeKey, assignee.Key, StringComparison.OrdinalIgnoreCase);
            if (ImGui.Selectable($"{AssigneeLabel(assignee)}###{assignee.Key}", selected))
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
            ImGui.TextWrapped("No plans yet. Use \"Import from sheet...\" below, or paste a share code.");
            return;
        }

        using var table = ImRaii.Table("##plans", 6, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp);
        if (!table)
            return;

        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch, 2.5f);
        ImGui.TableSetupColumn("Fight", ImGuiTableColumnFlags.WidthStretch, 0.6f);
        ImGui.TableSetupColumn("Source", ImGuiTableColumnFlags.WidthStretch, 1.2f);
        ImGui.TableSetupColumn("Columns", ImGuiTableColumnFlags.WidthStretch, 0.7f);
        ImGui.TableSetupColumn("Entries", ImGuiTableColumnFlags.WidthStretch, 0.6f);
        ImGui.TableSetupColumn("##actions", ImGuiTableColumnFlags.WidthStretch, 1.6f);
        ImGui.TableHeadersRow();

        StoredPlan? toDelete = null;
        foreach (var p in store.All)
        {
            using var id = ImRaii.PushId(p.Id);
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(p.DisplayName);
            if (ImGui.IsItemHovered() && p.Plan.Source?.Url is { Length: > 0 } url)
                ImGui.SetTooltip(url);
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(p.Plan.Fight);
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(p.SourceLabel);
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(p.Plan.Assignees.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (ImGui.IsItemHovered() && p.Plan.Assignees.Count > 0)
                ImGui.SetTooltip(string.Join("\n", p.Plan.Assignees.Select(AssigneeLabel)));
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(p.Plan.Entries.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
            ImGui.TableNextColumn();

            if (ImGui.SmallButton("Copy share code"))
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

            if (!p.IsReadOnly)
            {
                ImGui.SameLine();
                var confirming = this.confirmDeleteId == p.Id;
                using (ImRaii.PushColor(ImGuiCol.Text, ColorError, confirming))
                {
                    if (ImGui.SmallButton(confirming ? "Click again to delete" : "Delete"))
                    {
                        if (confirming)
                            toDelete = p;
                        else
                            this.confirmDeleteId = p.Id;
                    }
                }
            }
        }

        if (toDelete != null)
        {
            this.confirmDeleteId = null;
            if (store.Delete(toDelete.Id, out var error))
                this.SetShareMessage($"Deleted \"{toDelete.DisplayName}\".", false);
            else
                this.SetShareMessage("Delete failed: " + error, true);
        }
    }

    private void DrawImport(PlanStore store)
    {
        ImGui.TextDisabled("Import");
        if (ImGui.Button("Import from sheet..."))
            this.plugin.OpenImport();
        ImGui.SameLine();
        ImGui.TextDisabled("(?)");
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(
                "Import a plan from a Google Sheets or Docs link (shared as \"Anyone with the link\"), from cells copied out of\n" +
                "Google Sheets, or from YAML that an AI chat converted for you (the window gives you the prompt).\n" +
                "You review every entry (mechanic, timing, actions) before it is saved. Also: /mitcue import");
        }

        ImGui.TextWrapped(
            "Paste a link to the plan (or its cells), check the entries, save. Plans read from a link keep the sheet's colours, " +
            "so grey \"optional\" calls stay optional.");

        ImGui.TextUnformatted("Share code:");
        ImGui.InputTextMultiline("##shareCode", ref this.shareCode, ShareCodeMaxBytes, new Vector2(-1, 70 * ImGuiHelpers.GlobalScale));
        var job = this.plugin.Frame.Job;

        // Above the button, so it is seen before importing; unticked until the player ticks it (not saved).
        if (job != Job.None)
        {
            ImGui.Checkbox($"Make an imported share code my active plan as {job}", ref this.shareMakeActive);
            ImGui.SameLine();
            ImGui.TextDisabled("(?)");
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(
                    "Ticked: the plan becomes your active plan for its fight as your current job (when it has calls for it).\n" +
                    "Unticked: it is only saved, e.g. to look at a co-healer's plan; choose it in the table above to use it.");
            }
        }

        if (ImGui.Button("Import share code"))
        {
            var ok = store.ImportShareCode(this.shareCode, job, this.shareMakeActive && job != Job.None, out _, out var message);
            this.SetShareMessage(message, !ok);
            if (ok)
                this.shareCode = string.Empty;
        }

        ImGui.SameLine();
        if (ImGui.Button("Paste from clipboard"))
            this.shareCode = ImGui.GetClipboardText() ?? string.Empty;
        ImGui.SameLine();
        if (ImGui.Button("Reload plans"))
        {
            store.Reload();
            this.SetShareMessage($"Reloaded {store.All.Count} plans.", false);
        }

        if (this.shareMessage.Length > 0)
            ImGui.TextColoredWrapped(this.shareMessageIsError ? ColorError : ColorOk, this.shareMessage);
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

        if (ImGui.Button("Copy to clipboard"))
            ImGui.SetClipboardText(DebugReport.Build(this.plugin));
        ImGui.SameLine();
        if (ImGui.Button("Reset live session"))
            this.plugin.ResetLiveSession();
        ImGui.SameLine();
        if (ImGui.Button("Reload data"))
            this.plugin.ReloadData();
        ImGui.SameLine();
        if (ImGui.Button("Clear problems"))
            this.plugin.Errors.ClearPrefix(string.Empty);

        using var child = ImRaii.Child("##debugText", new Vector2(-1, -1), true, ImGuiWindowFlags.HorizontalScrollbar);
        if (child)
            ImGui.TextUnformatted(this.debugText);
    }

    // ---- About --------------------------------------------------------------------------

    private void DrawAbout()
    {
        ImGui.TextWrapped(
            "MitCue imports your raid's mitigation plan and, during the fight, shows a small window telling you " +
            "which of YOUR actions to press next, synced to the boss using the fight's timeline.");
        ImGui.Spacing();
        ImGui.TextWrapped(
            "MitCue reads what the game shows you (cast bars, resolved actions, your cooldowns) to time its reminders. " +
            "It never changes your hotbars, and it presses nothing for you unless you turn on \"Automatically execute actions\" " +
            "in General: then it uses your calls' actions when they turn NOW.");
        ImGui.Spacing();
        ImGui.TextWrapped("Commands:");
        ImGui.BulletText("/mitcue - open or close this window");
        ImGui.BulletText("/mitcue import - import a plan from a Google Sheets/Docs link, pasted cells or AI-converted YAML");
        ImGui.BulletText("/mitcue overlay - show or hide the overlay");
        ImGui.BulletText("/mitcue preview [fight] [phase] - simulate a pull (again to stop), e.g. /mitcue preview top p3");
        ImGui.BulletText("/mitcue reset - reset the live session");
        ImGui.BulletText("/mitcue debug - open the Debug tab");
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextWrapped("Fight timelines from cactbot (https://github.com/OverlayPlugin/cactbot), Apache License 2.0.");
        ImGui.TextDisabled($"Version {this.plugin.Version}");
    }
}
