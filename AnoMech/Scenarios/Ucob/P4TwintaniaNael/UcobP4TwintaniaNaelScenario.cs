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

namespace AnoMech.Scenarios.Ucob.P4TwintaniaNael;

// UCoB P4, Twintania and Nael together, from 5 s before Bahamut Prime's favour lands to both falling. No health is
// played, so the phase runs on the game's clock and both fall on cue. No enmity either: as they turn targetable
// Twintania takes the main tank's seat and Nael the off tank's, until a Provoke gives either to another.
//
// Plummet on Twintania's target and five Bahamut's Claws on Nael's; Liquid Hell five times on whoever stands farthest
// from Twintania; Generate marks three of the four DPS; twisters; Nael's quote, naming three moves; twisters again;
// Megaflare; Death Sentence and Ravensbeak, after which the tanks swap. Then the same again with a quote that opens with
// the other move, the busters before Megaflare and their fall: every player tethered to Nael, she falls as Twintania's
// Twin Fury starts, which is cut short, and Twintania falls two seconds later.
public sealed class UcobP4TwintaniaNaelScenario : IScenario, IStartsFromAPart
{
    // The run's clock: Bahamut Prime's favour lands at A.
    public const float A = 5.0f;

    public const float Targetable = A + 1.42f;
    private const float StandGuardAt = A - 3.60f;
    private const float TwintaniaDamageUpAt = A + 0.18f;
    private const float NaelDamageUpAt = A + 0.31f;

    // Twintania walks a few yalms north-east once targetable, where PF tanks hold her, and Nael stays where she came in;
    // neither moves after that.
    private const float TwintaniaWalksAt = A + 1.6f;
    public static readonly Vector3 TwintaniaComesIn = new(-5.5f, 0f, -11f);
    public static readonly Vector3 TwintaniaStands = new(-1.4f, 0f, -13.4f);
    public static readonly Vector3 NaelStands = new(5.5f, 0f, -11f);

    // Each swings at its target once targetable, then every 3.03 s it isn't casting, within the sheet's range 5 past
    // both hitboxes.
    private const float TwintaniaFirstSwing = A + 1.42f;
    private const float NaelFirstSwing = A + 2.44f;
    private const float AutoAttackEvery = 3.03f;
    private const float AutoAttackReachPastTheHitboxes = 5f;

    public static readonly IReadOnlyList<float> PlummetsAt = [A + 9.58f, A + 66.22f];
    public static readonly IReadOnlyList<float> ClawsAt = [A + 9.58f, A + 66.34f];
    public static readonly IReadOnlyList<float> LiquidHellsAt = [A + 12.81f, A + 75.51f];
    public const int LiquidHellDrops = 5;
    public const float LiquidHellApart = 1.16f;
    public static readonly IReadOnlyList<float> GeneratesAt = [A + 18.40f, A + 81.12f];
    public static readonly IReadOnlyList<float> TwisterBarsAt = [A + 23.84f, A + 40.97f, A + 86.55f, A + 103.81f];
    public const float TwistersDropAfter = 1.96f;
    public static readonly IReadOnlyList<float> QuotesAt = [A + 28.56f, A + 91.31f];
    public static readonly IReadOnlyList<float> QuoteMovesAfter = [5.12f, 8.20f, 11.35f];
    public static readonly IReadOnlyList<float> MegaflaresAt = [A + 49.08f, A + 125.99f];
    public static readonly IReadOnlyList<float> DeathSentencesAt = [A + 58.11f, A + 113.97f];
    public static readonly IReadOnlyList<float> RavensbeaksAt = [A + 58.22f, A + 114.87f];

    private const float NaelLosesDamageUpAt = A + 131.85f;
    private const float TetheredToNaelAt = A + 131.89f;
    public const float TwinFuryAt = A + 131.98f;
    private const float OnYourKneesAt = A + 132.92f;
    public const float NaelFalls = A + 133.90f;
    private const float TwinFuryCutAt = A + 134.13f;
    public const float TwintaniaFalls = A + 136.18f;

