using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;

namespace AnoMech.Scenarios.Dsr;

// Haurchefant under Ser Zephirin's Spear of the Fury, beside the Planar Prison of P1's intermission and of the rewind: he
// runs in, takes the throw and holds the spear off, and its shockwaves reach the whole arena. Held up by a tank's limit
// break 3 he lasts until the spear breaks; without one he falls to its seventh shockwave. Times count from the prison's
// cast. One per run.
public sealed class DsrHaurchefant(SimWorld world)
{
    public static readonly Placement ZephirinStands = new(new Vector3(22f, 0f, 0f), -MathF.PI / 2f);
    public static readonly Placement Stands = new(Vector3.Zero, MathF.PI / 2f);
    public static readonly Placement SpearStands = new(new Vector3(1f, 0f, 0f), -MathF.PI / 2f);

    public const uint BNpcBaseId = 13117;
    public const uint NameId = 1455;
    public const uint SpearBNpcBaseId = 11810;
    public const uint SpearNameId = 11320;

    // UNVERIFIED: his armour, sword and shield, which the game's sheet gives.
    private static readonly NpcAppearance Looks = new(Customize:
        [2, 0, 1, 75, 3, 2, 2, 1, 0, 146, 154, 25, 96, 6, 2, 146, 2, 5, 3, 0, 0, 50, 1, 50, 0, 0]);

    public const uint LookOut = 13578;
    public const uint Fall = 13579;

    public static class StatusId
    {
        // The poses his params pick, and what stops some of his healing: less of it while a limit break holds him up.
        public const ushort Holds = 2193;
        public const ushort HoldsParam = 294;
        public const ushort Falters = 2056;
        public const ushort FaltersParam = 295;
        public const ushort Falls = 2659;
        public const ushort FallsParam = 2228;
        public const ushort HpRecoveryDown = 2978;
        public const ushort HpRecoveryDownWhileHeldUp = 2977;
        public const float HpRecoveryDownLasts = 60f;
    }

    private const byte Kneels = 0x1B;
    private const ushort RunsIn = 4563;

    private const uint SpearOfTheFuryId = 0x62E2;
    private const uint ShockwaveId = 0x62E3;
    private const uint ShockwaveWhileHeldUpId = 0x6318;

    public const float SpearHitsAt = 9.98f;
    public const float StruckAt = 10.74f;
    public const float ZephirinLeavesAt = 33.09f;
    private const float SpearBar = 9.7f;
    private const float ZephirinRisesAt = -2.23f;
    private const float SpearComesAt = -0.28f;
    private const float KneelsAt = 7.04f;
    private const float RunsInAt = 7.13f;
    private const float SaysLookOutAt = 7.17f;
    private const float TargetableAt = 9.09f;
    public const float FallsAt = 18.62f;
    private const float FaltersAt = 15.42f;

    private const float ShockwavesFrom = 11.81f;
    private const float ShockwavesEvery = 1.069f;
    private const int ShockwavesUntilHeFalls = 7;
    private const int ShockwavesUntilTheSpearIsHit = 27;
    // What each takes off him as he falls: the last leaves nothing.
    private const float ShockwaveTakes = 0.15f;
    private const float HealthFollowsAShockwave = 0.4f;

