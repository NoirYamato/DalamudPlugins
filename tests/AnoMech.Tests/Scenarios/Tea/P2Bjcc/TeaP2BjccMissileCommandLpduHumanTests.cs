using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Human = AnoMech.Tests.TeaP2BjccHuman;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Missile Command part with the player's seat a human from the first frame (TeaP2BjccHuman has how it plays), from a
// start there, everyone where the first water left them, to the part's end at 22.9: the baits, the step north, the
// stacks, the ice, Enumeration, the mines, the second pass and the splits to the second water and lightning.
//
// At either pace and up to half a second late, on its spots or a yalm off them toward a rule's edge, nobody may die and
// the four colours must end on the group the first Nisi landed on, one on each; nor where a seat plays the part another
// way the rules allow, where the bots' pass rule repairs its mistake, and where it walks straight through the bots,
// which the planner's watch must step aside for. A mistake whose cost the fight plays later costs nobody in this part, and
// nothing is said of it: each is its own test, which reads what it left at the part's end. A mistake that kills is its own
// test too, saying who dies of what, scripted a yalm or more inside the rule it shows.
public class TeaP2BjccMissileCommandLpduHumanTests
{
    // Each run plays the bosses' rest of the next axis by turns, and a tank seat the ice on itself and on the other tank by
    // turns; the Nisi's group, the debuffs, the other tank's ice and the Enumeration pair are the seed's, each case's
    // seeds its own. HumanSeeds asks for more, as SunnySeeds does for the soak.
    private const int UsualSeeds = 4;
    private static int SeedCount => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static readonly float[] ReactionTimes = [0f, 0.25f, 0.5f];
    private static readonly TeaP2HumanPace[] Paces = Enum.GetValues<TeaP2HumanPace>();
    private static readonly TeaP2ChakramAxis[] Axes = Enum.GetValues<TeaP2ChakramAxis>();
    private static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    private static readonly PartyRole[] DamageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static readonly Stage ThePart = new() { First = MissileCommand, Last = MissileCommand };

    // A tornado left standing floods the arena only after the part's end, in the Verdict part's first second.
    private static readonly Stage OnIntoTheVerdict = new() { First = MissileCommand, Last = TeaP2BjccPart.Verdict };

    private const float TornadoReach = 7.6f, AMissileReaches = 5f, AnEnumerationReaches = 5f, TheIceMissileReaches = 6f, AMinesTriggerReaches = 5f, AMinesBlastReaches = 8f,
        TheSludgeHolds = 5f, Rim = 20f;
    private const float MissilesDecidedAt = 8.86f, MinefieldDecidedAt = 10.87f, EnumerationAt = 13.2f, IceMissileKillsAt = 14.2f, SmallIceKillsAt = 16.0f,
        GrownIceKillsAt = 20.0f, CopiesRunOutAt = 19.7f, MinesLeftAt = 20.2f, FloodAt = 23.43f, ThePartEndsAt = 22.9f;
    // The main tank walking to ice 6.6 y from the tornado comes into its reach at 10.55, is tethered at once, and its
    // Drainage goes out 0.3 s on; a dead carrier's Punishing, a few frames after its death.
    private const float TheMainTankIsDrainedAt = 10.85f, APunishingFollowsItsCarrierBy = 0.1f;

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    // The runs of one case: each its index, a seed and the axis its turn gives.
    private static IEnumerable<(int Index, int Seed, TeaP2ChakramAxis Axis)> Runs(IReadOnlyList<TeaP2ChakramAxis>? axes = null)
    {
        axes ??= Axes;
        var salt = Salt(TestContext.CurrentContext.Test.FullName);
        return Enumerable.Range(0, SeedCount).Select(i => (i, 17 * (i + 1) + salt, axes[i % axes.Count]));
    }

    // A case's own offset to its seeds, the same on every machine.
    private static int Salt(string name)
    {
        var hash = 2166136261u;
        foreach (var c in name) hash = (hash ^ c) * 16777619u;
        return (int)(hash % 1000003u) * 1000;
    }

    // A tank seat's ice: on itself, then on the other tank, by turns; any other seat's the seed's.
    private static PartyRole? IceFor(PartyRole seat, int run) => seat.IsTank() ? run % 2 == 0 ? seat : seat == MainTank ? OffTank : MainTank : null;

    // One run of the part, or of `stage`, on `axis` with the ice on `iceOn`, its other rolls the seed's but for what `pin`
    // sets.
    private static (ScenarioRun Run, Human Human) Play(TeaP2BjccHumanPlay play, int seed, TeaP2ChakramAxis axis, PartyRole? iceOn, Action<TeaP2BjccStateOverrides>? pin = null,
        bool mayLose = false, Action<ScenarioProbe>? probe = null, bool? resolved = null, Action<Configuration>? configure = null, Stage? stage = null)
        => Human.Play(play, seed, mayLose, probe, resolved: resolved, configure: configure, stage: stage ?? ThePart, pin: o =>
        {
            o.Chakrams = axis;
            o.ChakramAims = null;
            o.FirstNisi = null;
            o.FirstWater = null;
            o.FirstLightning = null;
            o.FirstWaterMovesTo = null;
            o.IceTank = iceOn;
            o.EnumerationPair = null;
            pin?.Invoke(o);
        });

    // The rolls a loss case pins, so that no wipe makes its count hang on the seed: the first water on H2, the second on
    // R2, the first lightning on R1; the first Nisi on the supports or the damage dealers, the ice and the Enumeration pair.
    private static Action<TeaP2BjccStateOverrides> Pinned(bool nisiOnTheSupports, PartyRole iceOn, (PartyRole, PartyRole)? pair = null) => o =>
    {
        o.NisiStartOn = nisiOnTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers;
        o.FirstWater = ShieldHealer;
        o.FirstWaterMovesTo = Stage.Order(CasterDps);
        o.FirstLightning = PhysRangedDps;
        o.IceTank = iceOn;
        o.EnumerationPair = pair ?? (MeleeDpsB, CasterDps);
    };

    // -- Playing the strat --

