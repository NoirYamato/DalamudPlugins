using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;
using static AnoMech.Tests.DsrP6Runs;

namespace AnoMech.Tests;

// The whole phase at the times the fight has it, on the clock from both dragons turning targetable (DsrP6Runs has the pinned roll).
public class DsrP6NidhoggHraesvelgrTimelineTests
{
    private const float Slack = 0.07f;

    private static readonly (uint Id, float[] At)[] Bars =
    [
        (P6ActionId.DreadWyrmsbreath, [11.54f]),
        (P6ActionId.GreatWyrmsbreathGlowing, [11.54f]),
        (P6ActionId.DreadWyrmsbreathGlowing, [131.87f]),
        (P6ActionId.GreatWyrmsbreath, [131.87f]),
        (P6ActionId.SwirlingBlizzard, [11.54f, 131.87f]),
        (P6ActionId.HraesvelgrAkhAfah, [28.96f, 98.18f]),
        (P6ActionId.NidhoggAkhAfah, [28.96f, 98.18f]),
        (P6ActionId.RightWingHeadDown, [42.79f]),
        (P6ActionId.LeftWingHeadUp, [110.85f]),
        (P6ActionId.NidhoggCauterize, [46.36f, 146.50f]),
        (ActionId.WrothFlames, [62.88f]),
        (ActionId.AkhMorn, [68.18f]),
        (ActionId.HraesvelgrCauterize, [71.25f, 146.50f]),
        (ActionId.FlameBlast, [74.49f, 74.49f, 74.49f, 76.49f, 76.49f, 76.49f, 79.49f, 79.49f, 79.49f]),
        (ActionId.HotTail, [82.59f]),
        (ActionId.HotTailHit, [82.59f]),
        (ActionId.HotWing, [112.85f]),
        (ActionId.HotWingHit, [112.85f, 112.85f]),
        (P6ActionId.RevengeOfTheHorde, [159.73f, 159.73f]),
    ];

    // When each effect goes out: a bar's is its start and the sheet's cast time.
    private static readonly (uint Id, float[] At, int[] Hits)[] Hits =
    [
        (P6ActionId.SwirlingBlizzard, [18.53f, 138.86f], [0, 0]),
        (P6ActionId.FlameBreath, [18.63f, 18.63f, 18.63f, 138.95f, 138.95f, 138.95f], [2, 2, 2, 1, 1, 1]),
        (P6ActionId.IceBreath, [18.63f, 18.63f, 18.63f, 138.95f, 138.95f, 138.95f], [2, 2, 2, 1, 1, 1]),
        (P6ActionId.HolyBreath, [18.65f], [0]),
        (P6ActionId.DarkBreath, [138.97f], [0]),
        (P6ActionId.StaggeringBreath, [18.65f, 138.97f], [1, 1]),
        (P6ActionId.MortalVow, [25.80f], [1]),
        (P6ActionId.HraesvelgrAkhAfahHit, [37.16f, 106.37f], [4, 4]),
        (P6ActionId.NidhoggAkhAfahHit, [37.16f, 106.37f], [4, 4]),
        (P6ActionId.RightWingHit, [51.07f], [0]),
        (P6ActionId.LeftWingHit, [119.50f], [0]),
        (P6ActionId.HallowedPlume, [51.07f, 51.07f, 119.50f, 119.50f], [1, 1, 1, 1]),
        (P6ActionId.NidhoggCauterize, [51.36f, 151.50f], [0, 4]),
        (ActionId.MortalVowPass, [59.87f, 93.93f, 127.99f, 162.06f], [1, 1, 1, 1]),
        (ActionId.AkhMorn, [76.16f], [8]),
        (ActionId.AkhMornFollowUp, [77.82f, 79.38f, 80.94f], [8, 8, 8]),
        (ActionId.HraesvelgrCauterize, [76.24f, 151.50f], [0, 4]),
        (ActionId.FlameBlast, [79.48f, 79.48f, 79.48f, 81.48f, 81.48f, 81.48f, 84.47f, 84.47f, 84.47f], [0, 0, 0, 0, 0, 0, 0, 0, 0]),
        (ActionId.HotTailHit, [89.09f], [0]),
        (ActionId.HotWingHit, [119.34f, 119.34f], [0, 0]),
        (ActionId.SpreadingFlames, [89.95f, 89.95f, 89.95f, 89.95f], [0, 0, 0, 0]),
        (ActionId.EntangledFlames, [89.95f, 89.95f], [2, 2]),
        (P6ActionId.Touchdown, [157.60f, 157.60f], [0, 0]),
        (P6ActionId.TouchdownHit, [158.49f, 158.49f], [8, 8]),
    ];