    // The count to the Teraflare that ends the phase, which no one is seen to say. The Teraflare itself isn't played.
    public static readonly IReadOnlyList<(float At, uint Line, uint Ms)> TeraflareCount =
    [
        (OnYourKneesAt + 6.16f, BattleTalkId.TenSecondsToTeraflare, BattleTalkMs),
        (OnYourKneesAt + 11.16f, BattleTalkId.FiveSecondsToTeraflare, CountMs),
        (OnYourKneesAt + 12.14f, BattleTalkId.FourSecondsToTeraflare, CountMs),
        (OnYourKneesAt + 13.12f, BattleTalkId.ThreeSeconds, CountMs),
        (OnYourKneesAt + 14.15f, BattleTalkId.TwoSeconds, CountMs),
        (OnYourKneesAt + 15.13f, BattleTalkId.OneSecond, CountMs),
    ];

    private const uint BattleTalkMs = 3000;
    private const uint CountMs = 1000;

    // UNVERIFIED: how long each corpse lies before it fades.
    private const float CorpseFadesAfter = 3f;

    public string Name => "Twintania and Nael";
    public IPhase Phase => UcobZone.P4;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly UcobP4TwintaniaNaelSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new UcobP4TwintaniaNaelLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private UcobP4TwintaniaNaelState state = null!;
    private IScenarioAi<UcobP4TwintaniaNaelState>? strat;
    private SimEnemy? twintania;
    private SimEnemy? nael;
    private SimEnemy? bahamutPrime;
    private UcobTwisters twisters = new();
    private UcobHatches hatches = new();

    internal UcobP4TwintaniaNaelState? State => state;

