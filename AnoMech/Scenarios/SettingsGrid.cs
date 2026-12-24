using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Look;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios;

// The rows of a scenario's settings: a label, then its choices. Each row is drawn as the next one starts (Rows), and a
// click is handed to the call that drew what was clicked in the frame after.
internal static class SettingsGrid
{
    public static bool Begin(string id)
    {
        Rows.Begin(id);
        return true;
    }

    public static void End() => Rows.End();

    // Controls are as wide as what they hold; kept for the windows that still ask.
    public static void ItemWidth(float width) { }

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

    // Puts the scenario's rolls back to the fight's own. Drawn ahead of the rows it resets.
    public static bool Reset(string label = "Reset") => Rows.Above(label);

    // The rows below are a different kind of setting: a card of their own, under this title. Used to split a panel's
    // fight-wide rolls from its per-player ones.
    public static void Section(string label, string? tooltip = null) => Rows.Section(label, tooltip);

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
        if (Pick(id, ref idx, labels) && idx is >= 0 and < 8) current = (PartyRole)idx;
        Tip("Which seat the rows below are for. Each seat keeps its own settings; everyone left on Random gets the fight's usual roll.");
        return current;
    }

    // Read-only recap of every seat a per-player setting is forced for, so the host can see the
    // whole assignment without clicking through eight seats.
    public static void ForcedRecapRow(string label, IPerRoleSetting setting)
    {
        if (!PerRole.SeatsActive || setting.Describe() is not { } text) return;
        Row(label);
        Note(text);
    }

    // Combinations the fight can't produce, shown while the host is still editing rather than
    // left for the run to drop and log. Drawn at the bottom of the panel, after End().
    public static void ConflictRows(SettingsConflicts conflicts)
    {
        foreach (var problem in conflicts.Problems) Problem($"Can't happen: {problem}");
    }

    public static void Problem(string text)
    {
        Ui.Gap(8f);
        Ui.Banner(text, Theme.Red);
        Ui.Gap(8f);
    }

    public static void Row(string label) => Rows.Row(label);

    // A per-player row. Solo it is one of the scenario panel's own rows, so it says whose it is; with seats it reads after
    // the seat picker.
    public static void PlayerRow(string label) => Row(PlayerLabel(label));

    internal static string PlayerLabel(string label) =>
        !PerRole.SeatsActive && !label.StartsWith("You", StringComparison.Ordinal) ? $"Your {label}"
        : char.ToUpperInvariant(label[0]) + label[1..];

    // ---- What a row holds. Each `label` takes ImGui's ##id. ----

    // One of the row's choices, one of which is on. True when it was clicked.
    public static bool Option(string label, bool on) => Rows.Option(label, on);

    // One of the row's choices, each on or off by itself.
    public static bool Toggle(string label, ref bool on)
    {
        if (!Rows.Toggle(label, on)) return false;
        on = !on;
        return true;
    }

    public static bool Switch(string id, ref bool on) => Rows.Switch(id, ref on);

    // One of `labels`, picked from a menu. True when another was picked.
    public static bool Pick(string id, ref int index, string[] labels) => Rows.Pick(id, ref index, labels);

    public static bool Button(string label) => Rows.Button(label);

    // Quiet words in a row, or under the rows once they have ended.
    public static void Note(string text) => Rows.Note(text);

    // Tells more about the choice just drawn, or about the row when it has none yet.
    public static void Tip(string text) => Rows.Tip(text);

    // The same for the choice just added alone.
    public static void OptionTip(string text) => Rows.OptionTip(text);

    // ---- Rows for a roll ----

    // Random first in `labels`, then T's values in their order.
    public static T? Combo<T>(string label, string id, T? current, string[] labels, string tooltip, float width = 170f) where T : struct, Enum
    {
        Row(label);
        var index = current is { } forced ? Convert.ToInt32(forced) + 1 : 0;
        var changed = Pick(id, ref index, labels);
        Tip(tooltip);
        if (!changed) return current;
        return index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
    }

    // The fight's own pick first, then one for each of `values`.
    public static T? Radios<T>(string label, string id, T? current, IReadOnlyList<T> values, IReadOnlyList<string> labels,
        string? tooltip = null) where T : struct
    {
        Row(label);
        return Options(id, current, values, labels, "Auto", tooltip);
    }

    // The same as a per-player row, for `seat`. `unset` names the fight's own pick.
    public static void PlayerRadios<T>(string label, string id, PerRoleSetting<T> setting, PartyRole seat, IReadOnlyList<T> values,
        IReadOnlyList<string> labels, string? tooltip = null, string unset = "Auto") where T : struct
    {
        PlayerRow(label);
        var current = setting.Effective(seat);
        var picked = Options(id, current, values, labels, unset, tooltip);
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

    private static T? Options<T>(string id, T? current, IReadOnlyList<T> values, IReadOnlyList<string> labels, string unset,
        string? tooltip) where T : struct
    {
        if (tooltip != null) Tip(tooltip);
        if (Option($"{unset}{id}", current == null)) current = null;
        for (var i = 0; i < values.Count; i++)
            if (Option($"{labels[i]}{id}", current is { } picked && picked.Equals(values[i]))) current = values[i];
        return current;
    }
}
