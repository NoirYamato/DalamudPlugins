using AnoMech.Core.Game;

namespace AnoMech.Tests;

public class SettleWaitTests
{
    private sealed class HandClock : TimeProvider
    {
        private long ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => ticks;
        public void Pass(double seconds) => ticks += TimeSpan.FromSeconds(seconds).Ticks;
    }

    private readonly HandClock clock = new();
    private FakeZoneControl zone = null!;
    private SettleWait wait = null!;
    private int starts;

    [SetUp]
    public void InTheInn()
    {
        zone = FakeGame.Install().Zone;
        wait = new SettleWait(clock);
        starts = 0;
    }

    private void TickWith(string? blocked, bool settles = false)
    {
        zone.StartGate = (blocked, settles);
        wait.Tick();
    }

    [Test]
    public void StartsOnceNothingSettles()
    {
        wait.Hold("the zone", () => starts++);
        TickWith("the last action", settles: true);
        Assert.That((starts, wait.WaitingOn), Is.EqualTo((0, "the last action")));

        TickWith(null);
        Assert.That((starts, wait.WaitingOn), Is.EqualTo((1, (string?)null)));
    }

    // The start's own path says what is in the way.
    [Test]
    public void WhatDoesntSettleGoesOnToTheStartAtOnce()
    {
        wait.Hold("the zone", () => starts++);
        TickWith("busy");
        Assert.That(starts, Is.EqualTo(1));
    }

    [Test]
    public void APatientWaitSitsOutAJump()
    {
        wait.Hold("the previous room", () => starts++, patience: 5);
        TickWith("busy");
        clock.Pass(4.9);
        TickWith("busy");
        TickWith("the last action", settles: true);
        clock.Pass(3);
        TickWith("busy");
        clock.Pass(4.9);
        TickWith("busy");
        Assert.That((starts, wait.WaitingOn), Is.EqualTo((0, "the last action")));

        TickWith(null);
        Assert.That(starts, Is.EqualTo(1));
    }

    [Test]
    public void AndGivesUpOnWhatStays()
    {
        wait.Hold("the previous room", () => starts++, patience: 5);
        TickWith("seated");
        clock.Pass(5);
        TickWith("seated");
        Assert.That((starts, wait.WaitingOn), Is.EqualTo((1, (string?)null)));
    }

    [Test]
    public void ACancelledWaitNeverStarts()
    {
        wait.Hold("the zone", () => starts++, patience: 5);
        wait.Cancel();
        TickWith(null);
        Assert.That(starts, Is.Zero);
    }
}