    // UNVERIFIED: P3's track, this far in as the run starts.
    public float BgmSecondsAtStart => 347f;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UcobP4TwintaniaNaelState(world.Rng, settingsWindow.Overrides, world.Party.PlayerRole);
        clock = new PhaseClock(world.Events, state.StartsAt);
        twisters = new UcobTwisters();
        hatches = new UcobHatches();
        SpawnBothAndBahamutPrime();
        state.Twintania = twintania;
        state.Nael = nael;
        foreach (var slot in new[] { WaymarkSlot.A, WaymarkSlot.B, WaymarkSlot.C })
            state.Neurolinks.Spawn(world, NeurolinksAndDivesWaymarks.First(mark => mark.Slot == slot).Offset);
        if (state.StartsWith != UcobP4TwintaniaNaelPart.Favour) world.Events.Add(0f, PickUpMidPhase);
        strat = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<UcobP4TwintaniaNaelState>)AiStrats[idx] : null;
        strat?.Run(state, world);

        clock.Add(StandGuardAt, () => nael?.BattleTalk(BattleTalkId.StandGuard, BattleTalkMs));
        clock.Add(A, BahamutPrimesFavor);
        clock.Add(TwintaniaDamageUpAt, () => twintania?.AddStatus(StatusId.DamageUp, 9999f));
        clock.Add(NaelDamageUpAt, () => nael?.AddStatus(StatusId.DamageUp, 9999f));
        clock.Add(Targetable, BothTakeATank);
        clock.Add(TwintaniaWalksAt, () => twintania?.MoveTo(TwintaniaStands, Geometry.TwintaniaSpeed));

        for (var round = 0; round < 2; round++)
        {
            var at = round;
            clock.Add(PlummetsAt[at], () => AtHerTarget(twintania, Actions.Plummet));
            Claws(ClawsAt[at]);
            LiquidHells(LiquidHellsAt[at]);
            var marked = state.Hatches[at];
            clock.Add(GeneratesAt[at], () => Generate(marked));
            Quote(QuotesAt[at], state.Quotes[at], state.Beams[at], state.RavenDives[at]);
        }
        for (var set = 0; set < UcobP4TwintaniaNaelState.TwisterSets; set++) Twisters(TwisterBarsAt[set], state.Twisters[set]);
        foreach (var at in MegaflaresAt) clock.Add(at, () => nael?.Cast(Actions.Megaflare));
        foreach (var at in DeathSentencesAt) clock.Add(at, () => AtHerTarget(twintania, Actions.DeathSentence));
        foreach (var at in RavensbeaksAt) clock.Add(at, () => AtHerTarget(nael, Actions.Ravensbeak));

        clock.Add(NaelLosesDamageUpAt, () => nael?.RemoveStatus(StatusId.DamageUp));
        clock.Add(TetheredToNaelAt, TetherEveryoneToNael);
        clock.Add(TwinFuryAt, () => twintania?.Cast(Actions.TwinFury));
        clock.Add(OnYourKneesAt, () => nael?.BattleTalk(BattleTalkId.OnYourKnees, BattleTalkMs));
        clock.Add(NaelFalls, () => nael?.Defeat(CorpseFadesAfter));
        foreach (var (at, line, ms) in TeraflareCount) clock.Add(at, () => world.Map.BattleTalk(BNpcNameId.TeraflareCount, line, ms));
        clock.Add(TwinFuryCutAt, () => twintania?.CancelCast(CastCancelReason.Interrupted));
        clock.Add(TwintaniaFalls, () => twintania?.Defeat(CorpseFadesAfter));

        for (var swing = TwintaniaFirstSwing; swing < TwintaniaFalls; swing += AutoAttackEvery)
            clock.Add(swing, () => SwingAtItsTarget(twintania, Actions.TwintaniaAutoAttack));
        for (var swing = NaelFirstSwing; swing < NaelFalls; swing += AutoAttackEvery)
            clock.Add(swing, () => SwingAtItsTarget(nael, Actions.NaelAutoAttack));
    }

    public void Tick(float delta, float elapsed)
    {
        state.Neurolinks.Tick(world);
        state.LiquidHell.Tick(world);
        twisters.Tick(world, twintania);
        hatches.Tick(world);
        strat?.Tick(state, world, delta);
        foreach (var boss in new[] { twintania, nael })
            if (boss is { Targetable: true } it && it.IsAlive() && it.Target is { } target) it.KeepFacing(target);
    }

    // From the favour the two warp in, Nael by the plain warp and Twintania by her own, about one and a half seconds
    // before the run's start; here as it starts. A later start finds them standing.
    private void SpawnBothAndBahamutPrime()
    {
        var theyWarpIn = state.StartsWith == UcobP4TwintaniaNaelPart.Favour;
        var visibility = theyWarpIn ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible;
        twintania = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Twintania,
            NameId: BNpcNameId.Twintania,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Always,
            Visibility: visibility,
            Placement: new Placement(theyWarpIn ? TwintaniaComesIn : TwintaniaStands, 0f)));
        twintania?.SetProvokable(true);
        nael = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Nael,
            NameId: BNpcNameId.Nael,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Always,
            Visibility: visibility,
            Placement: new Placement(NaelStands, 0f)));
        nael?.SetProvokable(true);
        nael?.AddStatus(StatusId.DamageUp, 9999f);
        if (theyWarpIn)
        {
            Warps.Play(world, nael, ActionTimelineId.WarpEnd);
            Warps.Play(world, twintania, ActionTimelineId.WarpEnd2);
        }
        bahamutPrime = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Helper,
            NameId: BNpcNameId.BahamutPrime,
            Level: UcobConstants.Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper,
            Placement: new Placement(new Vector3(-7.8f, 0f, -7.8f), 0f)));
    }

    // Both on the tanks that took them, Damage Up from the favour, and the first round's busters' vulnerabilities on
    // those tanks.
    private void PickUpMidPhase()
    {
        twintania?.AddStatus(StatusId.DamageUp, 9999f);
        BothTakeATank();
        Carry(PartyRole.MainTank, StatusId.SlashingResistanceDownII, DeathSentencesAt[0] + Actions.DeathSentence.ReleasesAfter(),
            Actions.DeathSentenceVulnerability);
        Carry(PartyRole.OffTank, StatusId.PiercingResistanceDownII, RavensbeaksAt[0] + Actions.Ravensbeak.ReleasesAfter(),
            Actions.RavensbeakVulnerability);
    }

    // A status that showed at `cameAt` on the phase's clock (a buster's, as its bar releases), for what is left of it.
    private void Carry(PartyRole seat, ushort statusId, float cameAt, float lasts)
    {
        var left = cameAt + lasts - clock.Now;
        if (left > 0f && world.Party.Get(seat) is { } member && member.IsAlive()) member.AddStatus(statusId, left);
    }

    // One unseen helper under his name lands it on each of them.
    private void BahamutPrimesFavor()
    {
        foreach (var boss in new[] { twintania, nael })
            if (boss is not null) bahamutPrime?.CastFromHelper(Actions.BahamutPrimesFavor, boss);
    }

    private void BothTakeATank()
    {
        foreach (var (boss, seat) in new[] { (twintania, PartyRole.MainTank), (nael, PartyRole.OffTank) })
        {
            if (boss is null) continue;
            boss.SetTargetable(true);
            if (LivingOrNext(seat) is { } tank) boss.SetTarget(tank, follow: false);
        }
    }

    private void SwingAtItsTarget(SimEnemy? boss, EnemyAction autoAttack)
    {
        if (boss is not { Targetable: true } it || !it.IsAlive() || it.AnimationLock) return;
        if (it.Target is not { } target || !target.IsAlive()) return;
        if (Flat(it.Position, target.Position) > it.HitboxRadius + target.HitboxRadius + AutoAttackReachPastTheHitboxes) return;
        it.Cast(autoAttack, target);
    }

    private void AtHerTarget(SimEnemy? boss, EnemyAction action)
    {
        if (boss is not { } it || !it.IsAlive()) return;
        if (TargetOf(it) is { } target) it.Cast(action, target);
    }

    private void Claws(float at)
    {
        for (var hit = 0; hit < Actions.ClawHits; hit++)
            clock.Add(at + hit * Actions.ClawHitsApart, () => AtHerTarget(nael, Actions.BahamutsClaw));
    }

    // Five drops, each on whoever stands farthest from Twintania as it lands.
    private void LiquidHells(float firstAt)
    {
        for (var drop = 0; drop < LiquidHellDrops; drop++)
            clock.Add(firstAt + drop * LiquidHellApart, () =>
            {
                if (twintania is not { } her || !her.IsAlive()) return;
                var farthest = world.Party.ActiveMembers().Where(member => member.IsAlive()).MaxBy(member => Flat(member.Position, her.Position));
                if (farthest is not null) state.LiquidHell.Drop(world, her, farthest);
            });
    }

    private void Generate(IReadOnlyList<PartyRole> marked)
    {
        if (twintania is not { } her || !her.IsAlive() || !her.Targetable) return;
        hatches.Generate(world, her, marked.Select(world.Party.Get).OfType<SimCharacter>().ToList());
    }

    // The bar, then the twisters under the four players as they stand.
    private void Twisters(float castAt, IReadOnlyList<PartyRole> under)
    {
        clock.Add(castAt, () => twintania?.Cast(Actions.Twister));
        clock.Add(castAt + TwistersDropAfter,
            () => twisters.Drop(world, under.Select(world.Party.Get).OfType<SimCharacter>()));
    }

    // Her line, then its three moves.
    private void Quote(float at, UcobP4Quote quote, PartyRole beam, PartyRole dive)
    {
        clock.Add(at, () => UcobQuotes.Say(UcobP4TwintaniaNaelState.Yell(quote)));
        var moves = UcobP4TwintaniaNaelState.Moves(quote);
        for (var i = 0; i < moves.Count; i++)
        {
            var move = moves[i];
            clock.Add(at + QuoteMovesAfter[i], () => Move(move, beam, dive));
        }
    }

    private void Move(UcobQuoteMove move, PartyRole beam, PartyRole dive)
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
                if (LivingOrNext(beam) is { } target) her.Cast(Actions.ThermionicBeam, target);
                break;
            case UcobQuoteMove.RavenDive:
                if (LivingOrNext(dive) is { } diver) her.Cast(Actions.RavenDive, diver);
                break;
        }
    }

    // UNVERIFIED: when the tethers go; the sim lets them go as she falls.
    private void TetherEveryoneToNael()
    {
        if (nael is not { } her || !her.IsAlive()) return;
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()))
            world.Tether(member, her, TetherId.NaelsFall, NaelFalls - TetheredToNaelAt);
    }

    private SimCharacter? TargetOf(SimEnemy boss)
        => boss.Target is { } target && target.IsAlive() ? target : LivingOrNext(boss == nael ? PartyRole.OffTank : PartyRole.MainTank);

    private SimCharacter? LivingOrNext(PartyRole seat)
    {
        if (world.Party.Get(seat) is { } member && member.IsAlive()) return member;
        return PerRole.All.Select(world.Party.Get).OfType<SimCharacter>().FirstOrDefault(other => other.IsAlive());
    }

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
