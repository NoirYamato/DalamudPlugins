using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Top.P2OmegaMF;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// How the bots play their rotation at a boss: when, from where, facing where, and what makes them stop. FRU's level 100 party,
// the player in the main tank's seat.
public class BotAttacksTests
{
    private const uint Boss = TeaP1Constants.P1BNpcBaseId.LivingLiquid;
    private const uint Ability = 4;
    private const float Frame = TimelineRun.FrameLate;

    // The seats' jobs.
    private const PartyRole Paladin = OffTank, WhiteMage = RegenHealer, Scholar = ShieldHealer, Dragoon = MeleeDpsA, Monk = MeleeDpsB,
        Bard = PhysRangedDps, BlackMage = CasterDps;
    private static readonly PartyRole[] Casters = [WhiteMage, Scholar, BlackMage];
    private static readonly PartyRole[] Bots = [Paladin, WhiteMage, Scholar, Dragoon, Monk, Bard, BlackMage];

    private const uint ThrownByPaladins = 24, ThrownByDragoons = 90, ThrownByScholars = 17870;

    private sealed record Shown(float Time, PartyRole Bot, string Kind, uint Action, string Target, float Rotation, Vector3 At)
    {
        public bool IsRound => Kind == "ability" && Natives.Data.Action(Action)!.ActionCategory != Ability;
        public bool IsWeave => Kind == "ability" && Natives.Data.Action(Action)!.ActionCategory == Ability;
    }

    private sealed record Played(TimelineRunResult Run)
    {
        private static readonly Dictionary<string, PartyRole> Seats = Enum.GetValues<PartyRole>().ToDictionary(role => PartyPresets.Standard[(int)role].Name);

        public List<Shown> All { get; } = Run.Rows
            .Where(row => row["kind"] is "cast" or "ability" || row["kind"] == "ac" && row["id"] == "0xF")
            .Where(row => Seats.ContainsKey(row["actor_name"]))
            .Select(row => new Shown(Number(row["t"]), Seats[row["actor_name"]], row["kind"] == "ac" ? "dropped" : row["kind"],
                row["kind"] == "ac" ? 0 : uint.Parse(row["id"]), row["target_name"], row.TryGetValue("rot", out var rot) ? Number(rot) : float.NaN,
                row.ContainsKey("x") ? new Vector3(Number(row["x"]) - Run.Origin.X, 0f, Number(row["z"]) - Run.Origin.Z) : default)).ToList();

        public List<Shown> Of(PartyRole bot) => All.Where(shown => shown.Bot == bot).ToList();
        public List<Shown> Between(float from, float to) => All.Where(shown => shown.Time > from && shown.Time < to).ToList();

        private static float Number(string value) => float.Parse(value, CultureInfo.InvariantCulture);
    }

    // `timeline` over a boss at the centre that everyone stands 4 y from, close enough for all.
    private static Played Play(Action<SimWorld, SimEnemy> timeline, float seconds = 20f, bool targetable = true, IPhase? phase = null, TimelineRunOptions? options = null)
        => new(TimelineRun.Execute(world =>
        {
            var boss = world.SpawnEnemy(new EnemySpawnConfig(Boss, Targetable: targetable))!;
            foreach (var member in world.Party.AllMembers()) member.SetPosition(new Vector3(0f, 0f, 4f));
            world.Events.Add(seconds, () => { });
            timeline(world, boss);
        }, (options ?? new TimelineRunOptions()) with { Phase = phase ?? FruZone.P1, Configure = options?.Configure ?? (config => config.BotRotations = true) }));

    private static SimPartyNpc Bot(SimWorld world, PartyRole role) => (SimPartyNpc)world.Party.Get(role)!;

    // ── The rhythm ──────────────────────────────────────────────────────

