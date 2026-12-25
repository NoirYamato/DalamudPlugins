using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.Uwu.UwuUtils;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaState;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

// The limit breaks, on the part's clock (3 s before Freefire), at the medians of the user's pulls: Freefire's pillars,
// the magitek bits' Self-detonate against the caster's limit break 3, Lahabrea's Blight (Doom) against the healer's,
// his Dark IV against the melee's, and Ultima's Ultima against the tank's. Then Ultima absorbs the primals and the
// first active phase follows: Tank Purge, the Viscous on the main tank and Homing Lasers on the off tank. The three
// limit breaks the lights earned are pressed by the seats that took them; the tank's by the tank the settings name. A
// seat the human sits in is theirs to press, and the run presses every other.
public sealed partial class UwuP4UltimaScenario
{
    public const float FreefireAfterStart = 3f;
    public const float PillarsOut = 18f;
    // Freefire falls off with distance and there is no HP here: everyone nearer than 12 y died in the user's pulls,
    // and 3 of 7 between 12 and 16 y (at 14.2 to 15.1 y); none of those at 16 y and more who had their HP.
    public const float FreefireLethal = 15f;
    public const float BitsOut = 13f;
    public const float MeteorRadius = 15f;
    public const float BitHitbox = 0.6f;
    // A limit break 3's damage lands with its animation, after its effect: the bits' bars break this long after the
    // caster's, Lahabrea goes down this long after the melee's.
    public const float MeteorLandsAfter = 4.5f;
    public const float BitsBreakApart = 0.134f;
    public const float BitsDieAfterTheirBarsBreak = 2.06f;
    public const float MeleeLimitBreakLandsAfter = 2.27f;
    public const float SelfDetonateDecides = 11.7f;
    public const float DarkIVDecides = 16.7f;
    public const float UltimaDecides = 4.7f;
    public const float DoomLasts = 7.96f;
    public const float DownForTheCountLasts = 3.96f;
    public const float RefillAfterTheRefillCast = 0.58f;
    public static readonly Vector2 UltimaActiveOne = new(0f, -10f);

    // On the Freefire clock.
    public const float CasterPress = 0.94f;
    public const float BitsArrive = 1.76f;
    public const float BitsCast = 3.03f;
    public const float LahabreaArrives = 12.11f;
    public const float LahabreaSpeaksAfterHisArrival = 2.0f;
    public static readonly float[] Refills = [13.97f, 28.98f, 40.46f];
    public const float BlightAt = 14.20f;
    public const float HealerPress = 17.85f;
    public const float DarkIVAt = 23.23f;
    public const float LahabreaWokenAt = 25.63f;
    public const float MeleePress = 31.68f;
    public const float UltimaArrives = 41.09f;
    public const float UltimaWarpsInAfterHisArrival = 0.09f;
    public const float UltimaCast = 43.05f;
    public const float TankPress = 43.17f;
    public const float Absorbs = 55.25f;
    public const float AbsorbedShowBeforeTheAbsorb = 0.41f;
    public const float AbsorbedLeaveAfterTheAbsorb = 25.68f;
    // Ultima's model settles as he takes them in: his animation state steps, then the Woken look.
    public const float UltimaStirsAfterTheAbsorb = 5.93f;
    public const float UltimaStirsAgainAfterTheAbsorb = 13.94f;
    // UNVERIFIED: what these flags change, as he spawns with the same 0x11.
    public const float UltimaFlagsAfterTheAbsorb = 21.93f;
    private const byte UltimasFlags = 0x11;
    public const float UltimaWakesAfterTheAbsorb = 25.93f;
    public const float UltimaTargetable = 87.77f;
    public const float TankPurgeAt = 87.86f;
    // His first swing comes 6.11 s after he can be targeted in every pull (6.10 to 6.13), the Viscous 0.1 s after it.
    public const float FirstAutoAfterTargetable = 6.11f;
    public const float ViscousAt = 93.98f;
    public const float HomingLasersAt = 97.14f;
    // From his fall: he drops (knockout loop), gets up and takes a form. The rest runs from Ultima's cast, which follows
    // his fall by 5.13 s in every pull: he speaks as it starts, warps out, speaks again and goes; his last line comes as
    // he goes.
    private const float LahabreaDropsAfterHisFall = 0.09f;
    private const float LahabreaRisesAfterHisFall = 3.15f;
    private const float LahabreaTakesHisFormAfterHisFall = 4.22f;
    private const float LahabreaWarpsOutAfterUltima = 5.06f;
    private const float LahabreaSpeaksAgainAfterUltima = 10.06f;
    private const float LahabreaLeavesAfterUltima = 11.85f;
    private const float LahabreasLastWordsAfterUltima = 12.07f;
    private const ushort KnockoutLoop = 3783;
    private const ushort LahabreaRises = 6439;
    // An idle of his own (idle_sp_2). UNVERIFIED: how it looks.
    private const byte LahabreasRisenForm = 5;

