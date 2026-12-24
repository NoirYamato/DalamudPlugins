using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.Uwu.UwuUtils;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaState;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

// Ultima's phase, from Titan's fall to Ultima's: the limit breaks against Lahabrea's bits, Blight, Dark IV and Ultima,
// then Ultimate Predation, Annihilation and Suppression with the active phases between, Aetheric Boom and the Primal
// Roulette. It plays in parts (UwuP4Parts), each on its own clock from its start: a player's run starts at the "Start
// at" row's part and plays to the end, and a headless run can also end at an earlier one. No health is played: the
// bosses fall on the fight's times, and Ultima after the roulette. A mistake kills by the fight's own rule.
public sealed partial class UwuP4UltimaScenario : IScenario, IStartsFromAPart
{
    public string Name => "Ultima Weapon";
    public IPhase Phase => UwuZone.UltimaWeapon;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly UwuP4UltimaSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new UwuP4UltimaLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    // A bar decides its hits as it ends, 0.3 s short of the sheet's cast.
    public const float ThreeSecondBarDecides = 2.7f;
    public const float LandslideDecides = 1.9f;
    public const float LandslideCast = 2.23f;
    public const float WokenSecondSetDecides = LandslideCast + 1.7f;
    public const float FeatherRainDecides = 0.7f;
    public const float FeatherRainRadius = 3f;
    public const float LandslideHalfWidth = 3f;
    public const float LandslideLength = 40f;
    public const float CrimsonCycloneLength = 44f;
    public const float CrimsonCycloneHalfWidth = 9f;
    public const float CrossHalfWidth = 5f;
    public const float EruptionRadius = 8f;
    public const float RadiantPlumeRadius = 8f;
    public const float BombHitbox = 1.3f;
    public const float BuryRadius = 3f + BombHitbox;
    public const float BurstRadius = 5f + BombHitbox;
    public const float BurstAfterBury = 2.10f;
    public const float BurstDecides = 3.2f;
    // Reaches past their casters' hitboxes, as the game data gives them.
    public const float WickedWheelRadius = 7f + 1.7f;
    public const float SistersWheelRadius = 7f + 1.36f;
    public const float CeruleumVentRadius = 8f + 6f;
    public const float WickedTornadoOuter = 20f;

    private SimWorld world = null!;
    private SimParty party = null!;
    private UwuUtils utils = null!;
    private UwuP4UltimaState state = null!;
    private BossAutoAttacks autos = null!;
    private SimEnemy? ultima;
    private SimEnemy? garuda;
    private SimEnemy? ifrit;
    private SimEnemy? titan;
    private SimEnemy? suparna;
    private SimEnemy? chirada;
    private SimEventObject? arenaFloor;

    internal UwuP4UltimaState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        utils = new UwuUtils(world);
        state = new UwuP4UltimaState(world.Rng, party, settingsWindow.Overrides);
        ultima = garuda = ifrit = titan = suparna = chirada = null;
        arenaFloor = null;
        ultimaplasm.Clear();
        limitBreaks?.Dispose();
        limitBreaks = new TopP6LimitBreaks(world);
        limitBreaks.Resolved += OnLimitBreak;
        state.LimitBreaks = limitBreaks;
        autos = new BossAutoAttacks(world, () => ultima, Actions.UltimaAttack);
        var parts = state.Parts;
        DiagnosticLog.Info($"[UwuP4Ultima] Parts {parts.First} to {parts.Last}.");