    [Test]
    public void EveryBotKeepsItsGlobalCooldownRollingOnABossThatStandsStill()
    {
        var played = Play((_, _) => { }, seconds: 60f);

        Assert.Multiple(() =>
        {
            Assert.That(played.Run.Warnings, Is.Empty);
            foreach (var bot in Bots)
            {
                // A cast's effect comes at its end, so rounds are timed from where each began.
                var began = new List<float>();
                var casting = false;
                foreach (var shown in played.Of(bot).Where(shown => shown.Kind == "cast" || shown.IsRound))
                {
                    if (!casting) began.Add(shown.Time);
                    casting = shown.Kind == "cast";
                }
                var apart = began.Zip(began.Skip(1), (one, next) => next - one).ToList();
                Assert.That(began[0], Is.LessThan(1.5f), $"{bot} starts");
                Assert.That(apart, Has.All.InRange(1.9f, 3.3f), $"{bot}");
                Assert.That(apart.Average(), Is.InRange(1.9f, 2.65f), $"{bot}");
            }
        });
    }

    [Test]
    public void NoTwoActionsOfABotOverlap()
    {
        var played = Play((_, _) => { }, seconds: 60f);

        foreach (var bot in Bots)
        {
            var actions = played.Of(bot).Where(shown => shown.Kind == "ability").ToList();
            Assert.That(actions.Any(shown => shown.IsWeave), Is.True, $"{bot}");
            foreach (var (one, next) in actions.Zip(actions.Skip(1)))
                Assert.That(next.Time - one.Time, Is.GreaterThan(one.IsWeave || !Casts(played, one) ? 0.59f : 0.09f), $"{bot}: {one} then {next}");
        }
    }

    private static bool Casts(Played played, Shown ability)
        => played.Of(ability.Bot).LastOrDefault(shown => shown.Kind == "cast" && shown.Time < ability.Time) is { } cast && cast.Action == ability.Action;

    [Test]
    public void TwoRunsOfASeedAreTheSame()
    {
        var first = Play((_, _) => { }).All;
        Assert.That(Play((_, _) => { }).All, Is.EqualTo(first));
    }

    // Eight bots pressing on the same frame would look like one.
    [Test]
    public void TheBotsDontPressTogether()
        => Assert.That(Play((_, _) => { }).All.GroupBy(shown => shown.Bot).Select(shown => shown.First().Time).Distinct().Count(), Is.GreaterThan(4));

    // Some while a caster casts, some between two casts.
    private static readonly float[] Moments = [4.6f, 5.1f, 5.6f, 6.1f, 10.3f, 10.8f, 11.3f];

    private static bool IsCasting(Played played, PartyRole bot, float at)
        => played.Of(bot).LastOrDefault(shown => shown.Time < at - Frame) is { Kind: "cast" };

    // ── The target ──────────────────────────────────────────────────────

    [Test]
    public void NobodyAttacksWhatCantBeTargeted()
    {
        var played = Play((world, boss) =>
        {
            world.Events.Add(5f, () => boss.SetTargetable(true));
            world.Events.Add(10f, () => boss.SetTargetable(false));
        }, targetable: false);

        Assert.That(played.Between(0f, 5f), Is.Empty);
        Assert.That(played.Between(5f, 10f).Select(shown => shown.Bot).Distinct(), Is.EquivalentTo(Bots));
        Assert.That(played.Between(10f + Frame, 30f), Is.Empty);
    }

    // The bars that run as the boss goes come down with it, which the client doesn't do by itself.
    [Test]
    public void ABarComesDownAsItsTargetGoes()
    {
        var came = 0;
        foreach (var at in Moments)
        {
            var played = Play((world, boss) => world.Events.Add(at, () => boss.SetTargetable(false)));
            foreach (var bot in Casters.Where(bot => IsCasting(played, bot, at)))
            {
                came++;
                Assert.That(played.Of(bot)[^1].Kind, Is.EqualTo("dropped"), $"{bot}");
                Assert.That(played.Of(bot)[^1].Time, Is.EqualTo(at).Within(Frame), $"{bot}");
            }
        }
        Assert.That(came, Is.GreaterThan(2));
    }

