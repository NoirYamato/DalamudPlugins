using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P5Delta;
using AnoMech.Scenarios.Top.P5Omega;
using AnoMech.Scenarios.Top.P5RunDynamis;
using AnoMech.Scenarios.Top.P5Sigma;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP5Constants;

namespace AnoMech.Tests;

// The whole of P5 as one run, on the phase's clock from Omega-M's arrival: Delta, Sigma and Omega on one Omega, with the
// Solar Rays and swings between them. A run from the start begins at 13.38 on that clock, so a time below is the
// phase's less 13.38 for a whole run, and less the part's FightClock for a later start. With the bots' tanks, a warrior
// main tank and a paladin off tank, the strat plays the tanks so:
//
//   phase  run    the strat and the fight
//   16.46   3.08  Omega-M on the main tank
//   17.0    3.62  the off tank's Provoke ahead of Solar Ray 1 (19.59), its Hallowed Ground at 21.6 for both hits
//   34.18  20.80  Delta
//  100.5   87.12  the tanks either side for Solar Ray 2 (101.48) on the off tank, the main tank's Provoke at 106.9 for
//                 the second hit (109.62)
//  114.28 100.90  Sigma
//  187.6  174.22  the main tank under Solar Ray 3 (190.85), its Holmgang at 192.5 for both hits
//  206.32 192.94  Omega
//  274.07 260.69  Solar Ray 4 on the main tank, the off tank's Provoke at 279.5 for the second hit (282.21)
//  289.45 276.07  Omega's warp to the middle, Blind Faith's bar at 290.68 with the party in front of it, its hit at 301.89
public class TopP5RunDynamisTests
{
    private const float WholeRunStarts = 13.38f;
    private const uint SolarRayFirstOfM = ActionId.SolarRay, SolarRayFirstOfF = ActionId.SolarRay_81AD;
    private const uint SolarRaySecondOfM = ActionId.SolarRay_7B01, SolarRaySecondOfF = ActionId.SolarRay_7B02;
    private static readonly uint[] FirstHits = [SolarRayFirstOfM, SolarRayFirstOfF];
    private static readonly uint[] SecondHits = [SolarRaySecondOfM, SolarRaySecondOfF];
    private const uint HallowedGround = 30;
    private const uint Holmgang = 43;
    private const uint Superbolide = 16152;

    private static readonly Vector2 UnderTheRay = new(0f, -5.7f);
    private static readonly Vector2 MainTankForASwap = new(-4.5f, -4f);
    private static readonly Vector2 OffTankForASwap = new(4.5f, -4f);

    private static float Run(float phase) => phase - WholeRunStarts;

    [Test]
    public void OneOmegaPlaysTheWholePhase()
    {
        var run = Play(null, Random.Shared.Next());

        Assert.That(run.Rows.Count(r => r["kind"] == "spawn" && r["id"] == $"{BNpcBaseId.OmegaMDynamis}"), Is.EqualTo(1));
    }

    // Each part plays its scenario's first strat, LPDU's in all three; Sigma's is upstream's under LPDU's name.
    [Test]
    public void EachPartPlaysItsScenariosLpduStrat()
    {
        var firsts = new IScenario[] { new TopP5DeltaScenario(), new TopP5SigmaScenario(), new TopP5OmegaScenario() }
            .Select(s => (s.AiStrats[0].Name, s.AiStrats[0].Group));

        Assert.That(firsts, Has.All.EqualTo(("[LPDU] Light PF", "EU")));
    }

