using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The Planar Prison and Charibert's Brightwings on their own, cast at 1 s in an arena P1 doesn't play in: the pairs step
// up to him one after the other, the rest stand by Grinnaux.
public class DsrBrightwingsTests
{
    private const uint Brightwing = 0x6319, Skyblind = 0x631A, PureOfHeart = 0x62E4, Ring = 0x63EC;
    private const ushort Imprisoned = 2662;
    private const float CastAt = 1f;

    private static readonly PartyRole[][] Pairs = [[RegenHealer, ShieldHealer], [MeleeDpsA, MeleeDpsB], [PhysRangedDps, CasterDps], [MainTank, OffTank]];

    private sealed class Hears : IWorldEventListener
    {
        public DsrBrightwings? Brightwings { get; set; }
        public void OnStatusLost(StatusLost lost) => Brightwings?.Hear(lost);
    }

    private static TimelineRunResult Run(float startsAt = 0f, Action<SimWorld, PhaseClock>? more = null, bool waves = true)
    {
        var hears = new Hears();
        return TimelineRun.Execute(world =>
        {
            var clock = new PhaseClock(world.Events, startsAt);
            var grinnaux = DsrKnights.Grinnaux.Spawn(world, DsrPlanarPrison.GrinnauxStands);
            var charibert = DsrKnights.Charibert.Spawn(world, DsrBrightwings.CharibertStands);
            var adelphel = DsrKnights.Adelphel.Spawn(world, DsrBrightwings.AdelphelStands);
            hears.Brightwings = new DsrBrightwings(world);
            world.Events.Add(0f, () =>
            {
                foreach (var role in PerRole.All) TimelineRun.Place(world, role, -11f, -1.1f);
            });
            DsrPlanarPrison.Play(world, clock, CastAt, () => grinnaux);
            hears.Brightwings.Play(clock, CastAt, () => charibert, () => adelphel);
            if (waves)
                for (var wave = 0; wave < Pairs.Length; wave++)
                {
                    var pair = Pairs[wave];
                    var drop = DsrBrightwingsLpdu.Drops[wave];
                    var cut = CastAt + DsrBrightwings.CutsAt[wave];
                    clock.Add(cut - 0.3f, () => Two(DsrBrightwingsLpdu.EastBait, DsrBrightwingsLpdu.WestBait));
                    clock.Add(cut + 0.2f, () => Two(drop, drop));
                    clock.Add(cut + 5.6f, () => Two(DsrBrightwingsLpdu.Waits, DsrBrightwingsLpdu.Waits));

                    void Two(Vector2 easts, Vector2 wests)
                    {
                        TimelineRun.Place(world, pair[0], easts.X, easts.Y);
                        TimelineRun.Place(world, pair[1], wests.X, wests.Y);
                    }
                }
            more?.Invoke(world, clock);
        }, new TimelineRunOptions { Phase = DsrZone.Intermission, Listener = hears });
    }