    [Test]
    public void OutOfReachAMeleeThrowsWhatItHasAndAMonkWaits()
    {
        var played = Play((world, _) =>
        {
            foreach (var bot in Bots) Bot(world, bot).SetPosition(new Vector3(0f, 0f, 15f));
        });

        Assert.Multiple(() =>
        {
            Assert.That(played.Of(Paladin).Where(shown => shown.IsRound).Select(shown => shown.Action).Distinct(), Is.EqualTo(new[] { ThrownByPaladins }));
            Assert.That(played.Of(Dragoon).Where(shown => shown.IsRound).Select(shown => shown.Action).Distinct(), Is.EqualTo(new[] { ThrownByDragoons }));
            Assert.That(played.Of(Monk), Is.Empty);
            Assert.That(played.Of(Bard).Count(shown => shown.IsRound), Is.GreaterThan(6));
            Assert.That(played.Of(WhiteMage).Count(shown => shown.IsRound), Is.GreaterThan(6));
        });
    }

    [Test]
    public void AcrossTheRoomNobodyAttacks()
        => Assert.That(Play((world, boss) => boss.SetPosition(new Vector3(0f, 0f, -45f))).All, Is.Empty);

    // Back after what the burst stands on has run out, the warrior builds up again.
    [Test]
    public void AfterALongBreakTheRestOfABurstIsLeftOut()
    {
        const uint heavySwing = 31, innerRelease = 7389, fellCleave = 3549;
        var played = Play((world, boss) =>
        {
            world.Events.Add(7f, () => boss.SetTargetable(false));
            world.Events.Add(30f, () => boss.SetTargetable(true));
        }, seconds: 50f, options: new TimelineRunOptions { PlayerRole = OffTank });

        var warrior = played.Of(MainTank);
        Assert.That(warrior.Any(shown => shown.Action == innerRelease && shown.Time < 7f), Is.True);
        Assert.That(warrior.First(shown => shown.Time > 30f).Action, Is.EqualTo(heavySwing));
        Assert.That(warrior.Count(shown => shown.Time > 30f && shown.Action == fellCleave), Is.LessThanOrEqualTo(1));
    }

    // Of two bosses each keeps the one it is on until it has to leave it.
    [Test]
    public void ABotStaysOnItsTargetWhileItReachesIt()
    {
        SimEnemy? other = null;
        var played = Play((world, boss) =>
        {
            other = world.SpawnEnemy(new EnemySpawnConfig(TeaP1Constants.P1BNpcBaseId.LiquidHand, Targetable: true, Placement: new Placement(new Vector3(0f, 0f, 12f), 0f)));
            world.Events.Add(8f, () => Bot(world, Monk).SetPosition(new Vector3(0f, 0f, 5.5f)));
            world.Events.Add(12f, () => Bot(world, Monk).SetPosition(new Vector3(0f, 0f, 15f)));
        });

        var hit = played.Of(Monk).Where(shown => shown.IsRound && shown.Target != PartyPresets.Standard[(int)Monk].Name).ToList();
        Assert.That(hit.Where(shown => shown.Time < 12f).Select(shown => shown.Target).Distinct().Count(), Is.EqualTo(1));
        Assert.That(hit.Where(shown => shown.Time > 12f + Frame).Select(shown => shown.Target).Distinct(), Has.Exactly(1).Not.EqualTo(hit[0].Target));
        Assert.That(other, Is.Not.Null);
    }

    // ── On the move ─────────────────────────────────────────────────────

    [Test]
    public void AWalkEndsACastAndOnlyInstantsGoOutDuringIt()
    {
        var ended = 0;
        foreach (var from in Moments)
        {
            var played = Play((world, _) =>
            {
                for (var i = 0; i < 6; i++)
                {
                    var side = i % 2 == 0 ? 12f : -12f;
                    world.Events.Add(from + 2f * i, () =>
                    {
                        foreach (var bot in Casters) Bot(world, bot).MoveTo(new Vector3(side, 0f, 4f), 6f);
                    });
                }
            }, seconds: 16f);

            foreach (var bot in Casters)
            {
                Assert.That(played.Of(bot).Where(shown => shown.Kind == "cast" && shown.Time > from + Frame && shown.Time < from + 11.5f), Is.Empty, $"{bot}");
                if (!IsCasting(played, bot, from)) continue;
                ended++;
                Assert.That(played.Of(bot).First(shown => shown.Time > from - 0.001f).Kind, Is.EqualTo("dropped"), $"{bot}");
            }
            Assert.That(played.Of(Scholar).Count(shown => shown.Time > from && shown.Time < from + 11.5f && shown.Action == ThrownByScholars), Is.GreaterThan(2));
        }
        Assert.That(ended, Is.GreaterThan(2));
    }

