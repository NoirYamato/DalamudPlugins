using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios.Tea;

namespace AnoMech.Tests;

// The wrapper over the run's FakeLocalPlayerInput: a one-shot press, a jump and an auto-attack a test sets, everything else
// the inner fake's.
public class FakePlayerPressesTests
{
    [Test]
    public void APressIsPolledOnceAndThenIsGone()
    {
        var presses = new FakePlayerPresses(new FakeLocalPlayerInput());

        presses.Press();

        Assert.That(new[] { presses.PollActionUsed(), presses.PollActionUsed() }, Is.EqualTo(new[] { true, false }));
    }

    [Test]
    public void AJumpAndAnAutoAttackReadWhatWasSet()
    {
        var presses = new FakePlayerPresses(new FakeLocalPlayerInput()) { IsJumping = true };

        Assert.That((presses.IsJumping, presses.IsAutoAttacking), Is.EqualTo((true, false)));
        presses.IsAutoAttacking = true;
        presses.IsJumping = false;
        Assert.That((presses.IsJumping, presses.IsAutoAttacking), Is.EqualTo((false, true)));
    }

    [Test]
    public void AKeyHeldAndTheActionsBlockAreTheInnerFakes()
    {
        var inner = new FakeLocalPlayerInput();
        var presses = new FakePlayerPresses(inner) { MovementInputActive = true, ActionsBlocked = true };

        Assert.That((inner.MovementInputActive, inner.ActionsBlocked), Is.EqualTo((true, true)));
        inner.MovementInputActive = false;
        Assert.That(presses.MovementInputActive, Is.False);
    }

    [Test]
    public void InstallPutsTheWrapperOverTheInstalledFake()
    {
        var game = FakeGame.Install();

        var presses = FakePlayerPresses.Install();
        presses.MovementInputActive = true;

        Assert.That(Natives.PlayerInput, Is.SameAs(presses));
        Assert.That(game.PlayerInput.MovementInputActive, Is.True);
    }

    [Test]
    public void SteeringThroughItWalksThePlayerOnTheNextFrame()
    {
        var game = FakeGame.Install();
        var presses = FakePlayerPresses.Install();
        var from = game.BattleCharas.Player.Position;

        presses.Steer(new Vector2(1f, 0f), 6f);
        game.Frame(0.5f, _ => { });

        Assert.That(game.BattleCharas.Player.Position.X - from.X, Is.EqualTo(3f).Within(0.001f));
    }

    // Installed at 0.0; a press at 1.0 is sampled that frame and drained by the next; an auto-attack held from 2.0 to 2.5
    // makes the player acting, not moving. Each is read on the frame after it was sampled.
    [Test]
    public void APressMovesThePlayerOnItsFramesSampleAndAnAutoAttackOnlyActs()
    {
        FakePlayerPresses? presses = null;
        var read = new List<(string What, bool Moving, bool Acting)>();
        var frame = ScenarioRun.FrameSeconds;
        var run = TimelineRun.Execute(world =>
        {
            void Read(string what) => read.Add((what, world.Party.Player!.IsMoving, world.Party.Player!.IsActing));
            world.Events.Add(0f, () => presses = FakePlayerPresses.Install());
            world.Events.Add(1f, () => presses!.Press());
            world.Events.Add(1f + frame, () => Read("the frame after the press"));
            world.Events.Add(1f + 3 * frame, () => Read("a frame later"));
            world.Events.Add(2f, () => presses!.IsAutoAttacking = true);
            world.Events.Add(2.2f, () => Read("auto-attacking"));
            world.Events.Add(2.5f, () => presses!.IsAutoAttacking = false);
            world.Events.Add(2.7f, () => Read("stopped"));
        }, new TimelineRunOptions { Phase = TeaZone.P4, HumanPlayer = true });

        Assert.That(run.Passed, run.ToString);
        Assert.That(read, Is.EqualTo(new[]
        {
            ("the frame after the press", true, true),
            ("a frame later", false, false),
            ("auto-attacking", false, true),
            ("stopped", false, false),
        }));
    }
}