    [Test]
    public void FourPairsBaitDropAndLive()
    {
        Dictionary<string, PartyRole> seats = [];
        var run = Run(more: (world, clock) => clock.Add(0f, () => seats = TimelineRun.Seats(world)));
        var cuts = run.Sent("ability", Brightwing);
        var puddles = run.Sent("ability", Skyblind);

        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(cuts.Select(cut => cut.Time), Is.EqualTo(DsrBrightwings.CutsAt.SelectMany(at => new[] { CastAt + at, CastAt + at })).Within(0.05f));
            Assert.That(cuts.Select(cut => cut.Hits), Has.All.Count.EqualTo(1));
            Assert.That(cuts.Select(cut => seats[cut.Hits[0]]), Is.EquivalentTo(PerRole.All));
            Assert.That(puddles.Select(puddle => puddle.Time), Is.EqualTo(new[] { 23.84f, 23.84f, 28.87f, 28.87f, 33.90f, 33.90f, 38.93f, 38.93f }.Select(at => CastAt + at)).Within(0.07f));
            Assert.That(run.Sent("ability", Ring), Has.Count.EqualTo(88));
            Assert.That(run.Sent("ability", PureOfHeart).Single().Time, Is.EqualTo(CastAt + 36.0f).Within(0.07f));
        });
    }

    // Everyone past his hitbox is pulled to its edge, and whoever is nearer stays.
    [Test]
    public void ThePrisonPullsEveryoneIn()
    {
        var stood = new Dictionary<PartyRole, float>();
        Run(waves: false, more: (world, clock) =>
        {
            clock.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 13f, 0f);
                TimelineRun.Place(world, OffTank, -11f, -20f);
                TimelineRun.Place(world, RegenHealer, -9f, 0f);
            });
            clock.Add(CastAt + 2.3f, () =>
            {
                foreach (var role in new[] { MainTank, OffTank, RegenHealer })
                    stood[role] = Vector3.Distance(world.Party.Get(role)!.Position, DsrPlanarPrison.Centre);
            });
        });

        Assert.Multiple(() =>
        {
            Assert.That(stood[MainTank], Is.EqualTo(4.4f).Within(0.2f));
            Assert.That(stood[OffTank], Is.EqualTo(4.4f).Within(0.2f));
            Assert.That(stood[RegenHealer], Is.EqualTo(2f).Within(0.05f));
        });
    }

    // The third nearest is a yalm farther out than the two who bait both of the first cuts, and is left alone until they
    // are down.
    [Test]
    public void OnlyTheTwoNearestAreCutAndASecondCutKills()
    {
        Dictionary<string, PartyRole> seats = [];
        var run = Run(waves: false, more: (world, clock) =>
        {
            clock.Add(0f, () => seats = TimelineRun.Seats(world));
            clock.Add(10f, () =>
            {
                TimelineRun.Place(world, MainTank, -9.2f, 6.9f);
                TimelineRun.Place(world, OffTank, -12.8f, 6.9f);
                TimelineRun.Place(world, RegenHealer, -7.4f, 5f);
            });
        });

        Assert.Multiple(() =>
        {
            Assert.That(run.Sent("ability", Brightwing).Take(4).SelectMany(cut => cut.Hits).Select(id => seats[id]),
                Is.EquivalentTo(new[] { MainTank, OffTank, MainTank, OffTank }));
            Assert.That(run.Deaths.Take(2).Select(death => (death.Role, death.ActionId)),
                Is.EquivalentTo(new (PartyRole, uint?)[] { (MainTank, Brightwing), (OffTank, Brightwing) }));
        });
    }

    // Started ten seconds after the cast, everyone is shackled until it is over, and the bar and the cuts end when they
    // would have.
    [Test]
    public void AStartInsideItFindsEveryoneShackled()
    {
        const float startsAt = CastAt + 10f;
        List<(float At, int Shackled)> shackles = [];
        var tethered = 0;
        var run = Run(startsAt, (world, clock) =>
        {
            clock.Add(startsAt + 0.3f, () => tethered = world.Children.OfType<SimTether>().Count(tether => tether.IsActive));
            foreach (var at in new[] { startsAt + 0.3f, CastAt + DsrPlanarPrison.Lasts - 0.1f, CastAt + DsrPlanarPrison.Lasts + 0.1f })
                clock.Add(at, () => shackles.Add((at, PerRole.All.Count(role => world.Party.Get(role)!.HasStatus(Imprisoned)))));
        });

        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(shackles.Select(look => look.Shackled), Is.EqualTo(new[] { 8, 8, 0 }));
            Assert.That(tethered, Is.EqualTo(8));
            Assert.That(run.Sent("ability", Brightwing).Select(cut => cut.Time + startsAt), Is.EqualTo(DsrBrightwings.CutsAt.SelectMany(at => new[] { CastAt + at, CastAt + at })).Within(0.05f));
            Assert.That(run.Sent("ability", PureOfHeart).Single().Time + startsAt, Is.EqualTo(CastAt + 36.0f).Within(0.1f));
        });
    }

    // The ring of chains comes with the shackles and fades for three seconds once the prison is over.
    [Test]
    public void ARingOfChainsShowsThePrisonsEdgeWhileItLasts()
    {
        Dictionary<float, int> rings = [];
        Run(more: (world, clock) =>
        {
            foreach (var at in new[] { 0.2f, 0.3f, 33.2f, 35.8f, 36.2f })
                clock.Add(CastAt + at, () => rings[at] = world.Children.OfType<SimEventObject>().Count(ring => ring.IsAlive && ring.EObjRowId == 2012801));
        });
        Assert.That(rings, Is.EqualTo(new Dictionary<float, int> { [0.2f] = 0, [0.3f] = 1, [33.2f] = 1, [35.8f] = 1, [36.2f] = 0 }));
    }

    // The wings Charibert is lent show as Adelphel's, from the cast on and from inside it.
    [TestCase(0f, 1f)]
    [TestCase(10f, 0.3f)]
    public void TheWingsShowAsLentByAdelphel(float startsAt, float looksAt)
    {
        List<ulong?> from = [];
        ulong lender = 0;
        Run(startsAt, waves: false, more: (world, clock) => clock.Add(startsAt + (startsAt > 0f ? looksAt : CastAt + looksAt), () =>
        {
            SimEnemy Of(DsrKnight knight) => world.Children.OfType<SimEnemy>().First(enemy => enemy.BNpcBaseId == knight.BNpcBaseId);
            lender = (ulong)Of(DsrKnights.Adelphel).GameObjectId;
            from = [.. new ushort[] { 2660, 2664 }.Select(wing => (ulong?)Of(DsrKnights.Charibert).FindStatus(wing)?.ShownSource)];
        }));
        Assert.That(from, Is.EqualTo(new ulong?[] { lender, lender }));
    }

    // Started once the prison is over and Adelphel has his wings back: only the end of Pure of Heart's bar is left.
    [Test]
    public void AStartAfterThePrisonFindsPureOfHeartStillCasting()
    {
        const float startsAt = CastAt + 34f;
        var bows = true;
        var casts = 0u;
        var tethered = 0;
        var run = Run(startsAt, (world, clock) => clock.Add(startsAt + 0.3f, () =>
        {
            SimEnemy Of(DsrKnight knight) => world.Children.OfType<SimEnemy>().First(enemy => enemy.BNpcBaseId == knight.BNpcBaseId);
            bows = Of(DsrKnights.Adelphel).HasStatus(2056);
            casts = Of(DsrKnights.Charibert) is { IsCasting: true } charibert ? charibert.CastActionId : 0u;
            tethered = world.Children.OfType<SimTether>().Count(tether => tether.IsActive);
        }), waves: false);

        Assert.Multiple(() =>
        {
            Assert.That((bows, casts, tethered), Is.EqualTo((false, PureOfHeart, 0)));
            Assert.That(run.Sent("ability", PureOfHeart).Single().Time + startsAt, Is.EqualTo(CastAt + 36.0f).Within(0.1f));
            Assert.That(run.Sent("ability", Brightwing).Concat(run.Sent("ability", Ring)), Is.Empty);
        });
    }

    // The first pair keeps what is left of its Light Resistance Down, the second its Skyblind as well, whose puddles
    // still come.
    [Test]
    public void ALaterStartLeavesWhoWasCutWithWhatTheyWouldHave()
    {
        const float startsAt = CastAt + 21.5f;
        Dictionary<PartyRole, (float Resistance, float Skyblind)> left = [];
        var run = Run(startsAt, (world, clock) =>
        {
            new DsrBrightwings(world).CutAlready(clock, CastAt, DsrBrightwingsLpdu.Pairs);
            clock.Add(startsAt + 0.3f, () =>
            {
                foreach (var role in PerRole.All)
                    left[role] = (world.Party.Get(role)!.FindStatus(2278)?.RemainingTime ?? 0f, world.Party.Get(role)!.FindStatus(2661)?.RemainingTime ?? 0f);
            });
        });

        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                var (resistance, skyblind) = role switch
                {
                    RegenHealer or ShieldHealer => (12.02f, 0f),
                    MeleeDpsA or MeleeDpsB => (17.06f, 4.5f),
                    _ => (0f, 0f),
                };
                Assert.That(left[role].Resistance, Is.EqualTo(resistance).Within(0.1f), $"{role}");
                Assert.That(left[role].Skyblind, Is.EqualTo(skyblind).Within(0.1f), $"{role}");
            }
            Assert.That(run.Sent("ability", Skyblind).Select(puddle => puddle.Time + startsAt).Take(2), Is.EqualTo(new[] { CastAt + 28.87f, CastAt + 28.87f }).Within(0.1f));
        });
    }

    // What the game's sheet has goes over the stand-ins, and what it leaves empty keeps them.
    [Test]
    public void AKnightWithNoLookOfItsOwnWearsTheSheetsGear()
    {
        var standIn = new NpcAppearance(MainHand: 1, OffHand: 2, Equipment: [3, 4], Customize: [5]);
        Assert.Multiple(() =>
        {
            Assert.That(DsrKnights.Dressed(null, standIn), Is.SameAs(standIn));
            var dressed = DsrKnights.Dressed(new NpcAppearance(MainHand: 7, Equipment: [0, 8]), standIn);
            Assert.That((dressed.MainHand, dressed.OffHand), Is.EqualTo((7ul, 2ul)));
            Assert.That(dressed.Equipment, Is.EqualTo(new uint[] { 0, 8 }));
            Assert.That(dressed.Customize, Is.EqualTo(new byte[] { 5 }));
            Assert.That(DsrKnights.Dressed(new NpcAppearance(OffHand: 9, Equipment: [0, 0]), standIn).Equipment, Is.EqualTo(new uint[] { 3, 4 }));
        });
    }
}
