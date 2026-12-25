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
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP2Actions;

namespace AnoMech.Scenarios.Tea;

public enum TeaP2Boss { BruteJustice, CruiseChaser }

// The two ends the Steam Chakrams stand on, the first chakram on the end named first.
public enum TeaP2ChakramAxis { NorthSouth, NortheastSouthwest, EastWest, SoutheastNorthwest }

// One chakram's lane: from where the chakram stands, through where it was aimed as it spawned, on across the arena.
public sealed record TeaP2ChakramLane(Vector3 From, Vector3 Through)
{
    // From `point` to the lane's centre line ahead of the chakram; behind it, to the chakram itself.
    public float Distance(Vector3 point)
    {
        var along = new Vector2(Through.X - From.X, Through.Z - From.Z);
        var offset = new Vector2(point.X - From.X, point.Z - From.Z);
        if (along.LengthSquared() < 1e-6f) return offset.Length();
        var ahead = Vector2.Dot(offset, Vector2.Normalize(along));
        return ahead <= 0f ? offset.Length() : (offset - ahead * Vector2.Normalize(along)).Length();
    }
}

// Brute Justice and Cruise Chaser, and the attacks the phase plays. Each is scheduled from a time on the run's own
// clock, so a scenario's Run reads as the fight's timeline:
//
//     fight.Photon(start + 2.0f, Tanks);
//     fight.DoubleRocketPunch(start + 9.0f);
//
// and what follows a cast is scheduled from that cast's own event, at a time on the run's clock where a later line or a
// strat's look reads what it leaves, so that a long frame can't bring that line first. No health is played: Photon is
// harmless and both bosses fall on the timeline. Each boss faces the one target the scenario gives it and walks after it
// once it is out of reach. A mistake kills by the fight's own rule, with the reason; one whose cost the fight plays
// later costs nothing at the mistake. Every helper cast goes through CastFromHelper, onto the zone's helper pool.
public sealed class TeaP2BruteJusticeAndCruiseChaser
{
    internal const string NonTankInThePunch =
        "Stood in Double Rocket Punch as a non-tank: it is a tank buster on Brute Justice's target, shared by everyone within 3 y of it";
    internal const string PunchTakenAlone =
        "Took Double Rocket Punch alone: it is shared by everyone within 3 y of Brute Justice's target, and needs both tanks in it";
    internal const string PunchWithoutMitigation =
        "Took Double Rocket Punch without enough mitigation: each tank's share needs a tank's cooldown";
    internal const string StoodWhereHeLanded =
        "Stood within 10 y of where Brute Justice landed: Super Jump lands on the player farthest from him and throws everyone else near it";

    private readonly SimWorld world;
    private readonly TeaPresses presses;
    private readonly EnemyAction eyeOfTheChakram;
    private readonly EnemyAction spinCrusher;
    private readonly List<SimEnemy> chakrams = [];
    private readonly List<TeaP2ChakramLane> chakramLanes = [];
    private readonly List<Vector3> hawkBlasterSpots = [];
    private readonly List<TeaP2Tornado> tornadoes = [];
    private readonly List<Vector3> earthMissileSpots = [];
    private readonly List<Vector3> minefieldSpots = [];

    public TeaP2BruteJusticeAndCruiseChaser(SimWorld world, TeaPresses presses)
    {
        var walk = new TeaBossWalk(P2Rules.BossWalkSpeed, P2Rules.BossStopsPastTheHitboxes, P2Rules.BossSetsOffPastTheHitboxes);
        BruteJustice = new TeaBoss(world, walk);
        CruiseChaser = new TeaBoss(world, walk);
        this.world = world;
        this.presses = presses;
        presses.Provoked += Hear;
        Nisi = new TeaP2Nisi(world);
        Compressed = new TeaP2Compressed(world, () => Played, (action, at) => CastFromHelper(TeaP2Boss.BruteJustice, action, at: at));
        HelperCast bruteJustices = (action, target, at, animationVariation) => CastFromHelper(TeaP2Boss.BruteJustice, action, target, at, animationVariation);
        Sludge = new TeaP2Sludge(world);
        Mines = new TeaP2Mines(world, presses, bruteJustices);
        Ice = new TeaP2Ice(world);
        Gaol = new TeaP2GelidGaol(world);
        Enumerations = new TeaP2Enumerations(world, bruteJustices);
        eyeOfTheChakram = Actions.EyeOfTheChakram(presses);
        spinCrusher = Actions.SpinCrusher(presses);
        BruteJusticesCone = new TeaBossCone(world, BruteJustice);
        Shield = new TeaP2PlasmaShield(world);
        autoAttacks =
        [
            new BossAutoAttacks(world, () => BruteJustice.Enemy, Actions.BruteJusticeAutoAttack, P2AutoAttack.FirstAfterTurningTargetable,
                P2AutoAttack.Every),
            new BossAutoAttacks(world, () => CruiseChaser.Enemy, Actions.CruiseChaserAutoAttack, P2AutoAttack.FirstAfterTurningTargetable,
                P2AutoAttack.Every),
        ];
    }

    private readonly BossAutoAttacks[] autoAttacks;

    public TeaBoss BruteJustice { get; }
    public TeaBoss CruiseChaser { get; }

    public TeaBoss this[TeaP2Boss boss] => boss == TeaP2Boss.BruteJustice ? BruteJustice : CruiseChaser;