    [Test]
    public void EveryBarStartsAndEveryHitGoesOutOnTime()
    {
        var run = Clears(Pin);

        Assert.Multiple(() =>
        {
            foreach (var (id, at) in Bars) Assert.That(run.Times("cast", id), Is.EqualTo(at).Within(Slack), $"bars of 0x{id:X}");
            foreach (var (id, at, hits) in Hits)
            {
                var rows = run.Of("ability", id);
                Assert.That(rows.Select(run.At), Is.EqualTo(at).Within(Slack), $"hits of 0x{id:X}");
                Assert.That(rows.Select(row => run.Hit(row).Count), Is.EqualTo(hits), $"who is in 0x{id:X}");
            }
        });
    }

    // Nothing comes but what the two tables above and the swings name, and what the battle to the south does.
    [Test]
    public void NothingElseIsCast()
    {
        var run = Clears(Pin);
        var known = Bars.Select(bar => bar.Id).Concat(Hits.Select(hit => hit.Id)).Append(P6ActionId.NidhoggSwing).Append(P6ActionId.HraesvelgrSwing)
            .Select(id => $"{id}").ToHashSet();
        var south = run.SouthernFighters();

        var others = run.Rows.Where(row => row["kind"] is "cast" or "ability" && !run.Seats.ContainsKey(row["actor"]) && !south.Contains(row["actor"])
            && !known.Contains(row["id"]));

        Assert.That(others.Select(row => $"{row["kind"]} {row["id"]} {row["name"]}").Distinct(), Is.Empty);
    }

    [Test]
    public void EachDragonSwingsAtItsOwnTankAndAtNobodyElse([Values(MainTank, MeleeDpsA)] PartyRole player)
    {
        var run = Clears(null, player: player);

        Assert.Multiple(() =>
        {
            foreach (var (id, at, tank) in new[]
                     {
                         (P6ActionId.NidhoggSwing, DsrP6NidhoggHraesvelgrScenario.NidhoggSwingsAt, MainTank),
                         (P6ActionId.HraesvelgrSwing, DsrP6NidhoggHraesvelgrScenario.HraesvelgrSwingsAt, OffTank),
                     })
            {
                Assert.That(run.Times("ability", id), Is.EqualTo(at).Within(Slack));
                Assert.That(run.Of("ability", id).Select(row => string.Join(" ", run.Hit(row))).Distinct(), Is.EqualTo(new[] { $"{tank}" }));
            }
            Assert.That((DsrP6NidhoggHraesvelgrScenario.NidhoggSwingsAt.Length, DsrP6NidhoggHraesvelgrScenario.HraesvelgrSwingsAt.Length), Is.EqualTo((11, 16)));
        });
    }

    private static readonly Vector2 West = new(-22f, 0f), East = new(22f, 0f);

    // Where each dragon is, which way it looks and whether it can be hit, on either side of each of its flights.
    private static readonly (float At, bool OfNidhogg, Vector2 Place, float Facing, bool Targetable)[] Stands =
    [
        (-1f, true, West, MathF.PI / 2f, false), (-1f, false, East, -MathF.PI / 2f, false),
        (0.1f, true, West, MathF.PI / 2f, true), (0.1f, false, East, -MathF.PI / 2f, true),
        (40.9f, true, West, MathF.PI / 2f, true), (41.1f, true, West, MathF.PI / 2f, false),
        (42.3f, true, new(-11f, -34f), 0f, true), (51.45f, true, new(-11f, -34f), 0f, false), (54.5f, true, West, MathF.PI / 2f, true),
        (65.8f, false, East, -MathF.PI / 2f, true), (65.95f, false, East, -MathF.PI / 2f, false),
        (67.1f, false, new(11f, 34f), MathF.PI, true), (76.3f, false, new(11f, 34f), MathF.PI, false), (81.5f, false, East, -MathF.PI / 2f, true),
        (144.1f, true, West, MathF.PI / 2f, false), (144.1f, false, East, -MathF.PI / 2f, false),
        (145.3f, true, new(-11f, -34f), 0f, true), (145.3f, false, new(11f, -34f), 0f, true),
        (151.6f, true, new(-11f, -34f), 0f, false), (151.6f, false, new(11f, -34f), 0f, false),
        (157.7f, true, Vector2.Zero, 0f, false), (157.7f, false, new(0f, 25f), MathF.PI, false),
        (158.6f, true, Vector2.Zero, 0f, true), (158.6f, false, new(0f, 25f), MathF.PI, true),
    ];

