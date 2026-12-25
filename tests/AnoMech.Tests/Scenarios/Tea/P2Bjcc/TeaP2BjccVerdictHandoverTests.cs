using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Human = AnoMech.Tests.TeaP2BjccHuman;
using Roll = AnoMech.Tests.TeaP2BjccVerdictLpduMarginTests.Roll;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Verdict part's two handovers, with bots alone but where a case seats a human: a run from Missile Command against a
// start at Verdict, and a run from Verdict, at the Gavel line-up, against what the Super Jump part needs and what a start
// there puts in place; the whole fight from J Kick; and a run from Verdict and one from Super Jump pinned by seed as the
// parts were built.
public class TeaP2BjccVerdictHandoverTests
{
    private static readonly TeaP2BjccParts FromMissileCommand = new(TeaP2BjccPart.MissileCommand, TeaP2BjccPart.Verdict);
    private static readonly TeaP2BjccParts AStartAtVerdict = new(TeaP2BjccPart.Verdict, TeaP2BjccPart.Verdict);
    private static readonly TeaP2BjccParts FromVerdict = new(TeaP2BjccPart.Verdict, TeaP2BjccPart.SuperJump);

    // Where the Verdict part begins in a run from Missile Command, and the Super Jump part in a run from Verdict; each run
    // is read 0.05 s before its boundary, and a start 0.05 s after its own.
    private static readonly float VerdictBegins = FromMissileCommand.Start(TeaP2BjccPart.Verdict);
    private static readonly float SuperJumpBegins = FromVerdict.Start(TeaP2BjccPart.SuperJump);
    private const float ReadFromTheBoundary = 0.05f;
    private const float ThePlannerStandsDownAt = 57.05f;

    // Every bot on its spot for the punch: R1's walk to the east wall from the farthest place in the line-up, blue's, the
    // longest at 27.5 y, ends by 4.8. A bot's 0.3 y jitter, or its 0.15 y on a bait, and a frame's step.
    private const float TheBotsAreOnTheirSpotsBy = 5f;
    private const string BruteJustice = "Brute Justice", CruiseChaser = "Cruise Chaser";
    private static readonly PartyRole[] OnABait = [MainTank, OffTank, PhysRangedDps];
    private const float Tolerance = 0.45f;
    private const float BaitTolerance = 0.3f;

    // Both groups the first Nisi land on, each ice tank and the second water's carrier each of its three: twelve rolls,
    // the chakrams' axis by turns, so each ice tank meets every axis and Brute Justice every spot Missile Command leaves
    // him on; the first water's healer, the first lightning, the third water's carrier and the Final Judgments changing
    // from one to the next, the player's seat by turns.
    private static IEnumerable<TestCaseData> TheRolls()
    {
        var i = 0;
        var axes = Enum.GetValues<TeaP2ChakramAxis>();
        foreach (var onSupports in new[] { true, false })
        foreach (var iceOn in new[] { MainTank, OffTank })
        for (var second = 0; second < 3; second++)
        {
            var firstWater = i % 2 == 0 ? RegenHealer : ShieldHealer;
            PartyRole[] trio = [firstWater == RegenHealer ? ShieldHealer : RegenHealer, PhysRangedDps, CasterDps];
            var secondWater = trio[second];
            var thirdWater = trio.Where(seat => seat != secondWater).ElementAt(i / 3 % 2);
            var lightning = TeaP2BjccPlan.DamageDealers.Where(seat => seat != secondWater).ElementAt(i % 3);
            var roll = new Roll(onSupports, axes[i % axes.Length], iceOn, firstWater, lightning, secondWater, thirdWater, i % 8);
            var player = PerRole.All[(3 * i + 1) % 8];
            yield return new TestCaseData(roll, player).SetName($"{{m}}({roll}, player {player})");
            i++;
        }
    }

    // -- Into the Verdict part --

