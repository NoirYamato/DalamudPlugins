using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;
using Part = AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5KingThordanPart;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// Ancient Quaga, Heavenly Heel and the three Ascalon's Mights, after Wrath and again once he is back from the meteors, and
// how he gives up.
public sealed partial class DsrP5KingThordanScenario
{
    public static readonly float[] FirstSwingsAt = [14.29f, 17.40f];
    public const float FirstQuagaAt = 55.11f;
    public const float SwingBetweenBustersAt = 65.50f;
    public const float FirstHeelAt = 67.54f;
    public static readonly float[] FirstMightsAt = [74.66f, 76.31f, 77.96f];

    // From the second Quaga's cast bar.
    public const float SecondQuagaAfterReturn = 2.19f;
    public const float SecondSwingAfter = 10.1f;
    public const float SecondHeelAfter = 12.2f;
    public static readonly float[] SecondMightsAfter = [19.3f, 20.9f, 22.6f];
    public const float LastSwingAfter = 25.4f;
    public const float AethericBurstAfter = 27.44f;
    // The fight goes by his health, which nothing here takes: he yields at 3% of it, here under Aetheric Burst's bar so that
    // all he has is played, and says the other line at 10%.
    public const float YieldsAfter = 31f;
    private const float NearlyDoneAfter = 8.29f;

    private void FirstBusters()
    {
        clock.Add(55.0f, () =>
        {
            king.Stance = UmadBossStance.Stands;
            king.Enemy?.SetTargetable(true);
        });
        clock.Add(FirstQuagaAt, () => king.Enemy?.Cast(DsrActions.AncientQuaga));
        // UNVERIFIED: said by the clock and not by his health.
        clock.Add(65.32f, () => king.Enemy?.BattleTalk(P5Line.HowDoYouPropose, P5Line.LastsMs));
        clock.Add(SwingBetweenBustersAt, () => king.Swing(DsrActions.ThordanAttack));
        clock.Add(FirstHeelAt, () => AtHisTarget(DsrActions.HeavenlyHeel));
        foreach (var at in FirstMightsAt) clock.Add(at, () => AtHisTarget(DsrActions.AscalonsMight));
        if (state.EndsWith >= Part.Death) CallsHisKnights(at: 80.84f, checkpointAt: 81.72f, step: 0x1E);
    }

    // The way back from the meteors, once the last of them is gone: everything after it counts from here.
    private void Returns()
    {
        if (state.ReturnedAt is not null || king.Enemy is not { } thordan) return;
        state.ReturnedAt = clock.Now;
        var quaga = clock.Now + SecondQuagaAfterReturn;
        king.Stance = UmadBossStance.Stands;
        thordan.TeleportTo(new Placement(Vector3.Zero, 0f));
        thordan.SetTargetable(true);
        clock.Add(clock.Now + 0.09f, () => Warps.Play(world, thordan, ActionTimelineId.WarpEnd));
        clock.Add(quaga, () => thordan.Cast(DsrActions.AncientQuaga));
        clock.Add(quaga + NearlyDoneAfter, () => thordan.BattleTalk(P5Line.YouAreAFool, P5Line.LastsMs));
        clock.Add(quaga + SecondSwingAfter, () => king.Swing(DsrActions.ThordanAttack));
        clock.Add(quaga + SecondHeelAfter, () => AtHisTarget(DsrActions.HeavenlyHeel));
        foreach (var after in SecondMightsAfter) clock.Add(quaga + after, () => AtHisTarget(DsrActions.AscalonsMight));
        clock.Add(quaga + LastSwingAfter, () => king.Swing(DsrActions.ThordanAttack));
        clock.Add(quaga + AethericBurstAfter, () => thordan.Cast(DsrP5Actions.AethericBurst));
        clock.Add(quaga + YieldsAfter, Yields);
    }

    private void Yields()
    {
        if (king.Enemy is not { } thordan) return;
        var at = clock.Now;
        king.Stance = UmadBossStance.Fixed;
        thordan.CancelCast(CastCancelReason.Interrupted);
        thordan.Cast(P5ActionId.Yields);
        DsrKnights.KingThordanP5.Says(P5Yell.IYield);
        clock.Add(at + 1f, () => thordan.ActorControl.SetModelState(Kneels));
        clock.Add(at + 6.9f, () => thordan.SetTargetable(false));
        clock.Add(at + 8f, () => thordan.PlayActionTimeline(ActionTimelineId.WarpStart2));
        clock.Add(at + 9f, () => DsrKnights.KingThordanP5.Says(P5Yell.YourCompassion));
        clock.Add(at + 14.1f, () =>
        {
            world.Map.DirectorUpdate(DirectorCheckpoint, 0x1, 0x2D);
            world.SwitchBgm(BgmId.Silence);
            world.Map.BattleTalk(BNpcNameId.WanderingMinstrel, BattleTalkId.MinstrelBeforeTheDragons, P5Line.LastsMs, style: BattleTalkStyle.Dark);
        });
        clock.Add(at + 17f, () => { });
    }

    private void AtHisTarget(EnemyAction action)
    {
        if (king.Target is { } on) king.Enemy?.Cast(action, on);
    }
}