    // The first hit leaves its tank vulnerable, so the second goes at the other tank unless the first takes both under
    // its invulnerability, which LPDU's sheet gives each pair of jobs at two of the four rays. Each finds its tank
    // alone. A tank seat on a job with no invulnerability plays as its bot's job would, the run pressing for it.
    [TestCase(null, null, "OT OT OT MT MT MT MT OT")]
    [TestCase(MainTank, JobId.DarkKnight, "OT OT OT MT MT MT MT OT")]
    [TestCase(MainTank, JobId.Gunbreaker, "OT OT MT MT MT OT OT MT")]
    [TestCase(MainTank, JobId.Paladin, "OT OT OT MT MT MT MT OT")]
    [TestCase(OffTank, JobId.Warrior, "MT OT OT OT MT MT MT OT")]
    [TestCase(OffTank, JobId.DarkKnight, "MT OT OT OT MT MT MT OT")]
    [TestCase(OffTank, JobId.Gunbreaker, "MT OT OT OT MT MT MT OT")]
    [TestCase(MainTank, JobId.WhiteMage, "OT OT OT MT MT MT MT OT")]
    [TestCase(OffTank, JobId.Scholar, "OT OT OT MT MT MT MT OT")]
    public void EachSolarRayGoesAtTheTanksTheSheetGivesTheirJobs(PartyRole? player, JobId? job, string tanks)
    {
        var run = Play(null, Random.Shared.Next(), player: player, job: job);
        var hits = Of(run, "ability", [.. FirstHits, .. SecondHits]);
        var shown = string.Join(", ", hits.Select(h => $"{h["id"]}@{Time(h):F2} -> {Seat(run, h["target"])} {h["detail"]}"));

        Assert.Multiple(() =>
        {
            Assert.That(string.Join(" ", hits.Select(h => Short(Seat(run, h["target"])))), Is.EqualTo(tanks), shown);
            Assert.That(Of(run, "ability", SecondHits).Select(Time),
                Is.EqualTo(TopP5RunDynamisScenario.SolarRays.Select(r => Run(r + TopP5RunDynamisScenario.SecondRayAfter))).Within(0.05f), shown);
            Assert.That(hits.Select(h => h["detail"]), Has.All.StartWith("hits=1 "), shown);
        });
    }

    // Omega-M's ray played on Omega-F's body, or the other way round, is another animation, a warp among them.
    [Test]
    public void EachRayIsTheOneOfTheFormOmegaWears()
    {
        var run = Play(null, Random.Shared.Next());

        Assert.That(Of(run, "ability", [.. FirstHits, .. SecondHits]).Select(h => uint.Parse(h["id"])), Is.EqualTo(new[]
        {
            SolarRayFirstOfM, SolarRaySecondOfM, SolarRayFirstOfM, SolarRaySecondOfM,
            SolarRayFirstOfF, SolarRaySecondOfF, SolarRayFirstOfF, SolarRaySecondOfF,
        }));
    }

    // The game's own tank-buster sign, on the first hit's tank as its bar starts; the second hit has no bar and no sign.
    [Test]
    public void EachRaysFirstHitMarksItsTankAsItsBarStarts()
    {
        var run = Play(null, Random.Shared.Next());
        var marks = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x22" && r["p"].Split(',')[0] == $"0x{LockonId.X_157:X}")
            .OrderBy(Time).ToList();
        var bars = Of(run, "cast", FirstHits);

        Assert.That(marks.Select(m => $"{Time(m):F2} {Seat(run, m["actor"])}"),
            Is.EqualTo(bars.Select(b => $"{Time(b):F2} {Seat(run, b["target"])}")));
        Assert.That(marks, Has.Count.EqualTo(TopP5RunDynamisScenario.SolarRays.Length));
    }

    // And no other warp of Omega's own between the parts.
    [Test]
    public void OmegaWarpsToTheMiddleRightBeforeEachRunDynamisCast()
    {
        var run = Play(null, Random.Shared.Next());
        var casts = Of(run, "cast", [ActionId.RunMiDeltaVersion, ActionId.RunMiSigmaVersion, ActionId.RunMiOmegaVersion]).Select(Time).ToList();
        var warps = Of(run, "ability", [ActionId.Teleport7b42, ActionId.Teleport7b43]).Select(Time).ToList();

        Assert.That(casts, Has.Count.EqualTo(3));
        Assert.That(warps.Count(w => casts.Any(c => w < c && w > c - 5f)), Is.EqualTo(3), string.Join(", ", warps));
        Assert.That(casts.Select(c => c - warps.Last(w => w < c)), Has.All.InRange(1.1f, 1.4f));
    }

