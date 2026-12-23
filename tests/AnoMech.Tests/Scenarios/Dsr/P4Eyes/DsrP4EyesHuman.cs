using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P4Eyes;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P4Eyes.DsrP4Constants;

namespace AnoMech.Tests;

// What a scripted human does its own way: takes the yellow orb on the other side and passes its red on there, waits on its
// opening spot for whoever has the chain it needs, or relieves the other of the two a pair of dives hit.
internal enum DsrP4HumanWay { ByTheStrat, PopsAcross, WaitsForItsTrade, RelievesTheOther }

// How a scripted human plays its seat in the Eyes: how late it reacts to what it sees, how far off its spots it stands
// (a yalm toward `AsideBearing` when `Aside` is one), and whether it sprints.
internal sealed record DsrP4HumanPlay(PartyRole Seat, float Late, float Aside = 0f, float AsideBearing = 0f, bool Sprinting = false,
    DsrP4HumanWay Way = DsrP4HumanWay.ByTheStrat);

// The scripted human the suite seats. It plays LPDU's steps from what a player sees: the clock, everyone's chains and
// burns, the orbs still up, and whom each pair of dives hit, on spots of its own.
internal sealed class DsrP4EyesHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f;
    private const float NoticesItsChainAfter = 1f;
    private const float HandsOverAfter = 1.4f;
    private const float NextDiveIn = 5.0f;

    private static readonly Vector2 OnAlphinaud = new(0f, 9.2f);

    private static readonly Vector2[] Opening =
        [new(4.3f, -0.9f), new(4.2f, 2.4f), new(1.4f, -5.4f), new(1.5f, 5.9f), new(-4.8f, -1.2f), new(-4.8f, 2.2f), new(-3f, -5.6f), new(-3.7f, 5.8f)];
    private static readonly Vector2[] PassOn = [new(9.5f, -2.7f), new(9.5f, 3.4f), new(-9.7f, -3.1f), new(-9.7f, 3.1f)];
    private static readonly Vector2[] BlueOrb = [new(10.2f, -7.4f), new(10.1f, 7.1f), new(-10.3f, -7.4f), new(-10.3f, 7.1f)];
    private static readonly Vector2[] BlueOrbWait = [new(8f, -4.2f), new(8f, 4.2f), new(-8f, -4.2f), new(-8f, 4.2f)];
    private static readonly Vector2[] AtTheBlueEye = [new(-8.8f, -1f), new(-8.6f, 1.2f), new(-11.4f, -1f), new(-11.4f, 1.2f)];

    private readonly DsrP4HumanPlay play;
    private readonly HashSet<string> problems = [];
    private readonly List<(float At, DsrP4Chain? Chain)> chains = [(float.NegativeInfinity, null)];
    private readonly List<(float At, PartyRole[] Hit, Vector2[] Where)> dives = [];
    private DsrP4EyesScenario scenario = null!;
    private DsrP4EyesState state = null!;
    private Vector2 home;
    private Vector2 eyePlace;
    private float lastTick;
    private int tradesAtTheDives;

    private DsrP4EyesHuman(DsrP4HumanPlay play)
    {
        this.play = play;
        eyePlace = AtTheBlueEye[Corner];
    }

    public IReadOnlyCollection<string> Problems => problems;
    public int Trades { get; private set; }

    public static (ScenarioRun Run, DsrP4EyesHuman Human) Play(DsrP4HumanPlay play, int seed, Action<DsrP4EyesStateOverrides>? pin = null)
    {
        var human = new DsrP4EyesHuman(play);
        var run = ScenarioRun.Execute(typeof(DsrP4EyesScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((DsrP4EyesStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = human.Tick,
        });
        return (run, human);
    }

    private static readonly Dictionary<PartyRole, int> Corners = new()
    {
        [MainTank] = 0, [OffTank] = 1, [MeleeDpsA] = 2, [MeleeDpsB] = 3, [RegenHealer] = 0, [ShieldHealer] = 1, [PhysRangedDps] = 2, [CasterDps] = 3,
    };

    // Which orb and which partner is its own: north-east, south-east, north-west, south-west.
    private int Corner => Corners[play.Seat];
    private bool PopsYellow => play.Seat is MainTank or OffTank or MeleeDpsA or MeleeDpsB;

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            scenario = (DsrP4EyesScenario)p.Game.ActiveScenario!;
            state = scenario.State!;
            if (state.StartsWith >= DsrP4EyesPart.MirageDive) home = Flat(me.Position);
        }
        Watch(p);
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(p, me), delta);
    }

    private void Watch(ScenarioProbe p)
    {
        var now = scenario.Clock.Now;
        if (state.Chains.Of(play.Seat) is var chain && chain != chains[^1].Chain) chains.Add((now, chain));
        Trades = state.Chains.Trades.Count;
        if (state.DivesTaken.Count <= dives.Count || state.StartsWith == DsrP4EyesPart.SteepInRage) return;
        var hit = state.DivesTaken[^1].ToArray();
        var dive = dives.Count;
        dives.Add((now, hit, hit.Select(role => Flat(p.Member(role)!.Position)).ToArray()));
        if (dive == 0)
        {
            tradesAtTheDives = Trades;
            var wanted = state.FirstReds.Count(role => !DsrP4EyesState.PopsYellow(role)) + DsrP4EyesState.RedChains;
            if (state.StartsWith <= DsrP4EyesPart.Hatebound && Trades != wanted) problems.Add($"{Trades} trades by the first dives where {wanted} were needed");
        }
        else if (Trades - tradesAtTheDives != 2 * dive) problems.Add($"{Trades - tradesAtTheDives} trades between the first pair of dives and pair {dive + 1}");
        if (state.Chains.With(DsrP4Chain.Red).Count != DsrP4EyesState.RedChains) problems.Add($"not four red at pair {dive + 1}");
    }

    private Vector2 Goal(ScenarioProbe p, SimCharacter me)
    {
        var seen = scenario.Clock.Now - play.Late;
        var chain = chains.Last(one => one.At <= seen).Chain;
        if (seen < -8f) return Flat(me.Position);
        if (seen < 3.6f) return Aside(OnAlphinaud);
        if (seen < DsrP4EyesScenario.ChainsAt + NoticesItsChainAfter || chain is null) return seen > 65f ? Flat(me.Position) : Aside(Opening[(int)play.Seat]);
        return seen < DsrP4EyesLpduAi.FormUpForDivesAt ? OrbGoal(p, me, seen, chain.Value) : DiveGoal(p, me, seen, chain.Value);
    }

    private Vector2 OrbGoal(ScenarioProbe p, SimCharacter me, float seen, DsrP4Chain chain)
    {
        var red = chain == DsrP4Chain.Red;
        var yellowsUp = state.Orbs.Up(yellow: true).Any();
        if (yellowsUp && red != PopsYellow) return Aside(play.Way == DsrP4HumanWay.WaitsForItsTrade ? Opening[(int)play.Seat] : Vector2.Zero);
        if (yellowsUp && seen < DsrP4EyesLpduAi.LeaveForTheOrbsAt && !me.HasStatus(P4StatusId.BoundAndDetermined)) return Aside(Opening[(int)play.Seat]);
        var burning = me.HasStatus(StatusId.FireResistanceDownII);
        if (burning && !burned) poppedAt = scenario.Clock.Now;
        burned = burning;
        if (!red) return burning || seen >= DsrP4EyesLpduAi.StepIntoBlueAt ? Aside(new Vector2(-3.5f, Corner % 2 == 0 ? -1.6f : 1.6f)) : Aside(PassOn[Corner]);
        if (burning)
            return poppedAt >= DsrP4EyesScenario.BlueReadyAt - 1f || seen < poppedAt + 1.1f ? Flat(me.Position)
                : play.Way == DsrP4HumanWay.PopsAcross && NearestTaker(p, me) is { } taker ? taker : Aside(PassOn[Corner]);
        if (yellowsUp && PopsYellow)
        {
            var side = Corner < 2 == (play.Way != DsrP4HumanWay.PopsAcross) ? 1f : -1f;
            return Aside(new Vector2(side * (seen < DsrP4EyesLpduAi.StepIntoYellowAt ? 13.4f : 15.2f), Corner % 2 == 0 ? -0.8f : 1.5f));
        }
        return Aside(seen < DsrP4EyesLpduAi.StepIntoBlueAt ? BlueOrbWait[Corner] : BlueOrb[Corner]);
    }

    private Vector2? NearestTaker(ScenarioProbe p, SimCharacter me)
        => state.Chains.With(DsrP4Chain.Blue).Select(p.Member).OfType<SimCharacter>().Where(blue => !blue.HasStatus(StatusId.FireResistanceDownII))
            .Select(blue => (Vector2?)Flat(blue.Position)).MinBy(at => Vector2.Distance(at!.Value, Flat(me.Position)));

    private float poppedAt = float.PositiveInfinity;
    private bool burned;

    // Red players hold a spot of the column, blue ones a place at the blue eye. After each of the first three pairs the two
    // hit step into the eye as the two whose turn it is step out to them, the more northern to the more northern.
    private Vector2 DiveGoal(ScenarioProbe p, SimCharacter me, float seen, DsrP4Chain chain)
    {
        if (home == default) home = PopsYellow ? eyePlace : Red[Array.IndexOf(DsrP4EyesState.DiveSeats, play.Seat)];
        var dive = dives.FindLastIndex(one => one.At <= seen);
        if (dive is < 0 or 3 || seen < dives[dive].At + HandsOverAfter) return Aside(home);
        var (_, hit, where) = dives[dive];
        var mine = Array.IndexOf(hit, play.Seat);
        if (mine >= 0)
        {
            home = AtTheBlueEye[mine];
            return Aside(home);
        }
        var turn = Array.IndexOf(Turns(dive), play.Seat);
        if (turn < 0) return Aside(home);
        if (play.Way == DsrP4HumanWay.RelievesTheOther) turn = 1 - turn;
        if (chain == DsrP4Chain.Red)
        {
            home = Red.MinBy(spot => Vector2.Distance(spot, where[turn]));
            return Aside(home);
        }
        if (seen > dives[dive].At + NextDiveIn - 1f) problems.Add($"the human's hand-over after pair {dive + 1} was not done a second before the next");
        return Flat(p.Member(hit[turn])!.Position);
    }

    private static readonly Vector2[] Red = [new(-8.9f, -7.3f), new(-3.5f, -5.4f), new(-3f, 4.9f), new(-10.1f, 6.7f)];

    private PartyRole[] Turns(int dive) => dive switch
    {
        0 => [MainTank, OffTank],
        1 => [MeleeDpsA, MeleeDpsB],
        _ => dives[0].Hit.Zip(dives[0].Where).OrderBy(one => one.Second.Y).Select(one => one.First).ToArray(),
    };

    private Vector2 Aside(Vector2 spot)
    {
        var angle = play.AsideBearing * MathF.PI / 180f;
        return spot + play.Aside * new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
    }

    private void Walk(SimCharacter me, Vector2 goal, float delta)
    {
        var here = Flat(me.Position);
        var to = goal - here;
        var apart = to.Length();
        if (apart < 0.05f) return;
        var step = MathF.Min(apart, (play.Sprinting ? SprintSpeed : WalkSpeed) * delta);
        var next = here + to / apart * step;
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X, to.Y)));
    }

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);
}