    // Some strats send a bot again to where it stands: that ends no cast, and nobody looks away for it.
    [Test]
    public void AnOrderToWhereTheyStandChangesNothing()
    {
        List<(PartyRole Bot, float Facing)> before = [], after = [];
        var played = Play((world, _) =>
        {
            foreach (var at in Moments) world.Events.Add(at, () =>
            {
                foreach (var bot in Bots) Bot(world, bot).MoveTo(Bot(world, bot).Position, 6f);
            });
            world.Events.Add(Moments[^1], () => before.AddRange(Bots.Select(bot => (bot, Bot(world, bot).ShownRotation))));
            world.Events.Add(Moments[^1] + 0.05f, () => after.AddRange(Bots.Select(bot => (bot, Bot(world, bot).ShownRotation))));
        });

        Assert.Multiple(() =>
        {
            Assert.That(played.All, Is.EqualTo(Play((_, _) => { }).All));
            Assert.That(before, Has.Count.EqualTo(Bots.Length).And.All.Matches<(PartyRole Bot, float Facing)>(it => MathF.Abs(it.Facing) > 3f));
            Assert.That(after, Is.EqualTo(before));
        });
    }

    // A strat that asks for a Sprint on every frame gets one press, and the Sprint goes on.
    [Test]
    public void ASprintAskedForAgainIsPressedOnce()
    {
        var sprints = 0;
        var played = Play((world, _) =>
        {
            for (var at = 5f; at < 17f; at += 0.05f) world.Events.Add(at, () => Bot(world, Dragoon).UseAction(JobActions.Sprint));
            for (var at = 5.1f; at < 17f; at += 0.05f) world.Events.Add(at, () => sprints += Bot(world, Dragoon).HasStatus(JobActions.SprintStatus) ? 0 : 1);
        });

        Assert.That(played.Of(Dragoon).Count(shown => shown.Action == JobActions.Sprint), Is.EqualTo(1));
        Assert.That(sprints, Is.Zero);
    }

    // Nobody of the party's is seen to finish a cast they walked out of.
    [Test]
    public void ADroppedCastHasNoEffect()
    {
        var played = Play((world, _) =>
        {
            for (var at = 3.1f; at < 40f; at += 3.1f)
            {
                var side = at;
                world.Events.Add(at, () =>
                {
                    foreach (var bot in Casters) Bot(world, bot).MoveTo(new Vector3(MathF.Sin(side) * 5f, 0f, 4f), 6f);
                });
            }
        }, seconds: 40f);

        var dropped = 0;
        foreach (var bot in Casters)
        {
            Shown? cast = null;
            foreach (var shown in played.Of(bot))
            {
                if (shown.Kind == "cast") cast = shown;
                else if (shown.Kind == "dropped")
                {
                    dropped++;
                    var next = played.Of(bot).FirstOrDefault(later => later.Time > shown.Time && later.Kind is "cast" or "ability" && later.Bot == bot && later.Time > shown.Time);
                    Assert.That(cast, Is.Not.Null);
                    Assert.That(next is { Kind: "ability" } && Natives.Data.Action(next.Action)!.CastSeconds > 0f, Is.False, $"{next} after {cast} was dropped");
                    cast = null;
                }
            }
        }
        Assert.That(dropped, Is.GreaterThan(2));
    }

    // ── What comes first ────────────────────────────────────────────────