    // ---- Blind Faith

    private const float BlindFaithBar = 290.68f, BlindFaithGoesOff = 300.64f, BlindFaithHits = 301.89f;

    [Test]
    public void OmegaEndsThePhaseWithBlindFaithFromTheMiddle()
    {
        var run = Play(null, Random.Shared.Next());
        float At(string kind, uint id) => Of(run, kind, [id]).Select(Time).LastOrDefault();

        Assert.Multiple(() =>
        {
            Assert.That(At("ability", ActionId.Teleport7b43), Is.EqualTo(Run(289.45f)).Within(0.05f), "the warp");
            Assert.That(At("cast", P5ActionId.BlindFaith), Is.EqualTo(Run(BlindFaithBar)).Within(0.05f), "its bar");
            Assert.That(At("ability", P5ActionId.BlindFaith), Is.EqualTo(Run(BlindFaithGoesOff)).Within(0.1f), "its end");
            Assert.That(At("cast", P5ActionId.BlindFaithHit), Is.EqualTo(Run(300.73f)).Within(0.05f), "the hit's bar");
            Assert.That(At("ability", P5ActionId.BlindFaithHit), Is.EqualTo(Run(BlindFaithHits)).Within(0.1f), "the hit");
            Assert.That(Of(run, "ability", [P5ActionId.BlindFaithHit]).Single()["detail"], Does.StartWith("hits=8 "));
        });
    }

