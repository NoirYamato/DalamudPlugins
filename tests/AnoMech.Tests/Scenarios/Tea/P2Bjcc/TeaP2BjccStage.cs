using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;

namespace AnoMech.Tests;

// Brute Justice and Cruise Chaser played with no strat, so its rules can be tested apart from one: the scenario runs
// with a strat index past its list, which seats all eight and moves nobody, and this puts every seat, by teleport,
// where the fight asks, a frame after each cue. A test then moves one seat into a mistake. Spots are the arena's (x
// east, z south). Times are each part's own; C puts one on the run's clock.
//
//   Super Jump
//     0.05  both bosses where the Gavel line-up leaves them: Brute Justice on (-5.1, -4.3) turned to the main tank's
//           spot, Cruise Chaser on (-8.1, -0.4) turned east; every seat on the line-up.
//     0.5   Brute Justice takes the main tank, Cruise Chaser the off tank. 0.6 both tanks stacked at the west wall,
//           the main tank on (-16.8, -4.5) and the off tank 0.63 y outward of it, the other five south-east of the
//           bosses, R1 alone at the east wall on (18, 0). Each boss walks after its tank: Brute Justice to 7.9 y from
//           it, Cruise Chaser to 7.5 y.
//     2.0   Photon: Cruise Chaser's bar, which goes out at 5.0. 5.36 its hits on both tanks. He holds still to 8.1.
//     9.0   Double Rocket Punch at the main tank. 12.7 its bar ends and it is decided round the main tank. 13.0 it goes
//           out; Brute Justice holds still to 15.1.
//     16.0  Super Jump's bar: Brute Justice keeps his spot and facing from here. 16.1 the five past the ray's reach.
//     19.6  the bar ends: R1, the farthest, is picked. 20.3 he lands on it. 20.4 R1 6.6 y north along the wall.
//     22.6  Apocalyptic Ray toward the main tank; its hits at 23.2, 24.3, 25.4, 26.5 and 27.6, each killing 0.18 s on.
//     28.3  both fall.
internal sealed class TeaP2BjccStage
{
    // A strat index past the scenario's list.
    public const int NoStrat = int.MaxValue;

    public TeaP2BjccPart First { get; init; } = SuperJump;
    public TeaP2BjccPart Last { get; init; } = SuperJump;

    // The player's seat stays on the stage until then though it is a human from the start, pressing its own buttons.
    // Null: it follows the stage until a test first takes it over.
    public float? HumanUntil { get; init; }

    public bool GodMode { get; init; }

    public bool UserActionsEnabled { get; init; }

    public Action<Configuration>? Configure { get; init; }

    public int? Seed { get; init; }