    // What the strat has a bot use: the bar comes down for it, and nothing else goes out until it is done.
    [Test]
    public void AScriptedPressTakesOver()
    {
        const uint sprint = JobActions.Sprint;
        var pressed = new List<(PartyRole Bot, float At)>();
        var played = Play((world, _) =>
        {
            for (var i = 0; i < 12; i++)
            {
                var at = 4f + 0.93f * i;
                var bot = Casters[i % 3];
                world.Events.Add(at, () =>
                {
                    pressed.Add((bot, world.Events.Elapsed));
                    Bot(world, bot).UseAction(JobActions.Surecast);
                });
            }
        });

        foreach (var (bot, at) in pressed)
        {
            Assert.That(played.Of(bot).Where(shown => shown.Action is not JobActions.Surecast and not sprint && shown.Kind != "dropped"
                                                      && shown.Time > at + 0.001f && shown.Time < at + 0.55f), Is.Empty, $"{bot} at {at}");
            var before = played.Of(bot).Last(shown => shown.Time < at && shown.Kind is "cast" or "ability" && shown.Time < at);
            if (before.Kind == "cast" && at < before.Time + 1f)
                Assert.That(played.Of(bot).Any(shown => shown.Kind == "dropped" && MathF.Abs(shown.Time - at) < Frame), Is.True, $"{bot}'s bar at {at}");
        }
    }

    [Test]
    public void ALimitBreakHoldsTheRotationForAsLongAsItsUser()
    {
        const uint finalHeaven = 202;
        var played = Play((world, boss) => world.Events.Add(5f, () => Bot(world, Monk).UseAction(finalHeaven, boss)));

        Assert.That(played.Of(Monk).Any(shown => shown.Action == finalHeaven), Is.True);
        Assert.That(played.Of(Monk).Where(shown => shown.Action != finalHeaven && shown.Time > 5f + Frame && shown.Time < 5f + LimitBreakLock.Seconds(finalHeaven)), Is.Empty);
        Assert.That(played.Of(Monk).Any(shown => shown.Time > 5f + LimitBreakLock.Seconds(finalHeaven)), Is.True);
    }

    [Test]
    public void TheDeadDontAttackAndTheirBarsComeDown()
    {
        var played = Play((world, _) => world.Events.Add(5f, () =>
        {
            foreach (var bot in Casters) Bot(world, bot).Die(SimCharacterDeathExtensions.Environment, "a test death");
        }));

        Assert.That(played.All.Where(shown => Casters.Contains(shown.Bot) && shown.Kind != "dropped" && shown.Time > 5f + Frame), Is.Empty);
        Assert.That(played.Of(Bard).Any(shown => shown.Time > 6f), Is.True);
        foreach (var bot in Casters)
            if (played.Of(bot).Last(shown => shown.Kind is "cast" or "ability") is { Kind: "cast" })
                Assert.That(played.Of(bot)[^1].Kind, Is.EqualTo("dropped"), $"{bot}");
    }

    // Stunned, asleep, bound hand and foot: whatever the sheet says takes the actions or the controls.
    [TestCase((ushort)149)]
    [TestCase((ushort)4163)]
    public void NobodyAttacksWhileStunned(ushort stun)
    {
        var played = Play((world, _) => world.Events.Add(5f, () =>
        {
            foreach (var bot in Bots) Bot(world, bot).AddStatus(stun, 5f);
        }));

        Assert.That(played.Between(5f + Frame, 10f).Where(shown => shown.Kind != "dropped"), Is.Empty);
        Assert.That(played.Between(10f, 20f).Select(shown => shown.Bot).Distinct(), Is.EquivalentTo(Bots));
    }

    [Test]
    public void NobodyTouchesAnythingUnderPyretic([Values((ushort)639, (ushort)960)] ushort pyretic)
    {
        var played = Play((world, _) => world.Events.Add(5f, () =>
        {
            foreach (var bot in Bots) Bot(world, bot).AddStatus(pyretic, 5f);
        }));

        Assert.That(played.Between(5f + Frame, 10f).Where(shown => shown.Kind != "dropped"), Is.Empty);
        Assert.That(played.Between(10f, 20f).Select(shown => shown.Bot).Distinct(), Is.EquivalentTo(Bots));
    }

