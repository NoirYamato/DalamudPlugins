using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;

namespace AnoMech.Tests;

public class TeaP1ActorsPullLogsTests
{
    [Test]
    public void TornadoesFifteenYalmsOutAreOnTheRing()
    {
        var findings = Findings(new TeaP1ActorsPullLogs(), Of(Tornadoes(19.6)));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("The tornado ring's radius").Measured, Does.StartWith("15.00 y (n=3"));
            Assert.That(findings.Named("The tornado ring's radius").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("The tornadoes' layout").Measured, Does.Contain("1 of 1 sets leave one quarter open: open east"));
        });
    }

    [Test]
    public void TheWaterIsTheObjectAddedOnATornadosSpot()
    {
        var water = Findings(new TeaP1ActorsPullLogs(), Of(
        [
            .. Tornadoes(19.6),
            Memory(19.6, "Add", 0x40000051, ("BNpcID", "1E9998"), ("PosX", "100.0000"), ("PosY", "85.0000")),
            Memory(19.6, "Add", 0x40000052, ("BNpcID", "1E9998"), ("PosX", "85.0000"), ("PosY", "100.0000")),
        ])).Named("A Liquid Rage's water");

        Assert.That((water.Measured, water.Verdict),
                    Is.EqualTo(("2 of 3 Liquid Rages have object 2005400 added on their spot as they appear", Verdict.Differs)));
    }

    [Test]
    public void TheLiquidsSpotBeforeThePullIsReadFromAPullLoggedFromItsStart()
    {
        var spot = Findings(new TeaP1ActorsPullLogs(), Of([]), Of([], [LiquidStands(LiquidMaxHp - 20000, 99.8f, 96f)])).Named("The Living Liquid before the pull");

        Assert.That(spot.Measured, Does.StartWith("(0.00, -15.00), facing"));
    }

    // A sample every tenth of a second: the first to read beyond the rim opens the count, and the 0 HP comes 0.3 s later.
    [Test]
    public void APlayerWhoGoesPastTheRimIsDeadAtOnce()
    {
        var rim = Findings(new TeaP1ActorsPullLogs(), Of(
        [
            StatusList(50.0, Player(1), 40000, new Vector2(100f, 81f)), StatusList(50.4, Player(1), 40000, new Vector2(100f, 80.2f)),
            StatusList(50.8, Player(1), 40000, new Vector2(100f, 79.4f)), StatusList(51.1, Player(1), 0, new Vector2(100f, 78.8f)),
        ])).Named("The rim");

        Assert.Multiple(() =>
        {
            Assert.That(rim.Measured, Does.StartWith("1 of 1 times a living player read beyond 20 y"));
            Assert.That(rim.Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    // The server sets each of the arena's seven slots on its own at a reset, as every run of the sim does at its start: a
    // reset with slot 3 at state 4 instead of 1 differs. A slot logged twice at one state is one state.
    [Test]
    public void EachResetsArenaSlotsAreHeldAgainstWhatEveryRunSets()
    {
        static string[] Reset(uint slot3) =>
        [
            LiquidStands(),
            .. new uint[] { 0x00010001, 0x00040004, slot3, 0x00040004, 0x00040004, 0x00040004, 0x00040004 }
                .Select((flags, i) => MapEffect(-10, flags, (uint)(i + 1))),
            MapEffect(-9, 0x00040004, 7),
        ];
        var asEveryRunSets = Findings(new TeaP1ActorsPullLogs(), Of([], Reset(0x00010001)), Of([], Reset(0x00010001))).Named("The arena's map effects");
        var slot3Differs = Findings(new TeaP1ActorsPullLogs(), Of([], Reset(0x00010001)), Of([], Reset(0x00040004))).Named("The arena's map effects");

        Assert.Multiple(() =>
        {
            Assert.That(asEveryRunSets.Sim, Is.EqualTo("set at every run's start: slot 1 00010001, slot 2 00040004, slot 3 00010001, slot 4 00040004, "
                                                       + "slot 5 00040004, slot 6 00040004, slot 7 00040004"));
            Assert.That(asEveryRunSets.Verdict, Is.EqualTo(Verdict.Matches), asEveryRunSets.Measured);
            Assert.That(slot3Differs.Verdict, Is.EqualTo(Verdict.Differs), slot3Differs.Measured);
            Assert.That(slot3Differs.Measured, Does.Contain("slot 3 00040004"));
        });
    }

    // A pull that reached J Kick leaves slot 7 as J Kick set it to the tail after its close, and the reset sets the slot
    // again: each slot is held at the state it was set to last.
    [Test]
    public void EachSlotIsHeldAtTheStateItWasSetToLastBeforeAPull()
    {
        var reset = Findings(new TeaP1ActorsPullLogs(), Of([],
        [
            LiquidStands(), MapEffect(-30, 0x00020004, 7),
            .. new uint[] { 0x00010001, 0x00040004, 0x00010001, 0x00040004, 0x00040004, 0x00040004, 0x00040004 }
                .Select((flags, i) => MapEffect(-10, flags, (uint)(i + 1))),
        ])).Named("The arena's map effects");

        Assert.That(reset.Verdict, Is.EqualTo(Verdict.Matches), reset.Measured);
    }

    // The barrier's object standing on the replay's spot as a pull opens, 15 y south of the centre, or a yalm off it.
    [TestCase("115.0000", true)]
    [TestCase("116.0000", false)]
    public void TheEntranceBarrierIsHeldAgainstTheReplaysSpot(string y, bool onTheSpot)
    {
        var barrier = Findings(new TeaP1ActorsPullLogs(), Of([],
        [
            LiquidStands(),
            Memory(-10, "Add", 0x40000060, ("BNpcID", Hex(TeaLogIds.EntranceBarrier)), ("PosX", "100.0000"), ("PosY", y)),
        ])).Named("The entrance barrier");

        Assert.Multiple(() =>
        {
            Assert.That(barrier.Sim, Is.EqualTo($"event object {TeaLogIds.EntranceBarrier} at (0.00, 15.00)"));
            Assert.That(barrier.Verdict, Is.EqualTo(onTheSpot ? Verdict.Matches : Verdict.Differs), barrier.Measured);
        });
    }

    [Test]
    public void TheNextTrackComesWithJKickAndTheFirstIsSetAgainOnlyBeforeAPull()
    {
        var track = Findings(new TeaP1ActorsPullLogs(), Of(
        [
            Hit(150, Chaser, P1ActionId.JKick, Player(1)), Director(150, ActMusic.ChangeMusic, 723),
        ], [LiquidStands(), Director(-20, ActMusic.ChangeMusic, 706)])).Named("The phase's track");

        Assert.Multiple(() =>
        {
            Assert.That(track.Measured, Does.StartWith("2 changes over 1 pulls, 0 of them as a pull opens: track 706, track 723"));
            Assert.That(track.Details, Has.Some.EndsWith("track 723, with J Kick"));
            Assert.That(track.Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    // A pull that wiped as J Kick went out leaves the next track to the tail after its close; the reset sets the first's
    // again, and the pull opens on that.
    [Test]
    public void APullOpensOnTheTrackSetLastBeforeIt()
    {
        var track = Findings(new TeaP1ActorsPullLogs(), Of([],
            [LiquidStands(), Director(-30, ActMusic.ChangeMusic, 723), Director(-20, ActMusic.ChangeMusic, 706)])).Named("The phase's track");

        Assert.Multiple(() =>
        {
            Assert.That(track.Measured, Does.EndWith("the track set last before a pull, track 706"));
            Assert.That(track.Verdict, Is.EqualTo(Verdict.Matches));
        });
    }
}
