using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3LimitCut;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadP2Constants;
using static AnoMech.Scenarios.Umad.UmadP3Constants;

namespace AnoMech.Scenarios.Umad.P3ExdeathChaos;

// Dancing Mad P3, Exdeath and Chaos with Kefka looking on, from their appearing to the end of Stomp-a-Mole: the Decisive
// Battle, Bowels of Agony with its crystals and elements, then Limit Cut, the second Decisive Battle with the tanks'
// trade, and Black Hole. Limit Cut and Black Hole play in their own scenarios on this one's bosses, and the phase runs on
// the fight's clock.
public sealed class UmadP3ExdeathChaosScenario : IScenario, IStartsFromAPart
{
    // Neither boss swings through its own casts.
    internal static readonly float[] ExdeathSwingsAt =
    [
        6.27f, 9.33f, 12.37f, 15.41f, 18.45f, 21.49f, 24.53f, 28.43f, 31.46f, 34.49f, 56.04f, 59.07f, 62.11f, 65.14f, 68.17f,
        71.20f, 74.23f, 77.26f, 88.34f, 91.45f, 95.47f, 99.54f, 102.58f, 110.63f, 113.67f, 119.72f, 137.77f, 140.81f, 143.85f,
        146.89f, 152.95f, 155.97f, 159.01f, 162.04f, 170.11f, 173.13f, 176.17f, 179.20f, 182.23f, 185.26f, 203.35f, 211.41f,
        214.64f, 217.66f, 246.98f, 250.00f, 253.36f, 267.46f, 273.52f, 276.48f, 279.50f, 290.65f,
    ];
    internal static readonly float[] ChaosSwingsAt =
    [
        6.28f, 10.31f, 13.35f, 16.37f, 24.42f, 27.48f, 30.51f, 33.55f, 36.58f, 39.61f, 42.64f, 45.67f, 48.70f, 51.74f, 54.77f,
        57.80f, 65.86f, 68.89f, 71.92f, 74.95f, 77.98f, 89.07f, 92.11f, 95.15f, 98.19f, 101.21f, 104.25f, 108.19f, 111.22f,
        114.24f, 120.29f, 123.31f, 126.33f, 137.84f, 140.88f, 143.90f, 146.93f, 149.96f, 152.99f, 156.02f, 159.06f, 162.10f,
        165.14f, 168.17f, 171.21f, 179.37f, 182.41f, 185.48f, 206.88f, 209.92f, 212.97f, 216.00f, 219.04f, 250.30f, 268.24f,
        271.28f, 278.95f, 281.48f, 289.54f,
    ];

    private static readonly (float At, uint Line)[] LinesAt =
    [
        // The first of these is said 0.16 s before the clock's 0.
        (0.1f, P3Line.NothingICantDo), (3.94f, P3Line.OtherToys), (63.84f, P3Line.MarvelousSensation), (123.48f, P3Line.BigAmbitions),
        (131.58f, P3Line.BigBody), (147.04f, P3Line.TakeThis), (202.90f, P3Line.Kaboom), (271.13f, P3Line.DanceForMe),
    ];

    public static readonly float[] DecisiveBattlesAt = [0.15f, 114.5f];
    private const float DecisiveBattleTakes = 3.02f;
    private const float FirstBattleOver = 34.62f;
    private const float KefkaRestsAt = 4.37f;
    private const float KefkaRisesAt = 56.6f;

    public const float BowelsAt = 17.6f;
    // UNVERIFIED: when the crystals stand.
    private const float CrystalsStandAt = 22.6f;
    public const float ElementsAt = 22.55f;
    private const float WindsAt = 23.7f;
    private const float ElementHitsAfter = 0.12f;
    public const float CrystalsAnswerAfter = 1.03f;
    private const float CycloneAfter = 2f;

    public const float ThunderCircleAt = 34.79f;
    public const float ThunderCircleHits = 41.77f;
    private const float ThunderCircleTether = 7f;
    public static readonly float[] ThunderBarsAt = [45.92f, 121.72f];
    private const float ThunderHitsAfter = 5.07f;
    public const float ThunderHitsApart = 3.03f;

    public const float ImplosionAt = 58.85f;
    public static readonly float[] ShockwavesAt = [64.55f, 66.55f];
    private const float TranceAt = 58.67f;
    private const float TrancedAt = 62.73f;
    private const float MaxAt = 123.64f;

    // Black Hole plays from the second Earthquake on its own clock.
    public const float BlackHoleClock = 125.7f;

