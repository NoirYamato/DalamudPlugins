using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;
using static AnoMech.Tests.DsrP6Runs;

namespace AnoMech.Tests;

// A run from a later part finds the phase as a whole run has it at that moment.
public class DsrP6NidhoggHraesvelgrStartFromTests
{
    private const float After = 0.3f;

    private sealed record Moment(IReadOnlyList<string> Dragons, IReadOnlyList<float> Health, IReadOnlyList<Vector2> Party, IReadOnlyList<string> Statuses,
        IReadOnlyList<float> Left, string? Holder, float Gauge, int Tethers);

    // A dragon a later start has just spawned is a few frames in coming.
    private static readonly (int, int) SpawnsTake = (2, 6);

    [Test]
    public void ALaterStartIsSetUpAsAWholeRunIsThen([Values(DsrP6NidhoggHraesvelgrPart.AkhAfahAndHallowedWings, DsrP6NidhoggHraesvelgrPart.WrothFlames,
        DsrP6NidhoggHraesvelgrPart.SecondAkhAfah, DsrP6NidhoggHraesvelgrPart.SecondWyrmsbreath)] DsrP6NidhoggHraesvelgrPart part)
    {
        var at = DsrP6NidhoggHraesvelgrParts.FightClock(part) + After;
        var whole = Look(null, at);
        var later = Look(part, at);

        Assert.Multiple(() =>
        {
            Assert.That(later.Dragons, Is.EqualTo(whole.Dragons));
            Assert.That(later.Health, Is.EqualTo(whole.Health).Within(1f));
            Assert.That(later.Statuses, Is.EqualTo(whole.Statuses));
            Assert.That(later.Left, Is.EqualTo(whole.Left).Within(0.15f));
            Assert.That(later.Holder, Is.EqualTo(whole.Holder));
            Assert.That(later.Gauge, Is.EqualTo(whole.Gauge).Within(0.01f));
            Assert.That(later.Tethers, Is.EqualTo(whole.Tethers));
            foreach (var role in PerRole.All)
                Assert.That(Vector2.Distance(later.Party[(int)role], whole.Party[(int)role]), Is.LessThan(1.5f), $"{role}");
        });
    }

    // The breaths' physical vulnerability has 2.2 s left as the second part starts and nothing hits it, so that start
    // leaves it out; a bot's sprint is its own.
    private static readonly ushort[] LeftOut = [Scenarios.Dsr.DsrConstants.StatusId.PhysicalVulnerabilityUp, 50];

    private static Moment Look(DsrP6NidhoggHraesvelgrPart? from, float at)
    {
        Moment? moment = null;
        Clears(o =>
        {
            Pin(o);
            o.StartFrom = from;
        }, seed: 41, spawnFrames: SpawnsTake, stopAt: at + 0.5f - DsrP6NidhoggHraesvelgrParts.FightClock(from ?? DsrP6NidhoggHraesvelgrPart.Wyrmsbreath), probe: p =>
        {
            var state = Scenario(p).State!;
            if (!p.Crossed(at - state.StartsAt)) return;
            var held = PerRole.All.SelectMany(role => p.Member(role)!.ActiveStatuses.Where(status => !LeftOut.Contains(status.StatusId))
                .OrderBy(status => status.StatusId).Select(status => (Says: $"{role} {status.StatusId} {status.StatusParam} from {From(status)}", status.RemainingTime))).ToList();
            moment = new Moment(
                new[] { state.Nidhogg!, state.Hraesvelgr! }.Select(Describe).ToList(),
                [Health(state.Nidhogg!), Health(state.Hraesvelgr!)],
                PerRole.All.Select(role => Flat(p.Member(role)!.Position)).ToList(),
                held.Select(one => one.Says).ToList(), held.Select(one => one.RemainingTime).ToList(),
                (state.VowHolder as ISimPartyMember)?.Role.ToString(), Scenario(p).LimitBreaks!.Gauge,
                p.World.Children.OfType<SimTether>().Count(tether => tether.IsActive));

            // A pass is a helper's, a carried Vow Nidhogg's own.
            string From(SimStatus status)
                => p.World.Children.OfType<SimEnemy>().Any(enemy => enemy.GameObjectId == (status.ShownSource ?? status.SourceObject)) ? "an enemy" : "nobody";
        });
        return moment!;
    }

    private static string Describe(SimEnemy dragon)
        => $"{dragon.BNpcBaseId} at {dragon.Position.X:F1}, {dragon.Position.Z:F1} turned {dragon.Rotation:F2}, targetable {dragon.Targetable}, "
           + $"on {(dragon.Target as ISimPartyMember)?.Role}, model state {dragon.Proxy!.ModelState}, with "
           + string.Join(" ", dragon.ActiveStatuses.Select(status => $"{status.StatusId}({status.StatusParam})").Order());

    [Test]
    public void TheTrackIsAsFarInAsTheFightHasItAtEachStart()
    {
        var scenario = new DsrP6NidhoggHraesvelgrScenario();
        var overrides = (DsrP6NidhoggHraesvelgrStateOverrides)scenario.SettingsOverrides;
        Assert.Multiple(() =>
        {
            foreach (var part in DsrP6NidhoggHraesvelgrParts.All)
            {
                overrides.StartFrom = part;
                var expected = part == DsrP6NidhoggHraesvelgrPart.Wyrmsbreath ? 0f : DsrP6NidhoggHraesvelgrParts.FightClock(part) + 0.16f;
                Assert.That(scenario.BgmSecondsAtStart, Is.EqualTo(expected).Within(0.01f), $"{part}");
            }
        });
    }
}