    // What stands as one part hands over, read `ReadFromTheBoundary` from it: the fight's state, both bosses' targets (a
    // start gives them at 0.5), the gaol's and the grown ice's centres and when the ice fades after the boundary.
    private sealed record AtTheBoundary(TeaP2BjccSnapshot Snapshot, float SecondsToTheBoundary, (PartyRole? BruteJustice, PartyRole? CruiseChaser) Targets,
        Vector2? Gaol, Vector2? Ice, float IceFadesAfterTheBoundary);

    private static (ScenarioRun Run, AtTheBoundary? Read) Read(Roll roll, PartyRole player, int seed, TeaP2BjccParts parts, float boundary)
    {
        var aStart = boundary == 0f;
        var readAt = aStart ? ReadFromTheBoundary : boundary - ReadFromTheBoundary;
        var targetsAt = aStart ? 0.55f : readAt;
        TeaP2BjccSnapshot? snapshot = null;
        (PartyRole?, PartyRole?) targets = default;
        Vector2? gaol = null, ice = null;
        var iceFades = float.NaN;
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = boundary + 1.5f,
            Overrides = o =>
            {
                var overrides = (TeaP2BjccStateOverrides)o;
                roll.Stage.Pin(overrides);
                overrides.Parts = (parts.First, parts.Last);
            },
            Probe = p =>
            {
                var fight = Stage.Fight(p);
                if (p.Crossed(readAt))
                {
                    snapshot = TeaP2BjccSnapshot.Of(p);
                    gaol = fight.Gaol.Stands && fight.Gaol.StandsOn is { } standsOn ? Flat(standsOn) : null;
                    ice = fight.Ice.GrownStands && fight.Ice.LandedOn is { } landedOn ? Flat(landedOn) : null;
                }
                if (p.Crossed(targetsAt)) targets = (Seat(fight.BruteJustice.Target), Seat(fight.CruiseChaser.Target));
                if (float.IsNaN(iceFades) && p.Time > readAt && !fight.Ice.GrownStands) iceFades = p.Time - boundary;
            },
        });
        return (run, snapshot is null ? null : new AtTheBoundary(snapshot, boundary - readAt, targets, gaol, ice, iceFades));
    }

    // A run from Missile Command against a start at Verdict on one seed, every second counted to the boundary: both bosses
    // within 0.6 y and 10 degrees, on the main tank's seat and the off tank's; the gaol and the grown ice within 0.5 y, the
    // ice fading within 0.1 s; no tornado; the same seats holding the same Nisi, their seconds within 0.6 s; the same
    // carriers of both compressed debuffs and both Resistance Downs, their seconds within 0.1 s; every seat within 0.6 y.
    [TestCaseSource(nameof(TheRolls))]
    public void ARunFromMissileCommandHandsOverWhatAStartAtVerdictBeginsWith(Roll roll, PartyRole player)
    {
        var seed = Random.Shared.Next();
        var (run, left) = Read(roll, player, seed, FromMissileCommand, VerdictBegins);
        var (start, opens) = Read(roll, player, seed, AStartAtVerdict, 0f);

        Assert.That(run.Passed, run.ToString);
        Assert.That(start.Passed, start.ToString);
        Assert.That(left, Is.Not.Null, "the run read as Missile Command ends");
        Assert.That(opens, Is.Not.Null, "the start read as it opens");
        var problems = new List<string>();
        void Near(string what, float value, float expected, float within)
        {
            if (!(MathF.Abs(value - expected) <= within)) problems.Add($"{what}: {F(value)} against {F(expected)}, not within {F(within)}");
        }
        void At(string what, Vector2? value, Vector2? expected, float within)
        {
            if (value is not { } a || expected is not { } b) problems.Add($"{what}: {value} against {expected}");
            else if (Vector2.Distance(a, b) > within) problems.Add($"{what}: {a} against {b}, {F(Vector2.Distance(a, b))} y apart");
        }

        var (a, b) = (left!.Snapshot, opens!.Snapshot);
        var (aTo, bTo) = (left.SecondsToTheBoundary, opens.SecondsToTheBoundary);
        At("Brute Justice", a.BruteJustice.At, b.BruteJustice.At, 0.6f);
        At("Cruise Chaser", a.CruiseChaser.At, b.CruiseChaser.At, 0.6f);
        Near("Brute Justice's facing", Degrees(BearingOf(a.BruteJustice.Facing), BearingOf(b.BruteJustice.Facing)), 0f, 10f);
        Near("Cruise Chaser's facing", Degrees(BearingOf(a.CruiseChaser.Facing), BearingOf(b.CruiseChaser.Facing)), 0f, 10f);
        foreach (var (what, targets) in new[] { ("the run", left.Targets), ("the start", opens.Targets) })
            if (targets != (MainTank, OffTank)) problems.Add($"{what}'s targets: {targets}");
        At("the gaol", left.Gaol, opens.Gaol, 0.5f);
        At("the grown ice", left.Ice, opens.Ice, 0.5f);
        Near("the grown ice fading after the boundary", left.IceFadesAfterTheBoundary, opens.IceFadesAfterTheBoundary, 0.1f);
        if (a.Tornadoes.Count + b.Tornadoes.Count > 0) problems.Add($"tornadoes: {a.Tornadoes.Count} and {b.Tornadoes.Count}");
        foreach (var seat in a.Nisi.Keys.Union(b.Nisi.Keys))
        {
            if (!a.Nisi.TryGetValue(seat, out var x) || !b.Nisi.TryGetValue(seat, out var y) || x.Colour != y.Colour)
            {
                problems.Add($"{seat}'s Nisi: {(a.Nisi.ContainsKey(seat) ? a.Nisi[seat].Colour : "none")} against {(b.Nisi.ContainsKey(seat) ? b.Nisi[seat].Colour : "none")}");
                continue;
            }
            Near($"{seat}'s Nisi's seconds", x.SecondsLeft - aTo, y.SecondsLeft - bTo, 0.6f);
        }
        foreach (var (what, ofTheRun, ofTheStart) in new[] { ("compressed", a.Compressed, b.Compressed), ("Resistance Down", a.ResistanceDown, b.ResistanceDown) })
        foreach (var element in new[] { TeaP2Element.Water, TeaP2Element.Lightning })
        {
            if (!ofTheRun.TryGetValue(element, out var x) || !ofTheStart.TryGetValue(element, out var y) || x.Seat != y.Seat)
            {
                problems.Add($"{element} {what}: {(ofTheRun.ContainsKey(element) ? ofTheRun[element].Seat : "nobody")} against {(ofTheStart.ContainsKey(element) ? ofTheStart[element].Seat : "nobody")}");
                continue;
            }
            Near($"{element} {what}'s seconds", x.SecondsLeft - aTo, y.SecondsLeft - bTo, 0.1f);
        }
        foreach (var seat in PerRole.All) At(seat.ToString(), a.Seats.TryGetValue(seat, out var x) ? x : null, b.Seats.TryGetValue(seat, out var y) ? y : null, 0.6f);
        Assert.That(problems, Is.Empty, () => $"{roll}, player {player}, seed {seed}:{Environment.NewLine}{string.Join(Environment.NewLine, problems)}");
    }

    // -- Into the Super Jump part --

    // A run from Verdict read 0.05 s before the Super Jump part begins: nothing carried by anyone (no Nisi, Final Judgment,
    // Penalty III, compressed debuff or Resistance Down), no gaol and no tornado, the planner given nothing since it stood
    // down and nobody on its way, both bosses alive, at rest, free of every hold and on their tanks, and every seat within
    // 0.6 y of its place in the line-up: a carrier on its colour's, a partner half a yalm north or south of it, by the side
    // it joins from. The Super Jump part then plays on, and nobody dies.
    [TestCaseSource(nameof(TheRolls))]
    public void ARunFromVerdictHandsTheSuperJumpPartTheGavelLineUp(Roll roll, PartyRole player)
    {
        var seed = Random.Shared.Next();
        var problems = new List<string>();
        var read = false;
        var stage = roll.StageTo(TeaP2BjccPart.SuperJump);
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            Overrides = o => stage.Pin((TeaP2BjccStateOverrides)o),
            Probe = p =>
            {
                if (!p.Crossed(SuperJumpBegins - ReadFromTheBoundary)) return;
                read = true;
                problems.AddRange(WhatTheLineUpHandsOver(p, stage));
            },
        });

        var context = $"{roll}, player {player}, seed {seed}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(read, Is.True, "read as the Verdict part ends");
        Assert.That(problems, Is.Empty, () => $"{context}:{Environment.NewLine}{string.Join(Environment.NewLine, problems)}");
    }

    private static IEnumerable<string> WhatTheLineUpHandsOver(ScenarioProbe p, Stage stage)
    {
        var fight = Stage.Fight(p);
        var state = Stage.Scenario(p).State!;
        var traffic = ((TeaP2BjccLpduAi)Stage.Scenario(p).AiStrats[LpduStrat]).Traffic;
        ushort[] carried =
        [
            .. Enum.GetValues<TeaP2NisiColour>().SelectMany(colour => new[] { TeaP2Nisi.StatusOf(colour), TeaP2Nisi.JudgmentStatusOf(colour) }),
            P2StatusId.FinalJudgmentPenaltyIII,
            .. new[] { TeaP2Element.Water, TeaP2Element.Lightning }.SelectMany(element => new[] { TeaP2Compressed.StatusOf(element), TeaP2Compressed.ResistanceDownOf(element) }),
        ];
        foreach (var seat in PerRole.All)
        {
            if (p.Member(seat) is not { } member || !member.IsAlive())
            {
                yield return $"{seat} is dead";
                continue;
            }
            if (carried.Where(member.HasStatus).ToList() is { Count: > 0 } statuses) yield return $"{seat} still carries {string.Join(", ", statuses)}";
            if (traffic?.IsOnItsWay(seat) == true) yield return $"{seat} still on its way";
            var role = TeaP2BjccPlan.LineUpRole(seat, state, stage.ThirdStacks);
            var place = Stage.PlaceOf(role.Colour) + (role.JoinsCarrier is null ? Vector2.Zero : new Vector2(0f, role.FromTheNorth ? -0.5f : 0.5f));
            var off = Vector2.Distance(Flat(member.Position), place);
            if (off > 0.6f) yield return $"{seat} on {Flat(member.Position)}, {F(off)} y from its place in the line-up {place}";
        }
        if (fight.Compressed.Carrier(TeaP2Element.Water) is not null || fight.Compressed.Carrier(TeaP2Element.Lightning) is not null)
            yield return "a compressed debuff still has a carrier";
        if (fight.Gaol.Stands) yield return "the gaol still stands";
        if (fight.Tornadoes.Any(tornado => !tornado.Gone)) yield return "a tornado still stands";
        if (traffic is null) yield return "no planner";
        else if (traffic.Moves.Where(move => move.At > ThePlannerStandsDownAt).ToList() is { Count: > 0 } late)
            yield return $"the planner moved {string.Join(", ", late.Select(move => $"{move.Seat} at {F(move.At)}"))} after it stood down";
        foreach (var (boss, tank) in new[] { (fight.BruteJustice, MainTank), (fight.CruiseChaser, OffTank) })
        {
            if (boss.Enemy is not { } enemy || !enemy.IsAlive()) yield return "a boss is gone";
            else if (enemy.MoveDestination is not null || enemy.AnimationLock || Seat(boss.Target) != tank)
                yield return $"a boss walking {enemy.MoveDestination is not null}, held {enemy.AnimationLock}, on {Seat(boss.Target)}";
        }
    }

    // The split strat board's own roll (the stage's pins), on eight seeds with the player's seat by turns, read 0.05 s
    // before the Super Jump part begins, against a start there read 0.05 s in: every seat within 0.6 y of where the start
    // puts it and Cruise Chaser within 1.0 y, turned the same within 10 degrees. Brute Justice rests where the main tank's
    // walk beside the line-up leaves him, which the traffic it waits for on its way can move by yalms: at least half of the
    // eight within 0.6 y of the start's spot, and each within 2.7 y.
    [Test]
    public void ARunFromVerdictOnTheBoardsRollStandsWhereAStartAtSuperJumpOpens()
    {
        var opens = new Dictionary<string, (Vector2 At, float Facing)>();
        var start = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, 1, new ScenarioRunOptions
        {
            StopAt = 0.2f,
            Overrides = o => new Stage().Pin((TeaP2BjccStateOverrides)o),
            Probe = p =>
            {
                if (p.Crossed(ReadFromTheBoundary)) Stands(p, opens);
            },
        });
        Assert.That(start.Passed, start.ToString);

        var problems = new List<string>();
        var bruteJustice = new List<float>();
        for (var seed = 1; seed <= 8; seed++)
        {
            var hands = new Dictionary<string, (Vector2 At, float Facing)>();
            var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
            {
                PlayerRole = PerRole.All[seed - 1],
                StopAt = SuperJumpBegins + 0.1f,
                Overrides = o => new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.SuperJump }.Pin((TeaP2BjccStateOverrides)o),
                Probe = p =>
                {
                    if (p.Crossed(SuperJumpBegins - ReadFromTheBoundary)) Stands(p, hands);
                },
            });
            if (!run.Passed) problems.Add(run.ToString());
            foreach (var seat in PerRole.All.Select(seat => seat.ToString()))
                if (Vector2.Distance(hands[seat].At, opens[seat].At) > 0.6f) problems.Add($"seed {seed}: {seat} on {hands[seat].At}, the start's {opens[seat].At}");
            var cruiseChaser = (Hands: hands[CruiseChaser], Opens: opens[CruiseChaser]);
            if (Vector2.Distance(cruiseChaser.Hands.At, cruiseChaser.Opens.At) > 1f || MathF.Abs(Degrees(cruiseChaser.Hands.Facing, cruiseChaser.Opens.Facing)) > 10f)
                problems.Add($"seed {seed}: Cruise Chaser on {cruiseChaser.Hands.At} facing {F(cruiseChaser.Hands.Facing)}, the start's {cruiseChaser.Opens.At} facing {F(cruiseChaser.Opens.Facing)}");
            var off = Vector2.Distance(hands[BruteJustice].At, opens[BruteJustice].At);
            bruteJustice.Add(off);
            if (off > 2.7f) problems.Add($"seed {seed}: Brute Justice on {hands[BruteJustice].At}, {F(off)} y from the start's");
        }

        TestContext.Out.WriteLine($"Brute Justice from the start's spot: {string.Join(", ", bruteJustice.Select(F))} y");
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems));
        Assert.That(bruteJustice.Count(off => off <= 0.6f), Is.GreaterThanOrEqualTo(4), "runs that rest Brute Justice within 0.6 y of the start's spot");
    }

    // Where every seat and both bosses stand, and which way each faces, by name.
    private static void Stands(ScenarioProbe p, Dictionary<string, (Vector2 At, float Facing)> into)
    {
        foreach (var seat in PerRole.All) into[seat.ToString()] = (Flat(p.Member(seat)!.Position), BearingOf(p.Member(seat)!.Rotation));
        var fight = Stage.Fight(p);
        into[BruteJustice] = (Flat(fight.BruteJustice.Position()), BearingOf(fight.BruteJustice.Enemy!.Rotation));
        into[CruiseChaser] = (Flat(fight.CruiseChaser.Position()), BearingOf(fight.CruiseChaser.Enemy!.Rotation));
    }

    // -- A human who leaves the line-up early --

    // The player's seat the bots' until 57.5, after Gavel's clearing and before the Super Jump part's first move at 60.6,
    // then a human that leaves the line-up at once for its spot for the punch, walking or sprinting, and plays the part on
    // as the strat does. Nobody dies, the human sets off on every walk of the part, and every bot is on its own spot for the
    // punch by the part's 5.0.
    [TestCaseSource(nameof(TheRolls))]
    public void AHumanThatLeavesTheLineUpEarlyLeavesTheBotsToTheSuperJumpPart(Roll roll, PartyRole player)
    {
        const float leaves = 57.5f;
        var pace = (int)player % 2 == 0 ? TeaP2HumanPace.Walking : TeaP2HumanPace.Sprinting;
        var problems = new List<string>();
        var (run, human) = Human.Play(new TeaP2BjccHumanPlay(player, pace, 0f) { AHumanFrom = leaves, LeavesTheGavelLineUpAt = leaves }, Random.Shared.Next(),
            stage: roll.StageTo(TeaP2BjccPart.SuperJump), probe: p =>
            {
                if (p.Crossed(SuperJumpBegins + TheBotsAreOnTheirSpotsBy)) problems.AddRange(BotsOffTheirSpotsForThePunch(p, player));
            });

        var context = $"{roll}, the human {player}, {pace}";
        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        problems.AddRange(human.WalksNeverSetOffOn.Select(walk => $"the human never set off on its walk at {walk}"));
        if (human.HeLandedOnIt is { } landedOnIt && landedOnIt != (player == PhysRangedDps)) problems.Add($"Brute Justice {(landedOnIt ? "landed" : "did not land")} on the human");
        Assert.That(problems, Is.Empty, () => $"{context}:{Environment.NewLine}{string.Join(Environment.NewLine, problems)}");
    }

    // Under godmode, on the board's roll, the first water's healer is a human from 34.3, after the third stacks, that
    // stays on its spot from them and never joins its carrier: Gavel finds its colour missing and kills everyone, which
    // godmode only reports, and its clearing takes every Nisi all the same, so nobody clashes in the Super Jump part. At
    // 57.5 it walks off for its spot for the punch. The planner stood down at 57.05: it moves nobody after that, so no bot
    // steps aside for the human or walks back to the line-up, and every bot is on its own spot for the punch by the part's
    // 5.0.
    [Test]
    public void UnderGodmodeAPartnerThatNeverJoinsAndThenLeavesTheLineUpLeavesTheBotsToTheSuperJumpPart()
    {
        var problems = new List<string>();
        IReadOnlyList<string> chat = [];
        var stillHeld = 0;
        var stage = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.SuperJump, GodMode = true };
        var play = new TeaP2BjccHumanPlay(ShieldHealer, TeaP2HumanPace.Walking, 0f) { AHumanFrom = 34.3f, LeavesTheGavelLineUpAt = 57.5f };
        var (run, _) = Human.Play(play, Random.Shared.Next(), stopAt: SuperJumpBegins + TheBotsAreOnTheirSpotsBy + 0.1f, stage: stage, probe: p =>
        {
            chat = p.Chat;
            var fight = Stage.Fight(p);
            if (p.Crossed(SuperJumpBegins)) stillHeld = PerRole.All.Count(seat => p.Member(seat) is { } member && fight.Nisi.Held(member) is not null);
            if (!p.Crossed(SuperJumpBegins + TheBotsAreOnTheirSpotsBy)) return;
            problems.AddRange(BotsOffTheirSpotsForThePunch(p, ShieldHealer));
            var human = Flat(p.Member(ShieldHealer)!.Position);
            if (Vector2.Distance(human, Stage.ForThePunch[ShieldHealer]) > Tolerance) problems.Add($"the human on {human}, not on its spot for the punch {Stage.ForThePunch[ShieldHealer]}");
            var traffic = ((TeaP2BjccLpduAi)Stage.Scenario(p).AiStrats[LpduStrat]).Traffic;
            if (traffic?.Moves.Where(move => move.At > ThePlannerStandsDownAt).ToList() is { Count: > 0 } late)
                problems.Add($"the planner moved {string.Join(", ", late.Select(move => $"{move.Seat} at {F(move.At)}"))} after it stood down");
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(chat.Any(line => line.Contains(TeaP2Nisi.NotHeldAsJudged)), Is.True, () => $"Gavel's wipe heard:{Environment.NewLine}{string.Join(Environment.NewLine, chat)}");
        Assert.That(stillHeld, Is.Zero, "seats still holding a Nisi as the Super Jump part begins");
        Assert.That(chat.Where(line => line.Contains(TeaP2Nisi.TookASecondNisi)), Is.Empty, "nobody clashes");
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems));
    }

    private static IEnumerable<string> BotsOffTheirSpotsForThePunch(ScenarioProbe p, PartyRole human)
    {
        foreach (var seat in PerRole.All.Where(seat => seat != human))
        {
            var stands = Flat(p.Member(seat)!.Position);
            var off = Vector2.Distance(stands, Stage.ForThePunch[seat]);
            if (off >= (OnABait.Contains(seat) ? BaitTolerance : Tolerance)) yield return $"{seat} on {stands}, {F(off)} y from its spot for the punch {Stage.ForThePunch[seat]}";
        }
    }

    // -- The whole fight, and the seeds --

    [Test]
    public void TheWholeFightFromJKickClearsWithBotsAlone([Range(1, 10)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            Overrides = o => ((TeaP2BjccStateOverrides)o).Parts = (TeaP2BjccPart.Chakrams, TeaP2BjccPart.SuperJump),
        });

        Assert.That(run.Passed, run.ToString);
    }

    // A run from Verdict plays what it played as the part was built. Each row was taken from that build, in a real run of
    // the seed, read 0.05 s before the Super Jump part begins: the Verdict part's rolls (whom the second water moves to,
    // the Final Judgments, whom the third moves to), the run's own stream by its next draw, the jitter stream's next draw
    // and where five seats stand. Nothing of the part draws from the run's own stream once the State is rolled; each
    // jittered move draws from the jitter stream, and where the five stand shows a change to any move. A change meant to
    // alter the part has to retake the rows; the Super Jump part's moves start after this read.
    [TestCase(1, "H1,H2,MT,M2,M1,R2,R1,OT MT=Gamma,OT=Alpha,H1=Delta,H2=Beta,M1=Beta,M2=Gamma,R1=Alpha,R2=Delta R1,H2,M2,MT,M1,H1,OT,R2", 248668, 267118, "-6.340 -0.072; -9.500 0.000; -0.594 0.097; -6.400 -0.500; -0.600 -0.500")]
    [TestCase(2, "R1,OT,R2,MT,M1,H2,H1,M2 MT=Delta,OT=Gamma,H1=Beta,H2=Alpha,M1=Gamma,M2=Beta,R1=Alpha,R2=Delta OT,M1,R1,H1,M2,MT,H2,R2", 771093, 781949, "-0.600 0.500; -6.400 -0.500; -3.500 0.500; -3.545 0.105; -0.490 -0.027")]
    [TestCase(3, "OT,R1,MT,R2,H2,M2,M1,H1 MT=Alpha,OT=Gamma,H1=Beta,H2=Delta,M1=Alpha,M2=Delta,R1=Gamma,R2=Beta MT,R2,M2,M1,H1,H2,OT,R1", 293519, 289990, "-9.434 0.105; -6.400 0.000; -3.424 -0.028; -0.600 -0.500; -3.500 0.500")]
    [TestCase(7, "MT,R1,H1,R2,H2,OT,M2,M1 MT=Alpha,OT=Beta,H1=Gamma,H2=Delta,M1=Gamma,M2=Alpha,R1=Delta,R2=Beta R1,OT,R2,M1,H2,M2,MT,H1", 383220, 983288, "-9.500 0.526; -3.500 -0.500; -6.400 0.500; -9.480 0.040; -3.484 0.132")]
    [TestCase(1234567, "R1,H1,M2,H2,R2,OT,M1,MT MT=Beta,OT=Alpha,H1=Delta,H2=Gamma,M1=Beta,M2=Gamma,R1=Alpha,R2=Delta M1,R1,M2,MT,H2,R2,H1,OT", 779105, 545744, "-3.538 -0.044; -9.500 0.000; -0.608 0.139; -6.400 -0.500; -0.600 -0.548")]
    public void ARunFromVerdictPlaysASeedAsItDidWhenThePartWasBuilt(int seed, string theRolls, int theStreamsNextDraw, int theJitterStreamsNextDraw, string fiveSeatsStand)
    {
        var (rolls, next, jitter, stand) = ("", -1, -1, "");
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            StopAt = SuperJumpBegins + 0.05f,
            Overrides = o => ((TeaP2BjccStateOverrides)o).Parts = (TeaP2BjccPart.Verdict, TeaP2BjccPart.SuperJump),
            Probe = p =>
            {
                if (!p.Crossed(SuperJumpBegins - ReadFromTheBoundary)) return;
                var s = Stage.Scenario(p).State!;
                rolls = string.Join(" ", Seats(s.SecondWaterMovesTo), string.Join(",", s.Verdict.Select(judged => $"{Short(judged.Seat)}={judged.Colour}")), Seats(s.ThirdWaterMovesTo));
                stand = FiveSeatsStand(p);
                next = p.World.Rng.Next(1_000_000);
                jitter = p.World.Stream("ai-jitter").Next(1_000_000);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((rolls, next, jitter, stand), Is.EqualTo((theRolls, theStreamsNextDraw, theJitterStreamsNextDraw, fiveSeatsStand)),
            $"[TestCase({seed}, \"{rolls}\", {next}, {jitter}, \"{stand}\")]");
    }

    // A run from Super Jump plays what it played as the part was built, read just before both fall: the run's own stream
    // by its next draw, the jitter stream's next draw, where Brute Justice landed and where five seats stand. The part rolls
    // nothing; a change meant to alter it has to retake the rows.
    [TestCase(1, 248668, 32831, "17.866 -0.060", "-16.708 -4.542; -17.280 -4.658; -16.627 3.993; -14.646 -0.567; -14.125 4.048")]
    [TestCase(2, 771093, 972779, "17.899 -0.067", "-16.817 -4.454; -17.360 -4.711; -16.457 4.080; -14.414 -0.728; -14.043 4.188")]
    [TestCase(3, 293519, 929944, "17.936 0.099", "-16.695 -4.495; -17.368 -4.815; -16.383 3.723; -14.904 -0.857; -13.959 4.187")]
    [TestCase(7, 383220, 441777, "18.121 0.035", "-16.647 -4.402; -17.502 -4.717; -16.314 3.893; -14.760 -0.965; -14.047 3.863")]
    [TestCase(1234567, 779105, 886740, "17.872 0.010", "-16.794 -4.419; -17.377 -4.712; -16.414 4.070; -14.886 -0.681; -14.150 4.105")]
    public void ARunFromSuperJumpPlaysASeedAsItDidWhenThePartWasBuilt(int seed, int theStreamsNextDraw, int theJitterStreamsNextDraw, string whereHeLanded,
        string fiveSeatsStand)
    {
        const float read = 28.25f;
        var (next, jitter, landed, stand) = (-1, -1, "", "");
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            StopAt = read + 0.05f,
            Overrides = o => ((TeaP2BjccStateOverrides)o).Parts = (TeaP2BjccPart.SuperJump, TeaP2BjccPart.SuperJump),
            Probe = p =>
            {
                if (!p.Crossed(read)) return;
                landed = Stage.Fight(p).BruteJusticeLandedOn is { } at ? Xz(Flat(at)) : "none";
                stand = FiveSeatsStand(p);
                next = p.World.Rng.Next(1_000_000);
                jitter = p.World.Stream("ai-jitter").Next(1_000_000);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((next, jitter, landed, stand), Is.EqualTo((theStreamsNextDraw, theJitterStreamsNextDraw, whereHeLanded, fiveSeatsStand)),
            $"[TestCase({seed}, {next}, {jitter}, \"{landed}\", \"{stand}\")]");
    }

    private static string FiveSeatsStand(ScenarioProbe p)
        => string.Join("; ", new[] { MainTank, OffTank, RegenHealer, MeleeDpsB, CasterDps }.Select(seat => Xz(Flat(p.Member(seat)!.Position))));

    private static string Xz(Vector2 at) => string.Create(CultureInfo.InvariantCulture, $"{at.X:F3} {at.Y:F3}");

    private static string Seats(IEnumerable<PartyRole> seats) => string.Join(",", seats.Select(Short));

    private static string Short(PartyRole seat) => seat switch
    {
        MainTank => "MT", OffTank => "OT", RegenHealer => "H1", ShieldHealer => "H2", MeleeDpsA => "M1", MeleeDpsB => "M2", PhysRangedDps => "R1", _ => "R2",
    };
}
