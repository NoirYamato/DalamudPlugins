using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad.P4KefkaSaysPhase;

namespace AnoMech.Tests;

public class ScenarioSettingsSyncTests
{
    // One value of another form than the row's costs that row alone, which keeps the value it had.
    [TestCase("[true,null,null,null,null]")]
    [TestCase("\"Real\"")]
    [TestCase("{}")]
    public void AValueThatCannotBeReadLeavesItsRowAsItWasAndTheRestComeThrough(string blizzard)
    {
        var target = new UmadP4KefkaSaysPhaseStateOverrides { BlizzardReal = false, ThunderReal = false, PartyCalls = true };

        var read = ScenarioSettingsSync.Apply(target, $$"""{"StartFrom":1,"ThunderReal":true,"BlizzardReal":{{blizzard}},"PartyCalls":false}""");

        Assert.Multiple(() =>
        {
            Assert.That(read, Is.True);
            Assert.That(target.BlizzardReal, Is.False);
            Assert.That((target.StartFrom, target.ThunderReal, target.PartyCalls), Is.EqualTo(((UmadP4KefkaSaysPhasePart?)1, (bool?)true, false)));
        });
    }

    [TestCase("not json")]
    [TestCase("[1]")]
    [TestCase("null")]
    public void WhatIsNoSettingsAtAllChangesNothing(string json)
    {
        var target = new UmadP4KefkaSaysPhaseStateOverrides { BlizzardReal = false };

        Assert.That(ScenarioSettingsSync.Apply(target, json), Is.False);
        Assert.That(target.BlizzardReal, Is.False);
    }
}
