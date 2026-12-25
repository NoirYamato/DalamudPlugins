using System.Numerics;
using System.Text.Json;
using AnoMech.Scenarios;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tfv;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Tests;

public class TfvStateTests
{
    private static List<TfvState> Roll(int count, TfvStateOverrides? overrides = null)
    {
        List<TfvState> rolled = [];
        var run = ScenarioRun.Execute(typeof(TfvScenario), 0, 1, new ScenarioRunOptions
        {
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (rolled.Count == 0) rolled = [.. Enumerable.Range(0, count).Select(seed => new TfvState(new Rng(seed), p.World.Party, overrides ?? new TfvStateOverrides()))];
            },
        });
        Assert.That(run.Passed, run.ToString);
        return rolled;
    }

    private static readonly bool[] Either = [true, false];

    private static IEnumerable<Vector2> TheRoom()
    {
        for (var x = -19.5f; x <= 19.5f; x += 0.25f)
        for (var z = -14.75f; z <= 14.75f; z += 0.25f) yield return new(x, z);
    }

    // Twelve crystals and the blasts that run out from them leave one spot by a wall, and nothing else in the room.
    [Test]
    public void ABlazeLeavesOneSpotByTheWall([ValueSource(nameof(Either))] bool along, [ValueSource(nameof(Either))] bool mirrored)
    {
        var roll = new TfvBlazeRoll(along, mirrored);
        var blasts = roll.Crystals(first: true).Concat(roll.Crystals(first: false)).Concat(roll.Blasts().Select(blast => blast.Spot)).ToList();
        var safe = TheRoom().Where(spot => blasts.All(blast => Vector2.Distance(blast, spot) > TfvBlazeRoll.BlastRadius)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(roll.Crystals(first: true).Concat(roll.Crystals(first: false)).Distinct().Count(), Is.EqualTo(12));
            Assert.That(safe, Is.Not.Empty);
            Assert.That(safe.Select(spot => Vector2.Distance(spot, roll.Safe)), Has.All.LessThan(3.5f), "nowhere else");
            Assert.That(blasts.Min(blast => Vector2.Distance(blast, roll.Safe)), Is.GreaterThan(TfvBlazeRoll.BlastRadius + 0.5f), "room to stand");
            Assert.That(roll.Safe.Y * (roll.SafeWall == TfvWall.North ? -1f : 1f), Is.GreaterThan(11f), "by the wall it names");
        });
    }

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(400);
        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.Blazes[0].SafeWall, Is.Not.EqualTo(state.Blazes[1].SafeWall), "the second Blaze leaves the other wall");
                Assert.That(state.Blazes[2].SafeWall, Is.Not.EqualTo(state.Blazes[3].SafeWall), "the fourth too");
                Assert.That(state.Combos[0].Adds, Is.Not.EqualTo(state.Combos[1].Adds));
                Assert.That(state.Combos[2].Adds, Is.Not.EqualTo(state.Combos[3].Adds));
                Assert.That(state.Combos[2].Blade, Is.EqualTo(TfvBlade.MiddleSecond).Or.EqualTo(TfvBlade.SidesSecond), "the third Blade is always the longer");
                Assert.That(state.ChainedToTheTank, Has.All.EqualTo(MeleeDpsA).Or.EqualTo(PhysRangedDps));
                Assert.That(state.Bounds.Select(bounds => bounds.ByTwos), Is.EqualTo(new[] { true, false, true, false, false }));
                Assert.That(state.Bounds[2].GetOut, "nobody can stay in the middle under chains");
                foreach (var bounds in state.Bounds)
                {
                    Assert.That(bounds.Landings.SelectMany(walls => walls), Is.EquivalentTo(Enumerable.Range(0, TfvBoundsRoll.Walls)), "every wall once");
                    Assert.That(bounds.LastGaps, Has.Count.EqualTo(bounds.ByTwos ? 2 : 1));
                    Assert.That(bounds.LastGaps.Select(gap => MathF.Min(MathF.Abs(gap.X), MathF.Abs(gap.Y))), Has.All.LessThan(0.01f), "the last by a cardinal");
                    Assert.That(bounds.Landings.Where(walls => walls.Count == 2).Select(walls => Math.Abs(walls[0] - walls[1])), Has.All.EqualTo(TfvBoundsRoll.Walls / 2), "across from each other");
                    var order = bounds.Landings.Select(walls => walls[0]).ToList();
                    Assert.That(order.Zip(order.Skip(1), (one, next) => (next - one + TfvBoundsRoll.Walls) % TfvBoundsRoll.Walls).Distinct().ToList(),
                        Has.Count.EqualTo(1).And.All.EqualTo(bounds.Clockwise ? 1 : TfvBoundsRoll.Walls - 1), "one after the other round the ring");
                }
            }
        });
    }

    [Test]
    public void EveryRollIsAsLikelyAsItsOthers()
    {
        var rolled = Roll(4000);
        for (var time = 0; time < 4; time++)
        {
            var which = time;
            Even(rolled.Select(s => $"{s.Blazes[which]}"), 4);
            Even(rolled.Select(s => $"{s.Combos[which]}"), which == 2 ? 4 : 8);
            Even(rolled.Select(s => $"{s.SupportRings[which]}"), 2);
        }
        foreach (var time in (int[])[0, 1, 3, 4]) Even(rolled.Select(s => $"{s.Bounds[time]}"), 16);
        Even(rolled.Select(s => $"{s.Bounds[2]}"), 8);
        for (var time = 0; time < 3; time++)
        {
            var which = time;
            Even(rolled.Select(s => $"{s.ChainedToTheTank[which]}"), 2);
            Even(rolled.Select(s => $"{s.SpinelashOn[which]}"), 4);
            Even(rolled.Select(s => $"{s.Tails[which]}"), 2);
        }
        Even(rolled.Select(s => $"{s.FirstSinBearer}"), 4);
        Even(rolled.Select(s => $"{s.GriefDrainsFirst[0]} {s.GriefDrainsFirst[1]}"), 4);

        void Even(IEnumerable<string> rolls, int ways)
        {
            var counted = rolls.CountBy(roll => roll).ToList();
            Assert.That(counted, Has.Count.EqualTo(ways));
            Assert.That(counted.Select(roll => roll.Value), Has.All.EqualTo(rolled.Count / ways).Within(30).Percent);
        }
    }

    private static readonly TfvStateOverrides Picked = new()
    {
        FlamePlan = TfvFlamePlan.TripleMerge, ChainSpots = TfvChainSpots.Safety,
        FirstSafeWall = TfvWall.South, ThirdSafeWall = TfvWall.North,
        FirstBounds = TfvWallArrows.Outward, SecondBounds = TfvWallArrows.Inward, FourthBounds = TfvWallArrows.Outward, FifthBounds = TfvWallArrows.Inward,
        FirstBlade = TfvBlade.MiddleFirst, SecondBlade = TfvBlade.SidesFirst, ThirdBlade = TfvBlade.MiddleSecond, FourthBlade = TfvBlade.SidesSecond,
        FirstAdds = TfvGriefsPart.Chains, ThirdAdds = TfvGriefsPart.Fire,
        FirstRings = TfvRing.Light, SecondRings = TfvRing.Dark, ThirdRings = TfvRing.Dark, FourthRings = TfvRing.Light,
        FirstChains = PhysRangedDps, SecondChains = MeleeDpsA, ThirdChains = PhysRangedDps,
        FirstSpinelash = MainTank, SecondSpinelash = RegenHealer, ThirdSpinelash = MeleeDpsA,
        FirstTail = TfvSide.West, SecondTail = TfvSide.East, ThirdTail = TfvSide.West,
        FirstSinBearer = PhysRangedDps, FirstDrain = TfvBoss.DevouredEater, SecondDrain = TfvBoss.EminentGrief,
    };

    // Every pick is what is played, and leaves every other roll of the seed as it was.
    [Test]
    public void APickIsPlayedAndMovesNoOtherRoll()
    {
        foreach (var (free, picked) in Roll(80).Zip(Roll(80, Picked)))
        {
            Assert.That((picked.FlamePlan, picked.ChainSpots), Is.EqualTo((TfvFlamePlan.TripleMerge, TfvChainSpots.Safety)));
            Assert.That(picked.Blazes.Select(blaze => blaze.SafeWall), Is.EqualTo(new[] { TfvWall.South, TfvWall.North, TfvWall.North, TfvWall.South }));
            Assert.That(picked.Blazes.Select(blaze => blaze.Mirrored), Is.EqualTo(free.Blazes.Select(blaze => blaze.Mirrored)));
            Assert.That(picked.Bounds.Select(bounds => bounds.GetOut), Is.EqualTo(new[] { false, true, true, false, true }));
            Assert.That(picked.Bounds.Select(bounds => (bounds.LastWall, bounds.Clockwise)), Is.EqualTo(free.Bounds.Select(bounds => (bounds.LastWall, bounds.Clockwise))));
            Assert.That(picked.Combos, Is.EqualTo(new TfvComboRoll[]
            {
                new(TfvBlade.MiddleFirst, TfvGriefsPart.Chains), new(TfvBlade.SidesFirst, TfvGriefsPart.Fire),
                new(TfvBlade.MiddleSecond, TfvGriefsPart.Fire), new(TfvBlade.SidesSecond, TfvGriefsPart.Chains),
            }));
            Assert.That(picked.SupportRings, Is.EqualTo(new[] { TfvColour.Light, TfvColour.Dark, TfvColour.Dark, TfvColour.Light }));
            Assert.That(picked.ChainedToTheTank, Is.EqualTo(new[] { PhysRangedDps, MeleeDpsA, PhysRangedDps }));
            Assert.That(picked.SpinelashOn, Is.EqualTo(new[] { MainTank, RegenHealer, MeleeDpsA }));
            Assert.That(picked.Tails, Is.EqualTo(new[] { TfvSide.West, TfvSide.East, TfvSide.West }));
            Assert.That((picked.FirstSinBearer, picked.GriefDrainsFirst[0], picked.GriefDrainsFirst[1]), Is.EqualTo((PhysRangedDps, false, true)));
            Assert.That(picked.FirstFlameKeeps, Is.EqualTo(free.FirstFlameKeeps));
            Assert.That(picked.FlamesLeftAloneGoTo, Is.EqualTo(free.FlamesLeftAloneGoTo));
        }
        foreach (var (free, picked) in Roll(80).Zip(Roll(80, new TfvStateOverrides { FirstBlade = TfvBlade.MiddleFirst, SecondSpinelash = MainTank })))
        {
            Assert.That(picked.Combos.Skip(1), Is.EqualTo(free.Combos.Skip(1)));
            Assert.That(picked.Blazes, Is.EqualTo(free.Blazes));
            Assert.That(picked.Bounds, Is.EqualTo(free.Bounds));
            Assert.That(picked.SupportRings, Is.EqualTo(free.SupportRings));
            Assert.That((picked.SpinelashOn[0], picked.SpinelashOn[2]), Is.EqualTo((free.SpinelashOn[0], free.SpinelashOn[2])));
            Assert.That(picked.Tails, Is.EqualTo(free.Tails));
            Assert.That(picked.FirstSinBearer, Is.EqualTo(free.FirstSinBearer));
        }
    }

    [Test]
    public void NothingPickedPlaysTheUsualPlans()
        => Assert.That(Roll(1).Select(s => (s.FlamePlan, s.ChainSpots, s.StartsAt)).Single(), Is.EqualTo((TfvFlamePlan.OneMerge, TfvChainSpots.Uptime, 0f)));

    // Eight stacks of each: what another plugin reads the fight's strength from.
    [Test]
    public void TheBossesCarryFortyOfferings()
    {
        List<(uint Boss, ushort Status, ushort Stacks)> carried = [];
        var run = ScenarioRun.Execute(typeof(TfvScenario), 0, 1, new ScenarioRunOptions
        {
            StopAt = 20f,
            Overrides = overrides => ((TfvStateOverrides)overrides).Parts = TfvPart.HellishEarth,
            Probe = p =>
            {
                if (!p.Crossed(19.5f)) return;
                carried.AddRange(p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == BNpcBaseId.ArcaneFont)
                    .SelectMany(font => font.ActiveStatusSnapshot.Select(status => (font.BNpcBaseId, status.StatusId, status.Stacks))));
                var fight = ((TfvScenario)p.Game.ActiveScenario!).LastState!.Fight;
                foreach (var (boss, id) in new[] { (fight.Grief!, BNpcBaseId.EminentGrief), (fight.Eater!, BNpcBaseId.DevouredEater) })
                    carried.AddRange(boss.ActiveStatusSnapshot.Select(status => (id, status.StatusId, status.Stacks)));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(carried, Is.EquivalentTo(new (uint, ushort, ushort)[]
        {
            (BNpcBaseId.EminentGrief, 4571, 8), (BNpcBaseId.EminentGrief, 1018, 8), (BNpcBaseId.EminentGrief, 4570, 8), (BNpcBaseId.EminentGrief, 586, 8), (BNpcBaseId.EminentGrief, StatusId.Nameless, 1),
            (BNpcBaseId.DevouredEater, 4572, 8), (BNpcBaseId.DevouredEater, 586, 8), (BNpcBaseId.DevouredEater, StatusId.Nameless, 1),
        }.Concat(Enumerable.Repeat((BNpcBaseId.ArcaneFont, (ushort)586, (ushort)8), 5))));
    }

    // The client gives a part its place, its raised name and its ring from its boss's row; an enemy of its own has neither. It
    // names its boss by the entity id, which Grief has only once the client has made him, some frames after his spawn.
    [Test]
    public void TheEaterIsSpawnedAsAPartOfGrief([Values] TfvPart part, [Values(0, 1, 6)] int frames)
    {
        List<Dictionary<string, string>> spawns = [];
        var run = ScenarioRun.Execute(typeof(TfvScenario), 0, 1, new ScenarioRunOptions
        {
            StopAt = 2f,
            SpawnFrames = (frames, frames),
            Overrides = overrides => ((TfvStateOverrides)overrides).Parts = part,
            Probe = p => spawns = [.. p.Fake.Timeline.Rows.Where(row => row["kind"] == "spawn")],
        });
        Assert.That(run.Passed, run.ToString);
        var grief = spawns.Single(row => row["id"] == $"{BNpcBaseId.EminentGrief}");
        var eater = spawns.Single(row => row["id"] == $"{BNpcBaseId.DevouredEater}");
        Assert.Multiple(() =>
        {
            Assert.That(eater["target"], Is.EqualTo(grief["actor"]));
            Assert.That(eater["detail"].Split(' '), Does.Contain("part_slot=0"));
            Assert.That(spawns.IndexOf(grief), Is.LessThan(spawns.IndexOf(eater)));
        });
    }

    [Test]
    public void NoTwoPicksContradictEachOther() => Assert.That(Picked.Validate().Problems, Is.Empty);

    [Test]
    public void TheSettingsSurviveJson()
    {
        var json = JsonSerializer.Serialize(Picked);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<TfvStateOverrides>(json)!), Is.EqualTo(json));
        Assert.That(json, Does.Contain("Drain").And.Contain("Spinelash"));
    }
}
