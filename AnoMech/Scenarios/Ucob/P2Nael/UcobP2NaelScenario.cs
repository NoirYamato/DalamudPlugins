using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P2Nael;

// UCoB P2, Nael deus Darnus, from 6 s before Heavensfall lands to her fall after the divebombs' Bahamut's Claw. No health
// is played, so the phase runs on the game's clock and she falls on cue. No enmity is played either: Dalamud Dive lands
// on the off tank, who held Twintania last, and her target is then the main tank's seat until a Provoke gives it to
// another.
//
// Heavensfall throws the party from the middle; two sets of eight Thermionic Burst cones from the middle, half the floor
// each, with Meteor Streams on four players and then the other four; Dalamud Dive; Bahamut's Claw; Bahamut's Favor
// brings five dragons to five of the eight rim spots. Then her quotes, each naming two moves (Lunar Dynamo, Iron Chariot,
// Thermionic Beam, Raven Dive), over the dragons' marks: Thunder on two players four times, an Iceball on every player
// in each of three sequences, four Fires (in, out, in, in), Doom on two, three and three players and a light patch from
// each Wings of Salvation to cleanse it. Ravensbeak, then the fourth quote with the divebombs: three marked players
// draw the dragons clockwise from north in twos and ones, and Hypernova drops a puddle on the farthest player four
// times. A last Bahamut's Claw, and she falls.
public sealed class UcobP2NaelScenario : IScenario, IStartsFromAPart
{
    // The run's clock: Heavensfall lands at N, and the divebombs count from the fourth quote, D.
    public const float N = 6.0f;
    public const float D = N + 131.25f;
    public const float SheFalls = D + 26.0f;

    // Her first swing as she turns targetable, then one each 3.03 s she isn't casting, within the sheet's range 5 past
    // both hitboxes.
    private const float SheTurnsTargetable = N + 13.55f;
    private const float AutoAttackEvery = 3.03f;
    private const float AutoAttackReachPastHerHitbox = 5f;

    // Retail's music: P1's track plays on, 141.45 s in, until the director changes it 3.12 s before Heavensfall lands,
    // and her arena with it.
    private const ushort BgmHers = 199;
    private const float BgmHersAt = N - 3.12f;

    public const float DragonsArrive = N + 19.66f;
    private const float DragonsTurnUntargetable = N + 20.81f;

    // Each quote's first move this long after her line, the second 3.1 s later.
    public static readonly IReadOnlyList<float> QuoteAt = [N + 30.98f, N + 59.33f, N + 92.66f, D];
    public const float QuoteFirstMoveAfter = 5.1f;
    public const float QuoteSecondMoveAfter = 8.2f;

    public static readonly IReadOnlyList<float> ConeBarsAt = [N + 3.96f, N + 8.09f];
    public static readonly IReadOnlyList<float> MeteorStreamsAt = [N + 5.5f, N + 8.6f];
    public const float DalamudDiveAt = N + 11.57f;
    public static readonly IReadOnlyList<float> ClawsAt = [N + 13.7f, N + 50.3f, N + 86.7f, D + 21.9f];
    public static readonly IReadOnlyList<float> ThundersAt = [N + 29.9f, N + 55.07f, N + 74.2f, N + 101.3f];
    public const float ThunderBurstAfter = 6.09f;
    public static readonly IReadOnlyList<float> FiresAt = [N + 41.9f, N + 57.1f, N + 83.3f, N + 104.4f];
    public const float FireTetherBefore = 5.12f;
    public static readonly IReadOnlyList<float> DeathstormsAt = [N + 39.7f, N + 69.0f, N + 105.2f];
    public const float DoomAfterDeathstorm = 1.1f;
    public static readonly IReadOnlyList<IReadOnlyList<float>> DoomTimers = [[6f, 10f], [6f, 10f, 16f], [6f, 10f, 16f]];
    public static readonly IReadOnlyList<IReadOnlyList<float>> WingsBarsAt =
    [
        [N + 39.9f, N + 44.0f],
        [N + 68.2f, N + 72.3f, N + 76.5f],
        [N + 104.7f, N + 108.8f, N + 112.9f],
    ];
    public const float WingsLandAfter = 3.0f;
    public const float LightPatchAfterWings = 0.64f;
    public static readonly IReadOnlyList<IReadOnlyList<float>> IcesAt =
    [
        [N + 32.9f, N + 34.9f, N + 36.9f, N + 38.9f, N + 48.2f, N + 50.2f, N + 52.2f, N + 54.2f],
        [N + 74.5f, N + 76.5f, N + 78.5f, N + 80.5f, N + 95.8f, N + 97.8f, N + 99.8f, N + 101.8f],
        Enumerable.Range(0, 8).Select(i => N + 110.1f + i * 1.1f).ToList(),
    ];
    public const float RavensbeakBarAt = N + 122.11f;