    public TeaP2Nisi Nisi { get; }

    public TeaP2Compressed Compressed { get; }

    // Missile Command's ground: the sludge, the mines, the ice and the Gelid Gaol; and its Enumerations.
    public TeaP2Sludge Sludge { get; }

    public TeaP2Mines Mines { get; }

    public TeaP2Ice Ice { get; }

    public TeaP2GelidGaol Gaol { get; }

    public TeaP2Enumerations Enumerations { get; }

    // Every tornado this run has raised, in order, standing or gone.
    public IReadOnlyList<TeaP2Tornado> Tornadoes => tornadoes;

    // Brute Justice's Flarethrower, fired through it.
    public TeaBossCone BruteJusticesCone { get; }

    // Cruise Chaser's, from Limit Cut.
    public TeaP2PlasmaShield Shield { get; }

    // Both bosses have fallen: nothing decides, walks or hits from then on.
    public bool Fallen { get; private set; }

    // The run's timeline has ended before both fell: nothing decides from then on either.
    public bool Over { get; private set; }

    private bool Played => !Fallen && !Over;

    // Called as the run starts, never from an event: a strat's Run may stand them elsewhere at once, and a cast on an
    // actor spawned in its own frame plays no animation. Listed by hand: unseen, each stays hidden, untargetable and
    // off the enemy list until the fight shows it.
    public void Spawn(Placement bruteJustice, Placement cruiseChaser, bool unseen = false)
    {
        BruteJustice.Spawn(Boss(P2BNpcBaseId.BruteJustice, P2BNpcNameId.BruteJustice, TeaConstants.BNpcLayoutId.BruteJustice, bruteJustice, unseen));
        CruiseChaser.Spawn(Boss(P2BNpcBaseId.CruiseChaser, P2BNpcNameId.CruiseChaser, TeaConstants.BNpcLayoutId.CruiseChaser, cruiseChaser, unseen));
    }

    private static EnemySpawnConfig Boss(uint bnpcBaseId, uint nameId, uint layoutId, Placement placement, bool unseen) => new(
        BNpcBaseId: bnpcBaseId,
        NameId: nameId,
        Level: Level,
        Targetable: !unseen,
        EnemyList: EnemyListMode.Manual,
        Visibility: unseen ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
        Placement: placement,
        LayoutId: layoutId);

    // Where a later start has `boss`, from a strat's Run.
    public void Stand(TeaP2Boss boss, Placement at) => this[boss].Stand(at);

    // No enmity is played: Brute Justice on the main tank's seat and Cruise Chaser on the off tank's.
    public void TakeTargets()
    {
        if (world.Party.Get(PartyRole.MainTank) is { } mainTank) BruteJustice.SetTarget(mainTank);
        if (world.Party.Get(PartyRole.OffTank) is { } offTank) CruiseChaser.SetTarget(offTank);
    }

    // A Provoke on either boss gives it to whoever pressed it, P2Duration.ProvokeTakesHold after the press.
    private void Hear(TeaProvoke provoke)
    {
        BruteJustice.Hear(provoke, P2Duration.ProvokeTakesHold, () => Played);
        CruiseChaser.Hear(provoke, P2Duration.ProvokeTakesHold, () => Played);
    }

    // The helper takes the name of the boss whose attack it is, and stands on his spot unless `at` says otherwise.
    public void CastFromHelper(TeaP2Boss by, EnemyAction action, CastTarget target = default, Placement? at = null, byte animationVariation = 0)
        => this[by].Enemy?.CastFromHelper(action, target, at, animationVariation);

    // -- The arrival --
    // Cruise Chaser warps in P2Duration.CruiseChaserShowsBeforeJKick before J Kick, and Brute Justice's own J Kick, a
    // raidwide that hurts nobody, is what shows him; with it the arena's slot 7 changes, and he holds still
    // P2Duration.JKickHolds after it.
    public void JKick(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(at - P2Duration.CruiseChaserShowsBeforeJKick, () => CruiseChaser.Enemy?.PlayActionTimeline(ActionTimelineId.WarpEnd), file, line);
        At(at, () =>
        {
            BruteJustice.Enemy?.Cast(Actions.JKick);
            world.Map.AddEffect(P2MapEffect.JKick, P2MapEffect.JKickSlot);
        }, file, line);
    }

