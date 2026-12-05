using System.Numerics;
using AnoMech.Scenarios.Tea;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using static AnoMech.Tests.TeaP4TestPull;

namespace AnoMech.Tests;

public class TeaP4BetaPullLogsTests
{
    private const double Ordain = 182.0, Plaints = 189.1, Jumps = 190.1;

    // Fate Projection beta, each seat's projection, and the Ordain's roles: MT the light beacon, OT the light short, H1 the
    // light long, H2 the dark long, M1 the light Shared Sentence, M2 the dark beacon, R1 the dark short and R2 the dark
    // nothing, the pairs' futures on the players tethered from the light member, or from the dark one.
    private static IEnumerable<string> Dealt(bool tetheredFromTheDark = false) =>
    [
        Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f),
        .. Enumerable.Range(1, 8).SelectMany(seat => new[]
        {
            Added(140.1, Projection(seat), P4ActorId.Projection, At(0f, 0f)),
            Tether(P(139.92), Player(seat), Projection(seat), P4TetherId.Projection),
        }),
        Gains(P(Ordain), P4StatusId.ContactRegulationOrdained, 9f, Alexander, Player(1)),
        .. new[] { 2, 3, 5 }.Select(seat => Gains(P(Ordain), P4StatusId.ContactProhibitionOrdained, 9f, Alexander, Player(seat))),
        Gains(P(Ordain), P4StatusId.EscapeDetectionOrdained, 9f, Alexander, Player(6)),
        .. new[] { 4, 7, 8 }.Select(seat => Gains(P(Ordain), P4StatusId.EscapeProhibitionOrdained, 9f, Alexander, Player(seat))),
        Gains(P(Ordain), TeaPlaintIds.HouseArrest, 0f, Alexander, Player(2)),
        Gains(P(Ordain), TeaPlaintIds.HouseArrest, 0f, Alexander, Player(7)),
        Gains(P(Ordain), TeaPlaintIds.RestrainingOrder, 0f, Alexander, Player(3)),
        Gains(P(Ordain), TeaPlaintIds.RestrainingOrder, 0f, Alexander, Player(4)),
        tetheredFromTheDark ? Tether(P(Ordain), Player(7), Player(2), TeaPlaintIds.HouseArrestTether) : Tether(P(Ordain), Player(2), Player(7), TeaPlaintIds.HouseArrestTether),
        Tether(P(Ordain), Player(3), Player(4), TeaPlaintIds.RestrainingOrderTether),
    ];

    // His four clones, placed on alpha's spots as they warp in, or turned some degrees off them.
    private static IEnumerable<string> Clones(float off = 0f) => P4Geometry.AlphaCloneBearings.SelectMany((bearing, i) => new[]
    {
        Added(0.2, Clone(i + 1), P4ActorId.PerfectAlexanderBase, At(0f, -3.75f)),
        Placed(P(139.88), Clone(i + 1), OnBearing(bearing + off, P4Geometry.CloneRadius), FacingTheMiddleFrom(bearing + off)),
        Timeline(139.97, Clone(i + 1), TeaP4LogIds.WarpEnd),
    });

    // Clone 1 on 292.5, 2 on 337.5, 3 on 22.5 and 4 on 67.5.
    private static float BearingOf(int clone) => P4Geometry.AlphaCloneBearings[clone - 1];

    [TestCase(false, "Matches")]
    [TestCase(true, "Differs")]
    public void TheDarkResolvesAreHeldToTheDarkLongsProjectionThenTheDarkShorts(bool swapped, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            Hit(P(154.2), HelperA, P4ActionId.ShownDarkResolve, Projection(swapped ? 7 : 4)),
            Hit(P(155.05), HelperB, P4ActionId.ShownDarkResolve, Projection(swapped ? 4 : 7)),
        ]);

        var findings = Findings(new TeaP4BetaPullLogs(), pull);

        Assert.Multiple(() =>
        {
            var shown = findings.Named("The dark resolves: the dark long's projection");
            Assert.That(shown.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", shown.Details));
            Assert.That(findings.Named("The dark resolves shown: who casts it").Verdict, Is.EqualTo(Verdict.Matches));
        });
    }

    // The futures between projections go from the dark member's to the light one's.
    [TestCase(false, "Matches")]
    [TestCase(true, "Differs")]
    public void TheTethersBetweenProjectionsAreHeldToGoFromTheDarkOne(bool fromTheLight, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            fromTheLight ? Tether(P(151.96), Projection(2), Projection(7), P4TetherId.HouseArrest) : Tether(P(151.96), Projection(7), Projection(2), P4TetherId.HouseArrest),
            Tether(P(151.96), Projection(4), Projection(3), P4TetherId.RestrainingOrder),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("The tethers between projections");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    [TestCase(false, "Matches")]
    [TestCase(true, "Differs")]
    public void TheFuturesOnThePlayersAreHeldToBeTetheredFromTheLightMember(bool fromTheDark, string verdict)
    {
        var finding = Findings(new TeaP4BetaPullLogs(), TeaP4TestPull.Of(Dealt(fromTheDark))).Named("House Arrest and Restraining Order on the players");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    // The jumpers leap 18.99 y across the middle, or short of it, and the north clone (2, on 337.5) shows Optical Sight.
    [TestCase(P4Geometry.ShownJJumpLandsOut, "Matches")]
    [TestCase(P4Geometry.ShownJJumpLandsOut - 3f, "Differs")]
    public void TheShownJJumpsAreHeldToLandStraightAcrossTheMiddle(float out_, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Clones(),
            Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f),
            .. new[] { 1, 3, 4 }.SelectMany(clone => new[]
            {
                Hit(P(157.07), Clone(clone), P4ActionId.ShownJJump, ActorIds.None),
                AbilityAt(P(157.07), Clone(clone), P4ActionId.ShownJJump, OnBearing(BearingOf(clone) + 180f, out_), 0f),
            }),
            Hit(P(162.57), Clone(2), P4ActionId.ShownOpticalSightSpread, ActorIds.None),
        ]);

        var findings = Findings(new TeaP4BetaPullLogs(), pull);

        Assert.Multiple(() =>
        {
            var landed = findings.Named("The shown J Jumps land straight across the middle");
            Assert.That(landed.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", landed.Details));
            Assert.That(findings.Named("The clones that leap").Verdict, Is.EqualTo(Verdict.Matches), string.Join("; ", findings.Named("The clones that leap").Details));
            Assert.That(findings.Named("Beta's clones").Verdict, Is.EqualTo(Verdict.Matches), findings.Named("Beta's clones").Measured);
        });
    }

    // Clones 3 and 4 leap onto R2 at the south rim and clone 1 onto M1 beside MT; M1 and MT carry Solidarity's Physical
    // Vulnerability Up, or not, and all three die, at 0 HP deathsShowAfter later, unless told to live. Everyone else stands
    // in the middle.
    private static TeaPull TheJJumps(bool vulnerable, double deathsShowAfter = 1.18, bool m1Dies = true, bool r2Dies = true, bool mtDies = true)
    {
        var r2 = new Vector2(0f, 19f);
        var m1 = new Vector2(-9f, 12f);
        var mt = new Vector2(-6f, 9f);
        var spots = new Dictionary<int, Vector2> { [8] = r2, [5] = m1, [1] = mt };
        return TeaP4TestPull.Of(
        [
            .. Clones(),
            Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f),
            .. Enumerable.Range(1, 8).SelectMany(seat => Stands(seat, spots.GetValueOrDefault(seat), Jumps - 1, Jumps + 0.5)),
            .. vulnerable ? new[] { 1, 5 }.Select(seat => Gains(P(Plaints + 0.6), TeaPlaintIds.PhysicalVulnerabilityUp, 10.96f, HelperA, Player(seat))) : Enumerable.Empty<string>(),
            Hit(P(Jumps), Clone(3), P4ActionId.JJump, Player(8), targetAt: Centre + r2, aoe: true),
            AbilityAt(P(Jumps), Clone(3), P4ActionId.JJump, Centre + r2, 0f),
            Hit(P(Jumps), Clone(4), P4ActionId.JJump, Player(8), targetAt: Centre + r2, aoe: true),
            AbilityAt(P(Jumps), Clone(4), P4ActionId.JJump, Centre + r2, 0f),
            Hit(P(Jumps), Clone(1), P4ActionId.JJump, Player(5), targetAt: Centre + m1, aoe: true),
            Hit(P(Jumps), Clone(1), P4ActionId.JJump, Player(1), targetAt: Centre + mt, index: 1, count: 2, aoe: true),
            AbilityAt(P(Jumps), Clone(1), P4ActionId.JJump, Centre + m1, 0f),
            .. new[] { 8, 5, 1 }.Where(seat => seat switch { 5 => m1Dies, 8 => r2Dies, _ => mtDies })
                .Select(seat => UpdateHp(P(Jumps + deathsShowAfter), Player(seat), 0, Centre + spots[seat])),
        ]);
    }

    [Test]
    public void TwoLandingsKillAndThoseWhoCarriedSolidaritysVulnerabilityAreLeftOut()
    {
        var findings = Findings(new TeaP4BetaPullLogs(), TheJJumps(vulnerable: true));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("Two J Jumps on one player kill it").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("Anyone else within a J Jump's 10 y dies").Verdict, Is.EqualTo(Verdict.Inconclusive),
                string.Join("; ", findings.Named("Anyone else within a J Jump's 10 y dies").Details));
            Assert.That(findings.Named("The player a single J Jump lands on lives").Verdict, Is.EqualTo(Verdict.Inconclusive),
                string.Join("; ", findings.Named("The player a single J Jump lands on lives").Details));
            Assert.That(findings.Named("The player a single J Jump lands on dies if it already carries").Verdict, Is.EqualTo(Verdict.Matches),
                string.Join("; ", findings.Named("The player a single J Jump lands on dies if it already carries").Details));
        });
    }

    // M1, a carrier, lives through the single landing on it.
    [Test]
    public void ACarrierLivingThroughASingleLandingDiffers()
    {
        var pull = TheJJumps(vulnerable: true, m1Dies: false);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("The player a single J Jump lands on dies if it already carries");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Differs), string.Join("; ", finding.Details));
    }

    [TestCase(1.18, "Matches")]
    [TestCase(0.6, "Differs")]
    public void AJJumpsDeathIsHeldToShowAboutASecondAfterTheHit(double after, string verdict)
    {
        var finding = Findings(new TeaP4BetaPullLogs(), TheJJumps(vulnerable: false, after)).Named("A J Jump's death shows after the hit");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // A J Jump's own Physical Vulnerability Up on the three it hit, 4.96 s or 2.96 s.
    [TestCase(4.96f, "Matches")]
    [TestCase(2.96f, "Differs")]
    public void AJJumpsVulnerabilityIsHeldToItsSeconds(float seconds, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Clones(),
            Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f),
            Hit(P(Jumps), Clone(3), P4ActionId.JJump, Player(8), targetAt: Centre + new Vector2(0f, 19f), aoe: true),
            Gains(P(Jumps + 0.1), TeaPlaintIds.PhysicalVulnerabilityUp, seconds, Clone(3), Player(8)),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("A J Jump's Physical Vulnerability Up");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // Clone 3 on 22.5 casts Radiant Sacrament: six stand 3 to 5 y from it, untouched, one 9.5 y out, hit, and R2 7.5 y out
    // untouched, or 6.5 y out and hit, or 5 y out untouched, which leaves the circle's edge between 5 and 9.5 y.
    [TestCase(7.5f, false, "Matches")]
    [TestCase(6.5f, true, "Differs")]
    [TestCase(5f, false, "Inconclusive")]
    public void RadiantSacramentsSafeCircleIsHeldToWhomItHit(float r2Out, bool r2Hit, string verdict)
    {
        var clone = OnBearing(BearingOf(3), P4Geometry.CloneRadius) - Centre;
        var toward = -Vector2.Normalize(clone);
        var spots = Enumerable.Range(1, 8).ToDictionary(seat => seat, seat => seat switch
        {
            7 => clone + toward * 9.5f,
            8 => clone + toward * r2Out,
            _ => clone + toward * (2f + seat * 0.5f),
        });
        var at = 201.1;
        var pull = TeaP4TestPull.Of(
        [
            .. Clones(),
            Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f),
            .. Enumerable.Range(1, 8).SelectMany(seat => Stands(seat, spots[seat], at - 1, at + 0.5)),
            .. (r2Hit ? new[] { 7, 8 } : new[] { 7 }).Select((seat, i) => Hit(P(at), Clone(3), P4ActionId.RadiantSacrament, Player(seat), targetAt: Centre + spots[seat],
                                                                        index: i, count: r2Hit ? 2 : 1, aoe: true)),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("Radiant Sacrament spares whoever stands within its safe circle");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    [Test]
    public void WithoutThatVulnerabilityTheSplashMatchesAndASingleLandingThatKilledDiffers()
    {
        var findings = Findings(new TeaP4BetaPullLogs(), TheJJumps(vulnerable: false));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("Anyone else within a J Jump's 10 y dies").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Named("The player a single J Jump lands on lives").Verdict, Is.EqualTo(Verdict.Differs));
            Assert.That(findings.Named("The player a single J Jump lands on dies if it already carries").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
            Assert.That(findings.Named("The J Jumps: who casts it").Verdict, Is.EqualTo(Verdict.Matches), string.Join("; ", findings.Named("The J Jumps: who casts it").Details));
        });
    }

    // Clones 3 and 4 leap onto R2, the farthest; clone 1 onto M1, or onto MT, nearer it.
    [TestCase(5, "Matches")]
    [TestCase(1, "Differs")]
    public void EachJJumpIsHeldToTheFarthestLivingPlayer(int clone1Target, string verdict)
    {
        var r2 = new Vector2(0f, 19f);
        var m1 = new Vector2(16f, 8f);
        var mt = new Vector2(-2f, -2f);
        var spots = new Dictionary<int, Vector2> { [8] = r2, [5] = m1, [1] = mt };
        var pull = TeaP4TestPull.Of(
        [
            .. Clones(),
            Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f),
            .. Enumerable.Range(1, 8).SelectMany(seat => Stands(seat, spots.GetValueOrDefault(seat), Jumps - 1, Jumps + 0.5)),
            Hit(P(Jumps), Clone(3), P4ActionId.JJump, Player(8), targetAt: Centre + r2, aoe: true),
            Hit(P(Jumps), Clone(4), P4ActionId.JJump, Player(8), targetAt: Centre + r2, aoe: true),
            Hit(P(Jumps), Clone(1), P4ActionId.JJump, Player(clone1Target), targetAt: Centre + spots[clone1Target], aoe: true),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("Each J Jump leaps onto the living player farthest");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    // R1, the dark short, falls before the Plaints; OT, its partner, is judged by Surety 4 or 8 y from where it fell, and
    // dies. The sim judges a fallen member where it fell: House Arrest holds within 5 y.
    [TestCase(4f, "Differs")]
    [TestCase(8f, "Matches")]
    public void APairWithAFallenMemberIsJudgedWhereItFell(float apart, string verdict)
    {
        var fell = new Vector2(-10f, 0f);
        var ot = fell + new Vector2(apart, 0f);
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            UpdateHp(P(187.4), Player(7), 0, Centre + fell),
            Hit(P(Plaints), HelperA, TeaPlaintIds.Surety, Player(2), targetAt: Centre + ot),
            UpdateHp(P(Plaints + 0.63), Player(2), 0, Centre + ot),
        ]);

        var findings = Findings(new TeaP4BetaPullLogs(), pull);

        Assert.Multiple(() =>
        {
            var judged = findings.Named("A pair's Plaint judged");
            Assert.That(judged.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", judged.Details));
            Assert.That(findings.Named("Beta's Surety: its death shows").Verdict, Is.EqualTo(Verdict.Matches), findings.Named("Beta's Surety: its death shows").Measured);
        });
    }

    // Solidarity on four, one of them also judged by its pair's Surety: a stack of three or more that killed only that one
    // holds.
    [Test]
    public void ASharedSentenceOfFourHoldsLeavingOutWhomSuretyJudged()
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            .. new[] { 1, 2, 3, 5 }.Select((seat, i) => Hit(P(Plaints), HelperB, TeaPlaintIds.Solidarity, Player(seat), index: i, count: 4, aoe: true)),
            Hit(P(Plaints), HelperA, TeaPlaintIds.Surety, Player(2)),
            UpdateHp(P(Plaints + 0.63), Player(2), 0, Centre),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("Beta's Shared Sentence of three or more kills nobody");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches), string.Join("; ", finding.Details));
    }

    // A J Jump landing a second after Solidarity leaves its own Physical Vulnerability Up, which is not Solidarity's.
    [Test]
    public void SolidaritysVulnerabilityIsNotTakenForAJJumpsASecondLater()
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            Hit(P(Plaints), HelperB, TeaPlaintIds.Solidarity, Player(5), aoe: true),
            Gains(P(Plaints + 0.63), TeaPlaintIds.PhysicalVulnerabilityUp, 10.96f, HelperB, Player(5)),
            Gains(P(Plaints + 0.63), TeaPlaintIds.MagicVulnerabilityUp, 3.96f, HelperB, Player(5)),
            Gains(P(Jumps), TeaPlaintIds.PhysicalVulnerabilityUp, 4.96f, Clone(1), Player(5)),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("Beta's Solidarity: its Physical Vulnerability Up");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Matches), finding.Measured);
    }

    [TestCase(0f, "Matches")]
    [TestCase(10f, "Differs")]
    public void BetasClonesAreHeldToAlphasSpots(float off, string verdict)
    {
        var finding = Findings(new TeaP4BetaPullLogs(), TeaP4TestPull.Of([.. Clones(off), Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f)]))
            .Named("Beta's clones");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // The jumpers leap straight across the middle and stand there, each a distance off its landing, until they warp out
    // at P 173.13; clone 2, on 337.5, shows Optical Sight, and one clone shows Radiant Sacrament at P 168.12.
    private static TeaPull TheShownJJumps(int[] jumpers, float strayed = 0f, uint radiantFrom = 0) => TeaP4TestPull.Of(
        [
            .. Clones(),
            Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f),
            .. jumpers.SelectMany(clone => new[]
            {
                Hit(P(157.07), Clone(clone), P4ActionId.ShownJJump, ActorIds.None),
                AbilityAt(P(157.07), Clone(clone), P4ActionId.ShownJJump, OnBearing(BearingOf(clone) + 180f, P4Geometry.ShownJJumpLandsOut), 0f),
                Placed(P(157.2), Clone(clone), OnBearing(BearingOf(clone) + 180f, P4Geometry.ShownJJumpLandsOut + strayed), 0f),
                Timeline(173.13, Clone(clone), TeaP4LogIds.WarpStart),
            }),
            Hit(P(162.57), Clone(2), P4ActionId.ShownOpticalSightSpread, ActorIds.None),
            .. radiantFrom == 0 ? Enumerable.Empty<string>() : new[] { Hit(P(168.12), radiantFrom, P4ActionId.ShownRadiantSacrament, ActorIds.None) },
        ]);

    [TestCase(new[] { 1, 3, 4 }, "Matches")]
    [TestCase(new[] { 1, 2, 3 }, "Differs")]
    public void TheCloneThatShowsOpticalSightIsHeldNotToLeap(int[] jumpers, string verdict)
    {
        var finding = Findings(new TeaP4BetaPullLogs(), TheShownJJumps(jumpers)).Named("The clones that leap");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    [TestCase(0f, "Matches")]
    [TestCase(2f, "Differs")]
    public void TheJumpersAreHeldToStandOnTheirShownLandings(float strayed, string verdict)
    {
        var finding = Findings(new TeaP4BetaPullLogs(), TheShownJJumps([1, 3, 4], strayed)).Named("The jumpers stand on their shown landings");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    // From clone 3, a jumper on its landing; from clone 2, which did not leap; or from a helper.
    [TestCase(3, "Matches", "Matches")]
    [TestCase(2, "Differs", "Matches")]
    [TestCase(0, "NotInTheseLogs", "Differs")]
    public void RadiantSacramentShownIsHeldToComeFromAJumperOnItsLanding(int clone, string fromALanding, string caster)
    {
        var findings = Findings(new TeaP4BetaPullLogs(), TheShownJJumps([1, 3, 4], radiantFrom: clone == 0 ? HelperA : Clone(clone)));

        Assert.Multiple(() =>
        {
            var shown = findings.Named("Radiant Sacrament shown from a jumper's shown landing");
            Assert.That(shown.Verdict, Is.EqualTo(Enum.Parse<Verdict>(fromALanding)), string.Join("; ", shown.Details));
            var cast = findings.Named("Radiant Sacrament shown: who casts it");
            Assert.That(cast.Verdict, Is.EqualTo(Enum.Parse<Verdict>(caster)), string.Join("; ", cast.Details));
        });
    }

    // The light resolves on H1's and OT's projections, the Shared Sentence on M1's and the Reprobation on MT's and M2's, or
    // each on a wrong one: R1's for OT's, R2's for M1's, H2's for M2's.
    [TestCase(false, "Matches")]
    [TestCase(true, "Differs")]
    public void TheOtherShowsAreHeldToTheirRolesProjections(bool wrong, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            Hit(P(155.1), HelperA, P4ActionId.ShownLightResolve, Projection(3)),
            Hit(P(155.1), HelperB, P4ActionId.ShownLightResolve, Projection(wrong ? 7 : 2)),
            Hit(P(156.17), HelperA, P4ActionId.ShownSharedSentence, Projection(wrong ? 8 : 5)),
            Hit(P(164.67), HelperA, P4ActionId.ShownIndividualReprobation, Projection(1)),
            Hit(P(164.67), HelperB, P4ActionId.ShownIndividualReprobation, Projection(wrong ? 4 : 6)),
        ]);

        var findings = Findings(new TeaP4BetaPullLogs(), pull);

        Assert.Multiple(() =>
        {
            foreach (var name in new[] { "The light resolves: both light pair members' projections", "Beta's Shared Sentence: its holder's projection",
                                         "The Reprobation shown: the two beacons' projections" })
                Assert.That(findings.Named(name).Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), name + ": " + string.Join("; ", findings.Named(name).Details));
            foreach (var name in new[] { "The light resolves shown: who casts it", "Beta's Shared Sentence shown: who casts it", "The Reprobation shown: who casts it" })
                Assert.That(findings.Named(name).Verdict, Is.EqualTo(Verdict.Matches), name + ": " + string.Join("; ", findings.Named(name).Details));
        });
    }

    [TestCase(TeaPlaintRules.SeverityMagicVulnerability, TeaPlaintRules.SeverityPhysicalVulnerability, "Matches")]
    [TestCase(TeaPlaintRules.SeverityMagicVulnerability - 2f, TeaPlaintRules.SeverityPhysicalVulnerability - 2f, "Differs")]
    public void SolidaritysVulnerabilitiesAreHeldToTheirSeconds(float magic, float physical, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            Hit(P(Plaints), HelperB, TeaPlaintIds.Solidarity, Player(5), aoe: true),
            Gains(P(Plaints + 0.63), TeaPlaintIds.PhysicalVulnerabilityUp, physical, HelperB, Player(5)),
            Gains(P(Plaints + 0.63), TeaPlaintIds.MagicVulnerabilityUp, magic, HelperB, Player(5)),
        ]);

        var findings = Findings(new TeaP4BetaPullLogs(), pull);

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("Beta's Solidarity: its Magic Vulnerability Up").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)),
                findings.Named("Beta's Solidarity: its Magic Vulnerability Up").Measured);
            Assert.That(findings.Named("Beta's Solidarity: its Physical Vulnerability Up").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)),
                findings.Named("Beta's Solidarity: its Physical Vulnerability Up").Measured);
        });
    }

    // OT, the light short, takes Surety 8 y from R1 and shows 0 HP that long after.
    [TestCase(TeaPlaintRules.DeathShowsAfter, "Matches")]
    [TestCase(TeaPlaintRules.DeathShowsAfter + 0.8f, "Differs")]
    public void SuretysDeathIsHeldToShowItsDelayAfterTheHit(float after, string verdict)
    {
        var ot = new Vector2(-2f, 0f);
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            Hit(P(Plaints), HelperA, TeaPlaintIds.Surety, Player(2), targetAt: Centre + ot),
            UpdateHp(P(Plaints + after), Player(2), 0, Centre + ot),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("Beta's Surety: its death shows after the hit");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured);
    }

    // One helper's Surety on each pair, naming both its members, or one helper's on all four.
    [TestCase(false, "Matches")]
    [TestCase(true, "Differs")]
    public void SuretyIsHeldToOneHelperAPair(bool oneForBoth, string verdict)
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            Hit(P(Plaints), HelperA, TeaPlaintIds.Surety, Player(2)),
            Hit(P(Plaints), HelperA, TeaPlaintIds.Surety, Player(7)),
            Hit(P(Plaints), oneForBoth ? HelperA : HelperB, TeaPlaintIds.Surety, Player(3)),
            Hit(P(Plaints), oneForBoth ? HelperA : HelperB, TeaPlaintIds.Surety, Player(4)),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("Beta's Plaint of Surety: who casts it");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), string.Join("; ", finding.Details));
    }

    // R2, both clones on it, lives.
    [Test]
    public void TwoLandingsOnAPlayerThatLivedDiffer()
    {
        var finding = Findings(new TeaP4BetaPullLogs(), TheJJumps(vulnerable: false, r2Dies: false)).Named("Two J Jumps on one player kill it");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Differs), string.Join("; ", finding.Details));
    }

    // MT, 4.2 y from clone 1's landing on M1, lives.
    [Test]
    public void ABystanderLivingInALandingsReachDiffers()
    {
        var finding = Findings(new TeaP4BetaPullLogs(), TheJJumps(vulnerable: false, mtDies: false)).Named("Anyone else within a J Jump's 10 y dies");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Differs), string.Join("; ", finding.Details));
    }

    // Clone 1 lands on M1 and clone 2 on MT, 6 y apart, each taking the other in, and both die: two caught in another's
    // landing, which the sim kills, not two single landings that killed. Clone 3 lands on R2 alone, far off, and R2 lives.
    [Test]
    public void ASingleLandingInsideAnothersReachIsASplashAndALoneOneThatLivedMatches()
    {
        var m1 = new Vector2(-9f, 12f);
        var mt = new Vector2(-3f, 12f);
        var r2 = new Vector2(14f, -12f);
        var spots = new Dictionary<int, Vector2> { [5] = m1, [1] = mt, [8] = r2 };
        var pull = TeaP4TestPull.Of(
        [
            .. Clones(),
            Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f),
            .. Enumerable.Range(1, 8).SelectMany(seat => Stands(seat, spots.GetValueOrDefault(seat), Jumps - 1, Jumps + 0.5)),
            Hit(P(Jumps), Clone(1), P4ActionId.JJump, Player(5), targetAt: Centre + m1, count: 2, aoe: true),
            Hit(P(Jumps), Clone(1), P4ActionId.JJump, Player(1), targetAt: Centre + mt, index: 1, count: 2, aoe: true),
            AbilityAt(P(Jumps), Clone(1), P4ActionId.JJump, Centre + m1, 0f),
            Hit(P(Jumps), Clone(2), P4ActionId.JJump, Player(1), targetAt: Centre + mt, count: 2, aoe: true),
            Hit(P(Jumps), Clone(2), P4ActionId.JJump, Player(5), targetAt: Centre + m1, index: 1, count: 2, aoe: true),
            AbilityAt(P(Jumps), Clone(2), P4ActionId.JJump, Centre + mt, 0f),
            Hit(P(Jumps), Clone(3), P4ActionId.JJump, Player(8), targetAt: Centre + r2, aoe: true),
            AbilityAt(P(Jumps), Clone(3), P4ActionId.JJump, Centre + r2, 0f),
            .. new[] { 5, 1 }.Select(seat => UpdateHp(P(Jumps + 1.18), Player(seat), 0, Centre + spots[seat])),
        ]);

        var findings = Findings(new TeaP4BetaPullLogs(), pull);

        Assert.Multiple(() =>
        {
            Assert.That(findings.Named("Anyone else within a J Jump's 10 y dies").Verdict, Is.EqualTo(Verdict.Matches),
                string.Join("; ", findings.Named("Anyone else within a J Jump's 10 y dies").Details));
            Assert.That(findings.Named("The player a single J Jump lands on lives").Verdict, Is.EqualTo(Verdict.Matches),
                string.Join("; ", findings.Named("The player a single J Jump lands on lives").Details));
            Assert.That(findings.Named("Anyone else within a J Jump's 10 y dies").Details, Has.Exactly(2).Contains("and within another's 10 y"));
            Assert.That(findings.Named("Two J Jumps on one player kill it").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
        });
    }

    // Solidarity on four that no Surety judged, and one of them dies.
    [Test]
    public void ASharedSentenceOfFourThatKilledDiffers()
    {
        var pull = TeaP4TestPull.Of(
        [
            .. Dealt(),
            .. new[] { 1, 5, 6, 8 }.Select((seat, i) => Hit(P(Plaints), HelperB, TeaPlaintIds.Solidarity, Player(seat), index: i, count: 4, aoe: true)),
            UpdateHp(P(Plaints + 0.63), Player(5), 0, Centre),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("Beta's Shared Sentence of three or more kills nobody");

        Assert.That(finding.Verdict, Is.EqualTo(Verdict.Differs), string.Join("; ", finding.Details));
    }

    // R2, landed on by clone 3, walks through its landing at 4 y/s, on it as the J Jumps go out or a second before.
    [TestCase(0.0, "Matches")]
    [TestCase(1.0, "Differs")]
    public void AJJumpsReadIsHeldToWhenItsPlayerStoodOnItsLanding(double early, string verdict)
    {
        var r2 = new Vector2(0f, 19f);
        var pull = TeaP4TestPull.Of(
        [
            .. Clones(),
            Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f),
            .. Walks(8, r2 - new Vector2(0f, 4f), r2 + new Vector2(0f, 4f), Jumps - early - 1, Jumps - early + 1),
            Hit(P(Jumps), Clone(3), P4ActionId.JJump, Player(8), targetAt: Centre + r2, aoe: true),
            AbilityAt(P(Jumps), Clone(3), P4ActionId.JJump, Centre + r2, 0f),
        ]);

        var finding = Findings(new TeaP4BetaPullLogs(), pull).Named("Each J Jump reads its player as it goes out");

        Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)), finding.Measured + ": " + string.Join("; ", finding.Details));
    }

    [Test]
    public void ABetaPullWithNothingButItsProjectionPrintsNoNumber()
    {
        var findings = Findings(new TeaP4BetaPullLogs(), TeaP4TestPull.Of([Cast(P(133.8), Alexander, P4ActionId.FateProjectionBeta, 5f)]));

        Assert.That(findings.Select(f => f.Measured + string.Join("", f.Details)), Has.None.Contains("NaN"));
    }
}
