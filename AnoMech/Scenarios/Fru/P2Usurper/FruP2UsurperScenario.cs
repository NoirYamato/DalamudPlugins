using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2Usurper.FruP2Constants;
using Actions = AnoMech.Scenarios.Fru.FruActions;
using P2Actions = AnoMech.Scenarios.Fru.P2Usurper.FruP2Actions;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// The Usurper of Frost's phase, from her arrival to the ice veil's fall: Quadruple Slap, Diamond Dust, Hallowed Ray,
// Mirror, Mirror with the first Banish III, Light Rampant with the second, the House of Light, then Absolute Zero and
// the crystals' intermission. No health is played: the crystals of light fall on the fight's times, one after another,
// and the veil as Gaia's Icecrusher lands. She swings at the main tank between her casts while she can be targeted.
public sealed partial class FruP2UsurperScenario : IScenario, IStartsFromAPart
{
    public string Name => "Usurper of Frost";
    public IPhase Phase => FruZone.P2;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly FruP2UsurperSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new FruP2UsurperLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public float BgmSecondsAtStart => FruP2UsurperParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, FruP2UsurperParts.All));

    private const float SwingEvery = 3.03f;
    // Her swings after these come no later than the logs': a dash's 0.87 s after it starts, Banish III's 1.2 s and the
    // House of Light's 2.9 s after they go off.
    private const float DashLock = 0.8f;
    private const float BanishLock = 1.1f;
    private const float HouseOfLightLock = 2.8f;
    private const float Targetable = 4.06f;
    private const float FirstSlap = 10.30f;
    private const float SecondSlap = 16.94f;
    // A carried status runs from when it showed: the first Quadruple Slap's vulnerability with its hit, Light
    // Rampant's last Lightsteeped stack with the House of Light's.
    private const float SlapVulnerabilityShowed = 16.03f;
    private const float LastLightsteepedShowed = 171.4f;
    private const float LightsteepedSeconds = 36f;
    private const int StacksAfterLightRampant = 4;

    private SimWorld world = null!;
    private SimParty party = null!;
    private FruP2UsurperState state = null!;
    private PhaseClock clock = null!;
    private BossAutoAttacks autos = null!;
    private SimEnemy? usurper;
    private SimCharacter? rayGoesAt;

    internal FruP2UsurperState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        var chainRing = selectedAi is { } strat && strat < AiStrats.Count && AiStrats[strat] is P2LightRampant.IFruP2LightRampantChainRing ring
            ? ring.ClockwiseRing : null;
        state = new FruP2UsurperState(world.Rng, party.PlayerRole, settingsWindow.Overrides, chainRing);
        usurper = null;
        rayGoesAt = null;
        ResetDiamondDust();
        ResetMirrorMirror();
        ResetLightRampant();
        ResetIntermission();
        world.BotAttacks.Spares = (_, enemy) => darkCrystals.Contains(enemy);
        world.BotAttacks.First = enemy => lightCrystals.Contains(enemy);
        autos = new BossAutoAttacks(world, () => usurper, P2Actions.AutoAttack, SwingEvery, SwingEvery);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP2UsurperState>)AiStrats[idx]).Run(state, world);

        clock = new PhaseClock(world.Events, state.StartsAt);
        world.Events.Add(0f, SpawnUsurper);
        if (state.StartsWith == FruP2UsurperPart.Pull) world.Events.Add(0f, () => new FightSoFar(world, FruFightSoFar.ThroughTheFatebreaker).Show([usurper]));
        else world.Events.Add(0f, PickUpMidPhase);

        clock.Add(0.6f, () => usurper?.SetModelState(4));
        clock.Add(Targetable, () => usurper?.SetTargetable(true));
        clock.Add(Targetable, () => TakesHerTarget(follow: false));
        clock.Add(Targetable, () => autos.HoldUntil(clock.RunTime(22.50f)));
        clock.Add(FirstSlap, FirstQuadrupleSlap);
        clock.Add(SecondSlap, () => usurper?.Cast(P2Actions.QuadrupleSlapSecond, usurper.Target));
        clock.Add(25.6f, () => autos.HoldUntil(clock.RunTime(78.26f)));

        DiamondDust();

        clock.Add(78.26f, SignForTheRay);
        clock.Add(78.35f, () => usurper?.Cast(P2Actions.HallowedRayCast));
        clock.Add(78.35f, () => autos.HoldUntil(clock.RunTime(86.32f)));
        clock.Add(HallowedRayAt - TurnBeforeTheRay, TurnForTheRay);
        clock.Add(HallowedRayAt, () => usurper?.Cast(P2Actions.HallowedRay));
        clock.Add(HallowedRayAt + 1.6f, () => TakesHerTarget(follow: false));

        MirrorMirror();
        LightRampant();
        Intermission();
        Lines();
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        LeaveStarWhereFrigidStoneLanded(resolved);
        PunishUnsoakedTowers(resolved);
    }

    public void OnTetherEnded(TetherEnded ended) => BreakChainsOnSnappedLink(ended);

    public void OnStatusAdded(StatusAdded added) => Lightsteeped.ExplodeFifthStack(world, added);

    public void Tick(float delta, float elapsed)
    {
        autos.Tick();
        TickDiamondDust(elapsed);
        TickLightRampant(elapsed);
    }

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private List<SimCharacter> LivingMembers() => party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    // From the pull she arrives in the middle facing north. A later start finds her as the phase leaves her: in the
    // middle and on the main tank, turned to light from Mirror, Mirror on. Her form comes in the spawn itself: the
    // client drops what is sent before it has her.
    private void SpawnUsurper()
    {
        var light = state.StartsWith >= FruP2UsurperPart.MirrorMirror;
        var later = state.StartsWith != FruP2UsurperPart.Pull;
        usurper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UsurperP2,
            NameId: BNpcNameId.Usurper,
            Level: Level,
            Targetable: later,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            ModelCharaId: light ? ModelCharaId.UsurperLight : 0,
            InitialModeAttributeFlags: light ? (byte)0xFC : (byte)0xF0,
            LayoutId: LayoutId.UsurperP2,
            Statuses: light ? [new(TransfigurationStatus, UsurperLightTransformation)] : null,
            ModelState: later ? (byte)4 : (byte)0));
        if (usurper is not null && later) TakesHerTarget(follow: false);
    }

    // A later start sets up what the phase so far leaves: the first Quadruple Slap's vulnerability on the main tank as
    // Diamond Dust begins, Light Rampant's four Lightsteeped stacks on everyone as the intermission does, and her swings
    // as they would come.
    private void PickUpMidPhase()
    {
        var now = state.StartsAt;
        switch (state.StartsWith)
        {
            case FruP2UsurperPart.DiamondDust:
                Living(PartyRole.MainTank)?.AddStatus(P2StatusId.SlapVulnerability, SlapVulnerabilityShowed + P2Actions.SlapVulnerabilitySeconds - now);
                autos.HoldUntil(clock.RunTime(25.53f));
                break;
            case FruP2UsurperPart.MirrorMirror:
                autos.HoldUntil(clock.RunTime(86.32f));
                break;
            case FruP2UsurperPart.LightRampant:
                autos.HoldUntil(clock.RunTime(127.69f));
                break;
            case FruP2UsurperPart.Intermission:
                foreach (var member in LivingMembers())
                {
                    var stacks = member.AddStatus(StatusId.Lightsteeped, LastLightsteepedShowed + LightsteepedSeconds - now, statusParam: StacksAfterLightRampant);
                    if (usurper is not null) stacks.ShownAsFrom(usurper);
                }
                autos.HoldUntil(clock.RunTime(175.98f));
                break;
        }
    }

    private void TakesHerTarget(bool follow)
    {
        if (usurper is null || (Living(PartyRole.MainTank) ?? Living(PartyRole.OffTank)) is not { } tank) return;
        if (!follow) usurper.Follow(null);
        usurper.SetTarget(tank, follow: follow);
        usurper.KeepFacing(tank);
    }

    private void FirstQuadrupleSlap()
    {
        if (usurper?.Target is not { } tank || !tank.IsAlive()) return;
        tank.AttachLockonVfx(P2LockonId.QuadrupleSlap);
        usurper.Cast(P2Actions.QuadrupleSlap, tank);
    }

    // Hallowed Ray is her own beam, a line from her along her facing at one player, whom the sign over her names from the
    // start of its bar: the whole party shares it. The client draws the sign from her to that player, and plays the beam
    // along her model's facing, which takes a turn some frames to reach.
    private const float HallowedRayAt = 83.89f;
    private const float TurnBeforeTheRay = 0.1f;

    private void SignForTheRay()
    {
        rayGoesAt = Living(state.HallowedRay) ?? LivingMembers().FirstOrDefault();
        usurper?.AttachLockonVfx(P2LockonId.HallowedRay, rayGoesAt);
    }

    private void TurnForTheRay()
    {
        if (usurper is null || rayGoesAt is null) return;
        usurper.KeepFacing(null);
        usurper.Face(rayGoesAt.Position);
    }

    // Retail's move to a spot: the actor turns to it and plays the unnamed action aimed there, the server puts it on
    // the spot ~0.67 s later still facing the way it went, and it turns after.
    private static void DashStart(SimEnemy? who, Vector3 destination)
    {
        if (who is null) return;
        who.TurnTo(who.Placement().Face(destination).Rotation);
        who.Cast(ActionId.Unnamed, destination, animationLock: DashLock);
    }

    private static void DashArrive(SimEnemy? who, Vector3 destination)
        => who?.SetPosition(new Placement(destination, who.Rotation));

    private static float FacingTheMiddle(float eighths) => -eighths * MathF.PI / 4f;

    private static Vector3 OnRing(int eighth, float radius) => P2DiamondDust.FruP2DiamondDustState.Point(eighth, radius);

    // The cones go one on each of the caster's `count` nearest.
    private void HouseOfLightOnNearest(SimEnemy? caster, Vector3 from, int count)
    {
        if (caster is null) return;
        foreach (var target in LivingMembers().OrderBy(member => Vector3.DistanceSquared(member.Position, from)).Take(count))
            caster.CastFromHelper(Actions.HouseOfLightDiamondDust, at: new Placement(from, 0f).Face(target.Position));
    }
}