    public static readonly Vector3 BruteJusticeAtTheLineUp = new(-5.1f, 0f, -4.3f);
    public static readonly Vector3 CruiseChaserAtTheLineUp = new(-8.1f, 0f, -0.4f);

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> LineUp = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(-9.5f, -0.8f), [OffTank] = new(-0.6f, -0.4f), [RegenHealer] = new(-6.3f, 0.3f), [ShieldHealer] = new(-3.4f, 0.6f),
        [MeleeDpsA] = new(-0.6f, 0.7f), [MeleeDpsB] = new(-3.6f, -0.4f), [PhysRangedDps] = new(-6.4f, -0.7f), [CasterDps] = new(-9.6f, 0.5f),
    };

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> ForThePunch = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(-16.8f, -4.5f), [OffTank] = new(-17.4f, -4.7f), [RegenHealer] = new(-10.0f, 5.1f), [ShieldHealer] = new(-9.9f, 2.3f),
        [MeleeDpsA] = new(-7.3f, 0.3f), [MeleeDpsB] = new(-8.3f, 1.1f), [PhysRangedDps] = new(18.0f, 0f), [CasterDps] = new(-7.7f, 4.3f),
    };

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> PastTheRay = new Dictionary<PartyRole, Vector2>
    {
        [RegenHealer] = new(-16.5f, 3.8f), [ShieldHealer] = new(-15.5f, 1.9f), [MeleeDpsA] = new(-13.6f, 0.8f), [MeleeDpsB] = new(-14.7f, -0.8f),
        [CasterDps] = new(-14.0f, 3.9f),
    };

    public static readonly Vector2 BesideTheLanding = new(17.1f, -6.5f);

    // A part's time on the run's clock.
    public float C(TeaP2BjccPart part, float time) => time + new TeaP2BjccParts(First, Last).Start(part);

    public void Pin(TeaP2BjccStateOverrides overrides) => overrides.Parts = (First, Last);

    // Ends as a scenario run does: after both bosses have fallen, at `stopAt`, or 5 s after the first death.
    public ScenarioRun Run(PartyRole player, float? stopAt = null, Action<ScenarioProbe>? probe = null, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP2BjccScenario), NoStrat, Seed ?? Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            GodMode = GodMode,
            UserActionsEnabled = UserActionsEnabled,
            Configure = Configure,
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((TeaP2BjccStateOverrides)o),
            Takeovers = HumanUntil is null ? takeovers : takeovers.Prepend(new Takeover(0f, null)).ToList(),
            Probe = p =>
            {
                Follow(p);
                probe?.Invoke(p);
            },
        });

    public static TeaP2BjccScenario Scenario(ScenarioProbe p) => (TeaP2BjccScenario)p.Game.ActiveScenario!;

    public static TeaP2BruteJusticeAndCruiseChaser Fight(ScenarioProbe p) => Scenario(p).Fight!;

    // The zone's pooled helpers still busy with a cast: its bar, its release or its lock.
    public static int HelpersBusy(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>()
        .Count(enemy => enemy.IsActive && enemy.BNpcBaseId == TeaReplayData.DutyInitData.HelperPool.BNpcBaseId && enemy.AnimationLock);

    // Called every frame, puts every seat the stage still moves where the cues just crossed ask.
    public void Follow(ScenarioProbe p)
    {
        foreach (var (at, spots) in Cues())
            if (p.Crossed(at)) Put(p, at, spots);
        if (p.Crossed(C(SuperJump, 0.05f)))
        {
            var fight = Fight(p);
            var mainTanksSpot = LineUp[MainTank];
            fight.Stand(TeaP2Boss.BruteJustice, new Placement(BruteJusticeAtTheLineUp, 0f).Face(new Vector3(mainTanksSpot.X, 0f, mainTanksSpot.Y)));
            fight.Stand(TeaP2Boss.CruiseChaser, new Placement(CruiseChaserAtTheLineUp, MathF.PI / 2f));
        }
    }

    internal IEnumerable<(float At, IReadOnlyDictionary<PartyRole, Vector2> Spots)> Cues()
    {
        if (!new TeaP2BjccParts(First, Last).Plays(SuperJump)) yield break;
        foreach (var cue in SuperJumpCues())
            yield return (C(SuperJump, cue.At), cue.Spots);
    }

    private static IEnumerable<(float At, IReadOnlyDictionary<PartyRole, Vector2> Spots)> SuperJumpCues()
    {
        yield return (0.05f, LineUp);
        yield return (0.6f, ForThePunch);
        yield return (16.1f, PastTheRay);
        yield return (20.4f, new Dictionary<PartyRole, Vector2> { [PhysRangedDps] = BesideTheLanding });
    }

    private void Put(ScenarioProbe p, float cue, IReadOnlyDictionary<PartyRole, Vector2> spots)
    {
        foreach (var (role, spot) in spots)
        {
            if (p.Member(role) is not { } member || !FollowsTheStage(p, member, cue)) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private bool FollowsTheStage(ScenarioProbe p, SimCharacter member, float cue)
    {
        if (!ReferenceEquals(member, p.World.Party.Player)) return true;
        return HumanUntil is { } until ? cue < until : p.World.Party.IsBotDriven(member);
    }
}