    [Test]
    public void TheDragonsStandAndFlyWhereAndWhenTheyDoAndFallOnTheClock()
    {
        var wrong = new List<string>();
        var falls = new Dictionary<bool, float>();
        Clears(Pin, probe: p =>
        {
            var state = Scenario(p).State!;
            foreach (var (at, ofNidhogg, place, facing, targetable) in Stands)
            {
                if (!p.Crossed(at - state.StartsAt)) continue;
                var dragon = (ofNidhogg ? state.Nidhogg : state.Hraesvelgr)!;
                if (Vector2.Distance(Flat(dragon.Position), place) > 0.05f || MathF.Abs(MathF.IEEERemainder(dragon.Rotation - facing, 2f * MathF.PI)) > 0.01f)
                    wrong.Add($"{at}: {(ofNidhogg ? "Nidhogg" : "Hraesvelgr")} at {Flat(dragon.Position)} turned {dragon.Rotation:F2}");
                if (dragon.Targetable != targetable) wrong.Add($"{at}: {(ofNidhogg ? "Nidhogg" : "Hraesvelgr")} targetable {dragon.Targetable}");
            }
            foreach (var (ofNidhogg, dragon) in new[] { (true, state.Nidhogg), (false, state.Hraesvelgr) })
                if (dragon is { Dead: true }) falls.TryAdd(ofNidhogg, p.Time + state.StartsAt);
        });

        Assert.Multiple(() =>
        {
            Assert.That(wrong, Is.Empty);
            Assert.That(falls[true], Is.EqualTo(166.60f).Within(Slack));
            Assert.That(falls[false], Is.EqualTo(170.51f).Within(Slack));
        });
    }

    // The Vow and its Atonement go with Nidhogg, Hraesvelgr's form and neurolink as he is beaten, his oath with himself; and
    // nothing is left to wait for but the bodies' fading, not the last bars that never ended.
    [Test]
    public void TheEndTakesWhatTheDragonsGave()
    {
        var gone = new Dictionary<ushort, float>();
        var beaten = "";
        var run = Clears(Pin, probe: p =>
        {
            var state = Scenario(p).State!;
            var now = p.Time + state.StartsAt;
            if (now < 160f) return;
            var party = PerRole.All.Select(role => p.Member(role)!).ToList();
            foreach (var status in new[] { StatusId.MortalVow, StatusId.MortalAtonement })
                if (now > 162.5f && !party.Any(member => member.HasStatus(status))) gone.TryAdd(status, now);
            foreach (var status in new[] { P6StatusId.HraesvelgrsForm, P6StatusId.Neurolink })
                if (!state.Hraesvelgr!.HasStatus(status)) gone.TryAdd(status, now);
            if (p.Crossed(169f - state.StartsAt)) beaten = string.Join(" ", state.Hraesvelgr!.ActiveStatuses.Select(status => status.StatusId));
        });

        Assert.Multiple(() =>
        {
            foreach (var (status, at) in new[]
                     {
                         (StatusId.MortalVow, 166.60f), (StatusId.MortalAtonement, 166.60f),
                         (P6StatusId.HraesvelgrsForm, 168.46f), (P6StatusId.Neurolink, 168.46f),
                     })
                Assert.That(gone.GetValueOrDefault(status), Is.EqualTo(at).Within(Slack), $"{status}");
            Assert.That(beaten, Is.EqualTo($"{P6StatusId.SolemnVow}"));
            Assert.That(run.Run.Elapsed + run.State.StartsAt, Is.InRange(173f, 177f));
        });
    }

    [Test]
    public void TheStaggeringBreathsLeaveStraightAhead()
    {
        var run = Clears(Pin);
        Assert.That(run.Of("ability", P6ActionId.StaggeringBreath).Select(row => MathF.Round(float.Parse(row["rot"], CultureInfo.InvariantCulture), 2)),
            Is.EqualTo(new[] { 1.57f, -1.57f }));
    }

