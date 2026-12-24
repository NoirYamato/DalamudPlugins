using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

public sealed class DsrP1TheVaultSettingsWindow
{
    private static readonly string[] PartLabels =
        ["The pull", "Hyperdimensional Slash", "Knockback and Shining Blade", "Heavensflame", "The last raidwide", "Pure of Heart"];
    private static readonly string[] WallLabels = ["Auto", "North", "East", "South", "West"];
    private static readonly string[] DashLabels = ["Auto", "Clockwise", "Counter-clockwise"];
    private static readonly string[] DimensionLabels = ["Auto", "Empty Dimension", "Full Dimension"];
    private static readonly string[] KnightLabels = ["Auto", "Ser Adelphel", "Ser Grinnaux"];

    public DsrP1TheVaultStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "The pull plays the whole phase. A later start puts the knights, the party, the Aetherial Tears and the Magic Vulnerability Up where they are by then; Pure of Heart starts as both knights have fallen.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part,
        DsrP1TheVaultParts.All, PartLabels, StartFromTip);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            ResetFight();
            if (solo) ResetMine();
        }
        if (SettingsGrid.Begin("##dsrp1vault"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##dsrp1start", Overrides.StartFrom, DsrP1TheVaultParts.All, PartLabels, StartFromTip);
            SettingsGrid.Section("Rolls");
            Overrides.TetherTarget = DsrSettings.Target("Shield Bash tether:", "##dsrp1tether", Overrides.TetherTarget,
                "Whom Ser Adelphel's tether starts on, never a tank. A tank takes it from them.");
            if (solo) DrawFirstBeams();
            Overrides.HeavensblazeTarget = DsrSettings.Target("Heavensblaze:", "##dsrp1blaze", Overrides.HeavensblazeTarget,
                "Whom the stack goes at, never a tank.");
            Overrides.Wall = SettingsGrid.Combo("Adelphel returns:", "##dsrp1wall", Overrides.Wall, WallLabels,
                "The wall Ser Adelphel comes back at, where his dashes start and end.");
            Overrides.Dashes = SettingsGrid.Combo("His first dash:", "##dsrp1dash", Overrides.Dashes, DashLabels,
                "Which neighbouring wall he dashes to first; the party's safe corner is on that side, past it.");
            if (solo) DrawMarker();
            Overrides.LastDimension = SettingsGrid.Combo("Last Dimension:", "##dsrp1dimension", Overrides.LastDimension, DimensionLabels,
                "Empty Dimension is safe under Ser Grinnaux, Full Dimension away from him.");
            Overrides.FirstToFall = SettingsGrid.Combo("First to fall:", "##dsrp1fall", Overrides.FirstToFall, KnightLabels,
                "The knight who falls first; the other starts his Steel and falls before it ends.");
            SettingsGrid.End();
        }
        SettingsGrid.Note("Pure of Heart hits as it does with Ser Charibert under 30% of his health.");
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset())
        {
            Overrides.FirstBeams.Clear();
            Overrides.Marker.Clear();
        }
        if (SettingsGrid.Begin("##dsrp1vaultplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##dsrp1seat", editingSeat);
            DrawFirstBeams();
            DrawMarker();
            SettingsGrid.ForcedRecapRow("Slash sets chosen:", Overrides.FirstBeams);
            SettingsGrid.ForcedRecapRow("Markers chosen:", Overrides.Marker);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ResetFight()
    {
        Overrides.TetherTarget = null;
        Overrides.HeavensblazeTarget = null;
        Overrides.Wall = null;
        Overrides.Dashes = null;
        Overrides.LastDimension = null;
        Overrides.FirstToFall = null;
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.FirstBeams.Mine = null;
        Overrides.Marker.Mine = null;
    }

    private void DrawFirstBeams()
        => SettingsGrid.PlayerRadios("slash line:", "##dsrp1beam", Overrides.FirstBeams, editingSeat, [true, false], ["First set", "Second set"]);

    // Only the markers the seat's role can be given.
    private void DrawMarker()
    {
        var offered = Offered(PerRole.SeatsActive ? editingSeat : SettingsGrid.YourSeat());
        SettingsGrid.PlayerRadios("marker:", "##dsrp1marker", Overrides.Marker, editingSeat, offered,
            [.. offered.Select(marker => marker.ToString())]);
    }

    internal static IReadOnlyList<PlaystationMarker> Offered(PartyRole? seat)
        => Enum.GetValues<PlaystationMarker>().Where(marker => seat is not { } role || DsrP1TheVaultState.CanHold(role, marker)).ToList();
}
