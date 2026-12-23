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

    // Started ten seconds after the cast, everyone is shackled for what is left of it, and the bar and the cuts end when
    // they would have.
    [Test]
    public void AStartInsideItFindsEveryoneShackled()
    {
        const float startsAt = CastAt + 10f;
        List<float> left = [];
        var tethered = 0;
        var run = Run(startsAt, (world, clock) => clock.Add(startsAt + 0.3f, () =>
        {
            left = PerRole.All.Select(role => world.Party.Get(role)!.FindStatus(Imprisoned)?.RemainingTime ?? 0f).ToList();
            tethered = world.Children.OfType<SimTether>().Count(tether => tether.IsActive);
        }));

        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(left, Has.All.EqualTo(DsrPlanarPrison.Lasts - 10.3f).Within(0.1f));
            Assert.That(tethered, Is.EqualTo(8));
            Assert.That(run.Sent("ability", Brightwing).Select(cut => cut.Time + startsAt), Is.EqualTo(DsrBrightwings.CutsAt.SelectMany(at => new[] { CastAt + at, CastAt + at })).Within(0.05f));
            Assert.That(run.Sent("ability", PureOfHeart).Single().Time + startsAt, Is.EqualTo(CastAt + 36.0f).Within(0.1f));
        });
    }
}