    [Test]
    public void TheDirectorIsToldThePhaseHasCome()
    {
        var run = Clears(Pin, stopAt: 2f);
        var checkpoint = run.Rows.Single(row => row["kind"] == "director" && row["id"] == $"0x{DirectorCheckpoint:X}");
        Assert.That(checkpoint["detail"], Does.StartWith($"values={SimTimeline.Params(1, 0x2D)}"));
        Assert.That(run.At(checkpoint), Is.EqualTo(-3.19f).Within(Slack));
    }

    [Test]
    public void BothShowAkhAfahsModelStateFromItsBarToItsHits()
    {
        var changes = new List<(float At, bool OfNidhogg, byte To)>();
        var last = new Dictionary<bool, byte> { [true] = 0, [false] = 0 };
        Clears(Pin, probe: p =>
        {
            var state = Scenario(p).State!;
            foreach (var (ofNidhogg, dragon) in new[] { (true, state.Nidhogg), (false, state.Hraesvelgr) })
            {
                if (dragon?.Proxy is not { Exists: true } proxy || proxy.ModelState == last[ofNidhogg]) continue;
                last[ofNidhogg] = proxy.ModelState;
                changes.Add((p.Time + state.StartsAt, ofNidhogg, proxy.ModelState));
            }
        });

        foreach (var ofNidhogg in new[] { true, false })
        {
            var its = changes.Where(change => change.OfNidhogg == ofNidhogg).ToList();
            Assert.That(its.Select(change => change.At), Is.EqualTo(new[] { 28.89f, 38.32f, 98.11f, 107.54f }).Within(Slack));
            Assert.That(its.Select(change => change.To), Is.EqualTo(new byte[] { 0x1C, 0, 0x1C, 0 }));
        }
    }

