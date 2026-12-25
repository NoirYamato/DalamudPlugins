using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;

namespace AnoMech.Scenarios.Aai.Ketuduke;

// The whole of Ketuduke on the fight's clock, from the pull to the Tidal Roar before the one that ends it.
public sealed partial class AaiKetudukeScenario : IScenario, IStartsFromAPart
{
    public string Name => "Ketuduke";
    public IPhase Phase => AaiZone.Ketuduke;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AaiKetudukeParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AaiKetudukeSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AaiKetudukePartyFinderEuAi(), new AaiKetudukePartyFinderNaAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];
    private static readonly PartyRole[] BothDps = AaiKetudukeState.Dps;

    private const float SetsOffAt = 1.1f, RunsAt = 8f;
    private const float BarsHoldHim = 1.1f;

    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -10f), Geometry.South);
    private static readonly Placement InTheMiddle = new(Vector3.Zero, Geometry.North);

    // One fight's own chain from end to end: what holds one swing up moves every swing after it.
    private static readonly float[] Swings =
    [
        3.77f, 6.79f, 9.81f, 17.83f, 20.85f, 23.78f, 29.04f, 36.19f, 43.24f, 46.26f, 52.31f, 55.33f, 66.53f, 69.57f, 80.14f, 87.37f,
        92.65f, 99.96f, 102.98f, 105.99f, 109.03f, 116.05f, 121.34f, 124.38f, 135.67f, 138.70f, 145.75f, 151.80f, 157.06f, 160.09f, 167.24f, 170.28f, 173.30f,
        189.04f, 192.07f, 195.10f, 202.15f, 205.17f, 212.40f, 217.65f, 224.77f, 230.82f, 233.84f, 236.86f, 239.89f, 242.92f, 248.19f, 255.37f, 262.41f, 265.43f,
        271.45f, 274.46f, 277.46f, 280.46f, 283.46f, 286.47f, 289.47f, 296.50f, 301.77f, 304.80f, 316.64f, 319.64f,
    ];

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AaiKetudukeState state = null!;
    private Mistakes mistakes = null!;
    private SimEnemy? ketuduke;
    private bool follows;

    internal AaiKetudukeState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AaiKetudukeState(world.Rng.Fork("aai-ketuduke"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AaiKetudukeActions.DamageDownLasts);
        blown.Clear();
        carriedOff.Clear();
        (freeBubble, rider) = (null, null);

        ketuduke = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Ketuduke, NameId: BNpcNameId.Ketuduke, Level: Level, Targetable: true,
            Placement: state.StartsWith == AaiKetudukePart.Pull ? WaitsForThePull : InTheMiddle));
        state.Ketuduke = ketuduke;
        if (selectedAi is { } strat) ((IScenarioAi<AaiKetudukeState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, StandStill);
        clock.Add(SetsOffAt, Follow);
        CarryTheVulnerability();
        foreach (var swing in Swings) clock.Add(swing, Swing);

        TidalRoar(bar: 9.90f, hit: 15.85f);
        ToTheMiddle(21.61f);
        FlukeGale(state.FirstGale, later: 0f);

        Hydro(state.BlowingBubblesFirst, bar: 70.0f, marks: 74.8f, debuffs: 75.4f, goesOff: 96.47f);
        HydroWithoutABar(AaiKetudukeState.TheOther(state.BlowingBubblesFirst), at: 77.15f, marks: 77.95f, debuffs: 78.55f, goesOff: 102.60f);
        BlowingBubbles();

        StrewnBubblesAndTwintides(state.FirstRows, state.FirstTides, later: 0f);

        Hydro(AaiHydro.Spreads, bar: 139.81f, marks: 144.59f, debuffs: 145.17f, goesOff: 177.24f);
        Snakes();
        ToTheMiddle(191.17f);

        Hydro(state.AngrySeasFirst, bar: 195.85f, marks: 200.6f, debuffs: 201.2f, goesOff: 212.27f);
        HydroWithoutABar(AaiKetudukeState.TheOther(state.AngrySeasFirst), at: 202.95f, marks: 203.75f, debuffs: 204.3f, goesOff: 217.38f);
        Bar(206.10f, ActionId.AngrySeas);
        // From beyond the north wall, since its line runs forward from there over the whole room. UNVERIFIED: that its omen
        // does too.
        clock.Add(206.10f, () => ketuduke?.CastFromHelper(AaiKetudukeActions.AngrySeas, at: InTheMiddle with { Rotation = Geometry.South, Position = new(0f, 0f, -23f) }));
        FlukeTyphoon();

        FlukeGale(state.LastGale, later: 220.9f);
        StrewnBubblesAndTwintides(state.LastRows, state.LastTides, later: 181.06f);
        TidalRoar(bar: 320.82f, hit: 326.7f);
    }

    // -- Himself --

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private void Follow()
    {
        follows = true;
        ketuduke?.SetTarget(Tank, follow: true, RunsAt);
        ketuduke?.KeepFacing(Tank);
    }

    // Keeps his target and turns after it, and stays where he is.
    private void StandStill()
    {
        follows = false;
        TurnOnTheTank();
        ketuduke?.Follow(null);
    }

    private void TurnOnTheTank()
    {
        ketuduke?.SetTarget(Tank, follow: false);
        ketuduke?.KeepFacing(Tank);
    }

    private const float GlidesAfter = 0.45f, IsThereAfter = 1.34f;

    // He faces the way he goes and turns back to the tank once he is there.
    private void ToTheMiddle(float at)
    {
        clock.Add(at, () =>
        {
            StandStill();
            ketuduke?.Cast(ActionId.ToTheMiddle, InTheMiddle.Position, animationLock: GlidesAfter);
        });
        clock.Add(at + GlidesAfter, () =>
        {
            if (ketuduke is null || ketuduke.Position.FlatDistance(InTheMiddle.Position) is not (> 0.05f and var far)) return;
            ketuduke.MoveTo(InTheMiddle.Position, far / (IsThereAfter - GlidesAfter));
        });
    }

    private void Bar(float at, uint actionId) => clock.Add(at, () => ketuduke?.Cast(actionId, animationLock: BarsHoldHim));

    private void Swing()
    {
        if (ketuduke is not { Targetable: true, Target: { } target } || !target.IsAlive()) return;
        if (ketuduke.Position.FlatDistance(target.Position) <= ketuduke.HitboxRadius + BossAutoAttacks.ReachPastHitbox) ketuduke.Cast(AaiKetudukeActions.Attack, target);
    }

    private IEnumerable<SimCharacter> TheLiving => world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private void TidalRoar(float bar, float hit)
    {
        Bar(bar, ActionId.TidalRoar);
        clock.Add(hit, () => ketuduke?.CastFromHelper(AaiKetudukeActions.TidalRoar));
    }

    // -- Hydrofall and Hydrobullet --

    // Hydrobullet goes on everyone, Hydrofall on the two DPS but where the bubbles say otherwise.
    private void Hydro(AaiHydro what, float bar, float marks, float debuffs, float goesOff, PartyRole[]? stacks = null)
    {
        Bar(bar, what == AaiHydro.Stacks ? ActionId.Hydrofall : ActionId.Hydrobullet);
        ComesDown(what, marks, debuffs, goesOff, stacks ?? BothDps);
    }

    private void HydroWithoutABar(AaiHydro what, float at, float marks, float debuffs, float goesOff)
    {
        Bar(at, what == AaiHydro.Stacks ? ActionId.HydrofallWithoutABar : ActionId.HydrobulletWithoutABar);
        ComesDown(what, marks, debuffs, goesOff, BothDps);
    }

    // The debuff is off a moment before it goes off.
    private const float IsOffBefore = 0.08f;

    private void ComesDown(AaiHydro what, float marks, float debuffs, float goesOff, PartyRole[] stacks)
    {
        var (seats, mark, debuff, hit) = what == AaiHydro.Stacks
            ? (stacks, ActionId.HydrofallTarget, StatusId.HydrofallTarget, AaiKetudukeActions.Hydrofall)
            : (world.Party.Seats.Roles, ActionId.HydrobulletTarget, StatusId.HydrobulletTarget, AaiKetudukeActions.Hydrobullet);
        IEnumerable<SimCharacter> Holders() => seats.Select(role => world.Party.Living(role)).OfType<SimCharacter>().ToList();
        clock.Add(marks, () =>
        {
            foreach (var holder in Holders()) ketuduke?.CastFromHelper(mark, holder);
        });
        if (!clock.Plays(goesOff)) return;
        clock.Since(debuffs, () =>
        {
            foreach (var holder in Holders()) holder.AddStatus(debuff, goesOff - IsOffBefore - clock.Now);
        });
        clock.Add(goesOff, () =>
        {
            foreach (var holder in Holders()) ketuduke?.CastFromHelper(hit, holder);
        });
    }

    // Until when what the first one of Angry Seas leaves runs past a later start.
    private const float TheSeasVulnerabilityTill = 214.23f;

    private void CarryTheVulnerability()
    {
        if (state.StartsWith != AaiKetudukePart.FlukeTyphoon) return;
        foreach (var member in TheLiving) member.AddStatus(StatusId.MagicVulnerabilityUp, clock.RunTime(TheSeasVulnerabilityTill));
    }

    // -- Bubble Weave and Foamy Fetters --

    // Whoever is in a bubble goes where the winds do, and whoever is bound stays.
    private void GiveNets(IReadOnlyDictionary<PartyRole, AaiNet> nets, float at, float takeHold, float letGo)
    {
        clock.Add(at, () =>
        {
            foreach (var (role, net) in nets) world.Party.Living(role)?.AddStatus(net == AaiNet.Bubble ? StatusId.BubbleWeave : StatusId.FoamyFetters, takeHold - at);
        });
        clock.Add(takeHold, () =>
        {
            foreach (var (role, net) in nets)
            {
                if (world.Party.Living(role) is not { } member) continue;
                if (net == AaiNet.Bubble) PutInABubble(member);
                else member.AddStatus(StatusId.Bind);
                member.AddStatus(SimOnlyStatus.Held);
            }
        });
        clock.Add(letGo, () =>
        {
            foreach (var member in TheLiving) LetGo(member);
        });
    }

    private static void PutInABubble(SimCharacter member)
    {
        member.AddStatus(StatusId.BubbleNet, statusParam: StatusParam.BubbleNet);
        member.AddStatus(StatusId.Afloat, statusParam: StatusParam.PlayerAfloat);
    }

    private static void LetGo(SimCharacter member)
    {
        foreach (var held in new[] { StatusId.BubbleNet, StatusId.Afloat, StatusId.Bind, SimOnlyStatus.Held }) member.RemoveStatus(held);
    }

    private void PutInABubble(SimEnemy? enemy, ushort? afloat = null)
    {
        enemy?.AddStatus(StatusId.InABubble, statusParam: StatusParam.InABubble);
        if (afloat is { } how) enemy?.AddStatus(StatusId.Afloat, statusParam: how);
    }

    public void Tick(float delta, float elapsed)
    {
        // With his target down he turns on the next.
        if (ketuduke is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else TurnOnTheTank();
        }
        BlownBubblesTake();
        TheFreeBubbleTakes();
        mistakes.Tick();
    }

    public void OnActionResolved(ActionResolved resolved) => Towers.ResolveTower(world, resolved, ActionId.Burst, AaiKetudukeActions.BigBurst, minSoakers: 1);

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);
}
