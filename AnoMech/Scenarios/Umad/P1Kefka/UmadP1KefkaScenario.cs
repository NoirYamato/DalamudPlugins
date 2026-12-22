using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadP1Constants;

namespace AnoMech.Scenarios.Umad.P1Kefka;

// Dancing Mad P1, Kefka, from the pull to his leaving for P2: two Revolting Ruins, the three Graven Images and what the
// statue behind him does through them, and Tele-trouncing, which plays in its own scenario on this one's Kefka. No health
// is played: he stands in the middle, on whichever tank last provoked him, and the phase runs on the fight's clock from
// the pull.
public sealed class UmadP1KefkaScenario : IScenario, IStartsFromAPart
{
    private static readonly float[] SwingsAt =
    [
        3.83f, 6.85f, 9.87f, 17.92f, 20.95f, 23.97f, 30.03f, 33.60f, 41.12f, 47.24f, 55.30f, 58.66f, 66.40f, 69.43f, 72.46f,
        75.49f, 81.56f, 89.63f, 92.67f, 100.75f, 103.78f, 106.85f, 109.87f, 112.90f, 115.93f, 118.96f, 121.99f, 125.02f,
        128.05f, 136.11f, 139.14f, 142.17f, 146.91f,
    ];
    // UNVERIFIED: his auto-attack's reach past both hitboxes.
    private const float AutoAttackReach = 3.5f;

    private static readonly (float At, uint Line)[] LinesAt =
    [
        (0.5f, P1Line.FirstTime), (10.4f, P1Line.MakePeace), (52.4f, P1Line.HookLineAndStinker),
        (77.4f, P1Line.OnlyJustBegun), (142.1f, P1Line.DidNotWork),
    ];

    public static readonly float[] RuinsAt = [10.98f, 93.01f];
    public const float SecondRuinAfter = 8.23f;
    private static readonly float[] PoofsAt = [25.35f, 76.59f];
    private static readonly float[] GravenImagesAt = [26.97f, 78.02f];
    private static readonly float[] LightsOfJudgmentAt = [58.45f, 128.23f];
    public static readonly float[] HyperdrivesAt = [66.59f, 68.68f, 70.77f, 136.36f, 138.49f, 140.61f];

    public const float PulseWaveTethersAt = 30.71f;
    public const float PulseWaveAt = 35.78f;

    private const float OrbsBeforeTheCast = 0.06f;
    public const float FirstMagicAt = 33.13f;
    public const float FirstFireAt = 38.94f;
    public const float SecondMagicAt = 49.39f;
    public const float ThirdIceAt = 83.13f;
    public const float MagicGoesOffAfter = 5f;

    public const float WaveCannonAt = 43.16f;
    private const float TowersAt = 43.78f;

    private const float TrapBarAt = 42.30f;
    public const float FirstTrapGivenAt = 45.29f;
    public static readonly float[] TrapStacksAt = [50.41f, 119.08f];
    private const float TrapPassesAfter = 0.58f;

    public static readonly float[] StatueTethersAt = [81.75f, 98.21f];
    public static readonly float[] GravitasAt = [88.25f, 106.74f];
    public static readonly float[] VitrophyresAt = [92.26f, 110.77f];
    public static readonly float[] CleavesAt = [102.15f, 115.2f];
    public const float CleaveWindUp = 5.2f;

    private const float PuddleShowsAfter = 0.7f;
    // UNVERIFIED: when a puddle starts to punish whoever is in it, when it can be taken and how long one left alone lasts.
    private const float PuddleHarmlessFor = 2.2f;
    public const float PuddlesPrimeAt = 115.9f;
    private const float PuddleGoesOffAfter = 1.2f;
    private const float PuddlesRunOutAt = 124.6f;
    private const float PuddleDespawnsAfter = 3f;
    private const float BotsKeepOffBy = 0.4f;

    public string Name => "Kefka";
    public IPhase Phase => UmadZone.P1;

    // The track, which starts with the pull, has come round once by Tele-trouncing.
    public float BgmSecondsAtStart => StartFromSetting.Of(settingsWindow.Overrides.StartFrom, UmadP1KefkaParts.All) switch
    {
        UmadP1KefkaPart.TeleTrouncing => teleTrouncing.BgmSecondsAtStart,
        var part => UmadP1KefkaParts.FightClock(part),
    };

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;

