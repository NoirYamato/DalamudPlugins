using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P4Eyes.DsrP4Constants;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

// The Eyes, from Nidhogg's fall to the last of his eyes going down: Haurchefant's and Ysayle's blessings, Resentment,
// Hatebound's chains with its two yellow and four blue orbs, four pairs of Mirage Dive, and one Steep in Rage.
// Clock 0 is both eyes moving out from Estinien; a whole run starts 12 s before it.
// The chains are the phase: a red and a blue player who touch trade them (DsrP4Chains), and what a hit does to an eye is
// down to the chain of whoever takes it (DsrP4EyesHealth). An eye still up as Nidhogg's Influence fills brings him back.
public sealed partial class DsrP4EyesScenario : IScenario, IStartsFromAPart
{
    public string Name => "The Eyes";
    public IPhase Phase => DsrZone.P4;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate(SettingsGrid.YourSeat()).Problems;
    private readonly DsrP4EyesSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new DsrP4EyesLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    // The track comes in 3.65 s into a whole run, after a silence.
    public const float MusicAt = -8.35f;
    public float BgmSecondsAtStart => MathF.Max(0f, StartsAt - MusicAt);
    private float StartsAt => DsrP4EyesParts.FightClock(settingsWindow.Overrides.Parts ?? StartFromSetting.Of(settingsWindow.Overrides.StartFrom, DsrP4EyesParts.All));

    public const float SoulsAt = 3.03f;
    public const float ResentmentAt = 10.25f;
    public const float HateboundAt = 15.64f;
    public const float OrbsAppearAt = 19.26f;
    public const float ChainsAt = 19.39f;
    public const float YellowGrowsAt = 21.95f;
    public const float YellowReadyAt = 24.97f;
    // UNVERIFIED: as long after its last growth as the blue orbs' is after theirs.
    public const float YellowGoesOffAt = 28.55f;
    public const float BlueGrowsAt = 24.97f;
    public const float BlueReadyAt = 30.97f;
    public const float BlueGoesOffAt = 34.55f;
    public const float MirageDiveAt = 41.71f;
    public static readonly float[] DivesAt = [45.50f, 50.63f, 55.76f, 60.88f];
    public const float SteepInRageAt = 64.71f;
    public const float GaugeStartsAt = 2.95f;
    public const float GaugeFullAt = 77.96f;

    // Both eyes at once, each at its own target however far.
    public static readonly float[] SwingsAt =
        [7.22f, 10.34f, 12.48f, 22.82f, 25.98f, 29.15f, 32.27f, 35.43f, 38.55f, 48.98f, 52.09f, 55.26f, 58.43f, 61.54f, 74.98f];
    private static readonly float[] RuinsAt = [6.10f, 11.41f, 18.72f, 23.89f, 29.06f, 34.32f, 42.78f, 47.86f, 53.16f, 58.33f, 66.77f, 71.86f];
    private static readonly float[] InstantRuinsAt = [15.56f, 39.62f, 63.60f];

    private SimWorld world = null!;
    private SimParty party = null!;
    private PhaseClock clock = null!;
    private DsrP4EyesState state = null!;
    private IScenarioAi<DsrP4EyesState>? ai;
    private DsrMistakes mistakes = null!;

    private SimEnemy? leftEye;
    private SimEnemy? rightEye;
    private SimEnemy? estinien;
    private SimEnemy? alphinaud;
    private SimEnemy? haurchefant;
    private SimEnemy? ysayle;
    private readonly List<SimEnemy> clones = [];
    private readonly List<SimTether> blessings = [];
    private DsrBackgroundBattle background = null!;

