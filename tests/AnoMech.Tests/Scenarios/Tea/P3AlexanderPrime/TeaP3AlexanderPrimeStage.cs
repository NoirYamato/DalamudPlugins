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
//     10.0  the weather and the track turn; 11.09 time stands still to 20.07: every living seat carries Temporal
//           Displacement.
//     13.1  Surety and Severity, each one's deaths shown 0.7 s later; the futures and their tethers off.
//     15.1, 16.1, 17.2 Alpha Sword at Cruise Chaser's closest seat not yet slashed, deaths shown 0.3 s later; 15.2, 17.4
//           Flarethrower at Brute Justice's closest not yet burnt, 0.8 s later.
//     19.0  the robots and he warp out; 20.07 time moves again; 20.4 everyone on the uptime layout.
//     21.25 he warps in in the middle, targetable, on the main tank; no auto-attack until his first action lands.
//     26.46 Chastening Heat at the main tank, 5 s; 30.5 the main tank's invulnerability; the Heat lands about 31.5.
//     34.62, 36.71, 38.81 Divine Spear at his target.
//     44.03 Inception Formation, 4 s; 49.0 the part's timeline ends, with Inception not played, and the run reports a
//           second later.
//
//   Inception (i = S - 40.03; the run's 42.03 from the Stasis; pinned by default: him north, the orbs on M1, M2, R1, R2 in
//   that order, so the crystals on MT, OT, H1, H2; Restraining Order on MT and M1, Shared Sentence on R1, the Assaults on
//   M2 and R2; Sacrament from spot 0, 22.5 degrees)
//     0.05  everyone on the uptime layout.
//     2.0   Inception Formation's bar; 8.98 he warps out; 11.22 he, Shanoa and the robots on the circle, Brute Justice
//           west and Cruise Chaser east; 13.41 the orbs, 13.67 tethered; 19.27 they make for their players, shrinking at
//           21.18, 23.17, 25.17 and 27.17.
//     14.0  everyone on its orb or crystal spot (the plan's).
//     17.46 Judgment Crystal; 21.18 its markers; 26.23 each marked player drops its crystal, 0.6 s to a death.
//     26.88 the True Heart across from him; 27.08 the crystals lie; 27.94 those touching go off.
//     the orbs go off on their players from about 26.7 to 28.8; 30.0 the cardinal orb holders step out; 30.3 the crystal
//           holders on their spots north.
//     31.77 the heart walks at him, stepping every 0.31 s; 32.22 crystals by him go off; 32.32 the orbs left burst.
//     32.15 the tanks on their flame spots; 33.25 the six beyond them; 37.59, 39.61, 41.63 Flarethrower, 0.8 s to a death.
//     42.05 everyone round the middle; 44.06 the Plaints dealt; 44.13 Inception's bar; 49.77 the gold heart flies.
//     50.35 each side a quarter turn from his Sacrament spot; 57.15 the Plaints judged, 0.7 s to a death; 57.45 Sacrament.
//     57.65 the sword and jump spots; 62.5 Super Jump; 63.46, 64.53, 65.60 Alpha Sword, 0.3 s to a death.
//     67.25 everyone on the second uptime layout, the off tank north; 68.97 the off tank's Provoke; 73.89 Chastening Heat;
//     79.97 the off tank's invulnerability; 84.05, 86.15, 88.25 Divine Spear; 92.42 the part's timeline ends, with Wormhole
//           not played.
//
//   Wormhole (w = S - 132.45) is played by the strat alone (TeaP3AlexanderPrimeWormholeTests).
//
//   Judgment (j = S - 185.17; nothing rolled)
//     0.0   the party's gauge full; 0.05 everyone on the uptime layout; 0.5 he takes the off tank.
//     2.00, 9.14 Mega Holy; 19.53 "Time of judgment"; 19.65 Summon Alexander, 3 s; 26.64 his warp starts, he still
//           targetable.
//     28.84 the add phase's layout: he north (0, -12), invincible and untargetable, Brute Justice (-9, 6) shown, Cruise Chaser (9, 6), all
//           facing south; 28.96 J Storm, he and Cruise Chaser shown; 30.00 both targetable; 30.09 Divine Judgment, 75 s,
//           both robots tethered to him, and Eternal Darkness, 25 s; 31.00 Brute Justice targetable.
//     34.09 to 46.21 a J Wave every 3.03 s, Brute Justice's Damage Up 0.54 s after each.
//     42.59 Cruise Chaser falls, Eternal Darkness half done; 48.49 Brute Justice falls, and his invincibility with him;
//           67.59 he falls, Divine Judgment half done and its bar cut.
//     67.72 Divine Judgment's success; 68.47 the countdown's bar and first line; 69.72 he warps out; 73.41 to 77.34 the
//           countdown's lines.
//     78.37 the main tank's limit break 3 (the stage's, by default); 83.18 the last blow, its deaths shown 0.18 s later;
//           the run reports a second after.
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

    // Inception's pins: his side, the k-th orb's seat, the Plaints' seats and his Sacrament spot.
    public bool HeNorth { get; init; } = true;
    public IReadOnlyList<PartyRole> OrbHolders { get; init; } = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
    public PartyRole RestrainingOrderTank { get; init; } = MainTank;
    public PartyRole RestrainingOrderDps { get; init; } = MeleeDpsA;
    public PartyRole SharedSentence { get; init; } = PhysRangedDps;
    public int SacramentSpot { get; init; }

    // Whether the stage presses the off tank's Provoke and invulnerability for the second Heat.
    public bool OffTankTakesTheSecondHeat { get; init; } = true;
    public bool OffTankInvulnerable { get; init; } = true;

    // Who presses a tank's limit break 3 for Divine Judgment's last blow, and when on Judgment's clock: the stage's press,
    // for a seat that follows the stage.
    public PartyRole? TankLimitBreak3By { get; init; } = MainTank;
    public float TankLimitBreak3At { get; init; } = 78.37f;

    public IReadOnlyList<PartyRole> CrystalHolders => PerRole.All.Except(OrbHolders).ToList();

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
        overrides.AlexanderPrimeForInception = HeNorth ? TeaP3InceptionSide.North : TeaP3InceptionSide.South;
        overrides.OrbHoldersPin = OrbHolders;
        overrides.RestrainingOrderTankPin = RestrainingOrderTank;
        overrides.InceptionDealPin = (RestrainingOrderDps, SharedSentence);
        overrides.SacramentSpotPin = SacramentSpot;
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
    public const float OffTanksProvoke = 68.97f;
    public const float OffTanksInvulnerability = 79.97f;

    // Called every frame, puts every seat the stage still moves where the cues just crossed ask.
    public void Follow(ScenarioProbe p)
    {
        foreach (var (at, spots) in Cues())
            if (p.Crossed(at)) Put(p, spots);
        var parts = new TeaP3AlexanderPrimeParts(First, Last);
        if (MainTankInvulnerable && parts.Plays(Stasis) && p.Crossed(C(Stasis, MainTanksInvulnerability))
            && p.Member(MainTank) is { } mainTank && FollowsTheStage(p, mainTank))
            Scenario(p).Presses!.Invulnerability(mainTank);
        if (parts.Plays(Judgment) && TankLimitBreak3By is { } presser && p.Crossed(C(Judgment, TankLimitBreak3At))
            && p.Member(presser) is { } tank && FollowsTheStage(p, tank))
            Scenario(p).Presses!.TankLimitBreak3(tank);
        if (!parts.Plays(Inception) || p.Member(OffTank) is not { } offTank || !offTank.IsAlive() || !FollowsTheStage(p, offTank)) return;
        if (OffTankTakesTheSecondHeat && p.Crossed(C(Inception, OffTanksProvoke)) && Fight(p).Alexander.Enemy is { } alexander)
            Scenario(p).Presses!.Provoke(offTank, alexander);
        if (OffTankInvulnerable && p.Crossed(C(Inception, OffTanksInvulnerability))) Scenario(p).Presses!.Invulnerability(offTank);
    }

    internal IEnumerable<(float At, IReadOnlyDictionary<PartyRole, Vector2> Spots)> Cues()
    {
        var parts = new TeaP3AlexanderPrimeParts(First, Last);
        if (parts.Plays(Stasis))
        {
            yield return (C(Stasis, 0.05f), OnTheStartSpots());
            yield return (C(Stasis, 4.55f), OnTheStasisSpots());
            yield return (C(Stasis, 20.4f), OnTheUptimeLayout());
        }
        if (parts.Plays(Inception))
        {
            yield return (C(Inception, 0.05f), OnTheUptimeLayout());
            yield return (C(Inception, 14.0f), BesideHimAndOnTheCrystalSpots());
            yield return (C(Inception, 20.55f), TheOrbHoldersOnTheirRedDots());
            yield return (C(Inception, 30.0f), TheCardinalOrbHoldersOut());
            yield return (C(Inception, 30.3f), TheCrystalHoldersNorth());
            yield return (C(Inception, 32.15f), TheTanksOnTheirFlames());
            yield return (C(Inception, 33.25f), TheSixBeyondThem());
            yield return (C(Inception, 42.05f), PerRole.All.ToDictionary(seat => seat, TeaP3AlexanderPrimePlan.InceptionClumpSpot));
            yield return (C(Inception, 50.35f), OnTheSacramentSides());
            yield return (C(Inception, 57.65f), OnTheSwordAndJumpSpots());
            yield return (C(Inception, 67.25f), PerRole.All.ToDictionary(seat => seat, TeaP3AlexanderPrimePlan.SecondUptimeSpot));
        }
        if (parts.Plays(Judgment) && !parts.Plays(Wormhole)) yield return (C(Judgment, 0.05f), OnTheUptimeLayout());
    }

    // -- Inception's spots, as the plan has them --

    public Vector2 OnHisSide(Vector2 withHimNorth) => HeNorth ? withHimNorth : withHimNorth with { Y = -withHimNorth.Y };

    public Vector2 BesideHimOrOnItsCrystalSpot(PartyRole seat)
    {
        var orb = OrbHolders.ToList().IndexOf(seat);
        return OnHisSide(orb >= 0 ? TeaP3AlexanderPrimePlan.OrbHolderBesideHim(orb)
            : TeaP3AlexanderPrimePlan.CrystalSpot(TeaP3AlexanderPrimePlan.CrystalSlot(seat, CrystalHolders)));
    }

    public IReadOnlyDictionary<PartyRole, Vector2> BesideHimAndOnTheCrystalSpots() => PerRole.All.ToDictionary(seat => seat, BesideHimOrOnItsCrystalSpot);

    public IReadOnlyDictionary<PartyRole, Vector2> TheOrbHoldersOnTheirRedDots()
        => Enumerable.Range(0, OrbHolders.Count).ToDictionary(orb => OrbHolders[orb], orb => OnHisSide(TeaP3AlexanderPrimePlan.OrbHolderSpot(orb)));

    public IReadOnlyDictionary<PartyRole, Vector2> TheCardinalOrbHoldersOut()
        => new[] { 0, 3 }.ToDictionary(orb => OrbHolders[orb], orb => OnHisSide(TeaP3AlexanderPrimePlan.OrbHolderOnceItsOrbIsSpent(orb)));

    public IReadOnlyDictionary<PartyRole, Vector2> TheCrystalHoldersNorth()
        => CrystalHolders.ToDictionary(seat => seat,
            seat => OnHisSide(TeaP3AlexanderPrimePlan.CrystalHolderRunsTo(TeaP3AlexanderPrimePlan.CrystalSlot(seat, CrystalHolders))));

    public IReadOnlyDictionary<PartyRole, Vector2> TheTanksOnTheirFlames() => new Dictionary<PartyRole, Vector2>
    {
        [TeaP3AlexanderPrimePlan.TakesTheFirstFlame] = OnHisSide(TeaP3AlexanderPrimePlan.FirstFlameSpot),
        [TeaP3AlexanderPrimePlan.TakesTheSecondFlame] = OnHisSide(TeaP3AlexanderPrimePlan.SecondFlameSpot),
    };

    public IReadOnlyDictionary<PartyRole, Vector2> TheSixBeyondThem()
        => PerRole.All.Where(seat => !seat.IsTank()).ToDictionary(seat => seat, seat => OnHisSide(TeaP3AlexanderPrimePlan.ThirdFlameSpot(seat)));

    public float SacramentBearing => 22.5f + 45f * SacramentSpot;

    public IReadOnlyDictionary<PartyRole, Vector2> OnTheSacramentSides()
        => PerRole.All.ToDictionary(seat => seat,
            seat => TeaP3AlexanderPrimePlan.SacramentSide(seat, seat.IsTank() || seat == SharedSentence, SacramentBearing));

    public IReadOnlyDictionary<PartyRole, Vector2> OnTheSwordAndJumpSpots()
        => PerRole.All.ToDictionary(seat => seat, seat => TeaP3AlexanderPrimePlan.SwordSpot(seat, seat == RestrainingOrderDps));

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
