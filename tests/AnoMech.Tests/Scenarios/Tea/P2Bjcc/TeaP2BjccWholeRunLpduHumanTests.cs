using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using Human = AnoMech.Tests.TeaP2BjccHuman;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The whole fight with the player's seat a human from the first frame (TeaP2BjccHuman has how it plays), from J Kick
// through Missile Command and the Verdict part to both bosses' fall in the Super Jump part, as a player meets each later
// part once P2 starts only at J Kick: each part's script plays on from where the part before left it, beside bots that
// went on through every part with it.
//
// In every seat, at either pace and on time or half a second late, on its spots, nobody may die from J Kick to the fall,
// and the human sets off on every walk it lives to see. A colour lost in any part is paid for at Gavel and a lone
// lightning carrier at the lightning's next go-off, so a run with nobody dead lost neither.
public class TeaP2BjccWholeRunLpduHumanTests
{
    // Each run plays the chakrams on the next axis by turns from the case's own first, the first Nisi on the supports and
    // on the damage dealers by turns, and the ice on the main tank for two runs and on the off tank for the next two: a
    // case's first four runs meet every axis, both groups and both ice tanks, each group with each. The debuffs, the aims,
    // the Enumeration pair, the Final Judgments and whom each water moves to are the seed's, each case's seeds its own.
    // HumanSeeds asks for more, as SunnySeeds does for the soak.
    private const int UsualSeeds = 4;
    private static int SeedCount => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static readonly TeaP2HumanPace[] Paces = Enum.GetValues<TeaP2HumanPace>();
    private static readonly TeaP2ChakramAxis[] Axes = Enum.GetValues<TeaP2ChakramAxis>();

    private static readonly Stage TheWholeFight = new() { First = Chakrams, Last = SuperJump };

    // Both bosses fall 28.3 s into the Super Jump part.
    private static readonly float TheFallAt = new TeaP2BjccParts(Chakrams, SuperJump).Start(SuperJump) + 28.3f;

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    private static IEnumerable<(int Seed, TeaP2ChakramAxis Axis, TeaP2NisiStartsOn Group, PartyRole IceOn)> Runs()
    {
        var salt = Salt(TestContext.CurrentContext.Test.FullName);
        var firstAxis = salt / 1000 % Axes.Length;
        return Enumerable.Range(0, SeedCount).Select(i => (17 * (i + 1) + salt, Axes[(firstAxis + i) % Axes.Length],
            i % 2 == 0 ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers, i / 2 % 2 == 0 ? PartyRole.MainTank : PartyRole.OffTank));
    }

    // A case's own offset to its seeds, the same on every machine.
    private static int Salt(string name)
    {
        var hash = 2166136261u;
        foreach (var c in name) hash = (hash ^ c) * 16777619u;
        return (int)(hash % 1000003u) * 1000;
    }

    private static IEnumerable<TestCaseData> EverySeatEitherPaceOnTimeOrLate()
        => from seat in PerRole.All
           from pace in Paces
           from late in new[] { 0f, 0.5f }
           select new TestCaseData(seat, pace, late).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late)");

    // A tank on its seat's own job presses Rampart for what asks a cooldown, or, with Rampart still recasting from the
    // mines, its job's own long one for the punch.
    [TestCaseSource(nameof(EverySeatEitherPaceOnTimeOrLate))]
    public void AHumanPlayingTheStratFromJKickToTheFallIsNeverCaught(PartyRole seat, TeaP2HumanPace pace, float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, axis, group, iceOn) in Runs())
        {
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(seat, pace, late), seed, stage: TheWholeFight, pin: o =>
            {
                o.Chakrams = axis;
                o.ChakramAims = null;
                o.NisiStartOn = group;
                o.FirstNisi = null;
                o.FirstWater = null;
                o.FirstLightning = null;
                o.FirstWaterMovesTo = null;
                o.IceTank = iceOn;
                o.EnumerationPair = null;
                o.VerdictColours = null;
                o.SecondWaterMovesTo = null;
                o.ThirdWaterMovesTo = null;
            });
            runs.Add($"seed {seed}, {axis}, the Nisi on the {group}, the ice on {iceOn}", run, Faults(run, human));
        }
        runs.AssertNoneLostBut();
    }

    // A melee walking on time stands in the first water for the split, as Missile Command's suite plays it, and the water
    // moves to it as it goes off: it takes the second water to B in Missile Command, waits there in the Verdict part for
    // its tornado to rise under it, as its line says, and then stands alone on marker 4 for the third stacks, under the
    // water's Resistance Down; the bots take the third water without it. Nobody dies from J Kick to the fall.
    [Test]
    public void AMeleeThatTakesTheSecondWaterOutOfTheFirstIsNeverCaught([Values(PartyRole.MeleeDpsA, PartyRole.MeleeDpsB)] PartyRole seat)
    {
        var runs = new TeaP1HumanRuns();
        var verdictStart = new TeaP2BjccParts(Chakrams, SuperJump).Start(TeaP2BjccPart.Verdict);
        foreach (var (seed, axis, group, iceOn) in Runs())
        {
            PartyRole? carried = null;
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { StandsInTheFirstWater = true }, seed, stage: TheWholeFight, pin: o =>
            {
                o.Chakrams = axis;
                o.ChakramAims = null;
                o.NisiStartOn = group;
                o.FirstNisi = null;
                o.FirstWater = PartyRole.ShieldHealer;
                o.FirstLightning = seat == PartyRole.MeleeDpsA ? PartyRole.MeleeDpsB : PartyRole.MeleeDpsA;
                o.FirstWaterMovesTo = Stage.Order(seat);
                o.IceTank = iceOn;
                o.EnumerationPair = null;
                o.VerdictColours = null;
                o.SecondWaterMovesTo = null;
                o.ThirdWaterMovesTo = null;
            }, probe: p =>
            {
                if (p.Crossed(verdictStart + 4f)) carried = TeaP2BjccScenarioTests.Seat(Stage.Fight(p).Compressed.Carrier(TeaP2Element.Water));
            });
            var faults = Faults(run, human).ToList();
            if (carried != seat && run.Deaths.Count == 0) faults.Add($"the second water on {carried}, not on {seat}");
            runs.Add($"seed {seed}, {axis}, the Nisi on the {group}, the ice on {iceOn}", run, faults);
        }
        runs.AssertNoneLostBut();
    }

    // What every run is held to beside its deaths: it played on to the fall, and the human set off on every walk it lived
    // to see.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human)
    {
        if (run.Passed && run.Elapsed < TheFallAt) yield return $"the run ended at {F(run.Elapsed)}, before the fall at {F(TheFallAt)}";
        if (run.Deaths.All(death => death.Role != human.Seat))
            foreach (var walk in human.WalksNeverSetOffOn) yield return $"the human never set off on its walk at {walk}";
    }
}
