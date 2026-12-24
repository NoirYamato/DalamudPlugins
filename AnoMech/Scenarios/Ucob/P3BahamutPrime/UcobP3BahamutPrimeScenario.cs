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

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

// UCoB P3, Bahamut Prime, from 5 s before Seventh Umbral Era. No health is played, so the phase runs on the game's clock.
// No enmity either: each time he turns targetable he takes the seat the party's tanks hold him with (the main tank for
// the transition, Quickmarch and Fellruin, the off tank for Blackfire, Heavensfall and Tenstrike), until a Provoke gives
// him to another.
//
// The transition: Seventh Umbral Era throws the party out from the middle, three Calamitous Flames and Calamitous Blaze,
// which only a tank's limit break 3 lets a human live through with "Require tank mitigation" on. Then Flare Breath and
// Flatten on his tank between the trios: Quickmarch, Blackfire, Fellruin, Heavensfall, Tenstrike and Grand Octet. Each
// trio's bar brings Nael and Twintania beside him; the three take their spots for the trio as he turns untargetable, and
// the two leave once it is played. The run ends as Grand Octet's twisters go.
public sealed partial class UcobP3BahamutPrimeScenario : IScenario, IStartsFromAPart
{
    // The run's clock: Seventh Umbral Era lands at T, and each trio's bar starts its part.
    public const float T = 5.0f;
    public const float Q = T + 28.45f;
    public const float B = Q + 41.14f;
    public const float F = B + 51.23f;
    public const float H = F + 52.33f;
    public const float TS = H + 61.18f;
    public const float GO = TS + 56.99f;

    public static readonly IReadOnlyList<float> CalamitousFlamesAt = [T + 2.99f, T + 4.06f, T + 5.13f];
    public const float CalamitousBlazeAt = T + 8.00f;
    public const float TransitionTargetable = T + 11.04f;

    // Between the trios, on his target. Instant Flare Breaths leave his swings as they were; the bars hold them up.
    public static readonly IReadOnlyList<float> FlareBreathsAt =
        [T + 17.20f, Q + 28.88f, B + 37.85f, B + 39.95f, B + 42.05f, F + 33.90f, F + 48.20f, H + 48.84f, H + 50.95f, H + 53.04f, TS + 52.84f];
    public static readonly IReadOnlyList<float> FlattensAt = [T + 21.31f, Q + 32.98f, F + 39.04f, TS + 45.69f];
    public static readonly IReadOnlyList<float> GigaflaresAt = [B + 22.71f, F + 22.55f, H + 33.70f, TS + 32.58f];

    // He swings at his target every 3.03 s it is in reach and he is not casting, a bar holding the next swing back by
    // as long as it runs and 0.3 s more (Flatten's 3.7 s bar leaves 7.04 s between swings), an instant not at all.
    // After a trio's bar none comes until his first swing of the next stretch, which lands at once on his target
    // wherever it stands (after Blackfire it reaches the off tank in its tower), even as Fellruin's Gigaflare lands.
    public static readonly IReadOnlyList<float> SwingsResumeAt =
        [TransitionTargetable, Q + 26.77f, B + 22.62f, F + 28.56f, H + 33.62f, TS + 32.49f];
    public const float AutoAttackEvery = 3.03f;
    private const float AutoAttackReachPastTheHitboxes = 5f;
    // A swing held back by his tank out of reach starts his delay again; one late only by a frame keeps his beat.
    private const float SwingsOnTimeWithin = 0.1f;
    private const float BarHoldsHisSwingsPastItsEnd = 0.3f;

    // A trio's bar brings Nael 6.8 y from him, behind on his left, and Twintania 8.2 y behind on his right, facing as he
    // faces; he turns untargetable 6.02 s in, and by 7 s the three stand on their spots.
    public const float TrioUntargetableAfter = 6.02f;
    public const float TrioOnTheirSpotsAfter = 7.0f;
    // The three warp out from beside him a little after he turns untargetable, and back in on their spots just after
    // they are there.
    public const float TrioWarpsOutAfter = 6.05f;
    public const float TrioWarpsInAfter = 7.15f;
    // He shows in the middle as the phase begins, a second before Seventh Umbral Era.
    public const float HeArrivesAt = T - 0.95f;
    private const float NaelBesideHimOut = 6.8f;
    private const float NaelBesideHimAt = 225f;
    private const float TwintaniaBesideHimOut = 8.2f;
    private const float TwintaniaBesideHimAt = 135f;

