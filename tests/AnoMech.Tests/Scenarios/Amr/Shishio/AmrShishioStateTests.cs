using System.Numerics;
using System.Text.Json;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Amr.Shishio;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AmrShishioStateTests
{
    private static readonly PartyRole[] Seats = [.. PartySeats.Light.Roles];

    // Seats as a host's or a headless run's picks go, unless a test plays solo.
    [SetUp]
    public void SeatTheParty()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = true;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    private static List<AmrShishioState> Roll(int count, AmrShishioStateOverrides? overrides = null, PartyRole player = MainTank, bool solo = false)
    {
        List<AmrShishioState> rolled = [];
        var run = ScenarioRun.Execute(typeof(AmrShishioScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 0.1f,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (rolled.Count > 0) return;
                PerRole.ForceSeats = !solo;
                rolled = Enumerable.Range(0, count).Select(seed => new AmrShishioState(new Rng(seed), p.World.Party, overrides ?? new AmrShishioStateOverrides())).ToList();
                PerRole.ForceSeats = true;
            },
        });
        Assert.That(run.Passed, run.ToString);
        return rolled;
    }

    [Test]
    public void EveryRollIsOneTheFightCanMake()
    {
        var rolled = Roll(800);

        Assert.Multiple(() =>
        {
            foreach (var state in rolled)
            {
                Assert.That(state.FirstClouds.Breaths, Is.Not.EqualTo(state.LastClouds.Breaths));
                Assert.That(state.FirstLines.Breaths, Is.EqualTo(AmrBreaths.One));
                Assert.That(state.LastLines.Breaths, Is.Not.EqualTo(AmrBreaths.One));
                foreach (var wail in new[] { state.FirstWail, state.SecondWail, state.LastWail })
                    Assert.That(wail.StacksOn, Has.Count.EqualTo(2).And.Contains(RegenHealer).And.None.EqualTo(MainTank));
                Assert.That(state.GhostsAt.Keys, Is.EquivalentTo(Seats));
                Assert.That(state.GhostsAt.Values, Is.Unique);
                Assert.That((state.Towers.Any(InACorner), Vector2.Distance(state.Towers[0], state.Towers[1])),
                    Is.EqualTo((true, state.Towers.All(InACorner) ? 16f : 17.9f)).Within(0.05f), "a tower in a corner, and the next corner's or the cardinal's beyond it");
                Assert.That(state.Souls.Values.Order(), Is.EqualTo(new[] { AmrSouls.Tower, AmrSouls.Tower, AmrSouls.Aura, AmrSouls.Aura }));
            }
            Assert.That(rolled.Select(s => string.Join(" ", s.Towers.OrderBy(tower => tower.X).ThenBy(tower => tower.Y))).Distinct().Count(), Is.EqualTo(12));
            Assert.That(rolled.Select(s => (s.FirstClouds.Breaths, s.LastClouds.Breaths, s.LastLines.Breaths)).Distinct().Count(), Is.EqualTo(12));
            Assert.That(rolled.Select(s => (s.FirstWail.Order, s.SecondWail.Order, s.LastWail.Order)).Distinct().Count(), Is.EqualTo(8));
            Assert.That(rolled.Select(s => (s.SecondVortex, s.LastVortex)).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => (s.NoblePursuit[1].To, s.NoblePursuit[2].To)).Distinct().Count(), Is.EqualTo(4));
            Assert.That(rolled.Select(s => string.Join(" ", s.Souls.OrderBy(soul => soul.Key).Select(soul => soul.Value))).Distinct().Count(), Is.EqualTo(6));
        });
    }

    private static bool InACorner(Vector2 tower) => tower.X != 0f && tower.Y != 0f;

    // ---- the thralls

    private static readonly Vector2[] Corners = [new(6f, 6f), new(6f, -6f), new(-6f, 6f), new(-6f, -6f)];

    // The four of a cast leave one square free, its corner on the middle, and the second cast's lies three eighths of a turn on.
    [Test]
    public void TheThrallsLeaveOneSquareOnTheWayTheStateNames()
    {
        foreach (var state in Roll(200))
        {
            foreach (var set in state.Thralls)
            {
                Assert.That(set.Thralls, Has.Count.EqualTo(4));
                var turned = (set.Safe - 225f) * MathF.PI / 180f;
                var free = Corners.Select(corner => Turned(corner, turned)).Where(spot => set.Thralls.All(thrall => !Swipes(thrall, spot))).ToList();
                Assert.That(free, Has.Count.EqualTo(1));
                Assert.That(Vector2.Distance(Vector2.Normalize(free[0]), AmrRevel.Bearing(set.Safe)), Is.LessThan(0.01f));
            }
            var between = MathF.Abs(MathF.IEEERemainder(state.Thralls[1].Safe - state.Thralls[0].Safe, 360f));
            Assert.That(between, Is.EqualTo(135f).Within(0.1f));
        }
    }

    // The half of the room on the side of the arm it raises.
    private static bool Swipes(AmrThrall thrall, Vector2 spot)
    {
        var ahead = new Vector2(MathF.Sin(thrall.Stands.Rotation), MathF.Cos(thrall.Stands.Rotation));
        var right = new Vector2(-ahead.Y, ahead.X);
        return Vector2.Dot(spot - thrall.Stands.Position.Flat(), right) * (thrall.RightArm ? 1f : -1f) > 0f;
    }

    private static Vector2 Turned(Vector2 spot, float by)
    {
        var (sin, cos) = MathF.SinCos(by);
        return new(spot.X * cos - spot.Y * sin, spot.X * sin + spot.Y * cos);
    }

    // ---- the clouds

    // How many clouds come and stay, and when those go off after the first line.
    private static readonly (AmrBreaths Breaths, int Come, int[] Eaten, float[] GoOff)[] Clouds =
    [
        (AmrBreaths.One, 18, [4], [1.07f, 1.07f, 1.07f, 1.07f, 2.14f, 2.14f, 2.14f, 2.14f, 3.21f, 3.21f, 3.21f, 3.21f, 4.28f, 4.28f]),
        (AmrBreaths.Two, 18, [6, 4], [1.07f, 1.07f, 1.07f, 2.14f, 3.61f, 3.61f, 4.68f, 5.75f]),
        (AmrBreaths.Three, 18, [5, 5, 5], [1.07f, 2.14f, 3.61f]),
    ];

    [Test]
    public void TheCloudsGoOffInTheSameWavesWhateverTheLines()
    {
        foreach (var state in Roll(300))
        foreach (var revel in new[] { state.FirstClouds, state.LastClouds })
        {
            var (_, come, eaten, goOff) = Clouds.Single(clouds => clouds.Breaths == revel.Breaths);
            Assert.That(revel.Lines, Has.Count.EqualTo((int)revel.Breaths + 1).And.All.AnyOf(0f, 60f, 120f));
            Assert.That(revel.Clouds, Has.Count.EqualTo(come));
            Assert.That(eaten.Select((_, breath) => revel.Clouds.Count(cloud => cloud.Eaten == breath)), Is.EqualTo(eaten));
            Assert.That(revel.Blasts.Select(blast => blast.At).Order(), Is.EqualTo(goOff).Within(0.02f), $"{revel.Breaths}: {string.Join(" ", revel.Lines)}");
        }
    }

    [Test]
    public void EveryLayoutOfCloudsComesUp()
    {
        var laidOut = Roll(800).SelectMany(state => new[] { state.FirstClouds, state.LastClouds })
            .Select(revel => (revel.Breaths, Lines: string.Join(" ", revel.Lines), Stay: string.Join(" ", revel.Blasts.Select(blast => blast.Stands).OrderBy(spot => spot.X).ThenBy(spot => spot.Y))))
            .Distinct().ToList();
        Assert.That(Enum.GetValues<AmrBreaths>().Select(breaths => laidOut.Count(one => one.Breaths == breaths)), Is.EqualTo(new[] { 9, 8, 6 }));
    }

    // ---- Cloud to Cloud

    [Test]
    public void EveryLineOfCloudToCloudGoesFromACloudThatStays()
    {
        foreach (var state in Roll(200))
        foreach (var crossfire in new[] { state.FirstLines, state.LastLines })
        {
            var stay = Enumerable.Range(0, AmrCrossfire.Places).Where(place => crossfire.Clouds[place].Eaten is null).ToList();
            var (lines, atPlayers) = crossfire.Breaths switch { AmrBreaths.One => (120, 24), AmrBreaths.Two => (48, 24), _ => (18, 9) };
            Assert.That(stay, Has.Count.EqualTo(crossfire.Breaths switch { AmrBreaths.One => 20, AmrBreaths.Two => 12, _ => 6 }));
            Assert.That(crossfire.Lines, Has.Count.EqualTo(lines));
            Assert.That(crossfire.Lines.Select(line => line.From).Distinct(), Is.EquivalentTo(stay));
            Assert.That(crossfire.Lines.Count(line => line.Aimed is not null), Is.EqualTo(atPlayers));
            Assert.That(crossfire.Lines.Select(line => Vector2.Distance(AmrCrossfire.Place(line.Toward), -AmrCrossfire.Place(line.From))), Has.All.LessThan(24.4f), "five places off the opposite one at most");
        }
    }

    // Straight across as often as one place to either side.
    [Test]
    public void EveryThirdRoundGoesNearlyStraightAcross()
    {
        var off = Roll(200).SelectMany(state => state.FirstLines.Lines.Where((_, line) => line / 20 % 3 == 0))
            .Select(line => (line.Toward - line.From + AmrCrossfire.Places + AmrCrossfire.Places / 2) % AmrCrossfire.Places).ToLookup(places => places);
        Assert.That(off.Select(one => one.Key), Is.EquivalentTo(new[] { 0, 1, 23 }));
        Assert.That(off.Select(one => one.Count() * 3f / (200 * 40)), Has.All.InRange(0.93f, 1.07f));
    }

    [Test]
    public void WithTwoBreathsTwoQuartersOfTheRimGoAtPlayers()
    {
        foreach (var lines in Roll(100).Select(state => state.LastLines).Where(lines => lines.Breaths == AmrBreaths.Two))
        {
            var quarters = lines.Lines.ToLookup(line => line.Aimed is not null, line => line.From / 6);
            Assert.That((quarters[true].Distinct().Count(), quarters[false].Distinct().Count(), quarters[true].Intersect(quarters[false]).Count()), Is.EqualTo((2, 2, 0)));
            Assert.That(lines.Lines.Chunk(3).Select(volley => volley.Count(line => line.Aimed is not null)).Take(4), Is.EqualTo(new[] { 1, 2, 1, 2 }));
        }
    }

    // Every breath eats one or two of each quarter, and each quarter of the rim loses as many clouds as the next.
    [Test]
    public void ABreathTakesFromEveryQuarterOfTheRim()
    {
        foreach (var state in Roll(200))
        foreach (var crossfire in new[] { state.FirstLines, state.LastLines })
        {
            var left = Enumerable.Range(0, 4).Select(quarter => crossfire.Clouds.Skip(quarter * 6).Take(6).Count(cloud => cloud.Eaten is null)).Order();
            Assert.That(left, Is.EqualTo(crossfire.Breaths switch { AmrBreaths.One => new[] { 5, 5, 5, 5 }, AmrBreaths.Two => [3, 3, 3, 3], _ => [1, 1, 2, 2] }));
            for (var breath = 0; breath <= (int)crossfire.Breaths; breath++)
                Assert.That(Enumerable.Range(0, 4).Select(quarter => crossfire.Clouds.Skip(quarter * 6).Take(6).Count(cloud => cloud.Eaten == breath)).Order(),
                    Is.EqualTo(crossfire.Breaths == AmrBreaths.One ? new[] { 1, 1, 1, 1 } : [1, 1, 2, 2]));
        }
    }

    // ---- the picks

    // One pick leaves every other roll of the seed as it was.
    [Test]
    public void APickMovesNoOtherRoll()
    {
        var overrides = new AmrShishioStateOverrides
        {
            NoblePursuit = AmrPursuit.WestThenAcross, StackOn = PhysRangedDps, FirstWail = AmrWail.StackFirst, Thralls = AmrThralls.CornersFirst, SecondVortex = AmrVortex.InThenOut,
            LastLines = AmrBreaths.Three,
        };
        overrides.Souls[MeleeDpsA] = AmrSouls.Aura;

        foreach (var (free, picked) in Roll(60).Zip(Roll(60, overrides)))
        {
            Assert.That((picked.NoblePursuit[1].To, picked.NoblePursuit[2].To), Is.EqualTo((new Vector2(-20f, 20f), new Vector2(20f, -20f))));
            Assert.That(new[] { picked.FirstWail, picked.SecondWail, picked.LastWail }.Select(wail => wail.WithTheHealer), Has.All.EqualTo(PhysRangedDps));
            Assert.That((picked.FirstWail.Order, picked.SecondVortex, picked.LastLines.Breaths, picked.Souls[MeleeDpsA]), Is.EqualTo((AmrWail.StackFirst, AmrVortex.InThenOut, AmrBreaths.Three, AmrSouls.Aura)));
            Assert.That(picked.Thralls[0].Safe % 90f, Is.EqualTo(0f).Within(0.01f));
            Assert.That((picked.SecondWail.Order, picked.LastWail.Order, picked.LastVortex, picked.FirstClouds.Breaths, picked.LastClouds.Breaths),
                Is.EqualTo((free.SecondWail.Order, free.LastWail.Order, free.LastVortex, free.FirstClouds.Breaths, free.LastClouds.Breaths)));
            Assert.That((picked.FirstClouds.Clouds, picked.LastClouds.Clouds, picked.FirstLines.Lines), Is.EqualTo((free.FirstClouds.Clouds, free.LastClouds.Clouds, free.FirstLines.Lines)));
            Assert.That((picked.GhostsAt, picked.Towers), Is.EqualTo((free.GhostsAt, free.Towers)));
        }
    }

    [Test]
    public void EveryPairOfBreathsPickedIsPlayed()
    {
        foreach (var first in Enum.GetValues<AmrBreaths>())
        foreach (var last in Enum.GetValues<AmrBreaths>().Where(last => last != first))
            Assert.That(Roll(10, new AmrShishioStateOverrides { FirstClouds = first, LastClouds = last }).Select(s => (s.FirstClouds.Breaths, s.LastClouds.Breaths)), Has.All.EqualTo((first, last)));
    }

    [Test]
    public void ASoloPlayersPickReachesItsOwnSeat([ValueSource(nameof(Seats))] PartyRole seat, [Values] AmrSouls soul)
    {
        var overrides = new AmrShishioStateOverrides();
        overrides.Souls.Mine = soul;
        Assert.That(Roll(20, overrides, seat, solo: true).Select(state => state.Souls[seat]), Has.All.EqualTo(soul));
    }

    private static readonly TestCaseData[] Impossible =
    [
        Case("three on towers", o => o.Souls[MainTank] = o.Souls[RegenHealer] = o.Souls[MeleeDpsA] = AmrSouls.Tower),
        Case("three on the aura", o => o.Souls[MainTank] = o.Souls[RegenHealer] = o.Souls[MeleeDpsA] = AmrSouls.Aura),
        Case("as many breaths twice", o => o.FirstClouds = o.LastClouds = AmrBreaths.Two),
    ];

    // The run still rolls what the fight can do.
    [TestCaseSource(nameof(Impossible))]
    public void AnImpossiblePickIsReported(Action<AmrShishioStateOverrides> pick)
    {
        var overrides = new AmrShishioStateOverrides();
        pick(overrides);
        Assert.That(overrides.Validate().Problems, Has.Count.EqualTo(1));
        Assert.That(() => Roll(20, overrides), Throws.Nothing);
    }

    // The settings offer neither, but another build's might.
    [Test]
    public void AStackOnTheTankOrOneBreathBeforeTheLastLinesIsRolledInstead()
    {
        var overrides = new AmrShishioStateOverrides { StackOn = MainTank, LastLines = AmrBreaths.One };
        foreach (var (free, picked) in Roll(40).Zip(Roll(40, overrides)))
            Assert.That((picked.FirstWail.WithTheHealer, picked.LastLines.Breaths), Is.EqualTo((free.FirstWail.WithTheHealer, free.LastLines.Breaths)));
    }

    [Test]
    public void TheSettingsSurviveJson()
    {
        var overrides = new AmrShishioStateOverrides
        {
            StartFrom = AmrShishioPart.Ghosts, FirstClouds = AmrBreaths.Three, NoblePursuit = AmrPursuit.WestThenUp, StackOn = PhysRangedDps, FirstWail = AmrWail.StackFirst,
            Thralls = AmrThralls.CornersFirst, LastLines = AmrBreaths.Two, LastVortex = AmrVortex.InThenOut,
        };
        overrides.Souls[RegenHealer] = AmrSouls.Aura;
        var json = JsonSerializer.Serialize(overrides);
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AmrShishioStateOverrides>(json)!), Is.EqualTo(json));
    }

    private static TestCaseData Case(string name, Action<AmrShishioStateOverrides> pick) => new TestCaseData(pick).SetArgDisplayNames(name);
}
