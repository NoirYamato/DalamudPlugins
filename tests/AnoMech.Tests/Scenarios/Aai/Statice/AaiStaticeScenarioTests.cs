using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai;
using AnoMech.Scenarios.Aai.Statice;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins what a player can pick and which bombs go off:
// a gun that stacks first and leaves the south-east slice blank, one that spreads first and leaves the south-west one, one that
// stacks first and leaves the north-east one; darts on all but the ranged, then on the tank and the ranged; the marches forward,
// back, left and right by seat; the missiles and the second chains on the tank and the melee; yellow forbidden and the arms
// clockwise from the north; the tank and the healer first at the last marches, forward, and the others back.
public class AaiStaticeScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AaiStaticeStateOverrides o)
    {
        (o.FirstGunFirst, o.FirstGunBlank) = (AaiTrap.Stack, AaiSlice.Three);
        (o.SecondGunFirst, o.SecondGunBlank) = (AaiTrap.Spread, AaiSlice.Five);
        (o.LastGunFirst, o.LastGunBlank) = (AaiTrap.Stack, AaiSlice.Two);
        (o.FirstLit, o.TurningLit, o.RingSteps, o.PresentsLit, o.LastLit) = ([0, 1, 3], [0, 2, 4], 3, [0, 1, 2], [1, 3, 4]);
        for (var seat = 0; seat < All.Length; seat++) (o.FirstDarts[All[seat]], o.FirstMarch[All[seat]]) = (seat < 3 ? AaiDart.Yes : AaiDart.No, (AaiMarch)seat);
        o.FirstPop = AaiPop.West;
        o.Presents = AaiPattern.Neighbours;
        foreach (var role in new[] { MainTank, MeleeDpsA }) (o.Chasers[role], o.LastFireworks[role]) = (AaiChaser.Missile, AaiFirework.Chain);
        (o.Forbidden, o.ArmsTurn, o.ArmsStartOn) = (AaiColour.Yellow, AaiTurn.Clockwise, 0);
        o.LastDarts[MainTank] = o.LastDarts[PhysRangedDps] = AaiDart.Yes;
        (o.ShortMarch, o.LongMarch) = (AaiMarch.Forward, AaiMarch.Back);
        o.LastTimers[MainTank] = o.LastTimers[RegenHealer] = AaiTimer.Short;
    }

    // ---- the timeline

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.AeroIV, true, [8.90f, 167.18f, 248.31f, 322.12f, 330.27f]),
        (ActionId.ToTheMiddle, false, [18.07f, 81.78f, 131.99f, 179.36f, 260.5f]),
        (ActionId.TrickReload, true, [19.50f, 83.39f, 269.2f]),
        (ActionId.Loaded, false, [.. Rounds(25.57f, 2, 3, 5, 6, 7, 8), .. Rounds(89.43f, 1, 2, 3, 4, 5, 7), .. Rounds(275.3f, 2, 4, 5, 6, 7, 8)]),
        (ActionId.Misloaded, false, [.. Rounds(25.57f, 1, 4), .. Rounds(89.43f, 6, 8), .. Rounds(275.3f, 1, 3)]),
        (ActionId.FirstTrapshooting, true, [34.19f, 283.9f]),
        (ActionId.SecondTrapshooting, true, [66.60f, 115.84f, 156.00f, 311.98f]),
        (ActionId.TrapStack, false, [42.27f, 164.09f, 292.0f]),
        (ActionId.TrapSpread, false, [.. Times(4, 74.67f), .. Times(4, 123.91f), .. Times(4, 320.07f)]),
        (ActionId.TriggerHappy, true, [44.31f, 147.83f, 304.84f]),
        (ActionId.LoadedSlice, true, [.. Times(5, 44.31f), .. Times(5, 147.83f), .. Times(5, 304.84f)]),
        (ActionId.BlankSlice, true, [44.31f, 147.83f, 304.84f]),
        (ActionId.RingARingOExplosions, true, [53.47f, 98.03f, 180.79f, 298.67f]),
        (ActionId.BombMovesOn, false, [.. Times(5, 107.17f), .. Times(5, 108.27f), .. Times(5, 109.39f)]),
        (ActionId.Burst, true, [.. Times(3, 73.13f), .. Times(3, 120.24f), .. Times(3, 202.48f), .. Times(3, 318.38f)]),
        (ActionId.DartboardOfDancingExplosives, true, [103.16f]),
        (ActionId.DartsLand, false, [124.96f, 241.30f]),
        (ActionId.DartsMissTheirMark, false, [124.96f, 241.30f]),
        (ActionId.SurpriseBalloon, true, [133.54f]),
        (ActionId.SurpriseNeedle, true, [148.18f, 149.75f, 151.35f, 152.96f]),
        (ActionId.Pop, true, [148.18f, 152.96f]),
        (ActionId.BeguilingGlitter, true, [140.68f, 262.1f]),
        (ActionId.PresentBox, true, [185.93f, 292.03f]),
        (ActionId.FaerieRing, true, [.. Times(4, 193.16f), .. Times(4, 298.73f)]),
        (ActionId.MissileTouches, false, []),
        (ActionId.ClawTouches, false, []),
        (ActionId.Fireworks, true, [191.07f, 228.13f]),
        (ActionId.FireworksPair, false, [203.73f, 240.80f]),
        (ActionId.FireworksSpread, false, [.. Times(2, 203.73f), .. Times(2, 240.80f)]),
        (ActionId.BurningChains, false, []),
        (ActionId.ShockingAbandon, true, [207.26f]),
        (ActionId.PinwheelingDartboard, true, [219.44f]),
        (ActionId.FireSpread, true, [224.97f]),
        (ActionId.FirstArm, true, Times(3, 224.97f)),
        (ActionId.NextArm, false, [.. ArmsMoveAt.SelectMany(at => Times(3, at))]),
    ];

    private static float[] ArmsMoveAt => [234.07f, 235.18f, 236.29f, 237.36f, 238.47f, 239.57f, 240.64f, 241.75f, 242.85f, 243.92f, 245.03f];

    private static float[] Times(int count, float at) => [.. Enumerable.Repeat(at, count)];

    private static IEnumerable<float> Rounds(float first, params int[] rounds) => rounds.Select(round => first + (round - 1) * 1.07f);

    [Test]
    public void EveryCastComesAtItsTime([Values(0, 1)] int strat)
    {
        var run = Play(null, Random.Shared.Next(), Rolled, strat: strat);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    // What a bar of its own releases comes when it is over.
    [Test]
    public void EveryHitWithABarOfItsOwnComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, at) in new (uint, float[])[]
                     {
                         (ActionId.AeroIV, [13.90f, 172.18f, 253.31f, 327.12f, 335.27f]), (ActionId.ShockingAbandon, [212.26f]),
                         (ActionId.LoadedSlice, [.. Times(5, 49.31f), .. Times(5, 152.81f), .. Times(5, 309.81f)]),
                         (ActionId.Burst, [.. Times(3, 74.6f), .. Times(3, 121.7f), .. Times(3, 203.96f), .. Times(3, 319.9f)]),
                         (ActionId.Pop, [150.48f, 155.26f]), (ActionId.FaerieRing, [.. Times(4, 204.14f), .. Times(4, 309.70f)]), (ActionId.FirstArm, Times(3, 232.96f)),
                     })
                Assert.That(Times(run, "ability", action), Is.EqualTo(at).Within(0.12f), $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.BullsEye, 106.72f, 18f, 3),
        (StatusId.ForwardMarch, 145.12f, 16.02f, 1),
        (StatusId.AboutFace, 145.12f, 16.02f, 1),
        (StatusId.LeftFace, 145.12f, 16.02f, 1),
        (StatusId.RightFace, 145.12f, 16.02f, 1),
        (StatusId.ForcedMarch, 161.14f, 2.03f, 4),
        (StatusId.BurningChains, 198.60f, 15f, 2),
        (StatusId.FireResistanceDown, 203.73f, 1.96f, 4),
        (StatusId.BullsEye, 223.01f, 18f, 2),
        (StatusId.BurningChains, 235.68f, 15f, 2),
        (StatusId.FireResistanceDown, 240.80f, 1.96f, 4),
        (StatusId.ForwardMarch, 266.5f, 40.03f, 2),
        (StatusId.AboutFace, 266.5f, 51.05f, 2),
        (StatusId.ForcedMarch, 306.53f, 2.03f, 2),
        (StatusId.ForcedMarch, 317.55f, 2.03f, 2),
    ];

    [Test]
    public void EveryStatusComesAtItsTimeForAsLong()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var gains = run.Rows.Where(r => r["kind"] == "status_gain" && run.Seats.ContainsKey(r["actor"])).ToList();

        Assert.Multiple(() =>
        {
            foreach (var (status, at, lasts, holders) in Statuses)
            {
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.08f && MathF.Abs(Lasts(r) - lasts) < 0.1f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at} for {lasts}: " + string.Join(", ", gains.Where(r => r["id"] == $"{status}").Select(r => $"{Time(r)} for {Lasts(r)}")));
            }
            Assert.That(gains.Where(r => Statuses.Any(one => r["id"] == $"{one.Status}")).ToList(), Has.Count.EqualTo(Statuses.Sum(one => one.Holders)));
        });
    }

    // Only while she is up and the tank is in her reach.
    [Test]
    public void SheSwingsOnHerBeat()
    {
        var swings = Times(Play(null, Random.Shared.Next(), Rolled), "ability", ActionId.Attack);

        Assert.That(swings, Is.EqualTo(new[]
        {
            3.8f, 6.8f, 14.85f, 17.9f, 51.4f, 57.4f, 60.5f, 63.5f, 66.5f, 73.6f, 76.7f, 79.7f, 109.2f, 112.2f, 115.2f, 122.3f, 125.3f, 128.4f, 131.4f, 175.2f, 178.25f,
            213.1f, 216.1f, 219.1f, 225.2f, 231.2f, 234.2f, 237.3f, 240.3f, 243.3f, 246.4f, 254.8f, 257.8f, 328.1f, 336.1f,
        }).Within(0.07f));
    }

    // She stands a moment before she sets off, runs rather than being put there, and turns north once the next bar is up.
    [Test]
    public void SheRunsToTheMiddleAndTurnsNorthForTheBarAfter()
    {
        float[] goes = [18.07f, 81.78f, 131.99f, 179.36f, 260.5f];
        Vector2 was = default;
        List<string> wrong = [];
        Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            var her = State(p).Statice!;
            var at = her.Position.Flat();
            if (p.Crossed(1.0f)) Holds(at == new Vector2(0f, -5f), $"{at} before she sets off at the pull");
            if (p.Crossed(3.5f)) Holds(at != new Vector2(0f, -5f), "still where she waited");
            foreach (var cast in goes)
            {
                if (p.Crossed(cast + 0.1f)) was = at;
                if (p.Crossed(cast + 0.7f)) Holds(at == was, $"moved from {was} to {at} by {cast + 0.7f}");
                if (p.Crossed(cast + 1.0f)) Holds(was.Length() < 1f || at.Length() > 0.05f && at.Length() < was.Length(), $"at {at} from {was} on her way at {cast + 1f}");
                if (p.Crossed(cast + 1.35f)) Holds(at.Length() < 0.05f, $"at {at} at {cast + 1.35f}");
                if (p.Crossed(cast + 1.85f)) Holds(FacesNorth(), $"faces {her.Rotation} at {cast + 1.85f}");
            }
            foreach (var still in new[] { 51.2f, 109.0f, 206.9f, 319.8f })
                if (p.Crossed(still)) Holds(at.Length() < 0.05f && FacesNorth(), $"at {at} facing {her.Rotation} at {still}");

            bool FacesNorth() => MathF.Cos(her.Rotation) < -0.999f;
        });
        Assert.That(wrong, Is.Empty);

        void Holds(bool isSo, string otherwise)
        {
            if (!isSo) wrong.Add(otherwise);
        }
    }

    private static readonly AaiStaticePart[] LaterParts = [.. AaiStaticeParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AaiStaticePart part)
    {
        var starts = AaiStaticeParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    $"{Natives.Data.ActionName(action)} {action}");
        });
    }

    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AaiStaticePart part)
    {
        var seed = Random.Shared.Next();
        var at = AaiStaticeParts.FightClock(part) + 6f;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: 6.1f, probe: p => { if (p.Crossed(6f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(later!.Statice, whole!.Statice), Is.LessThan(1.5f), $"her at {later.Statice} for {whole.Statice}");
            Assert.That(later.Target, Is.EqualTo(whole.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
        });
    }

    // The slices the balloons go with were read off a gun that is loaded before they come.
    [Test]
    public void AStartAtTheBalloonsSaysWhatTheGunDid()
    {
        IReadOnlyList<string> said = [];
        Play(AaiStaticePart.Balloons, Random.Shared.Next(), Rolled, stopAt: 2f, probe: p => said = [.. p.Chat]);
        Assert.That(said, Has.Some.Contains("misloaded rounds 6 and 8"));
    }

    private sealed record Stood(Vector2 Statice, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var her = State(p).Statice!;
        return new Stood(her.Position.Flat(), (her.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => At(p, role)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList());
    }

    internal static AaiStaticeState State(ScenarioProbe p) => ((AaiStaticeScenario)p.Game.ActiveScenario!).LastState!;

    internal static Vector2 At(ScenarioProbe p, PartyRole role) => p.Member(role)!.Position.Flat();

    // ---- what a player reads off the screen, whatever is rolled

    // The numbers run clockwise from the north, one over each slice.
    [Test]
    public void TheSlicesAreNumberedClockwiseFromTheNorth()
    {
        Dictionary<string, Vector2> stand = [];
        var run = Play(null, Random.Shared.Next(), stopAt: 45f, probe: p =>
        {
            foreach (var number in Enemies(p, BNpcBaseId.Number)) stand[Id(number)] = number.Position.Flat();
        });
        var numbers = Marks(run).Where(mark => mark.Icon >= LockonId.FirstNumber).ToList();

        Assert.That(numbers.Select(mark => mark.At), Has.All.EqualTo(44.22f).Within(0.07f));
        Assert.That(numbers.OrderBy(mark => mark.Icon).Select(mark => (mark.Icon - LockonId.FirstNumber, MathF.Round(Geometry.Bearing(stand[mark.Actor])))),
            Is.EqualTo(Enumerable.Range(0, 6).Select(slice => ((uint)slice, 60f * slice))));
    }

    // One bomb glows and the links, up since before, tell the two that go off with it. The three burst where the ring's turns have
    // taken them.
    [TestCase(58.5f, 74.7f)]
    [TestCase(105.5f, 121.8f)]
    [TestCase(187.5f, 204.0f)]
    [TestCase(304f, 319.9f)]
    public void TheBombThatGlowsAndTheTwoLinkedToItBurst(float seenAt, float burstAt)
    {
        List<SimEnemy> goOff = [];
        List<string> lit = [];
        var links = 0;
        List<Vector2> burst = [];
        AaiStaticeState? state = null;
        var part = AaiStaticeParts.All.Last(one => AaiStaticeParts.FightClock(one) < seenAt - 6f);
        var starts = AaiStaticeParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), stopAt: burstAt + 0.2f - starts, probe: p =>
        {
            state ??= State(p);
            if (p.Crossed(seenAt - starts))
            {
                var next = p.World.Children.OfType<SimTether>().Where(link => link.TetherId == TetherId.Bombs).ToDictionary(link => Id(link.A!), link => (SimEnemy)link.B!);
                links = next.Count;
                var glow = p.Fake.Timeline.Rows.Where(r => r["kind"] == "ac" && r["id"] == "0x3E" && r["p"] == "0x0,0x1").Select(r => r["actor"]).Where(next.ContainsKey).Distinct().Single();
                for (var bomb = next[glow]; !goOff.Contains(bomb); bomb = next[Id(bomb)]) goOff.Add(bomb);
                lit = goOff.Select(Id).ToList();
            }
            if (p.Crossed(burstAt - 0.3f - starts)) burst = goOff.Select(bomb => bomb.Position.Flat()).ToList();
        });
        var hits = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.Burst}").Select(r => r["actor"]).ToList();
        var (bombs, steps) = seenAt switch { < 60f => (state!.FirstBombs, 0), < 110f => (state!.TurningBombs, state.RingSteps), < 190f => (state!.PresentsBombs, 0), _ => (state!.LastBombs, 0) };

        Assert.Multiple(() =>
        {
            Assert.That((goOff.Count, links), Is.EqualTo((3, 6)));
            Assert.That(hits, Is.EquivalentTo(lit));
            foreach (var spot in bombs.LitSpots(steps)) Assert.That(burst.Min(bomb => Vector2.Distance(bomb, spot)), Is.LessThan(0.2f), $"{spot}");
        });
    }

    // As long before each set goes off, and no sooner after its bar when its ring turns first.
    [Test]
    public void OneBombASetGlowsAsLongBeforeTheyGoOff()
    {
        var run = Play(null, Random.Shared.Next());

        Assert.That(run.Rows.Where(r => r["kind"] == "ac" && r["id"] == "0x3E").Select(Time), Is.EqualTo(new[] { 57.23f, 104.34f, 186.58f, 302.48f }).Within(0.07f));
    }

    // A helper of its own on its next place draws each bomb of the ring there, which slides and never turns.
    [Test]
    public void EachBombIsDrawnToItsNextPlace([Values(3, 4)] int steps)
    {
        Dictionary<string, List<Vector2>> stood = [];
        var turned = 0;
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.FirstDartboard);
        var run = Play(AaiStaticePart.FirstDartboard, Random.Shared.Next(), o => o.RingSteps = steps, stopAt: 112f - starts, probe: p =>
        {
            turned += Enemies(p, BNpcBaseId.Bomb).Count(bomb => MathF.Cos(bomb.Rotation) < 0.999f);
            foreach (var at in new[] { 107.1f, 108.2f, 109.3f, 110.4f, 111.9f })
                if (p.Crossed(at - starts))
                    foreach (var bomb in Enemies(p, BNpcBaseId.Bomb))
                    {
                        if (!stood.TryGetValue(Id(bomb), out var spots)) stood[Id(bomb)] = spots = [];
                        spots.Add(bomb.Position.Flat());
                    }
        });
        var draws = run.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.BombMovesOn}").GroupBy(r => r["target"]).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(draws.Select(bomb => bomb.Count()), Is.EqualTo(Enumerable.Repeat(steps, 5)));
            Assert.That(draws.SelectMany(bomb => bomb).GroupBy(draw => MathF.Round(Time(draw), 1)).Select(step => step.Select(draw => draw["actor"]).Distinct().Count()),
                Is.EqualTo(Enumerable.Repeat(5, steps)), "helpers a step");
            Assert.That(turned, Is.Zero, "bombs facing anywhere but south");
            foreach (var bomb in draws)
                foreach (var (draw, step) in bomb.Select((draw, step) => (draw, step)))
                {
                    var from = new Vector2(float.Parse(draw["x"], CultureInfo.InvariantCulture), float.Parse(draw["z"], CultureInfo.InvariantCulture)) - AaiZone.StaticesRoom.Origin.Flat();
                    Assert.That(Vector2.Distance(from, stood[bomb.Key][step + 1]), Is.LessThan(0.1f), $"step {step + 1}");
                }
        });
    }

    // The staffs, missiles and claws come 0.9 s after the first box and the staffs a second after the last.
    [Test]
    public void ThePresentsComeAfterTheirBox()
    {
        var run = Play(null, Random.Shared.Next());
        List<float> Come(uint baseId) => Times(run, "spawn", baseId);

        Assert.Multiple(() =>
        {
            Assert.That(Come(BNpcBaseId.Staff), Is.EqualTo([.. Times(4, 189.83f), .. Times(4, 296.04f)]).Within(0.07f));
            Assert.That(Come(BNpcBaseId.Missile).Concat(Come(BNpcBaseId.Claw)), Is.EqualTo(Times(4, 189.83f)).Within(0.07f));
        });
    }

    // All four at one and the same player, and the ball of fire the way she does.
    [Test]
    public void TheStaffsAndTheBallTurnAsTheirBarsStart()
    {
        List<string> wrong = [];
        Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            foreach (var bar in new[] { 193.16f, 298.73f })
            {
                if (!p.Crossed(bar + 0.1f)) continue;
                var staffs = Enemies(p, BNpcBaseId.Staff).ToList();
                if (staffs.Count != 4 || !All.Any(role => staffs.All(staff => Faces(staff, At(p, role))))) wrong.Add($"the staffs at {bar}");
            }
            if (p.Crossed(225.1f) && Enemies(p, BNpcBaseId.BallOfFire).Any(ball => MathF.Abs(ball.Rotation - State(p).Statice!.Rotation) > 0.01f)) wrong.Add("the ball");
        });
        Assert.That(wrong, Is.Empty);

        static bool Faces(SimCharacter one, Vector2 at)
            => Vector2.Dot(Vector2.Normalize(at - one.Position.Flat()), new(MathF.Sin(one.Rotation), MathF.Cos(one.Rotation))) > 0.99f;
    }

    [Test]
    public void TheDartboardsComeAndGo()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        Assert.Multiple(() =>
        {
            foreach (var slot in MapEffect.Dartboard)
                Assert.That(MapEffects(run, slot), Is.EqualTo(new[]
                {
                    (106.14f, MapEffect.Appears), (127.96f, MapEffect.Goes), (222.42f, MapEffect.Appears), (246.53f, MapEffect.Goes),
                }).Using(SameBeat), $"{slot}");
            Assert.That(MapEffects(run, MapEffect.Edge), Is.EqualTo(new[] { (0f, MapEffect.Appears) }).Using(SameBeat));
        });
    }

    private static List<(float At, uint Flags)> MapEffects(Played run, int slot) => run.Rows.Where(r => r["kind"] == "map_effect" && r["id"] == $"{slot}")
        .Select(r => (Time(r), Convert.ToUInt32(r["detail"].Split("flags=0x")[1], 16))).ToList();

    private static readonly Comparison<(float At, uint Flags)> SameBeat = (one, other) => one.Flags == other.Flags && MathF.Abs(one.At - other.At) < 0.07f ? 0 : 1;

    [Test]
    public void TheHomingPatternLiesOnTheForbiddenColourAndTheBallShowsTheTurn([Values] AaiColour forbidden, [Values] AaiTurn turn)
    {
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.LastDartboard);
        List<Vector2> patterns = [];
        var run = Play(AaiStaticePart.LastDartboard, Random.Shared.Next(), o => (o.Forbidden, o.ArmsTurn) = (forbidden, turn), stopAt: 226f - starts,
            probe: p => patterns = Enemies(p, BNpcBaseId.HomingPattern).Select(pattern => pattern.Position.Flat()).ToList());

        Assert.That(patterns.Select(AaiDartboard.ColourAt), Is.EqualTo(new[] { forbidden }));
        Assert.That(Marks(run).Select(mark => mark.Icon).Intersect([LockonId.ArmsTurnClockwise, LockonId.ArmsTurnCounterclockwise]),
            Is.EqualTo(new[] { turn == AaiTurn.Clockwise ? LockonId.ArmsTurnClockwise : LockonId.ArmsTurnCounterclockwise }));
    }

    // Each marker comes over whom it is for.
    [Test]
    public void EveryMarkerComesOverWhomItIsFor()
    {
        AaiStaticeState? state = null;
        var run = Play(null, Random.Shared.Next(), probe: p => state ??= State(p));
        var marks = Marks(run).Where(mark => run.Seats.ContainsKey(mark.Actor)).ToList();

        Assert.Multiple(() =>
        {
            Over(LockonId.ChainsToCome, 194.63f, state!.FirstChained);
            Over(LockonId.Pair, 195.62f, [state.FirstPairOn]);
            Over(LockonId.Chained, 198.60f, state.FirstChained);
            Over(LockonId.TankBuster, 207.26f, [MainTank]);
            Over(LockonId.ChainsToCome, 231.60f, state.LastChained);
            Over(LockonId.Pair, 232.65f, [state.LastPairOn]);
            Over(LockonId.Chained, 235.68f, state.LastChained);
        });

        void Over(uint icon, float at, IReadOnlyList<PartyRole> whom)
            => Assert.That(marks.Where(mark => mark.Icon == icon && MathF.Abs(mark.At - at) < 0.07f).Select(mark => run.Seats[mark.Actor]), Is.EquivalentTo(whom), $"{icon} at {at}");
    }

    // A missile or a claw is linked to the player it goes after, and gets nearer it.
    [Test]
    public void EachChaserGoesAfterThePlayerItIsLinkedTo()
    {
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.FirstPresents);
        List<(uint Chaser, PartyRole Player)> linked = [];
        List<AaiChase> chases = [];
        Dictionary<PartyRole, float> aim = [];
        Play(AaiStaticePart.FirstPresents, Random.Shared.Next(), stopAt: 197.6f - starts, probe: p =>
        {
            chases = [.. State(p).Chases];
            if (p.Crossed(191f - starts))
                linked = p.World.Children.OfType<SimTether>().Where(link => link.TetherId == TetherId.Chaser)
                    .Select(link => (((SimEnemy)link.A!).BNpcBaseId, ((ISimPartyMember)link.B!).Role)).ToList();
            if (!p.Crossed(197.5f - starts)) return;
            foreach (var link in p.World.Children.OfType<SimTether>().Where(link => link.TetherId == TetherId.Chaser))
            {
                var role = ((ISimPartyMember)link.B!).Role;
                var chaser = link.A!.Position.Flat();
                var set = AaiStaticeState.Unwrapped(chases.Single(chase => chase.Player == role));
                aim[role] = Vector2.Distance(set, chaser);
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(linked, Is.EquivalentTo(chases.Select(chase => (chase.With == AaiChaser.Missile ? BNpcBaseId.Missile : BNpcBaseId.Claw, chase.Player))));
            Assert.That(aim.Values, Has.Count.EqualTo(4).And.All.InRange(3f, 6.5f), "how far each has come by then");
        });
    }

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AaiStaticeScenario> Fight(PartyRole player, AaiStaticePart part, Action<AaiStaticeStateOverrides>? tweak = null)
        => Negative<AaiStaticeScenario>(player).Overrides<AaiStaticeStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AaiStaticeScenario> InsideThePart(PartyRole player, AaiStaticePart part, float at, Vector2 to, Action<AaiStaticeStateOverrides>? tweak = null)
        => Fight(player, part, tweak).TeleportAt(at - AaiStaticeParts.FightClock(part), to);

    // Beside whoever it is, from `at` on.
    private static NegativeRun<AaiStaticeScenario> Beside(PartyRole other, PartyRole player, AaiStaticePart part, float at, Vector2 by = default)
    {
        var starts = AaiStaticeParts.FightClock(part);
        return Fight(player, part).FreezeAt(at - 0.1f - starts).At(at - starts, p => Stand(p, player, At(p, other) + by));
    }

    private static void Stand(ScenarioProbe p, PartyRole role, Vector2 at, float facing = 0f) => p.Member(role)!.SetPosition(new Placement(at.OnTheFloor(), facing));

    // With God mode on a player stays up through every mistake: nothing may be left that holds it or never ends.
    [Test]
    public void NothingHoldsAPlayerGodModeKeepsUp([ValueSource(nameof(All))] PartyRole player)
    {
        List<string> held = [];
        Play(null, Random.Shared.Next(), player: player, stopAt: 336f, passes: false, probe: p =>
        {
            foreach (var march in new[] { 161.14f, 306.53f, 317.55f })
                if (p.Crossed(march - 0.1f)) Stand(p, player, new(0f, -15f), Geometry.North);
            for (var at = 4f; at < 334f; at += 6f)
                if (p.Crossed(at) && !Marching(at)) Stand(p, player, new(1f, 0f));
            foreach (var after in new[] { 80.5f, 130.5f, 172f, 212f, 256f, 325f, 335.5f })
                if (p.Crossed(after)) Look(p.Member(player)!, after);
        });
        Assert.That(held, Is.Empty);

        bool Marching(float at) => at is > 160f and < 163.5f or > 306f and < 309f or > 317f and < 320f;

        void Look(SimCharacter member, float at)
        {
            if (member.MovementLocked) held.Add($"held at {at}");
            held.AddRange(member.ActiveStatusSnapshot.Where(status => status.StatusId is not (StatusId.DamageDown or StatusId.BullsEye)).Select(status => $"{status.StatusId} at {at}"));
        }
    }

    // Three together are too few, or whoever it went at is alone.
    [Test]
    public void AStackTakenByFewerThanFourKills()
        => InsideThePart(PhysRangedDps, AaiStaticePart.Pull, 42.0f, new(0f, -14f)).ShouldKillSomeone(ActionId.TrapStack);

    // The two are hit twice each, which a tank lives through.
    [Test]
    public void TwoSpreadsOnOnePlayerKillAllButATank([Values(MainTank, RegenHealer)] PartyRole beside)
    {
        PartyRole[] die = beside == MainTank ? [PhysRangedDps] : [beside, PhysRangedDps];
        Beside(beside, PhysRangedDps, AaiStaticePart.Pull, 74.5f).ShouldKill(ActionId.TrapSpread, die).ShouldKillNoOneElse();
    }

    [Test]
    public void ALitBombKills()
        => InsideThePart(PhysRangedDps, AaiStaticePart.Pull, 74.0f, Vector2.Zero).ShouldKill(ActionId.Burst, PhysRangedDps);

    [Test]
    public void AnUnlitBombDoesNothing()
        => Play(AaiStaticePart.Pull, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(74.0f, AaiBombs.Spot(5)), new Takeover(74.5f, new Vector2(-17f, 0f))], 75f);

    // In the middle every slice but the blank one is on you.
    [Test]
    public void TwoSlicesAtOnceKill()
        => InsideThePart(PhysRangedDps, AaiStaticePart.Pull, 48.5f, Vector2.Zero).ShouldKill(ActionId.LoadedSlice, PhysRangedDps);

    [Test]
    public void TwoDartsOnOneColourKill()
        => Beside(MainTank, RegenHealer, AaiStaticePart.FirstDartboard, 124.8f).ShouldKillSomeone(ActionId.DartsMissTheirMark);

    [Test]
    public void ADartOnTheForbiddenColourKills()
        => InsideThePart(PhysRangedDps, AaiStaticePart.LastDartboard, 241.2f, On(AaiColour.Yellow, 14f, from: 180f)).ShouldKillSomeone(ActionId.DartsMissTheirMark);

    private static Vector2 On(AaiColour colour, float reach, float from) =>
        Enumerable.Range(0, 12).Select(slice => Geometry.At(from + 30f * slice + 15f, reach)).First(spot => AaiDartboard.ColourAt(spot) == colour);

    // One that went down with its dart has it land where it lies.
    [Test]
    public void ADartOnADeadPlayerStillLands()
    {
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.FirstDartboard);
        Fight(MeleeDpsA, AaiStaticePart.FirstDartboard).FreezeAt(124.6f - starts).At(124.7f - starts, p =>
        {
            Stand(p, MeleeDpsA, At(p, MainTank));
            p.Member(MeleeDpsA)!.Die(TheEnvironment, "the test took it down");
        }).ShouldKill(TheEnvironment, MeleeDpsA).ShouldKillSomeone(ActionId.DartsMissTheirMark);
    }

    [Test]
    public void AStaffsRingKills()
        => InsideThePart(PhysRangedDps, AaiStaticePart.FirstPresents, 203.8f, new(0f, 16.5f)).ShouldKill(ActionId.FaerieRing, PhysRangedDps);

    [Test]
    public void AMissileKillsThePlayerItIsLinkedTo()
        => InTheWayOf(MainTank, player: MainTank, 195.3f).ShouldKill(ActionId.MissileTouches, MainTank);

    [Test]
    public void AClawKillsThePlayerItIsLinkedTo([Values(194.8f, 204.6f)] float at)
        => InTheWayOf(RegenHealer, player: RegenHealer, at).ShouldKill(ActionId.ClawTouches, RegenHealer);

    [Test]
    public void AChaserPassesWhomItIsNotLinkedTo([Values(MainTank, RegenHealer)] PartyRole chased)
    {
        var player = chased == MainTank ? RegenHealer : MainTank;
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.FirstPresents);
        Play(AaiStaticePart.FirstPresents, Random.Shared.Next(), Rolled, player, [new Takeover(194.7f - starts, null)], 197f - starts, p =>
        {
            for (var at = 194.8f; at < 196.3f; at += 0.1f)
                if (p.Crossed(at - starts)) Stand(p, player, ChaserOf(p, chased));
        });
    }

    // Where the missile or the claw after `chased` is, from `at` on.
    private static NegativeRun<AaiStaticeScenario> InTheWayOf(PartyRole chased, PartyRole player, float at)
    {
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.FirstPresents);
        return Fight(player, AaiStaticePart.FirstPresents).FreezeAt(at - 0.1f - starts).At(at - starts, p => Stand(p, player, ChaserOf(p, chased)));
    }

    private static Vector2 ChaserOf(ScenarioProbe p, PartyRole chased) => p.World.Children.OfType<SimTether>()
        .Single(link => link.TetherId == TetherId.Chaser && link.B is ISimPartyMember player && player.Role == chased).A!.Position.Flat();

    // The tank stops well short of the far end, away from everybody else, and runs the rest of the way at `snaps`.
    [Test]
    public void AChainIsJudgedAsTheFireworksGoOff([Values(203.63f, 203.85f)] float snaps)
    {
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.FirstPresents);
        List<PartyRole> stand = [];
        Play(AaiStaticePart.FirstPresents, Random.Shared.Next(), Rolled, MainTank, [new Takeover(200.4f - starts, null)], 206f - starts, p =>
        {
            if (p.Crossed(200.5f - starts))
                Stand(p, MainTank, new[] { -125f, 125f }.Select(aside => Geometry.At(Geometry.Bearing(At(p, MeleeDpsA)) + aside, 19f)).MaxBy(spot => Vector2.Distance(spot, Geometry.At(225f, 18f))));
            if (p.Crossed(snaps - starts)) Stand(p, MainTank, Geometry.At(Geometry.Bearing(At(p, MeleeDpsA)) + 178f, 18.3f));
            stand = [.. All.Where(role => p.Member(role).IsAlive())];
        }, passes: false, godMode: false);
        Assert.That(stand, Is.EquivalentTo(snaps < 203.73f ? All : [RegenHealer, PhysRangedDps]));
    }

    // Too near the other end for the chain to break, and beside the pair, whom its fireworks reach there.
    [Test]
    public void AChainLeftWholeKillsBothItBinds()
    {
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.FirstPresents);
        Fight(MainTank, AaiStaticePart.FirstPresents).FreezeAt(200.4f - starts)
            .At(200.5f - starts, p => Stand(p, MainTank, Geometry.At(At(p, MainTank).X > 0f ? 210f : 240f, 19f)))
            .ShouldKill(ActionId.FireworksSpread, RegenHealer, PhysRangedDps).ShouldKill(ActionId.BurningChains, MainTank, MeleeDpsA);
    }

    // Where the rings are to go off, so that the other one doesn't come.
    [Test]
    public void AFireworksStackTakenAloneKills()
        => InsideThePart(PhysRangedDps, AaiStaticePart.FirstPresents, 202.5f, Geometry.At(225f, 14f)).ShouldKillSomeone(ActionId.FireworksPair);

    [Test]
    public void AnUncoveredShockingAbandonKillsTheTank()
        => Fight(MainTank, AaiStaticePart.FirstPresents).FreezeAt(206.5f - AaiStaticeParts.FightClock(AaiStaticePart.FirstPresents)).WithMitigationChecks()
            .ShouldKill(ActionId.ShockingAbandon, MainTank);

    [Test]
    public void AMarchOverTheEdgeKills()
        => Fight(PhysRangedDps, AaiStaticePart.Balloons).TeleportAt(160.5f - AaiStaticeParts.FightClock(AaiStaticePart.Balloons), new(12f, 0f), facing: MathF.PI)
            .ShouldKill(TheEnvironment, PhysRangedDps);

    // Who stands where the hit comes takes a Damage Down and nobody else does.
    private static readonly TestCaseData[] LivedThrough =
    [
        Lived("a loaded slice", PhysRangedDps, AaiStaticePart.Pull, 48.5f, new(0f, -7f), 49.9f, AaiStaticeActions.LoadedSlice),
        Lived("the arms as they light", PhysRangedDps, AaiStaticePart.LastDartboard, 232.3f, new(0f, -14f), 233.9f, AaiStaticeActions.FirstArm),
        Lived("the arms further on", PhysRangedDps, AaiStaticePart.LastDartboard, 233.6f, Geometry.At(12.5f, 15f), 234.9f, AaiStaticeActions.NextArm),
        Lived("the arms once the fireworks' burn is over", RegenHealer, AaiStaticePart.LastDartboard, 242.0f, Geometry.At(90f, 15f), 243.7f, AaiStaticeActions.NextArm),
    ];

    // It is fire, and the fireworks have just left everybody open to that.
    [Test]
    public void AnArmRightAfterTheFireworksKills()
        => InsideThePart(RegenHealer, AaiStaticePart.LastDartboard, 241.6f, Geometry.At(80f, 15f)).ShouldKill(ActionId.NextArm, RegenHealer);

    // Between where an arm stands at one step and at the next.
    [Test]
    public void TwoStepsOfAnArmInARowKillAllButATank([Values(MainTank, PhysRangedDps)] PartyRole player)
    {
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.LastDartboard);
        List<PartyRole> stand = [];
        Play(AaiStaticePart.LastDartboard, Random.Shared.Next(), Rolled, player, [new Takeover(233.6f - starts, Geometry.At(15f, 12f))], 236.2f - starts,
            p => stand = [.. All.Where(role => p.Member(role).IsAlive())], passes: false, godMode: false);
        Assert.That(stand, Is.EquivalentTo(player == MainTank ? All : All.Except([player])));
    }

    private static TestCaseData Lived(string name, PartyRole player, AaiStaticePart part, float at, Vector2 to, float until, EnemyAction action)
        => new TestCaseData(player, part, at, to, until, action).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(PartyRole player, AaiStaticePart part, float at, Vector2 to, float until, EnemyAction action)
    {
        var starts = AaiStaticeParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled, player, [new Takeover(at - starts, to)], until - starts, passes: false);
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AaiStaticeActions.DamageDownLasts).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"{SettingsGrid.RoleLabel(player, PartySeats.Light)}: {action.DeathExplanation}" }));
    }

    private const ushort ArmsLength = 1209;

    // The west balloon first, off which it throws straight, unless a knockback immunity holds.
    [Test]
    public void ABalloonThrowsThirteenYalms([Values] bool holdsItsGround)
    {
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.Balloons);
        var landed = Vector2.Zero;
        Play(AaiStaticePart.Balloons, Random.Shared.Next(), Rolled, PhysRangedDps, [new Takeover(148.6f - starts, new(-4f, 0f))], 151.6f - starts, p =>
        {
            if (holdsItsGround && p.Crossed(149.9f - starts)) p.Member(PhysRangedDps)!.AddStatus(ArmsLength, 6f);
            if (p.Crossed(151.5f - starts)) landed = At(p, PhysRangedDps);
        });
        Assert.That(Vector2.Distance(landed, new(holdsItsGround ? -4f : 9f, 0f)), Is.LessThan(0.2f), $"{landed}");
    }

    // Twelve yalms the way its holder faces, turned by what the march says.
    [TestCase(AaiMarch.Forward, 0f, 12f)]
    [TestCase(AaiMarch.Back, 0f, -12f)]
    [TestCase(AaiMarch.Left, 12f, 0f)]
    [TestCase(AaiMarch.Right, -12f, 0f)]
    public void AMarchGoesTheWayItSays(AaiMarch march, float x, float z)
    {
        var starts = AaiStaticeParts.FightClock(AaiStaticePart.Balloons);
        var landed = Vector2.Zero;
        Play(AaiStaticePart.Balloons, Random.Shared.Next(), o =>
        {
            Rolled(o);
            o.FirstMarch[PhysRangedDps] = march;
        }, PhysRangedDps, [new Takeover(160.5f - starts, Vector2.Zero, Geometry.South)], 163.5f - starts, p => { if (p.Crossed(163.4f - starts)) landed = At(p, PhysRangedDps); });
        Assert.That(Vector2.Distance(landed, new(x, z)), Is.LessThan(0.4f), $"{landed}");
    }

    // With the tank down she goes on to the melee.
    [Test]
    public void SheGoesOnToTheNextWithTheTankDown()
    {
        PartyRole? target = null;
        Play(AaiStaticePart.Pull, Random.Shared.Next(), Rolled, stopAt: 6f, passes: false, godMode: false, probe: p =>
        {
            if (p.Crossed(5f)) p.Member(MainTank)!.Die("the test took it down");
            if (p.Crossed(5.5f)) target = (State(p).Statice!.Target as ISimPartyMember)?.Role;
        });
        Assert.That(target, Is.EqualTo(MeleeDpsA));
    }

    // ---- helpers

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures);

    internal static Played Play(AaiStaticePart? part, int seed, Action<AaiStaticeStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true, bool? godMode = null, int strat = 0)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AaiStaticeScenario), strat, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = godMode ?? !passes,
            Overrides = overrides =>
            {
                var o = (AaiStaticeStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in All)
                    if (p.Member(role) is { } member) seats.TryAdd(Id(member), role);
                probe?.Invoke(p);
            },
        });
        if (passes) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, [.. run.MechanicFailures.Select(failure => failure.Reason)]);
    }

    private static string Id(SimCharacter of) => $"{(ulong)of.GameObjectId:X8}";

    private static IEnumerable<SimEnemy> Enemies(ScenarioProbe p, uint baseId) => p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == baseId);

    // Each marker 0x22 puts up.
    private static List<(float At, uint Icon, string Actor)> Marks(Played run) => run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == "0x22")
        .Select(r => (Time(r), Convert.ToUInt32(r["p"].Split(',')[0], 16), r["actor"])).ToList();

    internal static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    internal static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
