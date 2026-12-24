using System;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Umad.P5Celestriad;

// Fight-wide rolls (which element doubles when, the sector layout, which towers light, each
// Catastrophic Choice's variant) in Draw;
// the per-seat debuff in DrawPerPlayer.
public sealed class UmadP5CelestriadSettingsWindow
{
    public UmadP5CelestriadStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static readonly string[] DebuffLabels = ["Random", "Fire", "Ice", "Lightning", "Free (no debuff)"];
    private static readonly string[] VariantLabels = ["Random", "Aero (green)", "Earth (brown)"];
    private static readonly string[] LitTowerLabels = ["Random", "Middle single, outer pair"];
    private static readonly string[] OrderLabels =
    [
        "Random",
        "Fire, Ice, Lightning", "Fire, Lightning, Ice",
        "Ice, Fire, Lightning", "Ice, Lightning, Fire",
        "Lightning, Fire, Ice", "Lightning, Ice, Fire",
    ];

    // Solo, the player's own debuff sits in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (SettingsGrid.Reset())
        {
            ResetAll();
            if (solo) Overrides.Debuff.Mine = null;
        }

        if (SettingsGrid.Begin("##p5celestriad"))
        {
            if (solo) DrawDebuff();

            SettingsGrid.Row("Doubled element:");
            DrawOrder("##celdoubleorder", Overrides.DoubleOrder, v => Overrides.DoubleOrder = v);

            SettingsGrid.Row("Sectors from NE:");
            DrawOrder("##celsectororder", Overrides.SectorOrder, v => Overrides.SectorOrder = v);

            SettingsGrid.Row("Lit towers:");
            var lit = Overrides.FixedLitTowers ? 1 : 0;
            if (SettingsGrid.Pick("##cellit", ref lit, LitTowerLabels))
                Overrides.FixedLitTowers = lit == 1;

            SettingsGrid.Row("Set 1 variant:");
            DrawVariant("##celset1", Overrides.Set1, v => Overrides.Set1 = v);

            SettingsGrid.Row("Set 3 variant:");
            DrawVariant("##celset3", Overrides.Set3, v => Overrides.Set3 = v);

            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) Overrides.Debuff.Clear();
        if (SettingsGrid.Begin("##p5celestriadplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##celseat", editingSeat);
            DrawDebuff();
            SettingsGrid.ForcedRecapRow("Debuffs set:", Overrides.Debuff);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawDebuff()
    {
        SettingsGrid.Row($"{(PerRole.SeatsActive ? "" : "Your ")}debuff:");
        var debuff = Overrides.Debuff.Effective(editingSeat) is { } d ? (int)d + 1 : 0;
        if (SettingsGrid.Pick("##celdebuff", ref debuff, DebuffLabels))
            Overrides.Debuff.Set(editingSeat, debuff == 0 ? null : (CelestriadDebuff)(debuff - 1));
    }

    private static void DrawOrder(string id, CelestriadElementOrder? current, Action<CelestriadElementOrder?> set)
    {
        var index = current is { } o ? (int)o + 1 : 0;
        if (SettingsGrid.Pick(id, ref index, OrderLabels))
            set(index == 0 ? null : (CelestriadElementOrder)(index - 1));
    }

    private static void DrawVariant(string id, CatastrophicVariantOverride current, Action<CatastrophicVariantOverride> set)
    {
        var index = (int)current;
        if (SettingsGrid.Pick(id, ref index, VariantLabels))
            set((CatastrophicVariantOverride)index);
    }

    private void ResetAll()
    {
        Overrides.DoubleOrder = null;
        Overrides.SectorOrder = null;
        Overrides.FixedLitTowers = false;
        Overrides.Set1 = CatastrophicVariantOverride.Random;
        Overrides.Set3 = CatastrophicVariantOverride.Random;
    }
}