    private readonly UmadP1KefkaSettingsWindow settingsWindow = new();
    private readonly IReadOnlyList<IScenarioAi> strats = [new UmadP1KefkaLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private UmadP1KefkaState state = null!;
    private PhaseClock clock = null!;
    private IScenarioAi<UmadP1KefkaState>? strat;
    private SimEnemy? kefka;
    // Whom he was on before his current target, which Revolting Ruin's second hit goes to.
    private SimCharacter? lastTarget;
    private SimCharacter? target;
    // Invisible Graven Images, a statue's part each: they hold its tethers and cast from where it stands.
    private readonly List<SimEnemy> images = [];
    private readonly UmadP1Statues statues = new();
    private readonly List<Puddle> puddles = [];
    private int puddlesDropped;
    private readonly HashSet<PartyRole> trapped = [];
    private readonly UmadP1TeleTrouncingScenario teleTrouncing = new();
    private bool teleTrouncingPlays;

    internal UmadP1KefkaState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UmadP1KefkaState(world.Rng, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt);
        images.Clear();
        puddles.Clear();
        puddlesDropped = 0;
        trapped.Clear();
        lastTarget = target = null;
        teleTrouncingPlays = false;
        teleTrouncing.Clear();

        kefka = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP3, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, MathF.PI), LayoutId: BNpcLayoutId.KefkaP3));
        kefka?.SetProvokable(true);
        state.Kefka = kefka;
        for (var i = 0; i < PerRole.All.Count(); i++)
            if (SpawnGravenImage() is { } image) images.Add(image);
        statues.Stand(world, clock, state);
        world.Events.Add(0f, CarryTheTrap);

        strat = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<UmadP1KefkaState>)AiStrats[idx] : null;
        strat?.Run(state, world);

        TheBoss();
        GravenImageOne();
        GravenImageTwo();
        clock.Add(UmadP1KefkaParts.FightClock(UmadP1KefkaPart.TeleTrouncing), TeleTrouncing);
    }

    private static SimCharacter? Living(SimCharacter? character) => character is not null && character.IsAlive() ? character : null;

    private SimEnemy? SpawnGravenImage() => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.GravenImage, NameId: BNpcNameId.GravenImage, Level: 100, Targetable: false,
        EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper,
        Placement: new Placement(P1Geometry.PulseWaveStatue, 0f), LayoutId: BNpcLayoutId.GravenImage));

    public void Tick(float delta, float elapsed)
    {
        strat?.Tick(state, world, delta);
        if (teleTrouncingPlays)
        {
            teleTrouncing.Tick(delta, elapsed);
            return;
        }
        FaceTheTarget();
        TickPuddles();
    }

    private void FaceTheTarget()
    {
        if (kefka is not { Targetable: true } it || it.PacketSpawnPending) return;
        if (Living(it.Target) is not { } on)
        {
            if (LivingOrNext(UmadP1KefkaParts.StartsOn(state.StartsWith)) is { } next) it.SetTarget(next, follow: false);
            return;
        }
        if (on != target) (lastTarget, target) = (target, on);
        it.KeepFacing(on);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        Towers.ResolveTower(world, resolved, P1ActionId.Explosion, UmadP1Actions.UnmitigatedExplosion, minSoakers: 1);
        if (resolved.Action.ActionId != ActionId.DoubleTroubleTrapStack) return;
        foreach (var hit in resolved.Hits.OfType<ISimPartyMember>()) trapped.Add(hit.Role);
    }

    private void TheBoss()
    {
        foreach (var at in SwingsAt) clock.Add(at, Swing);
        foreach (var (at, line) in LinesAt) clock.Add(at, () => Say(line));
        foreach (var at in RuinsAt)
        {
            clock.Add(at, Ruin);
            clock.Add(at + SecondRuinAfter, SecondRuin);
        }
        foreach (var at in PoofsAt) clock.Add(at, () => kefka?.Cast(ActionId.KefkaPoof, animationLock: 1.1f));
        foreach (var at in GravenImagesAt) clock.Add(at, () => kefka?.Cast(ActionId.GravenImage, animationLock: 2.1f));
        foreach (var at in LightsOfJudgmentAt) clock.Add(at, () => kefka?.Cast(UmadP1Actions.LightOfJudgment));
        foreach (var at in HyperdrivesAt)
            clock.Add(at, () =>
            {
                if (Living(kefka?.Target) is { } on) kefka?.Cast(UmadP1Actions.Hyperdrive, on);
            });
    }

    // The battle talk names its speaker by entity id.
    private void Say(uint line)
    {
        if (kefka is { } it) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, 0x1BDBU, it.EntityId);
    }

    private void Swing()
    {
        if (kefka is not { Targetable: true } it || Living(it.Target) is not { } on) return;
        if (Vector2.Distance(Flat(it.Position), Flat(on.Position)) > it.HitboxRadius + on.HitboxRadius + AutoAttackReach) return;
        it.Cast(UmadActions.AutoAttack, on, animationVariation: 1);
    }

    private void Ruin()
    {
        if (kefka is not { } it || Living(it.Target) is not { } on) return;
        on.AttachLockonVfx(P1LockonId.TankBuster);
        it.Cast(UmadP1Actions.RevoltingRuin, on);
    }

    private void SecondRuin()
    {
        if (kefka is not { } it) return;
        var second = Living(lastTarget != it.Target ? lastTarget : null)
            ?? new[] { PartyRole.MainTank, PartyRole.OffTank }.Select(world.Party.Get).FirstOrDefault(tank => tank != it.Target && tank.IsAlive())
            ?? Living(it.Target);
        if (second is not null) it.Cast(UmadP1Actions.RevoltingRuinSecond, second);
    }

    private void GravenImageOne()
    {
        clock.Add(PulseWaveTethersAt, () => Tether(state.PulseWave, 0, P1Geometry.PulseWaveStatue, PulseWaveAt - PulseWaveTethersAt));
        clock.Add(PulseWaveAt, () => CastOn(UmadP1KefkaState.Seats(state.PulseWave), 0, UmadP1Actions.PulseWave));

        clock.Add(FirstMagicAt - OrbsBeforeTheCast, () =>
        {
            Orb(state.Ice[0].Orb, LockonId.ColdTrue, LockonId.ColdFalse);
            Orb(state.FirstFireOrb, LockonId.FireTrue, LockonId.FireFalse);
            ShowFire();
        });
        clock.Add(FirstMagicAt, () =>
        {
            kefka?.Cast(ActionId.MysteryMagic, animationLock: 3.1f);
            CastIce(state.Ice[0]);
        });
        clock.Add(FirstFireAt, FirstFire);

        clock.Add(TrapBarAt, () => kefka?.Cast(P1ActionId.DoubleTroubleTrap, animationLock: 3.1f));
        clock.Add(WaveCannonAt, WaveCannon);
        clock.Add(TowersAt, () =>
        {
            foreach (var tower in state.Towers)
                kefka?.CastFromHelper(UmadP1Actions.Explosion, at: new Placement(Lift(tower), 0f));
        });
        clock.Add(FirstTrapGivenAt, () => GiveTheTrap([state.TrapSupport, state.TrapDps], P1Duration.FirstTrap));

        clock.Add(SecondMagicAt - OrbsBeforeTheCast, () =>
        {
            Orb(state.Ice[1].Orb, LockonId.ColdTrue, LockonId.ColdFalse);
            Orb(state.SecondThunder.Orb, LockonId.LightningTrue, LockonId.LightningFalse);
        });
        clock.Add(SecondMagicAt, () =>
        {
            kefka?.Cast(ActionId.MysteryMagic, animationLock: 3.1f);
            CastIce(state.Ice[1]);
            CastThunder(state.SecondThunder);
        });
        for (var i = 0; i < TrapStacksAt.Length; i++)
        {
            var stack = i;
            clock.Add(TrapStacksAt[stack], TrapStacks);
            clock.Add(TrapStacksAt[stack] + TrapPassesAfter, () => PassTheTrap(stack));
        }
    }

    private void Orb(UmadOrb orb, uint whenTrue, uint whenFake) => kefka?.AttachLockonVfx(orb == UmadOrb.True ? whenTrue : whenFake);

    // A true Blizzard is cast where it goes off; a fake one shows on the other two quarters and goes off unshown.
    private void CastIce(IceRoll ice)
    {
        foreach (var quarter in ice.Quarters(real: true))
            kefka?.CastFromHelper(ice.Orb == UmadOrb.True ? UmadActions.BlizzardIIIBlowout : UmadActions.BlizzardIIIBlowoutLie, at: quarter);
        if (ice.Orb == UmadOrb.True) return;
        foreach (var quarter in ice.Quarters(real: false))
            kefka?.CastFromHelper(ActionId.BlizzardIIIBlowout_FakeOmen, at: quarter, animationLock: 1.1f);
    }

    private void CastThunder(ThunderRoll thunder)
    {
        for (var strip = 0; strip < UmadP1TeleTrouncingScenario.ThunderAnchors.Length; strip++)
        {
            if (thunder.IsReal(strip))
                kefka?.CastFromHelper(thunder.Orb == UmadOrb.True ? UmadActions.ThrummingThunderReal1 : UmadActions.ThrummingThunderReal2,
                    at: thunder.Strip(strip));
            else if (thunder.Orb == UmadOrb.Fake)
                kefka?.CastFromHelper(ActionId.ThrummingThunderIII_FakeOmen, at: thunder.Strip(strip), animationLock: 1.1f);
        }
    }

    private void ShowFire()
    {
        if (state.FirstFireShown == UmadP1Fire.Spread)
            foreach (var member in Members(PerRole.All)) member.AttachLockonVfx(LockonId.FireSpread);
        else
            foreach (var member in Members([state.FirstFireSupport, state.FirstFireDps])) member.AttachLockonVfx(LockonId.FireStack);
    }

    private void FirstFire()
    {
        var stacks = state.FirstFire == UmadP1Fire.Stack;
        foreach (var member in Members(stacks ? [state.FirstFireSupport, state.FirstFireDps] : PerRole.All))
            kefka?.CastFromHelper(stacks ? UmadActions.FlagrantFireStack : UmadActions.FlagrantFireSpread, member);
    }

    private void WaveCannon()
    {
        state.Towers.Clear();
        for (var i = 0; i < state.WaveCannon.Count && i < images.Count; i++)
        {
            if (world.Party.Get(state.WaveCannon[i]) is not { } member || !member.IsAlive()) continue;
            state.Towers.Add(Flat(member.Position));
            images[i].CastFromHelper(UmadP1Actions.WaveCannon, member,
                at: new Placement(P1Geometry.WaveCannonStatue, 0f).Face(member.Position));
        }
    }

    // A later start has the Trap still counting down on whoever the stacks before it would have passed it to.
    private void CarryTheTrap()
    {
        var passes = TrapStacksAt.Count(at => !clock.Plays(at + TrapPassesAfter));
        if (passes == 0) return;
        var (support, dps) = state.TrapHoldersAfter(passes);
        var gone = clock.Now - (TrapStacksAt[passes - 1] + TrapPassesAfter);
        GiveTheTrap([support, dps], TrapLastsAfter(passes - 1) - gone);
    }

    private static float TrapLastsAfter(int stack) => stack == 0 ? P1Duration.SecondTrap : P1Duration.ThirdTrap;

    private void GiveTheTrap(IReadOnlyList<PartyRole> holders, float lasts)
    {
        state.TrapHolders.Clear();
        foreach (var seat in holders)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive()) continue;
            member.AddStatus(StatusId.DoubleTroubleTrap, lasts);
            state.TrapHolders.Add(seat);
        }
    }

    // The second stack's hit sees the first's vulnerability, so standing in both is lethal.
    private void TrapStacks()
    {
        trapped.Clear();
        foreach (var holder in Members(state.TrapHolders).ToList()) kefka?.CastFromHelper(UmadActions.DoubleTroubleTrapStack, holder);
    }

    // To as many of those the stacks hit as held it.
    private void PassTheTrap(int stack)
    {
        var next = state.TrapPasses[stack].Where(seat => trapped.Contains(seat) && !state.TrapHolders.Contains(seat)).ToList();
        var passes = new List<PartyRole>();
        foreach (var holder in state.TrapHolders)
        {
            var picked = next.Where(seat => seat.IsDps() == holder.IsDps() && !passes.Contains(seat))
                .Concat(next.Where(seat => !passes.Contains(seat))).Cast<PartyRole?>().FirstOrDefault();
            if (picked is { } seat) passes.Add(seat);
        }
        GiveTheTrap(passes, TrapLastsAfter(stack));
    }

    private void GravenImageTwo()
    {
        clock.Add(ThirdIceAt - OrbsBeforeTheCast, () => Orb(state.Ice[2].Orb, LockonId.ColdTrue, LockonId.ColdFalse));
        clock.Add(ThirdIceAt, () =>
        {
            kefka?.Cast(ActionId.BlizzardIIIBlowout_Cast, animationLock: 3.1f);
            CastIce(state.Ice[2]);
        });
        for (var i = 0; i < StatueTethersAt.Length; i++)
        {
            var set = i;
            var meteors = state.Meteors[set];
            var stacks = UmadP1KefkaState.Other(meteors);
            clock.Add(StatueTethersAt[set], () =>
            {
                Tether(stacks, 0, P1Geometry.GravitasStatue, GravitasAt[set] - StatueTethersAt[set]);
                Tether(meteors, 4, P1Geometry.VitrophyreStatue, VitrophyresAt[set] - StatueTethersAt[set]);
            });
            clock.Add(GravitasAt[set], () => Gravitas(stacks));
            clock.Add(VitrophyresAt[set], () => Vitrophyres(meteors));
            clock.Add(CleavesAt[set], () => Cleave(state.Cleaves[set]));
        }
        clock.Add(PuddlesPrimeAt, () =>
        {
            foreach (var puddle in puddles)
            {
                puddle.Primed = true;
                if (puddle.KeptOff is { } keptOff) world.Obstacles.Remove(keptOff);
                puddle.Prop?.PlayBeat(0x0010, 0x0020);
            }
        });
        clock.Add(PuddlesRunOutAt, () =>
        {
            foreach (var puddle in puddles.ToList()) GoOff(puddle, UmadP1Actions.GravitationalExplosionLate);
        });
    }

    private void Gravitas(UmadP1Roles roles)
    {
        var spots = Members(UmadP1KefkaState.Seats(roles)).Select(member => Flat(member.Position)).ToList();
        CastOn(UmadP1KefkaState.Seats(roles), 0, UmadP1Actions.Gravitas);
        foreach (var spot in spots)
        {
            var puddle = new Puddle(spot, clock.Now);
            puddles.Add(puddle);
            world.Events.Add(PuddleShowsAfter, () => ShowPuddle(puddle));
            world.Events.Add(PuddleHarmlessFor - 0.1f, () =>
            {
                if (puddles.Contains(puddle)) puddle.KeptOff = world.Obstacles.Add(new CircleObstacle(puddle.Centre, P1Geometry.PuddleRadius + BotsKeepOffBy));
            });
        }
    }

    private void ShowPuddle(Puddle puddle)
    {
        if (!puddles.Contains(puddle)) return;
        var index = (uint)puddlesDropped++;
        puddle.Prop = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = P1EObjId.GravitasPuddle,
            EventId = EObjId.PropEventId,
            EntityId = P1EObjId.GravitasPuddleEntityIdBase + index,
            TargetableStatus = 5,
            Arg2 = ((P1EObjId.GravitasPuddleArg2Serial + index) << 16) | 0x3U,
            Placement = new Placement(Lift(puddle.Centre), 0f),
        });
    }

    // One each: two on the same player kill them, and one that reaches a puddle sets it off.
    private void Vitrophyres(UmadP1Roles roles)
    {
        var seats = UmadP1KefkaState.Seats(roles);
        var spots = Members(seats).Select(member => Flat(member.Position)).ToList();
        CastOn(seats, 4, UmadP1Actions.Vitrophyre);
        var verdicts = new Verdicts();
        foreach (var member in Members(PerRole.All))
            if (spots.Count(spot => Vector2.Distance(spot, Flat(member.Position)) < P1Geometry.MeteorRadius) > 1)
                verdicts.Kill(member, P1ActionId.Vitrophyre, "one Vitrophyre each");
        verdicts.Deal();
        foreach (var puddle in puddles.ToList())
            if (spots.Any(spot => Vector2.Distance(spot, puddle.Centre) < P1Geometry.MeteorRadius + P1Geometry.PuddleRadius))
                GoOff(puddle, UmadP1Actions.GravitationalExplosionEarly);
    }

    private void Cleave(UmadP1Half half)
    {
        var (action, facing) = half == UmadP1Half.West
            ? (UmadP1Actions.GravitationalWave, -MathF.PI / 2f)
            : (UmadP1Actions.IntemperateWill, MathF.PI / 2f);
        images.FirstOrDefault()?.CastFromHelper(action, at: new Placement(Vector3.Zero, facing));
    }

    private void TickPuddles()
    {
        foreach (var puddle in puddles.ToList())
        {
            if (clock.Now - puddle.DroppedAt < PuddleHarmlessFor) continue;
            var taken = Members(PerRole.All).Any(member => Vector2.Distance(Flat(member.Position), puddle.Centre) < P1Geometry.PuddleRadius);
            if (!puddle.Primed)
            {
                if (taken) GoOff(puddle, UmadP1Actions.GravitationalExplosionEarly);
                continue;
            }
            if (taken) puddle.TakenAt ??= clock.Now;
            if (clock.Now - puddle.TakenAt >= PuddleGoesOffAfter) GoOff(puddle, UmadP1Actions.GravityIII);
        }
    }

    private void GoOff(Puddle puddle, EnemyAction action)
    {
        if (!puddles.Remove(puddle)) return;
        if (puddle.KeptOff is { } keptOff) world.Obstacles.Remove(keptOff);
        kefka?.CastFromHelper(action, at: new Placement(Lift(puddle.Centre), 0f));
        if (puddle.Prop is not { } prop) return;
        prop.PlayBeat(0x0004, 0x0008);
        world.Events.Add(PuddleDespawnsAfter, prop.Despawn);
    }

    private void TeleTrouncing()
    {
        teleTrouncingPlays = true;
        var trap = (state.TrapHolders.Cast<PartyRole?>().FirstOrDefault(), state.TrapHolders.Skip(1).Cast<PartyRole?>().FirstOrDefault());
        state.TeleTrouncing = new UmadP1TeleTrouncingState(world.Rng.Fork("umad-p1-tele-trouncing"), settingsWindow.Overrides.TeleTrouncing(trap));
        teleTrouncing.Play(world, state.TeleTrouncing, strat is null ? null : new UmadP1TeleTrouncingLpduAi(),
            new UmadP1TeleTrouncingScenario.Standing(kefka, statues.Colossus, images));
    }

    private void Tether(UmadP1Roles roles, int firstImage, Vector3 statue, float lasts)
    {
        var seats = UmadP1KefkaState.Seats(roles);
        for (var i = 0; i < seats.Count && firstImage + i < images.Count; i++)
        {
            var image = images[firstImage + i];
            image.SetPosition(new Placement(statue, 0f));
            if (world.Party.Get(seats[i]) is { } member && member.IsAlive()) world.Tether(image, member, TetherId.GravenImage, duration: lasts);
        }
    }

    private void CastOn(IReadOnlyList<PartyRole> seats, int firstImage, EnemyAction action)
    {
        for (var i = 0; i < seats.Count && firstImage + i < images.Count; i++)
            if (world.Party.Get(seats[i]) is { } member && member.IsAlive()) images[firstImage + i].Cast(action, member);
    }

    private IEnumerable<SimCharacter> Members(IEnumerable<PartyRole> seats)
        => seats.Select(world.Party.Get).OfType<SimCharacter>().Where(member => member.IsAlive());

    private SimCharacter? LivingOrNext(PartyRole seat)
        => Living(world.Party.Get(seat)) ?? Members(PerRole.All).FirstOrDefault();

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);

    private sealed class Puddle(Vector2 centre, float droppedAt)
    {
        public Vector2 Centre { get; } = centre;
        public float DroppedAt { get; } = droppedAt;
        public SimEventObject? Prop { get; set; }
        public bool Primed { get; set; }
        // What walks the bots around it until it can be taken.
        public CircleObstacle? KeptOff { get; set; }
        public float? TakenAt { get; set; }
    }
}
