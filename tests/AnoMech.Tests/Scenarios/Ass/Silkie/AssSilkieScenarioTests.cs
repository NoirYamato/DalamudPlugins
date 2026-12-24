using System.Globalization;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ass.Silkie;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ass.Silkie.AssSilkieConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The whole fight from the pull, whose clock every time below is on. `Rolled` pins every roll: the first puffs blue in the
// north and the south-west, the sweep round the east; the tethers under a blue tail, blue north and south; the yellow soap
// second, the first two on the healer; the first row layout with the second column dry; the last sweep round the west.
//
//   phase     the strat and the fight
//   19 - 30   the cones of Soap's Up, then thrown from close to her
//   43 - 53   the sweeps, all but the west and south-west wet
//   62 - 88   the line south-east through the washed puff, then round the green one in the north
//   112 - 127 beside the tethered puffs, then clear of what they and she do
//   134 - 144 the yellow line, then spread on her four sides
//   171 - 187 the second column, west of the middle
//   187 - 212 both ends of the rows, the line back across, then beside the rows
//   256 - 274 the last sweep from the north, the puffs drawn after them, and out of what they do
public class AssSilkieScenarioTests
{
    internal static readonly PartyRole[] All = [.. PartySeats.Light.Roles];

    internal static void Rolled(AssSilkieStateOverrides o)
    {
        o.NorthPuff = o.SouthWestPuff = AssSuds.Blue;
        o.FirstSweep = AssSide.East;
        o.FirstSoapOn = o.SecondSoapOn = RegenHealer;
        o.TethersTail = AssSuds.Blue;
        o.TetheredPuffs = AssTetheredPuffs.SidesBlueNorthSouth;
        o.TetheredTo[MainTank] = o.TetheredTo[RegenHealer] = AssSuds.Blue;
        o.TetheredTo[MeleeDpsA] = o.TetheredTo[PhysRangedDps] = AssSuds.Yellow;
        o.SecondSoap = AssSuds.Yellow;
        o.Rows = AssPuffRows.First;
        o.DryColumn = AssColumn.Second;
        o.LastSweep = AssSide.West;
        for (var puff = 0; puff < All.Length; puff++) o.LastPuff[All[puff]] = (AssLastPuff)puff;
    }

    // ---- the timeline

    private static readonly (uint Action, bool Bar, float[] At)[] Casts =
    [
        (ActionId.FizzlingSuds, true, [9.00f, 128.80f]),
        (ActionId.BracingSuds, true, [37.78f, 220.97f, 244.45f]),
        (ActionId.ChillingSuds, true, [56.25f, 100.45f, 190.18f]),
        (ActionId.SoapsUp, true, [14.12f]),
        (ActionId.SoapsUpCone, true, Times(4, 14.12f)),
        (ActionId.DustBluster, true, [24.30f, 237.12f]),
        (ActionId.FreshPuff, true, [31.67f, 105.48f, 159.81f, 249.59f]),
        (ActionId.SqueakyCleanEast, true, [42.92f]),
        (ActionId.SqueakyCleanWest, true, [255.70f]),
        (ActionId.FirstSweep, true, [42.92f, 255.70f]),
        (ActionId.SecondSweep, true, [42.92f, 255.70f]),
        (ActionId.LastSweepEast, true, [42.92f]),
        (ActionId.LastSweepWest, true, [255.70f]),
        (ActionId.SoapGoesAt, false, [61.38f, 134.06f, 202.43f]),
        (ActionId.SlipperySoapBar, true, [61.38f, 134.06f, 202.43f]),
        (ActionId.SlipperySoapBlue, false, [66.70f, 207.70f]),
        (ActionId.SlipperySoapYellow, false, [139.46f]),
        (ActionId.SlipperySoapGreen, false, []),
        (ActionId.SoapedCross, false, [70.31f, 211.30f]),
        (ActionId.SoapedCone, false, Times(4, 143.10f)),
        (ActionId.SoapedDonut, false, []),
        (ActionId.SoapsudStatic, false, Times(4, 143.31f)),
        (ActionId.CarpetBeater, true, [72.94f, 195.30f]),
        (ActionId.SoapingSpree, true, [82.08f, 121.80f, 181.04f, 225.95f, 269.00f]),
        (ActionId.TotalWash, true, [93.25f, 152.66f, 275.86f]),
        (ActionId.PuffJumps, false, [.. Times(4, 119.20f), .. Times(4, 263.55f)]),
        (ActionId.PuffLands, true, [.. Times(4, 119.20f), .. Times(4, 263.55f)]),
        (ActionId.EasternEwers, true, [165.92f]),
        (ActionId.BrimOver, true, Times(3, 171.05f)),
        (ActionId.Rinse, false, [.. Enumerable.Range(0, 10).SelectMany(rinse => Times(3, 176.10f + rinse * 0.845f))]),
        (ActionId.BuffetedPuffs, false, []),
        // The first three puffs, the four tethered ones, the two the water left their colour, the other six once the soap
        // coloured them, and the last four.
        (ActionId.PuffsSoapingSpree, true, [.. Times(3, 82.08f), .. Times(4, 121.80f), .. Times(2, 181.04f), .. Times(6, 225.95f), .. Times(4, 269.00f)]),
    ];

