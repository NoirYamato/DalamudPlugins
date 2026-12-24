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
        TakeUp(state.StartsWith);
        if (selectedAi is { } strat) ((IScenarioAi<TfvState>)AiStrats[strat]).Run(state, world);

        fight.Blaze.Play(0, bar: 10.0f, crystals: 19.73f, secondCast: 20.98f, secondCrystals: 27.73f, bars: 46.03f);
        fight.Bounds.Play(0, bar: 30.02f);
        fight.Rings.Play(0, icons: 36.95f);
        fight.Towers.Play(goOff: 46.18f);
        fight.Combos.Play(0, bar: 56.98f);
        fight.Chains.Play(0, icons: 69.98f);
        fight.Spinelash.Play(0, mark: 82.80f);
        fight.Shackles.Play(bar: 106.31f);
        fight.Gaol.Play(bar: 114.33f);
        fight.Lashings.Play(0, bar: 123.38f);
        fight.Eruptions.Play(first: 124.44f, on: member => member != fight.Gaol.Taken);
        fight.Unholy(bar: 139.41f, ActionId.UnholyDarkness, TfvActions.UnholyDarkness);
        fight.Lashings.Play(1, bar: 148.49f);
        fight.Eruptions.Play(first: 172.60f, on: member => member != fight.Gaol.Taken);
    }

    // Everyone's Vengeance as the part begins, and what the fight so far has left on the floor.
    private void TakeUp(TfvPart part)
    {
        foreach (var (role, member) in fight.Living) fight.Vengeance.Give(member, HeldAt(part, role));
        fight.Spinelash.BrokenAlready(part switch
        {
            >= TfvPart.BoundsWithChains => [0, 2],
            >= TfvPart.HellishEarth => [0],
            _ => [],
        });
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