        world.Events.Add(0f, () => arenaFloor = utils.SpawnArenaFloor());
        world.Events.Add(0f, () => SpawnTheBosses(parts.First));
        if (parts.First is UwuP4Part.BeyondLimits or UwuP4Part.Suppression)
            world.Events.Add(0f, () => new FightSoFar(world, new PhaseBefore(BNpcBaseId.Garuda) { Leaving = Leaving.Stays }, new PhaseBefore { Again = ifrit })
                .Show([ultima, titan], spent: [titan]));
        world.Events.Add(0f, GiveThermalLow);
        if (parts.First != UwuP4Part.BeyondLimits) world.Events.Add(0f, () => world.SwitchBgm(UltimasTrack));
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuP4UltimaState>)AiStrats[idx]).Run(state, world);

        if (parts.Plays(UwuP4Part.BeyondLimits)) BeyondLimits(parts.Start(UwuP4Part.BeyondLimits));
        if (parts.Plays(UwuP4Part.Predation)) Predation(parts.Start(UwuP4Part.Predation));
        if (parts.Plays(UwuP4Part.Annihilation)) Annihilation(parts.Start(UwuP4Part.Annihilation));
        if (parts.Plays(UwuP4Part.Suppression)) Suppression(parts.Start(UwuP4Part.Suppression));
        if (parts.Plays(UwuP4Part.AethericBoom)) AethericBoom(parts.Start(UwuP4Part.AethericBoom));
    }

    public const ushort UltimasTrack = 547;

    public void OnStatusLost(StatusLost lost)
    {
        SuperCyclone.FollowMesohigh(world, lost, garuda);
        if (lost is { StatusId: StatusId.ThermalLow, Reason: StatusLossReason.Removed }) ThermalLowCleansed(lost);
        if (lost is { StatusId: StatusId.ViscousAetheroplasm, Reason: StatusLossReason.Expired, Holder: ISimPartyMember })
            ultima?.CastFromHelper(Actions.ViscousAetheroplasm, lost.Holder);
        if (lost is { StatusId: StatusId.Doom, Reason: StatusLossReason.Expired, Holder: ISimPartyMember and SimCharacter doomed })
            DoomRunsOut(doomed);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action == Actions.Aetheroplasm) OrbWentOff(resolved);
        if (resolved.Action.ActionId == ActionId.MistralSongSuparnaChirada) SisterLeavesAWhirlwind(resolved);
        if (resolved.Action.ActionId is ActionId.SuperCyclone1 or ActionId.SuperCyclone2 or ActionId.SuperCyclone3) SuperCycloneBlowsThePlumes(resolved);
    }

    public void Tick(float delta, float elapsed)
    {
        limitBreaks?.Tick();
        TouchTheOrbs();
        TouchTheUltimaplasm();
        CircleTheRazorPlumes(delta);
        TouchTheRazorPlumes();
        TrackTheLightPillar();
        autos.Tick();
        if (ultima is not null) state.UltimaAt = Flat(ultima.Position);
        state.TitanAt = titan is { Dead: false } ? Flat(titan.Position) : null;
    }

    private void When(float time, Action act) => world.Events.Add(time, act);

    private SimCharacter? Get(PartyRole? role) => role is { } seat ? party.Get(seat) : null;

    

    private static Vector3 Ground(Vector2 at) => new(at.X, 0f, at.Y);

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);

    private static float FacingCentre(Vector2 from) => MathF.Atan2(-from.X, -from.Y);

    private static float Facing(Vector3 from, Vector3 to) => MathF.Atan2(to.X - from.X, to.Z - from.Z);

    // Ultima stands where the part before leaves it; the primals wait hidden, woken as they were absorbed.
    private void SpawnTheBosses(UwuP4Part first)
    {
        var shown = first != UwuP4Part.BeyondLimits;
        var at = first switch
        {
            UwuP4Part.BeyondLimits => UltimaActiveOne,
            UwuP4Part.Predation => new Vector2(0f, -8f),
            _ => Vector2.Zero,
        };
        ultima = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UltimaWeapon,
            NameId: BNpcNameId.UltimaWeapon,
            LayoutId: BNpcLayoutId.UltimaWeapon,
            Level: Level,
            Targetable: shown,
            Visibility: shown ? SpawnVisibility.Visible : SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(Ground(at), 0f),
            InitialModeAttributeFlags: 0x11,
            Statuses: shown ? WokenAtSpawn(isUltima: true) : null,
            AnimationState: shown ? AwakenedAnimationState : (byte)0));
        if (shown) TargetOn(PartyRole.MainTank);
        garuda = SpawnPrimal(BNpcBaseId.Garuda, BNpcNameId.Garuda, BNpcLayoutId.Garuda);
        ifrit = SpawnPrimal(BNpcBaseId.Ifrit, BNpcNameId.Ifrit, BNpcLayoutId.Ifrit);
        titan = SpawnPrimal(BNpcBaseId.Titan, BNpcNameId.Titan, BNpcLayoutId.Titan);
    }

    private SimEnemy? SpawnPrimal(uint baseId, uint nameId, uint layoutId) =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId,
            NameId: nameId,
            LayoutId: layoutId,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilShown,
            DisplayFlags: 0x60008,
            Placement: new Placement(Vector3.Zero, 0f),
            Statuses: WokenAtSpawn(isUltima: false),
            AnimationState: AwakenedAnimationState));

    private SimEnemy? SpawnSister(uint nameId, uint layoutId, Vector2 at) =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.SuparnaChirada,
            NameId: nameId,
            LayoutId: layoutId,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilShown,
            DisplayFlags: 0x60008,
            Engaged: false,
            Placement: new Placement(Ground(at), FacingCentre(at))));

    private void TargetableOn(PartyRole role, bool follow = false)
    {
        ultima?.SetTargetable(true);
        TargetOn(role, follow);
    }

    private void TargetOn(PartyRole role, bool follow = false)
    {
        if (ultima is null || Get(role) is not { } tank) return;
        ultima.SetTarget(tank, follow);
        ultima.KeepFacing(tank);
    }

    private static void Place(SimEnemy? enemy, Vector2 at, float rotation) => enemy?.SetPosition(new Placement(Ground(at), rotation));

    private static void WarpIn(SimEnemy? enemy) => enemy?.PlayActionTimeline(ActionTimelineId.WarpEnd);

    private static void WarpOut(SimEnemy? enemy) => enemy?.PlayActionTimeline(ActionTimelineId.WarpStart);

    private static void FliesOff(SimEnemy? enemy) => enemy?.PlayActionTimeline(ActionTimelineId.WarpStart2);

    private void FeatherRain(Func<SimEnemy?> caster, float targetAt, float castAt, IReadOnlyList<PartyRole> targets) =>
        utils.FeatherRain(caster, targetAt, castAt, targets,
            onTargeted: at => state.AddCircle(Flat(at), FeatherRainRadius, castAt + FeatherRainDecides));

    // The first five of `order` alive and not spared as the spots are taken.
    // UNVERIFIED why Annihilation's first passes over whom the first Mesohigh just hit (the ranged's 1 in 170 in the pulls).
    private void FeatherRain(Func<SimEnemy?> caster, float targetAt, float castAt, IReadOnlyList<PartyRole> order, Func<PartyRole?> spared) =>
        When(targetAt, () =>
        {
            var skip = spared();
            var targets = order.Where(role => role != skip && Get(role) is { } member && member.IsAlive()).Take(FeatherRainTargets).ToList();
            utils.FeatherRain(caster, 0f, castAt - targetAt, targets,
                onTargeted: at => state.AddCircle(Flat(at), FeatherRainRadius, castAt + FeatherRainDecides));
        });

    // Five lines then the woken five, from where he stands turned toward `aim` (his facing without one). Forewarned, the
    // party has known its lines since he took his spot.
    private void TitanLandslide(Vector3? aim, bool forewarned = false)
    {
        if (titan is not { Dead: false }) return;
        var rotation = aim is { } toward ? Facing(titan.Position, toward) : titan.Rotation;
        titan.SetPosition(new Placement(titan.Position, rotation));
        titan.Cast(Actions.LandslideTitanWoken);
        var origin = titan.Position;
        var now = world.Events.Elapsed;
        foreach (var offset in Geometry.TitanLandslideOffsets)
            titan.CastFromHelper(Actions.LandslideLine, at: new Placement(origin, rotation + offset));
        var second = Geometry.TitanLandslideAwakenOffsets.ToArray();
        if (!forewarned) AddTitansLines(Flat(origin), rotation, now);
        When(LandslideCast, () =>
        {
            foreach (var offset in second) titan?.CastFromHelper(Actions.LandslideAwaken, at: new Placement(origin, rotation + offset));
        });
    }

    private void AddTitansLines(Vector2 origin, float rotation, float castAt)
    {
        foreach (var offset in Geometry.TitanLandslideOffsets) AddLine(Ground(origin), rotation + offset, castAt + LandslideDecides);
        foreach (var offset in Geometry.TitanLandslideAwakenOffsets) AddLine(Ground(origin), rotation + offset, castAt + WokenSecondSetDecides);
    }

    private void AddLine(Vector3 origin, float rotation, float at) =>
        state.AddRect(Flat(origin), Bearing(180f - float.RadiansToDegrees(rotation)), LandslideLength, LandslideHalfWidth, at);

    private PartyRole? Rolled(int roll, Func<PartyRole, bool>? allowed = null)
    {
        var alive = PerRole.All.Where(role => Get(role) is { } member && member.IsAlive() && (allowed?.Invoke(role) ?? true)).ToList();
        return alive.Count == 0 ? null : alive[roll % alive.Count];
    }

    private void Tumults(float from, int count, float every)
    {
        for (var i = 0; i < count; i++) When(from + i * every, () => titan?.Cast(Actions.TumultTitan));
    }
}