    // FRU P1's fetters: held where they stand and free to act.
    [Test]
    public void AHeldDragoonAttacksAndDoesntLeap()
    {
        const float held = 15f;
        uint[] leaps = [92, 16478];
        var played = Play((world, _) => Bot(world, Dragoon).AddStatus(SimOnlyStatus.Rooted, held), seconds: 40f);

        var actions = played.Of(Dragoon).ToList();
        Assert.That(Play((_, _) => { }).Between(0f, held).Select(shown => shown.Action).Intersect(leaps), Is.Not.Empty, "leaps when free");
        Assert.That(actions.Where(shown => shown.Time < held).Select(shown => shown.Action).Intersect(leaps), Is.Empty);
        Assert.That(actions.Count(shown => shown.Time < held && shown.IsRound), Is.GreaterThan(4));
        Assert.That(actions.Where(shown => shown.Time > held).Select(shown => shown.Action).Intersect(leaps), Is.Not.Empty);
    }

    [Test]
    public void AHealerThatWouldShackleTheOthersOnlyAttacks()
    {
        const ushort shackledHealing = 4564;
        var played = Play((world, _) =>
        {
            foreach (var bot in Bots) Bot(world, bot).AddStatus(shackledHealing, 0f);
        }, seconds: 120f);

        var spells = played.All.Where(shown => shown is { Kind: "ability", Bot: WhiteMage or Scholar }).Where(shown => shown.IsRound).ToList();
        Assert.That(spells.Where(shown => Natives.Data.Action(shown.Action)!.CanTargetSelf), Is.Empty);
        Assert.That(spells, Has.Count.GreaterThan(80));
    }

    [Test]
    public void AHoldKeepsEveryoneStill()
    {
        var played = Play((world, _) => world.Events.Add(5f, () => world.BotAttacks.HoldFire(4f)));

        Assert.That(played.Between(5f + Frame, 9f).Where(shown => shown.Kind != "dropped"), Is.Empty);
        Assert.That(played.Between(9f, 20f).Select(shown => shown.Bot).Distinct(), Is.EquivalentTo(Bots));
    }

    [Test]
    public void WhoeverIsSparedIsLeftAlone()
    {
        var played = Play((world, boss) => world.BotAttacks.Spares = (bot, enemy) => enemy == boss && bot.Role == Dragoon);

        Assert.That(played.Of(Dragoon), Is.Empty);
        Assert.That(played.All.Select(shown => shown.Bot).Distinct(), Is.EquivalentTo(Bots.Except([Dragoon])));
    }

    [Test]
    public void AnInvincibleBossIsLeftAlone([Values(671, 775)] int invincibility)
    {
        var played = Play((world, boss) =>
        {
            world.Events.Add(5f, () => boss.AddStatus((ushort)invincibility));
            world.Events.Add(12f, () => boss.RemoveStatus((ushort)invincibility));
        });

        Assert.That(played.Between(5f + Frame, 12f).Where(shown => shown.Kind != "dropped"), Is.Empty);
        Assert.That(played.Between(12f, 20f).Select(shown => shown.Bot).Distinct(), Is.EquivalentTo(Bots));
    }

    // The add stands 12 y from everyone: in a spell's reach, not in a sword's.
    [Test]
    public void WhoeverReachesWhatComesFirstHitsThatAndTheOthersKeepToTheBoss()
    {
        var addsId = "";
        var played = Play((world, _) =>
        {
            var add = world.SpawnEnemy(new EnemySpawnConfig(TeaP1Constants.P1BNpcBaseId.JagdDoll, Targetable: true, Placement: new Placement(new Vector3(0f, 0f, 16f), 0f)))!;
            addsId = add.EntityId.ToString("X8");
            world.BotAttacks.First = enemy => enemy == add;
        });

        var hits = played.Run.Rows.Where(row => row["kind"] == "ability" && row["target"].StartsWith('4')).ToLookup(row => row["target"] == addsId, row => row["actor_name"]);
        PartyRole[] ranged = [WhiteMage, Scholar, Bard, BlackMage];
        Assert.That(hits[true].Distinct(), Is.EquivalentTo(ranged.Select(role => PartyPresets.Standard[(int)role].Name)));
        Assert.That(hits[false].Distinct(), Is.EquivalentTo(Bots.Except(ranged).Select(role => PartyPresets.Standard[(int)role].Name)));
    }

