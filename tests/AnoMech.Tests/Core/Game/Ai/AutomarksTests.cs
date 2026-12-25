using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AutomarksTests
{
    private static readonly (PartyRole, Sign)[] BindsThenAttacks =
        [(MeleeDpsA, Sign.Bind1), (MainTank, Sign.Bind2), (OffTank, Sign.Attack1), (RegenHealer, Sign.Attack2)];

    private static readonly (PartyRole, Sign)[] TheSameSignsMovedRound =
        [(MainTank, Sign.Bind1), (OffTank, Sign.Bind2), (RegenHealer, Sign.Attack1), (MeleeDpsA, Sign.Attack2)];

    private static SignLog Play(Action<Automarks> signs, Action<SimWorld>? more = null)
    {
        IReadOnlyDictionary<string, PartyRole> seats = new Dictionary<string, PartyRole>();
        var run = TimelineRun.Execute(world =>
        {
            signs(new Automarks(world));
            more?.Invoke(world);
            world.Events.Add(0f, () => seats = SignLog.SeatsOf(world));
            world.Events.Add(12f, () => { });
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        return SignLog.Read(run.Rows, seats);
    }

    [Test]
    public void SignsGoUpOneByOneInTheOrderHanded()
    {
        var placed = Play(signs => signs.GoUp(2f, () => BindsThenAttacks)).Placements();

        Assert.Multiple(() =>
        {
            Assert.That(placed.Select(p => (p.Seat, p.Sign)), Is.EqualTo(BindsThenAttacks));
            Assert.That(placed[0].At, Is.InRange(2f, 2.4f));
            Assert.That(placed.Zip(placed.Skip(1), (a, b) => b.At - a.At), Has.All.InRange(0.08f, 0.4f));
        });
    }

    [Test]
    public void SignsComeOffTogether()
    {
        var log = Play(signs =>
        {
            signs.GoUp(2f, () => BindsThenAttacks);
            signs.ComeOff(8f);
        });

        Assert.That(log.Up(7.9f), Has.Count.EqualTo(4));
        Assert.That(log.Up(8.1f), Is.Empty);
    }

    // The client keeps each sign's holder, so one given another sign must lose its first or it would carry both.
    [Test]
    public void ASecondSetLeavesNobodyWithTwoSigns()
    {
        var log = Play(signs =>
        {
            signs.GoUp(2f, () => BindsThenAttacks);
            signs.GoUp(6f, () => TheSameSignsMovedRound);
        });

        Assert.Multiple(() =>
        {
            for (var at = 2f; at < 10f; at += 0.05f)
                Assert.That(log.Up(at).Values, Is.Unique, $"at {at:F2}");
            Assert.That(log.Up(9f).Select(s => (s.Value, s.Key)), Is.EquivalentTo(TheSameSignsMovedRound));
        });
    }

    [Test]
    public void TheDeadGetNoSign()
    {
        var log = Play(signs => signs.GoUp(2f, () => BindsThenAttacks), world => world.Events.Add(1f, () => world.Party.Get(OffTank)!.Die(SimCharacterDeathExtensions.Environment)));

        Assert.That(log.Up(9f).Keys, Is.EquivalentTo(new[] { Sign.Bind1, Sign.Bind2, Sign.Attack2 }));
    }

    // Signs mustn't move what else the run rolls.
    [Test]
    public void SignsRollOnAStreamOfTheirOwn()
    {
        int Next(bool withSigns)
        {
            var rolled = 0;
            var run = TimelineRun.Execute(world =>
            {
                if (withSigns) new Automarks(world).GoUp(2f, () => BindsThenAttacks);
                world.Events.Add(9f, () => rolled = world.Rng.NextInt(1_000_000));
            }, new TimelineRunOptions { Seed = 7 });
            Assert.That(run.Passed, run.ToString);
            return rolled;
        }

        Assert.That(Next(withSigns: true), Is.EqualTo(Next(withSigns: false)));
    }
}
