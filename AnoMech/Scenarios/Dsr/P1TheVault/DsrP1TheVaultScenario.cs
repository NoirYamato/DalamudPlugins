using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P1TheVault.DsrP1Constants;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

// The whole of P1 on the phase's clock, from the pull: Ser Adelphel and Ser Grinnaux with Ser Charibert behind them,
// both knights' falls, and the first intermission, Planar Prison to Charibert's leave. The knights' falls are at set
// times, since the sim holds no health, and Pure of Heart hits as it does with Charibert low.
public sealed partial class DsrP1TheVaultScenario : IScenario, IStartsFromAPart
{
    public string Name => "Adelphel, Grinnaux and Charibert";
    public IPhase Phase => DsrZone.P1;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => DsrP1TheVaultParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly DsrP1TheVaultSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP1TheVaultLpduAi()];

    private const float KnightsRunAt = 12f;
    // Holy Shield Bash leaves him there too, with the tank on LPDU's spot within its reach.
    private static readonly Vector3 AdelphelRunsTo = new(0f, 0f, 0.5f);

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private DsrP1TheVaultState state = null!;
    private DsrMistakes mistakes = null!;
    private DsrP1Tears tears = null!;
    private DsrP1Interrupts interrupts = null!;
    private DsrBrightwings brightwings = null!;
    private SimEnemy? adelphel;
    private SimEnemy? grinnaux;
    private SimEnemy? charibert;
    private SimTether? bashTether;
    private SimCharacter? bashed;
    private readonly HashSet<SimEnemy> following = [];

    internal DsrP1TheVaultState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        interrupts?.Dispose();
        state = new DsrP1TheVaultState(world.Rng.Fork("dsr-p1-the-vault"), world.Party.PlayerRole, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new DsrMistakes(world);
        tears = new DsrP1Tears(world);
        brightwings = new DsrBrightwings(world);
        interrupts = new DsrP1Interrupts(world, () => adelphel);
        _ = new HeardInvulnerabilities(world);
        bashTether = null;
        bashed = null;
        following.Clear();

        SpawnTheKnights();
        state.Adelphel = adelphel;
        state.Grinnaux = grinnaux;
        state.Charibert = charibert;
        state.Interrupts = interrupts;
        if (selectedAi is { } strat) ((IScenarioAi<DsrP1TheVaultState>)AiStrats[strat]).Run(state, world);

        TheKnightsRunIn();
        PickUpTheStart();
        Speak();
        ShieldBashAndBladedance();
        HyperdimensionalSlash();
        KnockbackAndShiningBlade();
        HoliestHallowing(71.87f);
        ChainsAndHeavensflame();
        HoliestHallowing(90.02f);
        TheLastRaidwideAndDimension();
        TheKnightsFall();
        Intermission();
        Swing();
    }

    // Where a run that starts here finds the three: in sight at the pull, on their tanks in the middle after it, Adelphel
    // gone before his return, and all three out of sight once both knights have fallen.
    private void SpawnTheKnights()
    {
        var middle = new Placement(Vector3.Zero, MathF.PI);
        var (adelphelAt, grinnauxAt, charibertAt) = state.StartsWith switch
        {
            DsrP1TheVaultPart.Pull => (P1Geometry.AdelphelPull, P1Geometry.GrinnauxPull, P1Geometry.CharibertPull),
            DsrP1TheVaultPart.HyperdimensionalSlash => (new Placement(AdelphelRunsTo, MathF.PI), middle, P1Geometry.CharibertPull),
            DsrP1TheVaultPart.ShiningBlade => (AtTheWall, middle, P1Geometry.CharibertPull),
            _ => (middle, middle, P1Geometry.CharibertPull),
        };
        var fallen = state.StartsWith == DsrP1TheVaultPart.PureOfHeart;
        var adelphelHere = !fallen && state.StartsWith != DsrP1TheVaultPart.ShiningBlade;
        adelphel = Knight(DsrKnights.Adelphel, adelphelAt, adelphelHere, fights: true);
        grinnaux = Knight(DsrKnights.Grinnaux, grinnauxAt, !fallen, fights: true);
        charibert = Knight(DsrKnights.Charibert, charibertAt, !fallen, fights: false);
    }

    private Placement AtTheWall => new Placement(state.At(0f, P1Geometry.Wall), 0f).Face(Vector3.Zero);

    private SimEnemy? Knight(DsrKnight knight, Placement at, bool here, bool fights)
    {
        var spawned = knight.Spawn(world, at, here ? SpawnVisibility.Visible : SpawnVisibility.HiddenUntilShown, targetable: here && fights, EnemyListMode.Manual);
        spawned?.SetVisibleInEnemyList(here && fights);
        spawned?.SetProvokable(fights);
        return spawned;
    }

    private void TheKnightsRunIn()
    {
        if (!clock.Plays(0f)) return;
        clock.Add(0f, () =>
        {
            Hold(grinnaux, world.Party.Get(PartyRole.MainTank));
            Hold(adelphel, world.Party.Get(PartyRole.OffTank));
        });
        clock.Add(0.79f, () => grinnaux?.MoveTo(new Vector3(0.1f, 0f, 0.3f), KnightsRunAt));
        clock.Add(1.01f, () => adelphel?.MoveTo(AdelphelRunsTo, KnightsRunAt));
        clock.Add(2.9f, () =>
        {
            Follow(grinnaux);
            Follow(adelphel);
        });
    }

    // What a later start finds already going: the knights on their tanks, the tears of both slashes and the vulnerability
    // the second one left.
    private void PickUpTheStart()
    {
        if (state.StartsWith is DsrP1TheVaultPart.Pull or DsrP1TheVaultPart.PureOfHeart) return;
        world.Events.Add(0f, () =>
        {
            Hold(grinnaux, world.Party.Get(PartyRole.MainTank));
            Hold(adelphel, world.Party.Get(PartyRole.OffTank));
            if (state.StartsWith is DsrP1TheVaultPart.Heavensflame or DsrP1TheVaultPart.LastRaidwide) Follow(grinnaux);
            if (state.StartsWith != DsrP1TheVaultPart.ShiningBlade) Follow(adelphel);
        });
        if (state.StartsWith != DsrP1TheVaultPart.ShiningBlade) return;
        world.Events.Add(0f, () =>
        {
            foreach (var spot in NorthBeams.Concat(SouthBeams)) tears.Open(OnTheWall(new Vector3(spot.X, 0f, spot.Y)), armed: true);
            foreach (var member in Living())
                member.AddStatus(StatusId.MagicVulnerabilityUp, SlashesHitAt[1] + DsrP1Actions.SlashVulnerabilityLasts - clock.StartsAt);
        });
    }

    private void Speak()
    {
        clock.Add(0.84f, () => DsrKnights.Grinnaux.Says(P1Yell.IllCutYouToPieces));
        clock.Add(5.87f, () => DsrKnights.Adelphel.Says(P1Yell.ThePowerItFillsMe));
        clock.Add(16.88f, () => DsrKnights.Adelphel.Says(P1Yell.WitnessMe));
        clock.Add(24.05f, () => DsrKnights.Adelphel.Says(P1Yell.HowWasThat));
        clock.Add(45.47f, () => DsrKnights.Grinnaux.Says(P1Yell.DownWithYou));
        clock.Add(50.51f, () => DsrKnights.Grinnaux.Says(P1Yell.Hahaha));
        clock.Add(61.74f, () => DsrKnights.Adelphel.Says(P1Yell.LetUsSeeHowYouHandleThis));
        clock.Add(77.66f, () => DsrKnights.Charibert.Says(P1Yell.FilthyRats));
        clock.Add(86.75f, () => DsrKnights.Charibert.Says(P1Yell.BegoneWithYou));
    }

    private static readonly float[] AdelphelSwings =
        [3.82f, 10.86f, 13.89f, 31.27f, 34.30f, 70.66f, 77.85f, 80.90f, 83.96f, 88.00f, 95.98f, 103.02f];
    private static readonly float[] GrinnauxSwings =
    [
        3.86f, 6.89f, 9.92f, 12.95f, 15.98f, 24.04f, 27.08f, 30.11f, 33.14f, 36.17f, 62.76f, 65.79f, 68.82f, 71.85f, 74.88f, 77.90f, 80.94f,
        89.00f, 92.03f, 95.06f, 98.09f,
    ];

    private void Swing()
    {
        foreach (var at in AdelphelSwings) clock.Add(at, () => Swing(adelphel, DsrP1Actions.AdelphelAttack));
        foreach (var at in GrinnauxSwings) clock.Add(at, () => Swing(grinnaux, DsrP1Actions.GrinnauxAttack));
    }

    private static void Swing(SimEnemy? knight, EnemyAction attack)
    {
        if (knight is { Targetable: true, IsCasting: false, Target: { } target } && target.IsAlive()) knight.Cast(attack, target);
    }

    // It starts on one of a stack, and leaves them for whoever steps out in front.
    private const float TetherIsTakenFrom = 1f;

    // The first Dimension is always the empty one, under the bash. The bash goes at whoever holds Adelphel's tether, his
    // landing strikes whoever stands beside them, and Bladedance's six cones follow at the same player, on the floor.
    private void ShieldBashAndBladedance()
    {
        clock.Add(5.96f, () => adelphel?.Cast(DsrP1Actions.HoliestOfHoly));
        clock.Add(17.99f, () =>
        {
            bashTether = world.Tether(adelphel, End.Passable(FirstLiving(state.TetherOrder), interceptForward: TetherIsTakenFrom), TetherId.SoulTether);
            state.BashTether = bashTether;
        });
        clock.Add(18.08f, () => grinnaux?.Cast(DsrP1Actions.EmptyDimension));
        clock.Add(23.12f, () =>
        {
            if (FirstLiving(state.HeavensblazeOrder) is { } target) charibert?.Cast(DsrP1Actions.Heavensblaze, target);
        });
        clock.Add(23.12f, Bash);
        clock.Add(23.84f, () =>
        {
            if (bashed is not null) adelphel?.CastFromHelper(DsrP1Actions.HolyShieldBashCone, bashed, at: adelphel.Placement().Face(bashed.Position));
        });
        clock.Add(25.22f, () => adelphel?.Cast(P1ActionId.HolyBladedance, animationLock: 5.1f));
        foreach (var at in new[] { 26.15f, 26.61f, 27.07f, 27.52f, 27.98f, 28.42f })
            clock.Add(at, () =>
            {
                if (bashed is not null) adelphel?.CastFromHelper(DsrP1Actions.HolyBladedanceHit, bashed, at: adelphel.Placement().Face(bashed.Position));
            });
        clock.Add(29.10f, () =>
        {
            adelphel?.KeepFacing(null);
            Follow(adelphel);
        });
    }

    // From middle to middle; from nearer he strikes where he stands.
    private const float BashLandsShortBy = 4.5f;
    private const float BashLandsAfter = 0.45f;

    private void Bash()
    {
        bashed = bashTether?.B is { } holder && holder.IsAlive() ? holder : adelphel is null ? null : world.Party.Find.Closest(adelphel.Position);
        bashTether?.Despawn();
        state.BashTether = null;
        if (adelphel is null || bashed is null) return;
        StandStill(adelphel);
        var away = adelphel.Position - bashed.Position;
        var landing = away.Length() <= BashLandsShortBy ? adelphel.Position : bashed.Position + Vector3.Normalize(away) * BashLandsShortBy;
        adelphel.Cast(DsrP1Actions.HolyShieldBash, bashed);
        clock.Add(clock.Now + BashLandsAfter, () =>
        {
            adelphel.SetPosition(new Placement(landing, 0f).Face(bashed.Position));
            adelphel.KeepFacing(bashed);
        });
    }

    private static readonly float[] SlashesMarkAt = [38.44f, 45.47f];
    private static readonly float[] SlashesHitAt = [44.68f, 51.75f];
    private const float TearsOpenAfter = 0.42f;

    // Adelphel leaves and Grinnaux takes the middle. Each set's four lines run from him through the marked to the wall,
    // where a tear opens, with a cone at one of the four who aren't.
    private void HyperdimensionalSlash()
    {
        clock.Add(36.39f, () =>
        {
            if (grinnaux is null) return;
            StandStill(grinnaux);
            grinnaux.Cast(P1ActionId.GrinnauxLeaps, Vector3.Zero, animationLock: 1.1f);
        });
        clock.Add(36.89f, () =>
        {
            grinnaux?.SetPosition(Vector3.Zero);
            grinnaux?.KeepFacing(grinnaux.Target);
        });
        clock.Add(38.44f, () => Vanishes(adelphel));
        clock.Add(38.53f, () => DsrKnights.WarpOut(adelphel));
        clock.Add(38.53f, () => grinnaux?.Cast(P1ActionId.HyperdimensionalSlash, animationLock: 3.1f));
        clock.Add(50.59f, () => grinnaux?.Cast(P1ActionId.HyperdimensionalSlashAgain, animationLock: 3.1f));
        for (var set = 0; set < 2; set++)
        {
            var which = set;
            clock.Add(SlashesMarkAt[set], () =>
            {
                foreach (var member in Marked(which)) member.AttachLockonVfx(P1LockonId.HyperdimensionalSlash);
            });
            clock.Add(SlashesHitAt[set], () => Slash(which));
        }
    }

    private List<SimCharacter> Marked(int set) => state.Marked(set).Select(role => world.Party.Get(role)).OfType<SimCharacter>().Where(member => member.IsAlive()).ToList();

    private void Slash(int set)
    {
        if (grinnaux is null) return;
        var middle = new Placement(Vector3.Zero, 0f);
        var marked = Marked(set);
        var cone = FirstLiving(state.ConeOrder.Where(role => !state.MarkedIn(set, role)));
        var opens = marked.Select(member => OnTheWall(member.Position)).ToList();
        foreach (var member in marked) grinnaux.CastFromHelper(DsrP1Actions.HyperdimensionalSlashLine, member, at: middle.Face(member.Position));
        if (cone is not null) grinnaux.CastFromHelper(DsrP1Actions.HyperdimensionalSlashCone, cone, at: middle.Face(cone.Position));
        clock.Add(clock.Now + TearsOpenAfter, () =>
        {
            foreach (var spot in opens) tears.Open(spot);
        });
    }

    private const float DashLasts = 0.6f;
    private const float SphereShowsBeforeItsBar = 1.05f;
    private const float SphereFadesAfterItsBar = 0.98f + 1.27f;
    private const float TearsCloseAt = 71.5f;

    // Adelphel comes back at a wall, dashes round the arena past the Brightspheres it leaves and lands on whoever he is on.
    private void KnockbackAndShiningBlade()
    {
        clock.Add(54.43f, () => adelphel?.SetPosition(AtTheWall));
        clock.Add(54.51f, () => DsrKnights.InTheFight(adelphel, true));
        clock.Add(54.61f, () => DsrKnights.WarpIn(world, adelphel));
        clock.Add(55.68f, () => grinnaux?.Cast(DsrP1Actions.FaithUnmoving));
        clock.Add(56.75f, () => adelphel?.Cast(DsrP1Actions.HoliestOfHoly));
        clock.Add(62.30f, () =>
        {
            grinnaux?.KeepFacing(null);
            Follow(grinnaux);
        });
        foreach (var (from, to, at) in Dashes)
        {
            var action = MathF.Abs(from - to) is 180f ? DsrP1Actions.ShiningBladeAcross : DsrP1Actions.ShiningBladeToTheNextWall;
            var lands = new Placement(state.At(to, P1Geometry.Wall), 0f);
            clock.Add(at, () =>
            {
                adelphel?.SetRotation(adelphel.Placement().Face(lands.Position).Rotation);
                adelphel?.Cast(action, lands.Position);
            });
            clock.Add(at + DashLasts, () => adelphel?.SetPosition(lands.Position));
        }
        foreach (var (radius, bearing, bar) in Brightspheres)
        {
            SimEnemy? sphere = null;
            clock.Add(bar - SphereShowsBeforeItsBar, () =>
            {
                sphere = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: P1BNpcBaseId.Brightsphere, NameId: P1BNpcNameId.Brightsphere, Level: Level,
                    EnemyList: EnemyListMode.Never, Placement: new Placement(state.At(bearing, radius), 0f)));
                Warps.OnceThere(world, sphere, () => tears.MeetASphere(sphere!));
            });
            clock.Add(bar, () => sphere?.Cast(DsrP1Actions.BrightFlare));
            clock.Add(bar + SphereFadesAfterItsBar, () => sphere?.FadeOut());
        }
        clock.Add(67.36f, () => Vanishes(adelphel));
        clock.Add(67.46f, () => DsrKnights.WarpOut(adelphel));
        clock.Add(68.54f, () =>
        {
            if (ExecutionsTarget() is { } target) adelphel?.SetPosition(new Placement(target.Position, 0f));
        });
        clock.Add(68.65f, () =>
        {
            if (ExecutionsTarget() is { } target) adelphel?.Cast(DsrP1Actions.Execution, target);
        });
        clock.Add(70.66f, () => DsrKnights.InTheFight(adelphel, true));
        // He stays where he landed until his heal is over.
        clock.Add(71.95f, () => Follow(adelphel));
        clock.Add(TearsCloseAt, () => tears.Close());
    }

    private SimCharacter? ExecutionsTarget()
        => adelphel is null ? null : adelphel.Target is { } target && target.IsAlive() ? target : world.Party.Find.Closest(adelphel.Position);

    private void HoliestHallowing(float at)
        => clock.Add(at, () => adelphel?.Cast(DsrP1Actions.HoliestHallowing, grinnaux));

    private const float ChainsAfterMarkers = 4.01f;
    private const float ChainsLast = 15f;

    // Four pairs by marker, chained until 36 y part them: the knockback does it. A pair still chained takes Holy Chain
    // right before everyone's Heavensflame.
    private void ChainsAndHeavensflame()
    {
        clock.Add(80.72f, () =>
        {
            foreach (var member in Living())
                if (member is ISimPartyMember seat) member.AttachLockonVfx(LockonId.Circle + (uint)state.Markers[seat.Role]);
        });
        clock.Add(80.81f, () => charibert?.Cast(ActionId.Heavensflame, animationLock: 2.1f));
        clock.Add(81.84f, () => grinnaux?.Cast(DsrP1Actions.FaithUnmoving));
        clock.Add(80.72f + ChainsAfterMarkers, () =>
        {
            foreach (var pair in Living().GroupBy(member => state.Markers[((ISimPartyMember)member).Role]).Select(pair => pair.ToList()))
                if (pair.Count == 2)
                    world.Tether(pair[0], pair[1], TetherId.BurningChains, ChainsLast, StatusId.BurningChains)
                        .BreaksWhen(chain => chain.StretchGt(P1Geometry.ChainsBreakPast));
        });
        clock.Add(87.83f, () =>
        {
            if (Living().Any(member => member.HasStatus(StatusId.BurningChains)))
                charibert?.CastFromHelper(DsrP1Actions.HolyChain, at: new Placement(Vector3.Zero, 0f));
        });
        clock.Add(88.43f, () =>
        {
            foreach (var member in Living()) charibert?.CastFromHelper(DsrP1Actions.HeavensflameHit, member);
        });
    }

    private void TheLastRaidwideAndDimension()
    {
        clock.Add(98.00f, () => adelphel?.Cast(DsrP1Actions.HoliestOfHoly));
        if (state.LastDimension == DsrP1Dimension.Empty) clock.Add(99.00f, () => grinnaux?.Cast(DsrP1Actions.EmptyDimension));
        else clock.Add(99.04f, () => grinnaux?.Cast(DsrP1Actions.FullDimension));
    }

    private const float WarpsAfterAFall = 0.08f;
    private const float SteelAfterAFall = 0.09f;

    // The one left starts his Steel, which would heal him whole and end the run, and falls before its bar does.
    private void TheKnightsFall()
    {
        var (first, last, steel) = state.FirstToFall == DsrP1Knight.Adelphel
            ? (adelphel, grinnaux, P1ActionId.TheBullsSteel)
            : (grinnaux, adelphel, P1ActionId.BrightbladesSteel);
        clock.Add(DsrP1TheVaultParts.FirstFall, () => Vanishes(first));
        clock.Add(DsrP1TheVaultParts.FirstFall + WarpsAfterAFall, () => DsrKnights.WarpOut(first));
        clock.Add(DsrP1TheVaultParts.FirstFall + SteelAfterAFall, () =>
        {
            if (last is null) return;
            StandStill(last);
            last.Cast(steel);
        });
        clock.Add(DsrP1TheVaultParts.LastFall, () => Vanishes(last));
        clock.Add(DsrP1TheVaultParts.LastFall + WarpsAfterAFall, () =>
        {
            DsrKnights.WarpOut(last);
            DsrKnights.WarpOut(charibert);
        });
    }

    // Out of the fight for now: no bar, no target of the party's, no walk.
    private void Vanishes(SimEnemy? knight)
    {
        if (knight is null) return;
        knight.CancelCast(CastCancelReason.Cancelled);
        StandStill(knight);
        knight.KeepFacing(null);
        DsrKnights.InTheFight(knight, false);
    }

    private void Hold(SimEnemy? knight, SimCharacter? target) => On(knight, target, follow: false);

    private void Follow(SimEnemy? knight) => On(knight, knight?.Target, follow: true);

    private void On(SimEnemy? knight, SimCharacter? target, bool follow)
    {
        if (knight is null) return;
        following.Remove(knight);
        if (follow) following.Add(knight);
        knight.SetTarget(target, follow, KnightsRunAt);
    }

    // Keeps his target and stops walking after it, a Provoke's too.
    private void StandStill(SimEnemy knight)
    {
        Hold(knight, knight.Target);
        knight.Follow(null);
        knight.StopMoving();
    }

    private List<SimCharacter> Living() => world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private SimCharacter? FirstLiving(IEnumerable<PartyRole> order)
        => order.Select(role => world.Party.Get(role)).FirstOrDefault(member => member is not null && member.IsAlive());

    // A knight whose tank is down turns on the other one, and with neither left on whoever is nearest.
    private void FindTanksForTheKnights()
    {
        foreach (var knight in new[] { adelphel, grinnaux })
        {
            if (knight is not { Targetable: true, Target: { } target } || target.IsAlive()) continue;
            var next = FirstLiving([PartyRole.MainTank, PartyRole.OffTank]) ?? world.Party.Find.Closest(knight.Position);
            if (next is null) continue;
            On(knight, next, following.Contains(knight));
        }
    }

    public void Tick(float delta, float elapsed)
    {
        interrupts.Tick();
        FindTanksForTheKnights();
        tears.Tick();
        mistakes.Tick();
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId == P1ActionId.HoliestHallowing)
            world.Announce("Holiest Hallowing went through and healed Ser Grinnaux: nobody interrupted Ser Adelphel.");
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);
    public void OnStatusLost(StatusLost lost) => brightwings.Hear(lost);
    public void OnTetherEnded(TetherEnded ended) { }
}
