using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P2OmegaMF;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP2Constants;

namespace AnoMech.Tests;

// The whole of P2 as one run, on the phase's clock from the Omegas' arrival: Firewall and the Solar Rays, upstream's
// Party Synergy on the run's two Omegas, then Limitless Synergy and Cosmo Memory. A run from the start begins at 0 on
// that clock, a start at Limitless Synergy at 70.3, so a time below for such a start is the phase's less 70.3 (`L`).
//
//   phase   the strat and the fight
//    6.99   Firewall's Packet Filters: Omega-M's on the four closest to him, Omega-F's on the rest
//   10.16   both Solar Rays, one on each tank (the main tank west, the off tank east, the party south)
//   26.65   Party Synergy
//   86.75   Omega-F's base, in Omega-M's form, onto the middle facing south with the shield; Omega-M's behind it at A
//   88.81   the Bladedance tethers on two of the party stacked at C, which the tanks fetch from there
//   88.99   Sagittarius Arrow takes its line through one player where he stands then; it shows 5 s in, goes off at 97.02
//   97.03   each Bladedance clone's cone at its tether's holder
//  108.16   Beyond Defense on one of the two closest to the shield clone: the tanks, either side of it
//  111.31   Pile Pitch on one of the two closest to where it landed: the party in the middle, with the other tank
public class TopP2OmegaMFTests
{
    private const float LimitlessSynergyStarts = 70.3f;

    private static float L(float phase) => phase - LimitlessSynergyStarts;

    // The clones as the roll sweep's first case lays them out: Omega-M's Bladedance clone north-east, the arrow clone
    // north, the shield clone at 120 and the meteor clone at 240.
    private static void FirstLayout(TopP2OmegaMFStateOverrides o)
    {
        o.StartFrom = TopP2OmegaMFPart.LimitlessSynergy;
        o.BladedanceQuarter = 0;
        o.CloneTwelfths = (0, 4, 8);
        o.BladedanceHolders = [MeleeDpsA, MeleeDpsB];
        o.ArrowGoesAt = CasterDps;
    }

    private static readonly Vector2 ToTheShield = Bearing(120f);
    private static readonly Vector2 AsideOfTheShield = new(-ToTheShield.Y, ToTheShield.X);

    // ---- the whole phase

    [Test]
    public void TwoOmegasPlayTheWholePhase()
    {
        var run = Play(null, Random.Shared.Next());
        var synergy = run.Rows.Where(r => r["kind"] == "cast" && r["id"] == $"{ActionId.PartySynergyM}").ToList();

        Assert.Multiple(() =>
        {
            Assert.That(run.Rows.Count(r => r["kind"] == "spawn" && r["id"] == $"{BNpcBaseId.OmegaM}"), Is.EqualTo(1));
            Assert.That(run.Rows.Count(r => r["kind"] == "spawn" && r["id"] == $"{BNpcBaseId.OmegaF}"), Is.EqualTo(1));
            Assert.That(synergy.Select(Time).First(), Is.EqualTo(TopP2OmegaMFParts.PartySynergyStarts + 1.88f).Within(0.05f));
        });
    }

    [Test]
    public void EachSolarRayGoesAtItsOmegasTankAlone()
    {
        var run = Play(null, Random.Shared.Next());
        var ofM = Abilities(run, ActionId.SolarRay_7E6A);
        var ofF = Abilities(run, ActionId.SolarRay_7E6B);

        Assert.Multiple(() =>
        {
            Assert.That(ofM.Select(r => Seat(run, r["target"])), Is.EqualTo(new PartyRole?[] { MainTank }));
            Assert.That(ofF.Select(r => Seat(run, r["target"])), Is.EqualTo(new PartyRole?[] { OffTank }));
            Assert.That(ofM.Concat(ofF).Select(r => r["detail"]), Has.All.StartWith("hits=1 "));
        });
    }