    // ── Facing ──────────────────────────────────────────────────────────

    // The model turns to the boss; the sim's own rotation, which gazes and cones read, doesn't.
    [Test]
    public void ABotFacesItsTargetForShowOnly()
    {
        const float turned = 1.2f;
        var rotations = new List<float>();
        SimWorld? of = null;
        var played = Play((world, _) =>
        {
            of = world;
            Bot(world, Bard).SetRotation(turned);
        }, options: new TimelineRunOptions { EachFrame = _ => rotations.Add(Bot(of!, Bard).Rotation) });

        Assert.That(rotations.Distinct(), Is.EqualTo(new[] { turned }));
        var toTheBoss = played.Of(Bard).Where(shown => shown.IsRound && shown.Target != "").ToList();
        Assert.That(toTheBoss.Select(shown => MathF.Abs(MathF.IEEERemainder(shown.Rotation - MathF.PI, MathF.Tau))), Has.All.LessThan(0.05f));
        var turns = played.Run.Rows.Where(row => row["kind"] == "move" && row["actor_name"] == PartyPresets.Standard[(int)Bard].Name).ToList();
        Assert.That(turns, Is.Not.Empty);
        Assert.That(MathF.Abs(MathF.IEEERemainder(float.Parse(turns[^1]["rot"], CultureInfo.InvariantCulture) - MathF.PI, MathF.Tau)), Is.LessThan(0.05f));
    }

    // Looking away from a gaze, a bot stays turned, and hits nothing behind its back.
    [Test]
    public void ABotItsStratHasTurnedAwayStaysTurnedAndHoldsItsFire()
    {
        var shownFacing = new List<(float Time, float Rotation)>();
        SimWorld? of = null;
        var played = Play((world, _) =>
        {
            of = world;
            world.Events.Add(5f, () => Bot(world, Bard).TurnTo(0f));
            world.Events.Add(10f, () => Bot(world, Bard).MoveTo(new Vector3(3f, 0f, 4f), 6f));
        }, options: new TimelineRunOptions { EachFrame = _ => shownFacing.Add((of!.Events.Elapsed, Bot(of!, Bard).ShownRotation)) });

        Assert.That(shownFacing.Where(facing => facing.Time is > 5.1f and < 9.9f).Select(facing => facing.Rotation).Distinct(), Is.EqualTo(new[] { 0f }));
        Assert.That(played.Of(Bard).Where(shown => shown.Time is > 5f + Frame and < 10f), Is.Empty);
        Assert.That(played.Of(Bard).Any(shown => shown.Time > 10f), Is.True);
        Assert.That(MathF.Abs(shownFacing[^1].Rotation), Is.GreaterThan(2f));
    }

    // ── The run ─────────────────────────────────────────────────────────

    [Test]
    public void SwitchedOffTheyDoNothingAndOnAgainTheyGoOn()
    {
        Configuration? config = null;
        var played = Play((world, _) =>
        {
            world.Events.Add(5f, () => config!.BotRotations = false);
            world.Events.Add(10f, () => config!.BotRotations = true);
        }, options: new TimelineRunOptions { Configure = its => (config = its).BotRotations = true });

        Assert.That(played.Between(0f, 5f), Is.Not.Empty);
        Assert.That(played.Between(5f + Frame, 10f), Is.Empty);
        Assert.That(played.Between(10f, 20f).Select(shown => shown.Bot).Distinct(), Is.EquivalentTo(Bots));
    }

    // The run counts as done a moment after its last event; the bots go on no longer than that.
    [Test]
    public void TheyStopAsTheRunIsDone()
    {
        using var run = new PracticeRun(world => world.SpawnEnemy(new EnemySpawnConfig(Boss, Targetable: true)), phase: FruZone.P1);
        Plugin.Config.BotRotations = true;
        run.Game.StartScenario(run.Params(MainTank));
        run.StartInZone(run.Params(MainTank));
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        var rows = run.Fake.Timeline.Rows.Count(row => row["kind"] is "cast" or "ability");
        run.For(10f);
        Assert.That(run.Fake.Timeline.Rows.Count(row => row["kind"] is "cast" or "ability"), Is.EqualTo(rows));
    }

