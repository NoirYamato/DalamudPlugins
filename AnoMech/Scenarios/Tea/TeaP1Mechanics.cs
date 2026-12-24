using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP1Actions;

namespace AnoMech.Scenarios.Tea;

public enum TeaP1Boss { LivingLiquid, LiquidHand }

// The three Liquid Rages, named from the quarter that has none: facing out through it, the one on the left is West.
public enum TeaP1Tornado { West, Middle, East }

// The quarter of the arena with no tornado.
public enum TeaP1OpenQuarter { North, Northeast, East, Southeast, South, Southwest, West, Northwest }

// One Drainage tether: the tornado it comes from and the seat it starts on.
public sealed record TeaP1DrainageRoll(TeaP1Tornado From, PartyRole FirstTarget);

// One Embolus: the tornado it leaves and the boss whose spot it heads for.
public sealed record TeaP1EmbolusRoll(TeaP1Tornado From, TeaP1Boss AimsAt);

// Where one set of tornadoes stands, and the frame the fight is read in while it does: relative north is the open
// quarter, with the West, Middle and East tornadoes to the relative west, south and east.
public sealed record TeaP1TornadoLayout(TeaP1OpenQuarter Open)
{
    // Degrees clockwise from true north.
    public float OpenBearing => 45f * (int)Open;

    // What turns a relative spot into an arena one, as IAiPositions.Rotate takes it.
    public float Radians => OpenBearing * MathF.PI / 180f;

    public Vector3 Centre(TeaP1Tornado tornado) => At(tornado switch
    {
        TeaP1Tornado.West => 270f,
        TeaP1Tornado.Middle => 180f,
        _ => 90f,
    }, P1Geometry.TornadoRingRadius);

    // The arena spot `radius` from the centre on relative bearing `degrees` (0 relative north, clockwise).
    public Vector3 At(float degrees, float radius)
    {
        var radians = (OpenBearing + degrees) * MathF.PI / 180f;
        return new Vector3(MathF.Sin(radians), 0f, -MathF.Cos(radians)) * radius;
    }

    // The rotation of someone looking along relative bearing `degrees`, in Placement's convention.
    public float Facing(float degrees)
    {
        var radians = (OpenBearing + degrees) * MathF.PI / 180f;
        return MathF.Atan2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    public Vector2 ToArena(Vector2 relative) => Turned(relative, Radians);

    public Vector2 ToRelative(Vector2 arena) => Turned(arena, -Radians);

    public Vector2 ToRelative(Vector3 arena) => ToRelative(new Vector2(arena.X, arena.Z));

    private static Vector2 Turned(Vector2 spot, float radians)
    {
        var (sin, cos) = MathF.SinCos(radians);
        return new Vector2(spot.X * cos - spot.Y * sin, spot.X * sin + spot.Y * cos);
    }
}

// The Liquid Rages standing now and the water round each. The water holds Dropsy on whoever stands in it, from
// P1Duration.PuddleHurtsAfter after it appeared until they step out or it leaves, and one tick of Dropsy kills, short of
// a tank's invulnerability. A seat's ticks fall every P1Duration.DropsyTicksEvery on a clock of its own, whenever it
// stepped in: whoever is out again before the next one is unhurt.
public sealed class TeaP1Tornadoes(SimWorld world)
{
    internal const string StoodInThePuddle = "stood in a Liquid Rage's water as it ticked; each of the three tornadoes keeps a puddle round it";

    private static readonly TeaLiquidRageWater Puddle = new(P1Geometry.PuddleRadius, P1Duration.PuddleHurtsAfter);

    private readonly List<(TeaP1Tornado Which, TeaLiquidRage Rage)> tornadoes = [];
    // Whoever stands in the water, each with when its next tick falls; one that has killed is a stay's last, which
    // godmode hears of once.
    private readonly Dictionary<SimCharacter, float> ticksNext = [];

    // One of each seat's ticks, on the run's clock.
    internal IReadOnlyDictionary<PartyRole, float> DropsyTicks { get; set; } = PerRole.All.ToDictionary(role => role, _ => 0f);

    public TeaP1TornadoLayout? Standing { get; private set; }

    public SimEnemy? this[TeaP1Tornado which] => tornadoes.FirstOrDefault(tornado => tornado.Which == which).Rage?.Enemy;

    public Vector3? Centre(TeaP1Tornado which) => Standing?.Centre(which);

    // West, Middle and East, each tornado with its water.
    public void Appear(TeaP1TornadoLayout layout)
    {
        Leave();
        Standing = layout;
        foreach (var which in Enum.GetValues<TeaP1Tornado>())
            tornadoes.Add((which, new TeaLiquidRage(world, layout.Centre(which), Puddle)));
    }