    // The phase opens the same whichever seat and job the player tanks on: each tank on its spot, each ray on its own tank.
    [Test]
    public void ThePhaseOpensTheSameOnEveryTankJob([Values(MainTank, OffTank)] PartyRole seat,
        [Values(JobId.Warrior, JobId.DarkKnight, JobId.Gunbreaker, JobId.Paladin)] JobId job)
    {
        var stood = new Dictionary<PartyRole, Vector2>();
        var run = Play(null, Random.Shared.Next(), player: seat, probe: p =>
        {
            ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            if (!p.Crossed(9.9f)) return;
            foreach (var role in PerRole.All) stood[role] = Flat(p.Member(role)!.Position);
        });

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(stood[MainTank], new(-3.5f, -5.7f)), Is.LessThan(0.75f));
            Assert.That(Vector2.Distance(stood[OffTank], new(4f, -5.2f)), Is.LessThan(0.75f));
            Assert.That(PerRole.All.Where(role => !role.IsTank()).Select(role => stood[role].Y), Has.All.GreaterThan(0f));
            Assert.That(Hit(run, Abilities(run, ActionId.SolarRay_7E6A).Single()), Is.EqualTo(new[] { MainTank }));
            Assert.That(Hit(run, Abilities(run, ActionId.SolarRay_7E6B).Single()), Is.EqualTo(new[] { OffTank }));
        });
    }

    // ---- Limitless Synergy

    // The one in Omega-M's form stands on the middle with his shield south, the one in Omega-F's behind him at A on her
    // enrage's bar, from the clones' coming in until Cosmo Memory.
    [Test]
    public void OmegaMHoldsTheMiddleFacingSouthWithOmegaFBehindHimAtA()
    {
        var seen = 0;
        var wrong = new List<string>();
        var run = Play(null, Random.Shared.Next(), probe: p =>
        {
            if (p.Time is < 87f or > 113.5f) return;
            var played = ((TopP2OmegaMFScenario)p.Game.ActiveScenario!).LastState!;
            var (middle, behind) = (played.OmegaF!, played.OmegaM!);
            seen++;
            if (Flat(middle.Position).Length() > 0.05f || MathF.Abs(middle.Rotation) > 0.01f) wrong.Add($"{p.Time:F2}: the middle's at {Flat(middle.Position)} turned {middle.Rotation}");
            if (Vector2.Distance(Flat(behind.Position), new(0f, -10f)) > 0.05f || MathF.Abs(behind.Rotation) > 0.01f) wrong.Add($"{p.Time:F2}: the other's at {Flat(behind.Position)} turned {behind.Rotation}");
        });

        Assert.Multiple(() =>
        {
            Assert.That(seen, Is.GreaterThan(500));
            Assert.That(wrong.Take(3), Is.Empty);
            Assert.That(run.Rows.Where(row => row["kind"] == "cast" && row["id"] == $"{P2ActionId.LaserShower}").Select(Time).Single(),
                Is.EqualTo(88.62f).Within(0.05f));
        });
    }

    // Each cone finds its tank alone, the arrow nobody, Beyond Defense the tank it jumps on and Pile Pitch the other seven.
    [Test]
    public void LimitlessSynergyFindsOnlyWhomItMust()
    {
        var run = Play(TopP2OmegaMFPart.LimitlessSynergy, Random.Shared.Next());
        var cones = Abilities(run, P2ActionId.BladedanceHit);
        var arrow = Abilities(run, P2ActionId.SagittariusArrow);
        var jump = Abilities(run, ActionId.BeyondDefenseAOE);
        var pitch = Abilities(run, ActionId.PilePitch);
        var shown = string.Join(", ", cones.Concat(arrow).Concat(jump).Concat(pitch).Select(r => $"{r["id"]}@{Time(r):F2} {r["detail"]}"));

        Assert.Multiple(() =>
        {
            Assert.That(cones.SelectMany(r => Hit(run, r)), Is.EquivalentTo(new[] { MainTank, OffTank }), shown);
            Assert.That(arrow.Select(r => r["detail"]), Is.EqualTo(new[] { "hits=0" }), shown);
            Assert.That(jump, Has.Count.EqualTo(1), shown);
            Assert.That(pitch, Has.Count.EqualTo(1), shown);
        });
        var jumped = Hit(run, jump[0]);
        Assert.That(jumped, Has.Count.EqualTo(1).And.Some.Matches<PartyRole>(r => r.IsTank()), shown);
        Assert.That(Hit(run, pitch[0]), Is.EquivalentTo(PerRole.All.Except(jumped)), shown);
    }

    // Every layout the clones can take, the jump and Pile Pitch on either of the two closest, and the tethers on every
    // pair of seats, tanks too, the player in every seat.
    [TestCaseSource(nameof(Layouts))]
    public void EveryLayoutClearsWithNobodyDead(int quarter, int arrow)
    {
        var pairs = PerRole.All.SelectMany(a => PerRole.All.Where(b => b != a).Select(b => new[] { a, b })).ToList();
        var index = quarter * 12 + arrow;
        foreach (var (half, start) in new[] { 0, 28 }.Select((start, half) => (half, start)))
        Play(TopP2OmegaMFPart.LimitlessSynergy, Random.Shared.Next(), o =>
        {
            o.StartFrom = TopP2OmegaMFPart.LimitlessSynergy;
            o.BladedanceQuarter = quarter;
            o.CloneTwelfths = (arrow, (arrow + 3 + quarter) % 12, (arrow + 7 + quarter) % 12);
            o.BeyondDefenseOnTheFarther = (quarter + arrow) % 2 == 1;
            o.PilePitchOnTheFarther = (quarter + arrow / 2 + half) % 2 == 1;
            o.BladedanceHolders = pairs[(index + start) % pairs.Count];
        }, (PartyRole)((index + 3 * half) % 8));
    }

    private static IEnumerable<TestCaseData> Layouts()
        => Enumerable.Range(0, 4).SelectMany(q => Enumerable.Range(0, 12).Select(a => new TestCaseData(q, a)));

    // ---- what Limitless Synergy punishes

    [Test]
    public void ANonTankInASolarRayDies()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(RegenHealer)
            .TeleportAt(9.0f, to: new Vector2(-3.5f, -4.9f))
            .ShouldKill(ActionId.SolarRay_7E6A, RegenHealer);

    [Test]
    public void ABystanderInABladedanceConeDies()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(RegenHealer)
            .Overrides<TopP2OmegaMFStateOverrides>(FirstLayout)
            .TeleportAt(L(96.8f), to: InTheConeOfOmegaMsClone())
            .ShouldKill(P2ActionId.BladedanceHit, RegenHealer);

    // The cone of a tether nobody fetched goes at its non-tank holder, through the party beside it and the main tank past it.
    [Test]
    public void AnOffTankThatNeverFetchesItsTetherLosesThePartyToTheCone()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(OffTank)
            .Overrides<TopP2OmegaMFStateOverrides>(FirstLayout)
            .TeleportAt(L(88.0f), to: new Vector2(-10f, 17f))
            .ShouldKill(P2ActionId.BladedanceHit, NegativeRun.AllBut(OffTank));

    // It keeps the line it took as its bar began, through the stack at C, so whoever stays there is caught.
    [Test]
    public void ThePlayerThatStaysAtCDiesToTheArrow()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(PhysRangedDps)
            .Overrides<TopP2OmegaMFStateOverrides>(FirstLayout)
            .FreezeAt(L(93.0f))
            .ShouldKill(P2ActionId.SagittariusArrow, PhysRangedDps);

    // Neither Omega-M's shield nor the middle keeps it off anyone.
    [Test]
    public void TheMiddleIsNoShelterFromTheArrow()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(PhysRangedDps)
            .Overrides<TopP2OmegaMFStateOverrides>(FirstLayout)
            .TeleportAt(L(96.4f), to: Vector2.Zero)
            .ShouldKill(P2ActionId.SagittariusArrow, PhysRangedDps);

    // The line goes from its clone, north, to the player it is aimed at, off to the east as its bar begins.
    [Test]
    public void TheArrowGoesWhereItsPlayerStoodAsItsBarBegan()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(PhysRangedDps)
            .Overrides<TopP2OmegaMFStateOverrides>(o =>
            {
                FirstLayout(o);
                o.ArrowGoesAt = PhysRangedDps;
            })
            .TeleportAt(L(88.7f), to: new Vector2(12f, 5.5f))
            .TeleportAt(L(93.0f), to: new Vector2(6f, -8.25f))
            .ShouldKill(P2ActionId.SagittariusArrow, PhysRangedDps);

    // Its strip shows five seconds into its eight-second bar, with three to walk out of it.
    [Test]
    public void TheArrowShowsFiveSecondsIn()
    {
        var run = Play(TopP2OmegaMFPart.LimitlessSynergy, Random.Shared.Next());
        var bar = run.Rows.Where(r => r["kind"] == "cast" && r["id"] == $"{P2ActionId.SagittariusArrow}").Select(Time).Single();

        Assert.Multiple(() =>
        {
            Assert.That(bar, Is.EqualTo(L(88.99f)).Within(0.05f));
            Assert.That(TopP2Actions.SagittariusArrow(0f).Cast!.OmenDelay, Is.EqualTo(5f));
            Assert.That(Time(Abilities(run, P2ActionId.SagittariusArrow).Single()), Is.EqualTo(L(97.0f)).Within(0.1f));
        });
    }

    // A healer between the tanks' baits, a yalm and a half behind them, is the third closest to the shield clone and
    // inside the jump's 5 y of either.
    [Test]
    public void APlayerBesideTheJumpedTankDiesToBeyondDefense()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(RegenHealer)
            .Overrides<TopP2OmegaMFStateOverrides>(FirstLayout)
            .TeleportAt(L(104.0f), to: ToTheShield * 5.5f)
            .ShouldKill(ActionId.BeyondDefenseAOE, RegenHealer);

    // Whoever stands nearest where the shield clone landed can take Pile Pitch, which needs three.
    [Test]
    public void APlayerByTheLandedShieldTakesPilePitchAlone()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(RegenHealer)
            .Overrides<TopP2OmegaMFStateOverrides>(o =>
            {
                FirstLayout(o);
                o.PilePitchOnTheFarther = false;
            })
            .TeleportAt(L(109.0f), to: ToTheShield * 12f)
            .ShouldKill(ActionId.PilePitch, RegenHealer);

    // A jumped tank that stays put is still the shield clone's closest, and can take Pile Pitch alone.
    [Test]
    public void AJumpedTankThatStaysTakesPilePitchAlone()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(MainTank)
            .Overrides<TopP2OmegaMFStateOverrides>(o =>
            {
                FirstLayout(o);
                o.BeyondDefenseOnTheFarther = false;
                o.PilePitchOnTheFarther = false;
            })
            .TeleportAt(L(104.0f), to: ToTheShield * 8f + AsideOfTheShield * 3f)
            .ShouldKill(ActionId.PilePitch, MainTank);

    // ---- Start from

    [Test]
    public void APartySynergyStartOpensOnPartySynergysCast()
    {
        var run = Play(TopP2OmegaMFPart.PartySynergy, Random.Shared.Next());
        var synergy = run.Rows.Where(r => r["kind"] == "cast" && r["id"] == $"{ActionId.PartySynergyM}").ToList();

        Assert.That(synergy.Select(Time).First(),
            Is.EqualTo(TopP2OmegaMFParts.PartySynergyStarts + 1.88f - TopP2OmegaMFParts.FightClock(TopP2OmegaMFPart.PartySynergy)).Within(0.05f));
    }

    [Test]
    public void ALimitlessSynergyStartOpensOnSyntheticShield()
    {
        var run = Play(TopP2OmegaMFPart.LimitlessSynergy, Random.Shared.Next());
        var shield = run.Rows.Where(r => r["kind"] == "cast" && r["id"] == $"{P2ActionId.SyntheticShield}").ToList();

        Assert.That(shield.Select(Time).First(), Is.EqualTo(L(72.33f)).Within(0.05f));
    }

    [Test]
    public void ALaterStartRollsTheClonesAsAWholeRunDoes()
    {
        var seed = Random.Shared.Next();
        var whole = Play(null, seed, player: MainTank);
        var later = Play(TopP2OmegaMFPart.LimitlessSynergy, seed, player: MainTank);

        Assert.Multiple(() =>
        {
            Assert.That(Clones(later, L(78.0f), L(79.0f)), Is.Not.Empty);
            Assert.That(Clones(later, L(78.0f), L(79.0f)), Is.EqualTo(Clones(whole, 78.0f, 79.0f)), $"seed {seed}");
            Assert.That(later.State.BladedanceHolders, Is.EqualTo(whole.State.BladedanceHolders), $"seed {seed}");
            Assert.That(later.State.BeyondDefenseOnTheFarther, Is.EqualTo(whole.State.BeyondDefenseOnTheFarther), $"seed {seed}");
        });
    }

    // ---- the settings

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    [Test]
    public void ATankCanAskForABladedanceTether()
    {
        PerRole.ForceSeats = true;
        var overrides = new TopP2OmegaMFStateOverrides();
        overrides.BladedanceTether[MainTank] = true;

        Assert.That(overrides.Validate().Problems, Is.Empty);
    }

    [Test]
    public void ThreeSeatsAskingForABladedanceTetherConflict()
    {
        PerRole.ForceSeats = true;
        var overrides = new TopP2OmegaMFStateOverrides();
        foreach (var role in new[] { RegenHealer, MeleeDpsA, CasterDps }) overrides.BladedanceTether[role] = true;

        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
    }

    [Test]
    public void SevenSeatsRefusingABladedanceTetherConflict()
    {
        PerRole.ForceSeats = true;
        var overrides = new TopP2OmegaMFStateOverrides();
        foreach (var role in PerRole.All.Skip(1)) overrides.BladedanceTether[role] = false;

        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
    }

    [Test]
    public void TwoSeatsAskingForABladedanceTetherHoldOne()
    {
        var run = Play(TopP2OmegaMFPart.LimitlessSynergy, Random.Shared.Next(), o =>
        {
            o.BladedanceTether[ShieldHealer] = true;
            o.BladedanceTether[CasterDps] = true;
        });

        Assert.That(run.State.BladedanceHolders, Is.EquivalentTo(new[] { ShieldHealer, CasterDps }));
    }

    // ---- helpers

    private sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, TopP2OmegaMFState State);

    private static Played Play(TopP2OmegaMFPart? part, int seed, Action<TopP2OmegaMFStateOverrides>? set = null, PartyRole? player = null,
        Action<ScenarioProbe>? probe = null)
    {
        SimTimeline? timeline = null;
        TopP2OmegaMFState? state = null;
        var seats = new Dictionary<string, PartyRole>();
        var options = new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = overrides =>
            {
                var o = (TopP2OmegaMFStateOverrides)overrides;
                o.StartFrom = part;
                set?.Invoke(o);
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                state ??= ((TopP2OmegaMFScenario)p.Game.ActiveScenario!).LastState;
                foreach (var role in PerRole.All)
                    if (p.World.Party.Get(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        };
        if (player is { } seat) options = options with { PlayerRole = seat };
        var run = ScenarioRun.Execute(typeof(TopP2OmegaMFScenario), 0, seed, options);
        Assert.That(run.Passed, run.ToString);
        return new Played(timeline!.Rows, seats, state!);
    }

    private static List<Dictionary<string, string>> Abilities(Played run, uint actionId)
        => run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{actionId}").OrderBy(Time).ToList();

    private static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static PartyRole? Seat(Played run, string target) => run.Seats.TryGetValue(target, out var role) ? role : null;

    private static List<PartyRole> Hit(Played run, Dictionary<string, string> row)
        => row.GetValueOrDefault("targets", "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(id => Seat(run, id)).OfType<PartyRole>().ToList();

    private static string[] Clones(Played run, float from, float until)
        => run.Rows.Where(r => r["kind"] == "spawn" && Time(r) >= from && Time(r) < until
                && (r["id"] == $"{BNpcBaseId.OmegaMClone}" || r["id"] == $"{BNpcBaseId.OmegaFClone}"))
            .Select(r => $"{r["id"]} ({r["x"]}, {r["z"]})").Order().ToArray();

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    // 8 y out from Omega-M's Bladedance clone toward the main tank's hold, 2 y aside: in the cone, off the tether's line.
    private static Vector2 InTheConeOfOmegaMsClone()
    {
        var clone = TopP2OmegaMFState.OnTheRing(45f);
        var from = new Vector2(clone.X, clone.Z);
        var along = Vector2.Normalize(Bearing(72f) * 19f - from);
        var across = new Vector2(along.Y, -along.X);
        return from + along * 8f - across * 2f;
    }
}