    // The spear crosses the arena to Haurchefant, who alone takes it.
    public static readonly EnemyAction SpearOfTheFury = new(SpearOfTheFuryId)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage(Severity.Lethal), OnNpcs(BNpcBaseId, Damage())],
        Timing = new() { ImpactDelay = 1.06f },
        DeathExplanation = "in Ser Zephirin's Spear of the Fury line",
    };

    public static readonly EnemyAction Shockwave = new(ShockwaveId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), OnNpcs(BNpcBaseId, Damage())],
        Timing = new() { ImpactDelay = 0.58f },
    };

    public static readonly EnemyAction ShockwaveWhileHeldUp = Shockwave with { ActionId = ShockwaveWhileHeldUpId };

    public SimEnemy? Zephirin { get; private set; }
    public SimEnemy? Haurchefant { get; private set; }
    public SimEnemy? Spear { get; private set; }

    public bool HeldUp { get; private set; }

    // The whole of it on the phase's clock, with the prison cast at `at`. `heldUp` says, as the spear has struck him,
    // whether a limit break holds him up; the first two come at their own times before that, out of sight. A run that
    // starts inside it finds the three as they stand by then, and a spear that has landed already held off.
    public void Play(PhaseClock clock, float at, float zephirinComes, float haurchefantComes, Func<bool>? heldUp = null)
    {
        clock.Add(at + zephirinComes, () => Zephirin = DsrKnights.Zephirin.Spawn(world, ZephirinStands, SpawnVisibility.HiddenUntilShown));
        clock.Add(at + ZephirinRisesAt, () => DsrKnights.Rises(world, Zephirin));
        clock.Add(at, () => Zephirin?.Cast(SpearOfTheFury));
        clock.Add(at + SpearComesAt, SpawnTheSpear);
        clock.Add(at + haurchefantComes, () => SpawnHaurchefant(SpawnVisibility.HiddenUntilShown));
        clock.Add(at + KneelsAt, () => Haurchefant?.SetModelState(Kneels));
        clock.Add(at + RunsInAt, () => Haurchefant?.PlayActionTimeline(RunsIn));
        clock.Add(at + SaysLookOutAt, () => Says(LookOut));
        clock.Add(at + TargetableAt, () => Haurchefant?.SetTargetable(true));
        clock.Add(at + SpearHitsAt, () => DsrKnights.Zephirin.Says(Fall));
        clock.Add(at + StruckAt, () =>
        {
            HeldUp = heldUp?.Invoke() ?? false;
            Struck(StatusId.HpRecoveryDownLasts);
            HoldsTheSpearOff(clock, at);
        });
        clock.Add(at + ZephirinLeavesAt, () => DsrKnights.Leaves(world, Zephirin));

        PickUp(clock, at, zephirinComes, haurchefantComes);
    }

    public void Says(uint yell) => NpcYells.Say(yell, NameId, "Haurchefant");

    private void PickUp(PhaseClock clock, float at, float zephirinComes, float haurchefantComes)
    {
        if (!clock.Plays(at + zephirinComes) && clock.Plays(at + ZephirinLeavesAt))
        {
            Zephirin = DsrKnights.Zephirin.Spawn(world, ZephirinStands);
            if (!clock.Plays(at) && clock.Plays(at + SpearBar))
                world.Events.Add(0f, () => DsrKnights.OnceThere(world, Zephirin,
                    () => Zephirin?.Cast(SpearOfTheFury with { Cast = SpearOfTheFury.Cast with { CastSecondsOverride = at + SpearBar - clock.Now } })));
        }
        if (!clock.Plays(at + SpearComesAt)) SpawnTheSpear();
        if (clock.Plays(at + haurchefantComes)) return;
        SpawnHaurchefant(clock.Plays(at + RunsInAt) ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
            clock.Plays(at + KneelsAt) ? (byte)0 : Kneels, targetable: !clock.Plays(at + TargetableAt));
        if (clock.Plays(at + StruckAt)) return;
        HeldUp = true;
        Struck(at + StruckAt + StatusId.HpRecoveryDownLasts - clock.StartsAt);
        HoldsTheSpearOff(clock, at);
    }

    private void SpawnTheSpear() => Spear = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: SpearBNpcBaseId, NameId: SpearNameId,
        Level: DsrConstants.Level, EnemyList: EnemyListMode.Manual, Placement: SpearStands));

    private void SpawnHaurchefant(SpawnVisibility visibility, byte modelState = 0, bool targetable = false)
        => Haurchefant = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId, NameId: NameId, Level: DsrConstants.Level,
            Targetable: targetable, EnemyList: EnemyListMode.Never, Visibility: visibility, Placement: Stands, IsHostile: false,
            Appearance: DsrKnights.DressedByTheSheet(BNpcBaseId, Looks),
            ModelState: modelState));

    private void Struck(float recoveryDownLasts)
    {
        Haurchefant?.AddStatus(StatusId.Holds, statusParam: StatusId.HoldsParam);
        Haurchefant?.AddStatus(HeldUp ? StatusId.HpRecoveryDownWhileHeldUp : StatusId.HpRecoveryDown, recoveryDownLasts);
    }

    public void Falters() => Haurchefant?.AddStatus(StatusId.Falters, statusParam: StatusId.FaltersParam);

    private void HoldsTheSpearOff(PhaseClock clock, float at)
    {
        foreach (var wave in Enumerable.Range(0, HeldUp ? ShockwavesUntilTheSpearIsHit : ShockwavesUntilHeFalls))
        {
            var hits = at + ShockwavesFrom + wave * ShockwavesEvery;
            clock.Add(hits, () => Spear?.Cast(HeldUp ? ShockwaveWhileHeldUp : Shockwave));
            if (!HeldUp) clock.Add(hits + HealthFollowsAShockwave, () => DsrHealth.Show(world, Haurchefant, MathF.Max(0f, 1f - (wave + 1) * ShockwaveTakes)));
        }
        if (HeldUp) return;

        clock.Add(at + FaltersAt, Falters);
        clock.Add(at + FallsAt, () =>
        {
            Haurchefant?.RemoveStatus(StatusId.Falters);
            Haurchefant?.RemoveStatus(StatusId.Holds);
            Haurchefant?.RemoveStatus(StatusId.HpRecoveryDown);
            Haurchefant?.AddStatus(StatusId.Falls, statusParam: StatusId.FallsParam);
        });
        clock.Add(at + 20.63f, () => Haurchefant?.SetTargetable(false));
        clock.Add(at + 23.4f, () => Spear?.FadeOut());
        clock.Add(at + 24.5f, () => Haurchefant?.FadeOut());
    }
}
