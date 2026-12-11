using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.Uwu.UwuUtils;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.P1Garuda;

// Garuda's phase, from the pull to her fall: the opening Mistral Song and Slipstreams, the Satin and Spiny Plumes, the
// bubble's cleanses and Frictions, Aerial Blast, the sisters' Mistral Wheel, their Mesohighs, and her woken moves. A
// Thermal Low taken off at two stacks charges her and the fourth charge wakes her; unwoken by her woken moves, the run
// fails. No health is played: the plumes fall on the fight's times, and Garuda falls after her woken moves, just
// before her enrage, leaving her light for the strat's healer. She swings at the main tank between her casts.
public sealed class UwuP1GarudaScenario : IScenario
{
    public string Name => "Garuda";
    public IPhase Phase => UwuZone.Garuda;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly UwuP1GarudaSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new UwuP1GarudaLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public const float GreatWhirlwindRadius = 8f;
    public const float FeatherRainRadius = 3f;
    // UNVERIFIED: upstream's radius; the sim keeps whoever has their centre in it.
    public const float BubbleRadius = 6f;
    public const float SisterSongsFrom = 19.5f;
    public const float SisterTethersFrom = 15f;
    public const float SistersAppearFrom = 6f;
    // A charge lands as its Super Cyclone reaches her.
    private const float ChargeAfterThermalLowLost = 0.7f;
    private const float FirstSwing = 3.4f;
    private const float HerAnimationHoldsTheSwing = 4.1f;
    private const float LightShowsAfterHerFall = 2.2f;
    private const ushort SpreadsHerWings = 1412;
    private const ushort SummonsHerSistersFirst = 1411;
    private const ushort SummonsHerSistersThen = 1413;
    private const float WhirlwindAfterSong = 3.1f;
    // A bar decides its hits as it ends, 0.3 s short of the sheet's cast.
    private const float GreatWhirlwindDecides = 2.7f;
    private const float FeatherRainDecides = 0.7f;
    private const float SatinWalkSpeed = 7f;
    private const float SatinStopsShort = 1.5f;
    private const float SpinyWalkSpeed = 3f;

    private static readonly Vector3 GarudaPull = new(0f, 0f, -7f);
    private static readonly Vector3 GarudaAtC = new(0f, 0f, 7f);
    private static readonly Vector3 SpinySpawn = new(-10f, 0f, 0f);
    private static readonly Vector3 FirstSatinsGather = new(-4f, 0f, 7.5f);
    private static readonly Vector3 SecondSatinsGather = new(0f, 0f, 3f);
    private static readonly PartyRole[] KeepOneThermalLow = [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.PhysRangedDps];

    private SimWorld world = null!;
    private SimParty party = null!;
    private UwuUtils utils = null!;
    private UwuP1GarudaState state = null!;
    private SimEnemy? garuda;
    private SimEnemy? spiny;
    private SimEnemy? suparna;
    private SimEnemy? chirada;
    private SimEventObject? bubble;
    private readonly List<SimEnemy> satins = [];
    private readonly List<SimTether> mesohighs = [];
    private UwuAutoAttacks autos = null!;

