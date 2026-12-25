using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePlan;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;

namespace AnoMech.Tests;

// A player's speeds; a sprinter sprints the walks of 10 y and more, and every walk the strat sprints.
public enum TeaP3HumanPace { Walk, Sprint }

// How a scripted human plays its seat: its pace, how late it sets off after each cue, and the steps of the strat it
// leaves out (by the step's name, as the human's script names it).
internal sealed record TeaP3AlexanderPrimeHumanPlay(PartyRole Seat, TeaP3HumanPace Pace, float Late)
{
    public IReadOnlySet<string> Skips { get; init; } = new HashSet<string>();

    // When it takes the seat from the strat's bots, on the run's clock; from the first frame unless said. A step the
    // script would have taken before then is the bots'.
    public float TakesOverAt { get; init; }
}

// The scripted human the human suites seat. At each cue it sets off for its seat's next spot of the strat's, at the
// strat's own beat and its reaction time later, walking at 6 y/s or sprinting at 7.8, straight there, and stops exactly
// on it; a tank on a tank's job presses its own invulnerability, Provoke and limit break 3 at the strat's beats. It reads
// each roll the spot hangs on once the cue that shows it has come, as a player reads it on screen: its own future from
// its party list (Temporal Stasis's at 1.7, Inception's at 44.06), Brute Justice's side as the robots show, his side as
// he shows for Inception, the orbs' players by their tethers, which shows the crystals' too, the heart's flight, the
// orbs going off and the Enumeration markers. Nothing moves it while a lock holds it or something else moves it.
//
// It plays every part but Wormhole, whose numbers are NAUR's choreography: a run that plays Wormhole has the human take
// the seat as the Enumeration markers show, at the earliest, as TeaP3WormholeLpduHumanTests has it.
internal sealed class TeaP3AlexanderPrimeHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;
    private const float TheEnumerationMarkersShow = 45.31f;

    private readonly TeaP3AlexanderPrimeHumanPlay play;
    private readonly List<Step> steps = [];
    private readonly List<string> taken = [];
    private readonly Queue<Vector2> theRestOfTheWay = new();
    private Vector2? goal;
    private float speed = WalkSpeed;
    private float lastTick;
    private Vector2? put;
    private bool scripted;

    // Something it means to do: at a time, or once `when` first holds from that time on, its reaction time later.
    private sealed record Step(string Name, float At, Action<ScenarioProbe, Vector2> Does, Func<ScenarioProbe, bool>? When = null)
    {
        public float? DueAt { get; set; }
        public bool Done { get; set; }
    }

    public TeaP3AlexanderPrimeHuman(TeaP3AlexanderPrimeHumanPlay play) => this.play = play;

    public PartyRole Seat => play.Seat;

    public IReadOnlyList<string> Taken => taken;

    public IEnumerable<string> StepsNeverTaken => steps.Where(step => !step.Done).Select(step => $"{step.Name} at {F(step.At)}");

    // One run of the parts `first` to `last`, the human in its seat from `play.TakesOverAt`, as the plugin has a player:
    // nothing but that tells the strat to press nothing for it. `pin` sets the rolls a case fixes; the rest are the seed's.
    public static (ScenarioRun Run, TeaP3AlexanderPrimeHuman Human) Play(TeaP3AlexanderPrimeHumanPlay play, int seed, TeaP3AlexanderPrimePart first,
        TeaP3AlexanderPrimePart last, Action<TeaP3AlexanderPrimeStateOverrides>? pin = null, Action<ScenarioProbe>? probe = null, bool mayLose = false,
        JobId? job = null)
    {
        var human = new TeaP3AlexanderPrimeHuman(play);
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            WriteArtifactsOnFailure = !mayLose,
            Configure = _ =>
            {
                if (job is { } given) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)given;
            },
            Overrides = o =>
            {
                var overrides = (TeaP3AlexanderPrimeStateOverrides)o;
                overrides.Parts = (first, last);
                pin?.Invoke(overrides);
            },
            Takeovers = [new Takeover(play.TakesOverAt, null)],
            Probe = p =>
            {
                human.Tick(p);
                probe?.Invoke(p);
            },
        });
        return (run, human);
    }

    // On the run's clock: when the Enumeration markers show in a run of `parts`.
    public static float EnumerationMarkersShow(TeaP3AlexanderPrimeParts parts) => parts.Start(Wormhole) + TheEnumerationMarkersShow;

    public void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (p.Time < play.TakesOverAt || p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (!scripted)
        {
            Script(Stage.Scenario(p).State!);
            steps.RemoveAll(step => step.At < play.TakesOverAt);
            scripted = true;
        }
        var at = Stage.Flat(me.Position);
        put ??= at;
        foreach (var step in steps.Where(step => !step.Done && p.Time >= step.At))
        {
            if (step.DueAt is null && (step.When is null || step.When(p))) step.DueAt = step.When is null ? step.At : p.Time + play.Late;
        }
        foreach (var step in steps.Where(step => !step.Done && step.DueAt is { } due && p.Time >= due).ToList())
        {
            step.Done = true;
            taken.Add($"{step.Name} at {F(p.Time)}");
            step.Does(p, at);
        }
        if (!Carried(p.World, me, at)) Walk(me, at, delta);
    }

    // -- The script --

    private void Script(TeaP3AlexanderPrimeState state)
    {
        var parts = state.Parts;
        var seat = play.Seat;
        var late = play.Late;
        if (parts.Plays(Stasis))
        {
            var s = parts.Start(Stasis);
            GoTo("its Stasis spot", s + 4.5f + late, _ => StasisSpot(state.StasisDebuffs[seat], seat.IsDps(), state.BruteJusticeWest));
            GoTo("the uptime layout", s + 20.35f + late, _ => UptimeSpot(seat));
            if (seat == TakesTheFirstHeat) Press("its invulnerability for the first Heat", OnThePartsClock(s, FirstHeatsInvulnerabilityAt, Stasis) + late, Invulnerability);
        }
        if (parts.Plays(Inception))
        {
            var i = parts.Start(Inception);
            Vector2 OnHisSide(Vector2 withHimNorth) => state.HeStandsNorthForInception ? withHimNorth : withHimNorth with { Y = -withHimNorth.Y };
            var orb = state.OrbHolders.ToList().IndexOf(seat);
            var crystal = CrystalSlot(seat, state.CrystalHolders);
            GoTo("its spot beside him or its crystal spot", i + 13.9f + late, _ => OnHisSide(orb >= 0 ? OrbHolderBesideHim(orb) : CrystalSpot(crystal)));
            if (orb >= 0) GoTo("its red dot once the orbs are on their way", i + 20.5f + late, _ => OnHisSide(OrbHolderSpot(orb)));
            if (orb < 0) GoTo("its run toward him", i + 26.4f + late, _ => OnHisSide(CrystalHolderRunsTo(crystal)), sprints: true);
            if (orb is 0 or 3)
                steps.Add(new Step("its step out once its orb went off", i + 27.5f, (_, at) => WalkTo(at, sprints: false, OnHisSide(OrbHolderOnceItsOrbIsSpent(orb))),
                    p => Stage.Fight(p).Plasmaspheres.Blasts.Any(blast => ReferenceEquals(blast.SetOffBy, p.Member(seat)))));
            if (seat.IsTank())
            {
                GoTo("its flame", i + 32.1f + late, _ => OnHisSide(seat == TakesTheFirstFlame ? FirstFlameSpot : SecondFlameSpot), sprints: true);
            }
            else GoTo("the third flame's stack", i + 33.2f + late, _ => OnHisSide(ThirdFlameSpot(seat)), sprints: true);
            GoTo("the clump", i + 42.0f + late, _ => InceptionClumpSpot(seat));
            GoTo("its Sacrament side", i + 50.3f + late, p =>
            {
                var to = Stage.Fight(p).TrueHeart.FliesTo!.Value;
                return SacramentSide(seat, seat.IsTank() || seat == state.SharedSentence, float.RadiansToDegrees(MathF.Atan2(to.X, -to.Z)));
            });
            GoTo("its sword or jump spot", i + 57.6f + late, _ => SwordSpot(seat, seat == state.RestrainingOrderDps), sprints: true);
            GoTo("the second uptime layout", i + 67.2f + late, _ => SecondUptimeSpot(seat));
            if (seat == TakesTheSecondHeat)
            {
                Press("its Provoke for the second Heat", OnThePartsClock(i, SecondProvokeAt, Inception) + late, Provoke);
                Press("its invulnerability for the second spears", OnThePartsClock(i, SecondSpearsInvulnerabilityAt, Inception) + late, Invulnerability);
            }
        }
        if (parts.Plays(Wormhole))
        {
            var w = parts.Start(Wormhole);
            if (play.TakesOverAt < w + TheEnumerationMarkersShow)
                throw new InvalidOperationException("the scripted human plays Wormhole only from its Enumeration markers on");
            GoTo("its Enumeration spot", w + 46.0f + late, _ => EnumerationSpot(seat, state.Enumerations));
            if (parts.Plays(Judgment)) GoTo("the uptime layout for Judgment", w + 51.1f + late, _ => UptimeSpot(seat));
        }
        if (parts.Plays(Judgment))
        {
            var j = parts.Start(Judgment);
            if (seat == TakesHimForMegaHoly) Press("its Provoke for Mega Holy", OnThePartsClock(j, JudgmentProvokeAt, Judgment) + late, Provoke);
            GoTo("the stack by Cruise Chaser", j + 26.88f + late, _ => AddStackSpot(seat, AddStackByCruiseChaser));
            GoTo("the stack by Brute Justice", j + 43.09f + late, _ => AddStackSpot(seat, AddStackByBruteJustice));
            GoTo("the stack under him", j + 48.99f + late, _ => AddStackSpot(seat, AddStackUnderHim));
            if (seat == PressesTheTankLimitBreak3) Press("its limit break 3", OnThePartsClock(j, TankLimitBreak3At, Judgment) + late, LimitBreak3);
        }
    }

    private void GoTo(string name, float at, Func<ScenarioProbe, Vector2> spot, bool sprints = false)
    {
        if (play.Skips.Contains(name)) return;
        steps.Add(new Step(name, at, (p, from) => WalkTo(from, sprints, spot(p))));
    }

    // A press a tank on a tank's job makes itself; on another job the run presses for its seat.
    private void Press(string name, float at, Action<ScenarioProbe> press)
    {
        if (play.Skips.Contains(name)) return;
        steps.Add(new Step(name, at, (p, _) =>
        {
            if (TankPresses.OnATankJob(p.Member(play.Seat)!)) press(p);
        }));
    }

    private static float OnThePartsClock(float start, float onTheFightsClock, TeaP3AlexanderPrimePart part)
        => start + onTheFightsClock - TeaP3AlexanderPrimeParts.FightClock(part);

    // -- Its buttons --

    private static void Invulnerability(ScenarioProbe p) => Act((JobId)Natives.BattleCharas.LocalPlayer.ClassJob switch
    {
        JobId.Paladin => P1PlayerActionId.HallowedGround,
        JobId.DarkKnight => P1PlayerActionId.LivingDead,
        JobId.Gunbreaker => P1PlayerActionId.Superbolide,
        _ => P1PlayerActionId.Holmgang,
    }, 0);

    private static void Provoke(ScenarioProbe p) => Act(P1PlayerActionId.Provoke, (ulong)Stage.Fight(p).Alexander.Enemy!.GameObjectId);

    private static void LimitBreak3(ScenarioProbe p) => Act(LimitBreakHandler.ActionId(Natives.BattleCharas.LocalPlayer.ClassJob, 3), 0);

    private static void Act(uint actionId, ulong target)
        => ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, target));

    // -- Its walk --

    private void WalkTo(Vector2 at, bool sprints, params Vector2[] way)
    {
        theRestOfTheWay.Clear();
        foreach (var point in way.Skip(1)) theRestOfTheWay.Enqueue(point);
        goal = way[0];
        speed = sprints || (play.Pace == TeaP3HumanPace.Sprint && Length(at, way) >= SprintsWalksOf) ? SprintSpeed : WalkSpeed;
    }

    // A lock holds it, or something it did not do moved it: either way it takes no step.
    private bool Carried(SimWorld world, SimCharacter me, Vector2 at)
    {
        var carried = me.MovementLocked || TopP6HumanLimitBreak.Holds(world) || (put is { } last && Vector2.Distance(at, last) > 0.02f);
        put = at;
        return carried;
    }

    private void Walk(SimCharacter me, Vector2 at, float delta)
    {
        if (goal is not { } to || delta <= 0f) return;
        var step = speed * delta;
        var arrives = Vector2.Distance(at, to) <= step;
        var next = arrives ? to : at + Vector2.Normalize(to - at) * step;
        if (arrives) goal = theRestOfTheWay.TryDequeue(out var then) ? then : null;
        var heading = Vector2.Distance(next, at) > 1e-4f ? MathF.Atan2(next.X - at.X, next.Y - at.Y) : me.Rotation;
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), heading));
        put = next;
    }

    private static float Length(Vector2 from, IEnumerable<Vector2> way)
    {
        var length = 0f;
        foreach (var point in way)
        {
            length += Vector2.Distance(from, point);
            from = point;
        }
        return length;
    }

    private static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
