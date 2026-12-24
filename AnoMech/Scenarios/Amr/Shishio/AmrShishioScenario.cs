using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amr.Shishio.AmrShishioConstants;

namespace AnoMech.Scenarios.Amr.Shishio;

// The whole of Shishio on the fight's clock, from the pull to the end of the last Unnatural Wail; the enrage after it is not
// played.
public sealed class AmrShishioScenario : IScenario, IStartsFromAPart
{
    public string Name => "Shishio";
    public IPhase Phase => AmrZone.Shishio;

    // UNVERIFIED: that the duty's own track starts with the pull.
    public float BgmSecondsAtStart => AmrShishioParts.FightClock(settingsWindow.Overrides.Part);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly AmrShishioSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new AmrShishioPartyFinderEuAi(), new AmrShishioPartyFinderNaAi()];

    private static readonly PartyRole[] TheTankFirst = [PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps, PartyRole.RegenHealer];

    private const float RunsAt = 8f;
    private const float FirstSwing = 3.87f;

    private static readonly Placement InTheMiddle = new(Vector3.Zero, North);
    private static readonly Vector3 AtTheNorthWall = new(0f, 0f, -Geometry.Wall);
    private static readonly Placement WaitsForThePull = new(new Vector3(0f, 0f, -10f), 0f);
    private const float North = MathF.PI;

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AmrShishioState state = null!;
    private Mistakes mistakes = null!;
    private BossAutoAttacks swings = null!;
    private SimEnemy? shishio;
    private bool follows;

    internal AmrShishioState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new AmrShishioState(world.Rng.Fork("amr-shishio"), world.Party, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new Mistakes(world, StatusId.DamageDown, AmrShishioActions.DamageDownLasts);
        swings = new BossAutoAttacks(world, () => shishio, AmrShishioActions.Attack,
            firstSwingAfter: state.StartsWith == AmrShishioPart.Pull ? FirstSwing : BossAutoAttacks.Every);

        shishio = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Shishio, NameId: BNpcNameId.Shishio, Level: Level, Targetable: true,
            Placement: state.StartsWith switch
            {
                AmrShishioPart.Pull => WaitsForThePull,
                AmrShishioPart.FirstThralls => Along(state.NoblePursuit[^1]) with { Position = state.NoblePursuit[^1].To.OnTheFloor() },
                _ => InTheMiddle,
            }));
        state.Shishio = shishio;
        if (selectedAi is { } strat) ((IScenarioAi<AmrShishioState>)AiStrats[strat]).Run(state, world);

        world.Events.Add(0f, state.StartsWith is AmrShishioPart.NoblePursuit or AmrShishioPart.Ghosts ? Follow : StandStill);
        clock.Add(1.2f, Follow);
        Enkyo(7.00f);
        clock.Since(12.5f, () => world.Map.AddEffect(MapEffect.EdgeShows, MapEffect.Edge));

        WarpTo(14.12f, Vector3.Zero, swingsAgainAt: 16.47f + FreeAfterRevel[state.FirstClouds.Breaths]);
        Revel(16.47f, state.FirstClouds);
        SquareFloor(46.7f);
        SplittingCry(46.71f);
        Slither(53.90f);
        WarpTo(61.10f, AtTheNorthWall, swingsAgainAt: 83.1f);
        NoblePursuit(63.46f);
        Enkyo(77.20f);

        WarpTo(84.34f, Vector3.Zero, swingsAgainAt: 96.5f);
        Wail(86.44f, state.FirstWail, first: 17f, second: 24f);
        HauntingCry(91.57f);
        clock.Add(96.7f, Follow);
        Swipes(96.59f, state.Thralls[0]);
        Swipes(103.48f, state.Thralls[1]);

        WarpTo(118.76f, Vector3.Zero, swingsAgainAt: 121.02f + FreeAfterCrossfire[state.FirstLines.Breaths]);
        Crossfire(121.02f, state.FirstLines);
        SquareFloor(156.2f);

        WarpTo(156.24f, Vector3.Zero, swingsAgainAt: 174.7f);
        Wail(158.35f, state.SecondWail, first: 7f, second: 11f);
        Vortex(163.40f, state.SecondVortex);
        clock.Add(174.8f, Follow);
        Enkyo(176.76f);

        HauntingCry(186.96f);
        Ghosts(come: 190.0f, tethers: 190.8f, firstReisho: 195.89f);
        WarpTo(195.12f, Vector3.Zero, swingsAgainAt: 214.4f);
        VengefulSouls(197.35f);
        ThunderVortex(214.43f);
        clock.Add(221.5f, Follow);
        SplittingCry(221.55f);
        Slither(228.77f);

        WarpTo(235.92f, Vector3.Zero, swingsAgainAt: 238.10f + FreeAfterRevel[state.LastClouds.Breaths]);
        Revel(238.10f, state.LastClouds);
        SquareFloor(267.45f);

        WarpTo(267.49f, Vector3.Zero, swingsAgainAt: 269.75f + FreeAfterCrossfire[state.LastLines.Breaths]);
        Crossfire(269.75f, state.LastLines);
        SquareFloor(307.8f);

        WarpTo(307.83f, Vector3.Zero, swingsAgainAt: float.PositiveInfinity);
        Wail(309.94f, state.LastWail, first: 7f, second: 11f);
        Vortex(315.0f, state.LastVortex);
        clock.Add(TheEnd, () => { });
    }

    private const float TheEnd = 326.5f;

    // By how many clouds he ate: when he is on the tank again, from Stormcloud Summons' bar on.
    private static readonly IReadOnlyDictionary<AmrBreaths, float> FreeAfterRevel = new Dictionary<AmrBreaths, float>
    {
        [AmrBreaths.One] = 19.57f, [AmrBreaths.Two] = 23.95f, [AmrBreaths.Three] = 28.41f,
    };

    private static readonly IReadOnlyDictionary<AmrBreaths, float> FreeAfterCrossfire = new Dictionary<AmrBreaths, float>
    {
        [AmrBreaths.One] = 14.77f, [AmrBreaths.Two] = 16.82f, [AmrBreaths.Three] = 18.85f,
    };

    private SimCharacter? Tank => world.Party.FirstLiving(TheTankFirst);

    private void Follow()
    {
        follows = true;
        shishio?.SetTarget(Tank, follow: true, RunsAt);
        shishio?.KeepFacing(Tank);
    }

    // Keeps his target and his facing, and stops walking after it.
    private void StandStill()
    {
        follows = false;
        shishio?.SetTarget(Tank, follow: false);
        shishio?.Follow(null);
        shishio?.StopMoving();
        shishio?.KeepFacing(null);
    }

    private const float WarpSetsOffAfter = 0.4f, WarpTakes = 0.6f;

    // He keeps the way he came till he turns to what is next.
    private void WarpTo(float at, Vector3 there, float swingsAgainAt) => clock.Add(at, () =>
    {
        StandStill();
        swings.HoldUntil(clock.RunTime(swingsAgainAt));
        shishio?.Cast(ActionId.Warp, there, animationLock: WarpSetsOffAfter);
        RunTo(there, WarpTakes);
    });

    private void RunTo(Vector3 there, float takes)
    {
        if (shishio is { } him && him.Position.FlatDistance(there) is > 0.1f and var far) him.MoveTo(there, far / takes);
    }

    private void Enkyo(float at) => clock.Add(at, () => shishio?.Cast(AmrShishioActions.Enkyo));

    private void SplittingCry(float at) => clock.Add(at, () =>
    {
        if (Tank is not { } tank) return;
        tank.AttachLockonVfx(LockonId.SplittingCry);
        shishio?.Cast(AmrShishioActions.SplittingCry, tank);
    });

    private void Slither(float at) => clock.Add(at, () => shishio?.Cast(AmrShishioActions.Slither));

    private void ThunderVortex(float at) => clock.Add(at, () => shishio?.Cast(AmrShishioActions.ThunderVortex));

    // From Stormcloud Summons' bar on. UNVERIFIED: when the clouds come, and how they leave.
    private const float CloudsComeAfter = 4.0f, FloorIsRoundAfter = 3.7f;
    private const float SmokeaterAfter = 5.12f;
    private const float CloudsFadeAfter = 0.5f;
    private static readonly float[] BreathesAfter = [7.62f, 9.70f, 11.76f];
    private static readonly float[] CloudsAreEatenAfter = [9.09f, 11.18f, 13.23f];

    private List<SimEnemy?> StormcloudSummons(float at, IReadOnlyList<AmrCloud> clouds, AmrBreaths breaths)
    {
        var up = clouds.Select(_ => (SimEnemy?)null).ToList();
        clock.Add(at, () =>
        {
            shishio?.TurnTo(North);
            shishio?.Cast(ActionId.StormcloudSummons, animationLock: 1.1f);
        });
        clock.Add(at + FloorIsRoundAfter, () =>
        {
            world.Map.AddEffect(MapEffect.Round, MapEffect.Floor);
            world.EnforceArenaBoundary(new CircleArena(Geometry.Wall));
        });
        clock.Add(at + CloudsComeAfter, () =>
        {
            for (var cloud = 0; cloud < clouds.Count; cloud++)
                up[cloud] = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Raiun, NameId: BNpcNameId.Raiun, Level: Level,
                    EnemyList: EnemyListMode.Never, Placement: new Placement(clouds[cloud].Stands.OnTheFloor(), 0f).Face(Vector3.Zero)));
        });
        clock.Add(at + SmokeaterAfter, () => shishio?.Cast(ActionId.Smokeater, animationLock: 1.6f));
        for (var breath = 0; breath <= (int)breaths; breath++)
        {
            var now = breath;
            if (breath > 0) clock.Add(at + BreathesAfter[breath], () => shishio?.Cast(ActionId.SmokeaterAgain, animationLock: 1.6f));
            clock.Add(at + CloudsAreEatenAfter[breath], () =>
            {
                for (var cloud = 0; cloud < clouds.Count; cloud++)
                    if (clouds[cloud].Eaten == now) up[cloud]?.Cast(ActionId.CloudEaten, shishio);
            });
            clock.Add(at + CloudsAreEatenAfter[breath] + CloudsFadeAfter, () =>
            {
                for (var cloud = 0; cloud < clouds.Count; cloud++)
                    if (clouds[cloud].Eaten == now) up[cloud]?.FadeOut();
            });
        }
        return up;
    }

    // UNVERIFIED: when the floor is square again.
    private void SquareFloor(float at) => clock.Add(at, () =>
    {
        world.Map.AddEffect(MapEffect.Square, MapEffect.Floor);
        world.EnforceArenaBoundary(AmrZone.ShishiosRoom.Arena);
    });

    private const float LineBarLasts = 8f, LevinBarLasts = 1f;

    // By how many clouds he ate: when the first line hits, from Stormcloud Summons' bar on.
    private static readonly IReadOnlyDictionary<AmrBreaths, float> FirstLineAfter = new Dictionary<AmrBreaths, float>
    {
        [AmrBreaths.One] = 17.69f, [AmrBreaths.Two] = 19.72f, [AmrBreaths.Three] = 21.80f,
    };

    private const float RevelBarBeforeTheFirstLine = 7.98f;
    private static readonly float[] RevelGoesOutBeforeItsLine = [0.49f, 0.67f, 0.77f];

    // Rokujo Revel's lines, and the clouds each sets off.
    private void Revel(float at, AmrRevel revel)
    {
        var up = StormcloudSummons(at, revel.Clouds, revel.Breaths);
        var firstLine = at + FirstLineAfter[revel.Breaths];
        revel.FirstLineAt = firstLine - CastSpec.ActionEffectOffset;
        clock.Add(firstLine - RevelBarBeforeTheFirstLine, () => shishio?.Cast(ActionId.RokujoRevel, animationLock: 1.1f));
        for (var line = 0; line < revel.Lines.Count; line++)
        {
            var hits = firstLine + line * AmrRevel.LinesApart;
            var along = new Placement(Vector3.Zero, 0f).Face(AmrRevel.Bearing(revel.Lines[line]).OnTheFloor());
            clock.Add(hits - LineBarLasts, () => shishio?.CastFromHelper(AmrShishioActions.RokujoRevel, at: along));
            if (line > 0) clock.Add(hits - RevelGoesOutBeforeItsLine[line], () => shishio?.Cast(ActionId.RokujoRevelAgain, animationLock: 1.1f));
        }
        foreach (var (stands, after) in revel.Blasts)
        {
            var cloud = Enumerable.Range(0, revel.Clouds.Count).First(one => revel.Clouds[one].Eaten is null && revel.Clouds[one].Stands == stands);
            clock.Add(firstLine + after - LevinBarLasts, () => up[cloud]?.Cast(AmrShishioActions.LeapingLevin[revel.Breaths]));
            clock.Add(firstLine + after + CloudsFadeAfter, () => up[cloud]?.FadeOut());
        }
        clock.Add(at + FreeAfterRevel[revel.Breaths], Follow);
    }

    private static readonly IReadOnlyDictionary<AmrBreaths, float> LightningBoltAfter = new Dictionary<AmrBreaths, float>
    {
        [AmrBreaths.One] = 9.72f, [AmrBreaths.Two] = 11.77f, [AmrBreaths.Three] = 13.82f,
    };

    private const float CloudsLeaveAfterTheLastLine = 1.5f;

    // Lightning round every cloud, then Cloud to Cloud from the rim: each line keeps the way it was aimed as its bar started.
    private void Crossfire(float at, AmrCrossfire crossfire)
    {
        var up = StormcloudSummons(at, crossfire.Clouds, crossfire.Breaths);
        clock.Add(at + LightningBoltAfter[crossfire.Breaths], () =>
        {
            shishio?.Cast(ActionId.LightningBolt, animationLock: 1.1f);
            for (var cloud = 0; cloud < crossfire.Clouds.Count; cloud++)
                if (crossfire.Clouds[cloud].Eaten is null) up[cloud]?.Cast(AmrShishioActions.LightningBolt, crossfire.Clouds[cloud].Stands.OnTheFloor());
        });
        foreach (var line in crossfire.Lines)
            clock.Add(at + line.Casts - crossfire.BarLasts, () =>
            {
                if (up[line.From] is not { } cloud) return;
                var aimed = line.Aimed is { } role ? world.Party.Living(role) ?? Tank : null;
                var way = cloud.Placement().Face(aimed?.Position ?? AmrCrossfire.Place(line.Toward).OnTheFloor());
                cloud.SetRotation(way.Rotation);
                cloud.Cast(AmrShishioActions.CloudToCloud[crossfire.Breaths]);
                state.Aims.Add(new AmrAim(clock.Now + crossfire.BarLasts - CastSpec.ActionEffectOffset, way, Geometry.CloudToCloudIsWide[crossfire.Breaths]));
            });
        clock.Add(at + FreeAfterCrossfire[crossfire.Breaths], Follow);
        clock.Add(at + crossfire.Lines.Max(line => line.Casts) + CloudsLeaveAfterTheLastLine, () =>
        {
            foreach (var cloud in up) if (cloud is not null) cloud.FadeOut();
        });
    }

    private const float PursuitBarLasts = 8f, DashesApart = 1.425f, RingsGoOffAfter = 0.81f;
    private const float SetsOffAfter = 0.5f, DashTakes = 0.75f;
    private const float RingsLeaveAfter = 1f;

    // Far enough apart that each dash's rings are there before the next one's.
    private const float RingsComeApart = 0.2f;

    // UNVERIFIED: that the rings come with the bar, and how far apart; in the clears they come in the order he runs through them.
    private void NoblePursuit(float at)
    {
        var rings = new List<(SimEnemy? Ring, int Dash)>();
        clock.Add(at, () => Dash(AmrShishioActions.NoblePursuit, state.NoblePursuit[0]));
        for (var dash = 0; dash < state.NoblePursuit.Count; dash++)
        {
            var (now, goes) = (dash, at + PursuitBarLasts + dash * DashesApart);
            clock.Add(at + dash * RingsComeApart, () => rings.AddRange(state.NoblePursuit[now].Rings.Select(ring =>
                (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Rairin, NameId: BNpcNameId.Rairin, Level: Level,
                    EnemyList: EnemyListMode.Never, Placement: Along(state.NoblePursuit[now]) with { Position = ring.OnTheFloor() })), now))));
            if (dash > 0)
                clock.Add(goes, () => Dash(now == 1 ? AmrShishioActions.NoblePursuitAlongTheSouth : AmrShishioActions.NoblePursuitAgain, state.NoblePursuit[now]));
            clock.Add(goes + SetsOffAfter, () => RunTo(state.NoblePursuit[now].To.OnTheFloor(), DashTakes));
            clock.Add(goes + RingsGoOffAfter, () =>
            {
                foreach (var (ring, _) in rings.Where(one => one.Dash == now)) ring?.Cast(AmrShishioActions.Levinburst);
            });
            clock.Add(goes + RingsGoOffAfter + RingsLeaveAfter, () =>
            {
                foreach (var (ring, _) in rings.Where(one => one.Dash == now)) ring?.FadeOut();
            });
        }
    }

    // What it runs over lies behind him, so he has to face the way he goes.
    private void Dash(EnemyAction action, AmrDash dash)
    {
        shishio?.TurnTo(Along(dash).Rotation);
        shishio?.Cast(action, dash.To.OnTheFloor());
    }

    private static Placement Along(AmrDash dash) => new Placement(dash.From.OnTheFloor(), 0f).Face(dash.To.OnTheFloor());

    private const float WailingAfter = 3.88f;

    // Spread and stacks, one after the other; each goes off as it runs out (OnStatusLost).
    private void Wail(float at, AmrWailing wailing, float first, float second)
    {
        clock.Add(at, () => shishio?.Cast(ActionId.UnnaturalWail, animationLock: 1.1f));
        clock.Add(at + WailingAfter, () =>
        {
            var spreadsFirst = wailing.Order == AmrWail.SpreadFirst;
            foreach (var member in world.Party.ActiveMembers()) member.AddStatus(StatusId.ScatteredWailing, spreadsFirst ? first : second);
            foreach (var role in wailing.StacksOn) world.Party.Living(role)?.AddStatus(StatusId.IntensifiedWailing, spreadsFirst ? second : first);
        });
    }

    private void HauntingCry(float at) => clock.Add(at, () => shishio?.Cast(ActionId.HauntingCry, animationLock: 1.1f));

    // UNVERIFIED: when the thralls come and leave.
    private const float ThrallsComeBefore = 1.9f, ThrallsLeaveAfter = 11.5f;

    private void Swipes(float at, AmrThrallSet set)
    {
        foreach (var thrall in set.Thralls)
        {
            SimEnemy? up = null;
            clock.Add(at - ThrallsComeBefore, () => up = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.DevilishThrall,
                NameId: BNpcNameId.DevilishThrall, Level: Level, EnemyList: EnemyListMode.Never, Placement: thrall.Stands)));
            clock.Add(at, () => up?.Cast(thrall.RightArm ? AmrShishioActions.RightSwipe : AmrShishioActions.LeftSwipe));
            clock.Add(at + ThrallsLeaveAfter, () => up?.FadeOut());
        }
    }

    private const float VortexGoesOnAfter = 9.2f;

    private void Vortex(float at, AmrVortex vortex)
    {
        clock.Add(at, () => shishio?.Cast(AmrShishioActions.Vortex[vortex].First));
        clock.Add(at + VortexGoesOnAfter, () => shishio?.Cast(AmrShishioActions.Vortex[vortex].Then));
    }

    private const int Reishos = 8;
    private const float ReishosApart = 2.05f, GhostsLeaveAfter = 1f;
    internal const float GhostsWalkAt = 2f;
    private bool ghostsWalk;

    // One ghost for each player, tethered to it, that walks at it from the first Reisho on.
    private void Ghosts(float come, float tethers, float firstReisho)
    {
        var last = firstReisho + (Reishos - 1) * ReishosApart;
        ghostsWalk = false;
        clock.Add(come, () =>
        {
            foreach (var (role, spot) in state.GhostsAt)
                state.Ghosts[role] = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.HauntingThrall, NameId: BNpcNameId.HauntingThrall, Level: Level,
                    EnemyList: EnemyListMode.Never, Placement: new Placement(spot.OnTheFloor(), 0f).Face(Vector3.Zero)));
        });
        clock.Add(tethers, () =>
        {
            foreach (var (role, ghost) in state.Ghosts)
                if (world.Party.Living(role) is { } member) world.Tether(ghost, member, TetherId.HauntingThrall, last - tethers);
        });
        clock.Add(firstReisho, () => ghostsWalk = true);
        for (var reisho = 0; reisho < Reishos; reisho++)
            clock.Add(firstReisho + reisho * ReishosApart, () =>
            {
                foreach (var ghost in state.Ghosts.Values) ghost?.Cast(AmrShishioActions.Reisho);
            });
        clock.Add(last + GhostsLeaveAfter, () =>
        {
            ghostsWalk = false;
            foreach (var ghost in state.Ghosts.Values) ghost?.FadeOut();
            state.Ghosts.Clear();
        });
    }

    // Straight at its player, right up to it, and gone with it.
    private void WalkTheGhosts()
    {
        foreach (var (role, ghost) in state.Ghosts.Where(one => world.Party.Living(one.Key) is null).ToList())
        {
            ghost?.FadeOut();
            state.Ghosts.Remove(role);
        }
        if (!ghostsWalk) return;
        foreach (var (role, ghost) in state.Ghosts)
            if (world.Party.Living(role) is { } member) ghost?.MoveTo(member.Position, GhostsWalkAt);
    }

    // Two towers for one player each, and two players who must be far from both and from each other.
    private void VengefulSouls(float at) => clock.Add(at, () =>
    {
        shishio?.TurnTo(North);
        shishio?.Cast(ActionId.VengefulSouls, animationLock: 1.1f);
        foreach (var tower in state.Towers) shishio?.CastFromHelper(AmrShishioActions.VermilionAura, at: new Placement(tower.OnTheFloor(), 0f));
        foreach (var (role, soul) in state.Souls)
        {
            if (soul != AmrSouls.Aura || world.Party.Living(role) is not { } member) continue;
            member.AttachLockonVfx(LockonId.StygianAura);
            shishio?.CastFromHelper(AmrShishioActions.StygianAura, member);
        }
    });

    public void Tick(float delta, float elapsed)
    {
        // With his target down he turns on the next.
        if (shishio is { Target: { } target } && !target.IsAlive() && Tank is not null)
        {
            if (follows) Follow();
            else shishio.SetTarget(Tank, follow: false);
        }
        WalkTheGhosts();
        swings.Tick();
        mistakes.Tick();
    }

    // A tower nobody stood in.
    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId == ActionId.VermilionAura && resolved.Hits.Count == 0) shishio?.CastFromHelper(AmrShishioActions.UnmitigatedExplosion);
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnStatusLost(StatusLost lost)
    {
        if (lost is not { Reason: StatusLossReason.Expired, Holder: ISimPartyMember }) return;
        if (lost.StatusId == StatusId.ScatteredWailing) shishio?.CastFromHelper(AmrShishioActions.UnnaturalAilment, lost.Holder);
        if (lost.StatusId == StatusId.IntensifiedWailing) shishio?.CastFromHelper(AmrShishioActions.UnnaturalForce, lost.Holder);
    }
}