    private static float[] Times(int count, float at) => [.. Enumerable.Repeat(at, count)];

    [Test]
    public void EveryCastComesAtItsTime()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action), Is.EqualTo(at).Within(0.07f), Natives.Data.ActionName(action) + $" {action}");
        });
    }

    private static readonly (ushort Status, float At, float Lasts, int Holders)[] Statuses =
    [
        (StatusId.Bleeding, 99.45f, 12f, 4),
        (StatusId.ForkedLightning, 140.31f, 3f, 4),
        (StatusId.Bleeding, 158.86f, 12f, 4),
        (StatusId.Bleeding, 282.06f, 12f, 4),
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
                var given = gains.Where(r => r["id"] == $"{status}" && MathF.Abs(Time(r) - at) < 0.07f).ToList();
                Assert.That(given, Has.Count.EqualTo(holders), $"{status} at {at}");
                Assert.That(given.Select(Lasts), Has.All.EqualTo(lasts).Within(0.1f), $"{status} at {at}");
            }
        });
    }

    private static readonly (ushort Tail, float From, float Until)[] Tails =
    [
        (StatusId.TailYellow, 13.14f, 19.22f),
        (StatusId.TailGreen, 41.92f, 60.39f),
        (StatusId.TailBlue, 60.39f, 70.31f),
        (StatusId.TailBlue, 104.59f, 127.90f),
        (StatusId.TailYellow, 132.94f, 143.10f),
        (StatusId.TailBlue, 194.32f, 211.30f),
        (StatusId.TailGreen, 225.11f, 232.05f),
        (StatusId.TailGreen, 248.59f, 275.10f),
    ];

    [Test]
    public void HerTailShowsWhatSheWillDo()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        ushort[] colours = [StatusId.TailGreen, StatusId.TailBlue, StatusId.TailYellow];
        List<(ushort, float)> Rows(string kind) => run.Rows.Where(r => r["kind"] == kind && colours.Contains(ushort.Parse(r["id"]))).Select(r => (ushort.Parse(r["id"]), Time(r))).ToList();

        Assert.Multiple(() =>
        {
            Check("status_gain", Tails.Select(tail => (tail.Tail, tail.From)));
            Check("status_lose", Tails.Select(tail => (tail.Tail, tail.Until)));
        });

        void Check(string kind, IEnumerable<(ushort Tail, float At)> expected)
        {
            var seen = Rows(kind);
            Assert.That(seen.Select(row => row.Item1), Is.EqualTo(expected.Select(row => row.Tail)), kind);
            Assert.That(seen.Select(row => row.Item2), Is.EqualTo(expected.Select(row => row.At)).Within(0.07f), kind);
        }
    }

    // What the sweeps, the soaps and the water leave on the puffs, each time as they are about to go off; null has none.
    [Test]
    public void TheSudsColourThePuffsAndTheWaterTakesItOff()
    {
        var seen = new Dictionary<float, List<AssSuds?>>();
        Play(null, Random.Shared.Next(), Rolled, probe: p =>
        {
            foreach (var at in new[] { 42f, 55f, 82f, 180.9f, 181.0f, 225.9f, 268.9f })
                if (p.Crossed(at)) seen[at] = ((AssSilkieScenario)p.Game.ActiveScenario!).LastState!.Puffs.Select(puff => puff.Colour).ToList();
        });
        const AssSuds G = AssSuds.Green, B = AssSuds.Blue, Y = AssSuds.Yellow;

        Assert.Multiple(() =>
        {
            Assert.That(seen[42f], Is.EqualTo(new AssSuds?[] { B, B, Y }), "as they come");
            Assert.That(seen[55f], Is.EqualTo(new AssSuds?[] { G, B, G }), "swept round the east");
            Assert.That(seen[82f], Is.EqualTo(new AssSuds?[] { G, B, B }), "run over by the blue soap");
            Assert.That(seen[180.9f], Is.EqualTo(new AssSuds?[] { null, Y, null, null, null, Y, null, null }), "under the water");
            Assert.That(seen[225.9f], Is.EqualTo(new AssSuds?[] { B, B, B, B, B, B }), "run over by the last soap");
            Assert.That(seen[268.9f], Is.EqualTo(new AssSuds?[] { B, B, B, B }), "drawn out of the last sweep");
        });
    }

    // The sweep as its bar ends, the soap and the water as they go.
    [Test]
    public void APuffChangesColourAsItIsHit()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        List<float> Rows(string kind, ushort status, float from, float until)
            => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{status}" && Time(r) > from && Time(r) < until).Select(Time).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(Rows("status_gain", StatusId.PuffGreen, 40f, 60f), Is.EqualTo(new[] { 48.92f, 52.12f }).Within(0.07f), "the first and the last sweep");
            Assert.That(Rows("status_gain", StatusId.PuffBlue, 60f, 75f), Is.EqualTo(new[] { 66.70f }).Within(0.07f), "the soap");
            Assert.That(Rows("status_gain", StatusId.PuffBlue, 205f, 212f), Is.Not.Empty.And.All.EqualTo(207.70f).Within(0.07f), "the last soap");
        });
    }

    // She comes down where the marked player has got to by then, not where the soap hit it.
    [Test]
    public void SheLandsWhereTheMarkedPlayerHasGot()
    {
        var starts = AssSilkieParts.FightClock(AssSilkiePart.FirstPuffs);
        var landed = Vector2.Zero;
        Play(AssSilkiePart.FirstPuffs, Random.Shared.Next(), Rolled, RegenHealer, [new Takeover(67.8f - starts, null)], 68.6f - starts, passes: false, probe: p =>
        {
            if (p.Crossed(68.0f - starts)) p.Member(RegenHealer)!.SetPosition(new Placement(new Vector3(9f, 0f, 9f), 0f));
            if (p.Crossed(68.5f - starts)) landed = Flat(Her(p).Position);
        });
        Assert.That(Vector2.Distance(landed, new(9f, 9f)), Is.LessThan(0.1f), $"landed at {landed}");
    }

    // The clears have it far on its way before the hit shows.
    [Test]
    public void TheGreenSoapThrowsTheLineBeforeItsHitShows()
    {
        var starts = AssSilkieParts.FightClock(AssSilkiePart.FirstTethers);
        Dictionary<PartyRole, Vector2> before = [], after = [];
        Play(AssSilkiePart.FirstTethers, Random.Shared.Next(), o => { Rolled(o); o.SecondSoap = AssSuds.Green; }, stopAt: 141f - starts, probe: p =>
        {
            if (p.Crossed(139.46f - starts)) before = All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position));
            if (p.Crossed(140.31f - starts)) after = All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position));
        });
        Assert.That(All.Select(role => Vector2.Distance(before[role], after[role])), Has.All.InRange(7f, 11f));
    }

    private static readonly AssSilkiePart[] LaterParts = [.. AssSilkieParts.All.Skip(1)];

    // Every cast of a later start comes at the whole fight's time for it.
    [Test]
    public void ALaterStartPlaysOnTheWholeFightsTimes([ValueSource(nameof(LaterParts))] AssSilkiePart part)
    {
        var starts = AssSilkieParts.FightClock(part);
        var run = Play(part, Random.Shared.Next(), Rolled);

        Assert.Multiple(() =>
        {
            foreach (var (action, bar, at) in Casts)
                Assert.That(Times(run, bar ? "cast" : "ability", action).Select(t => t + starts), Is.EqualTo(at.Where(t => t >= starts)).Within(0.08f),
                    Natives.Data.ActionName(action) + $" {action}");
        });
    }

    // Six seconds in, once the party is back from where Dust Bluster threw it, a later start stands as the whole fight does then:
    // Silkie, whom she is on, the party and what it carries. Following the tank, she stands near it wherever she came from.
    [Test]
    public void ALaterStartStandsAsTheWholeFightDoes([ValueSource(nameof(LaterParts))] AssSilkiePart part)
    {
        var seed = Random.Shared.Next();
        var at = AssSilkieParts.FightClock(part) + 6f;
        Stood? whole = null, later = null;
        Play(null, seed, Rolled, stopAt: at + 0.1f, probe: p => { if (p.Crossed(at)) whole = Look(p); });
        Play(part, seed, Rolled, stopAt: 6.1f, probe: p => { if (p.Crossed(6f)) later = Look(p); });

        Assert.Multiple(() =>
        {
            if (part is AssSilkiePart.FirstPuffs or AssSilkiePart.LastTethers)
            {
                Assert.That(Vector2.Distance(later!.Silkie, whole!.Silkie), Is.LessThan(0.1f), $"Silkie at {later.Silkie} for {whole.Silkie}");
                Assert.That(MathF.Abs(MathF.IEEERemainder(later.Facing - whole.Facing, MathF.Tau)), Is.LessThan(0.1f), "her facing");
            }
            else Assert.That(new[] { later!, whole! }.Select(stood => Vector2.Distance(stood.Silkie, stood.Party[MainTank])), Has.All.LessThan(8f), "Silkie from the tank");
            Assert.That(later!.Target, Is.EqualTo(whole!.Target));
            foreach (var role in All)
                Assert.That(Vector2.Distance(later.Party[role], whole.Party[role]), Is.LessThan(1.5f), $"{role} at {later.Party[role]} for {whole.Party[role]}");
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
        });
    }

    private sealed record Stood(Vector2 Silkie, float Facing, PartyRole? Target, Dictionary<PartyRole, Vector2> Party, List<string> Statuses);

    private static Stood Look(ScenarioProbe p)
    {
        var silkie = Her(p);
        return new Stood(Flat(silkie.Position), silkie.Rotation, (silkie.Target as ISimPartyMember)?.Role, All.ToDictionary(role => role, role => Flat(p.Member(role)!.Position)),
            All.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot.Select(s => $"{role} {s.StatusId}")).Order().ToList());
    }

    private static SimEnemy Her(ScenarioProbe p) => ((AssSilkieScenario)p.Game.ActiveScenario!).LastState!.Silkie!;

    // ---- what each mechanic punishes, one mistake at a time

    private static NegativeRun<AssSilkieScenario> Fight(PartyRole player, AssSilkiePart part, Action<AssSilkieStateOverrides>? tweak = null)
        => Negative<AssSilkieScenario>(player).Overrides<AssSilkieStateOverrides>(o =>
        {
            Rolled(o);
            o.Parts = part;
            tweak?.Invoke(o);
        });

    private static NegativeRun<AssSilkieScenario> InsideThePart(PartyRole player, AssSilkiePart part, float at, Vector2 to, Action<AssSilkieStateOverrides>? tweak = null)
        => Fight(player, part, tweak).TeleportAt(at - AssSilkieParts.FightClock(part), to);

    [Test]
    public void AnUncoveredCarpetBeaterKillsTheTank()
        => Fight(MainTank, AssSilkiePart.FirstPuffs).FreezeAt(74f - 31f).WithMitigationChecks().ShouldKill(ActionId.CarpetBeater, MainTank);

    [Test]
    public void ASoapOneShortOfFourKillsWhoTakesIt()
        => InsideThePart(PhysRangedDps, AssSilkiePart.FirstPuffs, 66f, new(-12f, -6f)).ShouldKill(ActionId.SlipperySoapBlue, MainTank, RegenHealer, MeleeDpsA);

    // She stops at the marked player, so whoever stands beyond is not in the line.
    [Test]
    public void StandingBeyondTheMarkedPlayerIsOutOfTheLine()
        => InsideThePart(PhysRangedDps, AssSilkiePart.FirstPuffs, 66f, new(15.7f, 8.8f)).ShouldKill(ActionId.SlipperySoapBlue, MainTank, RegenHealer, MeleeDpsA);

    // Her cross and a donut at once: one is lived through, two are not.
    [Test]
    public void TwoDustersAtOnceKill()
        => InsideThePart(PhysRangedDps, AssSilkiePart.FirstPuffs, 86f, new(12.5f, 7f)).ShouldKill(ActionId.SpreeCross, PhysRangedDps);

    [Test]
    public void ASecondSweepKillsWhoTheFirstHit()
        => InsideThePart(PhysRangedDps, AssSilkiePart.FirstPuffs, 46f, new(0f, -6f)).ShouldKill(ActionId.SecondSweep, PhysRangedDps);

    // The eastern and the western puff meet in the middle, each drawn at a player past it.
    [Test]
    public void TwoPuffsLandingTogetherKillEveryone()
        => InsideThePart(PhysRangedDps, AssSilkiePart.FirstTethers, 119f, new(6.5f, 0f))
            .MoveBotAt(119f - 100f, MeleeDpsA, new(-6.5f, 0f)).ShouldKill(ActionId.BuffetedPuffs, All);

    // Who stands where the hit comes takes a Damage Down and nobody else does.
    private static readonly TestCaseData[] LivedThrough =
    [
        Lived("Squeaky Clean ahead of her", PhysRangedDps, AssSilkiePart.FirstPuffs, 46f, new(0f, -6f), 49.9f, AssSilkieActions.FirstSweep),
        Lived("Squeaky Clean round the east", PhysRangedDps, AssSilkiePart.FirstPuffs, 51f, new(6f, 0f), 53.5f, AssSilkieActions.LastSweepEast),
        Lived("the blue soap's cross", PhysRangedDps, AssSilkiePart.FirstPuffs, 69.9f, new(3f, 7f), 71f, AssSilkieActions.Soaped[AssSuds.Blue]),
        Lived("an ewer brimming over", PhysRangedDps, AssSilkiePart.Ewers, 173f, new(-12f, -18f), 175f, AssSilkieActions.BrimOver),
        Lived("the ewers' water", PhysRangedDps, AssSilkiePart.Ewers, 179.5f, new(4f, 3f), 181.3f, AssSilkieActions.Rinse),
        Lived("her donut from outside it", PhysRangedDps, AssSilkiePart.LastTethers, 273f, new(9f, -14f), 275f, AssSilkieActions.Spree[AssSuds.Green]),
    ];

    private static TestCaseData Lived(string name, PartyRole player, AssSilkiePart part, float at, Vector2 to, float until, EnemyAction action)
        => new TestCaseData(player, part, at, to, until, action).SetArgDisplayNames(name);

    [TestCaseSource(nameof(LivedThrough))]
    public void AMistakeLivedThroughLeavesADamageDown(PartyRole player, AssSilkiePart part, float at, Vector2 to, float until, EnemyAction action)
    {
        var run = Broken(player, part, at, to, until);
        var given = run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").ToList();
        Assert.That(given.Select(r => run.Seats[r["actor"]]).ToList(), Is.EqualTo(new[] { player }), "who takes a Damage Down");
        Assert.That(given.Select(Lasts), Has.All.EqualTo(AssSilkieActions.DamageDownLasts).Within(0.1f));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"{SettingsGrid.RoleLabel(player, PartySeats.Light)}: {action.DeathExplanation}" }));
    }

    [Test]
    public void StandingOnADiagonalOfHersAtSoapsUpLeavesADamageDown()
    {
        var run = Play(AssSilkiePart.Pull, Random.Shared.Next(), Rolled, MeleeDpsA, [new Takeover(17f, null)], 20.2f, passes: false, probe: p =>
        {
            if (p.Crossed(17.1f)) p.Member(MeleeDpsA)!.SetPosition(new Placement(Her(p).Position, Her(p).Rotation + MathF.PI * 0.75f).MoveForward(6f));
        });
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").Select(r => run.Seats[r["actor"]]), Is.EqualTo(new[] { MeleeDpsA }));
    }

    // Ten yalms from its puff, whichever of the two yellow ones that is.
    [Test]
    public void APuffLandingOnItsPlayerLeavesADamageDown()
    {
        var starts = AssSilkieParts.FightClock(AssSilkiePart.FirstTethers);
        var run = Play(AssSilkiePart.FirstTethers, Random.Shared.Next(), Rolled, MeleeDpsA, [new Takeover(118.9f - starts, null)], 122f - starts, passes: false, probe: p =>
        {
            if (!p.Crossed(119f - starts)) return;
            var puff = ((AssSilkieScenario)p.Game.ActiveScenario!).LastState!.TetheredPuffs.Single(one => one.TetheredTo == MeleeDpsA).Stands;
            p.Member(MeleeDpsA)!.SetPosition(new Placement(new Vector3(puff.X + MathF.Sign(puff.X) * 5f, 0f, 8.7f), 0f));
        });
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").Select(r => run.Seats[r["actor"]]), Is.EqualTo(new[] { MeleeDpsA }));
        Assert.That(run.Failures, Is.EqualTo(new[] { $"Melee: {AssSilkieActions.PuffLands.DeathExplanation}" }));
    }

    // Each of the two stands in the other's.
    [Test]
    public void TwoTogetherAtTheSoapsudStaticHitEachOther()
    {
        var run = Broken(PhysRangedDps, AssSilkiePart.FirstTethers, 142.9f, new(15f, -10f), 144.5f, meets: MeleeDpsA);
        Assert.That(run.Rows.Where(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DamageDown}").Select(r => run.Seats[r["actor"]]).Order(),
            Is.EqualTo(new[] { MeleeDpsA, PhysRangedDps }));
    }

    [Test]
    public void ABlueSoapFreezesWhoeverStandsStill([Values] bool moves)
    {
        var starts = AssSilkieParts.FightClock(AssSilkiePart.FirstPuffs);
        var run = Play(AssSilkiePart.FirstPuffs, 1, Rolled, PhysRangedDps, [new Takeover(66.4f - starts, null)], 68.5f - starts, passes: false,
            probe: p => { if (p.Crossed(66.5f - starts)) ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = moves; });
        Assert.That(run.Rows.Count(r => r["kind"] == "status_gain" && r["id"] == $"{StatusId.DeepFreeze}"), Is.EqualTo(moves ? 0 : 1));
    }

    // From its map effect on, which a later start finds sent.
    [TestCase(AssSilkiePart.Pull, 15.5f)]
    [TestCase(AssSilkiePart.Ewers, 0f)]
    public void ThePurpleBorderShowsOnce(AssSilkiePart part, float at)
    {
        var run = Play(part, Random.Shared.Next(), Rolled, stopAt: 17f);
        Assert.That(run.Rows.Where(r => r["kind"] == "map_effect" && r["id"] == $"{MapEffect.Edge}" && r["detail"].EndsWith($"flags=0x{MapEffect.EdgeShows:X}")).Select(Time),
            Is.EqualTo(new[] { at }).Within(0.05f));
    }

    [Test]
    public void TheBorderDoesNothingBeforeItShows()
        => Assert.That(Broken(PhysRangedDps, AssSilkiePart.Pull, 6f, new(21f, 0f), 10f, back: 8f).Failures, Is.Empty);

    // The purple floor past the edge kills nobody: it bleeds while there and for a while after, and the run is failed.
    [Test]
    public void ThePurpleBorderBleedsWhoeverStandsOnIt()
    {
        var run = Broken(PhysRangedDps, AssSilkiePart.Pull, 21f, new(21f, 0f), 25f, back: 23f);
        List<float> Rows(string kind, ushort status) => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{status}").Select(Time).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(Rows("status_gain", StatusId.BleedingOnTheEdge), Is.EqualTo(new[] { 21f }).Within(0.1f));
            Assert.That(Rows("status_lose", StatusId.BleedingOnTheEdge), Is.EqualTo(new[] { 23f }).Within(0.1f));
            Assert.That(Rows("status_gain", StatusId.BleedingOffTheEdge), Is.EqualTo(new[] { 23f }).Within(0.1f));
            Assert.That(run.Failures, Is.EqualTo(new[] { "Ranged: bled on the purple border" }));
        });
    }

    // ---- helpers

    private static Played Broken(PartyRole player, AssSilkiePart part, float at, Vector2 to, float until, PartyRole? meets = null, float? back = null)
    {
        var starts = AssSilkieParts.FightClock(part);
        List<Takeover> takeovers = [new Takeover(at - starts, to)];
        if (meets is { } bot) takeovers.Add(new Takeover(at - starts, to, Bot: bot));
        if (back is { } again) takeovers.Add(new Takeover(again - starts, Vector2.Zero));
        return Play(part, Random.Shared.Next(), Rolled, player, takeovers, until - starts, passes: false);
    }

    internal sealed record Played(IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats, IReadOnlyList<string> Failures);

    internal static Played Play(AssSilkiePart? part, int seed, Action<AssSilkieStateOverrides>? set = null, PartyRole? player = null,
        IReadOnlyList<Takeover>? takeovers = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool passes = true)
    {
        SimTimeline? timeline = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(AssSilkieScenario), 0, seed, new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            Takeovers = takeovers ?? [],
            StopAt = stopAt,
            GodMode = !passes,
            Overrides = overrides =>
            {
                var o = (AssSilkieStateOverrides)overrides;
                set?.Invoke(o);
                o.StartFrom = part;
            },
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                foreach (var role in All)
                    if (p.Member(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        });
        if (passes) Assert.That(run.Passed, run.ToString);
        else Assert.That(run.Failure, Is.Null, run.ToString);
        return new Played(timeline!.Rows, seats, [.. run.MechanicFailures.Select(failure => failure.Reason)]);
    }

    internal static List<float> Times(Played run, string kind, uint actionId)
        => run.Rows.Where(r => r["kind"] == kind && r["id"] == $"{actionId}").Select(Time).Order().ToList();

    internal static float Time(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static float Lasts(Dictionary<string, string> row)
        => float.Parse(row["detail"].Split(' ')[0]["dur=".Length..], CultureInfo.InvariantCulture);
}