    private static IEnumerable<TestCaseData> EverySeatEitherPaceAnyReaction()
        => from seat in PerRole.All
           from pace in Paces
           from late in ReactionTimes
           from stance in Enum.GetValues<TeaP2HumanStance>()
           where stance == TeaP2HumanStance.OnItsSpot || (pace == TeaP2HumanPace.Walking && late != 0.25f)
           select new TestCaseData(seat, pace, late, stance).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late, {stance})");

    // A yalm toward a rule's edge leaves: the baiters 4 y or more of their lead over the third farthest from Brute Justice;
    // a short step 0.5 y past its own missile's 5 and its mine 0.5 y past the sludge's; the off tank's short wait west 0.5 y
    // past its minefield's 5 and its own mine's; the ice tank 0.2 y past the tornado's reach from its first check, the small
    // puddle's freeze 2.2 y inside its reach; a stack's seat 0.8 y inside its circle, the left healer 0.34 y past the
    // tornado's reach; R1 on its wait 1.0 y past the nearer mine's 8 and 0.5 y past the off tank's look; the first water's
    // healer 3.3 y from the main tank; every end spot 2.3 y or more from a seat of another colour.
    [TestCaseSource(nameof(EverySeatEitherPaceAnyReaction))]
    public void AHumanPlayingTheStratIsNeverCaught(PartyRole seat, TeaP2HumanPace pace, float late, TeaP2HumanStance stance)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, pace, late) { Stance = stance });

    public enum NotAskedForACooldown { OnAnotherJob, WithTheSettingOff, WithTheModuleOff }

    // The off tank presses nothing for the mines: a mine asks no cooldown of a tank seat's human on another job, nor with
    // "Require tank mitigation" or "Resolve your own actions" off.
    [Test]
    public void AHumanOffTankThatPressesNothingIsAskedNoCooldownOnAnotherJobOrWithTheSettingOrTheModuleOff([Values] NotAskedForACooldown why)
        => NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0.25f)
            {
                Presses = TeaP2HumanPresses.Never,
                Job = why == NotAskedForACooldown.OnAnotherJob ? JobId.Machinist : null,
            }, resolved: why != NotAskedForACooldown.WithTheModuleOff,
            configure: why == NotAskedForACooldown.WithTheSettingOff ? config => config.EnableTankMitigation = false : null);

    // On its seat's own job it presses Rampart half a second before it comes within 5 y of its first mine, and lives
    // through both.
    [Test]
    public void AHumanOffTankOnATanksJobPressesRampartBeforeItsFirstMineAndLivesThroughBoth()
    {
        var spent = new List<int>();
        NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f), probe: p =>
        {
            if (p.Crossed(ThePartEndsAt - 0.05f)) spent.Add(Stage.Fight(p).Mines.Laid.Count(mine => mine.WentOffAt is not null));
        });
        Assert.That(spent, Is.All.EqualTo(2), "mines gone off");
    }

    // With the main tank's ice it sets off for the mines 1 to 2.5 s after the bot would, as Enumeration goes off: R1's bot
    // leaves its wait only once the second has gone off, and they pass before the first-pass copies run out.
    [Test]
    public void AHumanOffTankUpToTwoAndAHalfSecondsLateThroughTheMinesHasR1sBotPassInTime([Values(1f, 2f, 2.5f)] float late)
    {
        var shared = new List<float>();
        var thisRun = float.NaN;
        NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { SetsOffForTheMinesLateBy = late }, pin: o => o.IceTank = MainTank, probe: p =>
        {
            if (float.IsNaN(thisRun) && TheyShareAColour(p, OffTank, PhysRangedDps) && p.Time > EnumerationAt) thisRun = p.Time;
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            shared.Add(thisRun);
            thisRun = float.NaN;
        });
        TestContext.Out.WriteLine($"the off tank and R1 shared a colour by {F(shared.Max())} at the latest");
        Assert.That(shared, Is.All.LessThan(CopiesRunOutAt), "the off tank and R1 share a colour before the copies run out");
    }

    // With its own ice it sets off for the mines a second after the bot would: it is out of the small ice before it holds
    // a player, at 16.0, and R1's bot passes with it in time.
    [Test]
    public void AHumanOffTankWithItsIceASecondLateThroughTheMinesIsOutOfTheSmallIceInTime()
        => NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { SetsOffForTheMinesLateBy = 1f }, pin: o => o.IceTank = OffTank);

    // With the main tank's ice it walks into both mines as soon as they lie, before Enumeration, as players often do.
    [Test]
    public void AHumanOffTankThatSetsOffBothMinesAsSoonAsTheyLieIsNeverCaught()
        => NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { SetsOffForTheMinesAsTheyLie = true }, pin: o => o.IceTank = MainTank);

    private static IEnumerable<TestCaseData> EveryStartOfR1sWithEitherIceTank()
        => from pair in new[] { (MeleeDpsB, CasterDps), (MeleeDpsA, PhysRangedDps), (MeleeDpsA, MeleeDpsB), (PhysRangedDps, CasterDps) }
           from ice in new[] { MainTank, OffTank }
           select new TestCaseData(pair.Item1, pair.Item2, ice).SetName($"{{m}}(Enumeration on {pair.Item1} and {pair.Item2}, the ice on {ice})");

    // R1 walks onto the off tank as Enumeration goes off, before the mines have gone off, keeping 5.5 y from a live mine but
    // not 8.5, and once its colour is on both goes to its slot: the off tank's bot holds 5.5 y out of each mine while R1
    // stands within 8.5 y of it and sets both off by the 20.2 Shrapnel.
    [TestCaseSource(nameof(EveryStartOfR1sWithEitherIceTank))]
    public void AHumanR1ThatComesOntoTheOffTankBeforeTheMinesIsNeverCaught(PartyRole first, PartyRole second, PartyRole ice)
    {
        var (copied, spent) = (new List<float>(), new List<float>());
        var (copiedAt, lastAt) = (float.NaN, float.NaN);
        NobodyDies(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { ComesOntoTheOffTankBeforeTheMines = true }, pin: o =>
        {
            o.IceTank = ice;
            o.EnumerationPair = (first, second);
        }, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (float.IsNaN(copiedAt) && p.Time > EnumerationAt && TheyShareAColour(p, OffTank, PhysRangedDps)) copiedAt = p.Time;
            if (float.IsNaN(lastAt) && fight.Mines.Laid.Count == 2 && !fight.Mines.AnyLive) lastAt = fight.Mines.Laid.Max(mine => mine.WentOffAt!.Value);
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            (copied, spent) = ([.. copied, copiedAt], [.. spent, lastAt]);
            (copiedAt, lastAt) = (float.NaN, float.NaN);
        });
        TestContext.Out.WriteLine($"R1 copied by {F(copied.Max())}, both mines gone by {F(spent.Max())} at the latest");
        Assert.Multiple(() =>
        {
            Assert.That(copied, Is.All.LessThan(CopiesRunOutAt), "R1 and the off tank share a colour before the copies run out");
            Assert.That(spent, Is.All.LessThan(MinesLeftAt), "both mines gone before the Shrapnel");
        });
    }

    // A support wanders 4 y toward the middle once Enumeration has gone off: its partner's bot follows it and passes.
    [Test]
    public void ASupportThatWandersOnceEnumerationHasGoneOffHasItsPartnersBotFollowAndPass([Values(MainTank, RegenHealer, ShieldHealer)] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { WandersOnceEnumerationHasGoneOff = true },
            pin: o => o.IceTank = seat == MainTank ? OffTank : null);

    // M2 or R2 walks onto its healer at 9.0, in their stack before Enumeration, and stays beside it: the pass is legal from
    // 55.5 on J Kick's clock, and its copy, made as it reaches the healer, has about 22.5 s left at the part's end. With the
    // Enumeration on M1 and R1 the two are beside the healer, not on the stack's centre.
    [Test]
    public void ADamageDealerThatPassesWithItsHealerInTheStackBeforeEnumerationIsNeverCaught([Values(MeleeDpsB, CasterDps)] PartyRole seat)
    {
        var left = new List<float>();
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { SecondPassAt = 9.0f }, pin: o => o.EnumerationPair = (MeleeDpsA, PhysRangedDps), probe: p =>
        {
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            var nisi = Stage.Fight(p).Nisi;
            left.Add(MathF.Max(nisi.SecondsLeft(p.Member(seat)!), nisi.SecondsLeft(p.Member(TeaP2BjccPlan.PassPartner(seat))!)));
        });
        Assert.That(left, Is.All.InRange(22.0f, 23.0f), "its pair's copy's seconds at the part's end");
    }

    // The main tank holds Brute Justice 4 y east along the north wall from the start: the first water's healer's bot
    // stands 4.3 y west of it, its east side lying within 9 y of B.
    [Test]
    public void AHumanMainTankFourYalmsEastAlongTheWallHasTheFirstWatersHealerWestOfIt()
    {
        var spot = Stage.NorthWall + new Vector2(4f, 0f);
        var beside = new List<float>();
        NobodyDies(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { MainTankHoldsBruteJusticeAt = spot }, pin: o => o.IceTank = OffTank, probe: p =>
        {
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            var healer = new[] { RegenHealer, ShieldHealer }.Single(each => Stage.Fight(p).Compressed.HasResistanceDown(p.Member(each)!, TeaP2Element.Water));
            beside.Add(Vector2.Distance(Flat(p.Member(healer)!.Position), Flat(p.Member(MainTank)!.Position) - new Vector2(4.3f, 0f)));
        });
        Assert.That(beside, Is.All.LessThan(0.45f), "the first water's healer from 4.3 y west of the main tank");
    }

    // With the ice it comes back to the wall 4 y west of A, or 4 y east: M1's bot waits by A until it has stood still 0.5 s
    // there, or until 16.0 when it is still on its way then (from the east), then passes where it stands. West of A it
    // stands just outside where the ice will grow, and M1's bot comes within that to pass before it grows.
    [Test]
    public void AHumanMainTankBackWithTheIceBesideASpotHasM1sBotPassWhereItStands([Values(-4f, 4f)] float along)
    {
        var spot = Stage.NorthWall + new Vector2(along, 0f);
        var waits = new List<(float Reached, float Left, float Still)>();
        var shared = new List<float>();
        var (reachedAt, leftAt, stillAt, sharedAt) = (float.NaN, float.NaN, float.NaN, float.NaN);
        NobodyDies(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { MainTankComesBackWithTheIceTo = spot },
            pin: o => o.IceTank = MainTank, probe: p =>
            {
                var onItsWait = Vector2.Distance(Flat(p.Member(MeleeDpsA)!.Position), Stage.MeleeOnesWait) <= 0.45f;
                if (float.IsNaN(reachedAt) && p.Time > EnumerationAt && onItsWait) reachedAt = p.Time;
                if (!float.IsNaN(reachedAt) && float.IsNaN(leftAt) && !onItsWait) leftAt = p.Time;
                if (float.IsNaN(stillAt) && p.Time > EnumerationAt && Vector2.Distance(Flat(p.Member(MainTank)!.Position), spot) < 0.05f) stillAt = p.Time;
                if (float.IsNaN(sharedAt) && p.Time > EnumerationAt && TheyShareAColour(p, MainTank, MeleeDpsA)) sharedAt = p.Time;
                if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
                (waits, shared) = ([.. waits, (reachedAt, leftAt, stillAt)], [.. shared, sharedAt]);
                (reachedAt, leftAt, stillAt, sharedAt) = (float.NaN, float.NaN, float.NaN, float.NaN);
            });
        TestContext.Out.WriteLine($"M1 on its wait, off it, the main tank still: {string.Join("; ", waits.Select(wait => $"{F(wait.Reached)}, {F(wait.Left)}, {F(wait.Still)}"))}");
        Assert.Multiple(() =>
        {
            Assert.That(waits.Select(wait => wait.Reached), Is.All.Not.NaN, "M1 reached its wait");
            Assert.That(waits.Select(wait => wait.Left - MathF.Min(wait.Still + MainTanksStillnessIsReadAfter, AnIcedMainTankHasSettledAtTheLatest)), Is.All.GreaterThanOrEqualTo(0f),
                "and left it only once the main tank had stood still at the wall, or from 16.0");
            Assert.That(shared, Is.All.LessThan(CopiesRunOutAt), "and passed with the main tank");
        });
    }

    // The strat reads an iced main tank as settled once it has stood still 0.5 s, at its looks every 0.25 s, or from 16.0.
    private const float MainTanksStillnessIsReadAfter = 0.5f - 0.25f, AnIcedMainTankHasSettledAtTheLatest = 16.0f;

    // It takes the ice on bearing 30 from the tornado's centre, 8 degrees east of the strat's: the left stack 7.1 y from it.
    [Test]
    public void AHumanMainTankThatTakesTheIceEightDegreesEastOfTheStratsIsNeverCaught()
        => NobodyDies(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { DropsTheIceOnBearing = 30f }, pin: o => o.IceTank = MainTank);

    // It takes the ice 11 y from the tornado on its own bearing, past the small puddle's freeze: the small puddle does not
    // reach the tornado, which checks on until the grown one freezes it at 19.45 and leaves at 20.45; the bots keep its
    // obstacle until then, and nobody is tethered.
    [Test]
    public void AnIceTankElevenYalmsFromTheTornadoHasTheGrownIceFreezeIt([Values(MainTank, OffTank)] PartyRole seat)
    {
        var (frozenAt, goneAt, tethered) = (new List<float>(), new List<float>(), 0);
        var (frozen, gone) = (float.NaN, float.NaN);
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { DropsTheIceFromTheTornadoBy = 11f }, pin: o => o.IceTank = seat, probe: p =>
        {
            var tornado = Stage.Fight(p).Tornadoes.Single();
            if (tornado.Tethered is not null) tethered++;
            if (float.IsNaN(frozen) && tornado.Frozen) frozen = p.Time;
            if (float.IsNaN(gone) && tornado.Gone) gone = p.Time;
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            (frozenAt, goneAt) = ([.. frozenAt, frozen], [.. goneAt, gone]);
            (frozen, gone) = (float.NaN, float.NaN);
        });
        Assert.Multiple(() =>
        {
            Assert.That(frozenAt, Is.All.EqualTo(19.45f).Within(0.05f), "frozen by the grown ice");
            Assert.That(goneAt, Is.All.EqualTo(20.45f).Within(0.05f), "gone a second after");
            Assert.That(tethered, Is.Zero, "frames anyone was tethered");
        });
    }

    // The off tank or R1 baits 1.5 y short of the south wall, or steps 8 y north out of its missile: the mine it lays lies
    // nearer the middle, and M2's bot keeps 9 y from it while it lives; the off tank's bot holds for nobody.
    [Test]
    public void ABaiterThatBaitsShortOrStepsFarNorthHasM2sBotKeepClearOfItsMine([Values(OffTank, PhysRangedDps)] PartyRole seat, [Values] bool short_)
    {
        var nearest = new List<float>();
        var thisRun = float.MaxValue;
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { BaitsShortOfTheWallBy = short_ ? 1.5f : 0f, StepsNorthBy = short_ ? 6.5f : 8f }, probe: p =>
        {
            foreach (var mine in Stage.Fight(p).Mines.Laid.Where(mine => mine.WentOffAt is null))
                if (p.Member(MeleeDpsB) is { } m2 && m2.IsAlive()) thisRun = MathF.Min(thisRun, Vector2.Distance(Flat(m2.Position), Flat(mine.At)));
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            nearest.Add(thisRun);
            thisRun = float.MaxValue;
        });
        TestContext.Out.WriteLine($"M2's bot from a live mine: {F(nearest.Min())} y at the least");
        Assert.That(nearest, Is.All.GreaterThan(AMinesBlastReaches), "M2's bot from a live mine");
    }

    // A start here with the first lightning on a human R1 puts it 13.8 y on its way from the north wall: walking half a
    // second late it is on its bait well before the missiles are cast.
    [Test]
    public void AHumanR1WithTheFirstLightningIsOnItsBaitBeforeTheMissilesAreCast([ValueSource(nameof(Paces))] TeaP2HumanPace pace)
    {
        var onItsBait = new List<float>();
        var thisRun = float.NaN;
        NobodyDies(new TeaP2BjccHumanPlay(PhysRangedDps, pace, 0.5f), pin: o => o.FirstLightning = PhysRangedDps, probe: p =>
        {
            if (float.IsNaN(thisRun) && Vector2.Distance(Flat(p.Member(PhysRangedDps)!.Position), Stage.PhysicalRangedsBait) < 0.05f) thisRun = p.Time;
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            onItsBait.Add(thisRun);
            thisRun = float.NaN;
        });
        TestContext.Out.WriteLine($"on its bait by {F(onItsBait.Max())}");
        Assert.That(onItsBait, Is.All.LessThan(4.5f), "on its bait");
    }

    // The other healer walks straight past the tornado to its stack as the part begins, half a second late: it is 8.28 y
    // from it at its first check, past its reach.
    [Test]
    public void TheOtherHealerWalkingStraightPastTheTornadoHalfASecondLateIsPastItsReachAtItsFirstCheck([Values(RegenHealer, ShieldHealer)] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0.5f) { WalksStraightPastTheTornado = true }, pin: o =>
        {
            o.FirstWater = seat == RegenHealer ? ShieldHealer : RegenHealer;
            o.EnumerationPair = (MeleeDpsB, CasterDps);
        });

    private static IEnumerable<TestCaseData> EverySeatInEitherTrade()
        => from seat in PerRole.All
           from pair in new[] { (MeleeDpsA, MeleeDpsB), (PhysRangedDps, CasterDps) }
           select new TestCaseData(seat, pair.Item1, pair.Item2).SetName($"{{m}}({seat}, Enumeration on {pair.Item1} and {pair.Item2})");

    // Both markers on one stack's damage dealers: M1 and R1 trade stacks.
    [TestCaseSource(nameof(EverySeatInEitherTrade))]
    public void AHumanInATradeIsNeverCaught(PartyRole seat, PartyRole first, PartyRole second)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f), pin: o => o.EnumerationPair = (first, second));

    private static IEnumerable<TestCaseData> EveryMarkedSeatOfEveryPair()
        => from pair in new[] { (MeleeDpsA, MeleeDpsB), (MeleeDpsA, PhysRangedDps), (MeleeDpsA, CasterDps), (MeleeDpsB, PhysRangedDps), (MeleeDpsB, CasterDps), (PhysRangedDps, CasterDps) }
           from seat in new[] { pair.Item1, pair.Item2 }
           from late in new[] { 0f, 0.5f }
           select new TestCaseData(seat, pair.Item1, pair.Item2, late).SetName($"{{m}}({seat} of {pair.Item1} and {pair.Item2}, {Secs(late)}s late)");

    // The marked human stands 2.2 y from its stack's centre toward the other stack's: its stack's bots take their spots
    // round it, each kept 5.4 y from the other stack's marked player, and a bot of the other stack inside its circle steps
    // out once it has stood still half a second, R1 coming from its mine half a second late among them: three in each.
    [TestCaseSource(nameof(EveryMarkedSeatOfEveryPair))]
    public void AMarkedHumanTwoYalmsTowardTheOtherStackHasEachStackHoldThree(PartyRole seat, PartyRole first, PartyRole second, float late)
    {
        var (own, other) = TeaP2BjccPlan.TrioOf(seat, [first, second]) == TeaP2BjccPlan.Stack.Left ? (Stage.LeftCentre, Stage.RightCentre) : (Stage.RightCentre, Stage.LeftCentre);
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, late) { StandsForEnumerationAt = own + Vector2.Normalize(other - own) * 2.2f },
            pin: o => o.EnumerationPair = (first, second));
    }

    // -- Mistakes the bots' pass rule repairs --

    // With the Nisi on the supports and the Enumeration on M2 and R2, the flexer stands on its stack's healer from 10.0,
    // on the healer's far side from the stack's centre, still in its circle, and gives the healer its own pair's colour:
    // the healer's partner's bot then takes its colour to the support no damage dealer will otherwise reach, M1's main
    // tank, or R1's off tank once both mines have gone off.
    [Test]
    public void AFlexerThatStandsOnItsHealerHasTheHealersPartnerTakeItsColourToTheSupportLeftWithout([Values(MeleeDpsA, PhysRangedDps)] PartyRole seat)
    {
        var (healer, centre) = seat == MeleeDpsA ? (Stage.LeftHealer, Stage.LeftCentre) : (Stage.RightHealer, Stage.RightCentre);
        var onIt = healer + Vector2.Normalize(healer - centre) * 0.5f;
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { SecondPassAt = 10f, SecondPassOnto = seat == MeleeDpsA ? RegenHealer : ShieldHealer, SecondPassTo = onIt }, pin: o =>
        {
            o.NisiStartOn = TeaP2NisiStartsOn.Supports;
            o.EnumerationPair = (MeleeDpsB, CasterDps);
        });
    }

    // M1 stays on the main tank after its pass, the off tank's ice: the two carry one colour with copies 18 s apart, and
    // the main tank's bot steps away from it before the older runs out at 19.7, so neither takes a fresh copy, the third
    // pass's colour 18 s early.
    [Test]
    public void APairThatStaysTogetherAfterItsPassHasTheMainTanksBotStepAwayBeforeItsCopyRunsOut([Values] bool nisiOnTheSupports)
    {
        var fresh = new List<string>();
        NobodyDies(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f) { StaysWhereItPassed = true }, pin: o =>
        {
            o.NisiStartOn = nisiOnTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers;
            o.IceTank = OffTank;
        }, probe: p =>
        {
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            var nisi = Stage.Fight(p).Nisi;
            fresh.AddRange(nisi.Passes.Where(pass => pass.At >= CopiesRunOutAt).Select(pass => $"{Seat(pass.From)} copied {pass.Colour} to {Seat(pass.To)} at {F(pass.At)}"));
        });
        Assert.That(fresh, Is.Empty, "copies from 19.7");
    }

    // In the M1-M2 trade M1 waits on the left stack's inner spot, the one R1 takes for the trade, until the markers. Half a
    // second late, it still stands there as the looks begin at 8.45, before it has taken its stack spot: R1's bot is sent
    // out of no circle of M1's until M1 has taken its spot.
    [Test]
    public void AMarkedHumanStillOnItsWaitAsTheLooksBeginStepsNobodyOutOfItsCircle()
    {
        var early = new List<string>();
        NobodyDies(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0.5f), pin: o => o.EnumerationPair = (MeleeDpsA, MeleeDpsB), probe: p =>
        {
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            early.AddRange(Traffic(p).Moves.Where(move => move.Seat == PhysRangedDps && move.Kind == TrafficMoveKind.Order && move.At > 8.3f && move.At < 8.6f)
                .Select(move => $"R1 sent to {move.Via[^1]} at {F(move.At)}"));
        });
        Assert.That(early, Is.Empty);
    }

    // R2 passes with H2, the first water's healer, and stays beside where it passed a second and a half, within 2 y of the
    // other healer's slot, before it goes to its own, the east one, R1 carrying the second water: H1's bot keeps its own,
    // never sent to R2's.
    [Test]
    public void ADamageDealerThatStaysBesideWhereItPassedTakesNoSlotFromTheBots()
    {
        var sentEast = new List<string>();
        NobodyDies(new TeaP2BjccHumanPlay(CasterDps, TeaP2HumanPace.Walking, 0f) { StaysWhereItPassedFor = 1.5f }, pin: o =>
        {
            o.FirstWater = ShieldHealer;
            o.FirstWaterMovesTo = Stage.Order(PhysRangedDps);
            o.FirstLightning = MeleeDpsA;
        }, probe: p =>
        {
            if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
            sentEast.AddRange(Traffic(p).Moves.Where(move => move.Seat == RegenHealer && move.At > EnumerationAt && Vector2.Distance(move.Via[^1], Stage.EastSlot) < 1f)
                .Select(move => $"H1 sent to the east slot at {F(move.At)}"));
        });
        Assert.That(sentEast, Is.Empty);
    }

    // -- What the planner's watch must meet --

    // The other healer walks straight across the middle to the second water's west slot as soon as it has passed.
    [Test]
    public void TheOtherHealerWalkingStraightToItsWaterSlotHasTheBotsStepAside([Values(RegenHealer, ShieldHealer)] PartyRole seat, [Values] bool nisiOnTheSupports)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { WalksStraight = TeaP2HumanWalksStraight.ToItsEndSpot }, pin: o =>
        {
            o.NisiStartOn = nisiOnTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers;
            o.FirstWater = seat == RegenHealer ? ShieldHealer : RegenHealer;
            o.FirstWaterMovesTo = Stage.Order(CasterDps);
        });

    // In the M1-M2 trade, with the main tank's ice, M1 walks straight from the right stack onto the main tank as
    // Enumeration goes off, without waiting by A, through the left stack's flexer's spot, where R1 stands.
    [Test]
    public void M1WalkingStraightOntoAnIcedMainTankThroughTheLeftStackHasTheBotsStepAside([ValueSource(nameof(Paces))] TeaP2HumanPace pace)
        => NobodyDies(new TeaP2BjccHumanPlay(MeleeDpsA, pace, 0f) { DoesNotWaitForAnIcedMainTank = true, WalksStraight = TeaP2HumanWalksStraight.AfterEnumeration }, pin: o =>
        {
            o.NisiStartOn = TeaP2NisiStartsOn.Supports;
            o.IceTank = MainTank;
            o.EnumerationPair = (MeleeDpsA, MeleeDpsB);
        });

    // R1 in either trade, in the left stack, walks straight from it to its wait.
    [Test]
    public void R1WalkingStraightFromTheLeftStackToItsWaitHasTheBotsStepAside([Values] bool meleeTrade, [Values] bool nisiOnTheSupports)
        => NobodyDies(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { WalksStraight = TeaP2HumanWalksStraight.AfterEnumeration }, pin: o =>
        {
            o.NisiStartOn = nisiOnTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers;
            o.EnumerationPair = meleeTrade ? (MeleeDpsA, MeleeDpsB) : (PhysRangedDps, CasterDps);
        });

    // The first water's H2 walks straight from its exit, 9 y from D on 80, to its stack as the part begins, past the left
    // stack's flexer's spot as M1's bot comes to it, and on the north-south rest across M2's walk.
    [Test]
    public void TheFirstWatersH2WalkingStraightToItsStackHasTheBotsStepAside([Values] bool nisiOnTheSupports)
        => NobodyDies(new TeaP2BjccHumanPlay(ShieldHealer, TeaP2HumanPace.Walking, 0f) { WalksStraight = TeaP2HumanWalksStraight.ByTheStacks }, pin: o =>
        {
            o.NisiStartOn = nisiOnTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers;
            o.FirstWater = ShieldHealer;
        });

    // A start here puts a human R1 with the first lightning on its way to its bait; it walks straight on, past M2's and
    // M1's spots by the left stack, and on the east-west rest past M2's spot as the first water left it.
    [Test]
    public void ALightningR1WalkingStraightToItsBaitHasTheBotsStepAside([ValueSource(nameof(Paces))] TeaP2HumanPace pace, [Values] bool nisiOnTheSupports)
        => NobodyDies(new TeaP2BjccHumanPlay(PhysRangedDps, pace, 0f) { WalksStraight = TeaP2HumanWalksStraight.ByTheStacks }, pin: o =>
        {
            o.NisiStartOn = nisiOnTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers;
            o.FirstLightning = PhysRangedDps;
        });

    // In the R1-R2 trade R1 walks straight from its mine to the left stack's centre, past M2 on its partner's spot, up to
    // half a second late: later, it would reach M2 inside the stacks' hold, when M2 may no longer step aside.
    [Test]
    public void R1WalkingStraightIntoTheLeftStackInTheRangedTradeHasM2StepAside([ValueSource(nameof(ReactionTimes))] float late, [Values] bool nisiOnTheSupports)
        => NobodyDies(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, late) { WalksStraight = TeaP2HumanWalksStraight.ToItsStackSpot }, pin: o =>
        {
            o.NisiStartOn = nisiOnTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers;
            o.EnumerationPair = (PhysRangedDps, CasterDps);
        });

    // -- A mistake whose cost the fight plays later costs nobody here --
    // Nor is anything said of it in chat, from the mistake to the part's end.

    // M2 walks onto H1 only at 20.0, the off tank's ice: the first-pass copies have run out at 19.7, so its pair's colour
    // has nobody to hold it from then, and the late touch copies nothing.
    [Test]
    public void ADamageDealerThatPassesLateLeavesItsPairsColourToNobodyForGavel([Values] bool nisiOnTheSupports)
        => ItsCostComesLater(new TeaP2BjccHumanPlay(MeleeDpsB, TeaP2HumanPace.Walking, 0f) { SecondPassAt = 20f }, Pinned(nisiOnTheSupports, OffTank), EnumerationAt, p =>
        {
            var colour = TheColourOfThePair(p, MeleeDpsB);
            return colour is not null && Stage.Fight(p).Nisi.Holders(colour.Value).Count == 0 ? null : $"{colour} still held by {Holders(p, colour)}";
        });

    // With the Nisi on the supports and the off tank's ice, R2 walks to where H1 stood as Enumeration went off instead of
    // onto H2, and waits there: M2's bot has given H1 its colour, H1 walks off to its slot round R2, and the H2-R2 colour
    // has no holder from 19.7.
    [Test]
    public void ADamageDealerOntoTheWrongSupportLeavesItsPartnersColourToNobodyForGavel()
        => ItsCostComesLater(new TeaP2BjccHumanPlay(CasterDps, TeaP2HumanPace.Walking, 0f) { SecondPassOnto = RegenHealer, SecondPassTo = Stage.LeftHealer },
            Pinned(true, OffTank), EnumerationAt, p =>
            {
                var colour = TheColourOfThePair(p, CasterDps);
                return colour is not null && Stage.Fight(p).Nisi.Holders(colour.Value).Count == 0 ? null : $"{colour} still held by {Holders(p, colour)}";
            });

    // -- Each known loss --

    // The off tank stays on its wait, the main tank's ice: R1's bot never leaves its own; the off tank's colour has no
    // holder from 19.7, which kills nobody; the mines left go off at 20.2 and kill everyone.
    [Test]
    public void AHumanOffTankThatNeverSetsOffTheMinesLeavesThemToGoOffAndKillEveryone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { NeverSetsOffTheMines = true },
            [.. PerRole.All.Select(seat => (seat, TeaP2Mines.AMineWasLeft, (float?)MinesLeftAt))], Pinned(true, MainTank));

    // With its own ice it sets off for the mines 2 or 2.5 s after the bot would: it is still in the small ice as that holds
    // a player, 2 s after it settled round it, and dies of it at 16.0; R1's mine, which it never reaches, is left, and goes
    // off at 20.2, inside the 5 s before the run freezes, killing everyone else.
    [Test]
    public void AHumanOffTankWithItsIceTwoSecondsLateThroughTheMinesDiesInTheSmallIce([Values(2f, 2.5f)] float late)
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { SetsOffForTheMinesLateBy = late },
            [(OffTank, TeaP2Ice.StoodInTheIce, SmallIceKillsAt), .. PerRole.All.Where(seat => seat != OffTank).Select(seat => (seat, TeaP2Mines.AMineWasLeft, (float?)MinesLeftAt))],
            Pinned(false, OffTank));

    // R1 walks from its stack onto its own mine once Enumeration has gone off, the main tank's ice: it sets it off, a
    // non-tank, and the off tank's bot, holding 5.5 y out of it for R1, dies of its blast.
    [Test]
    public void AHumanR1ThatWalksOntoItsOwnMineDiesOfItWithTheOffTank([ValueSource(nameof(ReactionTimes))] float late)
        => HoldsItsLosses(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, late) { WalksOntoItsOwnMine = true },
            [(PhysRangedDps, TeaP2Mines.NonTankOnAMine, null), (OffTank, TeaP2Mines.InAMinesBlast, null)], Pinned(true, MainTank), together: true);

    // The off tank on its seat's own job presses nothing, the Nisi on the damage dealers: its first mine kills it alone.
    [Test]
    public void AHumanOffTankWithoutACooldownDiesAtItsFirstMineAlone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { Presses = TeaP2HumanPresses.Never },
            [(OffTank, TeaP2Mines.MineWithoutMitigation, null)], Pinned(false, MainTank), resolved: true);

    // The main tank takes the ice 15 y north of the tornado, on its 10: neither puddle reaches the tornado, which floods the
    // arena at 23.43, in a run on into the Verdict part.
    [Test]
    public void AHumanMainTankThatTakesTheIceFifteenYalmsOutLeavesTheTornadoToFloodTheArena()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { DropsTheIceFromTheTornadoBy = 15f, DropsTheIceOnBearing = 10f },
            [.. PerRole.All.Select(seat => (seat, Fight.TheTornadoWasNotFrozen, (float?)FloodAt))], Pinned(true, MainTank), stage: OnIntoTheVerdict);

    // The main tank takes the ice 6.6 y from the tornado: with nobody in the tornado's reach before, it is tethered as it
    // comes in, and dies of its Drainage, alone of it; with the lightning's carrier dead, everyone else at once.
    [Test]
    public void AHumanMainTankThatTakesTheIceTooNearTheTornadoIsDrainedAndTheLightningKillsEveryoneElse([Values] bool nisiOnTheSupports)
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { DropsTheIceFromTheTornadoBy = 6.6f },
            [(MainTank, TeaP2Tornado.DrainedByATornado, TheMainTankIsDrainedAt), .. PerRole.All.Where(seat => seat != MainTank).Select(seat => (seat, TeaP2Compressed.LightningCarrierDied, (float?)(TheMainTankIsDrainedAt + APunishingFollowsItsCarrierBy)))],
            Pinned(nisiOnTheSupports, MainTank));

    // The off tank takes the ice 15 y south of the tornado, setting its own mine off on its way out as the strat does: the
    // tornado floods the arena at 23.43, in a run on into the Verdict part.
    [Test]
    public void AHumanOffTankThatTakesTheIceFifteenYalmsOutLeavesTheTornadoToFloodTheArena()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { DropsTheIceFromTheTornadoBy = 15f },
            [.. PerRole.All.Select(seat => (seat, Fight.TheTornadoWasNotFrozen, (float?)FloodAt))], Pinned(true, OffTank), stage: OnIntoTheVerdict);

    // The off tank takes the ice 6.6 y from the tornado, the Nisi on the damage dealers: it is drained, alone; the run
    // freezes before what its death leaves undone would kill.
    [Test]
    public void AHumanOffTankThatTakesTheIceTooNearTheTornadoIsDrainedAlone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { DropsTheIceFromTheTornadoBy = 6.6f },
            [(OffTank, TeaP2Tornado.DrainedByATornado, null)], Pinned(false, OffTank));

    // The main tank stays on its ice, the Nisi on the supports: the small puddle kills it at 16.0, and with the lightning's
    // carrier dead everyone else at once.
    [Test]
    public void AHumanMainTankThatStaysOnTheIceDiesOfItAndTheLightningKillsEveryoneElse()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { StaysOnTheIce = true },
            [(MainTank, TeaP2Ice.StoodInTheIce, SmallIceKillsAt), .. PerRole.All.Where(seat => seat != MainTank).Select(seat => (seat, TeaP2Compressed.LightningCarrierDied, (float?)(SmallIceKillsAt + APunishingFollowsItsCarrierBy)))],
            Pinned(true, MainTank));

    // M2, marked, stands 6 y north of the left stack's centre, the off tank's ice, the Nisi on the damage dealers: its circle
    // holds it alone, and it alone dies.
    [Test]
    public void AHumanMarkedPlayerFarOffItsStackDiesAloneOfTheWrongCount()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MeleeDpsB, TeaP2HumanPace.Walking, 0f) { StandsForEnumerationAt = Stage.LeftCentre + new Vector2(0f, -6f) },
            [(MeleeDpsB, TeaP2Enumerations.AnEnumerationHeldTheWrongCount, EnumerationAt)], Pinned(false, OffTank));

    // R1 joins the left stack on its partner's spot with the Enumeration on M2 and R2: the left circle holds four and the
    // right two, all six die, and with R2, the water's carrier, among them, both tanks.
    [Test]
    public void AHumanFlexerInTheWrongStackLosesBothStacksAndTheWaterTheTanks()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { StandsForEnumerationAt = Stage.LeftPartner }, TheSixAndThenTheTanks(),
            Pinned(true, MainTank));

    // H1 joins the right stack on its partner's spot from the part's start, standing there long before R1's bot comes from
    // the south wall to its own spot: the same six, and the tanks. Walking across the middle only at the markers, it would
    // cross R1's way into the stack, and the bot would keep out of the right stack on some rests.
    [Test]
    public void AHumanHealerInTheWrongStackLosesBothStacksAndTheWaterTheTanks()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(RegenHealer, TeaP2HumanPace.Walking, 0f) { StandsForEnumerationAt = Stage.RightPartner, StandsThereFromTheStart = true }, TheSixAndThenTheTanks(),
            Pinned(true, MainTank));

    private static (PartyRole Seat, string Because, float? At)[] TheSixAndThenTheTanks()
        => [.. PerRole.All.Select(seat => (seat, seat.IsTank() ? TeaP2Compressed.WaterCarrierDied : TeaP2Enumerations.AnEnumerationHeldTheWrongCount, (float?)(seat.IsTank() ? EnumerationAt + APunishingFollowsItsCarrierBy : EnumerationAt)))];

    // R2, marked, stands 3.5 y west of its stack's centre, the Nisi on the supports: its stack's bots keep their spots, and
    // M1's, in both circles, cannot step out of R2's without standing beside M2: everyone in either dies, and with R2,
    // the water's carrier, among them, the tanks and H2.
    [Test]
    public void AHumanMarkedPlayerThatTakesASeatIntoBothCirclesLosesEveryone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(CasterDps, TeaP2HumanPace.Walking, 0f) { StandsForEnumerationAt = Stage.RightCentre + new Vector2(-3.5f, 0f) },
            [.. PerRole.All.Select(seat => (seat, seat is MainTank or OffTank or ShieldHealer ? TeaP2Compressed.WaterCarrierDied : TeaP2Enumerations.InBothEnumerations,
                (float?)(seat is MainTank or OffTank or ShieldHealer ? EnumerationAt + APunishingFollowsItsCarrierBy : EnumerationAt)))],
            Pinned(true, MainTank));

    // M2, the main tank's ice and the Nisi on the supports, stays where it passed, beside the left stack's healer spot,
    // inside where the ice grows: it alone dies of the grown ice, its colour on H1.
    [Test]
    public void ADamageDealerThatStaysInWhereTheIceGrowsDiesOfItAlone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MeleeDpsB, TeaP2HumanPace.Walking, 0f) { StaysWhereItPassed = true },
            [(MeleeDpsB, TeaP2Ice.StoodInTheIce, GrownIceKillsAt)], Pinned(true, MainTank));

    // M1, the main tank's ice and the Nisi on the damage dealers, stands from the part's start on a spot 4.2 y from both the
    // left stack's centre and the ice drop, in the left circle and inside the Ice Missile's 6: it alone dies of it. Walking
    // there only at the markers, from its wait north-east of the middle, it would cross the left stack as M2's bot takes its
    // centre, and the bot, stepping aside, would not be back on it in time on some rests.
    [Test]
    public void AHumanInTheIceMissileDiesOfItAlone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f) { StandsForEnumerationAt = FourPointTwoFrom(Stage.LeftCentre, Stage.Off(Stage.D, Stage.IceDropFromTheTornado, 22f)), StandsThereFromTheStart = true },
            [(MeleeDpsA, TeaP2Actions.CaughtInTheIceMissile, IceMissileKillsAt)], Pinned(false, MainTank));

    // The point 4.2 y from both, on the south-west side of the line between them.
    private static Vector2 FourPointTwoFrom(Vector2 a, Vector2 b)
    {
        var middle = (a + b) / 2f;
        var half = Vector2.Distance(a, b) / 2f;
        var across = Vector2.Normalize(new Vector2(b.Y - a.Y, a.X - b.X));
        var off = MathF.Sqrt(MathF.Max(0f, 4.2f * 4.2f - half * half));
        var (one, other) = (middle + across * off, middle - across * off);
        return one.Y > other.Y ? one : other;
    }

    // The main tank takes the ice toward A, on the tornado's 52, 3.8 y from the left stack's centre: it stands in that
    // stack's Enumeration, which holds four and kills them before the Ice Missile can, M2, H1, M1 and itself; with the
    // lightning's carrier dead, everyone else at once.
    [Test]
    public void AHumanMainTankThatTakesTheIceTowardAStandsInTheLeftStackAndBreaksItsCount([Values] bool nisiOnTheSupports)
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { DropsTheIceOnBearing = 52f },
            [.. PerRole.All.Select(seat => seat is MainTank or MeleeDpsB or RegenHealer or MeleeDpsA
                ? (seat, TeaP2Enumerations.AnEnumerationHeldTheWrongCount, (float?)EnumerationAt)
                : (seat, TeaP2Compressed.LightningCarrierDied, (float?)(EnumerationAt + APunishingFollowsItsCarrierBy)))],
            Pinned(nisiOnTheSupports, MainTank));

    // The off tank sets off its own mine, then walks to 6.5 y north of R1's, past it, never within 5 y of it: R1's mine is
    // left, R1's bot never leaves its wait, and at 20.2 the mine kills everyone.
    [Test]
    public void AHumanOffTankThatMissesTheOtherMineLeavesItToGoOffAndKillEveryone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { WalksPastTheOtherMine = true },
            [.. PerRole.All.Select(seat => (seat, TeaP2Mines.AMineWasLeft, (float?)MinesLeftAt))], Pinned(true, MainTank));

    // The other healer, H1 with the Nisi on the supports, walks straight past the tornado to its stack, a second and a half
    // late: it is the nearest within the tornado's reach at its first check, and dies of its Drainage, with whoever stands
    // within 6.5 y of it then. The bots on their way to the left stack step aside round its walk, and where that leaves M1's
    // or M2's is the seed's: on some it stands inside the Drainage, on others a few hundredths of a yalm past it.
    [Test]
    public void TheOtherHealerWalkingStraightPastTheTornadoLateIsDrainedWithWhoeverStandsBesideIt()
    {
        var problems = new List<string>();
        var withIt = new List<int>();
        foreach (var (_, seed, axis) in Runs())
        {
            PartyRole[] beside = [];
            var (run, _) = Play(new TeaP2BjccHumanPlay(RegenHealer, TeaP2HumanPace.Walking, 1.5f) { WalksStraightPastTheTornado = true, ComesWithinTheTornadosReach = true },
                seed, axis, null, Pinned(true, MainTank), mayLose: true, probe: p =>
                {
                    if (beside.Length > 0 || p.Member(RegenHealer) is not { } healer || healer.IsAlive()) return;
                    beside = [.. PerRole.All.Where(seat => seat != RegenHealer
                                                         && Vector2.Distance(Flat(p.Member(seat)!.Position), Flat(healer.Position)) <= TeaP2Constants.P2Geometry.DrainageReach)];
                });
            withIt.Add(beside.Length);
            problems.AddRange(Lost(run, [(RegenHealer, TeaP2Tornado.DrainedByATornado, TheTornadosFirstDrainage),
                                         .. beside.Select(seat => (seat, TeaP2Tornado.InATornadosDrainage, (float?)TheTornadosFirstDrainage))])
                .Select(problem => $"seed {seed}, {axis}: {problem}"));
        }
        TestContext.Out.WriteLine($"seats drained with it: {string.Join(", ", withIt)}");
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // Its first check at 2.39 and its Drainage 0.3 s on.
    private const float TheTornadosFirstDrainage = 2.69f;

    // -- From J Kick --
    // A run from the phase's start, the human playing the Chakrams part on into this one, as a player who starts at J Kick
    // does; each run is read at this part's end on the run's clock.

    private static readonly Stage FromJKick = new() { First = Chakrams, Last = MissileCommand };
    private static readonly float ThePartStartsFromJKick = new TeaP2BjccParts(Chakrams, MissileCommand).Start(MissileCommand);

    // Every seat walks from J Kick through both parts a quarter second late.
    [Test]
    public void AHumanWalkingFromJKickThroughMissileCommandIsNeverCaught([Values] PartyRole seat)
        => NobodyDiesFromJKick(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0.25f));

    // R1 with the first lightning leaves the north wall as it goes off, as its Chakrams line tells it, half a second late:
    // the planner, handed its bait after its lightning spot, guesses it heading there as it leaves, and it is on its bait
    // before the missiles are read.
    [Test]
    public void ALightningR1LeavingTheNorthWallAsItGoesOffIsGuessedHeadingForItsBaitAndIsOnItBeforeTheMissiles([ValueSource(nameof(Paces))] TeaP2HumanPace pace)
    {
        var (onItsBait, guessed) = (new List<float>(), new List<bool>());
        var thisRun = float.NaN;
        NobodyDiesFromJKick(new TeaP2BjccHumanPlay(PhysRangedDps, pace, 0.5f), pin: o => o.FirstLightning = PhysRangedDps, probe: p =>
        {
            if (float.IsNaN(thisRun) && p.Time > ThePartStartsFromJKick - 5f && Vector2.Distance(Flat(p.Member(PhysRangedDps)!.Position), Stage.PhysicalRangedsBait) < 0.05f)
                thisRun = p.Time;
            if (!p.Crossed(ThePartStartsFromJKick + ThePartEndsAt - 0.05f)) return;
            onItsBait.Add(thisRun - ThePartStartsFromJKick);
            guessed.Add(((TraceLog)(object)Plugin.Log).Lines.Any(line => line.Contains("The human left for (3.2,17.3) before its cue")));
            thisRun = float.NaN;
        });
        TestContext.Out.WriteLine($"on its bait by {F(onItsBait.Max())} on the part's clock");
        Assert.Multiple(() =>
        {
            Assert.That(guessed, Is.All.True, "guessed heading for its bait as it left the north wall");
            Assert.That(onItsBait, Is.All.LessThan(TheMissilesAreReadAt), "on its bait before the missiles are read");
        });
    }

    // Earth Missile's read, on the part's clock; on the run's clock, a time after the first pass and before the first Nisi
    // run out, the two of a pair then holding one colour.
    private const float TheMissilesAreReadAt = 6.16f - TeaP2Constants.P2Duration.EarthMissilesAreReadBeforeTheirCast;
    private const float TheFirstPassHasEndedBy = 50f;

    // After north-south chakrams the main tank stands 2 y outward of its clock spot for the first pass, where M2's way back
    // round the north brings M2's bot onto it, and leaves for the north wall as the pass begins: on most rolls the pass
    // leaves the pairs crossed, M1 with H1 and M2 with the main tank. The second pass, read off the colours as they stand,
    // still ends each colour this part begins with on one seat of the first Nisi's group. A colour the crossed first pass
    // left to nobody is the Chakrams part's, and is printed: M1's follow onto H1 can wait for good where M2 stands 1.9 y off
    // its way, inside the 2 y the planner keeps between them.
    [Test]
    public void AHumanMainTankThatLeavesThePairsCrossedHasTheSecondPassEndOneColourOnEachSeatOfTheFirstNisisGroup([Values] bool nisiOnTheSupports)
    {
        var crossed = 0;
        var lostBefore = NobodyDiesFromJKick(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { StandsOffItsClockSpotForThePassBy = 2f, LeavesForItsSplitSpotBeforeItsPass = true }, pin: o =>
        {
            o.NisiStartOn = nisiOnTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers;
            o.IceTank = OffTank;
        }, probe: p =>
        {
            if (p.Crossed(TheFirstPassHasEndedBy) && TheyShareAColour(p, MainTank, MeleeDpsB)) crossed++;
        }, axes: [TeaP2ChakramAxis.NorthSouth], handedOver: true);
        TestContext.Out.WriteLine($"the pairs crossed in {crossed} runs; lost in the Chakrams part: {(lostBefore.Count == 0 ? "none" : string.Join("; ", lostBefore))}");
        Assert.That(crossed, Is.GreaterThan(0), "runs with the pairs crossed");
    }

    // A melee stands in the first water for the split, and the water moves to it as it goes off: it takes Compressed Water
    // to B in Missile Command, as everyone's line says; the other healer and R1 take their slots by it, and R2, with no slot
    // left, waits where it waited by H2, as its line says. Nobody dies, and R1 and R2 end on their own spots.
    [Test]
    public void AMeleeThatTakesTheSecondWaterOutOfTheFirstHasR2KeepItsWaitAndR1ItsSlot([Values(MeleeDpsA, MeleeDpsB)] PartyRole seat)
    {
        var ends = new List<string>();
        NobodyDiesFromJKick(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { StandsInTheFirstWater = true }, pin: o =>
        {
            o.FirstWater = ShieldHealer;
            o.FirstWaterMovesTo = Stage.Order(seat);
            o.FirstLightning = seat == MeleeDpsA ? MeleeDpsB : MeleeDpsA;
        }, probe: p =>
        {
            if (!p.Crossed(ThePartStartsFromJKick + ThePartEndsAt - 0.05f)) return;
            if (Seat(Stage.Fight(p).Compressed.Carrier(TeaP2Element.Water)) != seat) ends.Add($"the water on {Seat(Stage.Fight(p).Compressed.Carrier(TeaP2Element.Water))}");
            foreach (var (other, spot) in new[] { (PhysRangedDps, Stage.EastSlot), (CasterDps, Stage.RightPartner) })
                if (Vector2.Distance(Flat(p.Member(other)!.Position), spot) is var off and > 0.6f) ends.Add($"{other} {F(off)} y off {spot}");
        });
        Assert.That(ends, Is.Empty);
    }

    // Every run of a case from J Kick: nobody dies, the human set off on every walk it lived to see, and the four colours
    // end on the group the first Nisi landed on, one on each, as this part ends; with `handedOver`, each colour this part
    // began with, a colour the Chakrams part left to nobody counted apart (returned, by run).
    private static List<string> NobodyDiesFromJKick(TeaP2BjccHumanPlay play, Action<TeaP2BjccStateOverrides>? pin = null, Action<ScenarioProbe>? probe = null,
        IReadOnlyList<TeaP2ChakramAxis>? axes = null, bool handedOver = false)
    {
        var runs = new TeaP1HumanRuns();
        var lostBefore = new List<string>();
        foreach (var (index, seed, axis) in Runs(axes))
        {
            var colours = new List<string>();
            var ended = false;
            IReadOnlyCollection<TeaP2NisiColour>? began = null;
            var (run, human) = Human.Play(play, seed, probe: p =>
            {
                if (ended) return;
                probe?.Invoke(p);
                if (handedOver && p.Crossed(ThePartStartsFromJKick + 0.05f))
                {
                    began = Enum.GetValues<TeaP2NisiColour>().Where(colour => Stage.Fight(p).Nisi.Holders(colour).Count > 0).ToList();
                    lostBefore.AddRange(Enum.GetValues<TeaP2NisiColour>().Except(began).Select(colour => $"seed {seed}: {colour} held by nobody as this part begins"));
                }
                if (!p.Crossed(ThePartStartsFromJKick + ThePartEndsAt - 0.05f)) return;
                colours.AddRange(TheColoursAtThePartsEnd(p, began));
                ended = true;
            }, stage: FromJKick, pin: o =>
            {
                o.Chakrams = axis;
                o.ChakramAims = null;
                o.FirstNisi = null;
                o.FirstWater = null;
                o.FirstLightning = null;
                o.FirstWaterMovesTo = null;
                o.IceTank = IceFor(play.Seat, index);
                o.EnumerationPair = null;
                pin?.Invoke(o);
            });
            runs.Add($"seed {seed}, {axis}", run, Faults(run, human).Concat(colours));
        }
        runs.AssertNoneLostBut();
        return lostBefore;
    }

    // -- Support --

    // Every run of a case: nobody dies, the human set off on every walk it lived to see, and the four colours end on the
    // group the first Nisi landed on, one on each.
    private static void NobodyDies(TeaP2BjccHumanPlay play, Action<TeaP2BjccStateOverrides>? pin = null, Action<ScenarioProbe>? probe = null,
        IReadOnlyList<TeaP2ChakramAxis>? axes = null, bool? resolved = null, Action<Configuration>? configure = null)
    {
        var runs = new TeaP1HumanRuns();
        var tightest = new Clearances();
        foreach (var (index, seed, axis) in Runs(axes))
        {
            var colours = new List<string>();
            var ended = false;
            var (run, human) = Play(play, seed, axis, IceFor(play.Seat, index), pin, probe: p =>
            {
                if (ended) return;
                tightest.Measure(p, play.Seat);
                probe?.Invoke(p);
                if (!p.Crossed(ThePartEndsAt - 0.05f)) return;
                colours.AddRange(TheColoursAtThePartsEnd(p));
                ended = true;
            }, resolved: resolved, configure: configure);
            runs.Add($"seed {seed}, {axis}", run, Faults(run, human).Concat(colours));
        }
        TestContext.Out.WriteLine($"the tightest clearances: {tightest}");
        runs.AssertNoneLostBut();
    }

    // Each colour, or each of `only`, held by one seat of the group the first Nisi landed on, and nobody of the other group
    // holding one.
    private static IEnumerable<string> TheColoursAtThePartsEnd(ScenarioProbe p, IReadOnlyCollection<TeaP2NisiColour>? only = null)
    {
        var state = Stage.Scenario(p).State!;
        var theirs = state.NisiStartOn == TeaP2NisiStartsOn.Supports ? Supports : DamageDealers;
        foreach (var colour in only ?? Enum.GetValues<TeaP2NisiColour>())
        {
            var holders = Stage.Fight(p).Nisi.Holders(colour).Select(Seat).ToList();
            if (holders.Count != 1 || !theirs.Contains(holders[0]!.Value))
                yield return $"{colour} held by {(holders.Count == 0 ? "nobody" : string.Join(", ", holders))} at {F(p.Time)}, not by one seat of the first Nisi's group";
        }
    }

    private static ContactTraffic Traffic(ScenarioProbe p) => ((TeaP2BjccLpduAi)Stage.Scenario(p).AiStrats[Human.LpduStrat]).Traffic!;

    private static bool TheyShareAColour(ScenarioProbe p, PartyRole a, PartyRole b)
        => p.Member(a) is { } first && p.Member(b) is { } second && Stage.Fight(p).Nisi.Held(first) is { } colour && Stage.Fight(p).Nisi.Held(second) == colour;

    // The colour `damageDealer` and its pass partner carried between them as the part began.
    private static TeaP2NisiColour? TheColourOfThePair(ScenarioProbe p, PartyRole damageDealer)
    {
        var firstNisi = Stage.Scenario(p).State!.FirstNisi;
        return firstNisi.Where(nisi => nisi.Seat == damageDealer || nisi.Seat == TeaP2BjccPlan.PassPartner(damageDealer)).Select(nisi => (TeaP2NisiColour?)nisi.Colour).FirstOrDefault();
    }

    private static string Holders(ScenarioProbe p, TeaP2NisiColour? colour)
        => colour is { } c ? string.Join(", ", Stage.Fight(p).Nisi.Holders(c).Select(Seat)) : "no colour";

    // A mistake whose cost comes later: every run plays to the part's end with nobody dead and nothing said in chat from
    // `from`, and `left` finds what it left at the part's end (null when it is as the case says).
    private static void ItsCostComesLater(TeaP2BjccHumanPlay play, Action<TeaP2BjccStateOverrides> pin, float from, Func<ScenarioProbe, string?> left)
    {
        var problems = new List<string>();
        foreach (var (_, seed, axis) in Runs())
        {
            string? wrong = "not read";
            var said = new SaidFrom(from);
            var (run, _) = Play(play, seed, axis, null, pin, probe: p =>
            {
                said.See(p);
                if (p.Crossed(ThePartEndsAt - 0.05f)) wrong = left(p);
            });
            var where = $"seed {seed}, {axis}";
            if (!run.Passed) problems.Add($"{where}: {run}");
            if (wrong is not null) problems.Add($"{where}: {wrong}");
            if (said.Lines.Count > 0) problems.Add($"{where}: {said}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // What was said in chat from `from` to the part's end.
    private sealed class SaidFrom(float from)
    {
        private int before = -1;

        public List<string> Lines { get; } = [];

        public void See(ScenarioProbe p)
        {
            if (p.Crossed(from)) before = p.Chat.Count;
            if (before >= 0 && p.Crossed(ThePartEndsAt - 0.05f)) Lines.AddRange(p.Chat.Skip(before));
        }

        public override string ToString() => $"said from {F(from)}: {string.Join(" | ", Lines)}";
    }

    // Every run of a loss case lost `deaths` and nobody else, each of its reason, at its time when given; with `together`,
    // those with no time given die together.
    private static void HoldsItsLosses(TeaP2BjccHumanPlay play, (PartyRole Seat, string Because, float? At)[] deaths, Action<TeaP2BjccStateOverrides> pin,
        IReadOnlyList<TeaP2ChakramAxis>? axes = null, bool together = false, bool? resolved = null, Action<ScenarioProbe>? probe = null, Stage? stage = null)
    {
        var problems = new List<string>();
        foreach (var (_, seed, axis) in Runs(axes))
        {
            var (run, _) = Play(play, seed, axis, null, pin, mayLose: true, probe: probe, resolved: resolved, stage: stage);
            problems.AddRange(Lost(run, deaths).Select(problem => $"{play.Seat}, seed {seed}, {axis}: {problem}"));
            var untimed = run.Deaths.Where(death => deaths.Any(d => d.Seat == death.Role && d.At is null)).Select(death => death.Time).ToList();
            if (together && untimed.Count > 0 && untimed.Max() - untimed.Min() > 0.02f)
                problems.Add($"{play.Seat}, seed {seed}, {axis}: the deaths at {string.Join(", ", untimed.Select(F))}, not together");
            TestContext.Out.WriteLine($"{play.Seat}, seed {seed}, {axis}: {string.Join("; ", run.Deaths.Select(death => $"{death.Role} at {F(death.Time)}"))}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // The run lost `deaths` and nobody else, each of its reason, at its time when given.
    private static IEnumerable<string> Lost(ScenarioRun run, params (PartyRole Seat, string Because, float? At)[] deaths)
    {
        if (run.Failure is not null)
        {
            yield return run.ToString();
            yield break;
        }
        if (!run.Deaths.Select(death => death.Role).Order().SequenceEqual(deaths.Select(death => death.Seat).Order()))
        {
            yield return $"not {string.Join(", ", deaths.Select(death => death.Seat))} alone died: {run}";
            yield break;
        }
        foreach (var (seat, because, at) in deaths)
        {
            var death = run.Deaths.Single(d => d.Role == seat);
            if (!death.Cause.Contains(because) || (at is { } time && MathF.Abs(death.Time - time) > 0.1f))
                yield return $"{seat} died at {F(death.Time)}{(at is { } t ? $", not {F(t)}," : "")} of {death.Cause}: {run}";
        }
    }

    // What every run is held to beside its deaths: the human set off on every walk it lived to see.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human)
    {
        if (run.Deaths.All(death => death.Role != human.Seat))
            foreach (var walk in human.WalksNeverSetOffOn) yield return $"the human never set off on its walk at {walk}";
    }

    // How close anyone came to each rule, over every run of a case: two who must not meet, a pass's two aside until they
    // carry one colour; the missiles and the minefield as decided; each Enumeration's farthest member and nearest outsider
    // and the Ice Missile as they go off; the tornado's reach from its first check until frozen; a live mine's trigger but
    // for the off tank, and its blast as it goes off; the sludge and the ice; the rim. The human's own are named apart from
    // the bots'.
    private sealed class Clearances
    {
        private readonly Dictionary<string, float> tightest = [];

        public void Measure(ScenarioProbe p, PartyRole human)
        {
            var fight = Stage.Fight(p);
            var living = PerRole.All.Where(seat => p.Member(seat).IsAlive()).Select(seat => (Seat: seat, Member: p.Member(seat)!, At: Flat(p.Member(seat)!.Position))).ToList();
            string Who(PartyRole seat) => seat == human ? "the human" : "a bot";

            foreach (var (a, first, at) in living)
            foreach (var (b, second, other) in living.Where(other => other.Seat > a))
            {
                if (!fight.Nisi.MustNotMeet(first, second)) continue;
                var pair = TeaP2BjccPlan.PassPartner(a) == b;
                if (pair && p.Time >= EnumerationAt && p.Time < CopiesRunOutAt) continue;
                Note($"two who must not meet ({(a == human || b == human ? "the human" : "bots")})", Vector2.Distance(at, other) - TeaP2Constants.P2Geometry.NisiContact);
            }
            if (p.Crossed(MissilesDecidedAt))
                foreach (var (seat, _, at) in living)
                foreach (var missile in fight.EarthMissileSpots)
                    Note($"past a missile ({Who(seat)})", Vector2.Distance(at, Flat(missile)) - AMissileReaches);
            if (p.Crossed(MinefieldDecidedAt))
                foreach (var (seat, _, at) in living)
                foreach (var minefield in fight.MinefieldSpots)
                    Note($"past a minefield ({Who(seat)})", Vector2.Distance(at, Flat(minefield)) - AMissileReaches);
            if (p.Crossed(EnumerationAt))
            {
                foreach (var marked in fight.Enumerations.Marked.Where(member => member.IsAlive()))
                foreach (var (seat, member, at) in living)
                {
                    var apart = Vector2.Distance(at, Flat(marked.Position));
                    if (apart <= AnEnumerationReaches) Note($"an Enumeration's members inside it ({Who(seat)})", AnEnumerationReaches - apart);
                    else Note($"an Enumeration's outsiders outside it ({Who(seat)})", apart - AnEnumerationReaches);
                }
                if (fight.IceTank is { } iceTank && iceTank.IsAlive())
                    foreach (var (seat, member, at) in living.Where(each => !ReferenceEquals(each.Member, iceTank)))
                        Note($"past the Ice Missile ({Who(seat)})", Vector2.Distance(at, Flat(iceTank.Position)) - TheIceMissileReaches);
            }
            if (fight.Tornadoes.FirstOrDefault(each => !each.Gone) is { Frozen: false } tornado && p.Time >= tornado.FirstChecksAt)
                foreach (var (seat, member, at) in living.Where(each => !ReferenceEquals(each.Member, fight.IceTank)))
                    Note($"past the tornado's reach, the ice tank aside ({Who(seat)})", Vector2.Distance(at, Flat(tornado.Centre)) - TornadoReach);
            foreach (var mine in fight.Mines.Laid)
            {
                if (mine.WentOffAt is null)
                    foreach (var (seat, _, at) in living.Where(each => each.Seat != OffTank))
                        Note($"past a live mine's trigger ({Who(seat)})", Vector2.Distance(at, Flat(mine.At)) - AMinesTriggerReaches);
                else if (MathF.Abs(mine.WentOffAt.Value - p.Time) < 1e-4f)
                    foreach (var (seat, _, at) in living.Where(each => each.Seat != OffTank))
                        Note($"past a mine's blast as it goes off ({Who(seat)})", Vector2.Distance(at, Flat(mine.At)) - AMinesBlastReaches);
            }
            foreach (var sludge in fight.Sludge.Standing)
                foreach (var (seat, _, at) in living)
                    Note($"past the sludge ({Who(seat)})", Vector2.Distance(at, Flat(sludge)) - TheSludgeHolds);
            if (fight.Ice.LandedOn is { } ice && fight.Ice.Radius > 0f)
                foreach (var (seat, member, at) in living.Where(each => !ReferenceEquals(each.Member, fight.IceTank) || p.Time >= SmallIceKillsAt))
                    Note($"past the ice ({Who(seat)})", Vector2.Distance(at, Flat(ice)) - fight.Ice.Radius);
            foreach (var (seat, _, at) in living) Note($"inside the rim ({Who(seat)})", Rim - at.Length());
        }

        private void Note(string name, float clearance) => tightest[name] = MathF.Min(tightest.GetValueOrDefault(name, float.MaxValue), clearance);

        public override string ToString() => string.Join(", ", tightest.OrderBy(t => t.Value).Select(t => $"{t.Key} {F(t.Value)}"));
    }
}