    // A tether of either Wyrmsbreath reads 196 within 23 y of its dragon and its own element beyond.
    [Test]
    public void EachBreathsTetherShowsArrowsUntilItIsLongEnough()
    {
        var wrong = new List<string>();
        var shown = new HashSet<ushort>();
        var counts = new List<(float At, int Tethers)>();
        Clears(Pin, probe: p =>
        {
            var state = Scenario(p).State!;
            var now = p.Time + state.StartsAt;
            var tethers = p.World.Children.OfType<SimTether>().Where(tether => tether is { IsActive: true, A: ISimPartyMember }).ToList();
            foreach (var at in new[] { 11.40f, 11.55f, 18.55f, 18.75f, 131.70f, 131.90f, 138.85f, 139.05f })
                if (p.Crossed(at - state.StartsAt)) counts.Add((at, tethers.Count));
            foreach (var tether in tethers)
            {
                shown.Add(tether.TetherId);
                var breath = state.Tethers[now < 60f ? 0 : 1][((ISimPartyMember)tether.A!).Role];
                var dragon = breath == DsrP6Breath.Fire ? state.Nidhogg! : state.Hraesvelgr!;
                if (tether.B != dragon) wrong.Add($"{now:F2}: {((ISimPartyMember)tether.A!).Role}'s goes to the other dragon");
                var length = Vector2.Distance(Flat(tether.A!.Position), Flat(dragon.Position));
                var reads = length < P6Geometry.TetherLongerThan ? P6TetherId.TooShort : breath == DsrP6Breath.Fire ? P6TetherId.Fire : P6TetherId.Ice;
                if (MathF.Abs(length - P6Geometry.TetherLongerThan) > 0.3f && tether.TetherId != reads) wrong.Add($"{now:F2}: {tether.TetherId} at {length:F1} y");
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(wrong.Take(3), Is.Empty);
            Assert.That(shown, Is.EquivalentTo(new[] { P6TetherId.Fire, P6TetherId.Ice, P6TetherId.TooShort }));
            Assert.That(counts.Select(count => count.Tethers), Is.EqualTo(new[] { 0, 6, 6, 0, 0, 6, 6, 0 }));
        });
    }

    [TestCase(DsrP6HealthLead.None, null)]
    [TestCase(DsrP6HealthLead.Nidhogg, P6TetherId.HitNidhogg)]
    [TestCase(DsrP6HealthLead.Hraesvelgr, P6TetherId.HitHraesvelgr)]
    public void TheTetherBetweenTheDragonsSaysWhichToHitUnderAkhAfahAlone(DsrP6HealthLead lead, ushort? reads)
    {
        var shown = new Dictionary<ushort, (float First, float Last)>();
        Clears(o =>
        {
            Pin(o);
            o.FirstHealthLead = lead;
            o.Parts = (DsrP6NidhoggHraesvelgrPart.Wyrmsbreath, DsrP6NidhoggHraesvelgrPart.AkhAfahAndHallowedWings);
        }, probe: p =>
        {
            var state = Scenario(p).State!;
            foreach (var tether in p.World.Children.OfType<SimTether>().Where(tether => tether.IsActive && tether.A == state.Nidhogg && tether.B == state.Hraesvelgr))
                shown[tether.TetherId] = (shown.TryGetValue(tether.TetherId, out var seen) ? seen.First : p.Time + state.StartsAt, p.Time + state.StartsAt);
        });

        if (reads is not { } id)
        {
            Assert.That(shown, Is.Empty);
            return;
        }
        Assert.That(shown.Keys, Is.EqualTo(new[] { id }));
        Assert.That(shown[id].First, Is.EqualTo(28.97f).Within(0.1f));
        Assert.That(shown[id].Last, Is.InRange(30f, 37.2f), "the party answers it before the hits");
    }

    // Nidhogg's and Hraesvelgr's percents along the fight's clock, where no roll of Akh Afah's moves them.
    [Test]
    public void TheDragonsHealthFallsOnTheClock()
    {
        (float At, float Nidhogg, float Hraesvelgr)[] onTheClock =
        [
            (0.5f, 100f, 100f), (5.5f, 97f, 97f), (43f, 66f, 62f), (63f, 63f, 45f), (76.2f, 51f, 42f), (88.2f, 39f, 41f), (118.2f, 26f, 24f),
            (130.2f, 21f, 16f), (142.2f, 12f, 6f), (151.2f, 7f, 3f),
        ];
        var shown = new List<(float At, float Nidhogg, float Hraesvelgr)>();
        Clears(Pin, probe: p =>
        {
            var state = Scenario(p).State!;
            foreach (var (at, _, _) in onTheClock)
                if (p.Crossed(at - state.StartsAt)) shown.Add((at, Health(state.Nidhogg!), Health(state.Hraesvelgr!)));
        });

        Assert.Multiple(() =>
        {
            Assert.That(shown.Select(at => at.Nidhogg), Is.EqualTo(onTheClock.Select(at => at.Nidhogg)).Within(1.6f));
            Assert.That(shown.Select(at => at.Hraesvelgr), Is.EqualTo(onTheClock.Select(at => at.Hraesvelgr)).Within(1.6f));
        });
    }

    // The six in the cones: clean after the first Wyrmsbreath, boiling or freezing after the second until the dives.
    [Test]
    public void TheDebuffsRunFromTheSecondBreathsToTheLastDives()
    {
        var held = new Dictionary<float, string>();
        Clears(Pin, probe: p =>
        {
            var state = Scenario(p).State!;
            foreach (var at in new[] { 18.75f, 139.05f, 149.8f, 150.05f, 151.1f, 152.6f })
                if (p.Crossed(at - state.StartsAt))
                    held[at] = string.Join(" ", PerRole.All.Select(role => (role, status: Debuff(p.Member(role)!))).Where(one => one.status != 0)
                        .Select(one => $"{one.role}:{one.status}"));
        });
        string Both(ushort fire, ushort ice) => string.Join(" ", PerRole.All.Where(role => !role.IsTank())
            .Select(role => $"{role}:{(SecondFire.Contains(role) ? fire : ice)}"));

        Assert.Multiple(() =>
        {
            Assert.That(held[18.75f], Is.Empty);
            Assert.That(held[139.05f], Is.EqualTo(Both(P6StatusId.Boiling, P6StatusId.Freezing)));
            Assert.That(held[149.8f], Is.EqualTo(Both(P6StatusId.Boiling, P6StatusId.Freezing)));
            Assert.That(held[150.05f], Is.EqualTo(Both(P6StatusId.Pyretic, P6StatusId.DeepFreeze)));
            Assert.That(held[151.1f], Is.EqualTo(Both(P6StatusId.Pyretic, P6StatusId.DeepFreeze)));
            Assert.That(held[152.6f], Is.EqualTo($"{MainTank}:{StatusId.Burns} {OffTank}:{StatusId.Frostbite}"));
        });

        static ushort Debuff(SimCharacter member)
            => new[] { P6StatusId.Boiling, P6StatusId.Freezing, P6StatusId.Pyretic, P6StatusId.DeepFreeze, StatusId.Burns, StatusId.Frostbite }
                .FirstOrDefault(member.HasStatus);
    }

    // Whose each debuff is, as its icon says.
    [Test]
    public void TheDebuffsAreTheDragonsThatGaveThem()
    {
        var run = Clears(Pin);
        Assert.Multiple(() =>
        {
            foreach (var status in new[] { P6StatusId.Boiling, P6StatusId.Pyretic })
                Assert.That(run.Of("status_gain", status).Select(row => row["target_name"]).Distinct(), Is.EqualTo(new[] { "Nidhogg" }), $"{status}");
            foreach (var status in new[] { P6StatusId.Freezing, P6StatusId.DeepFreeze })
                Assert.That(run.Of("status_gain", status).Select(row => row["target_name"]).Distinct(), Is.EqualTo(new[] { "Hraesvelgr" }), $"{status}");
        });
    }

    // One part alone, as a headless run pins it, ends as the next begins.
    [Test]
    public void APartAloneStopsAtTheNextOnesStart()
    {
        var run = Clears(Only(DsrP6NidhoggHraesvelgrPart.SecondAkhAfah));
        Assert.Multiple(() =>
        {
            Assert.That(run.Rows.Where(row => row["kind"] == "cast").Select(run.At).Min(), Is.GreaterThan(96.2f));
            Assert.That(run.Rows.Where(row => row["kind"] is "cast" or "ability").Select(run.At).Max(), Is.InRange(127f, 131f));
        });
    }

    // To the DPS rolled, the main tank, the off tank, the melee who hasn't had it and the caster, each leaving Mortal
    // Atonement behind; the first one's is over by the last pass, so a caster can take that one again.
    [Test]
    public void MortalVowGoesRoundInTheStratsOrder([Values(MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps)] PartyRole first)
    {
        PartyRole[] order = [first, MainTank, OffTank, first == MeleeDpsA ? MeleeDpsB : MeleeDpsA, CasterDps];
        var held = new List<string>();
        Clears(o =>
        {
            Pin(o);
            o.FirstMortalVow = first;
        }, probe: p =>
        {
            var state = Scenario(p).State!;
            foreach (var at in DsrP6NidhoggHraesvelgrScenario.VowPassesAt.Prepend(DsrP6NidhoggHraesvelgrScenario.VowLands))
                if (p.Crossed(at + 0.1f - state.StartsAt))
                    held.Add(string.Join(" ", PerRole.All.Where(role => p.Member(role)!.HasStatus(StatusId.MortalVow)))
                             + " after " + string.Join(" ", PerRole.All.Where(role => p.Member(role)!.HasStatus(StatusId.MortalAtonement))));
        });

        var after = order.Select((holder, pass) => $"{holder} after {string.Join(" ", order.Take(pass).Skip(pass == 4 ? 1 : 0).Order())}");
        Assert.That(held, Is.EqualTo(after));
    }

    [Test]
    public void TheMusicStopsBeforeTheDragonsAndTheirsStartsAsTheyShow()
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(DsrP6NidhoggHraesvelgrScenario), 0, 5, new ScenarioRunOptions
        {
            StopAt = 5f, Configure = config => config.SuppressBgm = false, Probe = p => timeline ??= p.Fake.Timeline,
        });
        var switches = timeline!.Rows.Where(row => row["kind"] == "bgm" && row["detail"] == "switch").Select(row => (row["id"], float.Parse(row["t"]) - 3.5f)).ToList();

        Assert.That(run.Passed, run.ToString);
        Assert.That(switches.Select(one => one.Item1), Is.EqualTo(new[] { $"{BgmId.Silence}", $"{BgmId.RevengeTwofold}" }));
        Assert.That(switches[0].Item2, Is.LessThan(-3.1f));
        Assert.That(switches[1].Item2, Is.EqualTo(-0.16f).Within(Slack));
    }
}