    internal UwuP1GarudaState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        utils = new UwuUtils(world);
        state = new UwuP1GarudaState(world.Rng, party, settingsWindow.Overrides);
        garuda = spiny = suparna = chirada = null;
        bubble = null;
        satins.Clear();
        mesohighs.Clear();
        autos = new UwuAutoAttacks(world, () => garuda, Actions.GarudaAutoAttack, FirstSwing);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuP1GarudaState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, () => utils.SpawnArenaFloor());
        world.Events.Add(0f, SpawnGaruda);
        world.Events.Add(0.3f, () => garuda?.BattleTalk(BattleTalkId.GarudaLaughs, 4000));
        world.Events.Add(5.4f, () => Lockon(Get(state.MistralSongHealer), LockonId.MistralSong));
        world.Events.Add(5.5f, () => garuda?.Cast(Actions.Slipstream));
        world.Events.Add(10.7f, () => garuda?.Cast(Actions.MistralSongGaruda, Get(state.MistralSongHealer)));
        world.Events.Add(11.2f, () => garuda?.MoveTo(GarudaAtC, 7f));
        world.Events.Add(13.5f, FaceTheMainTank);
        world.Events.Add(15.8f, () => PlaysHerAnimation(SpreadsHerWings, HerAnimationHoldsTheSwing));
        world.Events.Add(18.8f, () => SpawnSatins(state.FirstSatins));
        world.Events.Add(18.8f, SpawnSpiny);
        world.Events.Add(19.5f, () => SatinsWalkTo(FirstSatinsGather));
        world.Events.Add(21.0f, () => garuda?.Cast(Actions.Slipstream));
        world.Events.Add(21.4f, FixateSpinyOnTheOffTank);
        world.Events.Add(26.9f, () => garuda?.Cast(Actions.Downburst));
        world.Events.Add(27.1f, SpinyCyclone);
        world.Events.Add(33.9f, () => SatinFalls(0));
        world.Events.Add(34.3f, () => garuda?.SetTargetable(false));
        world.Events.Add(34.4f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        FeatherRain(0, 34.4f, 35.9f);
        world.Events.Add(35.0f, () => SatinFalls(1));
        world.Events.Add(35.8f, () => SatinFalls(2));
        world.Events.Add(36.2f, SpinyCyclone);
        world.Events.Add(36.4f, LandInTheMiddle);
        world.Events.Add(36.5f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(37.5f, () => SatinFalls(3));
        world.Events.Add(38.6f, GarudaBack);
        world.Events.Add(38.6f, () => autos.HoldUntil(44.1f));
        world.Events.Add(38.7f, () => garuda?.Cast(Actions.MistralShriek));
        world.Events.Add(39.0f, SpinyCastsGigastorm);
        world.Events.Add(44.0f, BubbleRises);
        world.Events.Add(46.1f, () => spiny?.Defeat());
        world.Events.Add(49.0f, () => Friction(0));
        world.Events.Add(55.4f, () => Friction(1));
        world.Events.Add(66.5f, BubbleFades);
        world.Events.Add(69.2f, () => garuda?.SetTargetable(false));
        world.Events.Add(69.3f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        FeatherRain(1, 69.3f, 70.8f);
        world.Events.Add(69.9f, () => bubble?.Despawn());
        world.Events.Add(71.5f, LandInTheMiddle);
        world.Events.Add(71.6f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(73.5f, GarudaBack);
        world.Events.Add(73.5f, () => garuda?.BattleTalk(BattleTalkId.TheReckoningComes, 4000));
        world.Events.Add(73.5f, () => autos.HoldUntil(88.0f));
        world.Events.Add(73.6f, () => garuda?.Cast(Actions.AerialBlast));

        world.Events.Add(81.8f, () => garuda?.PlayActionTimeline(SummonsHerSistersFirst));
        world.Events.Add(84.9f, () => garuda?.BattleTalk(BattleTalkId.DieDieDie, 4000));
        world.Events.Add(85.0f, () => garuda?.PlayActionTimeline(SummonsHerSistersThen));
        world.Events.Add(87.6f, SpawnSisters);
        world.Events.Add(87.9f, PlaceSistersBesideHer);
        world.Events.Add(88.1f, () => Sisters(sister => sister.PlayActionTimeline(ActionTimelineId.WarpEnd2)));
        FeatherRain(2, 90.3f, 91.8f);
        world.Events.Add(90.3f, () => Sisters(sister => sister.PlayActionTimeline(ActionTimelineId.WarpStart2)));
        world.Events.Add(92.5f, PlaceSistersToSing);
        world.Events.Add(92.6f, () => Sisters(sister => sister.PlayActionTimeline(ActionTimelineId.WarpEnd)));
        world.Events.Add(94.4f, MarkTheSistersSongs);
        world.Events.Add(97.0f, EyeOfTheStorm);
        world.Events.Add(97.0f, () => garuda?.Cast(Actions.WickedWheelAwaken));
        world.Events.Add(99.6f, SistersSing);
        world.Events.Add(101.9f, () => Sisters(sister => sister.PlayActionTimeline(ActionTimelineId.WarpStart2)));
        FeatherRain(3, 101.7f, 103.2f);
        world.Events.Add(108.2f, () => PlaysHerAnimation(SpreadsHerWings, HerAnimationHoldsTheSwing));
        world.Events.Add(110.9f, () => SpawnSatins(state.SecondSatins));
        world.Events.Add(112.5f, () => SatinsWalkTo(SecondSatinsGather));
        world.Events.Add(118.0f, PlaceSistersToTether);
        world.Events.Add(118.1f, () => Sisters(sister => sister.PlayActionTimeline(ActionTimelineId.WarpEnd)));
        world.Events.Add(119.2f, () => garuda?.Cast(Actions.Slipstream));
        world.Events.Add(120.0f, TetherMesohighs);
        world.Events.Add(120.0f, EyeOfTheStorm);
        world.Events.Add(123.1f, () => SatinFalls(0));
        world.Events.Add(124.3f, () => SatinFalls(1));
        world.Events.Add(125.1f, Mesohighs);
        world.Events.Add(125.2f, () => garuda?.Cast(Actions.Downburst));
        world.Events.Add(125.3f, () => SatinFalls(2));
        world.Events.Add(126.3f, () => SatinFalls(3));
        FeatherRain(4, 127.1f, 128.6f);
        world.Events.Add(127.4f, () => Sisters(sister => sister.PlayActionTimeline(ActionTimelineId.WarpStart2)));

        world.Events.Add(137.0f, FailUnlessGarudaWoke);
        world.Events.Add(139.6f, () => Woken(g => g.Cast(Actions.Slipstream)));
        world.Events.Add(147.6f, () => Woken(g => g.Cast(Actions.WickedWheelAwaken)));
        world.Events.Add(152.6f, () => Woken(g => g.Cast(Actions.WickedTornado)));
        world.Events.Add(154.8f, () => Woken(g => g.Cast(Actions.DownburstWoken)));
        world.Events.Add(160.9f, () => Woken(g => g.Cast(Actions.Slipstream)));
        world.Events.Add(168.0f, FallsAndLeavesHerLight);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Hits is not [var front, ..] || resolved.Caster is not SimEnemy singer) return;
        if (resolved.Action.ActionId == ActionId.MistralSongBoss)
        {
            var at = front.Position;
            state.SongLanded = Flat(at);
            foreach (var after in new[] { 0f, 6.2f, 12.3f })
                Whirlwind(singer, at, WhirlwindAfterSong + after);
        }
        else if (resolved.Action.ActionId == ActionId.MistralSongSuparnaChirada)
            Whirlwind(singer, front.Position, WhirlwindAfterSong);
    }

    // Thermal Low taken off sets off its Super Cyclone; at two stacks it also charges Garuda.
    public void OnStatusLost(StatusLost lost)
    {
        SuperCyclone.FollowMesohigh(world, lost, garuda);
        if (lost is { StatusId: StatusId.ThermalLow, Reason: StatusLossReason.Removed, Stacks: 2 })
            world.Events.Add(ChargeAfterThermalLowLost, ChargeOrAwakenHer);
    }

    public void Tick(float delta, float elapsed)
    {
        TheBubbleCleanses();
        autos.Tick();
    }

    private void ChargeOrAwakenHer()
    {
        if (utils.ChargeOrAwaken(garuda)) garuda?.BattleTalk(BattleTalkId.HowlTempest, 4000);
    }

    private void PlaysHerAnimation(ushort timeline, float holdsTheSwing)
    {
        garuda?.PlayActionTimeline(timeline);
        autos.Hold(holdsTheSwing);
    }

    private SimCharacter? Get(PartyRole role) => party.Get(role);

    private void SpawnGaruda()
    {
        garuda = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Garuda,
            NameId: BNpcNameId.Garuda,
            Level: Level,
            Targetable: true,
            LayoutId: BNpcLayoutId.Garuda,
            Placement: new Placement(GarudaPull, MathF.PI)));
        FaceTheMainTank();
    }

    private void FaceTheMainTank()
    {
        if (garuda is null || Get(PartyRole.MainTank) is not { } tank) return;
        garuda.SetTarget(tank, follow: false);
        garuda.KeepFacing(tank);
    }

    private void LandInTheMiddle() => garuda?.SetPosition(new Placement(Vector3.Zero, MathF.PI));

    private void GarudaBack()
    {
        garuda?.SetTargetable(true);
        FaceTheMainTank();
    }

    private void Whirlwind(SimEnemy singer, Vector3 at, float after)
    {
        var now = world.Events.Elapsed;
        state.AddPuddle(at, GreatWhirlwindRadius, now, now + after + GreatWhirlwindDecides);
        world.Events.Add(after, () => singer.CastFromHelper(Actions.GreatWhirlwind, at, at: OnLocation(at)));
    }

    private void FeatherRain(int rain, float targetAt, float castAt)
        => utils.FeatherRain(() => garuda, targetAt, castAt, state.FeatherRainBaits[rain],
            onTargeted: at => state.AddPuddle(at, FeatherRainRadius, targetAt, castAt + FeatherRainDecides));

    private void SpawnSatins(IReadOnlyList<Vector2> spots)
    {
        satins.Clear();
        foreach (var spot in spots)
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.SatinPlume,
                    NameId: BNpcNameId.SatinPlume,
                    Level: Level,
                    Targetable: true,
                    Placement: new Placement(new Vector3(spot.X, 0f, spot.Y), FacingCentre(spot)))) is { } satin)
                satins.Add(satin);
    }

    private void SatinsWalkTo(Vector3 gather)
    {
        foreach (var satin in satins)
        {
            var away = satin.Position - gather;
            var stop = away.Length() > SatinStopsShort ? gather + Vector3.Normalize(away) * SatinStopsShort : satin.Position;
            satin.MoveTo(stop, SatinWalkSpeed);
        }
    }

    private void SatinFalls(int index)
    {
        if (index < satins.Count) satins[index].Defeat();
    }

    private void SpawnSpiny() =>
        spiny = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.SpinyPlume,
            NameId: BNpcNameId.SpinyPlume,
            Level: Level,
            Targetable: true,
            Placement: new Placement(SpinySpawn, MathF.PI / 2f)));

    private void FixateSpinyOnTheOffTank()
    {
        if (spiny is null || Get(PartyRole.OffTank) is not { } tank) return;
        world.Tether(spiny, tank, TetherId.SpinyFixate);
        spiny.SetTarget(tank, follow: true, speed: SpinyWalkSpeed);
    }

    private void SpinyCyclone()
    {
        if (spiny is { Dead: false } && Get(PartyRole.OffTank) is { } tank && tank.IsAlive()) spiny.Cast(Actions.Cyclone, tank);
    }

    // It stops where it casts, and the bubble rises there.
    private void SpinyCastsGigastorm()
    {
        if (spiny is not { Dead: false }) return;
        state.BubbleWas = Flat(spiny.Position);
        if (spiny.Target is { } tank) spiny.SetTarget(tank, follow: false);
        spiny.Cast(Actions.Gigastorm);
    }

    private void BubbleRises()
    {
        if (state.BubbleWas is not { } at) return;
        state.Bubble = at;
        bubble = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.ThermalHighBubble,
            Placement = new Placement(new Vector3(at.X, 0f, at.Y), 0f),
        });
    }

    private void BubbleFades()
    {
        state.Bubble = null;
        bubble?.FadeOut();
        foreach (var member in party.ActiveMembers().Where(member => member.HasStatus(StatusId.ThermalHighBubble)).ToList())
            member.RemoveStatus(StatusId.ThermalHighBubble);
    }

    // Inside, a player holds its Thermal High and loses any Thermal Low it carries or takes.
    private void TheBubbleCleanses()
    {
        if (state?.Bubble is not { } centre) return;
        foreach (var member in party.ActiveMembers().ToList())
        {
            if (!member.IsAlive()) continue;
            var inside = Vector2.Distance(Flat(member.Position), centre) <= BubbleRadius;
            if (inside && !member.HasStatus(StatusId.ThermalHighBubble)) member.AddStatus(StatusId.ThermalHighBubble);
            if (!inside && member.HasStatus(StatusId.ThermalHighBubble)) member.RemoveStatus(StatusId.ThermalHighBubble);
            if (inside && member.HasStatus(StatusId.ThermalLow)) member.RemoveStatus(StatusId.ThermalLow);
        }
    }

    private void Friction(int which)
    {
        if (Get(state.FrictionTargets[which]) is { } target && target.IsAlive()) garuda?.Cast(Actions.Friction, target);
    }

    private SimEnemy? SpawnSister(uint nameId, uint layoutId) =>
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
            Placement: new Placement(Vector3.Zero, 0f)));

    private void SpawnSisters()
    {
        suparna = SpawnSister(BNpcNameId.Suparna, BNpcLayoutId.Suparna);
        chirada = SpawnSister(BNpcNameId.Chirada, BNpcLayoutId.Chirada);
    }

    private void Sisters(Action<SimEnemy> act)
    {
        if (suparna is not null) act(suparna);
        if (chirada is not null) act(chirada);
    }

    private static void StandFacingTheCentre(SimEnemy? sister, Vector2 at) =>
        sister?.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), FacingCentre(at)));

    private void PlaceSistersBesideHer()
    {
        StandFacingTheCentre(suparna, new Vector2(-SistersAppearFrom, 0f));
        StandFacingTheCentre(chirada, new Vector2(SistersAppearFrom, 0f));
    }

    private void PlaceSistersToSing()
    {
        StandFacingTheCentre(suparna, UwuP1GarudaState.Towards(state.SisterCardinals[0]) * SisterSongsFrom);
        StandFacingTheCentre(chirada, UwuP1GarudaState.Towards(state.SisterCardinals[1]) * SisterSongsFrom);
    }

    private void MarkTheSistersSongs()
    {
        foreach (var role in state.SistersSongTargets) Lockon(Get(role), LockonId.MistralSong);
    }

    private void SistersSing()
    {
        if (Get(state.SistersSongTargets[0]) is { } first && first.IsAlive()) suparna?.Cast(Actions.MistralSongSuparnaChirada, first);
        if (Get(state.SistersSongTargets[1]) is { } second && second.IsAlive()) chirada?.Cast(Actions.MistralSongSuparnaChirada, second);
    }

    private void EyeOfTheStorm()
    {
        if (garuda is null) return;
        garuda.CastFromHelper(Actions.EyeOfTheStorm, at: new Placement(garuda.Position, garuda.Rotation));
    }

    private void PlaceSistersToTether()
    {
        StandFacingTheCentre(suparna, new Vector2(-SisterTethersFrom, 0f));
        StandFacingTheCentre(chirada, new Vector2(SisterTethersFrom, 0f));
    }

    private void TetherMesohighs()
    {
        mesohighs.Clear();
        Sisters(sister => mesohighs.Add(world.Tether(sister, End.ClosestPlayer(), TetherId.Mesohigh)));
    }

    // Thermal Low comes off in Super Cyclone (OnStatusLost).
    private void Mesohighs()
    {
        foreach (var tether in mesohighs)
        {
            if (tether is { A: SimEnemy sister, B: { } holder }) sister.Cast(Actions.Mesohigh, holder);
            tether.Despawn();
        }
        mesohighs.Clear();
    }

    private void FailUnlessGarudaWoke()
    {
        if (!IsWoken(garuda)) world.Fail("Garuda wasn't woken", freeze: true);
    }

    private void Woken(Action<SimEnemy> act)
    {
        if (garuda is { Dead: false } woken && IsWoken(woken)) act(woken);
    }

    private void FallsAndLeavesHerLight()
    {
        if (garuda is null || garuda.Dead) return;
        garuda.BattleTalk(BattleTalkId.GarudasPowerFails, 4000);
        garuda.SetTargetable(false);
        world.Events.Add(0.09f, () => garuda?.PlayActionTimeline(ActionTimelineId.WarpStart));
        if (!IsWoken(garuda)) return;
        UwuLight.Drop(world, LightShowsAfterHerFall, () => garuda, "Garuda", state.TakesTheLight);
        world.Events.Add(4.0f, EachKeepsOneThermalLow);
    }

    private void EachKeepsOneThermalLow()
    {
        foreach (var seat in KeepOneThermalLow)
        {
            if (Get(seat) is not { } member || !member.IsAlive()) continue;
            var stacks = member.FindStatus(StatusId.ThermalLow)?.Stacks ?? 0;
            if (stacks != 1)
                world.Fail($"{SettingsGrid.RoleLabel(seat)} left Garuda with {stacks} Thermal Low; Ultima's Mesohighs need one each on MT, H1, H2 and R1");
        }
    }

    private static float FacingCentre(Vector2 from) => MathF.Atan2(-from.X, -from.Y);

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
}