    [Test]
    public void APauseStopsThemWithTheRest()
    {
        using var run = new PracticeRun(world =>
        {
            world.SpawnEnemy(new EnemySpawnConfig(Boss, Targetable: true));
            foreach (var member in world.Party.AllMembers()) member.SetPosition(new Vector3(0f, 0f, 4f));
            world.Events.Add(30f, () => { });
        }, phase: FruZone.P1);
        Plugin.Config.BotRotations = true;
        run.StartInZone(run.Params(MainTank));
        run.Until(() => run.Fake.Timeline.Rows.Count(row => row["kind"] == "ability") > 30);
        run.Game.Pause();
        run.For(0.1f);
        var before = run.Fake.Timeline.Rows.Count(row => row["kind"] is "cast" or "ability");
        run.For(5f);
        Assert.That(run.Fake.Timeline.Rows.Count(row => row["kind"] is "cast" or "ability"), Is.EqualTo(before));
        run.Game.Resume();
        run.For(5f);
        Assert.That(run.Fake.Timeline.Rows.Count(row => row["kind"] is "cast" or "ability"), Is.GreaterThan(before + 10));
    }

    // A restart plays the opener again.
    [Test]
    public void ANewRunStartsTheRotationOver()
    {
        using var run = new PracticeRun(world =>
        {
            world.SpawnEnemy(new EnemySpawnConfig(Boss, Targetable: true));
            foreach (var member in world.Party.AllMembers()) member.SetPosition(new Vector3(0f, 0f, 4f));
            world.Events.Add(20f, () => { });
        }, phase: FruZone.P1);
        Plugin.Config.BotRotations = true;
        run.StartInZone(run.Params(MainTank, seed: 5));
        run.For(9f);
        var first = Used(run).ToList();
        run.Game.StartScenario(run.Params(MainTank, seed: 5));
        var from = run.Fake.Timeline.Rows.Count;
        run.For(9f);

        Assert.That(Used(run, from).Take(20), Is.EqualTo(first.Take(20)));

        static IEnumerable<string> Used(PracticeRun run, int from = 0)
            => run.Fake.Timeline.Rows.Skip(from).Where(row => row["kind"] is "cast" or "ability").Select(row => $"{row["kind"]} {row["actor_name"]} {row["name"]}");
    }

    // It is only for show, so it can't take a run down with it.
    [Test]
    public void ABotWhoseRotationThrowsStopsAndTheRestGoOn()
    {
        var played = Play((world, _) => world.BotAttacks.Spares = (bot, _) => bot.Role == Monk && world.Events.Elapsed > 5f ? throw new InvalidOperationException("a test failure") : false);

        Assert.That(played.Run.Passed, Is.True);
        Assert.That(played.Run.Warnings, Has.Exactly(1).Contains("[BotAttacks]"));
        Assert.That(played.Of(Monk).Any(shown => shown.Time < 5f), Is.True);
        Assert.That(played.Of(Monk).Where(shown => shown.Time > 5f + Frame), Is.Empty);
        Assert.That(played.Between(10f, 20f).Select(shown => shown.Bot).Distinct(), Is.EquivalentTo(Bots.Except([Monk])));
    }

    // The host's sim plays every seat a player could have, so it leaves the show out.
    [Test]
    public void NobodyAttacksInMultiplayer()
    {
        var names = PartyPresets.Standard.Select(preset => preset.Name).ToHashSet();
        var used = 0;
        ScenarioRun.Execute(typeof(TopP2OmegaMFScenario), 0, 1, new ScenarioRunOptions
        {
            Mode = SessionMode.Host, StopAt = 20f, Configure = config => config.BotRotations = true,
            Probe = probe => used = probe.Fake.Timeline.Rows.Count(row => row["kind"] == "cast" && names.Contains(row["actor_name"])),
        });
        Assert.That(used, Is.Zero);
    }
}
