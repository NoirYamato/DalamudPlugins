using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.Uwu.UwuUtils;
using static AnoMech.Scenarios.Uwu.P2Ifrit.UwuP2IfritState;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.P2Ifrit;

// Ifrit's phase, from his first dash to his fall: the opening dash and Radiant Plumes, the busters on the off tank, the
// Infernal Nails with their Searing Wind and Eruptions, the cardinal dashes, and his woken dashes and last Eruptions. An
// Eruption that catches a nail gives it a stack, up to two; a nail that dies on two charges Ifrit and the fourth charge
// wakes him; unwoken by the second Searing Wind, the run fails. No health is played: the nails die on the fight's times,
// and Ifrit falls after his last Flaming Crush, just before his enrage. He swings at the main tank between his casts.
public sealed class UwuP2IfritScenario : IScenario, IStartsFromAPart
{
    public string Name => "Ifrit";
    public IPhase Phase => UwuZone.Ifrit;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly UwuP2IfritSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new UwuP2IfritLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public const float EruptionRadius = 8f;
    public const float SearingWindRadius = 14f;
    public const float CrimsonCycloneHalfWidth = 9f;
    public const float CrossHalfWidth = 5f;
    // From the Howl's resolve, which comes 0.3 s before its hit shows.
    public const float SearingWindShowsAfterTheHowl = 1.17f;
    public const float SearingWindLasts = 18f;
    // UNVERIFIED: that woken it runs 12 s longer.
    public const float SearingWindLastsWoken = 30f;
    public const float SearingWindFirstPulse = 5.05f;
    public const float SearingWindEvery = 6.03f;
    // UNVERIFIED: the afterburn's delay after its blue dash.
    public const float CrossAfterBlueDash = 2.15f;
    public static readonly float[] WokenDashCasts = [123.52f, 125.12f, 126.32f, 127.72f];
    private const float InfernalFettersLasts = 21f;
    private const float ThirdHowl = 102.84f;
    private const float DashCloneLeavesAfterItsCast = 4.2f;
    private const float DashCloneCastsAfterItsWarp = 2.2f;
    // A charge lands as the nail's Infernal Surge reaches him.
    private const float ChargeAfterTheSurge = 0.4f;
    // From the puddle's resolve, as its damage shows.
    private const float NailShowsItsStackAfter = 1.1f;
    // A bar decides its hits as it ends, 0.3 s short of the sheet's cast.
    public const float CrimsonCycloneDecides = 2.7f;

    private SimWorld world = null!;
    private SimParty party = null!;
    private UwuUtils utils = null!;
    private UwuP2IfritState state = null!;
    private SimEnemy? ifrit;
    private readonly List<SimEnemy?> nails = [];
    private BossAutoAttacks autos = null!;
    private PhaseClock clock = null!;