    public string Name => "Bahamut Prime";
    public IPhase Phase => UcobZone.P3;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly UcobP3BahamutPrimeSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new UcobP3BahamutPrimeLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private UcobP3BahamutPrimeState state = null!;
    private IScenarioAi<UcobP3BahamutPrimeState>? strat;
    private SimEnemy? bahamut;
    private SimEnemy? nael;
    private FightSoFar? soFar;
    private SimEnemy? twintania;
    private SimEnemy? geminus;
    private SimEnemy? ragnarok;
    private UcobTwisters twisters = new();
    private UcobHatches hatches = new();
    private readonly Dictionary<int, SimEnemy?> dragons = [];
    private float nextSwing = float.PositiveInfinity;
    private bool reachesAnywhere;
    private bool barUp;
    private uint shakerMarks;

    internal UcobP3BahamutPrimeState? State => state;

    // UNVERIFIED: his track from the run's start.
    public float BgmSecondsAtStart => 0f;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UcobP3BahamutPrimeState(world.Rng, settingsWindow.Overrides, world.Party.PlayerRole);
        clock = new PhaseClock(world.Events, state.StartsAt);
        twisters = new UcobTwisters();
        hatches = new UcobHatches();
        dragons.Clear();
        nael = null;
        twintania = null;
        nextSwing = float.PositiveInfinity;
        (reachesAnywhere, barUp) = (false, false);
        shakerMarks = 0;
        SpawnBahamutAndHelpers();
        state.Bahamut = bahamut;
        state.Twisters = twisters;
        state.Hypernovas = new UcobPuddles(HypernovaPuddle);
        foreach (var slot in new[] { WaymarkSlot.A, WaymarkSlot.B, WaymarkSlot.C })
            state.Neurolinks.Spawn(world, NeurolinksAndDivesWaymarks.First(mark => mark.Slot == slot).Offset);
        soFar = null;
        if (state.StartsWith == UcobP3BahamutPrimePart.SeventhUmbralEra)
        {
            world.Party.LimitBreak.Set(TankPresses.LimitBreak3Bars);
            soFar = new FightSoFar(world, UcobFightSoFar.Twintania, UcobFightSoFar.Nael with { Beneath = () => nael });
            world.Events.Add(0f, () => soFar.Show([bahamut]));
        }
        else world.Events.Add(0f, PickUpMidPhase);
        strat = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<UcobP3BahamutPrimeState>)AiStrats[idx] : null;
        strat?.Run(state, world);

        clock.Add(HeArrivesAt, () => Warps.Play(world, bahamut, TimelineId.BahamutArrives));
        Transition();
        Quickmarch();
        Blackfire();
        Fellruin();
        Heavensfall();
        Tenstrike();
        GrandOctet();

        foreach (var at in FlareBreathsAt) clock.Add(at, () => AtHisTarget(Actions.FlareBreath));
        foreach (var at in FlattensAt) clock.Add(at, () => AtHisTarget(Actions.Flatten));
        foreach (var at in GigaflaresAt) clock.Add(at, () => bahamut?.Cast(Actions.Gigaflare));
        foreach (var at in SwingsResumeAt) clock.Add(at, () => (nextSwing, reachesAnywhere) = (world.Events.Elapsed, true));
    }

    public void Tick(float delta, float elapsed)
    {
        state.Neurolinks.Tick(world);
        state.LiquidHell.Tick(world);
        state.Hypernovas.Tick(world);
        soFar?.Tick();
        twisters.Tick(world, twintania);
        hatches.Tick(world);
        Swing(delta);
        strat?.Tick(state, world, delta);
        if (bahamut is { Targetable: true } him && him.IsAlive() && him.Target is { } target && target.IsAlive()) him.KeepFacing(target);
    }

    private void SpawnBahamutAndHelpers()
    {
        // UNVERIFIED: that he stands in the middle, untargetable, from before Seventh Umbral Era.
        bahamut = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.BahamutPrime,
            NameId: BNpcNameId.BahamutPrime,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Always,
            Visibility: state.StartsWith == UcobP3BahamutPrimePart.SeventhUmbralEra ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
            Placement: state.StartsWith == UcobP3BahamutPrimePart.Heavensfall
                ? FellruinSpot(state.FellruinLinkOf(UcobP3Boss.Bahamut))
                : new Placement(Vector3.Zero, HeadingTo(180f)),
            LayoutId: BNpcLayoutId.BahamutPrime));
        bahamut?.SetProvokable(true);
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

    // -- A later start --

    // The tank he last turned targetable on, and each stretch's swings from the first frame. He stands where the last
    // trio left him: in the middle, or after Fellruin where he turned targetable.
    private void PickUpMidPhase()
    {
        HeTakes(HeTurnsTargetableOn.Last(turn => turn.At < clock.Now).Seat);
        (nextSwing, reachesAnywhere) = (world.Events.Elapsed, true);
    }

    private static readonly (float At, PartyRole Seat)[] HeTurnsTargetableOn =
    [
        (TransitionTargetable, PartyRole.MainTank), (QuickmarchTargetable, PartyRole.MainTank), (BlackfireTargetable, PartyRole.OffTank),
        (FellruinTargetable, PartyRole.MainTank), (HeavensfallTargetable, PartyRole.OffTank), (TenstrikeTargetable, PartyRole.OffTank),
    ];

    // -- The transition --

    // From the middle, by his helpers. He turns targetable in the middle facing south.
    private void Transition()
    {
        var middle = new Placement(Vector3.Zero, HeadingTo(180f));
        clock.Add(T, () => bahamut?.CastFromHelper(Actions.SeventhUmbralEra(Actions.SeventhUmbralEraPush), at: middle));
        foreach (var at in CalamitousFlamesAt) clock.Add(at, () => bahamut?.CastFromHelper(Actions.CalamitousFlame, at: middle));
        clock.Add(CalamitousBlazeAt, () => bahamut?.CastFromHelper(Actions.CalamitousBlaze, at: middle));
        clock.Add(TransitionTargetable, () => HeTakes(PartyRole.MainTank));
    }

    // -- His swings and casts between the trios --

    private void Swing(float delta)
    {
        if (bahamut is not { } him || !him.IsAlive()) return;
        if (him.IsCasting)
        {
            nextSwing += delta;
            barUp = true;
            return;
        }
        if (barUp) nextSwing += BarHoldsHisSwingsPastItsEnd;
        barUp = false;
        var now = world.Events.Elapsed;
        if (!him.Targetable || now < nextSwing) return;
        if (him.Target is not { } target || !target.IsAlive()) return;
        if (!reachesAnywhere && Flat(him.Position, target.Position) > him.HitboxRadius + target.HitboxRadius + AutoAttackReachPastTheHitboxes) return;
        him.Cast(Actions.AutoAttack, target);
        nextSwing = (now - nextSwing < SwingsOnTimeWithin ? nextSwing : now) + AutoAttackEvery;
        reachesAnywhere = false;
    }

    private void AtHisTarget(EnemyAction action)
    {
        if (bahamut is not { } him || !him.IsAlive() || !him.Targetable) return;
        if (him.Target is { } target && target.IsAlive()) him.Cast(action, target);
    }

    // He turns targetable on the seat that holds him for the stretch.
    private void HeTakes(PartyRole seat)
    {
        if (bahamut is not { } him) return;
        him.SetTargetable(true);
        if (LivingOrNext(seat) is { } tank) him.SetTarget(tank, follow: false);
    }

    // Back from a trio to the middle, facing south, by a warp. UNVERIFIED: he shows there about a second before he turns
    // targetable, here with it.
    private void BackToTheMiddle(PartyRole seat)
    {
        bahamut?.TeleportTo(new Placement(Vector3.Zero, HeadingTo(180f)));
        bahamut?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        HeTakes(seat);
    }

    // -- The trios --

    // The bar, then the trio's own: untargetable, the three warping onto their spots, and the two leaving once it is
    // played, warping out unless `theyFade`.
    private void Trio(float at, uint trioId, Func<(Placement Bahamut, Placement Nael, Placement Twintania)> spots, float? theyLeaveAt,
        bool theyFade = false)
    {
        clock.Add(at, () => TrioBar(trioId));
        clock.Add(at + TrioUntargetableAfter, HeLeavesHisTank);
        clock.Add(at + TrioWarpsOutAfter, () => TheyWarp(ActionTimelineId.WarpStart, ActionTimelineId.WarpStart2));
        clock.Add(at + TrioOnTheirSpotsAfter, () =>
        {
            var (his, hers, twins) = spots();
            bahamut?.TeleportTo(his);
            nael?.TeleportTo(hers);
            twintania?.TeleportTo(twins);
        });
        clock.Add(at + TrioWarpsInAfter, () => TheyWarp(ActionTimelineId.WarpEnd, ActionTimelineId.WarpEnd2));
        if (theyLeaveAt is { } leave) clock.Add(leave, theyFade ? TheyLeave : TheyWarpAway);
    }

    // Nael and Bahamut take the plain warps, Twintania the 2s.
    private void TheyWarp(ushort plain, ushort twintanias)
    {
        bahamut?.PlayActionTimeline(plain);
        nael?.PlayActionTimeline(plain);
        twintania?.PlayActionTimeline(twintanias);
    }

    private void TrioBar(uint trioId)
    {
        if (bahamut is not { } him) return;
        (nextSwing, reachesAnywhere) = (float.PositiveInfinity, false);
        him.Cast(Actions.Trio(trioId));
        var facing = BearingOf(him.Rotation);
        nael = SpawnBeside(BNpcBaseId.Nael, BNpcNameId.Nael, NaelBesideHimOut, facing + NaelBesideHimAt, him);
        twintania = SpawnBeside(BNpcBaseId.Twintania, BNpcNameId.Twintania, TwintaniaBesideHimOut, facing + TwintaniaBesideHimAt, him);
        Warps.Play(world, nael, ActionTimelineId.WarpEnd);
        Warps.Play(world, twintania, ActionTimelineId.WarpEnd2);
        state.Nael = nael;
        state.Twintania = twintania;
    }

    // They warp in beside him with his bar. UNVERIFIED: that neither shows in the enemy list.
    private SimEnemy? SpawnBeside(uint baseId, uint nameId, float distance, float bearing, SimEnemy him)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId,
            NameId: nameId,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(him.Position with { Y = 0f } + distance * Dir3(bearing), him.Rotation)));

    private void HeLeavesHisTank()
    {
        if (bahamut is not { } him) return;
        him.SetTargetable(false);
        him.SetTarget(null);
        him.KeepFacing(null);
    }

    private void TheyLeave()
    {
        nael?.FadeOut();
        twintania?.FadeOut();
    }

    private void TheyWarpAway()
    {
        Warps.OutAndAway(world, nael);
        Warps.OutAndAway(world, twintania, ActionTimelineId.WarpStart2);
    }

    // Rim spots, 0 north and clockwise by 45 degrees, facing the middle.
    private static Placement OnTheRim(float radius, float bearing) => new(Compass(radius, bearing), HeadingTo(bearing + 180f));

    // -- Shared pieces --

    private void Lockon(IEnumerable<PartyRole> seats, uint lockonId)
    {
        foreach (var member in Living(seats)) member.AttachLockonVfx(lockonId);
    }

    // Megaflare's bursts on their targets, and its stack on one, from his helpers.
    private void MegaflareSpreads(IEnumerable<PartyRole> seats)
    {
        foreach (var member in Living(seats))
            bahamut?.CastFromHelper(Actions.MegaflareSpread, member, at: new Placement(member.Position with { Y = 0f }, 0f));
    }

    private void MegaflareStack(PartyRole seat, EnemyAction? stack = null)
    {
        if (LivingOrNext(seat) is { } member)
            bahamut?.CastFromHelper(stack ?? Actions.MegaflareStack, member, at: new Placement(member.Position with { Y = 0f }, 0f));
    }

    // Tempest Wing: a tether from each of two players to him, which whoever steps into its line takes over.
    private void TempestWingTethers(IEnumerable<PartyRole> seats)
    {
        if (bahamut is not { } him) return;
        foreach (var member in Living(seats)) state.TempestWings.Add(world.Tether(End.Passable(member), him, TetherId.TempestWing));
    }

    // His wing on each holder, then a burst round where each stood that spares the holder.
    private void TempestWing()
    {
        if (bahamut is not { } him) return;
        var holders = state.TempestWings.Where(tether => tether.IsActive).Select(tether => tether.A).OfType<SimCharacter>()
            .Where(holder => holder.IsAlive()).Distinct().ToList();
        foreach (var tether in state.TempestWings) tether.Despawn();
        state.TempestWings.Clear();
        if (holders.Count == 0) return;
        him.Cast(Actions.TempestWing(holders));
        foreach (var holder in holders)
        {
            var spot = new Placement(holder.Position with { Y = 0f }, 0f);
            world.Events.Add(TempestWingBlastAfter, () => bahamut?.CastFromHelper(Actions.TempestWingBlast, at: spot, originator: holder));
        }
    }

    public const float TempestWingBlastAfter = 1.15f;

    // His cast on himself, and a cone from the middle through each marked player as it stands; a mark is left where each
    // stood a second later, for 12 s. UNVERIFIED: the marks' Arg2.
    private void EarthShakers(IEnumerable<PartyRole> seats)
    {
        if (bahamut is not { } him) return;
        var targets = Living(seats).ToList();
        if (targets.Count == 0) return;
        him.Cast(Actions.EarthShaker);
        foreach (var member in targets)
        {
            var spot = member.Position with { Y = 0f };
            him.CastFromHelper(Actions.EarthShakerCone, at: new Placement(Vector3.Zero, HeadingFrom(Vector3.Zero, spot)));
            world.Events.Add(EarthShakerMarkAfter, () => LeaveAShakerMark(spot));
        }
    }

    public const float EarthShakerMarkAfter = 0.93f;
    public const float EarthShakerMarkLasts = 12f;
    private const uint EarthShakerArg2Base = 0x70;

    private void LeaveAShakerMark(Vector3 at)
    {
        var mark = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.EarthShaker,
            Placement = new Placement(at, 0f),
            EventId = DirectorEventId,
            TargetableStatus = 5,
            Arg2 = (EarthShakerArg2Base + shakerMarks++ % 0x10) << 16 | 3,
        });
        world.Events.Add(EarthShakerMarkLasts, () => mark?.Despawn());
    }

    private IEnumerable<SimCharacter> Living(IEnumerable<PartyRole> seats)
        => seats.Select(world.Party.Get).OfType<SimCharacter>().Where(member => member.IsAlive());

    private SimCharacter? LivingOrNext(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member && member.IsAlive()) return member;
        return PerRole.All.Select(world.Party.Get).OfType<SimCharacter>().FirstOrDefault(other => other.IsAlive());
    }

    // A spot `radius` out from the middle, `bearing` degrees clockwise from north.
    public static Vector3 Compass(float radius, float bearing) => radius * Dir3(bearing);

    // The rotation that faces `bearing` degrees clockwise from north, and back.
    public static float HeadingTo(float bearing) => MathF.PI - bearing * MathF.PI / 180f;

    public static float BearingOf(float rotation)
    {
        var bearing = (MathF.PI - rotation) * 180f / MathF.PI % 360f;
        return bearing < 0f ? bearing + 360f : bearing;
    }

    private static Vector3 Dir3(float bearing)
    {
        var radians = bearing * MathF.PI / 180f;
        return new Vector3(MathF.Sin(radians), 0f, -MathF.Cos(radians));
    }

    private static float HeadingFrom(Vector3 from, Vector3 to) => MathF.Atan2(to.X - from.X, to.Z - from.Z);

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