    internal DsrP4EyesState? State => state;
    internal DsrP4EyesHealth Health => health;
    internal PhaseClock Clock => clock;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new DsrP4EyesState(world.Rng, party.PlayerRole, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new DsrMistakes(world);
        state.Chains = new DsrP4Chains(world);
        state.Orbs = new DsrP4Orbs(world);
        leftEye = rightEye = estinien = alphinaud = haurchefant = ysayle = null;
        clones.Clear();
        blessings.Clear();
        ResetRules();
        ResetEnding();
        var strat = selectedAi is { } idx && idx < AiStrats.Count ? (DsrP4EyesLpduAi)AiStrats[idx] : null;
        ai = strat;
        strat?.Run(state, world);

        background = new DsrBackgroundBattle(world, clock, beatsFrom: clock.StartsAt);
        world.Events.Add(0f, () => background.Arrive(alreadyThere: true));
        background.Swing(clock.StartsAt, GaugeFills);
        world.Events.Add(0f, SpawnClones);
        if (state.StartsWith == DsrP4EyesPart.TheEyes) TheCutscene();
        else world.Events.Add(0f, () => PickUpMidPhase(strat));

        clock.Add(0f, MoveOut);
        clock.Add(0.76f, () => EachEye(eye => eye.SetModelState(0)));
        clock.Add(2.90f, () => alphinaud?.SetTargetable(false));
        clock.Add(GaugeStartsAt, EyesCanBeTargeted);
        clock.Add(2.98f, () => alphinaud?.MoveTo(P4Geometry.Alphinaud, P4Geometry.AlphinaudRuns, new Placement(P4Geometry.Alphinaud, 0f).Face(P4Geometry.LeftEye).Rotation));
        clock.Add(SoulsAt, Souls);
        clock.Add(SoulsAt + 0.1f, WhoMissedTheSouls);
        clock.Add(3.90f, SpiritsLeave);
        clock.Add(4.05f, EyesTakeTheirTanks);
        foreach (var at in SwingsAt) clock.Add(at, Swing);
        for (var i = 0; i < RuinsAt.Length; i++)
        {
            var ruin = i % 2 == 0 ? P4ActionId.RuinFirst : P4ActionId.RuinSecond;
            clock.Add(RuinsAt[i], () => Ruin(ruin));
        }
        foreach (var at in InstantRuinsAt) clock.Add(at, () => Ruin(P4ActionId.RuinInstant));
        clock.Add(ResentmentAt, () => estinien?.Cast(DsrP4Actions.Resentment));
        clock.Add(11.86f, () => estinien?.SetModelState(P4ModelState.EstinienInPain));

        clock.Add(HateboundAt, () => EachEye(eye => eye.Cast(P4ActionId.Hatebound)));
        clock.Add(OrbsAppearAt, state.Orbs.Appear);
        clock.Add(ChainsAt, () => DealChains(state.FirstReds, DsrP4Chains.LockedAsTheyAppear));
        clock.Add(YellowGrowsAt, () => state.Orbs.Grow(yellow: true, P4OrbScale.Grown));
        clock.Add(YellowReadyAt, () => state.Orbs.Grow(yellow: true, P4OrbScale.FullyGrown));
        clock.Add(BlueGrowsAt, () => state.Orbs.Grow(yellow: false, P4OrbScale.Grown));
        clock.Add(BlueReadyAt, () => state.Orbs.Grow(yellow: false, P4OrbScale.FullyGrown));
        clock.Add(YellowGoesOffAt, () => OrbsLeftUpGoOff(yellow: true));
        clock.Add(BlueGoesOffAt, () => OrbsLeftUpGoOff(yellow: false));

        clock.Add(MirageDiveAt, () => EachEye(eye => eye.Cast(P4ActionId.MirageDive)));
        for (var i = 0; i < DivesAt.Length; i++)
        {
            var dive = i;
            clock.Add(DivesAt[dive] - ClonesPlacedBefore, () => PlaceClones(dive));
            clock.Add(DivesAt[dive], Dive);
        }

        clock.Add(SteepInRageAt, () => EachEye(eye => eye.Cast(DsrP4Actions.SteepInRage)));
        Gauge();
        Enrage();
        Lines();
    }

