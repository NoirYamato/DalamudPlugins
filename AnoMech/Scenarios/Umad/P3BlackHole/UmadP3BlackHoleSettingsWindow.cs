using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P3BlackHole;

// ImGui panel rendered in the main window's "Scenario config" pane when this scenario is
// active. Owns the StateOverrides instance and writes user choices into it.
public sealed class UmadP3BlackHoleSettingsWindow
{
    public UmadP3BlackHoleStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own picks sit in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
#if !DEBUG
        if (!solo)
        {
            SettingsGrid.Note("Everything here is per player: pick a seat below.");
            return;
        }
#endif
        if (SettingsGrid.Reset())
        {
#if DEBUG
            Overrides.SlapAttacks[0] = null;
#endif
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##umadp3blackhole"))
        {
            if (solo)
            {
                DrawLineNumber();
                DrawAccretion();
            }
#if DEBUG
            DrawFirstSlap();
            if (solo) DrawFirstSlapTarget();
#endif
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) ResetPerPlayer();
        if (SettingsGrid.Begin("##umadp3blackholeplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##bhseat", editingSeat);
            DrawLineNumber();
            DrawAccretion();
#if DEBUG
            DrawFirstSlapTarget();
#endif
            SettingsGrid.ForcedRecapRow("Lines set:", Overrides.LineNumber);
            SettingsGrid.ForcedRecapRow("Accretion set:", Overrides.Accretion);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    // Forces the seat into the slot carrying that line number (Auto = the fight's own roll).
    private void DrawLineNumber()
    {
        var v = Overrides.LineNumber.Effective(editingSeat);
        SettingsGrid.PlayerRow("line:");
        if (SettingsGrid.Option("Auto##line",   v == null)) Overrides.LineNumber.Set(editingSeat, null);
        if (SettingsGrid.Option("First##line",  v == 1))    Overrides.LineNumber.Set(editingSeat, 1);
        if (SettingsGrid.Option("Second##line", v == 2))    Overrides.LineNumber.Set(editingSeat, 2);
        if (SettingsGrid.Option("Third##line",  v == 3))    Overrides.LineNumber.Set(editingSeat, 3);
    }

    // Yes is dropped for tanks and third-in-line, which never carry Accretion in the fight.
    private void DrawAccretion()
    {
        var v = Overrides.Accretion.Effective(editingSeat);
        SettingsGrid.PlayerRow("Accretion:");
        if (SettingsGrid.Option("Auto##accretion", v == null))  Overrides.Accretion.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##accretion",  v == true))  Overrides.Accretion.Set(editingSeat, true);
        if (SettingsGrid.Option("No##accretion",   v == false)) Overrides.Accretion.Set(editingSeat, false);
    }

#if DEBUG
    private void DrawFirstSlap()
    {
        var v = Overrides.SlapAttacks[0];
        SettingsGrid.Row("1st Slap:");
        if (SettingsGrid.Option("Auto##firstslap",  v == null))                     Overrides.SlapAttacks[0] = null;
        if (SettingsGrid.Option("Left##firstslap",  v == ActionId.SlapHappy_Left))  Overrides.SlapAttacks[0] = ActionId.SlapHappy_Left;
        if (SettingsGrid.Option("Right##firstslap", v == ActionId.SlapHappy_Right)) Overrides.SlapAttacks[0] = ActionId.SlapHappy_Right;
    }

    private void DrawFirstSlapTarget()
    {
        var v = Overrides.FirstSlapAllOnMe.Effective(editingSeat);
        SettingsGrid.Row(PerRole.SeatsActive ? "1st Slap at:" : "1st Slap Target:");
        if (SettingsGrid.Option("Auto##firstslaptarget", v != true)) Overrides.FirstSlapAllOnMe.Set(editingSeat, null);
        if (SettingsGrid.Option($"{(PerRole.SeatsActive ? "This seat" : "Player")}##firstslaptarget", v == true))
            Overrides.FirstSlapAllOnMe.Set(editingSeat, true);
    }
#endif

    // Only matters when a tank slot is bot-driven. Two rows: the sim casts Thunder III twice.
    // Drawn from DrawMultiplayerSettings so it stays editable while Multiplayer is open.
    public void DrawThunderIIIPlan()
    {
        // Only the host's plan is read.
        var mpGuest = Plugin.Multiplayer is { IsConnected: true, IsHost: false };
        SettingsGrid.Begin("##bhthunderplan");
        SettingsGrid.Section("Thunder III plan", mpGuest ? "Only the host's plan is used in multiplayer." : "Which tank takes each set, as the planning tank bots will follow.");
        ImGui.BeginDisabled(mpGuest);
        DrawThunderIIIRow("##thunder1", "Set 1 (~42.6s):", Overrides.ThunderSet1, Overrides.ThunderSet2, v => Overrides.ThunderSet1 = v);
        DrawThunderIIIRow("##thunder2", "Set 2 (~83.9s):", Overrides.ThunderSet2, Overrides.ThunderSet1, v => Overrides.ThunderSet2 = v);
        ImGui.EndDisabled();
        SettingsGrid.End();
    }

    private static void DrawThunderIIIRow(string idSuffix, string label, ThunderIIIAssignment current, ThunderIIIAssignment otherSet, Action<ThunderIIIAssignment> set)
    {
        SettingsGrid.Row(label);
        DrawThunderIIIOption("MT invulns both" + idSuffix, ThunderIIIAssignment.MtInvulnsBoth, current, otherSet, set);
        DrawThunderIIIOption("OT invulns both" + idSuffix, ThunderIIIAssignment.OtInvulnsBoth, current, otherSet, set);
        DrawThunderIIIOption("Share, MT first" + idSuffix, ThunderIIIAssignment.ShareMtFirst, current, otherSet, set);
        DrawThunderIIIOption("Share, OT first" + idSuffix, ThunderIIIAssignment.ShareOtFirst, current, otherSet, set);
    }

    // Invuln and Share are separate pools: neither an invuln nor the big self-mit cooldowns
    // recover in the ~41s between sets.
    private static void DrawThunderIIIOption(string label, ThunderIIIAssignment option, ThunderIIIAssignment current, ThunderIIIAssignment otherSet, Action<ThunderIIIAssignment> set)
    {
        var isShare = option is ThunderIIIAssignment.ShareMtFirst or ThunderIIIAssignment.ShareOtFirst;
        var otherIsShare = otherSet is ThunderIIIAssignment.ShareMtFirst or ThunderIIIAssignment.ShareOtFirst;
        var blocked = isShare ? otherIsShare : option == otherSet;
        if (blocked) ImGui.BeginDisabled();
        if (SettingsGrid.Option(label, current == option) && !blocked) set(option);
        if (blocked)
        {
            ImGui.EndDisabled();
            SettingsGrid.OptionTip(isShare
                    ? "Both tanks already shared the other set -- their own mitigation kit's big cooldowns (120s/90s) can't recover in ~41s, so neither can reach the required mitigation again."
                    : "That tank already invulns the other set -- no tank invuln recovers in ~41s, so they can't do both.");
        }
    }

    private void ResetPerPlayer()
    {
        Overrides.LineNumber.Clear();
        Overrides.Accretion.Clear();
        Overrides.FirstSlapAllOnMe.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.LineNumber.Mine = null;
        Overrides.Accretion.Mine = null;
        Overrides.FirstSlapAllOnMe.Mine = null;
    }
}
