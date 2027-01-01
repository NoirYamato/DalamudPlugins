using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using P4Actions = AnoMech.Scenarios.Fru.P4UsurperOracle.FruP4Actions;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

// The Usurper and the Oracle together, from the Usurper's return to both falling: Materialization brings the Fragment of
// Fate, Drachen Armor with Akh Rhai and Edge of Oblivion, Darklit Dragonsong, a 7-1 Akh Morn and Morn Afah, Crystallize
// Time, a second 7-1 Akh Morn, Edge of Oblivion and Morn Afah, then both fall before the enrage. The Usurper swings at
// the main tank and her Great Wyrm at the off tank four times in the phase; the Oracle never does. Any hit on the
// Fragment but the ones it is meant to take fails the run.
public sealed partial class FruP4UsurperOracleScenario : IScenario, IStartsFromAPart
{
    public string Name => "Usurper and Oracle";
    public IPhase Phase => FruZone.P4;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly FruP4UsurperOracleSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new FruP4UsurperOracleLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public float BgmSecondsAtStart
        => FruP4UsurperOracleParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, FruP4UsurperOracleParts.All));

    // Every clear swings at these moments and no other: the Usurper on her target, the Great Wyrm on its own.
    // UNVERIFIED: whether a swing waits for its target to come into reach.
    public static readonly float[] SwingsAt = [22.37f, 25.40f, 28.43f, 63.21f];
    private const float MaterializationAt = 5.21f;
    private const float MaterializationLands = 8.20f;
    private const float TransformsAt = 14.37f;
    private const float WyrmSpawnsAt = 14.67f;
    // She comes on A or C facing the middle, turns to the main tank as she wakes, walks in after the party once Akh Rhai
    // has its spots and stands in the middle as Darklit Dragonsong comes.
    public const float UsurperTurnsAt = 11.5f;
    public const float UsurperWalksInAt = 22.9f;
    private const float UsurperWalksInTo = 3.5f;
    public const float UsurperInTheMiddle = 28.27f;
    public const float OracleTargetable = 25.47f;
    public static readonly float[] AkhMornAt = [65.77f, 148.46f];
    private const float AkhMornFirstHit = 4.85f;
    private const float AkhMornHitsEvery = 1.07f;
    public static readonly float[] MornAfahAt = [73.92f, 156.65f];
    public static readonly float[] MornAfahLands = [80.79f, 163.51f];
    private const float LastEdgeAt = 155.50f;
    public const float BothFall = 165.77f;
    // Said as the arena turns to Pandora's; the lines that follow her coming are not played.
    public const float YouEndureAt = 171.47f;

    private static readonly Vector3 OracleHides = new(3.54f, 0f, 0f);
    private static readonly Vector3 UsurperAkhMornSpot = new(-3.55f, 0f, 0f);
    private static readonly Vector3 OracleAkhMornSpot = new(3.53f, 0f, 0f);
    private static readonly Vector3 FragmentPosition = new(0f, 0f, -16f);
    // It takes every one of these and breaks on any other hit.
    private static readonly uint[] FragmentSurvives =
    [
        ActionId.DarklitDragonsong, ActionId.HallowedWingsLeft, ActionId.HallowedWingsRight, ActionId.CrystallizeTimeOracle,
        ActionId.Maelstrom, ActionId.TidalLightFirst, ActionId.TidalLightRest, ActionId.Quietus, ActionId.HallowedWingsKnockback,
        ActionId.EdgeOfOblivion,
    ];

    private SimWorld world = null!;
    private SimParty party = null!;
    private FruP4UsurperOracleState state = null!;
    private PhaseClock clock = null!;
    private IScenarioAi<FruP4UsurperOracleState>? ai;
    private SimEnemy? usurper, oracle, wyrm, fragment, gaia, ryne;
    private bool fragmentBroken;

    internal FruP4UsurperOracleState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new FruP4UsurperOracleState(world.Rng, party.PlayerRole, settingsWindow.Overrides, FruLpdu.SomberDanceTank(party));
        usurper = oracle = wyrm = fragment = gaia = ryne = null;
        fragmentBroken = false;
        ResetDarklit();
        ResetCrystallize();
        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<FruP4UsurperOracleState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        clock = new PhaseClock(world.Events, state.StartsAt);
        var pull = state.StartsWith == FruP4UsurperOraclePart.Pull;
        world.Events.Add(0f, SpawnUsurperAndOracle);
        if (!pull) world.Events.Add(0f, SpawnFragmentAndVisions);

        clock.Add(5.15f, () => FruBattleTalk.Say(world, FruBattleTalk.Line.SuchImpediments, UsurperBattleTalk, usurper));
        clock.Add(MaterializationAt, () => usurper?.Cast(P4Actions.Materialization));
        clock.Add(MaterializationLands, SpawnFragmentAndVisions);
        clock.Add(TransformsAt - 0.03f, () => BattleTalk(usurper, 0x5, UsurperBattleTalk));
        clock.Add(TransformsAt, TakeDragonForm);
        clock.Add(WyrmSpawnsAt, SpawnGreatWyrm);
        clock.Add(UsurperTurnsAt, () => usurper?.Face(LivingTank(PartyRole.MainTank)));
        clock.Add(UsurperWalksInAt, WalkIn);
        clock.Add(UsurperInTheMiddle, StandInTheMiddle);
        foreach (var at in SwingsAt) clock.Add(at, Swing);

        Opener();
        Darklit();
        AkhMornAndMornAfah(0);
        CrystallizeTime();
        AkhMornAndMornAfah(1);
        clock.Add(LastEdgeAt, EdgeOfOblivion);
        clock.Add(BothFall, Fall);
        clock.Add(YouEndureAt, () => FruBattleTalk.Say(world, FruBattleTalk.Line.YouEndure, UsurperBattleTalk));
    }

    public void Tick(float delta, float elapsed)
    {
        TickDarklit();
        TickCrystallize();
        ai?.Tick(state, world, delta);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        BreakFragmentOnAvoidableHit(resolved);
        // UNVERIFIED: no pull leaves a Darklit tower unsoaked; Light Rampant's punishment.
        Towers.ResolveTower(world, resolved, ActionId.BrightHunger, Actions.InescapableIllumination, minSoakers: 2);
    }

    public void OnTetherEnded(TetherEnded ended) => BreakChainsOnSnappedLink(ended);
    public void OnStatusAdded(StatusAdded added) => Lightsteeped.ExplodeFifthStack(world, added);
    public void OnStatusLost(StatusLost lost) => KillUncleansed(lost);

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private SimCharacter? LivingTank(PartyRole role) => Living(role) ?? Living(FruP4UsurperOracleState.OtherTank(role));

    // The Usurper comes on A or C facing the middle, on the main tank; the Oracle waits hidden beside the middle until
    // she shows. A later start finds the Usurper already in dragon form with her wyrm, the Oracle on the off
    // tank, and from Crystallize Time both on their Akh Morn spots.
    private void SpawnUsurperAndOracle()
    {
        var pull = state.StartsWith == FruP4UsurperOraclePart.Pull;
        var crystallize = state.StartsWith == FruP4UsurperOraclePart.CrystallizeTime;
        usurper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UsurperP4,
            NameId: BNpcNameId.Usurper,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Placement: crystallize ? new Placement(UsurperAkhMornSpot, -MathF.PI / 4) : pull ? UsurperComes(state) : new Placement(Vector3.Zero, MathF.PI),
            InitialModeAttributeFlags: 0xFC,
            LayoutId: LayoutId.UsurperP4,
            Statuses: pull ? null : [new(TransfigurationStatus, UsurperDragonTransformation)],
            ModelState: pull ? (byte)0 : (byte)0x4));
        oracle = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OracleP4,
            NameId: BNpcNameId.Oracle,
            Level: Level,
            Targetable: !pull,
            EnemyList: EnemyListMode.OnlyWhenVisible,
            Visibility: pull ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
            Placement: crystallize ? new Placement(OracleAkhMornSpot, MathF.PI / 4) : new Placement(OracleHides, MathF.PI / 4),
            LayoutId: LayoutId.OracleP4,
            Appearance: Appearance.Oracle));
        usurper?.SetTarget(LivingTank(PartyRole.MainTank), follow: false);
        oracle?.SetTarget(LivingTank(PartyRole.OffTank), follow: false);
        if (pull) return;
        ShowsHerDragonFormOnceThere();
        SpawnGreatWyrm();
        if (crystallize) wyrm?.SetPosition(new Placement(UsurperAkhMornSpot, -0.6f));
    }

    public static Placement UsurperComes(FruP4UsurperOracleState state)
        => state.UsurperOnC ? new Placement(new Vector3(0f, 0f, 10f), MathF.PI) : new Placement(new Vector3(0f, 0f, -10f), 0f);

    private void WalkIn()
    {
        if (usurper is not { } boss || boss.Position.LengthSquared() < 1f) return;
        var to = new Vector3(0f, 0f, MathF.Sign(boss.Position.Z) * UsurperWalksInTo);
        boss.MoveTo(to);
        wyrm?.MoveTo(to);
    }

    private void StandInTheMiddle()
    {
        if (usurper is not { } boss || boss.Position.LengthSquared() < 0.01f) return;
        boss.SetPosition(new Placement(Vector3.Zero, MathF.PI));
        MoveWyrmWithUsurper();
    }

    // Materialization brings the Fragment of Fate in the north and the Visions of Gaia and Ryne by it.
    // UNVERIFIED: that they appear as its bar ends.
    // TODO: the Fragment's HP bar empties when it's hit; a spawned enemy's HP can't be set.
    private void SpawnFragmentAndVisions()
    {
        if (fragment is not null) return;
        fragment = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.FragmentOfFate,
            NameId: BNpcNameId.FragmentOfFate,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Never,
            Placement: new Placement(FragmentPosition, 0f),
            DisplayFlags: 0x40003,
            LayoutId: LayoutId.FragmentOfFate,
            IsHostile: false,
            Statuses: [new(StatusId.Incurable)]));
        var afterDarklit = clock.Now >= 32.07f;
        gaia = SpawnVision(BNpcBaseId.VisionOfGaia, BNpcNameId.Gaia, Appearance.VisionOfGaia, new Placement(new Vector3(-0.71f, 0, -16), 1.22f),
            0x4020B, LayoutId.VisionOfGaia, afterDarklit ? (byte)0x1F : (byte)0x79);
        ryne = SpawnVision(BNpcBaseId.VisionOfRyne, BNpcNameId.Ryne, Appearance.VisionOfRyne, new Placement(new Vector3(0.71f, 0, -16), -0.84f),
            0x4020A, LayoutId.VisionOfRyne, afterDarklit ? (byte)0x05 : (byte)0x07);
    }

    // Spawned as they stand once shown: retail's DisplayFlags less the hidden-until-shown bit.
    private SimEnemy? SpawnVision(uint bnpcBaseId, uint nameId, NpcAppearance appearance, Placement placement, uint displayFlags, uint layoutId,
        byte modelState) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: bnpcBaseId,
        NameId: nameId,
        Level: Level,
        EnemyList: EnemyListMode.Never,
        Placement: placement,
        DisplayFlags: displayFlags,
        LayoutId: layoutId,
        IsHostile: false,
        Appearance: appearance,
        Statuses: [new(StatusId.Levitation, 200)],
        ModelState: modelState));

    // The client drops a form sent before it has her, so a later start sends it once she's there.
    private void ShowsHerDragonFormOnceThere()
    {
        if (usurper is not { PacketSpawnFailed: false } boss) return;
        if (boss.PacketSpawnPending) world.Events.Add(0.05f, ShowsHerDragonFormOnceThere);
        else boss.ActorControl.Transform(UsurperDragonBNpcState);
    }

    private void TakeDragonForm()
    {
        usurper?.ActorControl.Transform(UsurperDragonBNpcState);
        usurper?.AddStatus(TransfigurationStatus, statusParam: UsurperDragonTransformation);
        usurper?.SetModelState(4);
    }

    private void SpawnGreatWyrm()
    {
        if (wyrm is not null || usurper is null) return;
        wyrm = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.GreatWyrm,
            NameId: BNpcNameId.GreatWyrm,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: new Placement(usurper.Position, usurper.Rotation)));
        wyrm?.SetTarget(LivingTank(PartyRole.OffTank), follow: false);
    }

    // The Usurper on the main tank and her wyrm on the off tank, at once.
    private void Swing()
    {
        if (usurper is { } boss && LivingTank(PartyRole.MainTank) is { } mainTank) boss.Cast(P4Actions.UsurperAutoAttack, mainTank);
        if (wyrm is { } dragon && LivingTank(PartyRole.OffTank) is { } offTank) dragon.Cast(P4Actions.WyrmAutoAttack, offTank);
    }

    private void BattleTalk(SimEnemy? speaker, uint line, uint nameId)
    {
        if (speaker is not null) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, nameId, speaker.EntityId);
    }

    private void EdgeOfOblivion()
    {
        fragment?.Cast(Actions.EdgeOfOblivion);
        fragment?.CastFromHelper(Actions.EdgeOfOblivionAnimation);
    }

    private void BreakFragmentOnAvoidableHit(ActionResolved resolved)
    {
        if (fragmentBroken || fragment is null || !resolved.NpcHits.Contains(fragment) || FragmentSurvives.Contains(resolved.Action.ActionId)) return;
        fragmentBroken = true;
        world.Fail($"{Natives.Data.ActionName(resolved.Action.ActionId)} hit the Fragment of Fate");
    }

    // Each boss's Akh Morn falls four times on its own tank. In 7-1 one tank takes one boss's alone and the other tank
    // takes the other's with the rest of the party. Morn Afah, after it, is shared by everyone on the Usurper's tank.
    private void AkhMornAndMornAfah(int round)
    {
        var at = AkhMornAt[round];
        clock.Add(at - 0.1f, () => BattleTalk(usurper, 0x35, BNpcNameId.UsurperAndOracle));
        clock.Add(at, () => usurper?.Cast(ActionId.AkhMornUsurper, animationLock: 4.1f));
        clock.Add(at, () => usurper?.VoiceLine(VoiceLineId.AkhMorn));
        clock.Add(at, () => oracle?.Cast(ActionId.AkhMornOracle, animationLock: 4.1f));
        for (var hit = 0; hit < 4; hit++)
            clock.Add(at + AkhMornFirstHit + AkhMornHitsEvery * hit, AkhMorn);
        clock.Add(MornAfahAt[round], () => usurper?.Cast(P4Actions.MornAfahCast));
        clock.Add(MornAfahAt[round], () => oracle?.Cast(P4Actions.OracleMornAfahCast));
        clock.Add(MornAfahLands[round], MornAfah);
    }

    private void AkhMorn()
    {
        if (LivingTank(PartyRole.MainTank) is { } mainTank)
            usurper?.CastFromHelper(Actions.AkhMornUsurperHit, mainTank, at: mainTank.Placement());
        if (LivingTank(PartyRole.OffTank) is { } offTank)
            oracle?.CastFromHelper(Actions.AkhMornOracleHit, offTank, at: offTank.Placement());
    }

    private void MornAfah()
    {
        if (LivingTank(PartyRole.MainTank) is { } mainTank)
            usurper?.CastFromHelper(P4Actions.MornAfah, mainTank, at: mainTank.Placement());
    }

    // Both go down before the enrage, as every clear has them; the cutscene to Pandora is not played.
    private void Fall()
    {
        usurper?.Defeat(3f);
        oracle?.Defeat(3f);
        wyrm?.Despawn();
        wyrm = null;
    }

    // Retail's move to a spot: the actor turns to it and plays the move's action aimed there, the server puts it on the
    // spot ~0.6 s later still facing the way it went, and it turns after.
    private static void TurnToward(SimEnemy? boss, Vector3 point)
    {
        if (boss is null) return;
        var travel = point - boss.Position;
        boss.SetRotation(MathF.Atan2(travel.X, travel.Z));
    }

    private static void MoveFacingTravel(SimEnemy? boss, Vector3 to)
    {
        if (boss is null) return;
        var travel = to - boss.Position;
        boss.SetPosition(new Placement(to, MathF.Atan2(travel.X, travel.Z)));
    }

    private void MoveWyrmWithUsurper()
    {
        if (usurper is { } boss) wyrm?.SetPosition(new Placement(boss.Position, boss.Rotation));
    }
}
