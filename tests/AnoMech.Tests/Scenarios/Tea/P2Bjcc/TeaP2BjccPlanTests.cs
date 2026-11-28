using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// What LPDU's split strat asks of each seat after Gavel, written from the strat's rule: both tanks stack at the west
// wall for Double Rocket Punch, R1 baits Super Jump alone at the east wall and steps along it once he has landed, and
// the other five walk west out of Apocalyptic Ray's reach as Super Jump's bar shows.
public class TeaP2BjccPlanTests
{
    private static readonly Func<TeaP2BjccPart, bool> SuperJumpOnly = part => part == TeaP2BjccPart.SuperJump;

    private static TeaP2BjccPlan Plan(PartyRole seat, JobId job) => new(seat, (uint)job);

    [Test]
    public void TheMainTankIsToldWhereToTakeBruteJusticeAndThatThePunchIsSharedWithTheOffTank()
    {
        var line = Plan(MainTank, JobId.Warrior).ChatLines(SuperJumpOnly).Single();

        Assert.That(line, Is.EqualTo("Your Brute Justice: he stays put while you are within 9 y of him, and beyond that walks after you until he is 8 y from you. "
                                     + "After Gavel take him to the west wall; the off tank stacks on you there. "
                                     + "Double Rocket Punch is a tank buster on you, shared with whoever stands within 3 y: the off tank and nobody else, "
                                     + "and it needs a cooldown up as its bar ends. Stay at the wall after it: Apocalyptic Ray reaches 25.5 y from where he lands"));
    }

    [Test]
    public void TheOffTankIsToldToStandOnTheMainTankForThePunch()
    {
        var line = Plan(OffTank, JobId.Paladin).ChatLines(SuperJumpOnly).Single();

        Assert.That(line, Is.EqualTo("Your Double Rocket Punch: stand on the main tank at the west wall, within 3 y of it as the bar ends: it is shared between the two of you, "
                                     + "and it needs a cooldown up. Cruise Chaser stays put while you are within 8.5 y of him and walks after you beyond that. "
                                     + "Stay at the wall for Apocalyptic Ray"));
    }

    // A human on another job in a tank's seat has none of a tank's cooldowns, and the punch asks it for none.
    [Test]
    public void ATankSeatOnAnotherJobIsAskedForNoCooldown([Values(MainTank, OffTank)] PartyRole seat, [Values(JobId.WhiteMage, JobId.Monk, JobId.Machinist)] JobId job)
    {
        var plan = Plan(seat, job);

        Assert.That(plan.HumanTanks, Is.False);
        Assert.That(plan.ChatLines(SuperJumpOnly).Single(), Does.Not.Contain("cooldown"));
    }

    [Test]
    public void ATankSeatOnATanksJobTanks([Values(MainTank, OffTank)] PartyRole seat, [Values(JobId.Warrior, JobId.DarkKnight, JobId.Paladin, JobId.Gunbreaker)] JobId job)
        => Assert.That(Plan(seat, job).HumanTanks, Is.True);

    [Test]
    public void ATanksJobOutsideATankSeatDoesNotTank([Values(RegenHealer, MeleeDpsA, PhysRangedDps)] PartyRole seat)
        => Assert.That(Plan(seat, JobId.Warrior).HumanTanks, Is.False);

    [Test]
    public void ThePhysicalRangedBaitsSuperJump()
    {
        var plan = Plan(PhysRangedDps, JobId.Bard);

        Assert.That(plan.BaitsSuperJump, Is.EqualTo(PhysRangedDps));
        Assert.That(plan.ChatLines(SuperJumpOnly).Single(), Is.EqualTo(
            "Your Super Jump: cross to the east wall, alone, and be the player farthest from Brute Justice as its bar ends: "
            + "he lands on that player and hits everyone else within 10 y of it. Once he has landed, step 6 to 7 y along the wall, to his side: "
            + "he then fires Apocalyptic Ray back across the arena, a wide cone 25.5 y deep, five times"));
    }

    [Test]
    public void TheOtherFiveAreToldToStayOffTheTanksAndWalkWestAsSuperJumpsBarShows([Values(RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, CasterDps)] PartyRole seat)
        => Assert.That(Plan(seat, JobId.WhiteMage).ChatLines(SuperJumpOnly).Single(), Is.EqualTo(
            "Your Super Jump and Apocalyptic Ray: stay more than 3 y from the tanks for Double Rocket Punch, and leave the east wall to the physical ranged: "
            + "Brute Justice lands on whoever is farthest from him. When Super Jump's bar shows, walk west past the D marker: the ray reaches 25.5 y from where he lands"));

