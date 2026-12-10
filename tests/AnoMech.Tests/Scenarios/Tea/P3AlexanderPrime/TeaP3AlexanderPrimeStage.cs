using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;

namespace AnoMech.Tests;

// The fight as the rule tests play it, with no strat: the scenario runs with a strat index past its list, which seats all
// eight and moves nobody, and this puts every seat, by teleport, where the fight asks, a frame after each cue. A test then
// moves one seat into a mistake. Spots are the arena's (x east, z south). Times are each part's own; C puts one on the
// run's clock. Each part's plan fills in its own cues as it is built.
//
// The timeline, on the run's clock r = S + 2.0, S the fight's clock from Temporal Stasis's cast:
//   r 0.0   he stands north of the middle (0, -12.5) facing south, untargetable and off the enemy list; Brute Justice and
//           Cruise Chaser spawned unseen in the middle
//
//   Temporal Stasis (t = S + 2.0; pinned by default: MT and M1 House Arrest, OT and M2 Restraining Order, H1 and R1 the
//   Aggravated Assaults, H2 and R2 nothing; Brute Justice west)
//     0.05  everyone south of him, within 2.5 y of (0, 2).
//     1.7   the futures on their players, with no timer, House Arrest's and Restraining Order's pairs tethered.
//     2.0   Temporal Stasis, 8 s; 4.0 the robots warp in 8.5 y out on west and east, facing the middle, untargetable.
//     4.55  everyone on its stasis spot (the plan's).
//     10.0  time stands still to 19.25: every living seat carries Temporal Displacement, the weather and the track turn.
//     13.1  Surety and Severity, each one's deaths shown 0.7 s later; the futures and their tethers off.
//     15.1, 16.1, 17.2 Alpha Sword at Cruise Chaser's closest seat not yet slashed, deaths shown 0.3 s later; 15.2, 17.4
//           Flarethrower at Brute Justice's closest not yet burnt, 0.8 s later.
//     19.0  the robots and he warp out; 19.25 time moves again; 19.55 everyone on the uptime layout.
//     21.25 he warps in in the middle, targetable, on the main tank; no auto-attack until his first action lands.
//     26.46 Chastening Heat at the main tank, 5 s; 30.5 the main tank's invulnerability; the Heat lands about 31.5.
//     34.62, 36.71, 38.81 Divine Spear at his target.
//     44.03 Inception Formation, 4 s; 49.0 the part's timeline ends, with Inception not played, and the run reports a
//           second later.
internal sealed class TeaP3AlexanderPrimeStage
{
    // A strat index no scenario has, so a run plays no strat.
    public const int NoStrat = int.MaxValue;

    public TeaP3AlexanderPrimePart First { get; init; } = Stasis;
    public TeaP3AlexanderPrimePart Last { get; init; } = Stasis;

    public bool GodMode { get; init; }

    // "Resolve your own actions", and the plugin configuration as the run starts ("Require tank mitigation" among it).
    public bool UserActionsEnabled { get; init; }
    public Action<Configuration>? Configure { get; init; }

    public int? Seed { get; init; }

    // Temporal Stasis's pins: the seats holding House Arrest, Restraining Order, the Assaults and nothing, a support then a
    // damage dealer each, and Brute Justice's side.
    public IReadOnlyDictionary<PartyRole, TeaP3StasisDebuff> StasisDeal { get; init; } = Rotation(0);
    public bool BruteJusticeWest { get; init; } = true;

    // Whether the stage presses the main tank's invulnerability for the first Heat.
    public bool MainTankInvulnerable { get; init; } = true;

    // The i-th support and the i-th damage dealer, from `rotation` on, take the futures in order: House Arrest, Restraining
    // Order, the Assaults, nothing. Rotations 0 to 3 move the supports' futures, 4 to 7 the damage dealers'.
    public static IReadOnlyDictionary<PartyRole, TeaP3StasisDebuff> Rotation(int rotation)
    {
        PartyRole[] supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
        PartyRole[] damageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        var supportShift = rotation < 4 ? rotation : 0;
        var damageShift = rotation < 4 ? 0 : rotation - 4;
        var deal = new Dictionary<PartyRole, TeaP3StasisDebuff>();
        for (var i = 0; i < 4; i++)
        {
            deal[supports[(i + supportShift) % 4]] = (TeaP3StasisDebuff)i;
            deal[damageDealers[(i + damageShift) % 4]] = (TeaP3StasisDebuff)i;
        }
        return deal;
    }

