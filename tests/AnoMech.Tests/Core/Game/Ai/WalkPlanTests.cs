using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;

namespace AnoMech.Tests;

public class WalkPlanTests
{
    private const float Reach = 20f, Frame = 0.05f;

    private static readonly CircleArena Round = new(Reach);

    [SetUp]
    public void InstallGame() => FakeGame.Install();

    private static WalkPlan Plan(IReadOnlyList<Danger> dangers, float start = 0f, Func<Vector2, float>? wish = null, Func<Vector2, float>? rather = null)
        => new(dangers, Round, Reach, start, wish ?? (spot => spot.Length()), rather);

    // A bot that asks again and again, and where it is as each danger goes off.
    private static List<Vector2> Walked(WalkPlan plan, Vector2 from, IEnumerable<Danger> dangers, float until)
    {
        var at = from;
        var stood = new List<Vector2>();
        var left = dangers.OrderBy(danger => danger.At).ToList();
        for (var now = 0f; now < until; now += Frame)
        {
            for (; left.Count > 0 && left[0].At <= now; left.RemoveAt(0))
            {
                Assert.That(left[0].Distance(at), Is.GreaterThan(0f), $"at {at} as the one at {left[0].At} goes off");
                stood.Add(at);
            }
            var to = plan.Toward(at, now);
            var far = Vector2.Distance(at, to);
            at = far <= AiManager.RunSpeed * Frame ? to : at + (to - at) * (AiManager.RunSpeed * Frame / far);
            Assert.That(at.Length(), Is.LessThan(Reach), $"over the edge at {now}");
        }
        return stood;
    }

    [Test]
    public void WithNothingToComeItGoesWhereItIsWished()
        => Assert.That(Vector2.Distance(Plan([]).Toward(new(0.4f, 0.3f), 0f), Vector2.Zero), Is.LessThan(0.7f));

    [Test]
    public void ItLeavesACircleInTimeAndComesBackAfterIt()
    {
        var circle = Danger.Circle(3f, Vector2.Zero, 9f);
        var plan = Plan([circle]);
        var stood = Walked(plan, Vector2.Zero, [circle], 3.1f);

        Assert.That(stood[0].Length(), Is.InRange(9.3f, 11.5f));
        Assert.That(plan.Toward(stood[0], 3.1f).Length(), Is.LessThan(1f));
    }

    // Outside the first is inside the second, so it waits at the line between them and steps over as the first goes off.
    [Test]
    public void ItStepsIntoWhatHasGoneOffToLeaveWhatIsToCome()
    {
        Danger[] both = [Danger.Circle(3f, Vector2.Zero, 10f), new(4f, spot => 10f - spot.Length())];
        var stood = Walked(Plan(both), new(2f, 0f), both, 4.1f);

        Assert.That(stood[0].Length(), Is.GreaterThan(10f));
        Assert.That(stood[1].Length(), Is.LessThan(10f));
    }

    // Lanes sweep the floor from the west to the east faster than anyone runs, so it has to be in the first ones' wake.
    [Test]
    public void ItWaitsBesideTheFirstOfASweepToRunInBehindIt([Values(-12f, 0f, 12f)] float x)
    {
        var lanes = Enumerable.Range(0, 5).Select(lane => Danger.Lane(3f + lane, new Placement(new Vector3(-16f + lane * 8f, 0f, 0f), 0f), 8.4f)).ToArray();
        Walked(Plan(lanes), new(x, 3f), lanes, 7.2f);
    }

    [Test]
    public void ALaneLiesAlongItsPlacementsFacing()
    {
        var lane = Danger.Lane(1f, new Placement(new Vector3(20f, 0f, 0f), -MathF.PI / 2f), 6f);
        Assert.That((lane.Distance(new(-15f, 0f)), lane.Distance(new(3f, 5f))), Is.EqualTo((-3f, 2f)).Within(0.01f));
    }

    // What each second costs keeps it off the rim until it has to go there.
    [Test]
    public void ItRatherWaitsWhereItsSecondsCostNothing()
    {
        Danger[] late = [Danger.Circle(8f, Vector2.Zero, 14f)];
        float Rim(Vector2 spot) => MathF.Max(0f, spot.Length() - 12f) * 4f;
        var plan = Plan(late, wish: _ => 0f, rather: Rim);
        Vector2 at = new(17f, 0f), inside = at;
        for (var now = 0f; now < 4f; now += Frame) inside = MovedOn(inside, plan.Toward(inside, now));

        Assert.That(inside.Length(), Is.LessThan(13f));
        Walked(plan, at, late, 8.1f);

        static Vector2 MovedOn(Vector2 from, Vector2 to)
            => Vector2.Distance(from, to) <= AiManager.RunSpeed * Frame ? to : from + Vector2.Normalize(to - from) * AiManager.RunSpeed * Frame;
    }

    // Two plans of different floors measure one danger each for itself.
    [Test]
    public void ADangerServesOnePlanAfterAnother()
    {
        var circle = Danger.Circle(3f, new(6f, 0f), 5f);
        Walked(Plan([circle]), new(6f, 0f), [circle], 3.1f);
        Walked(new WalkPlan([circle], new CircleArena(12f), 12f, 0f, spot => spot.Length()), new(6f, 0f), [circle], 3.1f);
        Walked(Plan([circle], start: 0f), new(4f, 1f), [circle], 3.1f);
    }
}