    [Test]
    public void NoLineNamesADutyOfAPartTheRunDoesNotPlay([Values] PartyRole seat)
        => Assert.That(Plan(seat, JobId.Warrior).ChatLines(_ => false), Is.Empty);

    // -- The Chakrams part --

    private static readonly Func<TeaP2BjccPart, bool> ChakramsOnly = part => part == TeaP2BjccPart.Chakrams;

    [Test]
    public void EachDamageDealersPartnerIsTheSupportCounterClockwiseOfItOnTheClock()
    {
        var pairs = new[] { (MeleeDpsA, MainTank), (MeleeDpsB, RegenHealer), (PhysRangedDps, OffTank), (CasterDps, ShieldHealer) };

        Assert.Multiple(() =>
        {
            foreach (var (damageDealer, support) in pairs)
            {
                Assert.That((TeaP2BjccPlan.PassPartner(damageDealer), TeaP2BjccPlan.PassPartner(support)), Is.EqualTo((support, damageDealer)));
                Assert.That(Wrap(TeaP2BjccPlan.ClockBearing(damageDealer) - TeaP2BjccPlan.ClockBearing(support)), Is.EqualTo(45f), $"{support} next to {damageDealer}");
            }
        });
    }

    // Every seat 50 degrees or more off both ends of the axis and 12 or more from its neighbours, the melee either side of
    // the main tank; with the chakrams north and south, the main tank 50, M1 62 and M2 74.
    [Test]
    public void EachSeatsSpotAtTheEdgeKeepsOffTheChakramsAxisAndItsNeighbours([Values] TeaP2ChakramAxis axis)
    {
        var bearings = PerRole.All.ToDictionary(seat => seat, seat => TeaP2BjccPlan.WallBearing(seat, axis));
        var ends = new[] { 45f * (int)axis, 45f * (int)axis + 180f };

        Assert.Multiple(() =>
        {
            foreach (var (seat, bearing) in bearings)
            {
                Assert.That(ends.Min(end => Apart(bearing, end)), Is.GreaterThanOrEqualTo(50f), $"{seat} at {bearing}");
                Assert.That(bearings.Where(other => other.Key != seat).Min(other => Apart(bearing, other.Value)), Is.GreaterThanOrEqualTo(12f), $"{seat} at {bearing}");
            }
            Assert.That(Apart(bearings[MeleeDpsA], bearings[MainTank]), Is.EqualTo(12f));
            Assert.That(Apart(bearings[MeleeDpsB], bearings[MainTank]), Is.EqualTo(axis == TeaP2ChakramAxis.NorthSouth ? 24f : 12f));
            if (axis == TeaP2ChakramAxis.NorthSouth)
                Assert.That((bearings[MainTank], bearings[MeleeDpsA], bearings[MeleeDpsB]), Is.EqualTo((50f, 62f, 74f)));
        });
    }

    [TestCase(MainTank, TeaP2ChakramAxis.NorthSouth, "Chakrams north and south: your spot is at the edge, north-east, a little north of B. ")]
    [TestCase(ShieldHealer, TeaP2ChakramAxis.NorthSouth, "Chakrams north and south: your spot is at the edge, east, past 2. ")]
    [TestCase(RegenHealer, TeaP2ChakramAxis.NortheastSouthwest, "Chakrams north-east and south-west: your spot is at the edge, west, a little north of D. ")]
    [TestCase(OffTank, TeaP2ChakramAxis.EastWest, "Chakrams east and west: your spot is at the edge, south, past C. ")]
    [TestCase(CasterDps, TeaP2ChakramAxis.SoutheastNorthwest, "Chakrams south-east and north-west: your spot is at the edge, south, a little west of C. ")]
    public void AsTheChakramsAppearEachSeatIsToldItsSpotAtTheEdge(PartyRole seat, TeaP2ChakramAxis axis, string starts)
    {
        var line = Plan(seat, JobId.WhiteMage).WallSpotLine(axis);

        Assert.That(line, Does.StartWith(starts));
        Assert.That(line, Does.EndWith("Each chakram faces the player its line runs through: the lines are laid now, through the clock"));
    }