    public void Leave()
    {
        foreach (var (_, rage) in tornadoes) rage.Leave();
        tornadoes.Clear();
        Standing = null;
        foreach (var member in ticksNext.Keys.ToList()) Dry(member);
    }

    // From its owner's Tick, while the fight plays.
    internal void Tick()
    {
        var now = world.Events.Elapsed;
        var wet = world.Party.ActiveMembers().Where(member => tornadoes.Any(tornado => tornado.Rage.Wets(member.Position))).ToList();
        foreach (var member in ticksNext.Keys.Except(wet).ToList()) Dry(member);
        foreach (var member in wet)
        {
            if (!ticksNext.ContainsKey(member))
            {
                member.AddStatus(P1StatusId.Dropsy);
                ticksNext[member] = NextTick(member, now);
            }
            if (now < ticksNext[member]) continue;
            if (TeaParty.Invulnerable(member))
            {
                ticksNext[member] += P1Duration.DropsyTicksEvery;
                continue;
            }
            ticksNext[member] = float.PositiveInfinity;
            member.DieOfStatus(P1StatusId.Dropsy, StoodInThePuddle);
        }
    }

    private float NextTick(SimCharacter member, float now)
    {
        var one = member is ISimPartyMember { Role: var role } ? DropsyTicks[role] : 0f;
        return one + MathF.Ceiling((now - one) / P1Duration.DropsyTicksEvery) * P1Duration.DropsyTicksEvery;
    }

    private void Dry(SimCharacter member)
    {
        ticksNext.Remove(member);
        member.RemoveStatus(P1StatusId.Dropsy);
    }
}

// The Living Liquid and the Liquid Hand, the tornadoes, and the attacks the phase plays. Each is scheduled from a time
// on the run's own clock, so a scenario's Run reads as the fight's timeline:
//
//     fight.Spawn(liquid, hand);
//     fight.ProteanWave(4.8f);
//     fight.HandOfPain(5.0f);
//
// No health is played: the raidwides are harmless and the Liquid falls on the timeline. Each boss faces the one target
// the scenario gives it and walks after it once it is out of reach. A mistake kills by the fight's own rule, with the
// reason. Every helper cast goes through CastFromHelper.

public sealed class TeaP1LivingLiquid
{
    internal const string NonTankHoldsATether =
        "Held a Drainage tether as a non-tank: each of the two tethers hits its holder like a tank buster, and a tether passes to whoever steps into it";
    internal const string InSomeoneElsesDrainage =
        "Stood in a Drainage aimed at someone else: it hits everyone within 6 y of its tether's holder";
    internal const string TwoDrainages = "Took two Drainages: the two tether holders must stand more than 6 y apart";
    internal const string DrainageWithoutMitigation = "Took Drainage without enough mitigation: it needs a tank's cooldown";
    internal const string ThrottleRanOut = "Throttle ran out: it kills unless Esuna or the Warden's Paean takes it off first";
    internal const string PalmFoundThemApart =
        "The Liquid Hand slammed as an open palm with the bosses apart: a palm, shown when they stand far apart as it glows, needs the Hand brought onto the Living Liquid before it lands";
    internal const string FistFoundThemTogether =
        "The Liquid Hand slammed as a fist with the bosses together: a fist, shown when they stand close as it glows, needs them far apart as it lands";
    internal const string EmbolusTouched = "An Embolus was touched: a player or a boss that reaches one bursts it, and that kills everyone";

    private const int WavesPerSet = 4;
    private const int Sluices = 4;
    private const int SplashCount = 6;
    private const float SplashSpacing = 1.12f;
    private const float StopsWithin = 0.05f;


    private readonly SimWorld world;
    private readonly TeaPresses presses;
    private readonly SpawnedHelperPool helpers;
    private readonly ThrottleCarriers throttle;
    private readonly EnemyAction waveFromTheLiquid;
    private readonly EnemyAction waveAtAPlayer;
    private readonly EnemyAction tornadoWave;

    // Not `liquid` and `hand`: the attacks hold the two enemies in locals of those names.
    private readonly TeaBoss theLiquid;
    private readonly TeaBoss theHand;
    private readonly BossAutoAttacks liquidSwings;
    private readonly BossAutoAttacks handSwings;

    private readonly List<(TeaP1Tornado From, SimTether Tether)> drainageTethers = [];
    private readonly List<SimEnemy> emboli = [];
    private readonly HashSet<SimEnemy> emboliLeaving = [];
    private bool embolusBurst;
    private bool fallen;
    private float timelineEndsAt;