    internal UwuP2IfritState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        utils = new UwuUtils(world);
        state = new UwuP2IfritState(world.Rng, party, settingsWindow.Overrides);
        ifrit = null;
        nails.Clear();
        autos = new BossAutoAttacks(world, () => ifrit, Actions.IfritAutoAttack);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuP2IfritState>)AiStrats[idx]).Run(state, world);

        clock = new PhaseClock(world.Events, state.StartsAt);
        world.Events.Add(0f, () => utils.SpawnArenaFloor());
        world.Events.Add(0f, SpawnIfrit);
        if (state.StartsWith != UwuP2IfritPart.Pull) world.Events.Add(0f, PickUpMidPhase);
        clock.Add(2.93f, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(5.12f, () => ifrit?.Cast(Actions.CrimsonCyclone));
        clock.Add(5.16f, RadiantPlumes);
        clock.Add(8.0f, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpStart));
        clock.Add(10.15f, LandInTheMiddle);
        clock.Add(10.24f, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(12.29f, () => TargetableOn(PartyRole.OffTank));
        clock.Add(12.29f, () => autos.HoldUntil(clock.RunTime(36.6f)));
        clock.Add(12.32f, () => ifrit?.BattleTalk(BattleTalkId.ThySoulShallBurn, 4000));
        clock.Add(12.38f, () => ifrit?.Cast(Actions.Hellfire));
        // Garuda's arena and track until here, 2.45 s after Hellfire hits (66 of the user's pulls, within 0.04 s).
        clock.Add(17.82f, () => UwuZone.TurnTo(world, UwuZone.IfritsWeather, UwuZone.IfritsTrack));
        clock.Add(20.42f, () => ifrit?.BattleTalk(BattleTalkId.MyFlamesShallConsume, 4000));
        clock.Add(23.56f, () => ifrit?.Cast(Actions.VulcanBurst));
        clock.Add(26.38f, () => Incinerate(PartyRole.OffTank));
        clock.Add(29.50f, () => Incinerate(PartyRole.OffTank));
        clock.Add(33.60f, () => Incinerate(PartyRole.OffTank));
        clock.Add(34.2f, () => TargetOn(PartyRole.MainTank));

        clock.Add(36.62f, () => ifrit?.BattleTalk(BattleTalkId.SurrenderThyself, 4000));
        clock.Add(36.72f, () => ifrit?.Cast(Actions.InfernalNailSummon));
        clock.Add(39.2f, SpawnNails);
        clock.Add(40.82f, () => Nails(nail => nail.SetTargetable(true)));
        clock.Add(41.50f, () => MoveIfrit(state.Relative(0f), 6.7f));
        clock.Add(45.76f, InfernalFetters);
        clock.Add(46.03f, () => InfernoHowl(state.HowlFirst));
        Eruptions(51.16f);
        clock.Add(60.2f, () => NailDies(0));
        clock.Add(63.4f, () => NailDies(1));
        clock.Add(66.6f, () => NailDies(2));
        clock.Add(69.8f, () => NailDies(3));

        clock.Add(71.02f, Jumps);
        clock.Add(73.22f, LandInTheMiddle);
        clock.Add(73.32f, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(75.30f, () => TargetableOn(PartyRole.MainTank));
        clock.Add(75.30f, () => autos.HoldUntil(clock.RunTime(84.5f)));
        clock.Add(75.38f, () => ifrit?.Cast(Actions.Hellfire));
        clock.Add(79.50f, () => MoveIfrit(state.Front, 12f));
        clock.Add(84.74f, FailUnlessIfritWoke);
        clock.Add(84.74f, () => InfernoHowl(state.HowlSecond));
        Eruptions(89.87f);
        clock.Add(94.82f, CardinalDashes);
        clock.Add(ThirdHowl, () => InfernoHowl(state.HowlThird));
        clock.Add(109.88f, () => Lockon(Get(state.FlamingCrushTargets[0]), LockonId.FlamingCrush));
        clock.Add(115.00f, () => FlamingCrush(state.FlamingCrushTargets[0]));

        clock.Add(119.02f, Jumps);
        clock.Add(122.53f, WokenDashes);
        clock.Add(134.00f, LandInTheMiddle);
        clock.Add(134.05f, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(134.83f, () => TargetableOn(PartyRole.MainTank));
        clock.Add(134.83f, () => autos.HoldUntil(clock.RunTime(150.3f)));
        clock.Add(135.50f, () => MoveIfrit(state.Relative(-90f), 10f));
        clock.Add(138.98f, () => Incinerate(PartyRole.MainTank));
        clock.Add(142.10f, () => Incinerate(PartyRole.MainTank));
        clock.Add(146.19f, () => Incinerate(PartyRole.MainTank));
        Eruptions(152.29f);
        clock.Add(159.15f, () => Lockon(Get(state.FlamingCrushTargets[1]), LockonId.FlamingCrush));
        clock.Add(164.27f, () => FlamingCrush(state.FlamingCrushTargets[1]));
        clock.Add(166.5f, Falls);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId == ActionId.InfernoHowl && resolved.Hits is [var holder, ..])
            SearingWind(holder);
        else if (resolved.Action.ActionId == ActionId.EruptionPuddle)
            foreach (var hit in resolved.NpcHits)
                if (hit is SimEnemy nail && nails.IndexOf(nail) is var index and >= 0)
                {
                    state.NailStacks[index] = Math.Min(NailStacksToCharge, state.NailStacks[index] + 1);
                    world.Events.Add(NailShowsItsStackAfter, () => ShowAStack(nail));
                }
    }

    // The nail's Damage Up and Vulnerability Down, a stack each per Eruption to two, show only.
    private static void ShowAStack(SimEnemy nail)
    {
        if (nail.Dead) return;
        nail.AddStatus(StatusId.DamageUp);
        nail.AddStatus(StatusId.VulnerabilityDown);
    }

    public void Tick(float delta, float elapsed) => autos.Tick();

    private SimCharacter? Get(PartyRole role) => party.Get(role);

    private static Vector3 Ground(Vector2 at) => new(at.X, 0f, at.Y);

    private static float FacingCentre(Vector2 from) => MathF.Atan2(-from.X, -from.Y);

    // From the pull he comes in on the opening dash's edge. Later he stands in the middle for the nails, and is up in his
    // jump, unseen and woken, for the second Hellfire and his woken dashes.
    private void SpawnIfrit()
    {
        var part = state.StartsWith;
        var edge = At(CardinalBearing(state.OpeningDash), EdgeRadius);
        var standing = part == UwuP2IfritPart.InfernalNails;
        var woken = part > UwuP2IfritPart.InfernalNails;
        ifrit = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Ifrit,
            NameId: BNpcNameId.Ifrit,
            Level: Level,
            Targetable: standing,
            LayoutId: BNpcLayoutId.Ifrit,
            Visibility: standing ? SpawnVisibility.Visible : SpawnVisibility.HiddenUntilShown,
            Placement: part == UwuP2IfritPart.Pull ? new Placement(Ground(edge), FacingCentre(edge)) : new Placement(Vector3.Zero, 0f),
            Statuses: woken ? WokenAtSpawn(isUltima: false) : null,
            AnimationState: woken ? AwakenedAnimationState : (byte)0));
    }

    // A later start turns the arena and track to his at once, and sets up what the phase so far leaves: his hold on the
    // off tank before the nails, and the third Searing Wind on its healer through his woken dashes.
    private void PickUpMidPhase()
    {
        UwuZone.TurnTo(world, UwuZone.IfritsWeather, UwuZone.IfritsTrack);
        switch (state.StartsWith)
        {
            case UwuP2IfritPart.InfernalNails:
                TargetOn(PartyRole.OffTank);
                autos.HoldUntil(clock.RunTime(36.6f));
                break;
            case UwuP2IfritPart.WokenDashes:
                if (Get(state.HowlThird) is { } holder && holder.IsAlive())
                    CarrySearingWind(holder, ThirdHowl + Actions.InfernoHowl.ResolvesAfter() + SearingWindShowsAfterTheHowl);
                break;
        }
    }

    // The wind its howl gave at `cameAt` on the phase's clock, for what is left of it, pulsing on its beat.
    private void CarrySearingWind(SimCharacter holder, float cameAt)
    {
        var now = clock.Now;
        holder.AddStatus(StatusId.SearingWind, cameAt + SearingWindLastsWoken - now, sourceObject: ifrit?.GameObjectId ?? default);
        var pulse = cameAt + SearingWindFirstPulse;
        while (pulse < now) pulse += SearingWindEvery;
        world.Events.Add(pulse - now, () => Pulse(holder));
    }

    private void RadiantPlumes()
    {
        foreach (var plume in state.RadiantPlumes)
            ifrit?.CastFromHelper(Actions.RadiantPlumePuddle, Ground(plume), at: OnLocation(Ground(plume)));
    }

    // He always comes down in the middle facing south.
    private void LandInTheMiddle() => ifrit?.SetPosition(new Placement(Vector3.Zero, 0f));

    private void TargetableOn(PartyRole role)
    {
        ifrit?.SetTargetable(true);
        TargetOn(role);
    }

    private void TargetOn(PartyRole role)
    {
        if (ifrit is null || Get(role) is not { } tank) return;
        ifrit.SetTarget(tank, follow: false);
        ifrit.KeepFacing(tank);
    }

    private void MoveIfrit(float bearing, float radius) => ifrit?.MoveTo(Ground(At(bearing, radius)), 4f);

    private void Incinerate(PartyRole role)
    {
        if (Get(role) is { } tank && tank.IsAlive()) ifrit?.Cast(Actions.Incinerate, tank);
    }

    private void Jumps()
    {
        ifrit?.SetTargetable(false);
        ifrit?.PlayActionTimeline(ActionTimelineId.WarpStart);
    }

    private void SpawnNails()
    {
        foreach (var bearing in state.NailBearings)
        {
            var spot = NailSpot(bearing);
            nails.Add(world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.InfernalNail,
                NameId: BNpcNameId.InfernalNail,
                Level: Level,
                Targetable: false,
                Placement: new Placement(Ground(spot), FacingCentre(spot)))));
        }
    }

    private void Nails(Action<SimEnemy> act)
    {
        foreach (var nail in nails)
            if (nail is { Dead: false }) act(nail);
    }

    // Its Infernal Surge goes off as it dies; on two stacks it charges Ifrit.
    private void NailDies(int index)
    {
        if (index >= nails.Count || nails[index] is not { Dead: false } nail) return;
        nail.Cast(Actions.InfernalSurge);
        if (state.NailStacks[index] >= NailStacksToCharge) world.Events.Add(ChargeAfterTheSurge, ChargeOrAwakenHim);
    }

    private void ChargeOrAwakenHim()
    {
        if (utils.ChargeOrAwaken(ifrit)) ifrit?.BattleTalk(BattleTalkId.TheFlamesHunger, 4000);
    }

    private void InfernalFetters()
    {
        var tank = Get(PartyRole.OffTank);
        var dps = Get(state.FettersDps);
        world.Tether(tank, dps, TetherId.InfernalFetters, InfernalFettersLasts, StatusId.InfernalFetters);
        foreach (var member in new[] { tank, dps })
            if (member is not null && member.IsAlive()) ifrit?.CastFromHelper(ActionId.InfernalFetters, member);
    }

    private void InfernoHowl(PartyRole healer)
    {
        if (ifrit is not { Dead: false } || Get(healer) is not { } target || !target.IsAlive()) return;
        ifrit.Cast(Actions.InfernoHowl, target);
    }

    // It pulses round its holder while the holder keeps it, sparing the holder.
    private void SearingWind(SimCharacter holder)
    {
        var lasts = IsWoken(ifrit) ? SearingWindLastsWoken : SearingWindLasts;
        world.Events.Add(SearingWindShowsAfterTheHowl, () =>
        {
            if (!holder.IsAlive()) return;
            holder.AddStatus(StatusId.SearingWind, lasts, sourceObject: ifrit?.GameObjectId ?? default);
            world.Events.Add(SearingWindFirstPulse, () => Pulse(holder));
        });
    }

    private bool HoldsSearingWind(SimCharacter member) => member.FindStatus(StatusId.SearingWind, ifrit?.GameObjectId ?? default) is not null;

    private void Pulse(SimCharacter holder)
    {
        if (!holder.IsAlive() || !HoldsSearingWind(holder)) return;
        ifrit?.CastFromHelper(Actions.SearingWind, holder, at: holder.Placement());
        world.Events.Add(SearingWindEvery, () => Pulse(holder));
    }

    // His bar and four waves 2 s apart, each under the two farthest from him without Searing Wind as the set starts; `at`
    // is on the phase's clock.
    private void Eruptions(float at)
    {
        IReadOnlyList<SimCharacter> baits = [];
        clock.Add(at, () =>
        {
            baits = EruptionBaits();
            ifrit?.Cast(Actions.EruptionIfrit);
        });
        foreach (var wave in new[] { 0f, 1.96f, 3.96f, 5.96f })
            clock.Add(at + wave, () =>
            {
                foreach (var bait in baits.Where(bait => bait.IsAlive()))
                    CastOnLocation(ifrit, Actions.EruptionPuddle, bait.Position);
            });
    }

    private List<SimCharacter> EruptionBaits()
    {
        if (ifrit is null) return [];
        var from = ifrit.Position;
        return party.ActiveMembers()
            .Where(member => member.IsAlive() && !HoldsSearingWind(member))
            .OrderByDescending(member => Vector3.DistanceSquared(member.Position, from))
            .Take(2)
            .ToList<SimCharacter>();
    }

    private void FailUnlessIfritWoke()
    {
        if (!IsWoken(ifrit)) world.Fail("Ifrit wasn't woken", freeze: true);
    }

    private SimEnemy? SpawnClone(float bearing, bool blue)
    {
        var edge = At(bearing, EdgeRadius);
        return world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Ifrit,
            NameId: BNpcNameId.Ifrit,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(Ground(edge), FacingCentre(edge)),
            Statuses: blue ? WokenAtSpawn(isUltima: false) : null,
            AnimationState: blue ? AwakenedAnimationState : (byte)0));
    }

    private void CardinalDashes()
    {
        foreach (var bearing in new[] { 180f, 90f })
        {
            if (SpawnClone(bearing, blue: false) is not { } clone) continue;
            Warps.Play(world, clone, ActionTimelineId.WarpEnd);
            world.Events.Add(DashCloneCastsAfterItsWarp, () => clone.Cast(Actions.CrimsonCyclone));
            world.Events.Add(DashCloneCastsAfterItsWarp + DashCloneLeavesAfterItsCast, () => clone.Despawn());
        }
    }

    // In kill order from the nails' bearings, 1.4 s apart; the blue one leaves a cross 45 degrees either side of its line.
    private void WokenDashes()
    {
        for (var dash = 0; dash < 4; dash++)
        {
            var bearing = state.NailBearings[dash];
            var blue = dash == state.BlueDash;
            if (SpawnClone(bearing, blue) is not { } clone) continue;
            Warps.Play(world, clone, ActionTimelineId.WarpEnd);
            var castIn = WokenDashCasts[dash] - clock.Now;
            world.Events.Add(castIn, () => clone.Cast(Actions.CrimsonCyclone));
            world.Events.Add(castIn + DashCloneLeavesAfterItsCast, () => clone.Despawn());
            if (blue) world.Events.Add(castIn + CrimsonCycloneDecides + CrossAfterBlueDash, () => Cross(bearing));
        }
    }

    private void Cross(float blueBearing)
    {
        foreach (var bearing in new[] { blueBearing - 45f, blueBearing + 45f })
        {
            var edge = At(Bearing(bearing), EdgeRadius);
            ifrit?.CastFromHelper(Actions.CrimsonCycloneAwaken, at: new Placement(Ground(edge), FacingCentre(edge)));
        }
    }

    private void FlamingCrush(PartyRole role)
    {
        if (Get(role) is { } target && target.IsAlive()) ifrit?.Cast(Actions.FlamingCrush, target);
    }

    // He leaves without dying.
    private void Falls()
    {
        if (ifrit is not { Dead: false } fallen) return;
        fallen.BattleTalk(BattleTalkId.TheBlessingOfLight, 4000);
        fallen.SetTargetable(false);
        world.Events.Add(0.09f, () => fallen.PlayActionTimeline(ActionTimelineId.WarpStart));
    }
}