    [Test]
    public void TheNorthSouthM2IsToldToGoOutThroughTheMiddleAndBackRoundTheNorth()
    {
        Assert.That(Plan(MeleeDpsB, JobId.Monk).WallSpotLine(TeaP2ChakramAxis.NorthSouth),
            Does.EndWith("You cross the main tank and M1 both ways: go out through the middle, and come back round the north of them"));
        Assert.That(Plan(MeleeDpsB, JobId.Monk).WallSpotLine(TeaP2ChakramAxis.EastWest), Does.Not.Contain("cross"));
    }

    [Test]
    public void EverySeatIsToldItsClockSpotTheTouchAndWhenToGoOutAndBackIn([Values] PartyRole seat)
    {
        var lines = Plan(seat, JobId.WhiteMage).ChatLines(ChakramsOnly);
        var compass = new[] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" }[(int)(TeaP2BjccPlan.ClockBearing(seat) / 45f)];

        Assert.That(lines, Has.Count.EqualTo(2));
        Assert.That(lines[0], Does.StartWith($"Your clock spot: {compass}, 4 y from the centre. The Nisi pass on a touch: keep 2 y or more from everyone but your partner"));
        Assert.That(lines[0], Does.Contain("When the chakrams' bars show in the enemy list, go to your spot at the edge")
                                  .And.Contain("then come back to your clock spot"));
    }

    [Test]
    public void TheMainTankIsToldToCrossTheMiddleForBruteJusticeAndTakeTheNorthWallWithTheLightningBesideIt()
        => Assert.That(Plan(MainTank, JobId.Warrior).ChatLines(ChakramsOnly)[1], Is.EqualTo(
            "Your Brute Justice: he stays put while you are within 9 y of him, and beyond that walks after you until he is 8 y from you, "
            + "and after each of his casts he holds still for two seconds. As he lands, walk through the centre to 8 y past it and wait there "
            + "until he has walked onto the centre (he sets off once he turns targetable, 3 s after he lands); then go to your clock spot north. "
            + "Take him with you for the chakrams. Once you and M1 carry the same colour, go to the north wall, at the edge past A: "
            + "whoever has Compressed Lightning stands at the edge 4 to 5 y beside you, and only the two of you may be within 8 y of it as it runs out"));

    [Test]
    public void TheOffTankIsToldToBaitSpinCrusherSouthOfCruiseChaserAndStepToHisEastSide([Values(JobId.Paladin, JobId.WhiteMage)] JobId job)
    {
        var line = Plan(OffTank, job).ChatLines(ChakramsOnly)[1];

        Assert.That(line, Does.StartWith("Your Cruise Chaser: he stays put while you are within 8.5 y of him"));
        Assert.That(line, Does.Contain("Once you and R1 carry the same colour, stand 5 to 6 y due south of him before Spin Crusher's bar"));
        Assert.That(line, Does.EndWith("Step out to his east side as the bar shows: it pushes a tank it hits a few yalms back"));
        Assert.That(line, Does.Not.Contain("cooldown"), "Spin Crusher kills no tank seat, on any job");
    }

    [TestCase(RegenHealer, "M2")]
    [TestCase(ShieldHealer, "R2")]
    public void AHealerIsToldToStandForThePassAndWhereTheWaterGoes(PartyRole seat, string partner)
    {
        var line = Plan(seat, JobId.Scholar).ChatLines(ChakramsOnly)[1];

        Assert.That(line, Does.StartWith($"Stand still for the pass: {partner} comes to you. Once you both carry the colour, go: if Compressed Water is on you, onto D; if not, 4 y north of D."));
        Assert.That(line, Does.Contain("stay on D as it goes off until the tornado rises under you").And.Contain("leave the moment it goes off, straight north"));
    }

