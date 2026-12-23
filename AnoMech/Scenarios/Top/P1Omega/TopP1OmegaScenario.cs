using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP1Constants;
using Actions = AnoMech.Scenarios.Top.TopP1Actions;

namespace AnoMech.Scenarios.Top.P1Omega;

// TOP P1, Omega, from the pull to his leaving for P2: Program Loop, Pantokrator and the two Wave Cannons. No health or
// enmity is played: he walks to the middle on the main tank's seat and leaves on the fight's clock, and Atomic Ray,
// the enrage, isn't played. The phase's clock runs from the pull; Program Loop's bar is cast 10.53 s in.
//
// Program Loop gives each player a number, two of each, with a Looper that runs out a little after its tower round.
// Round k's two towers take the #k players: a tower sees only those who still carry their Looper, and the soak ends it.
// The two tethers to Omega start on two random players and pass to whoever steps into them, and Blast whoever holds
// them as each round goes off. He keeps the way he faced from his last swing until the last round is over. Pantokrator
// gives each a number again: a missile on the #k and a beam on the #(k+2) every six seconds, under two flames from the
// middle turning 30 degrees every two seconds and a puddle under everyone every two seconds. Then Wave Cannon Kyrios
// lines on three non-tanks and the other three, with five Diffuse Wave Cannon cones at the two farthest from him.
public sealed class TopP1OmegaScenario : IScenario, IStartsFromAPart
{
    public const float ProgramLoopCast = 10.53f;
    private const float OpeningTalkAt = 0.42f;
    private const float TargetableAt = 0.5f;
    public const float NumbersAt = 15.27f;
    private const float ArenaPieceAt = 16.56f;
    private const float WalksInAt = 0.6f;
    private const float WalksInAtSpeed = 3f;

    // He turns with his target only outside these: from his last swing to Program Loop's end, and from Pantokrator's bar on.
    private const float KeepsHisFacingFrom = 19.7f;
    private const float TurnsToHisTargetFrom = 58.8f;

    // He swings at his target from before Program Loop, holds through its bar and swings twice after it.
    private static readonly float[] SwingsAt = [3.41f, 6.44f, 9.47f, 16.52f, 19.55f];
    // UNVERIFIED: his auto-attack's reach past both hitboxes.
    private const float AutoAttackReach = 3.5f;

    public static readonly float[] TowersShownAt = [18.81f, 27.89f, 36.84f, 45.87f];
    public static readonly float[] TowersGoOffAt = [28.68f, 37.71f, 46.70f, 55.70f];
    public const float TethersAt = 20.58f;
    private const float BlasterBarAt = 20.67f;
    public static readonly float[] BlastersAt = [28.78f, 37.74f, 46.70f, 55.66f];

    private const float PantokratorTalkAt = 63.75f;
    private const float PantokratorAt = 63.84f;
    private const float PantokratorNumbersAt = 68.84f;
    private const float MissilesAndBeamsAt = 68.94f;
    private const float PantokratorFormAt = 69.30f;
    public static readonly float[] SnapsAt = [80.94f, 86.93f, 92.92f, 98.92f];
    public const float FlamePairsFrom = 70.96f;
    public const float FlamePairsApart = 2f;
    public const float FlameDecidesAfter = 3.7f;
    public const float PuddlesFrom = 78.49f;
    public const int Puddles = 10;

    public static readonly float[] WaveCannonMarksAt = [102.62f, 111.62f];
    public static readonly float[] WaveCannonsAt = [107.64f, 116.65f];
    public static readonly float[] DiffuseConesAt = [107.64f, 109.70f, 111.80f, 113.85f, 115.93f];
    // UNVERIFIED: when he leaves is the party's doing; the sim's pick is the middle of the logs'.
    public const float OmegaLeaves = 117.03f;

    // A beam's line: the fight's 50 x 6 from the middle toward its player.
    private const float BeamHalfWidth = 3f;
    private const float BeamLength = 50f;

    public string Name => "Omega";
    public IPhase Phase => TopZone.P1;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;

