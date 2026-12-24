using AnoMech.Scenarios.Dsr;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Tests;

public sealed class DsrBurningChainsTests
{
    // However far apart it finds them, and nearer meanwhile, it wants the same yalms more.
    [TestCase(1f)]
    [TestCase(4f)]
    [TestCase(8f)]
    public void AChainBreaksThirtyYalmsBeyondWhereItBoundThePair(float bound)
    {
        bool? near = null, stretched = null, past = null;
        var run = TimelineRun.Execute(world =>
        {
            void Apart(float yalms)
            {
                TimelineRun.Place(world, MainTank, -yalms / 2f, 0f);
                TimelineRun.Place(world, RegenHealer, yalms / 2f, 0f);
            }
            bool Chained() => world.Party.Get(MainTank)!.HasStatus(StatusId.BurningChains) && world.Party.Get(RegenHealer)!.HasStatus(StatusId.BurningChains);
            world.Events.Add(1f, () => Apart(bound));
            world.Events.Add(2f, () => DsrBurningChains.Bind(world, world.Party.Get(MainTank)!, world.Party.Get(RegenHealer)!));
            world.Events.Add(3f, () => Apart(0.5f));
            world.Events.Add(4f, () => { near = Chained(); Apart(bound + 29.9f); });
            world.Events.Add(5f, () => { stretched = Chained(); Apart(bound + 30.1f); });
            world.Events.Add(6f, () => past = Chained());
        }, new TimelineRunOptions { Phase = DsrZone.P1 });
        Assert.That((near, stretched, past), Is.EqualTo(((bool?)true, (bool?)true, (bool?)false)), run.ToString);
    }
}