    // Each melee is told its own side of Brute Justice, as the bots stand: M1 at his 135, or 150 where he rests just east
    // of the main tank's walk north, and M2 at his 225, or 90 there.
    [TestCase(MeleeDpsA, "the main tank", false, "south-east of him, or, where he rests just east of the main tank's walk north, south-south-east of him")]
    [TestCase(MeleeDpsB, "H1", false, "south-west of him, or, where he rests just east of the main tank's walk north, due east of him, clear of that walk")]
    [TestCase(PhysRangedDps, "the off tank", true, "south")]
    [TestCase(CasterDps, "H2", true, "south-east")]
    public void ADamageDealerIsToldItsPassAndWhereTheLightningOrItsSplitSpotIs(PartyRole seat, string partner, bool ranged, string where)
    {
        var line = Plan(seat, JobId.Dragoon).ChatLines(ChakramsOnly)[1];

        Assert.That(line, Does.StartWith($"Your first pass: after Photon walk onto {partner}, the support counter-clockwise of you, until you both carry the colour"));
        Assert.That(line, Does.Contain("If Compressed Lightning is on you, take it to the main tank at the north wall"));
        if (ranged) Assert.That(line, Does.Contain("go up that side outside the melee").And.EndWith($"stack in the water, 4 y {where} of D, and as it goes off leave straight away from D on that side"));
        else Assert.That(line, Does.EndWith($"stand at the edge of Brute Justice's target circle where he rests: {where}; more than 8 y from the lightning"));
    }

    [Test]
    public void ARunOfEveryPartGivesEachPartsLinesInTheFightsOrder([Values] PartyRole seat)
    {
        var plan = Plan(seat, JobId.Warrior);
        var lines = plan.ChatLines(_ => true);

        Assert.That(lines, Has.Count.EqualTo(8));
        Assert.That(lines[0], Does.StartWith("Your clock spot"));
        Assert.That(lines.Skip(2).Take(2), Is.EqualTo(plan.PartsLines(TeaP2BjccPart.MissileCommand, _ => true)));
        Assert.That(lines.Skip(4).Take(3), Is.EqualTo(plan.PartsLines(TeaP2BjccPart.Verdict, _ => true)));
        Assert.That(lines[7], Is.EqualTo(plan.ChatLines(SuperJumpOnly).Single()));
    }

    // -- The Missile Command part --

    private static readonly Func<TeaP2BjccPart, bool> MissileCommandOnly = part => part == TeaP2BjccPart.MissileCommand;

    [Test]
    public void EverySeatIsToldItsMissileCommandDutiesAndToKeepOutOfTheGround([Values] PartyRole seat)
    {
        var lines = Plan(seat, JobId.WhiteMage).ChatLines(MissileCommandOnly);

        Assert.That(lines, Has.Count.EqualTo(2));
        Assert.That(lines[0], Does.StartWith("Missile Command: "));
        Assert.That(lines[1], Is.EqualTo("Keep out of the sludge (it slows you) and the ice, and away from where the second circles stood until the off tank has set both mines "
                                         + "off; keep 2 y from everyone but your partner, as in the first pass; with Compressed Water on you, take it to B"));
    }

    [Test]
    public void TheMainTankIsToldWhereToTakeTheIceAndThatM1AndTheLightningsHealerComeToItAfter()
    {
        var line = Plan(MainTank, JobId.Warrior).ChatLines(MissileCommandOnly)[0];

        Assert.That(line, Does.StartWith("Missile Command: hold Brute Justice at the north wall. If the ice marker comes on you, take it to the tornado on D"));
        Assert.That(line, Does.Contain("8 to 10 y from its centre").And.Contain("As the ice lands, walk straight back to the north wall"));
        Assert.That(line, Does.EndWith("(east of you; west if you stand more than about 3 y east of A)"));
    }

    // A tank's job has a tank's cooldowns, which each mine asks for; another job's has none, and is asked for none.
    [TestCase(JobId.Gunbreaker, true)]
    [TestCase(JobId.Scholar, false)]
    public void TheOffTankIsToldToSetOffBothMinesAndOnATanksJobWithACooldown(JobId job, bool asksForACooldown)
    {
        var line = Plan(OffTank, job).ChatLines(MissileCommandOnly)[0];

        Assert.That(line, Does.StartWith("Missile Command: as its bar shows, take Cruise Chaser to the south wall, west of C: you and R1 must be the two farthest from Brute Justice"));
        Assert.That(line, Does.Contain("each goes off, showing its blast, as you walk onto where its circle was"));
        Assert.That(line.Contains("each needs a cooldown up, and an invulnerability does not take you through it"), Is.EqualTo(asksForACooldown));
        Assert.That(line, Does.Contain("then wait about 5 y east of where R1's mine was: R1 comes to you there"), "where the bots' off tank waits, clear of R1's sludge");
        Assert.That(line, Does.EndWith("A mine nobody has set off about 7 s after the ice wipes the party"));
    }

