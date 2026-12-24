using System;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Scenarios.Top.P6Gauntlet;

public sealed class TopP6GauntletSettingsWindow
{
    private static readonly TopP6GauntletPart[] Parts = Enum.GetValues<TopP6GauntletPart>();
    private static readonly string[] PartLabels = ["Cosmo Memory", "Exaflares 1", "Cosmo Arrow 2", "Exaflares 2", "Cosmo Meteor", "Magic Number"];
    private static readonly string[] TankLabels =
        ["Auto", "Cosmo Memory and Magic Number 1", "Cosmo Memory and Magic Number 2", "Magic Number 1", "Magic Number 2"];
    private static readonly string[] MeleeLabels = ["Auto", "First and the enrage", "Second and the enrage", "First only", "Second only"];

    public TopP6GauntletStateOverrides Overrides { get; } = new();

    private const string StartFromTip =
        "A later start puts Alpha Omega and the party on their spots for the autos, with the gauge and Brilliant or Spark of Dynamis as the run so far would leave them.";

    public StartFromPick StartFromPick => StartFromSetting.Pick(() => Overrides.StartFrom, part => Overrides.StartFrom = part, Parts, PartLabels, StartFromTip);

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        foreach (var problem in TopP6GauntletScenario.ModuleProblems())
            SettingsGrid.Problem(problem);
        if (SettingsGrid.Reset()) ResetAll(solo);
        if (SettingsGrid.Begin("##p6gauntlet"))
        {
            Overrides.StartFrom = StartFromSetting.Row("##p6gauntletstart", Overrides.StartFrom, Parts, PartLabels, StartFromTip);
            SettingsGrid.Section("Cosmo Memory");
            Overrides.Arrow1InFirst = CosmoArrow(Overrides.Arrow1InFirst, "1");
            SettingsGrid.Section("Exaflares 1");
            Overrides.Exaflares1First = TopP6UnlimitedWaveCannonRows.FirstExaflare(Overrides.Exaflares1First, "1");
            Overrides.Exaflares1Clockwise = TopP6UnlimitedWaveCannonRows.Rotation(Overrides.Exaflares1Clockwise, "1");
            SettingsGrid.Section("Cosmo Arrow 2");
            Overrides.Arrow2InFirst = CosmoArrow(Overrides.Arrow2InFirst, "2");
            SettingsGrid.Section("Exaflares 2");
            Overrides.Exaflares2First = TopP6UnlimitedWaveCannonRows.FirstExaflare(Overrides.Exaflares2First, "2");
            Overrides.Exaflares2Clockwise = TopP6UnlimitedWaveCannonRows.Rotation(Overrides.Exaflares2Clockwise, "2");
            if (solo)
            {
                SettingsGrid.Section("Cosmo Meteor");
                DrawFlare();
            }
            DrawLimitBreaks();
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.Reset()) Overrides.Flare.Clear();
        if (SettingsGrid.Begin("##p6gauntletplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##p6gauntletseat", editingSeat);
            DrawFlare();
            SettingsGrid.ForcedRecapRow("Flares set:", Overrides.Flare);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void ResetAll(bool solo)
    {
        Overrides.Arrow1InFirst = null;
        Overrides.Exaflares1First = null;
        Overrides.Exaflares1Clockwise = null;
        Overrides.Arrow2InFirst = null;
        Overrides.Exaflares2First = null;
        Overrides.Exaflares2Clockwise = null;
        if (solo) Overrides.Flare.Mine = null;
        Overrides.TankLimitBreaks = null;
        Overrides.MeleeLimitBreaks = null;
        Overrides.HealerLimitBreaks = null;
    }

    private static bool? CosmoArrow(bool? current, string id)
    {
        SettingsGrid.Row("Cosmo Arrow:");
        if (SettingsGrid.Option($"Auto##p6gauntletarrow{id}", current == null)) current = null;
        if (SettingsGrid.Option($"In##p6gauntletarrow{id}", current == true)) current = true;
        if (SettingsGrid.Option($"Out##p6gauntletarrow{id}", current == false)) current = false;
        return current;
    }

    private void DrawFlare()
    {
        var f = Overrides.Flare.Effective(editingSeat);
        SettingsGrid.PlayerRow("flare:");
        if (SettingsGrid.Option("Auto##p6gauntletflare", f == null)) Overrides.Flare.Set(editingSeat, null);
        if (SettingsGrid.Option("Yes##p6gauntletflare", f == true)) Overrides.Flare.Set(editingSeat, true);
        if (SettingsGrid.Option("No##p6gauntletflare", f == false)) Overrides.Flare.Set(editingSeat, false);
    }

    // Only the row of the local player's own role: a job presses limit breaks only for a seat of its role. All three
    // while no player is known.
    private void DrawLimitBreaks()
    {
        var job = Natives.BattleCharas.LocalPlayer is { Exists: true } player ? (uint)player.ClassJob : 0u;
        var kind = job != 0 ? TopP6LimitBreaks.KindOf(job) : (TopP6LimitBreakKind?)null;
        if (kind is TopP6LimitBreakKind.PhysicalRanged or TopP6LimitBreakKind.Caster) return;
        SettingsGrid.Section("Limit breaks", "Your own limit breaks 3 when you sit in that role's seat; the other seat of the pair presses the rest. Auto follows LPDU's sheet: tanks and melee by job priority, H1 and H2 by seat, and shows what it gives you on your job in your seat. P6 always counts limit breaks; Require tank mitigation decides only whether a tank's own mitigation counts at Cosmo Dive and Wild Charge.");
        var plan = YourPlan(PerRole.SeatsActive ? null : SettingsGrid.YourSeat(), job);
        if (kind is null or TopP6LimitBreakKind.Tank)
            Overrides.TankLimitBreaks = Combo("Tank:", "##p6gauntlettank", Overrides.TankLimitBreaks, WithAuto(TankLabels, AutoLabel(plan, TopP6LimitBreakKind.Tank)));
        if (kind is null or TopP6LimitBreakKind.Melee)
            Overrides.MeleeLimitBreaks = Combo("Melee:", "##p6gauntletmelee", Overrides.MeleeLimitBreaks, WithAuto(MeleeLabels, AutoLabel(plan, TopP6LimitBreakKind.Melee)));
        if (kind is null or TopP6LimitBreakKind.Healer)
            DrawHealer(AutoLabel(plan, TopP6LimitBreakKind.Healer));
    }

    // What Auto would give the local player on `job` in `seat` beside the bots; null while their seat isn't known, or
    // while hosting, where the other seats may be players on any job.
    internal static TopP6GauntletLimitBreakPlan? YourPlan(PartyRole? seat, uint job)
        => seat is { } yours && job != 0 ? TopP6GauntletLimitBreakPlan.Solo(yours, job) : null;

    // "Auto", and what it gives the player in that row's seats, e.g. "Auto (you: Magic Number 2)".
    internal static string AutoLabel(TopP6GauntletLimitBreakPlan? plan, TopP6LimitBreakKind row)
    {
        var share = row switch
        {
            TopP6LimitBreakKind.Tank when plan?.HumansTankShare is { } tank => TankLabels[(int)tank + 1],
            TopP6LimitBreakKind.Melee when plan?.HumansMeleeShare is { } melee => MeleeLabels[(int)melee + 1],
            TopP6LimitBreakKind.Healer when plan?.HumansHealerShare is { } healer => HealerLabels[(int)healer],
            _ => null,
        };
        return share is null ? "Auto" : $"Auto (you: {share})";
    }

    private static readonly string[] HealerLabels = ["Magic Number 1", "Magic Number 2"];

    private static string[] WithAuto(string[] labels, string auto) => [auto, .. labels[1..]];

    private void DrawHealer(string auto)
    {
        var v = Overrides.HealerLimitBreaks;
        SettingsGrid.Row("Healer:");
        if (SettingsGrid.Option($"{auto}##p6gauntlethealer", v == null)) Overrides.HealerLimitBreaks = null;
        if (SettingsGrid.Option("Magic Number 1##p6gauntlethealer", v == TopP6HealerLimitBreaks.MagicNumber1)) Overrides.HealerLimitBreaks = TopP6HealerLimitBreaks.MagicNumber1;
        if (SettingsGrid.Option("Magic Number 2##p6gauntlethealer", v == TopP6HealerLimitBreaks.MagicNumber2)) Overrides.HealerLimitBreaks = TopP6HealerLimitBreaks.MagicNumber2;
    }

    private static T? Combo<T>(string label, string id, T? current, string[] labels) where T : struct, Enum
    {
        SettingsGrid.Row(label);
        var index = current is { } value ? Convert.ToInt32(value) + 1 : 0;
        if (SettingsGrid.Pick(id, ref index, labels))
            current = index == 0 ? null : (T)Enum.ToObject(typeof(T), index - 1);
        return current;
    }
}
