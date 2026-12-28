using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// The Final Verse with forty offerings: Eminent Grief and the Devoured Eater on the fight's clock, from the pull to where the
// enrage would start.
public sealed class TfvScenario : IScenario, IStartsFromAPart
{
    public string Name => "Eminent Grief";
    public IPhase Phase => TfvZone.Whole;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly TfvSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TfvPartyFinderAi()];

    private TfvFight fight = null!;

    internal TfvState? LastState { get; private set; }

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new TfvState(world.Rng.Fork("tfv"), world.Party, settingsWindow.Overrides);
        LastState = state;
        var clock = new PhaseClock(world.Events, state.StartsAt);
        fight = new TfvFight(world, clock, state);
        state.Fight = fight;
        world.BotAttacks.Spares = fight.LeavesAlone;
        TakeUp(state.StartsWith);
        if (selectedAi is { } strat) ((IScenarioAi<TfvState>)AiStrats[strat]).Run(state, world);

        fight.Blaze.Play(0, bar: 10.0f, crystals: 19.73f, secondCast: 20.98f, secondCrystals: 27.73f, bars: 46.03f);
        fight.Bounds.Play(0, bar: 30.02f);
        fight.Rings.Play(0, icons: 36.95f);
        fight.Towers.Play(goOff: 46.09f);
        fight.Combos.Play(0, bar: 56.98f);
        fight.Chains.Play(0, icons: 69.98f);
        fight.Spinelash.Play(0, mark: 82.80f);
        fight.Shackles.Play(bar: 106.31f);
        fight.Gaol.Play(bar: 114.33f);
        fight.Lashings.Play(0, bar: 123.38f);
        fight.Eruptions.Play(first: 124.44f, on: member => member != fight.Gaol.Taken);
        fight.Unholy(bar: 139.41f, ActionId.UnholyDarkness, TfvActions.UnholyDarkness);
        fight.Lashings.Play(1, bar: 148.49f);
        fight.Blaze.Play(1, bar: 167.55f, crystals: 177.28f, secondCast: 178.56f, secondCrystals: 185.30f, bars: 198.67f);
        fight.Eruptions.Play(first: 172.60f, on: member => member != fight.Gaol.Taken);
        fight.Bounds.Play(1, bar: 190.65f);
        fight.Rings.Play(1, icons: 209.50f);
        fight.Crime.Play(bar: 226.54f);
        fight.Combos.Play(1, bar: 237.53f);
        fight.Spinelash.Play(1, mark: 259.41f);
        fight.Bounds.Play(2, bar: 282.87f);
        fight.Chains.Play(1, icons: 285.80f);
        fight.Blaze.Play(2, bar: 291.86f, crystals: 301.57f, secondCast: 302.84f, secondCrystals: 309.57f, bars: 325.91f);
        fight.Rings.Play(2, icons: 305.75f);
        fight.Drain.Play(0, bar: 313.97f);
        fight.Unholy(bar: 334.96f, ActionId.UnholyDarkness, TfvActions.UnholyDarkness);
        fight.Flames.Play(bar: 356.92f);
        fight.Blaze.Play(3, bar: 369.99f, crystals: 379.71f, secondCast: 380.98f, secondCrystals: 387.73f, bars: 433.07f);
        fight.Combos.Play(2, bar: 397.00f);
        fight.Towers.Play(goOff: 412.08f);
        fight.Bounds.Play(3, bar: 410.07f);
        fight.Spinelash.Play(2, mark: 421.83f);
        fight.Rings.Play(3, icons: 427.95f);
        fight.Chains.Play(2, icons: 446.21f);
        fight.Lashings.Play(2, bar: 459.25f);
        fight.Eruptions.Play(first: 474.33f, on: _ => true);
        fight.Drain.Play(1, bar: 478.32f);
        fight.Eruptions.Play(first: 499.45f, on: _ => true);
        fight.Bounds.Play(4, bar: 505.47f);
        fight.Combos.Play(3, bar: 516.43f);
        fight.Unholy(bar: 533.52f, ActionId.LastUnholyDarkness, TfvActions.LastUnholyDarkness);
    }

    // Everyone's Vengeance as the part begins, and what the fight so far has left on the floor.
    private void TakeUp(TfvPart part)
    {
        foreach (var (role, member) in fight.Living) fight.Vengeance.Give(member, HeldAt(part, role));
        fight.Spinelash.BrokenAlready(part switch
        {
            >= TfvPart.BoundsWithChains => [(0, 93.17f), (2, 269.78f)],
            >= TfvPart.HellishEarth => [(0, 93.17f)],
            _ => [],
        });
        if (part >= TfvPart.BoundsWithChains) HandDownTheSin(part);
    }

    // Tank and melee pass it on first, or healer and ranged, then one of each pair, then the first way again.
    private void HandDownTheSin(TfvPart part)
    {
        PartyRole[] bearers = fight.State.FirstSinBearer switch
        {
            PartyRole.MainTank => [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer],
            PartyRole.MeleeDpsA => [PartyRole.MeleeDpsA, PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.PhysRangedDps],
            PartyRole.RegenHealer => [PartyRole.RegenHealer, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MainTank],
            _ => [PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.MeleeDpsA],
        };
        if (part == TfvPart.BoundsWithChains) fight.Crime.HandedDown([(bearers[0], 252.4f), (bearers[1], 281.05f)], bearers[2]);
        else fight.Crime.HandedDown([(bearers[0], 252.4f), (bearers[1], 281.05f), (bearers[2], 309.7f)], null);
    }

    private static TfvColour HeldAt(TfvPart part, PartyRole role) => part switch
    {
        TfvPart.BoundsWithChains => TfvColour.Dark,
        TfvPart.FeveredFlame or TfvPart.SecondTowers => TfvColour.Light,
        _ => OwnColour(role),
    };

    // The melee and the tank hit the Eater, the other two Grief.
    internal static TfvColour OwnColour(PartyRole role) => role is PartyRole.RegenHealer or PartyRole.PhysRangedDps ? TfvColour.Light : TfvColour.Dark;

    public void Tick(float delta, float elapsed) => fight.Tick(delta);

    public void OnActionResolved(ActionResolved resolved) => fight.Hear(resolved);

    public void OnStatusAdded(StatusAdded added) => fight.Hear(added);

    public void OnStatusLost(StatusLost lost) => fight.Hear(lost);

    public void OnTetherEnded(TetherEnded ended) => fight.Hear(ended);
}
