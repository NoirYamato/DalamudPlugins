using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Scenarios;

// Two-column "Label : options" layout for scenario config panels. SizingFixedFit
// makes column 0 fit the widest label, so every option group in column 1 starts at
// the same x. See TopP5DeltaSettingsWindow for the canonical usage.
internal static class SettingsGrid
{
    public static bool Begin(string id) =>
        ImGui.BeginTable(id, 2, ImGuiTableFlags.SizingFixedFit);

    // Widths of the panels' combos, scaled down inside the lobby's compact settings section.
    public static float WidthScale = 1f;

    public static void ItemWidth(float width) => ImGui.SetNextItemWidth(width * WidthScale * ImGuiHelpers.GlobalScale);

    // The local player's seat: in a run, the run's; else the one the next Start gives their job (the Role pick, Rotate's
    // next seat included). Null with no character. The main window supplies it.
    public static Func<PartyRole?> YourSeat { get; set; } = () => null;

    private static readonly string[] RoleLabels = ["MT", "OT", "H1", "H2", "M1", "M2", "R1", "R2"];

    public static string RoleLabel(PartyRole role) => RoleLabels[(int)role];

    // A light party has one of each role, so its seats go by that.
    public static string RoleLabel(PartyRole role, PartySeats seats) =>
        seats != PartySeats.Light ? RoleLabel(role)
        : role.IsTank() ? "Tank"
        : role.IsHealer() ? "Healer"
        : role is PartyRole.MeleeDpsA or PartyRole.MeleeDpsB ? "Melee"
        : "Ranged";

    // A divider inside the grid: the rows below it are a different kind of setting. Used to
    // split a panel's fight-wide rolls from its per-player ones.
    public static void Section(string label, string? tooltip = null)
    {
        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        ImGui.Spacing();
        ImGui.TextDisabled(label);
        if (tooltip != null && ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        ImGui.TableSetColumnIndex(1);
        ImGui.Spacing();
    }

    // For a panel with no per-player rows at all. Only worth saying while hosting, where the
    // host would otherwise go looking for a seat picker that isn't there.
    public static void FightOnlyNote()
    {
        if (!PerRole.SeatsActive) return;
        Section("Fight", "Every setting in this scenario is one roll the whole sim shares.");
    }

    // Who the per-player rows below are editing. Every seat keeps its own values, so this only
    // chooses which one is on screen. Drawn while hosting a session, where the eight seats are
    // real and claimed; solo has a single player whose seat follows their job, so the rows just
    // say "you". Returns the seat to edit.
    public static PartyRole SeatRow(string id, PartyRole current)
    {
        var mp = Plugin.Multiplayer;
        if (!PerRole.SeatsActive || mp == null) return current;
        Row("Editing:");
        var labels = new string[8];
        for (var i = 0; i < 8; i++)
        {
            var role = (PartyRole)i;
            var seat = mp.Session.ClaimedBy.TryGetValue(role, out var peerId)
                ? peerId == mp.MyPeerId ? "you" : mp.Session.NameOf(peerId)
                : "bot";
            labels[i] = $"{RoleLabel(role)} — {seat}";
        }
        var idx = (int)current;
        ItemWidth(220);
        if (ImGui.Combo(id, ref idx, labels, labels.Length) && idx is >= 0 and < 8)
            current = (PartyRole)idx;
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Which seat the rows below are for. Each seat keeps its own settings; everyone left on Random gets the fight's usual roll.");
        return current;
    }

    // Read-only recap of every seat a per-player setting is forced for, so the host can see the
    // whole assignment without clicking through eight seats.
    public static void ForcedRecapRow(string label, IPerRoleSetting setting)
    {
        if (!PerRole.SeatsActive || setting.Describe() is not { } text) return;
        Row(label);
        ImGui.TextDisabled(text);
    }

    // Combinations the fight can't produce, shown while the host is still editing rather than
    // left for the run to drop and log. Drawn at the bottom of the panel, after End().
    public static void ConflictRows(SettingsConflicts conflicts)
    {
        if (!conflicts.Any) return;
        foreach (var problem in conflicts.Problems)
            ImGui.TextColored(new Vector4(1f, 0.45f, 0.35f, 1f), $"Can't happen: {problem}");
    }

    // Begin a new option row: writes the label in column 0 and leaves the cursor
    // in column 1, ready for the option widgets.
    public static void Row(string label)
    {
        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        ImGui.AlignTextToFramePadding();   // vertically center label against the radio buttons
        ImGui.TextUnformatted(label);
        ImGui.TableSetColumnIndex(1);
    }

    // A per-player row. Solo it is one of the scenario panel's own rows, so it starts with a
    // capital; with seats it reads after the seat picker.
    public static void PlayerRow(string label) =>
        Row(PerRole.SeatsActive ? label : char.ToUpperInvariant(label[0]) + label[1..]);

    // A roll's row: Random first in `labels`, then T's values in their order.
    public static T? Combo<T>(string label, string id, T? current, string[] labels, string tooltip, float width = 170f) where T : struct, Enum
    {
        Row(label);
        var index = current is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        ItemWidth(width);
        var changed = ImGui.Combo(id, ref index, labels, labels.Length);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        if (!changed) return current;
        return index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
    }

    // A row of radio buttons: the fight's own pick first, which carries the tooltip, then one for each of `values`.
    public static T? Radios<T>(string label, string id, T? current, IReadOnlyList<T> values, IReadOnlyList<string> labels,
        string? tooltip = null) where T : struct
    {
        Row(label);
        return RadioButtons(id, current, values, labels, "Auto", tooltip);
    }

    // The same as a per-player row, for `seat`. `unset` names the fight's own pick.
    public static void PlayerRadios<T>(string label, string id, PerRoleSetting<T> setting, PartyRole seat, IReadOnlyList<T> values,
        IReadOnlyList<string> labels, string? tooltip = null, string unset = "Auto") where T : struct
    {
        PlayerRow(label);
        var current = setting.Effective(seat);
        var picked = RadioButtons(id, current, values, labels, unset, tooltip);
        if (!Nullable.Equals(picked, current)) setting.Set(seat, picked);
    }

    // A yes-or-no roll by the names of its two sides.
    public static bool? Either(string label, string id, bool? current, string yes, string no, string tooltip)
        => Radios(label, id, current, [true, false], [yes, no], tooltip);

    public static PartyRole? Seat(string label, string id, PartyRole? current, PartyRole[] seats, string? tooltip = null)
        => Radios(label, id, current, seats, Array.ConvertAll(seats, RoleLabel), tooltip);

    public static Direction? Directions(string label, string id, Direction? current, IReadOnlyList<Direction> directions, string? tooltip = null)
    {
        var names = directions.Select(direction => direction.Name()).ToList();
        int? index = current is not null && names.IndexOf(current.Name()) is >= 0 and var at ? at : null;
        return Radios(label, id, index, Enumerable.Range(0, names.Count).ToList(), names, tooltip) is { } picked ? directions[picked] : null;
    }

    private static T? RadioButtons<T>(string id, T? current, IReadOnlyList<T> values, IReadOnlyList<string> labels, string unset,
        string? tooltip) where T : struct
    {
        if (ImGui.RadioButton($"{unset}{id}", current == null)) current = null;
        if (tooltip != null && ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        for (var i = 0; i < values.Count; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{labels[i]}{id}", current is { } picked && picked.Equals(values[i]))) current = values[i];
        }
        return current;
    }

    public static void End() => ImGui.EndTable();
}