    public float BgmSecondsAtStart =>
        TopP1OmegaParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, TopP1OmegaParts.All));

    private readonly TopP1OmegaSettingsWindow settingsWindow = new();
    private readonly IReadOnlyList<IScenarioAi> strats = [new TopP1OmegaLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private TopP1OmegaState state = null!;
    private PhaseClock clock = null!;
    private IScenarioAi<TopP1OmegaState>? strat;
    private SimEnemy? omega;
    private readonly List<SimTether> tethers = [];

    internal TopP1OmegaState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP1OmegaState(world.Rng, settingsWindow.Overrides, world.Party.PlayerRole);
        clock = new PhaseClock(world.Events, state.StartsAt);
        tethers.Clear();

        // A later start has him targetable, turned and in his form from the spawn itself: the client drops an actor
        // control sent before it has the actor.
        var pull = state.StartsWith == TopP1OmegaPart.ProgramLoop;
        var inHisForm = state.StartsWith == TopP1OmegaPart.WaveCannon;
        omega = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: OmegaBase,
            NameId: BNpcNameId.OmegaBeetle,
            Level: 90,
            Targetable: !pull,
            EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible,
            Placement: pull ? new Placement(P1Geometry.OmegaWaits, 0f) : new Placement(Vector3.Zero, MathF.PI),
            ModelState: inHisForm ? P1ModelState.Pantokrator : (byte)0,
            AnimationState: inHisForm ? P1AnimationState.PantokratorAtSpawn : (byte)0));
        omega?.SetProvokable(true);
        state.Omega = omega;
        state.Tethers = tethers;

        if (!pull) world.Events.Add(0f, PickUpMidPhase);

        strat = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<TopP1OmegaState>)AiStrats[idx] : null;
        strat?.Run(state, world);

        ProgramLoop();
        Pantokrator();
        WaveCannon();
    }

    public void Tick(float elapsed, float delta)
    {
        strat?.Tick(state, world, delta);
        if (omega is not { Targetable: true } it || !it.IsAlive() || it.PacketSpawnPending) return;
        if (it.Target is not { } target || !target.IsAlive())
        {
            if (LivingOrNext(PartyRole.MainTank) is { } next) it.SetTarget(next, follow: false);
            return;
        }
        it.KeepFacing(TurnsWithHisTarget(clock.Now) ? target : null);
    }

    private static bool TurnsWithHisTarget(float now)
        => now < KeepsHisFacingFrom || (now >= TurnsToHisTargetFrom && now < PantokratorAt);

    public void OnStatusLost(StatusLost lost)
    {
        if (lost is { StatusId: StatusId.Looper, Reason: StatusLossReason.Expired })
            lost.Holder.DieOfStatus(StatusId.Looper, "a Looper runs out on whoever has not soaked their tower by then");
    }

    private void ProgramLoop()
    {
        clock.Add(OpeningTalkAt, () => omega?.BattleTalk(P1BattleTalkId.Opening, P1BattleTalkId.DurationMs));
        clock.Add(TargetableAt, () => omega?.SetTargetable(true));
        clock.Add(WalksInAt, () => omega?.MoveTo(Vector3.Zero, WalksInAtSpeed));
        foreach (var at in SwingsAt) clock.Add(at, Swing);
        clock.Add(ProgramLoopCast, () => omega?.Cast(P1ActionId.ProgramLoop));
        clock.Add(NumbersAt, GiveProgramLoopNumbers);
        clock.Add(ArenaPieceAt, SetTheArenaPiece);
        for (var round = 0; round < TopP1OmegaState.Rounds; round++)
        {
            var k = round;
            var (a, b) = state.TowerPairs[k];
            foreach (var bearing in new[] { a, b }) Tower(bearing, TowersShownAt[k], TowersGoOffAt[k]);
            clock.Add(BlastersAt[k], () => Blast(k));
        }
        clock.Add(TethersAt, TetherTheFirstTwo);
        clock.Add(BlasterBarAt, () => omega?.Cast(P1ActionId.BlasterBar));
    }

    private void GiveProgramLoopNumbers()
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive()) continue;
            var n = state.ProgramLoopNumber(seat);
            member.AddStatus(P1StatusId.InLine[n - 1]);
            member.AddStatus(StatusId.Looper, P1Duration.Looper[n - 1]);
        }
    }

    private void SetTheArenaPiece() => world.Map.AddEffect(ArenaMapEffectState, ArenaMapEffect);

    private void Tower(float bearing, float shownAt, float goesOffAt)
    {
        var spot = OnTheRing(bearing, P1Geometry.TowerRing);
        SimEventObject? timer = null;
        SimTower? tower = null;
        clock.Add(shownAt, () =>
        {
            timer = world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = EObjId.TowerTimer, Placement = new Placement(spot, 0f), TimelineState = 2,
            });
            tower = world.SpawnTower(new EventObjectSpawnConfig { EObjId = EObjId.TowerSolo, Placement = new Placement(spot, 0f) },
                [0x8, 0x10], EObjId.TowerStateUnk, P1Geometry.TowerRadius);
        });
        clock.Add(goesOffAt, () =>
        {
            if (tower is { } it)
            {
                var soaked = world.Party.Find.InsideCircle(it.Position, P1Geometry.TowerRadius)
                    .Any(member => member.HasStatus(StatusId.Looper));
                omega?.CastFromHelper(soaked ? Actions.StorageViolation : Actions.Obliteration,
                    at: new Placement(it.Position, 0f));
            }
            tower?.Despawn();
            timer?.Despawn();
        });
    }

    // Whoever stands in one's line takes it from there.
    private void TetherTheFirstTwo()
    {
        if (omega is not { } it) return;
        foreach (var member in state.TethersGoTo.Select(world.Party.Get).OfType<SimCharacter>().Where(member => member.IsAlive()).Take(2))
            tethers.Add(world.Tether(End.Passable(member), it, TetherId.PassableTether));
    }

    private void Blast(int round)
    {
        if (omega is not { } it) return;
        it.Cast(round < TopP1OmegaState.Rounds - 1 ? P1ActionId.BlasterVisual : P1ActionId.BlasterVisualLast,
            animationLock: 0.1f);
        foreach (var tether in tethers)
            if (tether.A is { } holder && holder.IsAlive())
                it.CastFromHelper(Actions.Blaster, holder, at: new Placement(it.Position, 0f));
        if (round < TopP1OmegaState.Rounds - 1) return;
        foreach (var tether in tethers) tether.Despawn();
        tethers.Clear();
    }

    private void Pantokrator()
    {
        clock.Add(PantokratorTalkAt, () => omega?.BattleTalk(P1BattleTalkId.Pantokrator, P1BattleTalkId.DurationMs));
        clock.Add(PantokratorAt, () =>
        {
            omega?.Cast(P1ActionId.Pantokrator);
            if (omega is { } it) state.FlamesFollow(BearingOf(it.Rotation));
        });
        clock.Add(PantokratorNumbersAt, GivePantokratorNumbers);
        clock.Add(MissilesAndBeamsAt, GiveMissilesAndBeams);
        clock.Add(PantokratorFormAt, () =>
        {
            omega?.SetModelState(P1ModelState.Pantokrator);
            omega?.SetAnimationState(P1AnimationState.Slot, P1AnimationState.Pantokrator);
        });
        for (var pair = 0; pair < TopP1OmegaState.FlamePairs; pair++)
        {
            var m = pair;
            clock.Add(FlamePairsFrom + FlamePairsApart * m, () => FlamePair(m));
        }
        for (var drop = 0; drop < Puddles; drop++)
            clock.Add(PuddlesFrom + FlamePairsApart * drop, DropPuddles);
        for (var snap = 0; snap < SnapsAt.Length; snap++)
        {
            var j = snap;
            clock.Add(SnapsAt[j], () => MissilesAndBeams(j));
        }
    }

    private void GivePantokratorNumbers()
    {
        foreach (var seat in PerRole.All)
            if (world.Party.Get(seat) is { } member && member.IsAlive())
                member.AddStatus(P1StatusId.InLine[state.PantokratorNumber(seat) - 1]);
    }

    private void GiveMissilesAndBeams()
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive()) continue;
            var n = state.PantokratorNumber(seat);
            var beam = (n + 1) % 4;
            member.AddStatus(P1StatusId.Missile[n - 1], 12f + 6f * (n - 1));
            member.AddStatus(P1StatusId.Beam[beam], 12f + 6f * beam);
        }
    }

    private void FlamePair(int pair)
    {
        var action = pair == 0 ? Actions.FlameThrowerFirst : Actions.FlameThrower;
        var bearing = state.FlameBearing(pair);
        foreach (var b in new[] { bearing, bearing + 180f })
            omega?.CastFromHelper(action, at: new Placement(Vector3.Zero, FacingTo(b)));
    }

    private void DropPuddles()
    {
        if (omega is { } it) BaitedPuddles.Drop(world.Party, Actions.BallisticImpact,
            (action, target, at, animationVariation) => it.CastFromHelper(action, target, at, animationVariation));
    }

    // The missile on each #(j+1) and the beam toward each #(j+3): a beam needs three in its line, nobody may stand in
    // two, and a missile's target in one dies.
    private void MissilesAndBeams(int snap)
    {
        if (omega is not { } it) return;
        var missileNumber = snap + 1;
        var beamNumber = (snap + 2) % 4 + 1;
        var holders = Holders(missileNumber);
        foreach (var target in holders) it.CastFromHelper(Actions.GuidedMissile, target);

        var verdicts = new Verdicts();
        var lines = new List<IReadOnlyList<SimCharacter>>();
        foreach (var target in Holders(beamNumber))
        {
            var line = new Placement(Vector3.Zero, 0f).Face(target.Position);
            it.CastFromHelper(Actions.CondensedBeam, target, at: line);
            var inIt = world.Party.Find.InsideRect(line, BeamHalfWidth, BeamLength);
            lines.Add(inIt);
            if (inIt.Count < P1Rules.BeamStack)
                foreach (var member in inIt.Where(Vulnerable))
                    verdicts.Kill(member, Actions.CondensedBeam.ActionId,
                        $"each Condensed Wave Cannon Kyrios needs {P1Rules.BeamStack} in its line");
        }
        foreach (var member in lines.SelectMany(line => line.Where(Vulnerable)).GroupBy(m => m).Where(g => g.Count() > 1).Select(g => g.Key))
            verdicts.Kill(member, Actions.CondensedBeam.ActionId, "caught in two Condensed Wave Cannon Kyrios lines");
        foreach (var member in lines.SelectMany(line => line.Where(Vulnerable)).Where(holders.Contains))
            verdicts.Kill(member, Actions.CondensedBeam.ActionId,
                "a Guided Missile Kyrios target in a Condensed Wave Cannon Kyrios line");
        verdicts.Deal();
    }

    private IReadOnlyList<SimCharacter> Holders(int number)
        => PerRole.All.Where(seat => state.PantokratorNumber(seat) == number)
            .Select(world.Party.Get).OfType<SimCharacter>().Where(member => member.IsAlive()).ToList();

    private static bool Vulnerable(SimCharacter member) => !TankPresses.InvulnerabilityUp(member);

    private void WaveCannon()
    {
        clock.Add(WaveCannonMarksAt[0], () => Mark(state.WaveCannonFirst));
        clock.Add(WaveCannonsAt[0], () => WaveCannons(state.WaveCannonFirst));
        clock.Add(WaveCannonMarksAt[1], () => Mark(state.WaveCannonSecond));
        clock.Add(WaveCannonsAt[1], () => WaveCannons(state.WaveCannonSecond));
        foreach (var at in DiffuseConesAt) clock.Add(at, DiffuseCones);
        clock.Add(OmegaLeaves, () =>
        {
            omega?.SetTargetable(false);
            omega?.SetModelState(0);
            omega?.SetAnimationState(P1AnimationState.Slot, 0);
            world.Map.AddEffect(P1MapEffect.TheArenaPieceGoes, ArenaMapEffect);
        });
        clock.Add(OmegaLeaves + 0.09f, () => Warps.OutAndAway(world, omega));
        clock.Add(OmegaLeaves + 1.16f, () => world.Map.AddEffect(P1MapEffect.PhaseTwosPieceComes, P1MapEffect.PhaseTwosPiece));
    }

    private void Mark(IReadOnlyList<PartyRole> seats)
    {
        foreach (var seat in seats)
            if (world.Party.Get(seat) is { } member && member.IsAlive()) member.AttachLockonVfx(WaveCannonLockon);
    }

    private void WaveCannons(IReadOnlyList<PartyRole> seats)
    {
        if (omega is not { } it) return;
        foreach (var seat in seats)
            if (world.Party.Get(seat) is { } member && member.IsAlive())
                it.CastFromHelper(Actions.WaveCannonKyrios, member,
                    at: new Placement(Vector3.Zero, 0f).Face(member.Position));
    }

    private void DiffuseCones()
    {
        if (omega is not { } it || !it.IsAlive()) return;
        foreach (var target in world.Party.Find.FarestN(it.Position, 2))
            it.CastFromHelper(Actions.DiffuseWaveCannon, target,
                at: new Placement(it.Position, 0f).Face(target.Position));
    }

    private void Swing()
    {
        if (omega is not { Targetable: true } it || !it.IsAlive() || it.AnimationLock) return;
        if (it.Target is not { } target || !target.IsAlive()) return;
        if (Flat(it.Position, target.Position) > it.HitboxRadius + target.HitboxRadius + AutoAttackReach) return;
        it.Cast(Actions.AutoAttack, target);
    }

    // A later start: the arena's piece in place, and at Pantokrator the last tower round's Twice-come Ruin on its
    // soakers and Blaster's Ruin and HP Penalty on the last tethers' holders.
    private void PickUpMidPhase()
    {
        SetTheArenaPiece();
        if (state.StartsWith != TopP1OmegaPart.Pantokrator) return;
        var lastRound = TopP1OmegaState.Rounds - 1;
        foreach (var seat in PerRole.All)
        {
            var n = state.ProgramLoopNumber(seat);
            if (n == 4) Carry(seat, StatusId.TwiceComeRuin, TowersGoOffAt[lastRound], P1Duration.Ruin);
            if (n != 2) continue;
            Carry(seat, StatusId.TwiceComeRuin, BlastersAt[lastRound], P1Duration.Ruin);
            Carry(seat, StatusId.HPPenalty, BlastersAt[lastRound] + Actions.Blaster.Timing.ImpactDelay, P1Duration.HpPenalty);
        }
    }

    private void Carry(PartyRole seat, ushort statusId, float cameAt, float lasts)
    {
        var left = cameAt + lasts - clock.Now;
        if (left > 0f && world.Party.Get(seat) is { } member && member.IsAlive()) member.AddStatus(statusId, left);
    }

    private SimCharacter? LivingOrNext(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member && member.IsAlive()) return member;
        return PerRole.All.Select(world.Party.Get).OfType<SimCharacter>().FirstOrDefault(other => other.IsAlive());
    }

    // A bearing in degrees clockwise from north, as the rotation that faces it (rotation 0 faces south), and back.
    private static float FacingTo(float bearing) => MathF.PI - bearing * MathF.PI / 180f;

    private static float BearingOf(float rotation) => 180f - rotation * 180f / MathF.PI;

    public static Vector3 OnTheRing(float bearing, float radius)
    {
        var rad = bearing * MathF.PI / 180f;
        return new Vector3(radius * MathF.Sin(rad), 0f, -radius * MathF.Cos(rad));
    }

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
