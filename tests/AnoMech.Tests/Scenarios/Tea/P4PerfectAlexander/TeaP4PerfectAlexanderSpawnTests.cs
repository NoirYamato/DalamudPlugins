using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// Perfect Alexander on his own, the piece without a scenario, ticked as the scenario ticks it: everyone 12 y south of
// him from 0.1 unless a test puts a seat elsewhere.
public class TeaP4PerfectAlexanderSpawnTests
{
    private const float North = MathF.PI;
    private const float East = MathF.PI / 2f;
    private const float South = 0f;

    [Test]
    public void HeSpawnsInTheMiddleFacingNorthUntargetableAndUnlisted()
    {
        Seen? seen = null;
        var hitbox = float.NaN;
        var run = Alone(targetable: false, (world, fight) => world.Events.Add(0.5f, () =>
        {
            seen = See(fight);
            hitbox = fight.Alexander.Enemy!.HitboxRadius;
        }));

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen, Is.EqualTo(new Seen(Vector3.Zero, North, Targetable: false, Listed: false, Target: null)));
            Assert.That(run.Spawned(P4ActorId.PerfectAlexanderBase), Has.Count.EqualTo(1));
            Assert.That(hitbox, Is.EqualTo(P4Geometry.AlexandersHitbox).Within(0.01f), "his hitbox");
        });
    }

    [Test]
    public void HeSpawnsTargetableAndListedAtALaterStart()
    {
        Seen? seen = null;
        var run = Alone(targetable: true, (world, fight) => world.Events.Add(0.5f, () => seen = See(fight)));

        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.EqualTo(new Seen(Vector3.Zero, North, Targetable: true, Listed: true, Target: null)));
    }

    // He turns targetable at 2.0, the main tank 10 y north of him.
    [Test]
    public void TurnsTargetableListsHimAndGivesHimTheMainTank()
    {
        Seen? before = null, after = null;
        var run = Alone(targetable: false, (world, fight) =>
        {
            world.Events.Add(0.2f, () => TimelineRun.Place(world, MainTank, 0f, -10f));
            fight.TurnsTargetable(2f);
            world.Events.Add(1.9f, () => before = See(fight));
            world.Events.Add(2.1f, () => after = See(fight));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo(new Seen(Vector3.Zero, North, Targetable: false, Listed: false, Target: null)));
            Assert.That(after, Is.EqualTo(new Seen(Vector3.Zero, North, Targetable: true, Listed: true, Target: MainTank)));
        });
    }

    // The player a human off tank, 10 y east of him. Its Provoke at 1.0 finds him untargetable; he turns targetable at
    // 2.0 on the main tank, and its Provoke at 3.0 takes hold 0.38 s after the press.
    [Test]
    public void AProvokeIsHeardOnceHeIsTargetable()
    {
        var targets = new List<PartyRole?>();
        var run = Alone(targetable: false, (world, fight) =>
        {
            world.Events.Add(0.2f, () =>
            {
                TimelineRun.Place(world, MainTank, 0f, -10f);
                TimelineRun.Place(world, OffTank, 10f, 0f);
            });
            world.Events.Add(1f, () => Provoke(fight));
            fight.TurnsTargetable(2f);
            world.Events.Add(2.5f, () => targets.Add(See(fight).Target));
            world.Events.Add(3f, () => Provoke(fight));
            foreach (var at in new[] { 3f + P4Duration.ProvokeTakesHold - 0.08f, 3f + P4Duration.ProvokeTakesHold + 0.08f })
                world.Events.Add(at, () => targets.Add(See(fight).Target));
        }, human: OffTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new PartyRole?[] { MainTank, MainTank, OffTank }), "the press before he could be targeted is none");
    }

    // The main tank 19 y east of him from 0.5, then 19 y south from 5.0: he turns to it and never walks.
    [Test]
    public void HeNeverWalksAfterATarget()
    {
        Seen? east = null, south = null;
        var run = Alone(targetable: true, (world, fight) =>
        {
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MainTank, 19f, 0f);
                fight.TakeTarget(MainTank);
            });
            world.Events.Add(4.9f, () => east = See(fight));
            world.Events.Add(5f, () => TimelineRun.Place(world, MainTank, 0f, 19f));
            world.Events.Add(10.5f, () => south = See(fight));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(east!.Position, Is.EqualTo(Vector3.Zero));
            Assert.That(east.Rotation, Is.EqualTo(East).Within(0.02f), "turned to his target");
            Assert.That(south!.Position, Is.EqualTo(Vector3.Zero));
            Assert.That(south.Rotation, Is.EqualTo(South).Within(0.02f));
        });
    }

    // H2 dies at 0.2; Enigma Codex goes out at 0.5 and is read at 3.0.
    [Test]
    public void EnigmaCodexGoesOnEveryLivingSeatWithNoTimer()
    {
        var codex = new Dictionary<PartyRole, (ushort StatusId, ushort Stacks, float RemainingTime)[]>();
        var run = Alone(targetable: false, (world, fight) =>
        {
            world.Events.Add(0.2f, () => world.Party.Get(ShieldHealer)!.Die(SimCharacterDeathExtensions.Environment, "the test"));
            world.Events.Add(0.5f, fight.EnigmaCodex);
            world.Events.Add(3f, () =>
            {
                foreach (var role in PerRole.All)
                    codex[role] = world.Party.Get(role)!.ActiveStatusSnapshot.Where(status => status.StatusId == TeaConstants.StatusId.EnigmaCodex).ToArray();
            });
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { ShieldHealer }), run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All.Where(role => role != ShieldHealer))
                Assert.That(codex[role].Select(status => status.RemainingTime), Is.EqualTo(new[] { 0f }), role.ToString());
            Assert.That(codex[ShieldHealer], Is.Empty, "not on the dead");
        });
    }

    // The run's timeline ends at 1.0; the human off tank's Provoke at 2.0 takes no hold.
    [Test]
    public void NothingIsDecidedOnceOver()
    {
        (bool Played, PartyRole? Target) before = default, after = default;
        var run = Alone(targetable: true, (world, fight) =>
        {
            world.Events.Add(0.5f, () => fight.TakeTarget(MainTank));
            fight.EndsHere(1f);
            world.Events.Add(0.9f, () => before = (fight.Played, See(fight).Target));
            world.Events.Add(2f, () => Provoke(fight));
            world.Events.Add(3f, () => after = (fight.Played, See(fight).Target));
        }, human: OffTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(before, Is.EqualTo((true, (PartyRole?)MainTank)));
        Assert.That(after, Is.EqualTo((false, (PartyRole?)MainTank)));
    }

    private sealed record Seen(Vector3 Position, float Rotation, bool Targetable, bool Listed, PartyRole? Target);

    private static Seen See(TeaP4PerfectAlexander fight)
    {
        var enemy = fight.Alexander.Enemy!;
        return new Seen(enemy.Position, enemy.Rotation, enemy.Targetable, enemy.InEnemyList, (fight.Alexander.Target as ISimPartyMember)?.Role);
    }

    private static void Provoke(TeaP4PerfectAlexander fight)
        => ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.Provoke,
            (ulong)fight.Alexander.Enemy!.GameObjectId));

    // Spawned as the run starts, as the scenario spawns him; the trailing event keeps the run going to 11.0.
    private static TimelineRunResult Alone(bool targetable, Action<SimWorld, TeaP4PerfectAlexander> schedule, PartyRole? human = null)
    {
        TeaP4PerfectAlexander? piece = null;
        TeaPresses? presses = null;
        var run = TimelineRun.Execute(world =>
        {
            presses = new TeaPresses(world);
            var fight = piece = new TeaP4PerfectAlexander(world, presses);
            fight.Spawn(targetable);
            world.Events.Add(0.1f, () => TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => new Vector2(0f, 12f))));
            schedule(world, fight);
            world.Events.Add(11f, () => { });
        }, new TimelineRunOptions
        {
            Phase = TeaZone.P4,
            HumanPlayer = human is not null,
            PlayerRole = human ?? MainTank,
            Tick = () => piece?.Tick(),
        });
        presses?.Dispose();
        return run;
    }
}