    private const float LastFloorEffectAt = 282.38f;
    public const float FreezeAt = 286.70f;
    private const float FreezeTether = 4f;
    private const float FreezeBarAt = 282.74f;
    public const float BigBangAt = 288.04f;
    private const float ExdeathGoneAt = 291f;
    private const float ChaosGoneAt = 291.8f;
    private const float EndsAt = 292.5f;

    // UNVERIFIED: where the helper stands that Exdeath's two big casts tie him to.
    private static readonly Placement CastingHelperSpot = new(Vector3.Zero, 0f);
    private static readonly Placement JesterSpot = new(new Vector3(0f, 0f, -10f), 0f);

    public string Name => "Exdeath and Chaos";
    public IPhase Phase => UmadZone.P3;

    public float BgmSecondsAtStart
        => UmadP3ExdeathChaosParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, UmadP3ExdeathChaosParts.All));

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;

    private readonly UmadP3ExdeathChaosSettingsWindow settingsWindow = new();
    private readonly IReadOnlyList<IScenarioAi> strats = [new UmadP3ExdeathChaosLpduAi(), new UmadP3ExdeathChaosBuddiesAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private UmadP3ExdeathChaosState state = null!;
    private PhaseClock clock = null!;
    private IScenarioAi<UmadP3ExdeathChaosState>? strat;
    private SimEnemy? kefka;
    private FightSoFar? soFar;
    // Due while he still waits for the stand-ins to land.
    private uint? unsaid;
    private UmadBoss exdeath = null!;
    private UmadBoss chaos = null!;
    private SimEventObject? fireCrystal;
    private SimEventObject? waterCrystal;
    private SimEventObject? windCrystal;
    private SimEnemy? castingHelper;
    private readonly int[] ranOut = new int[2];
    private readonly List<Vector3> knockedDownAt = [];
    private readonly UmadP3LimitCutScenario limitCut = new();
    private readonly UmadP3BlackHoleScenario blackHole = new();
    private bool limitCutPlays;
    private bool blackHolePlays;

    internal UmadP3ExdeathChaosState? State => state;

    public void RunInstanceEvents(SimWorld instanceWorld) => instanceWorld.Party.LimitBreak.Set(3f);

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UmadP3ExdeathChaosState(world, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt);
        limitCutPlays = blackHolePlays = false;
        (kefka, soFar, unsaid) = (null, null, null);
        knockedDownAt.Clear();
        Array.Clear(ranOut);
        fireCrystal = waterCrystal = windCrystal = null;

        SetTheStage();
        world.BotAttacks.Spares = TheirDecisiveBattleIsWithTheOther;
        strat = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<UmadP3ExdeathChaosState>)AiStrats[idx] : null;
        strat?.Run(state, world);

        foreach (var at in ExdeathSwingsAt) clock.Add(at, () => exdeath.Swing(UmadActions.ExdeathAutoAttack));
        foreach (var at in ChaosSwingsAt) clock.Add(at, () => chaos.Swing(UmadActions.ChaosAutoAttack));
        foreach (var (at, line) in LinesAt) clock.Add(at, () => Say(line));
        foreach (var at in DecisiveBattlesAt) DecisiveBattle(at);
        clock.Add(FirstBattleOver, FirewallFalls);
        Kefka();
        Bowels();
        ThunderCircle();
        for (var i = 0; i < ThunderBarsAt.Length; i++) Thunder(ThunderBarsAt[i]);
        Implosion();
        clock.Add(UmadP3ExdeathChaosParts.FightClock(UmadP3ExdeathChaosPart.LimitCut), PlayLimitCut);
        if (state.StartsWith == UmadP3ExdeathChaosPart.StompAMole) clock.Add(state.StartsAt, () => PlayBlackHole(state.StartsAt - BlackHoleClock));
        else clock.Add(BlackHoleClock, () => PlayBlackHole(0f));
        LastCasts();
    }

    public void Tick(float delta, float elapsed)
    {
        if (blackHolePlays) blackHole.Tick(delta, elapsed);
        strat?.Tick(state, world, delta);
        exdeath.Tick();
        chaos.Tick();
        soFar?.Tick();
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (limitCutPlays) limitCut.OnActionResolved(resolved);
        if (blackHolePlays) blackHole.OnActionResolved(resolved);
        switch (resolved.Action.ActionId)
        {
            case P3ActionId.Inferno or P3ActionId.Tsunami:
                QueueCyclones(resolved);
                break;
            case ActionId.KnockDown:
                knockedDownAt.Add(resolved.Origin.Position);
                break;
            case ActionId.BlizzardIII_Raidwide:
                foreach (var frozen in resolved.Hits.Where(member => member.HasStatus(StatusId.DeepFreeze)).OfType<ISimPartyMember>())
                    world.Fail($"{SettingsGrid.RoleLabel(frozen.Role)} stood still for Blizzard III and froze");
                break;
        }
    }

    public void OnStatusLost(StatusLost lost)
    {
        if (limitCutPlays) limitCut.OnStatusLost(lost);
        if (blackHolePlays) blackHole.OnStatusLost(lost);
        if (lost is not { StatusId: P3StatusId.Entropy or P3StatusId.DynamicFluid, Reason: StatusLossReason.Expired }) return;
        ElementRunsOut(lost.Holder, lost.StatusId == P3StatusId.Entropy ? UmadP3Element.Fire : UmadP3Element.Water);
    }

    private void SetTheStage()
    {
        var part = state.StartsWith;
        var tranced = part switch
        {
            UmadP3ExdeathChaosPart.LimitCut => new SpawnStatus(StatusId.KefkaTrance, 0x1FF),
            UmadP3ExdeathChaosPart.BlackHole or UmadP3ExdeathChaosPart.StompAMole => new SpawnStatus(StatusId.KefkaTrance, 0x22B),
            _ => (SpawnStatus?)null,
        };
        var statuses = new List<SpawnStatus>();
        if (tranced is { } trance) statuses.Add(trance);
        if (part == UmadP3ExdeathChaosPart.StompAMole) statuses.Add(new SpawnStatus(StatusId.Max, 506));
        if (part == UmadP3ExdeathChaosPart.Pull) ShowTheFightSoFar(() =>
        {
            SpawnKefka();
            if (unsaid is { } line) Warps.OnceThere(world, kefka, () => Say(line));
        });
        else SpawnKefka();
        void SpawnKefka() => state.Kefka = kefka = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP3, NameId: BNpcNameId.Kefka, Level: 100, Targetable: false,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.KefkaP3,
            Placement: part == UmadP3ExdeathChaosPart.StompAMole
                ? state.BlackHole.KefkaPosition[4].Apply(new Placement(Vector3.Zero, 0f)) : JesterSpot,
            Statuses: statuses, ModelState: (byte)(part == UmadP3ExdeathChaosPart.StompAMole ? 7 : 0),
            // UNVERIFIED: the pose Trance leaves him in.
            AnimationState: (byte)(part == UmadP3ExdeathChaosPart.LimitCut ? 1 : 0)));
        castingHelper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.GravenImage, NameId: BNpcNameId.GravenImage, Level: 100, Targetable: false,
            EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper, Placement: CastingHelperSpot));

        // A later part takes the bosses where LPDU's tanks have brought them.
        var north = state.WindNorth;
        var (chaosAt, exdeathAt) = part switch
        {
            UmadP3ExdeathChaosPart.Pull => (new Vector3(-8f, 0f, 0f), new Vector3(8f, 0f, 0f)),
            UmadP3ExdeathChaosPart.Crystals => (new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f)),
            UmadP3ExdeathChaosPart.LimitCut => (north.Apply(new Vector3(-0.8f, 0f, -10.6f)), north.Apply(new Vector3(0.8f, 0f, -10.6f))),
            UmadP3ExdeathChaosPart.BlackHole => (new Vector3(-4f, 0f, 0f), new Vector3(4f, 0f, 0f)),
            _ => (Vector3.Zero, new Vector3(2f, 0f, 0f)),
        };
        var traded = state.StartsAt > DecisiveBattlesAt[1];
        var walls = part is UmadP3ExdeathChaosPart.Crystals or UmadP3ExdeathChaosPart.StompAMole;
        chaos = new UmadBoss(world, SpawnBoss(BNpcBaseId.ChaosP3, BNpcNameId.Chaos, BNpcLayoutId.ChaosP3, chaosAt,
            walls ? StatusId.EpicVillain : null), traded ? state.ExdeathTank : state.ChaosTank);
        exdeath = new UmadBoss(world, SpawnBoss(BNpcBaseId.Exdeath, BNpcNameId.Exdeath, BNpcLayoutId.Exdeath, exdeathAt,
            walls ? StatusId.FatedVillain : null), traded ? state.ChaosTank : state.ExdeathTank);
        state.Chaos = chaos.Enemy;
        state.Exdeath = exdeath.Enemy;
        clock.Add(MathF.Max(state.StartsAt + 0.3f, DecisiveBattlesAt[0] + DecisiveBattleTakes), () =>
            chaos.Stance = exdeath.Stance = UmadBossStance.Follows);

        if (walls) Heroes(member => member is ISimPartyMember seat && Sides(traded).Contains(seat.Role));
        if (part == UmadP3ExdeathChaosPart.LimitCut)
        {
            windCrystal = SpawnCrystal(EObjId.WindCrystal, UmadP3LimitCutScenario.WindCrystalLayoutId(state.LimitCut.BossSpot),
                EObjId.WindCrystalArg2, state.WindCrystal);
            GiveWinds(WindsAt + P3Duration.Wind - state.StartsAt);
        }
    }

    // The jester of the pull opens this phase too, with two bars before the bosses appear.
    private void ShowTheFightSoFar(Action spawnKefka)
    {
        var jester = new PhaseBefore(BNpcBaseId.KefkaP3) { Leaving = Leaving.Stays };
        soFar = new FightSoFar(world, jester, new PhaseBefore(BNpcBaseId.GodKefka),
            jester with { Acts = [.. Acts.Bar(P2ActionId.AeroIIIAssault), .. Acts.Bar(P3ActionId.DefinitionOfInsanity)], Beneath = () => kefka }) { Second = spawnKefka };
        world.Events.Add(0f, () => soFar.Show([exdeath.Enemy, chaos.Enemy]));
    }

    private SimEnemy? SpawnBoss(uint baseId, uint nameId, uint layoutId, Vector3 at, ushort? wall)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId, NameId: nameId, Level: 100, Targetable: true, EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible, LayoutId: layoutId, Placement: new Placement(at, 0f),
            Statuses: wall is { } status ? [new SpawnStatus(status)] : null));

    // The usual sides, for a run that starts with the firewall up: Chaos's tank with the first healer and the melees.
    private PartyRole[] Sides(bool traded) => [traded ? state.ExdeathTank : state.ChaosTank, RegenHealer, MeleeDpsA, MeleeDpsB];

    private void Say(uint line)
    {
        if (kefka is { } it) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, BNpcNameId.Kefka, it.EntityId);
        else unsaid = line;
    }

    // The four closest to Chaos can fight only him until it ends, and the others only Exdeath.
    private void DecisiveBattle(float at)
    {
        clock.Add(at, () =>
        {
            chaos.Enemy?.Cast(ActionId.DecisiveBattle_Chaos, animationLock: 3.1f);
            exdeath.Enemy?.Cast(ActionId.DecisiveBattle_Exdeath, animationLock: 3.1f);
        });
        clock.Add(at + DecisiveBattleTakes, () =>
        {
            if (chaos.Enemy is not { } it) return;
            var near = world.Party.Find.ClosestN(it.Position, 4);
            Heroes(near.Contains);
            it.AddStatus(StatusId.EpicVillain);
            exdeath.Enemy?.AddStatus(StatusId.FatedVillain);
        });
    }

    private void Heroes(Func<SimCharacter, bool> epic)
    {
        foreach (var member in Living()) member.AddStatus(epic(member) ? StatusId.EpicHero : StatusId.FatedHero);
    }

    private static bool TheirDecisiveBattleIsWithTheOther(SimCharacter member, SimEnemy boss)
        => boss.HasStatus(StatusId.EpicVillain) && member.HasStatus(StatusId.FatedHero)
           || boss.HasStatus(StatusId.FatedVillain) && member.HasStatus(StatusId.EpicHero);

    private void FirewallFalls()
    {
        foreach (var member in world.Party.ActiveMembers())
        {
            member.RemoveStatus(StatusId.EpicHero);
            member.RemoveStatus(StatusId.FatedHero);
        }
        chaos.Enemy?.RemoveStatus(StatusId.EpicVillain);
        exdeath.Enemy?.RemoveStatus(StatusId.FatedVillain);
    }

    private void Kefka()
    {
        // A run that starts while he rests has him sit down first.
        var restsAt = state.StartsWith == UmadP3ExdeathChaosPart.Crystals ? state.StartsAt + 0.3f : KefkaRestsAt;
        clock.Add(restsAt, () => kefka?.Cast(UmadActions.KefkaRest));
        clock.Add(KefkaRisesAt, () => kefka?.Cast(UmadActions.KefkaUnrest));
        clock.Add(TranceAt, () => kefka?.Cast(P3ActionId.Trance, animationLock: 3.1f));
        clock.Add(TrancedAt, () =>
        {
            kefka?.AddStatus(StatusId.KefkaTrance, statusParam: 0x1FF);
            kefka?.SetAnimationState(0, 1);
        });
        clock.Add(MaxAt, () => kefka?.Cast(P3ActionId.Max, animationLock: 3.1f));
        if (state.StartsWith == UmadP3ExdeathChaosPart.BlackHole)
            clock.Add(state.StartsAt + 0.5f, () => kefka?.ActorControl.Transform(BNpcStateId.KefkaLimitCut));
    }

    private void Bowels()
    {
        clock.Add(BowelsAt, () => chaos.Enemy?.Cast(UmadP3Actions.BowelsOfAgony));
        clock.Add(CrystalsStandAt, () =>
        {
            var fire = CornerOf(state.FireCrystal);
            var water = CornerOf(state.WaterCrystal);
            fireCrystal = SpawnCrystal(P3EObjId.FireCrystal, P3EObjId.FireCrystalLayoutIdBase + fire, P3EObjId.FireCrystalArg2, state.FireCrystal);
            waterCrystal = SpawnCrystal(P3EObjId.WaterCrystal, P3EObjId.WaterCrystalLayoutIdBase + water, P3EObjId.WaterCrystalArg2, state.WaterCrystal);
            windCrystal = SpawnCrystal(EObjId.WindCrystal, UmadP3LimitCutScenario.WindCrystalLayoutId(state.LimitCut.BossSpot),
                EObjId.WindCrystalArg2, state.WindCrystal);
        });
        clock.Add(ElementsAt, () =>
        {
            Give(state.FireHolders, P3StatusId.Entropy, state.LastsFor(UmadP3Element.Fire));
            Give(state.WaterHolders, P3StatusId.DynamicFluid, state.LastsFor(UmadP3Element.Water));
        });
        clock.Add(WindsAt, () => GiveWinds(P3Duration.Wind));
    }

    // NE, SE, SW, NW, as the crystals' layout ids go.
    private static uint CornerOf(Vector2 crystal) => (crystal.X > 0f, crystal.Y > 0f) switch
    {
        (true, false) => 0,
        (true, true) => 1,
        (false, true) => 2,
        _ => 3,
    };

    private SimEventObject? SpawnCrystal(uint eObjId, uint layoutId, uint arg2, Vector2 at)
        => world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = eObjId, LayoutId = layoutId, TargetableStatus = 5, Arg2 = arg2,
            Placement = new Placement(Lift(at), 0f).Face(Vector3.Zero),
        });

    private void Give(IEnumerable<PartyRole> seats, ushort status, float lasts)
    {
        foreach (var seat in seats)
            if (world.Party.Get(seat) is { } member && member.IsAlive()) member.AddStatus(status, lasts);
    }

    private void GiveWinds(float lasts)
    {
        foreach (var (seat, wind) in state.LimitCut.Winds)
            Give([seat], wind == Wind.Headwind ? StatusId.Headwind : StatusId.Tailwind, lasts);
    }

    // It goes off on its holder, and then the crystal of its element at whoever stands nearest it, once for each.
    private void ElementRunsOut(SimCharacter holder, UmadP3Element element)
    {
        var fire = element == UmadP3Element.Fire;
        var nth = ranOut[(int)element]++;
        world.Events.Add(ElementHitsAfter, () => chaos.Enemy?.CastFromHelper(fire ? UmadP3Actions.StrayFlames : UmadP3Actions.StraySpray, holder));
        world.Events.Add(ElementHitsAfter + CrystalsAnswerAfter, () =>
        {
            var crystal = Lift(fire ? state.FireCrystal : state.WaterCrystal);
            if (world.Party.Find.ClosestN(crystal, 2).ElementAtOrDefault(nth) is { } near)
                chaos.Enemy?.CastFromHelper(fire ? UmadP3Actions.Inferno : UmadP3Actions.Tsunami, near, at: new Placement(crystal, 0f));
            (fire ? fireCrystal : waterCrystal)?.FadeOut();
        });
    }

    // UNVERIFIED: a wind the crystals' answers spend feeds the wind crystal, as Vacuum Wave's do.
    private void QueueCyclones(ActionResolved resolved)
    {
        var fed = resolved.Hits.Count(member => Vector3.Distance(member.Position, resolved.Origin.Position) > 0.05f
            && (member.HasStatus(StatusId.Headwind) || member.HasStatus(StatusId.Tailwind)));
        if (fed == 0) return;
        world.Events.Add(CycloneAfter, () =>
        {
            foreach (var near in world.Party.Find.ClosestN(Lift(state.WindCrystal), fed))
                chaos.Enemy?.CastFromHelper(UmadActions.Cyclone, near, at: new Placement(Lift(state.WindCrystal), 0f));
        });
    }

    private void ThunderCircle()
    {
        clock.Add(ThunderCircleAt - 0.1f, () => exdeath.Stance = UmadBossStance.Stands);
        clock.Add(ThunderCircleAt, () =>
        {
            exdeath.Enemy?.Cast(UmadP3Actions.ThunderIIICircle);
            TieToHelper(ThunderCircleTether);
        });
    }

    private void TieToHelper(float seconds) => world.Tether(exdeath.Enemy, castingHelper, P3TetherId.ExdeathCasts, seconds);

    // Two busters, each on whoever stands closest to him, who holds still for both.
    private void Thunder(float barAt)
    {
        clock.Add(barAt - 0.1f, () => exdeath.Stance = UmadBossStance.Stands);
        clock.Add(barAt, () => exdeath.Enemy?.Cast(ActionId.ThunderIII_Cast, animationLock: 3.1f));
        foreach (var hitsAt in new[] { barAt + ThunderHitsAfter, barAt + ThunderHitsAfter + ThunderHitsApart })
            clock.Add(hitsAt, () =>
            {
                if (exdeath.Enemy is { } it) it.CastFromHelper(UmadActions.ThunderIII, world.Party.Find.Closest(it.Position));
            });
        // Chaos keeps to his place while his tank steps onto Exdeath.
        clock.Add(barAt, () => chaos.Stance = UmadBossStance.Stands);
        clock.Add(barAt + ThunderHitsAfter + ThunderHitsApart + 0.1f, () => exdeath.Stance = UmadBossStance.Follows);
        clock.Add(barAt + ThunderHitsAfter + ThunderHitsApart + 1.5f, () => chaos.Stance = UmadBossStance.Follows);
    }

    // Two pairs of cones, a quarter turn apart, both off where Chaos stood as he began the cast.
    private void Implosion()
    {
        var from = new Placement();
        clock.Add(ImplosionAt, () =>
        {
            if (chaos.Enemy is not { } it) return;
            from = it.Placement();
            it.Cast(state.Implosion, animationLock: 6.1f);
        });
        for (var wave = 0; wave < ShockwavesAt.Length; wave++)
        {
            var axis = (state.Implosion == ActionId.LongitudinalImplosion ? 0f : MathF.PI / 2f) + wave * MathF.PI / 2f;
            foreach (var turned in new[] { axis, axis + MathF.PI })
                clock.Add(ShockwavesAt[wave], () => chaos.Enemy?.CastFromHelper(UmadActions.ImplosionShockwave, at: from.AddToRotation(turned)));
        }
    }

    private void PlayLimitCut()
    {
        limitCutPlays = true;
        limitCut.Play(world, state.LimitCut, null, new UmadP3LimitCutScenario.Standing(kefka, chaos, exdeath, windCrystal));
    }

    private void PlayBlackHole(float from)
    {
        limitCutPlays = false;
        blackHolePlays = true;
        blackHole.Play(world, state.BlackHole, null, new UmadP3BlackHoleScenario.Standing(kefka, chaos, exdeath), from);
    }

    private void LastCasts()
    {
        clock.Add(LastFloorEffectAt, () => world.Map.AddEffect(packetFlags: 0x00020001U, index: 0x22));
        clock.Add(FreezeBarAt, () => TieToHelper(FreezeTether));
        clock.Add(BigBangAt, () =>
        {
            foreach (var at in knockedDownAt) chaos.Enemy?.CastFromHelper(UmadP3Actions.BigBang, at: new Placement(at, 0f));
        });
        // UNVERIFIED: how the two of them leave.
        clock.Add(ExdeathGoneAt, () => exdeath.Enemy?.SetTargetable(false));
        clock.Add(ChaosGoneAt, () => chaos.Enemy?.SetTargetable(false));
        clock.Add(EndsAt, () => { });
    }

    private IEnumerable<SimCharacter> Living() => world.Party.ActiveMembers().Where(member => member.IsAlive());

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);
}