    public TeaP1LivingLiquid(SimWorld world, TeaPresses presses)
    {
        var walk = new TeaBossWalk(P1Rules.BossWalkSpeed, P1Rules.BossStopsPastTheHitboxes, P1Rules.BossSetsOffPastTheHitboxes);
        theLiquid = new TeaBoss(world, walk);
        theHand = new TeaBoss(world, walk);
        liquidSwings = new BossAutoAttacks(world, () => theLiquid.Enemy, Actions.LiquidAutoAttack, P1AutoAttack.LiquidFirst, P1AutoAttack.Every);
        liquidSwings.HoldWhile(() => theLiquid.KeepsItsFacing);
        handSwings = new BossAutoAttacks(world, () => theHand.Enemy, Actions.HandAutoAttack, P1AutoAttack.HandFirst, P1AutoAttack.Every);
        this.world = world;
        this.presses = presses;
        presses.Provoked += Hear;
        Tornadoes = new TeaP1Tornadoes(world);
        Dolls = new TeaP1JagdDolls(world, presses, this);
        throttle = new ThrottleCarriers(world, presses);
        waveFromTheLiquid = Actions.ProteanWaveFromTheLiquid(world, presses);
        waveAtAPlayer = Actions.ProteanWaveAtAPlayer(world, presses);
        tornadoWave = Actions.TornadoWave(world, presses);
        helpers = new SpawnedHelperPool(world, new EnemySpawnConfig(
            BNpcBaseId: P1BNpcBaseId.Helper,
            NameId: P1BNpcNameId.LivingLiquid,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper,
            Placement: new Placement(Vector3.Zero, 0f)), P1Rules.LivingLiquidHelpers);
    }

    public SimEnemy? Liquid => theLiquid.Enemy;
    public SimEnemy? Hand => theHand.Enemy;

    public TeaP1Tornadoes Tornadoes { get; }

    public TeaP1JagdDolls Dolls { get; }

    // P1Rules.EmbolusSpeed; headless runs also play faster ones.
    internal float EmbolusSpeed { get; set; } = P1Rules.EmbolusSpeed;

    // The most helpers this run has kept busy at once; never more than P1Rules.LivingLiquidHelpers.
    public int BusyHelperPeak => helpers.PeakBusy;

    private TeaBoss Boss(TeaP1Boss boss) => boss == TeaP1Boss.LivingLiquid ? theLiquid : theHand;

    // Where `boss` stands; once it has left, where it last stood.
    public Vector3 Position(TeaP1Boss boss) => Boss(boss).Position();

    // Called as the run starts, never from an event: a strat's first move may read where a boss stands, and a cast on
    // an actor spawned in its own frame plays no animation.
    public void Spawn(Placement liquid, Placement hand)
    {
        Spawn(TeaP1Boss.LivingLiquid, liquid);
        Spawn(TeaP1Boss.LiquidHand, hand);
        helpers.Spawn();
    }

    // The pull's start, with the Living Liquid alone: the Liquid Hand splits off it with Cascade.
    public void SpawnTheLiquid(Placement liquid)
    {
        Spawn(TeaP1Boss.LivingLiquid, liquid);
        helpers.Spawn();
    }

    private void Spawn(TeaP1Boss boss, Placement placement)
    {
        var (bnpcBaseId, nameId) = boss == TeaP1Boss.LivingLiquid
            ? (P1BNpcBaseId.LivingLiquid, P1BNpcNameId.LivingLiquid)
            : (P1BNpcBaseId.LiquidHand, P1BNpcNameId.LiquidHand);
        Boss(boss).Spawn(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible,
            Placement: placement));
    }

    // The split, from an event; the Hand's first cast comes long after. UNVERIFIED: that it starts on the off tank's
    // seat; the fight's goes to whoever holds its enmity.
    private void TheHandAppears() => Spawn(TeaP1Boss.LiquidHand, new Placement(P1Geometry.HandAppearsOn, 0f));

    public void CastFromHelper(EnemyAction action, CastTarget target = default, Placement? at = null, byte animationVariation = 0)
        => helpers.Cast(action, target, at ?? Liquid?.Placement() ?? default, animationVariation);

    // -- Targets --
    // No enmity is played: each boss has the one target it was last given and faces it, and walks after it once it is
    // out of reach (TeaBoss, at P1Rules.BossWalkSpeed, P1Rules.BossStopsPastTheHitboxes and BossSetsOffPastTheHitboxes).
    public SimCharacter? Target(TeaP1Boss boss) => Boss(boss).Target;

    public void SetTarget(TeaP1Boss boss, SimCharacter target) => Boss(boss).SetTarget(target);