    // The phase's silences and tracks that come at a set time; the last eye's fall and the enrage bring their own.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        if (StartsAt >= MusicAt) return;
        instanceWorld.Events.Add(0f, () => instanceWorld.SwitchBgm(P4BgmId.Silence));
        instanceWorld.Events.Add(MusicAt - StartsAt, () => instanceWorld.SwitchBgm(BgmId.TheEyes));
    }

    public void Tick(float delta, float elapsed)
    {
        state.Chains.Tick();
        state.Orbs.Tick();
        KeepTheEyesOnSomeone();
        TickHealth();
        mistakes.Tick();
        ai?.Tick(state, world, delta);
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    // Both eyes, but one that has fallen.
    private void EachEye(Action<SimEnemy> what)
    {
        if (health.LeftUp && leftEye is { } left) what(left);
        if (health.RightUp && rightEye is { } right) what(right);
    }

    // Nidhogg falls where P3 left him as Estinien, bound between the eyes, and the others come in.
    private void TheCutscene()
    {
        SimEnemy? nidhogg = null;
        clock.Add(-12f, () => nidhogg = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: DsrConstants.BNpcBaseId.NidhoggP3,
            NameId: DsrConstants.BNpcNameId.Nidhogg,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            LayoutId: LayoutId.NidhoggP3,
            Appearance: Appearance.Nidhogg)));
        clock.Add(-11.6f, () => nidhogg?.Defeat(corpseFadeDelay: 2.2f));
        clock.Add(-12f, () =>
        {
            SpawnEyes(P4Geometry.LeftEyeBegins, -MathF.PI / 4f, P4Geometry.RightEyeBegins, MathF.PI / 4f, SpawnVisibility.HiddenUntilShown, P4ModelState.EyesAtFirst);
            SpawnEstinien(SpawnVisibility.HiddenUntilShown, P4ModelState.EstinienAtFirst);
            SpawnAlphinaud(new Placement(P4Geometry.AlphinaudBlessed, MathF.PI), SpawnVisibility.HiddenUntilShown, targetable: true);
        });
        clock.Add(-9.32f, TetherTheEyes);
        clock.Add(-9.23f, () =>
        {
            foreach (var bound in new[] { leftEye, rightEye, estinien }) Warps.Play(world, bound, P4TimelineId.BoundOnesAppear);
        });
        clock.Add(-8.18f, () => Warps.Play(world, alphinaud, P4TimelineId.AlliesAppear));
        clock.Add(-4.33f, SpawnSpirits);
        clock.Add(-2.10f, Bless);
        clock.Add(-2.01f, () =>
        {
            Warps.Play(world, haurchefant, P4TimelineId.AlliesAppear);
            Warps.Play(world, ysayle, P4TimelineId.AlliesAppear);
        });
    }

    private void SpawnEyes(Vector3 left, float leftFacing, Vector3 right, float rightFacing, SpawnVisibility visibility, byte modelState)
    {
        leftEye = SpawnEye(P4BNpcBaseId.LeftEye, P4BNpcNameId.LeftEye, new Placement(left, leftFacing), visibility, modelState);
        rightEye = SpawnEye(P4BNpcBaseId.RightEye, P4BNpcNameId.RightEye, new Placement(right, rightFacing), visibility, modelState);
        state.LeftEye = leftEye;
        state.RightEye = rightEye;
        ShowHealth();
    }

    private SimEnemy? SpawnEye(uint bnpcBaseId, uint nameId, Placement placement, SpawnVisibility visibility, byte modelState)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: visibility,
            Placement: placement,
            ModelState: modelState));

    private void SpawnEstinien(SpawnVisibility visibility, byte modelState)
        => estinien = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P4BNpcBaseId.Estinien,
            NameId: P4BNpcNameId.Estinien,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Visibility: visibility,
            Appearance: Natives.Data.BNpcBase(P4BNpcBaseId.Estinien)?.Looks,
            ModelState: modelState));

    private void SpawnAlphinaud(Placement placement, SpawnVisibility visibility, bool targetable)
        => state.Alphinaud = alphinaud = SpawnAlly(P4BNpcBaseId.Alphinaud, P4BNpcNameId.Alphinaud, placement, visibility, targetable);

    private void SpawnSpirits()
    {
        haurchefant = SpawnAlly(P4BNpcBaseId.Haurchefant, P4BNpcNameId.Haurchefant, new Placement(P4Geometry.Haurchefant, 0f), SpawnVisibility.HiddenUntilShown, targetable: false);
        ysayle = SpawnAlly(P4BNpcBaseId.Ysayle, P4BNpcNameId.Ysayle, new Placement(P4Geometry.Ysayle, 0f), SpawnVisibility.HiddenUntilShown, targetable: false);
    }

    private SimEnemy? SpawnAlly(uint bnpcBaseId, uint nameId, Placement placement, SpawnVisibility visibility, bool targetable)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            Targetable: targetable,
            EnemyList: EnemyListMode.Never,
            Visibility: visibility,
            Placement: placement,
            IsHostile: false,
            Appearance: Natives.Data.BNpcBase(bnpcBaseId)?.Looks));

    // The dives' two, unseen but in the dive's own animation.
    private void SpawnClones()
    {
        for (var i = 0; i < 2; i++)
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: DsrConstants.BNpcBaseId.NidhoggClone,
                    NameId: DsrConstants.BNpcNameId.Nidhogg,
                    Level: Level,
                    EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.HiddenUntilShown,
                    Placement: new Placement(P4Geometry.ParkedClone, 0f),
                    LayoutId: LayoutId.NidhoggClone,
                    Appearance: Appearance.Nidhogg)) is { } clone)
                clones.Add(clone);
    }

    private void TetherTheEyes()
    {
        eyeTethers.Add(world.Tether(leftEye, estinien, P4TetherId.LeftEyeToEstinien));
        eyeTethers.Add(world.Tether(rightEye, estinien, P4TetherId.RightEyeToEstinien));
    }

    private void Bless()
    {
        if (Living(state.MarkedForFriendship) is { } marked)
        {
            blessings.Add(world.Tether(haurchefant, marked, P4TetherId.Blessing));
            marked.AttachLockonVfx(P4LockonId.Friendship);
        }
        if (alphinaud is not { } boy) return;
        blessings.Add(world.Tether(ysayle, boy, P4TetherId.Blessing));
        boy.AttachLockonVfx(P4LockonId.Devotion);
    }

    private void MoveOut()
    {
        leftEye?.Cast(DsrP4Actions.EyesMoveOut, P4Geometry.LeftEye);
        rightEye?.Cast(DsrP4Actions.EyesMoveOut, P4Geometry.RightEye);
        leftEye?.MoveTo(P4Geometry.LeftEye, P4Geometry.EyesMoveSpeed, MathF.PI / 2f);
        rightEye?.MoveTo(P4Geometry.RightEye, P4Geometry.EyesMoveSpeed, -MathF.PI / 2f);
    }

    private void EyesCanBeTargeted()
    {
        EachEye(eye => eye.SetVisibleInEnemyList(true));
        EachEye(eye => eye.SetTargetable(true));
    }

    // Haurchefant's lands round whoever is marked, Ysayle's round Alphinaud.
    private void Souls()
    {
        foreach (var tether in blessings) tether.Despawn();
        blessings.Clear();
        if (Living(state.MarkedForFriendship) is { } marked) haurchefant?.Cast(DsrP4Actions.SoulOfFriendship, marked);
        if (alphinaud is { } boy) ysayle?.Cast(DsrP4Actions.SoulOfDevotion, boy);
    }

    private void SpiritsLeave()
    {
        haurchefant?.FadeOut();
        ysayle?.FadeOut();
    }

    // Each its own tank, and no nearer to it: they stay where they are and only turn. A tank can take either by provoking.
    private void EyesTakeTheirTanks()
    {
        leftEye?.SetTarget(Living(PartyRole.MainTank), follow: false);
        rightEye?.SetTarget(Living(PartyRole.OffTank), follow: false);
        leftEye?.SetProvokable(true);
        rightEye?.SetProvokable(true);
    }

    private void KeepTheEyesOnSomeone()
    {
        if (clock.Now < 4.05f || leaving) return;
        EachEye(eye =>
        {
            if (eye.PacketSpawnPending) return;
            if (!eye.Target.IsAlive())
            {
                if (NextFor(eye) is not { } next) return;
                eye.SetTarget(next, follow: false);
            }
            eye.KeepFacing(eye.Target);
        });
    }

    private SimCharacter? NextFor(SimEnemy eye)
        => Living(eye == leftEye ? PartyRole.MainTank : PartyRole.OffTank)
           ?? Living(eye == leftEye ? PartyRole.OffTank : PartyRole.MainTank)
           ?? PerRole.All.Select(Living).FirstOrDefault(member => member is not null);

    private void Swing() => EachEye(eye =>
    {
        if (eye.Target is { } target && target.IsAlive()) eye.Cast(DsrP4Actions.AutoAttack, target);
    });

    private void Ruin(uint actionId)
    {
        var eye = health.LeftUp ? leftEye : health.RightUp ? rightEye : null;
        if (eye is not null) alphinaud?.Cast(actionId, eye);
    }

    private void DealChains(IReadOnlyCollection<PartyRole> reds, float lockedFor) => state.Chains.Deal(reds, leftEye, rightEye, lockedFor);

    private void Lines()
    {
        clock.Add(-7.24f, () => NpcYells.Say(P4YellId.Estinien, P4BNpcNameId.Alphinaud, "Alphinaud"));
        clock.Add(-4.20f, () => EstinienSays(P4YellId.OneLastFavor));
        clock.Add(-0.09f, () => EstinienSays(P4YellId.FinishMe));
        clock.Add(3.97f, () => EstinienSays(P4YellId.BeastSubdued));
        clock.Add(10.17f, () => EstinienSays(P4YellId.Scream));
    }

    private static void EstinienSays(uint yell) => NpcYells.Say(yell, P4BNpcNameId.Estinien, "Estinien");
}
