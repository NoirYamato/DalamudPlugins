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

    private const float RunsAt = 8f;
    private const float BarsHoldHim = 1.1f;

    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -10f), Geometry.South);
    private static readonly Placement InTheMiddle = new(Vector3.Zero, Geometry.North);

    private static readonly float[] Swings =
    [
        3.76f, 6.79f, 9.81f, 17.87f, 20.90f, 23.93f, 29.19f, 36.35f, 43.37f, 46.40f, 52.47f, 55.50f, 66.75f, 69.73f, 80.15f, 87.40f,
        92.67f, 95.72f, 103.07f, 106.1f, 109.1f, 115.1f, 124.5f, 135.69f, 138.72f, 145.77f, 151.83f, 157.09f, 160.13f, 167.27f, 170.30f, 173.34f,
        189.03f, 192.06f, 195.09f, 202.13f, 205.16f, 212.41f, 217.65f, 223.8f, 229.9f, 234.4f, 237.5f, 240.5f, 243.5f, 249.2f, 256.3f, 262.4f, 265.4f,
        271.6f, 274.6f, 277.5f, 280.5f, 283.5f, 286.5f, 290.0f, 295.4f, 302.2f, 305.2f, 316.64f, 319.64f,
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

        world.Events.Add(0f, state.StartsWith == AaiKetudukePart.Pull ? Follow : StandStill);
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
        clock.Add(206.10f, () => ketuduke?.CastFromHelper(AaiKetudukeActions.AngrySeas, at: InTheMiddle with { Rotation = Geometry.South }));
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
        ketuduke?.SetTarget(Tank, follow: false);
        ketuduke?.Follow(null);
        ketuduke?.StopMoving();
        ketuduke?.KeepFacing(Tank);
    }

    private void ToTheMiddle(float at) => clock.Add(at, () =>
    {
        StandStill();
        ketuduke?.Cast(ActionId.ToTheMiddle, InTheMiddle.Position);
        ketuduke?.SetPosition(InTheMiddle);
    });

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
            else StandStill();
        }
        BlownBubblesTake();
        TheFreeBubbleTakes();
        mistakes.Tick();
    }

    public void OnActionResolved(ActionResolved resolved) => Towers.ResolveTower(world, resolved, ActionId.Burst, AaiKetudukeActions.BigBurst, minSoakers: 1);

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);
}