    // Both turn targetable and join the enemy list, and take their targets: from here each walks after its tank.
    public void BothTurnTargetable(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            BruteJustice.TurnTargetable();
            CruiseChaser.TurnTargetable();
            TakeTargets();
        }, file, line);

    // Cruise Chaser's raidwide, which hurts nobody, unless his Plasma Shield stood at its judgment: then everyone dies as
    // its bar ends, whatever covers them. It ends what Limit Cut lit on him (P2AnimationState.LimitCutSlot).
    public void Whirlwind(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive()) return;
            cruiseChaser.Cast(Actions.Whirlwind);
            world.Events.Add(Actions.Whirlwind.ResolvesAfter(), () =>
            {
                if (Played && Shield.Stood) world.Party.WipeAllPlayers(P2ActionId.Whirlwind, TeaP2PlasmaShield.ThePlasmaShieldStood);
            }, file, line);
            At(castAt + Actions.Whirlwind.ReleasesAfter() + P2Duration.LimitCutLookEndsAfterWhirlwind, () =>
            {
                if (Played) cruiseChaser.SetAnimationState(P2AnimationState.LimitCutSlot, P2AnimationState.Off);
            }, file, line);
        }, file, line);

    // -- The Nisi --
    // Brute Justice's bar; the four Final Decree Nisi land on the seats of `first` P2Duration.NisiLandAfterItsBar after
    // it goes out (TeaP2Nisi).
    public void JudgmentNisi(float castAt, IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> first,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            bruteJustice.Cast(Actions.JudgmentNisi);
            world.Events.Add(Actions.JudgmentNisi.ReleasesAfter() + P2Duration.NisiLandAfterItsBar, () =>
            {
                if (Played) Nisi.Land(first);
            }, file, line);
        }, file, line);

    // -- Link-up --
    // Brute Justice's bar. P2Duration.CompressedLandAfterLinkUp after it goes out, Compressed Water lands on the first
    // living seat of `waterOn` and Compressed Lightning on the first of `lightningOn` (TeaP2Compressed), and the two
    // Steam Chakrams spawn on `axis`, each facing where the first living seat of its order in `aims` stands then, or the
    // centre with nobody alive: their lanes are laid there and then, and never move.
    public void LinkUp(float castAt, IReadOnlyList<PartyRole> waterOn, IReadOnlyList<PartyRole> lightningOn, TeaP2ChakramAxis axis,
        IReadOnlyList<IReadOnlyList<PartyRole>> aims, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            bruteJustice.Cast(Actions.LinkUp);
            world.Events.Add(Actions.LinkUp.ReleasesAfter() + P2Duration.CompressedLandAfterLinkUp, () =>
            {
                if (!Played) return;
                if (FirstLiving(waterOn) is { } water) Compressed.Land(TeaP2Element.Water, water, P2Duration.FirstCompressed);
                if (FirstLiving(lightningOn) is { } lightning) Compressed.Land(TeaP2Element.Lightning, lightning, P2Duration.FirstCompressed);
                TheChakramsSpawn(axis, aims, file, line);
            }, file, line);
        }, file, line);

    private SimCharacter? FirstLiving(IEnumerable<PartyRole> seats) => seats.Select(seat => world.Party.Get(seat)).FirstOrDefault(member => member.IsAlive());

    // -- The chakrams --
    // From their spawn until they leave.
    public TeaP2ChakramAxis? ChakramAxis { get; private set; }

    public IReadOnlyList<TeaP2ChakramLane> ChakramLanes => chakramLanes;

    // Untargetable and hidden until they pop in P2Duration.ChakramPopsInAfterItSpawns later, then listed, so that the
    // enemy list shows their bars: nothing else on screen does.
    private void TheChakramsSpawn(TeaP2ChakramAxis axis, IReadOnlyList<IReadOnlyList<PartyRole>> aims, string file, int line)
    {
        ChakramAxis = axis;
        for (var k = 0; k < 2; k++)
        {
            var from = TeaConstants.Geometry.OnCompass(45f * (int)axis + 180f * k, P2Geometry.ChakramRing);
            var aimedAt = FirstLiving(aims[k])?.Position ?? Vector3.Zero;
            var through = new Vector3(aimedAt.X, 0f, aimedAt.Z);
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: P2BNpcBaseId.SteamChakram,
                    NameId: P2BNpcNameId.SteamChakram,
                    Level: Level,
                    Targetable: false,
                    EnemyList: EnemyListMode.Manual,
                    Visibility: SpawnVisibility.HiddenUntilPopIn,
                    Placement: new Placement(from, 0f).Face(through),
                    LayoutId: TeaConstants.BNpcLayoutId.SteamChakram)) is not { } chakram) continue;
            chakrams.Add(chakram);
            chakramLanes.Add(new TeaP2ChakramLane(from, through));
        }
        var spawned = chakrams.ToList();
        world.Events.Add(P2Duration.ChakramPopsInAfterItSpawns, () =>
        {
            foreach (var chakram in spawned.Where(chakram => chakram.IsActive))
            {
                chakram.ActorControl.PopIn();
                chakram.SetVisibleInEnemyList(true);
            }
        }, file, line);
    }

    // Each chakram's bar on itself, along its lane; nothing turns it. They fade P2Duration.ChakramsLeaveAfterTheirHit
    // after their hit goes out.
    public void EyeOfTheChakram(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            var casting = chakrams.Where(chakram => chakram.IsAlive()).ToList();
            foreach (var chakram in casting) chakram.Cast(eyeOfTheChakram);
            world.Events.Add(eyeOfTheChakram.ReleasesAfter() + P2Duration.ChakramsLeaveAfterTheirHit, () =>
            {
                foreach (var chakram in casting.Where(chakram => chakram.IsActive)) chakram.FadeOut();
                chakrams.Clear();
                chakramLanes.Clear();
                ChakramAxis = null;
            }, file, line);
        }, file, line);

    // -- Optical Sight and the Hawk Blasters --
    // Where everyone living stood as Optical Sight went out: a blaster each.
    public IReadOnlyList<Vector3> HawkBlasterSpots => hawkBlasterSpots;

    // Cruise Chaser's bar; as it goes out every living player's spot is read for a Hawk Blaster, on the run's clock, so
    // that a long frame round the bar's start can't bring the blasters first. UNVERIFIED: that the spots are read as it
    // goes out and not as the blasters' casts start, 0.2 s later.
    public void OpticalSight(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive()) return;
            cruiseChaser.Cast(Actions.OpticalSight);
            At(castAt + Actions.OpticalSight.ReleasesAfter(), () =>
            {
                if (!Played) return;
                hawkBlasterSpots.Clear();
                hawkBlasterSpots.AddRange(world.Party.ActiveMembers().Select(member => new Vector3(member.Position.X, 0f, member.Position.Z)));
            }, file, line);
        }, file, line);

    // A blaster on every spot read, a player who has died since included, each from a helper of Cruise Chaser's.
    public void HawkBlasters(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (!Played) return;
            foreach (var spot in hawkBlasterSpots) CastFromHelper(TeaP2Boss.CruiseChaser, Actions.HawkBlaster, spot, new Placement(spot, 0f));
        }, file, line);

    // -- Spin Crusher --
    // Where Cruise Chaser stood, and the way he faced, as its bar began.
    public Placement? SpinCrusherFiresFrom { get; private set; }

    // Cruise Chaser's bar on himself, along the facing he has as it begins: through the bar and his hold after it nothing
    // turns him.
    public void SpinCrusher(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive()) return;
            SpinCrusherFiresFrom = cruiseChaser.Placement();
            cruiseChaser.Cast(spinCrusher);
        }, file, line);

    // -- The water and the lightning --
    // Both go off at once (TeaP2Compressed), and a tornado rises P2Duration.TornadoRisesAfterTheWater after the water,
    // where its old carrier stands P2Duration.TornadoTakesItsSpotAfterTheWater after it, dead or alive; both on the run's
    // clock, which a strat's look at the tornado is on too.
    public void WaterAndLightningGoOff(float at, IReadOnlyList<PartyRole> waterMovesTo, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played || Compressed.GoOff(waterMovesTo) is not { } wentOffOn) return;
            var risesOn = wentOffOn.Position;
            At(at + P2Duration.TornadoTakesItsSpotAfterTheWater, () => risesOn = wentOffOn.Position, file, line);
            At(at + P2Duration.TornadoRisesAfterTheWater, () =>
            {
                if (Played) TornadoRises(risesOn, roseAt: at + P2Duration.TornadoRisesAfterTheWater);
            }, file, line);
        }, file, line);

    // A tornado that rose at `roseAt` on the run's clock, earlier than now for one a later start puts in place: its checks
    // and its flood are timed from the wave that raised it, whatever frame it rises in.
    public TeaP2Tornado TornadoRises(Vector3 at, float roseAt)
    {
        var tornado = new TeaP2Tornado(world, presses, new Vector3(at.X, 0f, at.Z), roseAt - P2Duration.TornadoRisesAfterTheWater);
        tornadoes.Add(tornado);
        return tornado;
    }

    // -- Missile Command --
    internal const string TheTornadoWasNotFrozen =
        "The ice did not freeze the tornado: a Liquid Rage the ice does not reach as it lands or as it grows is left standing, and floods the arena";

    // Brute Justice's bar, cast at nobody. What follows it is the fight's own timer: each attack at its own time.
    public void MissileCommand(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice.Enemy is { } bruteJustice && bruteJustice.IsAlive()) bruteJustice.Cast(Actions.MissileCommand);
        }, file, line);

    // The spots the two Earth Missiles and the two minefield circles were cast at.
    public IReadOnlyList<Vector3> EarthMissileSpots => earthMissileSpots;

    public IReadOnlyList<Vector3> MinefieldSpots => minefieldSpots;

    // P2Duration.EarthMissilesAreReadBeforeTheirCast before they are cast, the two living players farthest from Brute
    // Justice's centre are read, and as they are cast a helper casts a circle on the spot each stood on then; each leaves
    // a sludge there P2Duration.SludgeAfterItsMissile after it lands (TeaP2Sludge), on the run's clock.
    public void EarthMissiles(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOnTheTwoFarthest(Actions.EarthMissile, castAt - P2Duration.EarthMissilesAreReadBeforeTheirCast, castAt, earthMissileSpots, file, line,
            landed: spots => At(castAt + Actions.EarthMissile.ReleasesAfter() + P2Duration.SludgeAfterItsMissile, () =>
            {
                if (Played) foreach (var spot in spots) Sludge.Lay(spot);
            }, file, line));

    // The two farthest read at `readAt` into `spots`, and `action` cast from a helper on each at `castAt`; `landed` then
    // schedules what the circles leave.
    private void CastOnTheTwoFarthest(EnemyAction action, float readAt, float castAt, List<Vector3> spots, string file, int line, Action<IReadOnlyList<Vector3>> landed)
    {
        List<Vector3> read = [];
        At(readAt, () =>
        {
            if (!Played) return;
            read = TheTwoFarthestFromBruteJustice();
            spots.Clear();
            spots.AddRange(read);
        }, file, line);
        At(castAt, () =>
        {
            if (!Played) return;
            foreach (var spot in read) CastFromHelper(TeaP2Boss.BruteJustice, action, spot, new Placement(spot, 0f));
            landed(read);
        }, file, line);
    }

    private List<Vector3> TheTwoFarthestFromBruteJustice()
        => world.Party.Find.FarestN(BruteJustice.Position(), 2).Select(member => new Vector3(member.Position.X, 0f, member.Position.Z)).ToList();

    // The tank the ice marker went on.
    public SimCharacter? IceTank { get; private set; }

    // The ice marker on the seat of `iceOn` and an Enumeration marker on each seat of `enumerationOn`, those alive.
    public void TheMarkers(float at, PartyRole iceOn, IReadOnlyList<PartyRole> enumerationOn,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            if (world.Party.Get(iceOn) is { } tank && tank.IsAlive())
            {
                tank.AttachLockonVfx(P2LockonId.IceMissile);
                IceTank = tank;
            }
            Enumerations.Mark(enumerationOn);
        }, file, line);

    // The two farthest again, read P2Duration.TheMinefieldIsReadBeforeItsCast before the cast, as for the missiles; each
    // circle leaves an unseen mine on its centre as it lands (TeaP2Mines), on the run's clock.
    public void HiddenMinefield(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => CastOnTheTwoFarthest(Actions.HiddenMinefield, castAt - P2Duration.TheMinefieldIsReadBeforeItsCast, castAt, minefieldSpots, file, line,
            landed: spots => At(castAt + Actions.HiddenMinefield.ReleasesAfter(), () =>
            {
                if (Played) foreach (var spot in spots) Mines.Lay(spot);
            }, file, line));

    // The Ice Missile lands round the ice tank where it stands, if it lives, and the ice settles there (TeaP2Ice); and the
    // Enumerations resolve round their marked (TeaP2Enumerations).
    public void EnumerationsAndTheIceMissile(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            if (IceTank is { } tank && tank.IsAlive())
            {
                CastFromHelper(TeaP2Boss.BruteJustice, Actions.IceMissile, tank, tank.Placement());
                Ice.Lands(tank.Position);
            }
            Enumerations.Resolve();
        }, file, line);

    // The ice freezes the tornado standing if it reaches it: the small puddle once it has settled, within
    // P2Geometry.SmallIceFreezesWithin of its centre, and the grown one once it has grown, within
    // P2Geometry.GrownIceFreezesWithin. The Gelid Gaol stands on the tornado's centre, the tornado checks no more and
    // leaves P2Duration.FrozenTornadoLeavesAfter later. One still unfrozen after the grown puddle's check is left standing:
    // it checks on, and floods the arena P2Duration.TornadoFloodsAfterItsWave after its wave (TeaP2Tornado).
    public void TheSmallIceFreezes(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played && Ice.SmallStands) FreezeIfTheIceReaches(P2Geometry.SmallIceFreezesWithin, at, file, line);
        }, file, line);

    // The grown puddle on the small one's centre; it leaves on its own only with `leavesInThisRun`.
    public void TheIceGrows(float at, bool leavesInThisRun, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) Ice.Grows(leavesInThisRun);
        }, file, line);

    public void TheGrownIceFreezes(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (!Played) return;
            if (Ice.GrownStands) FreezeIfTheIceReaches(P2Geometry.GrownIceFreezesWithin, at, file, line);
            if (TheTornadoStanding is { Frozen: false } unfrozen) unfrozen.LeftStanding(TheTornadoWasNotFrozen);
        }, file, line);

    private TeaP2Tornado? TheTornadoStanding => tornadoes.FirstOrDefault(tornado => !tornado.Gone);

    private void FreezeIfTheIceReaches(float within, float at, string file, int line)
    {
        if (TheTornadoStanding is not { Frozen: false } tornado || !Ice.Reaches(tornado.Centre, within)) return;
        Gaol.Stand(tornado.Centre);
        tornado.Freeze();
        At(at + P2Duration.FrozenTornadoLeavesAfter, tornado.Leave, file, line);
    }

    // Whatever mine is still live goes off as Shrapnel, and everyone dies (TeaP2Mines).
    public void TheMinesThatAreLeftGoOff(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) Mines.SetOffWhatIsLeft();
        }, file, line);

    // -- Photon --
    // Cruise Chaser's bar, then a hit from a helper on each living seat of `seats`, P2Duration.PhotonHitsAfterItsBar
    // after it goes out; he holds still for P2Duration.CruiseChaserHolds after it. It hurts nobody. UNVERIFIED: that
    // Photon 2's "tanks" are the two tank seats, not whoever holds the bosses.
    public void Photon(float castAt, IReadOnlyList<PartyRole> seats, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive()) return;
            cruiseChaser.Cast(Actions.Photon);
            world.Events.Add(Actions.Photon.ReleasesAfter() + P2Duration.PhotonHitsAfterItsBar, () =>
            {
                if (!Played || CruiseChaser.Enemy is not { } from) return;
                foreach (var member in seats.Select(seat => world.Party.Get(seat)).Where(member => member.IsAlive()).ToList())
                    CastFromHelper(TeaP2Boss.CruiseChaser, Actions.PhotonHit, member, from.Placement());
            }, file, line);
        }, file, line);

    // -- Double Rocket Punch --
    // Brute Justice's tank buster at his target, shared by everyone within the sheet's 3 y of where that target stands
    // as the bar ends. Each there dies of the first rule it breaks: a non-tank seat; fewer than
    // P2Rules.DoubleRocketPunchNeeds in it; a human tank on a tank's job short of P2Rules.DoubleRocketPunchMitigation. A
    // tank's invulnerability takes it through all three. With its target dead by then it decides nothing: its hit still
    // shows round where that target fell, and kills nobody. UNVERIFIED: that a non-tank in it dies, and that it kills
    // nobody once its target has died.
    public void DoubleRocketPunch(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice is not { Enemy: { } bruteJustice, Target: { } target } || !bruteJustice.IsAlive() || !target.IsAlive()) return;
            bruteJustice.Cast(Actions.DoubleRocketPunch, target);
            world.Events.Add(Actions.DoubleRocketPunch.ResolvesAfter(), () => ThePunchLandsOn(target), file, line);
        }, file, line);

    private void ThePunchLandsOn(SimCharacter target)
    {
        presses.CatchUp();
        if (!Played || !target.IsAlive()) return;
        var verdicts = new Verdicts();
        TeaTankShare.Judge(new TeaTankShareRule(P2ActionId.DoubleRocketPunch, SheetRange(P2ActionId.DoubleRocketPunch),
            P2Rules.DoubleRocketPunchNeeds, P2Rules.DoubleRocketPunchMitigation,
            NonTankInThePunch, PunchTakenAlone, PunchWithoutMitigation), target.Position, world.Party, verdicts);
        verdicts.Deal();
    }

    // -- Super Jump --
    // The player Brute Justice picked as the bar ended, or the one he landed on if that one died first.
    public SimCharacter? SuperJumpsTarget { get; private set; }

    public Vector3? BruteJusticeLandedOn { get; private set; }

    // From its bar on he keeps his spot and facing whatever his tank does, until both fall. As the bar ends he picks the
    // player farthest from him, and P2Duration.SuperJumpLandsAfterItsBar after it goes out he lands where that player
    // stands then, or where the farthest living one does: everyone else within the sheet's 10 y of it dies, a tank under
    // its invulnerability too. The death stands in for the fight's throw, by a distance nobody gives: an invulnerability
    // stops no throw, and an anti-knockback, which does stop it, saves nobody here either. UNVERIFIED: when the pick is
    // read, that he lands where the player stands as he lands, and that the others near it die.
    public void SuperJump(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            BruteJustice.KeepItsFacing();
            bruteJustice.Cast(Actions.SuperJump);
            var landsAfter = Actions.SuperJump.ReleasesAfter() + P2Duration.SuperJumpLandsAfterItsBar;
            world.Events.Add(Actions.SuperJump.ResolvesAfter(), () =>
            {
                if (Played) SuperJumpsTarget = world.Party.Find.Farest(BruteJustice.Position());
            }, file, line);
            world.Events.Add(landsAfter - P2Duration.BruteJusticeTurnsAhead, () =>
            {
                if (Played) TurnBruteJusticeTo(WhomHeLandsOn()?.Position);
            }, file, line);
            world.Events.Add(landsAfter, Land, file, line);
        }, file, line);

    private SimCharacter? WhomHeLandsOn()
        => SuperJumpsTarget is { } picked && picked.IsAlive() ? picked : world.Party.Find.Farest(BruteJustice.Position());

    // Cast from where he still stands, so the client's action carries both ends of the leap, and turned down it.
    private void Land()
    {
        if (!Played || BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive() || WhomHeLandsOn() is not { } target) return;
        SuperJumpsTarget = target;
        var spot = target.Position;
        TurnBruteJusticeTo(spot);
        bruteJustice.Cast(Actions.SuperJumpLanding, spot);
        var reach = SheetRange(P2ActionId.SuperJumpLanding);
        var verdicts = new Verdicts();
        foreach (var member in world.Party.ActiveMembers().Where(member => !ReferenceEquals(member, target)).ToList())
            if (TeaParty.Apart(member.Position, spot) <= reach)
                verdicts.Kill(member, P2ActionId.SuperJumpLanding, StoodWhereHeLanded);
        verdicts.Deal();
        BruteJustice.Stand(new Placement(spot, bruteJustice.Rotation));
        BruteJusticeLandedOn = spot;
    }

    // -- Apocalyptic Ray --
    // Where the ray fires from and the one way all its hits go: Brute Justice's spot, turned as it starts.
    public Placement? RayFiresFrom { get; private set; }

    // He turns to the living player farthest from him and starts it, its direction set then, and each of its
    // P2Rules.ApocalypticRayHits hits decides who stands in it as it goes out. With nobody else alive it goes the way he
    // faces.
    public void ApocalypticRay(float startsAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        At(startsAt - P2Duration.BruteJusticeTurnsAhead, () =>
        {
            if (Played) TurnBruteJusticeTo(TheRaysMark()?.Position);
        }, file, line);
        At(startsAt, () =>
        {
            if (!Played || BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            TurnBruteJusticeTo(TheRaysMark()?.Position);
            var from = bruteJustice.Placement();
            RayFiresFrom = from;
            bruteJustice.Cast(Actions.ApocalypticRay);
            for (var hit = 0; hit < P2Rules.ApocalypticRayHits; hit++)
                world.Events.Add(P2Duration.ApocalypticRayFirstHitAfterItStarts + hit * P2Duration.ApocalypticRayHitEvery, () =>
                {
                    if (Played) CastFromHelper(TeaP2Boss.BruteJustice, Actions.ApocalypticRayHit, at: from);
                }, file, line);
        }, file, line);
    }

    private SimCharacter? TheRaysMark() => world.Party.Find.Farest(BruteJustice.Position());

    // For his model, which shows a turn a flush late: a cast's release plays along the model's facing.
    private void TurnBruteJusticeTo(Vector3? at)
    {
        if (at is not { } spot || BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
        if (TeaParty.Apart(bruteJustice.Position, spot) < 0.01f) return;
        bruteJustice.SetPosition(bruteJustice.Placement().Face(spot));
    }

    // -- Verdict --
    // Brute Justice's bar, cast at nobody; P2Duration.FinalJudgmentAfterVerdict after it goes out each living seat
    // takes its Final Judgment (TeaP2Nisi.Judge), on the run's clock, which the strat's look and the player's line read.
    public void Verdict(float castAt, IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            bruteJustice.Cast(Actions.Verdict);
            At(castAt + Actions.Verdict.ReleasesAfter() + P2Duration.FinalJudgmentAfterVerdict, () =>
            {
                if (Played) Nisi.Judge(judgments);
            }, file, line);
        }, file, line);

    // -- Limit Cut and the Plasma Shield --
    // Cruise Chaser's bar, cast at nobody: the facing he has as it begins is the shield's. He holds still through it and
    // on into Whirlwind's bar, gains Invincibility P2Duration.InvincibleAfterLimitCut after it goes out, and his shield
    // stands P2Duration.PlasmaShieldAfterLimitCut after it (TeaP2PlasmaShield).
    public void LimitCut(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive()) return;
            Shield.KeepTheFacing(cruiseChaser.Placement());
            cruiseChaser.Cast(Actions.LimitCut);
            var releasedAt = castAt + Actions.LimitCut.ReleasesAfter();
            At(releasedAt + P2Duration.InvincibleAfterLimitCut, () =>
            {
                if (!Played || !cruiseChaser.IsAlive()) return;
                cruiseChaser.AddStatus(P2StatusId.Invincibility);
                cruiseChaser.SetAnimationState(P2AnimationState.LimitCutSlot, P2AnimationState.On);
            }, file, line);
            At(releasedAt + P2Duration.PlasmaShieldAfterLimitCut, () =>
            {
                if (Played) Shield.Raise(cruiseChaser);
            }, file, line);
        }, file, line);

    // The moment the fight's invincibility ends, when the party breaks the shield: no damage is played, so the shield is
    // judged by who stands in front of it then.
    public void ThePlasmaShieldIsJudged(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played) Shield.Judge(CruiseChaser.Enemy);
        }, file, line);

    // -- Flarethrower --
    internal const string TheTornadoWasNotBurnt =
        "Flarethrower did not burn the tornado: a Liquid Rage its cone does not reach is left standing, and floods the arena";

    // The living player closest to Brute Justice as its bar ended, or the closest living one if that one has died since.
    public SimCharacter? FlarethrowerPick { get; private set; }

    // The cone as it went out.
    public TeaBossConeShot? FlarethrowerShot { get; private set; }

    // Brute Justice's bar, cast at nobody. As it ends he picks the closest living player, his target or not, and
    // P2Duration.FlarethrowerConeAfterItsBar after it goes out he fires the cone toward where that player stands then,
    // turned to it P2Duration.BruteJusticeTurnsAhead before for his model. Every tornado still checking whose hitbox the
    // cone reaches is burnt: it checks no more, and leaves P2Duration.BurntTornadoLeavesAfter later. One it does not
    // reach is left standing: it checks on, and floods the arena P2Duration.TornadoFloodsAfterItsWave after its wave
    // (TeaP2Tornado). With nobody alive no cone goes out. UNVERIFIED: that a tornado is burnt by its hitbox.
    public void Flarethrower(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            bruteJustice.Cast(Actions.Flarethrower);
            At(castAt + Actions.Flarethrower.ResolvesAfter(), () =>
            {
                if (Played) FlarethrowerPick = BruteJusticesCone.Closest();
            }, file, line);
            var goesOutAt = castAt + Actions.Flarethrower.ReleasesAfter() + P2Duration.FlarethrowerConeAfterItsBar;
            At(goesOutAt - P2Duration.BruteJusticeTurnsAhead, () =>
            {
                if (Played) TurnBruteJusticeTo(WhomTheConeGoesAt()?.Position);
            }, file, line);
            At(goesOutAt, () => TheConeGoesOut(goesOutAt, file, line), file, line);
        }, file, line);

    private SimCharacter? WhomTheConeGoesAt() => FlarethrowerPick is { } pick && pick.IsAlive() ? pick : BruteJusticesCone.Closest();

    private void TheConeGoesOut(float at, string file, int line)
    {
        if (!Played || WhomTheConeGoesAt() is not { } target || BruteJusticesCone.Fire(Actions.FlarethrowerCone, target.Position) is not { } shot) return;
        FlarethrowerShot = shot;
        foreach (var tornado in tornadoes.Where(tornado => !tornado.Gone && !tornado.Frozen).ToList())
        {
            if (!shot.Reaches(tornado.Centre, P2Geometry.TornadoHitbox))
            {
                tornado.LeftStanding(TheTornadoWasNotBurnt);
                continue;
            }
            tornado.Freeze();
            At(at + P2Duration.BurntTornadoLeavesAfter, tornado.Leave, file, line);
        }
    }

    // -- Propeller Wind --
    // Cruise Chaser's bar, cast at nobody from where he stands; he holds still through it and P2Duration.CruiseChaserHolds
    // after it. As it ends, every living player he can see from there dies, short of a tank's invulnerability: only the
    // Gelid Gaol hides anyone (TeaP2GelidGaol.HiddenFrom). It shows no hit on anyone. P2Duration.GelidGaolFadesAfterTheWind
    // after it goes off the gaol fades, and every tornado still standing with it, whatever Gavel finds. UNVERIFIED: that it
    // kills whom he sees; nobody he could see was ever caught by it.
    public void PropellerWind(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive()) return;
            cruiseChaser.Cast(Actions.PropellerWind);
            world.Events.Add(Actions.PropellerWind.ResolvesAfter(), () => TheWindFindsWhomHeSees(cruiseChaser), file, line);
            At(castAt + Actions.PropellerWind.ReleasesAfter() + P2Duration.GelidGaolFadesAfterTheWind, TheGaolAndTheTornadoesLeave, file, line);
        }, file, line);

    private void TheWindFindsWhomHeSees(SimEnemy cruiseChaser)
    {
        presses.CatchUp();
        if (!Played || !cruiseChaser.IsAlive()) return;
        var verdicts = new Verdicts();
        foreach (var member in world.Party.ActiveMembers().Where(member => !TeaParty.Invulnerable(member)).ToList())
            if (!Gaol.HiddenFrom(cruiseChaser.Position, member.Position))
                verdicts.Kill(member, P2ActionId.PropellerWind, TeaP2GelidGaol.SeenByCruiseChaser);
        verdicts.Deal();
    }

    private void TheGaolAndTheTornadoesLeave()
    {
        if (!Played) return;
        Gaol.Leave();
        foreach (var tornado in tornadoes.Where(tornado => !tornado.Gone)) tornado.Leave();
    }

    // -- Gavel --
    // Brute Justice's bar, a raidwide that hurts nobody. As it ends, a living player that does not carry the Nisi its
    // Final Judgment names kills everyone, each death dealt as Final Sentence, whatever covers them: so every colour lost
    // earlier in the fight is paid for here, unless every seat judged that colour has died too. Either way, on the run's
    // clock P2Duration.GavelClearsAfter after it goes out, every Nisi, Final Judgment, Penalty III, compressed debuff and
    // Resistance Down is taken off: a run under godmode goes on past the wipe, and carries nothing further. Until then the
    // Nisi still pass and clash. UNVERIFIED: that a player without its colour wipes the party, never seen.
    public void Gavel(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(castAt, () =>
        {
            if (BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()) return;
            bruteJustice.Cast(Actions.Gavel);
            At(castAt + Actions.Gavel.ReleasesAfter() + P2Duration.GavelClearsAfter, TheClearing, file, line);
            world.Events.Add(Actions.Gavel.ResolvesAfter(), () =>
            {
                if (!Played) return;
                if (world.Party.ActiveMembers().Any(Nisi.MissesItsJudgment))
                {
                    At(castAt + P2Duration.FinalJudgmentAfterGavelsCast, () => BruteJusticeSays(P2BattleTalkId.FinalJudgmentFailed), file, line);
                    world.Party.WipeAllPlayers(P2ActionId.FinalSentenceInstant, TeaP2Nisi.NotHeldAsJudged);
                    return;
                }
                BruteJusticeSays(castAt + P2Duration.FinalJudgmentAfterGavelsCast, P2BattleTalkId.FinalJudgmentPassed, file, line);
            }, file, line);
        }, file, line);

    // Nothing is carried from here on, so a death sets off nothing.
    private void TheClearing()
    {
        if (!Played) return;
        Nisi.Clear();
        Compressed.Clear();
    }

    // -- The end --
    // Both are brought down on the timeline, which ends the run: no hit goes out and nothing is decided from here on. A
    // death a hit dealt before the fall still comes, its damage delay after the hit. Neither dies in the fight: each
    // turns untargetable and they leap away before the next phase, played as both leaving at once (UNVERIFIED when they
    // leave).
    public void BothFall(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            Fallen = true;
            foreach (var boss in new[] { BruteJustice, CruiseChaser })
            {
                boss.Position();
                boss.Leave();
            }
        }, file, line);

    // Where the run's timeline ends before both fall, with the next part not played: nothing walks or decides from then
    // on, so a run of a part alone reports its result once its last events have gone.
    public void EndsHere(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () => Over = true, file, line);

    // From the scenario's Tick.
    public void Tick()
    {
        presses.Tick();
        BruteJustice.Position();
        CruiseChaser.Position();
        if (!Played) return;
        BruteJustice.Tick();
        CruiseChaser.Tick();
        foreach (var swings in autoAttacks) swings.Tick();
        foreach (var tornado in tornadoes) tornado.Tick();
        Sludge.Tick();
        Ice.Tick();
        Mines.Tick();
        Nisi.Tick();
        Compressed.Tick();
    }

    private static float SheetRange(uint actionId) => Natives.Data.Action(actionId)?.EffectRange ?? 0f;

    public void BruteJusticeSays(float at, uint textId, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () => { if (Played) BruteJusticeSays(textId); }, file, line);

    private void BruteJusticeSays(uint textId)
        => world.Map.BattleTalk(P2BNpcNameId.BruteJustice, textId, P2BattleTalkId.DurationMs, BruteJustice.Enemy?.EntityId ?? 0u);

    // On the run's clock, whenever it is called.
    internal void At(float time, Action action, string file, int line)
        => world.Events.FromRunStart(() =>
        {
            world.Events.Add(time, action, file, line);
            return true;
        });
}