    // R2 takes the water's slot its carrier leaves, and with another seat carrying it, whose two slots the other healer and
    // R1 take, goes back to its stack spot by H2.
    [Test]
    public void R2IsToldItsPlaceInTheSecondWaterByWhoCarriesIt()
        => Assert.That(Plan(CasterDps, JobId.BlackMage).ChatLines(MissileCommandOnly)[0],
            Does.EndWith("if the healer has it, 4 y from B toward waymark 1, if R1 has it, halfway from B to waymark 2, and if anyone else has it, 3.5 y south of where H2 stood for Enumeration"));

    // The same line whether the run started at J Kick or, as a headless run's pin starts one, at Missile Command.
    [TestCase(true)]
    [TestCase(false)]
    public void ThePhysicalRangedIsToldToBaitAtTheSouthWallAndToWaitForBothMines(bool startsHere)
    {
        var line = Plan(PhysRangedDps, JobId.Bard).PartsLines(TeaP2BjccPart.MissileCommand, part => part == TeaP2BjccPart.MissileCommand || !startsHere)[0];

        Assert.That(line, Does.StartWith("Missile Command: as its bar shows, stand at the south wall, east of C and of the off tank. When the first circle shows under you"));
        Assert.That(line, Does.Contain("until the off tank has set off both").And.EndWith("halfway from B to waymark 2 (on B with Compressed Water)"));
    }

    // A player's run starts at J Kick: a run that starts later, a headless run's pin, is told as each part begins what a run
    // from J Kick is told then.
    [Test]
    public void NoPartsLinesHangOnWhereTheRunStarted([Values] PartyRole seat)
    {
        var job = seat switch
        {
            MainTank or OffTank => JobId.Warrior,
            RegenHealer or ShieldHealer => JobId.WhiteMage,
            MeleeDpsA or MeleeDpsB => JobId.Dragoon,
            PhysRangedDps => JobId.Bard,
            _ => JobId.BlackMage,
        };
        Assert.Multiple(() =>
        {
            foreach (var part in Enum.GetValues<TeaP2BjccPart>())
                Assert.That(Plan(seat, job).PartsLines(part, new TeaP2BjccParts(part, TeaP2BjccPart.SuperJump).Plays),
                    Is.EqualTo(Plan(seat, job).PartsLines(part, TeaP2BjccParts.Whole.Plays)), $"{part}");
        });
    }

    // In a run that goes on into Missile Command, R1's Chakrams line tells it to leave the north wall as the first lightning
    // goes off, if it carries it: its bait at the south wall is the farthest anyone walks there.
    [Test]
    public void APhysicalRangedWithTheFirstLightningIsToldToLeaveForTheSouthWallAsItGoesOffWhenMissileCommandFollows()
    {
        const string leave = "once it has gone off leave the north wall at once for the south wall, east of C: you bait Missile Command there";
        var plan = Plan(PhysRangedDps, JobId.Bard);

        Assert.Multiple(() =>
        {
            Assert.That(plan.PartsLines(TeaP2BjccPart.Chakrams, part => part <= TeaP2BjccPart.MissileCommand)[1], Does.Contain(leave));
            Assert.That(plan.ChatLines(ChakramsOnly)[1], Does.Not.Contain(leave), "with the Chakrams part alone");
            foreach (var seat in PerRole.All.Where(seat => seat != PhysRangedDps))
                Assert.That(Plan(seat, JobId.Warrior).PartsLines(TeaP2BjccPart.Chakrams, _ => true)[1], Does.Not.Contain("bait Missile Command"), $"{seat}");
        });
    }

    [TestCase(RegenHealer, "Missile Command: wait west of the middle", "M2 comes to you there")]
    [TestCase(ShieldHealer, "Missile Command: wait north-east of the middle", "R2 comes to you there")]
    [TestCase(MeleeDpsA, "Missile Command: wait 6 y north-east of the middle until the markers show", "walk onto the main tank at the north wall")]
    [TestCase(MeleeDpsB, "Missile Command: wait 6.5 y north-west of the middle, just north-west of the left stack's centre, until the markers show", "walk onto H1")]
    [TestCase(CasterDps, "Missile Command: wait north-east of the middle, about 5 y south-west of H2, until the markers show", "walk onto H2")]
    public void TheHealersAndTheirPartnersAreToldWhereToWaitAndToPassAgainOnceEnumerationHasGoneOff(PartyRole seat, string starts, string pass)
    {
        var line = Plan(seat, JobId.WhiteMage).ChatLines(MissileCommandOnly)[0];

        Assert.That(line, Does.StartWith(starts));
        Assert.That(line, Does.Contain(pass));
    }