    private TopP6LimitBreaks? limitBreaks;
    private readonly List<SimEnemy> bits = [];
    private SimEnemy? lahabrea;
    private bool lahabreaDown;
    private float bitsDecide;
    private float ultimaCastsAt;

    internal TopP6LimitBreaks? LimitBreaks => limitBreaks;

    private void BeyondLimits(float s)
    {
        var f = s + FreefireAfterStart;
        bits.Clear();
        lahabrea = null;
        lahabreaDown = false;
        bitsDecide = f + BitsCast + SelfDetonateDecides;
        ultimaCastsAt = f + UltimaCast;
        When(s, () =>
        {
            limitBreaks?.SetGauge(TopP6LimitBreaks.Bars);
            foreach (var seat in new[] { state.TakesIfritsLight, state.TakesGarudasLight, state.TakesTitansLight })
                Get(seat)?.AddStatus(StatusId.BeyondLimits, 9999f);
            lahabrea = state.Lahabrea = SpawnLahabrea();
        });
        When(f, Freefire);
        When(f + BitsArrive, SpawnTheBits);
        When(f + BitsCast, () =>
        {
            foreach (var bit in bits.Where(bit => bit.IsAlive())) bit.Cast(Actions.SelfDetonate);
        });
        foreach (var refill in Refills)
        {
            When(f + refill, () => ultima?.CastFromHelper(ActionId.BeyondLimitsRefill));
            When(f + refill + RefillAfterTheRefillCast, () => limitBreaks?.SetGauge(TopP6LimitBreaks.Bars));
        }
        When(f + LahabreaArrives, () => WarpIn(lahabrea));
        When(f + LahabreaArrives + LahabreaSpeaksAfterHisArrival, () => lahabrea?.BattleTalk(BattleTalkId.LahabreaArrives, 4000));
        When(f + BlightAt, Blight);
        When(f + DarkIVAt, () =>
        {
            if (lahabrea is null || lahabreaDown) return;
            lahabrea.SetTargetable(true);
            lahabrea.Cast(Actions.DarkIV);
        });
        When(f + LahabreaWokenAt, () =>
        {
            if (!lahabreaDown) lahabrea?.AddStatus(StatusId.WokenLahabrea, 9999f);
        });
        When(f + UltimaArrives, () => Place(ultima, UltimaActiveOne, 0f));
        When(f + UltimaArrives + UltimaWarpsInAfterHisArrival, () => WarpIn(ultima));
        When(f + UltimaCast, () => ultima?.Cast(ActionId.Ultima, animationLock: 2.1f));
        When(f + UltimaCast + UltimaDecides, UltimaLands);
        When(f + Absorbs - AbsorbedShowBeforeTheAbsorb, () =>
        {
            foreach (var primal in new[] { garuda, titan, ifrit })
            {
                Place(primal, UltimaActiveOne, 0f);
                WarpIn(primal);
            }
        });
        When(f + Absorbs, Absorb);
        When(f + Absorbs + UltimaStirsAfterTheAbsorb, () => ultima?.ActorControl.SetAnimationState(1, 1));
        When(f + Absorbs + UltimaStirsAgainAfterTheAbsorb, () => ultima?.ActorControl.SetAnimationState(1, 2));
        When(f + Absorbs + UltimaFlagsAfterTheAbsorb, () => ultima?.SetModeAttributeFlags(UltimasFlags));
        When(f + Absorbs + AbsorbedLeaveAfterTheAbsorb, () =>
        {
            foreach (var primal in new[] { garuda, titan, ifrit }) WarpOut(primal);
        });
        When(f + Absorbs + UltimaWakesAfterTheAbsorb, () =>
        {
            ultima?.ActorControl.SetAnimationState(0, AwakenedAnimationState);
            foreach (var woken in WokenAtSpawn(isUltima: true)) ultima?.AddStatus(woken.StatusId, 9999f, statusParam: woken.StatusParam);
        });
        When(f + UltimaTargetable, () =>
        {
            TargetableOn(PartyRole.MainTank);
            autos.HoldUntil(world.Events.Elapsed + FirstAutoAfterTargetable);
        });
        When(f + TankPurgeAt, () => ultima?.Cast(Actions.TankPurge));
        When(f + ViscousAt, () => Viscous(PartyRole.MainTank));
        When(f + HomingLasersAt, () => HomingLasers(PartyRole.OffTank));
    }