    // How far from its target's centre `boss` comes to rest after a walk, and how far it lets it stand before one.
    public float StopsFromItsTarget(TeaP1Boss boss) => Boss(boss).StopsFromItsTarget;

    public float SetsOffBeyond(TeaP1Boss boss) => Boss(boss).SetsOffBeyond;


    // The Living Liquid on the main tank's seat and the Liquid Hand on the off tank's.
    public void TakeTargets()
    {
        if (world.Party.Get(PartyRole.MainTank) is { } mainTank) SetTarget(TeaP1Boss.LivingLiquid, mainTank);
        if (world.Party.Get(PartyRole.OffTank) is { } offTank) SetTarget(TeaP1Boss.LiquidHand, offTank);
    }

    // A Provoke on either boss gives it to whoever pressed it, P1Duration.ProvokeTakesHold after the press.
    private void Hear(TeaProvoke provoke)
    {
        foreach (var boss in Enum.GetValues<TeaP1Boss>()) Boss(boss).Hear(provoke, P1Duration.ProvokeTakesHold, () => Played);
    }


    // -- The Living Liquid's facing through a Protean sequence --
    // From its telegraphed cast's start until P1Duration.LiquidHoldsItsFacingAfterTheLastWave after its second
    // untelegraphed set it keeps the facing and the spot it had, whatever its target does.
    public bool FacingLocked => theLiquid.KeepsItsFacing;

    public float? LockedFacing => FacingLocked ? Liquid?.Rotation : null;

