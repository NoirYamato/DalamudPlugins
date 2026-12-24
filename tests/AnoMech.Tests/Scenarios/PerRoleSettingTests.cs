using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tfv;

namespace AnoMech.Tests;

public class PerRoleSettingTests
{
    // A host's settings hold eight seats whatever the fight, so a light party's run leaves out those it doesn't fill.
    [Test]
    public void ALightPartyTakesOnlyItsSeatsSettings()
    {
        var setting = new PerRoleSetting<int>();
        foreach (var role in PerRole.All) setting[role] = (int)role;
        var forced = PerRole.ForceSeats;
        IReadOnlyList<(PartyRole Role, int Value)> taken = [];
        try
        {
            PerRole.ForceSeats = true;
            var run = TimelineRun.Execute(world => world.Events.Add(0.1f, () => taken = setting.Resolve(world.Party)),
                new TimelineRunOptions { Phase = new Phase(TfvZone.Instance, "", null, 0) });
            Assert.That(run.Passed, run.ToString);
        }
        finally
        {
            PerRole.ForceSeats = forced;
        }
        Assert.That(taken, Is.EqualTo(PartySeats.Light.Roles.Select(role => (role, (int)role))));
    }
}
