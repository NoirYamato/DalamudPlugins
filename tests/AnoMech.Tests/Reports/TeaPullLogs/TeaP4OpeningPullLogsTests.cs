using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP4TestPull;

namespace AnoMech.Tests;

public class TeaP4OpeningPullLogsTests
{
    [TestCase(Bgm, "Matches")]
    [TestCase(713u, "Differs")]
    public void TheMusicPlayingAtPZeroIsHeldToThePhasesBgm(uint bgm, string verdict)
    {
        var findings = Findings(new TeaP4OpeningPullLogs(), TeaP4TestPull.Of([Director(P(-51.7), ActMusic.ChangeMusic, bgm)]));

        Assert.That(findings.Named("The music playing at P 0").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // Each slot's last line by P 0 counts: one the phase set after the zone's own is held to the phase's.
    [TestCase(0x00200001u, "Matches")]
    [TestCase(0x00080004u, "Differs")]
    public void EachSlotsLastLineByPZeroIsHeldToWhatARunSets(uint slotTwo, string verdict)
    {
        var lines = TeaP4OpeningPullLogs.SimSlots.Select(s => MapEffect(P(-60), s.Value, s.Key)).Append(MapEffect(P(-5), slotTwo, 2));

        var finding = Findings(new TeaP4OpeningPullLogs(), TeaP4TestPull.Of(lines)).Named("The arena's slots at P 0");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    [Test]
    public void HeStandsInTheMiddleFacingNorth()
    {
        var pull = TeaP4TestPull.Of([Placed(P(0), Alexander, Centre, MathF.PI), Cast(P(10.1), Alexander, P4ActionId.FinalWord, 4f)]);

        Assert.That(Findings(new TeaP4OpeningPullLogs(), pull).Named("His spot and facing").Verdict, Is.EqualTo(Verdict.Matches));
    }

    [Test]
    public void EnigmaCodexMissingOnALivingPlayerDiffers()
    {
        var pull = TeaP4TestPull.Of(Enumerable.Range(1, 7).Select(seat => Gains(P(-200), Scenarios.Tea.TeaConstants.StatusId.EnigmaCodex, 9999f, Player(seat), Player(seat))));

        Assert.That(Findings(new TeaP4OpeningPullLogs(), pull).Named("Enigma Codex").Verdict, Is.EqualTo(Verdict.Differs));
    }
}