    // -- Protean Wave --
    // The telegraphed cast: as many cones as players, each aimed as the cast starts. The Living Liquid's own goes
    // straight ahead of it, where its target is taken to stand, and one goes at every other player.
    public void ProteanWave(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (Liquid is not { } liquid || !liquid.IsAlive()) return;
            theLiquid.KeepItsFacing();
            liquid.Cast(waveFromTheLiquid);
            var itsOwn = Target(TeaP1Boss.LivingLiquid);
            foreach (var member in world.Party.ActiveMembers().Where(member => !ReferenceEquals(member, itsOwn)).ToList())
                CastFromHelper(waveAtAPlayer, at: liquid.Placement().Face(member.Position));
        }, file, line);


    // An untelegraphed set: one cone straight ahead, which kills whoever it hits, and one at each of the four players
    // closest to the Living Liquid. With `sluice`, a Sluice also starts under each of the four farthest from it.

    public void UntelegraphedWaves(float at, bool sluice, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            FireAnUntelegraphedSet();
            if (sluice) LaySluices();
        }, file, line);

    // The sequence's last set; the Living Liquid turns back to its target P1Duration.LiquidHoldsItsFacingAfterTheLastWave
    // later.
    public void LastUntelegraphedWaves(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(at, FireAnUntelegraphedSet, file, line);
        At(at + P1Duration.LiquidHoldsItsFacingAfterTheLastWave, theLiquid.TurnBackToItsTarget, file, line);
    }

    private void FireAnUntelegraphedSet()
    {
        if (Liquid is not { } liquid || !liquid.IsAlive()) return;
        liquid.Cast(Actions.ProteanWaveStraightAhead);
        foreach (var member in world.Party.Find.ClosestN(liquid.Position, WavesPerSet))
            CastFromHelper(Actions.ProteanWaveAtTheClosest, at: liquid.Placement().Face(member.Position));
    }

    private void LaySluices()
    {
        if (Liquid is not { } liquid) return;
        foreach (var spot in world.Party.Find.FarestN(liquid.Position, Sluices).Select(member => member.Position).ToList())
            CastFromHelper(Actions.Sluice, spot, new Placement(spot, 0f));
    }

    // One telegraphed cone from each tornado at the player closest to it as the cast starts.
    public void TornadoWaves(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () => FireFromEachTornado(tornadoWave), file, line);

    // One unseen cone from each tornado at the player closest to it then.
    public void UntelegraphedTornadoWaves(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () => FireFromEachTornado(Actions.TornadoWaveUnseen), file, line);

    private void FireFromEachTornado(EnemyAction wave)
    {
        foreach (var which in Enum.GetValues<TeaP1Tornado>())
            if (Tornadoes.Centre(which) is { } centre && world.Party.Find.Closest(centre) is { } closest)
                CastFromHelper(wave, at: new Placement(centre, 0f).Face(closest.Position));
    }

    // -- The raidwides --
    // Cascade; `newTornadoes` appear P1Duration.TornadoesAppearAfterCascade after it lands, and with them, at the
    // pull's, the Liquid Hand splits off the Living Liquid. The Living Liquid's animation state turns on after each.
    public void Cascade(float castAt, TeaP1TornadoLayout? newTornadoes, bool theLiquidSplits = false, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(castAt, () => Liquid?.Cast(Actions.Cascade), file, line);
        At(castAt + Actions.Cascade.ReleasesAfter() + P1Duration.LiquidAnimationStateAfterCascade,
            () => Liquid?.SetAnimationState(P1AnimationState.Slot, P1AnimationState.On), file, line);
        if (newTornadoes is null && !theLiquidSplits) return;
        At(castAt + Actions.Cascade.ReleasesAfter() + P1Duration.TornadoesAppearAfterCascade, () =>
        {
            if (theLiquidSplits) TheHandAppears();
            if (newTornadoes is not null) Tornadoes.Appear(newTornadoes);
        }, file, line);
    }


    public void Splashes(float firstAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        for (var splash = 0; splash < SplashCount; splash++)
            At(firstAt + splash * SplashSpacing, () => Liquid?.Cast(Actions.Splash), file, line);
    }

    public void HandOfPain(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () => Hand?.Cast(Actions.HandOfPain), file, line);

    // -- The cleaves --
    public void FluidSwing(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () => Cleave(TeaP1Boss.LivingLiquid, Actions.FluidSwing), file, line);

    public void FluidStrike(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () => Cleave(TeaP1Boss.LiquidHand, Actions.FluidStrike), file, line);

    private void Cleave(TeaP1Boss boss, EnemyAction cleave)
    {
        if (Boss(boss) is { Enemy: { } enemy, Target: { } target } && enemy.IsAlive() && target.IsAlive())
            enemy.Cast(cleave, target);
    }

    // -- Drainage --
    // The tethers out now, each with the tornado it comes from.
    public IReadOnlyList<(TeaP1Tornado From, SimTether Tether)> DrainageTethersOut => drainageTethers;

    // The fight draws the channel from the tornado to the player. Here a tether is declared from its holder to its
    // tornado, so the channel shows the other way round: only a tether's source carries it, and a pass skips whoever
    // carries one already, so nobody can hold both. UNVERIFIED: that the fight refuses a holder the second tether.
    public SimCharacter? Holder(SimTether tether) => tether.A;

    // Each tether starts on its roll's seat; a seat that is dead by then, or already holds the other, gives way to a
    // random living one that no roll names.
    public void DrainageTethers(float at, IReadOnlyList<TeaP1DrainageRoll> rolls, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            var holders = new List<SimCharacter>();
            var rolled = rolls.Select(roll => world.Party.Get(roll.FirstTarget)).ToList();
            foreach (var roll in rolls)
            {
                if (Tornadoes[roll.From] is not { } tornado) continue;
                var first = world.Party.Get(roll.FirstTarget);
                if (!first.IsAlive() || holders.Contains(first!))
                {
                    var free = world.Party.ActiveMembers().Where(member => !holders.Contains(member)).ToArray();
                    var unnamed = free.Where(member => !rolled.Contains(member)).ToArray();
                    var others = unnamed.Length > 0 ? unnamed : free;
                    first = others.Length == 0 ? null : world.Rng.NextObj(others);
                }
                if (first is null) continue;
                holders.Add(first);
                drainageTethers.Add((roll.From, world.Tether(End.Passable(first), tornado, P1TetherId.Drainage)));
            }
        }, file, line);

    // Drainage on each tether's holder, 6 y round it, and the tornadoes leave with their puddles. A non-tank seat
    // that holds a tether dies; so does anyone but the holder in a holder's circle, and a tank seat in two, short of
    // a tank's invulnerability. A human tank on a tank's job that takes its own needs a cooldown
    // (P1Rules.DrainageMitigation). UNVERIFIED: that a tank lives through one unmitigated in the fight, and that one
    // circle kills a tank seat that holds no tether.

    public void Drainage(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            var holders = drainageTethers
                .Where(tether => Holder(tether.Tether).IsAlive())
                .Select(tether => (tether.From, Holder: Holder(tether.Tether)!))
                .ToList();
            var verdicts = new Verdicts();
            foreach (var member in world.Party.ActiveMembers().ToList())
            {
                var circles = holders.Count(holder => TeaParty.Apart(holder.Holder.Position, member.Position) <= P1Geometry.DrainageRadius);
                var holds = holders.Any(holder => ReferenceEquals(holder.Holder, member));
                var why = TeaParty.OnATankSeat(member)
                    ? circles >= 2 ? TwoDrainages
                    : circles == 1 && !holds ? InSomeoneElsesDrainage
                    : circles == 1 && ShortOfMitigation(member) ? DrainageWithoutMitigation
                    : null
                    : holds ? NonTankHoldsATether
                    : circles >= 1 ? InSomeoneElsesDrainage
                    : null;
                if (why is not null && !TeaParty.Invulnerable(member)) verdicts.Kill(member, P1ActionId.Drainage, why);
            }
            foreach (var (from, holder) in holders)
                Tornadoes[from]?.Cast(Actions.Drainage, holder);
            verdicts.Deal();
            foreach (var (_, tether) in drainageTethers) tether.Despawn();
            drainageTethers.Clear();
            Tornadoes.Leave();
        }, file, line);

    // As an EnemyAction's MinMit checks it: the human's alone, only while Mitigation.Required, and the shields it
    // counts are spent. A tank seat's human on another job has none of a tank's cooldowns and passes, as a bot does.
    private bool ShortOfMitigation(SimCharacter tank)
        => TankPresses.OnATankJob(tank) && DamageCheck.LethalCause(tank, VulnSpec.None, Severity.TankBuster.MinMit(P1Rules.DrainageMitigation),
            DamageType.Of(Natives.Data.Action(P1ActionId.Drainage)), world.Party) is not null;

    // -- Throttle --
    // Liquid Gaol: Throttle lands on the `throttled` seats P1Duration.ThrottleAfterLiquidGaol later, but for one under
    // the Warden's Paean's barrier, and kills whoever still carries it as it runs out; a cleanse on a carrier takes it
    // off. All three tornadoes cast it.

    public void LiquidGaol(float at, IReadOnlyList<PartyRole> throttled, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var landsAt = at + P1Duration.ThrottleAfterLiquidGaol;
        At(at, () =>
        {
            foreach (var which in Enum.GetValues<TeaP1Tornado>())
                Tornadoes[which]?.Cast(P1ActionId.LiquidGaol);
        }, file, line);
        At(landsAt, () => throttle.Land(throttled), file, line);
        At(landsAt + P1Duration.Throttle, throttle.RunOut, file, line);
    }

    // Who carries Throttle now, by the run's own count.
    public IReadOnlyCollection<SimCharacter> Throttled => throttle.Carriers;

    // From the scenario's own hook.
    public void OnStatusLost(StatusLost lost) => throttle.Lost(lost);

    public bool IsThrottled(SimCharacter member) => throttle.Carriers.Contains(member);

    // -- The Liquid Hand's slam --
    // The form it shows from its glow to its slam: a palm when the bosses stand far apart as it glows, else a fist. Its
    // animation state turns on and off with the form; UNVERIFIED with the fist, seen only with the palm.
    public bool? HandShowsAPalm { get; private set; }

    public void TheHandGlows(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Hand is not { } hand || !hand.IsAlive()) return;
            var palm = BossesApart() > P1Rules.HandShowsAPalmBeyond;
            HandShowsAPalm = palm;
            hand.SetModelState(palm ? P1ModelState.HandPalm : P1ModelState.HandFist);
            hand.SetAnimationState(P1AnimationState.Slot, P1AnimationState.On);
        }, file, line);

    // The slam has no cast bar: it goes out and is judged at once. A palm, which slams with Hand of Parting, kills
    // everyone when it finds the bosses apart, and a fist, with Hand of Prayer, when it finds them together. The Hand
    // drops its form as it lands.
    public void TheHandSlams(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Hand is not { } hand || !hand.IsAlive() || HandShowsAPalm is not { } palm) return;
            hand.Cast(palm ? Actions.HandOfParting : Actions.HandOfPrayer);
            var apart = BossesApart();
            if (palm && apart > P1Rules.PalmNeedsThemWithin)
                world.Party.WipeAllPlayers(P1ActionId.HandOfParting, PalmFoundThemApart);
            else if (!palm && apart <= P1Rules.FistNeedsThemBeyond)
                world.Party.WipeAllPlayers(P1ActionId.HandOfPrayer, FistFoundThemTogether);

            hand.SetModelState(0);
            hand.SetAnimationState(P1AnimationState.Slot, P1AnimationState.Off);
            HandShowsAPalm = null;
        }, file, line);

    private float BossesApart() => TeaParty.Apart(Position(TeaP1Boss.LivingLiquid), Position(TeaP1Boss.LiquidHand));

    // -- Emboli --
    // Pressurize from each roll's tornado. An Embolus shows on it P1Duration.EmbolusAfterPressurize later, waits there
    // and, P1Duration.EmbolusSetsOffAfterPressurize after the cast, sets off through where its boss stood at the cast
    // and on out of the arena. A player or a boss whose hitbox comes within P1Geometry.EmbolusRadius of one bursts
    // it, and everyone dies.
    public void Pressurize(float at, IReadOnlyList<TeaP1EmbolusRoll> rolls, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var sent = new List<(Vector3 From, Vector3 To)>();
        At(at, () =>
        {
            foreach (var roll in rolls)
            {
                if (Tornadoes[roll.From] is not { } tornado || Tornadoes.Centre(roll.From) is not { } centre) continue;
                tornado.Cast(P1ActionId.Pressurize);
                sent.Add((centre, Position(roll.AimsAt)));
            }
        }, file, line);
        At(at + P1Duration.EmbolusAfterPressurize, () =>
        {
            foreach (var (from, to) in sent)
            {
                if (world.SpawnEnemy(new EnemySpawnConfig(
                        BNpcBaseId: P1BNpcBaseId.Embolus,
                        NameId: P1BNpcNameId.Embolus,
                        Level: Level,
                        Targetable: false,
                        EnemyList: EnemyListMode.Never,
                        Visibility: SpawnVisibility.Visible,
                        Placement: new Placement(from, 0f).Face(to))) is not { } embolus) continue;
                emboli.Add(embolus);
                var leavesAt = WhereItLeavesTheArena(from, to);
                At(at + P1Duration.EmbolusSetsOffAfterPressurize, () =>
                {
                    if (embolus.IsActive && Played) embolus.MoveTo(leavesAt, EmbolusSpeed);
                }, file, line);
            }
        }, file, line);
    }

    // Straight on from `from` through `through` to P1Geometry.EmbolusLeavesBeyond from the centre.
    private static Vector3 WhereItLeavesTheArena(Vector3 from, Vector3 through)
    {
        var (start, along) = (new Vector2(from.X, from.Z), new Vector2(through.X - from.X, through.Z - from.Z));
        if (along.LengthSquared() < 1e-6f) along = -start;
        along = Vector2.Normalize(along);
        var toward = Vector2.Dot(start, along);
        var reach = -toward + MathF.Sqrt(MathF.Max(0f, toward * toward - start.LengthSquared() + P1Geometry.EmbolusLeavesBeyond * P1Geometry.EmbolusLeavesBeyond));
        var leaves = start + along * reach;
        return new Vector3(leaves.X, from.Y, leaves.Y);
    }

    public IReadOnlyList<SimEnemy> Emboli => emboli;

    private void BurstATouchedEmbolus()
    {
        if (embolusBurst) return;
        foreach (var embolus in emboli.Where(embolus => embolus.IsActive && !emboliLeaving.Contains(embolus)))
        {
            var at = embolus.Position;
            if (TeaParty.Apart(at, Vector3.Zero) >= P1Geometry.EmbolusLeavesBeyond - StopsWithin)
            {
                FadeOut(embolus);
                continue;
            }
            var touched = world.Party.ActiveMembers().Any(member => Touches(member, at))
                          || new[] { Liquid, Hand }.Any(boss => boss.IsAlive() && Touches(boss!, at));
            if (!touched) continue;
            embolusBurst = true;
            embolus.Cast(Actions.Outburst);
            world.Party.WipeAllPlayers(P1ActionId.Outburst, EmbolusTouched);
            return;
        }
    }

    private static bool Touches(SimCharacter who, Vector3 embolus) => TeaParty.Apart(who.Position, embolus) <= who.HitboxRadius + P1Geometry.EmbolusRadius;

    // Once: a fading Embolus is still active until its fade has played.
    private void FadeOut(SimEnemy embolus)
    {
        if (embolus.IsActive && emboliLeaving.Add(embolus)) embolus.FadeOut();
    }

    // -- The Jagd Dolls --
    public void JagdDollsAppear(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, Dolls.Appear, file, line);

    public void JagdDollsTurnTargetable(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, Dolls.TurnTargetable, file, line);

    // Every doll that is up Exhausts at `firstAt` and every P1Duration.ExhaustEvery after it, while one is left and
    // the timeline lasts. Each Exhaust schedules the next, on the run's clock so the chain slips no frame, and none
    // past the last time the scenario has asked for: a doll nobody feeds must not keep a finished run going.
    public void Exhausts(float firstAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        timelineEndsAt = MathF.Max(timelineEndsAt, firstAt);
        Exhaust(firstAt, 0, file, line);
    }

    private void Exhaust(float firstAt, int nth, string file, int line)
        => OnTheRunsClock(firstAt + nth * P1Duration.ExhaustEvery, () =>
        {
            if (!Played) return;
            Dolls.Exhaust();
            if (Dolls.AnyLeft && firstAt + (nth + 1) * P1Duration.ExhaustEvery <= timelineEndsAt) Exhaust(firstAt, nth + 1, file, line);
        }, file, line);

    // -- The end --

    // The Living Liquid falls on the timeline, which ends the run; the Liquid Hand leaves
    // P1Duration.HandLeavesAfterTheLiquid later. Nothing kills from here on, so the tornadoes and the Emboli go with
    // the Liquid (UNVERIFIED when the fight's leave).
    public void TheLiquidFalls(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(at, () =>
        {
            fallen = true;
            Position(TeaP1Boss.LivingLiquid);
            Liquid?.Defeat(P1Duration.LiquidCorpseFade);
            Tornadoes.Leave();
            Dolls.Leave();
            foreach (var embolus in emboli) FadeOut(embolus);
        }, file, line);
        At(at + P1Duration.HandLeavesAfterTheLiquid, () =>
        {
            Position(TeaP1Boss.LiquidHand);
            Hand?.FadeOut();
        }, file, line);
    }

    // Whether the fight still plays: nothing decides, walks or kills once the Living Liquid has fallen.
    private bool Played => !fallen;

    // From the scenario's Tick.
    public void Tick()
    {
        presses.Tick();
        Position(TeaP1Boss.LivingLiquid);
        Position(TeaP1Boss.LiquidHand);
        if (!Played) return;
        theLiquid.Tick();
        theHand.Tick();
        liquidSwings.Tick();
        handSwings.Tick();
        Tornadoes.Tick();
        Dolls.Tick();
        BurstATouchedEmbolus();
    }

    // Who carries Throttle: kept here, since a status that runs out leaves before anything can see it go, a frame
    // early on a long frame.
    private sealed class ThrottleCarriers
    {
        private readonly SimWorld world;
        private readonly TeaPresses presses;
        private readonly List<SimCharacter> carriers = [];
        private readonly Dictionary<SimCharacter, float> barrierUntil = [];

        public ThrottleCarriers(SimWorld world, TeaPresses presses)
        {
            this.world = world;
            this.presses = presses;
            presses.Cleansed += Hear;
        }

        public IReadOnlyCollection<SimCharacter> Carriers => carriers;

        // A seat under the Warden's Paean's barrier gets none, and the barrier is spent.
        public void Land(IReadOnlyList<PartyRole> seats)
        {
            presses.CatchUp();
            foreach (var seat in seats)
            {
                if (world.Party.Get(seat) is not { } member || !member.IsAlive()) continue;
                if (barrierUntil.Remove(member, out var until) && world.Events.Elapsed < until) continue;
                member.AddStatus(P1StatusId.Throttle, P1Duration.Throttle);
                carriers.Add(member);
            }
        }

        // A cleanse on a seat that carries no Throttle takes nothing off, one pressed before it lands included. The
        // Warden's Paean then leaves its barrier on that seat instead, which stops the next debuff a cleanse could
        // take off. UNVERIFIED: that the barrier stops Throttle.
        private void Hear(TeaCleanse cleanse)
        {
            if (carriers.Remove(cleanse.Target)) cleanse.Target.RemoveStatus(P1StatusId.Throttle);
            else if (cleanse.ActionId == P1PlayerActionId.WardensPaean) barrierUntil[cleanse.Target] = cleanse.At + P1Duration.WardensPaeanBarrier;
        }

        // A Throttle the sim took off counts as cleansed: with the player's actions resolved, the engine's own Esuna or
        // Warden's Paean lifts it 1.11 s after the press, from the recipient it reads off the press, which need not be
        // the one Hear was told of. One that ran out, or went with a death, doesn't count.
        public void Lost(StatusLost lost)
        {
            if (lost is { StatusId: P1StatusId.Throttle, Reason: StatusLossReason.Removed }) carriers.Remove(lost.Holder);
        }

        public void RunOut()
        {
            presses.CatchUp();
            presses.Cleansed -= Hear;
            foreach (var member in carriers.ToList()) RanOutOn(member);
        }

        // Whoever is still counted dies, whatever became of the status itself: only a cleanse, the run's or the
        // engine's, takes a seat off the count.
        private void RanOutOn(SimCharacter member)
        {
            if (carriers.Remove(member) && member.IsAlive()) member.Die(P1ActionId.LiquidGaol, ThrottleRanOut);
        }
    }

    // On the run's clock, whenever it is called. The latest time asked for is where the scenario's timeline ends.
    internal void At(float time, Action action, string file, int line)
    {
        timelineEndsAt = MathF.Max(timelineEndsAt, time);
        OnTheRunsClock(time, action, file, line);
    }

    private void OnTheRunsClock(float time, Action action, string file, int line)
        => world.Events.FromRunStart(() =>
        {
            world.Events.Add(time, action, file, line);
            return true;
        });
}