    private SimEnemy? SpawnLahabrea() =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Lahabrea,
            NameId: BNpcNameId.Lahabrea,
            Level: Level,
            Targetable: false,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(Vector3.Zero, 0f)));

    // Four pillars on the cardinals; only the middle is far enough from all of them.
    private void Freefire()
    {
        var verdicts = new Verdicts();
        foreach (var bearing in new[] { 0f, 90f, 180f, 270f })
        {
            var pillar = At(bearing, PillarsOut);
            ultima?.CastFromHelper(ActionId.FreefireUltima, at: new Placement(Ground(pillar), FacingCentre(pillar)));
            foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()))
                if (Vector2.Distance(Flat(member.Position), pillar) < FreefireLethal)
                    verdicts.Kill(member, ActionId.FreefireUltima, "stand in the middle, far from all four pillars");
        }
        verdicts.Deal();
    }

    private void SpawnTheBits()
    {
        for (var i = 0; i < 6; i++)
        {
            var at = At(90f + 60f * i, BitsOut);
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.MagitekBit,
                    NameId: BNpcNameId.MagitekBit,
                    Level: Level,
                    Targetable: true,
                    Placement: new Placement(Ground(at), FacingCentre(at)))) is { } bit)
                bits.Add(bit);
        }
    }

    private void Blight()
    {
        if (lahabrea is null || lahabreaDown) return;
        lahabrea.Cast(ActionId.Blight, animationLock: 2.1f);
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()))
        {
            member.AddStatus(StatusId.Doom, DoomLasts);
            member.AddStatus(StatusId.DownForTheCount, DownForTheCountLasts);
        }
    }

    private void OnLimitBreak(TopP6LimitBreakPress press)
    {
        Get(press.Seat)?.RemoveStatus(StatusId.BeyondLimits);
        if (press.Level != TopP6LimitBreaks.Bars) return;
        switch (press.Kind)
        {
            case TopP6LimitBreakKind.Caster when press.GroundPoint is { } point:
                BreakTheBitsUnder(Flat(point));
                break;
            case TopP6LimitBreakKind.Healer:
                LiftTheDoom();
                break;
            case TopP6LimitBreakKind.Melee when lahabrea is { } boss && press.TargetId == (ulong)boss.GameObjectId:
                When(MeleeLimitBreakLandsAfter, LahabreaFalls);
                break;
        }
    }

    // A bit whose bar would end before the meteor lands still goes off.
    private void BreakTheBitsUnder(Vector2 point)
    {
        var caught = bits.Where(bit => bit.IsAlive() && Vector2.Distance(Flat(bit.Position), point) <= MeteorRadius + BitHitbox).ToList();
        for (var i = 0; i < caught.Count; i++)
        {
            var bit = caught[i];
            var breaks = MeteorLandsAfter + BitsBreakApart * i;
            if (world.Events.Elapsed + breaks >= bitsDecide) continue;
            When(breaks, () => bit.CancelCast(CastCancelReason.Interrupted));
            When(breaks + BitsDieAfterTheirBarsBreak, () => bit.Defeat());
        }
    }

    private void LiftTheDoom()
    {
        var doomed = party.ActiveMembers().Where(member => member.IsAlive() && member.HasStatus(StatusId.Doom)).ToList();
        if (doomed.Count == 0) return;
        foreach (var member in doomed) member.RemoveStatus(StatusId.Doom);
        lahabrea?.BattleTalk(BattleTalkId.LahabreasDoomLifted, 4000);
    }

    private void LahabreaFalls()
    {
        if (lahabrea is not { } boss || lahabreaDown || !boss.Casting.IsCasting) return;
        lahabreaDown = true;
        boss.SetTargetable(false);
        boss.CancelCast(CastCancelReason.Cancelled);
        boss.BattleTalk(BattleTalkId.LahabreaFalls, 4000);
        world.SwitchBgm(UwuZone.UltimasTrack);
        When(LahabreaDropsAfterHisFall, () => boss.PlayActionTimeline(KnockoutLoop));
        When(LahabreaRisesAfterHisFall, () => boss.PlayActionTimeline(LahabreaRises));
        When(LahabreaTakesHisFormAfterHisFall, () => boss.SetModelState(LahabreasRisenForm));
        var untilUltima = MathF.Max(0f, ultimaCastsAt - world.Events.Elapsed);
        When(untilUltima, () => boss.BattleTalk(BattleTalkId.LahabreaYields, 4000));
        When(untilUltima + LahabreaWarpsOutAfterUltima, () => FliesOff(boss));
        When(untilUltima + LahabreaSpeaksAgainAfterUltima, () => boss.BattleTalk(BattleTalkId.LahabreaLeaves, 4000));
        When(untilUltima + LahabreaLeavesAfterUltima, boss.Despawn);
        When(untilUltima + LahabreasLastWordsAfterUltima, () => world.Map.BattleTalk(BNpcNameId.Lahabrea, BattleTalkId.LahabreasLastWords, 4000, ultima?.EntityId ?? 0));
    }

    private void UltimaLands()
    {
        if (limitBreaks is null) return;
        limitBreaks.CatchUp();
        var verdicts = new Verdicts();
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()))
            switch (limitBreaks.TankLimitBreak3Cover(member))
            {
                case TopP6TankCover.TooLate:
                    verdicts.Kill(member, ActionId.Ultima, "the tank limit break 3 must be up at least 1 s before Ultima lands");
                    break;
                case TopP6TankCover.Missing:
                    verdicts.Kill(member, ActionId.Ultima, "the tank limit break 3 must be up as Ultima lands"
                        + (limitBreaks.StarvedOfGauge ? TopP6LimitBreaks.GaugeWasShort : ""));
                    break;
            }
        verdicts.Deal();
    }

    // The absorbed stand on Ultima's spot for the absorb; a helper casts the second absorb. UNVERIFIED: the logs show
    // them appear and vanish with no timeline line, so warp_end and warp_start stand in for the engine's own show/hide.
    private void Absorb()
    {
        ultima?.Cast(ActionId.AbsorbUltima, animationLock: 2.1f);
        ultima?.CastFromHelper(ActionId.AbsorbUltima2, at: new Placement(Ground(UltimaActiveOne), 0f));
        foreach (var (primal, actionId) in new[] { (garuda, ActionId.AbsorbGaruda), (titan, ActionId.AbsorbTitan), (ifrit, ActionId.AbsorbIfrit) })
            primal?.Cast(actionId, animationLock: 2.1f);
    }

    // Doom's end kills whoever still carries it.
    private void DoomRunsOut(SimCharacter member) =>
        member.Die(ActionId.Blight, "the healer limit break 3 from Garuda's light must land before Doom runs out");

    internal IReadOnlyList<SimEnemy> Bits => bits;
}