    // Each seat's stack for each pair of 3.1: H1, M2 and M1 left and H2, R2 and R1 right, M1 and R1 trading for a pair of one
    // stack's damage dealers; the tanks in neither.
    [TestCase(MeleeDpsA, MeleeDpsB, true)]
    [TestCase(MeleeDpsA, PhysRangedDps, false)]
    [TestCase(MeleeDpsA, CasterDps, false)]
    [TestCase(MeleeDpsB, PhysRangedDps, false)]
    [TestCase(MeleeDpsB, CasterDps, false)]
    [TestCase(PhysRangedDps, CasterDps, true)]
    public void EachSeatTakesItsStackForThePair(PartyRole first, PartyRole second, bool trade)
    {
        IReadOnlyList<PartyRole> marked = [first, second];
        var left = TeaP2BjccPlan.Stack.Left;
        var right = TeaP2BjccPlan.Stack.Right;

        Assert.That(PerRole.All.Select(seat => TeaP2BjccPlan.TrioOf(seat, marked)), Is.EqualTo(new TeaP2BjccPlan.Stack?[]
        {
            null, null, left, right, trade ? right : left, left, trade ? left : right, right,
        }));
        Assert.That(marked.Select(seat => TeaP2BjccPlan.TrioOf(seat, marked)).Distinct().Count(), Is.EqualTo(2), "one marked in each stack");
    }

    [TestCase(MainTank, MeleeDpsB, CasterDps, "Enumeration on M2 and R2: stay out of both")]
    [TestCase(MeleeDpsB, MeleeDpsB, CasterDps, "Enumeration on M2 and R2: you are marked: stand on the left stack's centre, about 5 y north-west of the middle")]
    [TestCase(CasterDps, MeleeDpsB, CasterDps, "Enumeration on M2 and R2: you are marked: stand on the right stack's centre, about 4 y north of waymark 1")]
    [TestCase(RegenHealer, MeleeDpsB, CasterDps, "Enumeration on M2 and R2: join the left stack, on its south-west side: the left stack's centre")]
    [TestCase(ShieldHealer, MeleeDpsA, PhysRangedDps, "Enumeration on M1 and R1: join the right stack, on its north-east side")]
    [TestCase(MeleeDpsA, MeleeDpsB, CasterDps, "Enumeration on M2 and R2: join the left stack, on its east side")]
    [TestCase(PhysRangedDps, MeleeDpsB, CasterDps, "Enumeration on M2 and R2: join the right stack, on its south-west side")]
    [TestCase(MeleeDpsB, MeleeDpsA, PhysRangedDps, "Enumeration on M1 and R1: join the left stack, on its south-east side")]
    [TestCase(CasterDps, MeleeDpsA, PhysRangedDps, "Enumeration on M1 and R1: join the right stack, on its east side")]
    [TestCase(PhysRangedDps, MeleeDpsA, MeleeDpsB, "Enumeration on M1 and M2: join the left stack, on its east side")]
    [TestCase(MeleeDpsA, PhysRangedDps, CasterDps, "Enumeration on R1 and R2: join the right stack, on its south-west side")]
    public void TheMarkersLineNamesTheSeatsStackAndItsSide(PartyRole seat, PartyRole first, PartyRole second, string starts)
        => Assert.That(Plan(seat, JobId.WhiteMage).EnumerationLine([first, second]), Does.StartWith(starts));

    [TestCase(MeleeDpsA, MeleeDpsB, "melee")]
    [TestCase(PhysRangedDps, CasterDps, "ranged")]
    public void ATradeIsNamed(PartyRole first, PartyRole second, string on)
    {
        foreach (var seat in PerRole.All)
            Assert.That(Plan(seat, JobId.WhiteMage).EnumerationLine([first, second]), Does.EndWith($". Both are on {on}: M1 and R1 trade stacks"), $"{seat}");
        Assert.That(Plan(MeleeDpsA, JobId.Monk).EnumerationLine([MeleeDpsB, CasterDps]), Does.Not.Contain("trade"));
    }

    private static float Wrap(float degrees) => (degrees % 360f + 360f) % 360f;

    private static float Apart(float a, float b)
    {
        var d = Wrap(a - b);
        return d > 180f ? 360f - d : d;
    }
}