    // Thrown the way the caster faces, due south, whichever side of it they stand on, up to the wall past the arena's edge,
    // whose death goes with the warp: nobody dies of it.
    [TestCase(null)]
    [TestCase(MainTank)]
    [TestCase(RegenHealer)]
    public void BlindFaithThrowsThePartySouthAndLeavesItDown(PartyRole? player)
    {
        var before = new Dictionary<PartyRole, Vector3>();
        var after = new Dictionary<PartyRole, Vector3>();
        var down = new List<PartyRole>();
        var omegaThere = (Position: Vector3.Zero, Rotation: 0f, Targetable: false);
        var stillTargetable = true;
        PartyRole? human = null;
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Crossed(Run(BlindFaithBar + 1f)) && Omega(p) is { } casting)
                    omegaThere = (casting.Position, casting.Rotation, casting.Targetable);
                if (p.Crossed(Run(BlindFaithGoesOff + 0.2f))) stillTargetable = Omega(p)?.Targetable ?? true;
                if (p.Crossed(Run(BlindFaithHits - 0.2f))) Read(p, before);
                if (!p.Crossed(Run(BlindFaithHits + 1.3f))) return;
                human = p.World.Party.PlayerRole;
                Read(p, after);
                down.AddRange(PerRole.All.Where(role => p.World.Party.Get(role)?.HasStatus(P5StatusId.DownForTheCount) == true));
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(new Vector2(omegaThere.Position.X, omegaThere.Position.Z).Length(), Is.LessThan(0.05f), "Omega's place");
            Assert.That(MathF.Cos(omegaThere.Rotation), Is.GreaterThan(0.999f), "Omega faces south");
            Assert.That(omegaThere.Targetable, "targetable while it casts");
            Assert.That(stillTargetable, Is.False, "gone after it");
            Assert.That(down, Is.EquivalentTo(PerRole.All));
            Assert.That(before.Values.Select(at => new Vector2(at.X, at.Z).Length()), Has.All.LessThan(8f), "gathered on the middle");
            foreach (var role in PerRole.All)
            {
                Assert.That(after[role].X, Is.EqualTo(before[role].X).Within(0.1f), $"{role} goes straight south");
                if (role != human) Assert.That(new Vector2(after[role].X, after[role].Z).Length(), Is.EqualTo(P5Geometry.WallRadius).Within(0.05f), $"{role} stops at the wall");
                else Assert.That(after[role].Z, Is.GreaterThan(before[role].Z + 10f), $"{role} is thrown");
            }
        });
    }

    // Omega fights nobody any more: a Provoke then would have it walk after the tank once its bar is done.
    [Test]
    public void AProvokeDuringBlindFaithDoesNotMoveOmega()
    {
        var omegaThere = new List<Vector3>();
        SimCharacter? target = null;
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (Omega(p) is not { } omega) return;
                if (p.Crossed(Run(BlindFaithBar + 1f)) && p.World.Party.Get(MainTank) is { } tank)
                {
                    omega.Provoke(tank);
                    target = omega.Target;
                }
                if (p.Time > Run(BlindFaithBar)) omegaThere.Add(omega.Position);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(target, Is.Null);
        Assert.That(omegaThere.Select(at => new Vector2(at.X, at.Z).Length()), Is.Not.Empty.And.All.LessThan(0.05f));
    }

    private static SimEnemy? Omega(ScenarioProbe p) => (p.Game.ActiveScenario as TopP5RunDynamisScenario)?.LastState?.Omega;

    private static void Read(ScenarioProbe p, Dictionary<PartyRole, Vector3> spots)
    {
        foreach (var role in PerRole.All)
            if (p.World.Party.Get(role) is { } member) spots[role] = member.Position;
    }

    // ---- the signs

    // The debuffs land at 9.21 on the Omega part's clock, just after its cast, with Omega still swinging, and the first
    // two run out at 41.21, the others at 59.21.
    [Test]
    public void OmegasSignsGoUpAsItsDebuffsLandAndAgainAsTheFirstHelloWorldGoesOff()
    {
        var run = Play(null, Random.Shared.Next());
        float Omega(float t) => Run(206.32f + t);
        var signs = SignLog.Read(run.Rows, run.Seats);
        var first = signs.Placements(Omega(0f), Omega(30f));
        var second = signs.Placements(Omega(30f), Omega(70f));
        Sign[] inOrder = [Sign.Bind1, Sign.Bind2, Sign.Cross, Sign.Triangle, Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4];

        Assert.Multiple(() =>
        {
            Assert.That(first.Select(p => p.Sign), Is.EqualTo(inOrder));
            Assert.That(first[0].At, Is.InRange(Omega(9.75f), Omega(10.25f)));
            Assert.That(first[^1].At, Is.LessThan(Omega(12.8f)));
            Assert.That(second.Select(p => p.Sign), Is.EqualTo(inOrder));
            Assert.That(second[0].At, Is.InRange(Omega(42.05f), Omega(42.6f)));
            Assert.That(second[^1].At, Is.LessThan(Omega(45.1f)));
            Assert.That(signs.Up(Omega(59.1f)), Has.Count.EqualTo(8));
            Assert.That(signs.Up(Omega(59.8f)), Is.Empty);
        });
    }

    [Test]
    public void DeltasAndSigmasSignsComeOffWithTheirDebuffs()
    {
        var run = Play(null, Random.Shared.Next());
        var signs = SignLog.Read(run.Rows, run.Seats);
        var delta = signs.Placements(until: Run(114.28f));
        var sigma = signs.Placements(Run(114.28f), Run(206.32f));

        Assert.Multiple(() =>
        {
            Assert.That(delta.Select(p => p.Sign), Is.EqualTo(new[] { Sign.Cross, Sign.Triangle }));
            Assert.That(delta[0].At, Is.InRange(Run(34.18f + 10.6f), Run(34.18f + 11.1f)));
            Assert.That(signs.Up(Run(34.18f + 54.0f)), Has.Count.EqualTo(2), signs.ToString);
            Assert.That(signs.Up(Run(34.18f + 54.7f)), Is.Empty);
            Assert.That(sigma.Select(p => p.Sign), Is.EqualTo(new[]
                { Sign.Cross, Sign.Triangle, Sign.Bind1, Sign.Bind2, Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4 }));
            Assert.That(sigma[0].At, Is.InRange(Run(114.28f + 39.8f), Run(114.28f + 43.9f)));
            Assert.That(signs.Up(Run(114.28f + 67.7f)), Has.Count.EqualTo(8));
            Assert.That(signs.Up(Run(114.28f + 68.4f)), Is.Empty);
        });
    }

    // Sigma deals its Dynamis to the six Delta left one on, and Omega its second stacks to the four Sigma left two on, so
    // neither hands out a stack the fight wouldn't.
    [Test]
    public void EachPartCarriesOnTheDynamisThePartBeforeLeft()
    {
        var run = Play(null, Random.Shared.Next());
        var beforeSigma = run.Stacks[Run(114.2f)];
        var afterSigma = run.Stacks[Run(114.4f)];
        var beforeOmega = run.Stacks[Run(206.2f)];
        var afterOmega = run.Stacks[Run(206.4f)];

        Assert.Multiple(() =>
        {
            Assert.That(beforeSigma.Values.Count(s => s >= 1), Is.EqualTo(6), Show(beforeSigma));
            Assert.That(afterSigma, Is.EquivalentTo(beforeSigma), Show(afterSigma));
            Assert.That(beforeOmega.Values.Count(s => s == 2), Is.EqualTo(4), Show(beforeOmega));
            Assert.That(afterOmega.Where(s => s.Value == 2).Select(s => s.Key), Is.EquivalentTo(beforeOmega.Where(s => s.Value == 2).Select(s => s.Key)), Show(afterOmega));
            Assert.That(afterOmega.Values, Has.All.GreaterThanOrEqualTo(1), Show(afterOmega));
        });
    }

    // Given the Dynamis the part before left, a later start deals its part as a whole run does.
    [TestCase(TopP5RunDynamisPart.Sigma, 114.28f, 114.2f)]
    [TestCase(TopP5RunDynamisPart.Omega, 206.32f, 206.2f)]
    public void ALaterStartRollsItsPartAsAWholeRunDoes(TopP5RunDynamisPart part, float pieceStarts, float carriedAt)
    {
        var seed = Random.Shared.Next();
        var whole = Play(null, seed);
        var carried = whole.Stacks[Run(carriedAt)];
        var later = Play(part, seed, o =>
        {
            if (part == TopP5RunDynamisPart.Sigma) o.DynamisPin = carried.Where(s => s.Value >= 1).Select(s => s.Key).ToList();
            else o.DoubleDynamisPin = carried.Where(s => s.Value == 2).Select(s => s.Key).ToList();
        });
        var laterStarts = TopP5RunDynamisParts.FightClock(part);

        var dealt = Gained(later, pieceStarts - laterStarts, pieceStarts - laterStarts + 20f);
        Assert.That(dealt, Is.Not.Empty);
        Assert.That(dealt, Is.EquivalentTo(Gained(whole, Run(pieceStarts), Run(pieceStarts) + 20f)), $"seed {seed}");
    }

    // A later start spawns Omega-M on the off tank for Sigma and Omega-F on the main tank for Omega, as the bots' tanks
    // leave it, and its first Solar Ray, 2 s in, goes at the tank the sheet gives it: with a gunbreaker main tank that
    // tank Provokes it first for its Superbolide.
    [TestCase(TopP5RunDynamisPart.Sigma, null, null, OffTank)]
    [TestCase(TopP5RunDynamisPart.Omega, null, null, MainTank)]
    [TestCase(TopP5RunDynamisPart.Sigma, MainTank, JobId.Gunbreaker, MainTank)]
    public void ALaterStartsFirstRayGoesAtTheTankTheSheetGivesIt(TopP5RunDynamisPart part, PartyRole? player, JobId? job, PartyRole tank)
    {
        var run = Play(part, Random.Shared.Next(), player: player, job: job);
        var rays = Of(run, "cast", FirstHits);

        Assert.Multiple(() =>
        {
            Assert.That(run.Rows.Count(r => r["kind"] == "spawn" && r["id"] == $"{BNpcBaseId.OmegaMDynamis}"), Is.EqualTo(1));
            Assert.That(rays.Select(Time).First(), Is.EqualTo(2.0f).Within(0.05f));
            Assert.That(Seat(run, rays[0]["target"]), Is.EqualTo(tank));
        });
    }

    // ---- what the rays punish

    [Test]
    public void APaladinOffTankWithoutItsHallowedGroundDiesToTheFirstRaysSecondHit()
        => NegativeRun.Negative<TopP5RunDynamisScenario>(OffTank)
            .TeleportAt(Run(18.0f), to: UnderTheRay)
            .ShouldKill(SolarRaySecondOfM, OffTank);

    // A main tank that holds its spot but never Provokes leaves the second hit on the off tank, still vulnerable.
    [Test]
    public void AMainTankThatNeverProvokesLeavesTheSecondRaysSecondHitOnTheVulnerableOffTank()
        => NegativeRun.Negative<TopP5RunDynamisScenario>(MainTank)
            .TeleportAt(Run(100.0f), to: MainTankForASwap)
            .ShouldKill(SolarRaySecondOfM, OffTank);

    // Beside a warrior main tank a dark knight off tank swaps at the first ray, so one that never Provokes leaves the
    // second hit on the main tank.
    [Test]
    public void ADarkKnightOffTankThatNeverProvokesLeavesTheFirstRaysSecondHitOnTheMainTank()
        => NegativeRun.Negative<TopP5RunDynamisScenario>(OffTank)
            .Overrides<TopP5RunDynamisStateOverrides>(_ => ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)JobId.DarkKnight)
            .TeleportAt(Run(15.0f), to: OffTankForASwap)
            .ShouldKill(SolarRaySecondOfM, MainTank);

    [Test]
    public void AMainTankWithoutItsInvulnerabilityDiesToTheThirdRaysSecondHit()
        => NegativeRun.Negative<TopP5RunDynamisScenario>(MainTank)
            .Overrides<TopP5RunDynamisStateOverrides>(o => o.StartFrom = TopP5RunDynamisPart.Omega)
            .TeleportAt(1.0f, to: UnderTheRay)
            .ShouldKill(SolarRaySecondOfF, MainTank);

    [Test]
    public void ANonTankInASolarRayDies()
        => NegativeRun.Negative<TopP5RunDynamisScenario>(RegenHealer)
            .TeleportAt(Run(100.0f), to: OffTankForASwap + new Vector2(0f, 0.8f))
            .ShouldKill(SolarRayFirstOfM, RegenHealer);

    // ---- a human tank's own presses

    // The human's own invulnerability counts with "Resolve your own actions" on, through its JobActions row, and off,
    // heard as it is pressed.
    [TestCase(false)]
    [TestCase(true)]
    public void APaladinOffTankThatPressesItsHallowedGroundTakesBothOfTheFirstRaysHits(bool resolveOwnActions)
    {
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = OffTank,
            StopAt = Run(32.0f),
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = resolveOwnActions,
            Takeovers = [new Takeover(Run(18.0f), UnderTheRay)],
            Probe = p => { if (p.Crossed(Run(21.6f))) TopP6HumanMitigation.PressNow(p.World, [HallowedGround]); },
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void AGunbreakerMainTankThatPressesItsSuperbolideTakesBothOfTheSecondRaysHits()
    {
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = Run(113.0f),
            WriteArtifactsOnFailure = false,
            Overrides = _ => ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)JobId.Gunbreaker,
            Takeovers = [new Takeover(Run(100.6f), UnderTheRay)],
            Probe = p => { if (p.Crossed(Run(103.5f))) TopP6HumanMitigation.PressNow(p.World, [Superbolide]); },
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void AMainTankThatPressesItsHolmgangTakesBothOfTheThirdRaysHits()
    {
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 14.0f,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((TopP5RunDynamisStateOverrides)o).StartFrom = TopP5RunDynamisPart.Omega,
            Takeovers = [new Takeover(1.0f, UnderTheRay)],
            Probe = p => { if (p.Crossed(3.0f)) TopP6HumanMitigation.PressNow(p.World, [Holmgang]); },
        });

        Assert.That(run.Passed, run.ToString);
    }

    // A healer the Role setting seats in the main tank's seat can press neither, so the run Provokes for it at the second
    // ray and puts a warrior's Holmgang on it at the third, and a player who only holds the spot lives.
    [TestCase(TopP5RunDynamisPart.Sigma, -4.5f, -4f)]
    [TestCase(TopP5RunDynamisPart.Omega, 0f, -5.7f)]
    public void ATankSeatOnAJobWithNoInvulnerabilityHasTheRunPressForIt(TopP5RunDynamisPart part, float x, float z)
    {
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 14.0f,
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)JobId.WhiteMage;
                ((TopP5RunDynamisStateOverrides)o).StartFrom = part;
            },
            Takeovers = [new Takeover(1.5f, new Vector2(x, z))],
        });

        Assert.That(run.Passed, run.ToString);
    }

    private sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats,
        SortedDictionary<float, Dictionary<PartyRole, int>> Stacks);

    // The Dynamis every seat carries, read at each of `StackReads` the run passes.
    private static readonly float[] StackReads = [Run(114.2f), Run(114.4f), Run(206.2f), Run(206.4f)];

    private static Played Play(TopP5RunDynamisPart? part, int seed, Action<TopP5RunDynamisStateOverrides>? set = null,
        PartyRole? player = null, JobId? job = null)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var stacks = new SortedDictionary<float, Dictionary<PartyRole, int>>();
        var run = ScenarioRun.Execute(typeof(TopP5RunDynamisScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            WriteArtifactsOnFailure = false,
            Overrides = overrides =>
            {
                if (job is { } playersJob) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)playersJob;
                var o = (TopP5RunDynamisStateOverrides)overrides;
                o.StartFrom = part;
                set?.Invoke(o);
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in PerRole.All)
                    if (p.World.Party.Get(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                if (part is not null) return;
                foreach (var at in StackReads.Where(p.Crossed))
                    stacks[at] = PerRole.All.ToDictionary(role => role, role => p.World.Party.Get(role) is { } m ? TopDynamis.Of(m) : 0);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return new Played(timeline!.Rows, seats, stacks);
    }

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static PartyRole? Seat(Played run, string target) => run.Seats.TryGetValue(target, out var role) ? role : null;

    private static List<Dictionary<string, string>> Of(Played run, string kind, uint[] actionIds)
        => run.Rows.Where(r => r["kind"] == kind && actionIds.Any(id => r["id"] == $"{id}")).OrderBy(Time).ToList();

    private static string Short(PartyRole? seat) => seat switch { MainTank => "MT", OffTank => "OT", _ => $"{seat}" };

    private static string Show(Dictionary<PartyRole, int> stacks) => string.Join(", ", stacks.Select(s => $"{s.Key} {s.Value}"));

    private static string[] Gained(Played run, float from, float until)
        => run.Rows.Where(r => r["kind"] == "status_gain" && Time(r) >= from && Time(r) < until && r["id"] != $"{StatusId.QuickeningDynamis}")
            .Select(r => $"{r["actor_name"]}: {r["id"]}").ToArray();
}
