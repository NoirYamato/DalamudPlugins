using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;

namespace AnoMech.Scenarios.Dsr;

// Ser Charibert inside the Planar Prison, as P1's intermission and the rewind play it: Adelphel lends him his wings, and
// through Pure of Heart's long bar he cuts the two players nearest to him four times. Each cut leaves a Light Resistance
// Down that makes a second one kill, and a Skyblind that drops a circle where its holder stands as it runs out. Times
// count from the prison's cast. One per run; its scenario hands it every status lost.
public sealed class DsrBrightwings(SimWorld world)
{
    public static readonly Placement CharibertStands = new(new Vector3(-11f, 0f, 5f), MathF.PI / 2f);
    public static readonly Placement AdelphelStands = new(new Vector3(-11f, 0f, 11f), 0f);

    public static readonly float[] CutsAt = [15.86f, 20.90f, 25.93f, 30.96f];
    public const int BaitsPerCut = 2;
    public const float SkyblindShowsAfterACut = 0.4f;
    public const float SkyblindLasts = 5f;
    public const float PuddleRadius = 3f;
    public const float PuddleHitsAfterItsDrop = 2.5f + PuddleAfterSkyblind;

    public const float PureOfHeartAt = 0.54f;
    public const float PureOfHeartHitsAt = 36f;
    private const float PureOfHeartBar = 35.5f;

    private const uint BrightwingedFlightId = 0x6316;
    private const uint BrightwingId = 0x6319;
    private const uint SkyblindId = 0x631A;
    private const uint PureOfHeartId = 0x62E4;

    private const ushort LightResistanceDown = 2278;
    private const ushort Skyblind = 2661;
    private const ushort BrightwingedFortitude = 2660;
    private const ushort BrightwingedFury = 2664;

    // Adelphel stands bowed over his sword while his wings are lent.
    private const ushort Transfigured = 2056;
    private const ushort AdelphelBows = 438;
    private const byte AdelphelBowed = 5;

    private const float AdelphelBowsAt = 0.76f;
    private const float AdelphelRisesAt = 33.01f;
    private const float WingsLentAt = 0.8f;
    private const float WingsLast = 33f;
    private const float PuddleAfterSkyblind = 0.08f;

    // He keeps his back to Charibert.
    private static readonly EnemyAction BrightwingedFlight = new(BrightwingedFlightId) { Cast = new() { AnimationLock = 3.1f, FaceTarget = false } };

    // The thirty degrees each cut spans.
    private const float HalfAngle = MathF.PI / 12f;

    public static readonly EnemyAction Brightwing = new(BrightwingId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = HalfAngle },
        Effects =
        [
            Damage(VulnerableTo(LightResistanceDown)),
            ApplyStatus(LightResistanceDown, 17.96f),
            ApplyStatus(Skyblind, SkyblindLasts, atImpact: true),
        ],
        Timing = new() { ImpactDelay = SkyblindShowsAfterACut },
        DeathExplanation = "cut twice by Ser Charibert; each pair baits once and then keeps farther from him than the next",
    };

    public static readonly EnemyAction SkyblindBurst = new(SkyblindId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Severity.Lethal), DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.4f },
        DeathExplanation = "in a Skyblind puddle; it drops where its holder stands as Skyblind runs out",
    };

    // He is taken to be under 30% of his health: above it this is a wipe.
    public static readonly EnemyAction PureOfHeart = new(PureOfHeartId)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.76f },
    };

    private Func<SimEnemy?> charibert = () => null;

    // The whole of it on the phase's clock, with the prison cast at `at`. A run that starts between Pure of Heart's bar and
    // the first cut finds the bar as far along as it would be, and both knights as they stand by then.
    public void Play(PhaseClock clock, float at, Func<SimEnemy?> cutter, Func<SimEnemy?> adelphel)
    {
        charibert = cutter;
        clock.Add(at, () => adelphel()?.Cast(BrightwingedFlight, cutter()));
        clock.Add(at + PureOfHeartAt, () => cutter()?.Cast(PureOfHeart));
        clock.Add(at + AdelphelBowsAt, () => Bows(adelphel()));
        clock.Add(at + WingsLentAt, () => LendsHisWings(cutter(), WingsLast));
        foreach (var cut in CutsAt) clock.Add(at + cut, CutTheTwoNearest);
        clock.Add(at + AdelphelRisesAt, () =>
        {
            adelphel()?.SetModelState(0);
            adelphel()?.RemoveStatus(Transfigured);
        });

        if (clock.Plays(at + WingsLentAt) || !clock.Plays(at + AdelphelRisesAt)) return;
        world.Events.Add(0f, () =>
        {
            DsrKnights.OnceThere(world, adelphel(), () => Bows(adelphel()));
            DsrKnights.OnceThere(world, cutter(), () =>
            {
                LendsHisWings(cutter(), at + WingsLentAt + WingsLast - clock.Now);
                var left = at + PureOfHeartAt + PureOfHeartBar - clock.Now - CastSpec.ActionEffectOffset;
                cutter()?.Cast(PureOfHeart with { Cast = PureOfHeart.Cast with { CastSecondsOverride = left } });
            });
        });
    }

    public void Hear(StatusLost lost)
    {
        if (lost is not { StatusId: Skyblind, Reason: StatusLossReason.Expired }) return;
        var spot = lost.Holder.Position;
        world.Events.Add(PuddleAfterSkyblind, () => charibert()?.CastFromHelper(SkyblindBurst, spot, at: new Placement(spot, 0f)));
    }

    public static bool HasBeenCut(SimCharacter member) => member.HasStatus(LightResistanceDown);

    private static void Bows(SimEnemy? adelphel)
    {
        adelphel?.SetModelState(AdelphelBowed);
        adelphel?.AddStatus(Transfigured, statusParam: AdelphelBows);
    }

    private static void LendsHisWings(SimEnemy? charibert, float seconds)
    {
        charibert?.AddStatus(BrightwingedFortitude, seconds);
        charibert?.AddStatus(BrightwingedFury, seconds);
    }

    private void CutTheTwoNearest()
    {
        if (charibert() is not { } cutter) return;
        foreach (var bait in world.Party.Find.ClosestN(cutter.Position, BaitsPerCut).ToList())
            cutter.CastFromHelper(Brightwing, bait, at: cutter.Placement().Face(bait.Position));
    }
}