    // The divebombs, on D: a marker each 4 s; each dive locks on its marked player's spot 5.2 s after the marker
    // (UNVERIFIED: the bars aim at the marked player's spot near its marker) and flies 2.1 s later, in sets of two, one
    // and two.
    public static readonly IReadOnlyList<float> DiveMarkersAt = [D, D + 4.02f, D + 8.02f];
    public const float DiveLocksAfterMarker = 5.2f;
    public static readonly IReadOnlyList<float> CauterizeBarsAt = [D + 7.3f, D + 11.3f, D + 15.4f];
    public static readonly IReadOnlyList<int> DragonsPerDive = [2, 1, 2];
    public static readonly IReadOnlyList<float> HypernovasAt = [D + 5.21f, D + 6.77f, D + 8.42f, D + 9.98f];
    public const float HypernovaPuddleAfter = 1.0f;
    public static readonly IReadOnlyList<float> QuoteFourMovesAt = [D + 14.7f, D + 17.7f];
    public const float QuoteFourBeamAt = D + 16.9f;

    // UNVERIFIED: how long a puddle lasts (it burned 14 s on) and that Bleeding kills a second after a player walks in.
    public static readonly UcobPuddles.Kind HypernovaPuddle = new(EObjId.Hypernova, Radius: 5f, Lasts: 60f,
        StatusId.Bleeding, StatusFor: 15f, KillsAfter: 1.0f, Arg2Base: 0x20, Death: "stood in a Hypernova puddle");

    public string Name => "Nael deus Darnus";
    public IPhase Phase => UcobZone.P2;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly UcobP2NaelSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new UcobP2NaelLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private UcobP2NaelState state = null!;
    private IScenarioAi<UcobP2NaelState>? strat;
    private SimEnemy? nael;
    private SimEnemy? geminus;
    private SimEnemy? ragnarok;
    private readonly Dictionary<UcobDragon, SimEnemy?> dragons = [];
    private UcobLightPatches lightPatches = new();
    private UcobPuddles hypernovas = new(HypernovaPuddle);