    public PartyRole Seat(TeaP3StasisDebuff debuff, bool damageDealer) => StasisDeal.Single(pair => pair.Value == debuff && pair.Key.IsDps() == damageDealer).Key;

    public Vector2 StasisSpot(PartyRole seat) => TeaP3AlexanderPrimePlan.StasisSpot(StasisDeal[seat], seat.IsDps(), BruteJusticeWest);

    public IReadOnlyDictionary<PartyRole, Vector2> OnTheStasisSpots() => PerRole.All.ToDictionary(seat => seat, StasisSpot);

    public static IReadOnlyDictionary<PartyRole, Vector2> OnTheStartSpots() => PerRole.All.ToDictionary(seat => seat, TeaP3AlexanderPrimePlan.StartSpot);

    public static IReadOnlyDictionary<PartyRole, Vector2> OnTheUptimeLayout() => PerRole.All.ToDictionary(seat => seat, TeaP3AlexanderPrimePlan.UptimeSpot);

    public Vector2 BruteJusticesSpot => new(BruteJusticeWest ? -TeaP3Constants.P3Geometry.RobotsOutForTheStasis : TeaP3Constants.P3Geometry.RobotsOutForTheStasis, 0f);
    public Vector2 CruiseChasersSpot => -BruteJusticesSpot;

    // -- The run --

    public float C(TeaP3AlexanderPrimePart part, float time) => time + new TeaP3AlexanderPrimeParts(First, Last).Start(part);

    public void Pin(TeaP3AlexanderPrimeStateOverrides overrides)
    {
        overrides.Parts = (First, Last);
        overrides.StasisDeal = StasisDeal;
        overrides.BruteJusticeOn = BruteJusticeWest ? TeaP3RobotSide.West : TeaP3RobotSide.East;
    }

    // Ends as a scenario run does: once its timeline has ended, at `stopAt`, or 5 s after the first death; with `runOn`,
    // only at `stopAt`.
    public ScenarioRun Run(PartyRole player, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool runOn = false, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), NoStrat, Seed ?? Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            RunUntilStopped = runOn,
            GodMode = GodMode,
            UserActionsEnabled = UserActionsEnabled,
            Configure = Configure,
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((TeaP3AlexanderPrimeStateOverrides)o),
            Takeovers = takeovers,
            Probe = p =>
            {
                Follow(p);
                probe?.Invoke(p);
            },
        });

    public static TeaP3AlexanderPrimeScenario Scenario(ScenarioProbe p) => (TeaP3AlexanderPrimeScenario)p.Game.ActiveScenario!;

    public static TeaP3AlexanderPrime Fight(ScenarioProbe p) => Scenario(p).Fight!;

    public const float MainTanksInvulnerability = 30.5f;

    // Called every frame, puts every seat the stage still moves where the cues just crossed ask.
    public void Follow(ScenarioProbe p)
    {
        foreach (var (at, spots) in Cues())
            if (p.Crossed(at)) Put(p, spots);
        if (MainTankInvulnerable && new TeaP3AlexanderPrimeParts(First, Last).Plays(Stasis) && p.Crossed(C(Stasis, MainTanksInvulnerability))
            && p.Member(MainTank) is { } mainTank && FollowsTheStage(p, mainTank))
            Scenario(p).Presses!.Invulnerability(mainTank);
    }

    internal IEnumerable<(float At, IReadOnlyDictionary<PartyRole, Vector2> Spots)> Cues()
    {
        var parts = new TeaP3AlexanderPrimeParts(First, Last);
        if (parts.Plays(Stasis))
        {
            yield return (C(Stasis, 0.05f), OnTheStartSpots());
            yield return (C(Stasis, 4.55f), OnTheStasisSpots());
            yield return (C(Stasis, 19.55f), OnTheUptimeLayout());
        }
    }

    public static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static void Put(ScenarioProbe p, IReadOnlyDictionary<PartyRole, Vector2> spots)
    {
        foreach (var (role, spot) in spots)
        {
            if (p.Member(role) is not { } member || !member.IsAlive() || !FollowsTheStage(p, member)) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private static bool FollowsTheStage(ScenarioProbe p, SimCharacter member)
        => !ReferenceEquals(member, p.World.Party.Player) || p.World.Party.IsBotDriven(member);
}
