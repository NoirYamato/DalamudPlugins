using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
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
//   10.16   both Solar Rays, one on each tank (the main tank west, the off tank east, the party south)
//   26.65   Party Synergy
//   88.81   the Bladedance tethers on two non-tanks, which the tanks fetch by 92.0
//   88.99   Sagittarius Arrow through the middle, which spares whoever stands within 5 y of it
//   97.03   each Bladedance clone's cone at its tether's holder
//  108.16   Beyond Defense on one of the two closest to the shield clone: the tanks, beside each other
//  111.31   Pile Pitch on the closest to where it landed: the party in the middle, with the tank it didn't jump on
public class TopP2OmegaMFTests
{
    private const float LimitlessSynergyStarts = 70.3f;
    private static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static float L(float phase) => phase - LimitlessSynergyStarts;

    // The clones as the roll sweep's first case lays them out: Omega-M's Bladedance clone north-east, the arrow clone
    // north, the shield clone at 120 and the meteor clone at 240.
    private static void FirstLayout(TopP2OmegaMFStateOverrides o)
    {
        o.StartFrom = TopP2OmegaMFPart.LimitlessSynergy;
        o.BladedanceQuarter = 0;
        o.CloneTwelfths = (0, 4, 8);
        o.BladedanceHolders = [MeleeDpsA, MeleeDpsB];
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

    // ---- Limitless Synergy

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

    // Every layout the clones can take, the jump on either of the two closest, and the tethers on every pair of non-tanks,
    // the player in every seat.
    [TestCaseSource(nameof(Layouts))]
    public void EveryLayoutClearsWithNobodyDead(int quarter, int arrow)
    {
        var pairs = NonTanks.SelectMany(a => NonTanks.Where(b => b != a).Select(b => new[] { a, b })).ToList();
        var index = quarter * 12 + arrow;
        Play(TopP2OmegaMFPart.LimitlessSynergy, Random.Shared.Next(), o =>
        {
            o.StartFrom = TopP2OmegaMFPart.LimitlessSynergy;
            o.BladedanceQuarter = quarter;
            o.CloneTwelfths = (arrow, (arrow + 3 + quarter) % 12, (arrow + 7 + quarter) % 12);
            o.BeyondDefenseOnTheFarther = (quarter + arrow) % 2 == 1;
            o.BladedanceHolders = pairs[index % pairs.Count];
        }, (PartyRole)(index % 8));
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

    // The cone of a tether nobody fetched goes at its non-tank holder in the middle, and with it through the party.
    [Test]
    public void AnOffTankThatNeverFetchesItsTetherLosesThePartyToTheCone()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(OffTank)
            .Overrides<TopP2OmegaMFStateOverrides>(FirstLayout)
            .FreezeAt(L(88.0f))
            .ShouldKill(P2ActionId.BladedanceHit, PerRole.All);

    [Test]
    public void ArrowCatchesWhoeverStandsInItsLineOutOfTheMiddle()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(PhysRangedDps)
            .Overrides<TopP2OmegaMFStateOverrides>(FirstLayout)
            .TeleportAt(L(93.0f), to: new Vector2(0f, 9f))
            .ShouldKill(P2ActionId.SagittariusArrow, PhysRangedDps);

    // A healer a yalm behind the tanks' baits is the third closest to the shield clone, inside the jump's 5 y of either.
    [Test]
    public void APlayerBesideTheJumpedTankDiesToBeyondDefense()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(RegenHealer)
            .Overrides<TopP2OmegaMFStateOverrides>(FirstLayout)
            .TeleportAt(L(104.0f), to: ToTheShield * 5f)
            .ShouldKill(ActionId.BeyondDefenseAOE, RegenHealer);

    // Whoever stands nearest where the shield clone landed takes Pile Pitch, which needs three.
    [Test]
    public void APlayerByTheLandedShieldTakesPilePitchAlone()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(RegenHealer)
            .Overrides<TopP2OmegaMFStateOverrides>(FirstLayout)
            .TeleportAt(L(109.0f), to: ToTheShield * 12f)
            .ShouldKill(ActionId.PilePitch, RegenHealer);

    // A jumped tank that stays put is still the shield clone's closest, and takes Pile Pitch alone.
    [Test]
    public void AJumpedTankThatStaysTakesPilePitchAlone()
        => NegativeRun.Negative<TopP2OmegaMFScenario>(MainTank)
            .Overrides<TopP2OmegaMFStateOverrides>(o =>
            {
                FirstLayout(o);
                o.BeyondDefenseOnTheFarther = false;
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
    public void ATankAskingForABladedanceTetherConflicts()
    {
        PerRole.ForceSeats = true;
        var overrides = new TopP2OmegaMFStateOverrides();
        overrides.BladedanceTether[MainTank] = true;

        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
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
    public void FiveNonTanksRefusingABladedanceTetherConflict()
    {
        PerRole.ForceSeats = true;
        var overrides = new TopP2OmegaMFStateOverrides();
        foreach (var role in NonTanks.Skip(1)) overrides.BladedanceTether[role] = false;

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

    private static Played Play(TopP2OmegaMFPart? part, int seed, Action<TopP2OmegaMFStateOverrides>? set = null, PartyRole? player = null)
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