    internal UcobP2NaelState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UcobP2NaelState(world.Rng, settingsWindow.Overrides, world.Party.PlayerRole);
        clock = new PhaseClock(world.Events, state.StartsAt);
        lightPatches = state.LightPatches;
        hypernovas = new UcobPuddles(HypernovaPuddle);
        dragons.Clear();
        state.Hypernovas = hypernovas;
        strat = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<UcobP2NaelState>)AiStrats[idx] : null;
        strat?.Run(state, world);
        SpawnNaelAndHelpers();
        state.Nael = nael;
        foreach (var slot in new[] { WaymarkSlot.A, WaymarkSlot.B, WaymarkSlot.C })
            state.Neurolinks.Spawn(world, NeurolinksAndDivesWaymarks.First(mark => mark.Slot == slot).Offset);
        if (state.StartsWith != UcobP2NaelPart.Heavensfall) world.Events.Add(0f, PickUpMidPhase);
        else world.Events.Add(0f, () => new FightSoFar(world, UcobFightSoFar.Twintania).Show([nael]));

        TheOpener();
        Quotes();
        TheDragons();
        TheDivebombs();
        clock.Add(SheFalls, SheFalls_);

        for (var swing = SheTurnsTargetable; swing < SheFalls; swing += AutoAttackEvery) clock.Add(swing, SwingAtHerTarget);
    }

    public float BgmSecondsAtStart => 141.45f;

    // A later start turns to her arena and track at once, with the Dalamud's sword already sunk.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        var startsAt = UcobP2NaelParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, UcobP2NaelParts.All));
        instanceWorld.Events.Add(MathF.Max(0f, BgmHersAt - startsAt), () => UcobZone.TurnTo(instanceWorld, UcobZone.NaelsWeather, BgmHers));
        UcobZone.Instance.SinkTheSword(instanceWorld, N - startsAt);
    }

    public void Tick(float delta, float elapsed)
    {
        state.Neurolinks.Tick(world);
        lightPatches.Tick(world);
        hypernovas.Tick(world);
        strat?.Tick(state, world, delta);
        if (nael is { Targetable: true } her && her.Target is { } target) her.KeepFacing(target);
    }

    // She waits on the rim; a later start has her where Dalamud Dive left her, on the off tank's spot, facing the middle.
    private void SpawnNaelAndHelpers()
    {
        var dived = (state.DiveSpot ?? Compass(8f, 0f)) with { Y = 0f };
        nael = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Nael,
            NameId: BNpcNameId.Nael,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible,
            Placement: state.StartsWith == UcobP2NaelPart.Heavensfall
                ? new Placement(Compass(Geometry.DragonRimRadius, 0f), HeadingTo(180f))
                : new Placement(dived, HeadingFrom(dived, Vector3.Zero))));
        nael?.SetProvokable(true);
        geminus = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.NaelGeminus,
            NameId: BNpcNameId.NaelGeminus,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper,
            Placement: new Placement(Vector3.Zero, 0f),
            ModelCharaId: ModelCharaId.Unseen));
        ragnarok = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Helper,
            NameId: BNpcNameId.Ragnarok,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper,
            Placement: new Placement(Vector3.Zero, 0f)));
    }

    // -- Heavensfall to Bahamut's Favor --

    private void TheOpener()
    {
        clock.Add(N - 5.09f, () => nael?.Cast(Actions.HeavensfallBar));
        clock.Add(N, () => ragnarok?.Cast(Actions.Heavensfall(HeavensfallPush)));
        for (var set = 0; set < UcobP2NaelState.ConeSets; set++)
        {
            var offset = state.ConesOffset[set];
            clock.Add(ConeBarsAt[set], () =>
            {
                foreach (var heading in ConeHeadings(offset))
                    ragnarok?.CastFromHelper(Actions.ThermionicBurst, at: new Placement(Vector3.Zero, HeadingTo(heading)));
            });
        }
        for (var set = 0; set < MeteorStreamsAt.Count; set++)
        {
            var targets = state.MeteorStreams[set];
            clock.Add(MeteorStreamsAt[set], () => MeteorStreams(targets));
        }
        clock.Add(DalamudDiveAt, () => DalamudDive(LivingOrNext(PartyRole.OffTank)));
        clock.Add(SheTurnsTargetable, SheTakesTheMainTank);
        foreach (var at in ClawsAt) Claw(at);
        clock.Add(N + 19.88f, () => nael?.Cast(Actions.BahamutsFavor));
        clock.Add(BahamutsFavorLands, TheyTakeBahamutsFavor);
    }

    private const float BahamutsFavorLands = N + 23.66f;

    private void TheyTakeBahamutsFavor()
    {
        foreach (var who in new[] { nael, geminus }) who?.AddStatus(StatusId.DamageUp, 9999f);
    }

    public const float HeavensfallPush = 10f;

    // Each set's eight cone lines, as bearings from north.
    public static IReadOnlyList<float> ConeHeadings(bool offset)
        => offset ? [20f, 70f, 110f, 160f, 200f, 250f, 290f, 340f] : [0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f];

    private void MeteorStreams(IEnumerable<PartyRole> on)
    {
        foreach (var seat in on)
            if (world.Party.Get(seat) is { } target && target.IsAlive())
                geminus?.CastFromHelper(Actions.MeteorStream, target, at: new Placement(Vector3.Zero, 0f));
    }

    // She lands on her target's spot, facing the middle.
    private void DalamudDive(SimCharacter? on)
    {
        if (nael is not { } her || on is null) return;
        var spot = on.Position with { Y = 0f };
        her.TeleportTo(new Placement(spot, HeadingFrom(spot, Vector3.Zero)));
        her.Cast(Actions.DalamudDive, on);
    }

    private void SheTakesTheMainTank() => SheTakes(PartyRole.MainTank);

    private void SheTakes(PartyRole seat)
    {
        if (nael is not { } her) return;
        her.SetTargetable(true);
        if (LivingOrNext(seat) is { } tank) her.SetTarget(tank, follow: false);
    }

    private void Claw(float at)
    {
        if (!clock.Plays(at)) return;
        for (var hit = 0; hit < Actions.ClawHits; hit++)
            clock.Add(at + hit * Actions.ClawHitsApart, () =>
            {
                if (nael is { } her && her.IsAlive() && HerTarget() is { } target) her.Cast(Actions.BahamutsClaw, target);
            });
    }

    private void SwingAtHerTarget()
    {
        if (nael is not { Targetable: true } her || !her.IsAlive() || her.AnimationLock) return;
        if (her.Target is not { } target || !target.IsAlive()) return;
        if (Flat(her.Position, target.Position) > her.HitboxRadius + target.HitboxRadius + AutoAttackReachPastHerHitbox) return;
        her.Cast(Actions.NaelAutoAttack, target);
    }

    // -- Her quotes --

    private void Quotes()
    {
        for (var quote = 0; quote < UcobP2NaelState.Quotes - 1; quote++)
        {
            var at = QuoteAt[quote];
            var second = state.QuoteSecondLine[quote];
            var (yell, first, then) = quote switch
            {
                0 => second ? (UcobQuotes.DynamoThenBeam, UcobQuoteMove.Dynamo, UcobQuoteMove.Beam) : (UcobQuotes.DynamoThenChariot, UcobQuoteMove.Dynamo, UcobQuoteMove.Chariot),
                1 => second ? (UcobQuotes.BeamThenDynamo, UcobQuoteMove.Beam, UcobQuoteMove.Dynamo) : (UcobQuotes.BeamThenChariot, UcobQuoteMove.Beam, UcobQuoteMove.Chariot),
                _ => second ? (UcobQuotes.DiveThenDynamo, UcobQuoteMove.RavenDive, UcobQuoteMove.Dynamo) : (UcobQuotes.DiveThenChariot, UcobQuoteMove.RavenDive, UcobQuoteMove.Chariot),
            };
            var beam = quote switch { 0 => 0, 1 => 1, _ => -1 };
            if (!clock.Plays(at)) continue;
            clock.Add(at, () => UcobQuotes.Say(yell));
            clock.Add(at + QuoteFirstMoveAfter, () => Move(first, beam));
            clock.Add(at + QuoteSecondMoveAfter, () => Move(then, beam));
        }

        clock.Add(RavensbeakBarAt, () =>
        {
            if (nael is { } her && her.IsAlive() && HerTarget() is { } target) her.Cast(Actions.Ravensbeak, target);
        });

        // The fourth: Meteor Streams on everyone then Dalamud Dive on her target, or Dalamud Dive then the Beam.
        var meteors = !state.QuoteSecondLine[3];
        clock.Add(D, () => UcobQuotes.Say(meteors ? UcobQuotes.MeteorsThenDalamudDive : UcobQuotes.DalamudDiveThenBeam));
        if (meteors)
        {
            clock.Add(QuoteFourMovesAt[0], () => MeteorStreams(PerRole.All));
            clock.Add(QuoteFourMovesAt[1], () => DalamudDive(HerTarget()));
        }
        else
        {
            clock.Add(QuoteFourMovesAt[0], () => DalamudDive(HerTarget()));
            clock.Add(QuoteFourBeamAt, () => Move(UcobQuoteMove.Beam, 2));
        }
    }

    private void Move(UcobQuoteMove move, int beam)
    {
        if (nael is not { } her || !her.IsAlive()) return;
        switch (move)
        {
            case UcobQuoteMove.Dynamo:
                her.Cast(Actions.LunarDynamo);
                break;
            case UcobQuoteMove.Chariot:
                her.Cast(Actions.IronChariot);
                break;
            case UcobQuoteMove.Beam:
                if (beam >= 0 && LivingOrNext(state.BeamTargets[beam]) is { } target) her.Cast(Actions.ThermionicBeam, target);
                break;
            case UcobQuoteMove.RavenDive:
                if (LivingOrNext(state.RavenDive) is { } diver) her.Cast(Actions.RavenDive, diver);
                break;
        }
    }

    // -- The dragons --

    private void TheDragons()
    {
        clock.Add(DragonsArrive, SpawnDragons);
        clock.Add(DragonsTurnUntargetable, DragonsTurnUntargetable_);

        for (var round = 0; round < ThundersAt.Count; round++)
        {
            var targets = state.Thunders[round];
            var at = ThundersAt[round];
            if (!clock.Plays(at)) continue;
            clock.Add(at, () =>
            {
                foreach (var seat in targets)
                    if (world.Party.Get(seat) is { } target && target.IsAlive()) Dragon(UcobDragon.Thunderwing)?.Cast(Actions.ChainLightning, target);
            });
            clock.Add(at + ThunderBurstAfter, () =>
            {
                foreach (var seat in targets)
                    if (world.Party.Get(seat) is { } target && target.IsAlive())
                        Dragon(UcobDragon.Thunderwing)?.CastFromHelper(Actions.ChainLightningBurst, target.Position with { Y = 0f },
                            new Placement(target.Position with { Y = 0f }, 0f));
            });
        }

        for (var fire = 0; fire < FiresAt.Count; fire++)
        {
            var seat = state.Fires[fire];
            var at = FiresAt[fire];
            var tetherAt = at - FireTetherBefore;
            if (clock.Plays(tetherAt)) clock.Add(tetherAt, () => FireTether(seat, FireTetherBefore));
            else if (clock.Plays(at)) world.Events.Add(0f, () => FireTether(seat, at - clock.Now));
            clock.Add(at, () =>
            {
                if (world.Party.Get(seat) is { } target && target.IsAlive()) Dragon(UcobDragon.Firehorn)?.Cast(Actions.Fireball, target);
            });
        }

        for (var sequence = 0; sequence < IcesAt.Count; sequence++)
            for (var ice = 0; ice < IcesAt[sequence].Count; ice++)
            {
                var seat = state.Ices[sequence][ice];
                clock.Add(IcesAt[sequence][ice], () =>
                {
                    if (world.Party.Get(seat) is { } target && target.IsAlive()) Dragon(UcobDragon.Iceclaw)?.Cast(Actions.Iceball, target);
                });
            }

        for (var round = 0; round < DeathstormsAt.Count; round++)
        {
            var targets = state.Dooms[round];
            var timers = DoomTimers[round];
            var at = DeathstormsAt[round];
            if (!clock.Plays(at)) continue;
            clock.Add(at, () =>
            {
                foreach (var seat in targets)
                    if (world.Party.Get(seat) is { } target && target.IsAlive()) Dragon(UcobDragon.TailOfDarkness)?.Cast(Actions.Deathstorm, target);
            });
            clock.Add(at + DoomAfterDeathstorm, () =>
            {
                for (var i = 0; i < targets.Count; i++)
                    if (world.Party.Get(targets[i]) is { } target) lightPatches.Doom(world, target, timers[i]);
            });
        }

        var wings = 0;
        foreach (var round in WingsBarsAt)
            foreach (var bar in round)
            {
                var seat = state.Wings[wings++];
                clock.Add(bar, () => Wings(seat));
            }
    }

    private void SpawnDragons()
    {
        foreach (var (kind, spot) in state.DragonSpots)
        {
            var at = Compass(Geometry.DragonRimRadius, spot * 45f);
            var dragon = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: DragonBase(kind),
                NameId: DragonName(kind),
                Level: UcobConstants.Level,
                Targetable: true,
                EnemyList: EnemyListMode.Manual,
                Visibility: SpawnVisibility.Visible,
                Placement: new Placement(at, HeadingFrom(at, Vector3.Zero))));
            dragon?.SetVisibleInEnemyList(true);
            dragons[kind] = dragon;
        }
    }

    private void DragonsTurnUntargetable_()
    {
        foreach (var dragon in dragons.Values.OfType<SimEnemy>())
        {
            dragon.SetTargetable(false);
            dragon.SetVisibleInEnemyList(false);
        }
    }

    private void FireTether(PartyRole seat, float lasts)
    {
        if (Dragon(UcobDragon.Firehorn) is { } firehorn && world.Party.Get(seat) is { } target && target.IsAlive())
            world.Tether(firehorn, target, TetherId.Fireball, lasts);
    }

    // The spot is where its player stands as the bar starts; the patch of light shows after it lands.
    private void Wings(PartyRole seat)
    {
        if (LivingOrNext(seat) is not { } target || Dragon(UcobDragon.FangOfLight) is not { } fang) return;
        var spot = target.Position with { Y = 0f };
        fang.Cast(Actions.WingsOfSalvation, spot);
        world.Events.Add(WingsLandAfter + LightPatchAfterWings, () => lightPatches.Show(world, spot));
    }

    // -- The divebombs --

    private void TheDivebombs()
    {
        var marked = new PartyRole?[UcobP2NaelState.DiveMarkerCount];
        var locked = new Vector3?[UcobP2NaelState.DiveMarkerCount];
        for (var marker = 0; marker < DiveMarkersAt.Count; marker++)
        {
            var index = marker;
            clock.Add(DiveMarkersAt[index], () =>
            {
                marked[index] = NextMarked(marked, index);
                if (marked[index] is { } seat && world.Party.Get(seat) is { } member && member.IsAlive())
                    member.AttachLockonVfx(LockonId.Divebomb);
                state.DiveMarked[index] = marked[index];
            });
            clock.Add(DiveMarkersAt[index] + DiveLocksAfterMarker, () =>
            {
                if (marked[index] is { } seat && world.Party.Get(seat) is { } member && member.IsAlive())
                    locked[index] = member.Position with { Y = 0f };
                else locked[index] = DefaultBaitSpot(index);
                state.DiveLocked[index] = locked[index];
                foreach (var dragon in DiveSet(index))
                    if (Dragon(dragon) is { } flier && locked[index] is { } point) flier.Face(point);
            });
            clock.Add(CauterizeBarsAt[index], () =>
            {
                foreach (var dragon in DiveSet(index))
                    if (Dragon(dragon) is { } flier && flier.IsAlive())
                    {
                        if (locked[index] is { } point) flier.Face(point);
                        flier.Cast(Actions.Cauterize((int)dragon, marked[index] is { } seat ? world.Party.Get(seat) : null));
                    }
            });
            clock.Add(CauterizeBarsAt[index] + 5.0f, () =>
            {
                foreach (var dragon in DiveSet(index)) Dragon(dragon)?.FadeOut();
            });
        }

        foreach (var at in HypernovasAt)
            clock.Add(at, () =>
            {
                if (nael is not { } her || !her.IsAlive() || Farthest(her.Position) is not { } target) return;
                var spot = target.Position with { Y = 0f };
                her.Cast(Actions.Hypernova, spot);
                world.Events.Add(HypernovaPuddleAfter, () => hypernovas.Show(world, spot));
            });
    }

    // The dragons a dive sends, clockwise from north: the first two, the third, the last two.
    internal IReadOnlyList<UcobDragon> DiveSet(int dive)
    {
        var order = state.DiveOrder;
        var skip = DragonsPerDive.Take(dive).Sum();
        return order.Skip(skip).Take(DragonsPerDive[dive]).ToList();
    }

    private static Vector3 DefaultBaitSpot(int dive)
        => NeurolinksAndDivesWaymarks.First(mark => mark.Slot == dive switch { 0 => WaymarkSlot.D, 1 => WaymarkSlot.Two, _ => WaymarkSlot.Three }).Offset;

    // A seat the settings deal this marker takes it; otherwise down the rolled order, past whoever she holds, whoever
    // was marked already and every seat the settings deal a marker or none.
    private PartyRole? NextMarked(IReadOnlyList<PartyRole?> already, int marker)
    {
        var holding = nael?.Target;
        bool Free(PartyRole seat) => !already.Contains(seat) && world.Party.Get(seat) is { } member && member.IsAlive() && member != holding;
        foreach (var (seat, forced) in state.ForcedDiveMarkers)
            if (forced == marker && Free(seat)) return seat;
        foreach (var seat in state.DiveMarkerOrder)
            if (!state.ForcedDiveMarkers.ContainsKey(seat) && Free(seat)) return seat;
        return null;
    }

    // UNVERIFIED: that Hypernova picks the living player farthest from her.
    private SimCharacter? Farthest(Vector3 from)
        => world.Party.ActiveMembers().Where(member => member.IsAlive()).MaxBy(member => Flat(member.Position, from));

    private void SheFalls_()
    {
        if (nael is not { } her) return;
        her.SetTargetable(false);
        her.SetTarget(null);
        Warps.OutAndAway(world, her);
        foreach (var dragon in dragons.Values.OfType<SimEnemy>().Where(dragon => dragon.IsAlive()))
        {
            dragon.PlayActionTimeline(TimelineId.SpecialDepop);
            dragon.FadeOut();
        }
    }

    // -- A later start --

    // She stands on her target, Damage Up from Bahamut's Favor, the dragons up on the rim and out of reach. After
    // Ravensbeak the off tank holds her and the main tank carries its vulnerability. The party carries the Fire and
    // Ice the phase so far left it.
    private void PickUpMidPhase()
    {
        var afterRavensbeak = clock.Now > RavensbeakBarAt + Actions.Ravensbeak.ReleasesAfter();
        SheTakes(afterRavensbeak ? PartyRole.OffTank : PartyRole.MainTank);
        TheyTakeBahamutsFavor();
        SpawnDragons();
        DragonsTurnUntargetable_();
        if (afterRavensbeak)
            Carry(PartyRole.MainTank, StatusId.PiercingResistanceDownII, RavensbeakBarAt + Actions.Ravensbeak.ReleasesAfter(),
                Actions.RavensbeakVulnerability);
        CarryTheElements();
    }

    // Each Iceball lands on its player alone. A Fire lands on its player, and an in Fire (all but the second) on
    // everyone without Firescorched too, who stack with it while the Firescorched stand off. Either takes the other's
    // status off whoever it finds with it, and leaves its own on whoever had neither.
    private void CarryTheElements()
    {
        var landings = new List<(float At, int Fire, PartyRole Seat)>();
        for (var sequence = 0; sequence < IcesAt.Count; sequence++)
            for (var ice = 0; ice < IcesAt[sequence].Count; ice++)
                landings.Add((IcesAt[sequence][ice] + LandsAfter(Actions.Iceball), -1, state.Ices[sequence][ice]));
        for (var fire = 0; fire < FiresAt.Count; fire++)
            landings.Add((FiresAt[fire] + LandsAfter(Actions.Fireball), fire, state.Fires[fire]));

        var held = new Dictionary<PartyRole, (ushort Status, float Until)>();
        bool Holds(PartyRole seat, ushort status, float at) => held.TryGetValue(seat, out var h) && h.Status == status && h.Until > at;
        foreach (var (at, fire, seat) in landings.Where(landing => landing.At < clock.Now).OrderBy(landing => landing.At))
        {
            var (own, other) = fire >= 0 ? (StatusId.Firescorched, StatusId.Icebitten) : (StatusId.Icebitten, StatusId.Firescorched);
            var hit = fire is 0 or 2 or 3 ? PerRole.All.Where(each => each == seat || !Holds(each, StatusId.Firescorched, at)).ToList() : [seat];
            foreach (var each in hit)
            {
                if (Holds(each, own, at)) continue;
                if (Holds(each, other, at)) held.Remove(each);
                else held[each] = (own, at + UcobElements.ElementFor);
            }
        }
        foreach (var (seat, (status, until)) in held) Carry(seat, status, until - UcobElements.ElementFor, UcobElements.ElementFor);
    }

    // A status that came at `cameAt` on the phase's clock, for what is left of it.
    private void Carry(PartyRole seat, ushort statusId, float cameAt, float lasts)
    {
        var left = cameAt + lasts - clock.Now;
        if (left > 0f && world.Party.Get(seat) is { } member && member.IsAlive()) member.AddStatus(statusId, left);
    }

    // Fire and Ice show with their damage.
    private static float LandsAfter(EnemyAction action) => action.ResolvesAfter() + action.Timing.ImpactDelay;

    private SimEnemy? Dragon(UcobDragon kind) => dragons.GetValueOrDefault(kind);

    private SimCharacter? HerTarget()
        => nael?.Target is { } target && target.IsAlive() ? target : LivingOrNext(PartyRole.MainTank);

    private SimCharacter? LivingOrNext(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member && member.IsAlive()) return member;
        return PerRole.All.Select(world.Party.Get).OfType<SimCharacter>().FirstOrDefault(other => other.IsAlive());
    }

    private static uint DragonBase(UcobDragon kind) => kind switch
    {
        UcobDragon.Firehorn => BNpcBaseId.Firehorn,
        UcobDragon.Iceclaw => BNpcBaseId.Iceclaw,
        UcobDragon.Thunderwing => BNpcBaseId.Thunderwing,
        UcobDragon.TailOfDarkness => BNpcBaseId.TailOfDarkness,
        _ => BNpcBaseId.FangOfLight,
    };

    private static uint DragonName(UcobDragon kind) => kind switch
    {
        UcobDragon.Firehorn => BNpcNameId.Firehorn,
        UcobDragon.Iceclaw => BNpcNameId.Iceclaw,
        UcobDragon.Thunderwing => BNpcNameId.Thunderwing,
        UcobDragon.TailOfDarkness => BNpcNameId.TailOfDarkness,
        _ => BNpcNameId.FangOfLight,
    };

    // A spot `radius` out from the middle, `bearing` degrees clockwise from north.
    public static Vector3 Compass(float radius, float bearing)
    {
        var radians = bearing * MathF.PI / 180f;
        return new Vector3(radius * MathF.Sin(radians), 0f, -radius * MathF.Cos(radians));
    }

    // The rotation that faces `bearing` degrees clockwise from north.
    public static float HeadingTo(float bearing) => MathF.PI - bearing * MathF.PI / 180f;

    private static float HeadingFrom(Vector3 from, Vector3 to) => MathF.Atan2(to.X - from.X, to.Z - from.Z);

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
