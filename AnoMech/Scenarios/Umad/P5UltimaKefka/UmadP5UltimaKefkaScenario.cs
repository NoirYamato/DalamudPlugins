using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5Flood;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadP5Constants;

namespace AnoMech.Scenarios.Umad.P5UltimaKefka;

// Dancing Mad P5, Ultima Kefka, from his appearing to Forsaken Null, the cast that ends the fight. Flood, Celestriad and
// the exaflares play in their own scenarios on this one's Kefka, and the phase runs on the fight's clock. He has no
// auto-attack: Fell Forces are his swings.
public sealed class UmadP5UltimaKefkaScenario : IScenario, IStartsFromAPart
{
    public static readonly float[] RepeatersAt = [3.12f, 85.04f];
    public static readonly float[] RepeaterHitsAt = [8.21f, 8.92f, 9.59f, 10.30f, 90.12f, 90.83f, 91.50f, 92.22f];

    public static readonly float[] FellForcesAt = [13.07f, 16.24f, 19.37f, 49.99f, 53.12f, 94.98f, 98.16f, 142.07f, 145.20f, 148.33f];
    private const float FellForcesSwing = 0.8f;

    // Where each hosted scenario's own clock starts.
    public const float FloodClock = 18.68f;
    public const float CelestriadClock = 53.55f;
    public const float ExaflaresClock = 96.58f;

    public static readonly float[] OrchestrasAt = [32.84f, 124.92f];
    public const float FirstHoliesAfter = 5.88f;
    private const float EncoreAfter = 8.15f;
    public const float SecondHoliesAfter = 9.04f;
    public const float SurprisesAfter = 12.52f;

    public const float ForsakenAt = 149.67f;
    private const float DisregardAt = 159.6f;
    // Each round of Forsaken: its Bonds marked as its raidwide hits, its circles cast, one more of the stage's lights, the
    // circles and the Bonds landing, and the floor gone.
    public static readonly float[] MarksAt = [159.65f, 167.83f, 175.98f, 184.13f];
    public static readonly float[] CirclesAt = [159.74f, 167.90f, 176.05f, 184.19f];
    private static readonly float[] LightsAt = [161.70f, 169.90f, 178.05f, 186.20f];
    public static readonly float[] BondsAt = [164.75f, 172.90f, 181.05f, 189.19f];
    public static readonly float[] HolesAt = [165.35f, 173.55f, 181.70f, 189.85f];
    public const float ForsakenNullAt = 194.26f;
    private const float LastLightAt = 195.11f;
    private const float EndsAt = 202f;

    // His fourth, "There's no escape!", is the exaflares' own.
    private static readonly (float At, (uint Yell, uint Voice) Shout)[] ShoutsAt =
        [(19.6f, P5Shout.Laugh), (32.8f, P5Shout.ThatAllYouGot), (85.0f, P5Shout.LetsDestroyEverything)];

    // UNVERIFIED: P5Line's last, "Better luck next time, kids!", which no clear of the phase hears.
    private static readonly (float At, uint Line)[] LinesAt =
    [
        (3.03f, P5Line.LetThePartyBegin), (149.63f, P5Line.NoFunAtAll), (167.8f, P5Line.MustDestroyMore), (175.96f, P5Line.WorthLiving),
        (184.1f, P5Line.DestroyEverything), (198.6f, P5Line.AllWorthless),
    ];

    // He faces north through Celestriad and the exaflares, and his target the rest of the time.
    private static readonly (float From, float Until)[] FacesNorth = [(54.3f, 82f), (99.3f, 121.8f)];

    // How far into the phase's track its first moment comes.
    private const float TrackRunsBefore = 20.15f;

    public string Name => "Ultima Kefka";
    public IPhase Phase => UmadZone.P5;

    public float BgmSecondsAtStart => TrackRunsBefore
        + UmadP5UltimaKefkaParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, UmadP5UltimaKefkaParts.All));

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;

    private readonly UmadP5UltimaKefkaSettingsWindow settingsWindow = new();
    private readonly IReadOnlyList<IScenarioAi> strats = [new UmadP5UltimaKefkaLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private readonly UmadP5FloodScenario flood = new();
    private readonly UmadP5CelestriadScenario celestriad = new();
    private readonly UmadP5ExaflaresScenario exaflares = new();
    private SimWorld world = null!;
    private UmadP5UltimaKefkaState state = null!;
    private PhaseClock clock = null!;
    private IScenarioAi<UmadP5UltimaKefkaState>? strat;
    private UmadBoss kefka = null!;
    private HeardInvulnerabilities? heard;

    internal UmadP5UltimaKefkaState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UmadP5UltimaKefkaState(world, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt);
        heard?.Dispose();
        heard = new HeardInvulnerabilities(world);

        // The first Orchestra's swap leaves him on the main tank, and the second's back on the off tank.
        var onTheMainTank = state.StartsWith is UmadP5UltimaKefkaPart.Celestriad or UmadP5UltimaKefkaPart.Exaflares or UmadP5UltimaKefkaPart.SecondOrchestra;
        kefka = new UmadBoss(world, world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP5, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true, EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.KefkaP5, Placement: new Placement(Vector3.Zero, MathF.PI))),
            onTheMainTank ? MainTank : OffTank);
        state.Kefka = kefka.Enemy;
        if (state.StartsWith == UmadP5UltimaKefkaPart.Pull)
            world.Events.Add(0f, () => new FightSoFar(world, new PhaseBefore(BNpcBaseId.KefkaP3), new PhaseBefore(BNpcBaseId.GodKefka),
                new PhaseBefore(BNpcBaseId.ChaosP3, BNpcBaseId.Exdeath), new PhaseBefore(BNpcBaseId.Kefka)).Show([kefka.Enemy]));

        strat = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<UmadP5UltimaKefkaState>)AiStrats[idx] : null;
        strat?.Run(state, world);

        foreach (var (at, line) in LinesAt) clock.Add(at, () => kefka.Say(line));
        foreach (var (at, shout) in ShoutsAt) clock.Add(at, () => UmadBoss.Shout(kefka.Enemy, shout));
        foreach (var (from, until) in FacesNorth)
        {
            clock.Add(from, () =>
            {
                kefka.Stance = UmadBossStance.Fixed;
                kefka.Enemy?.TurnTo(MathF.PI);
            });
            clock.Add(until, () => kefka.Stance = UmadBossStance.Stands);
        }
        foreach (var at in RepeatersAt) clock.Add(at, () => kefka.Enemy?.Cast(P5ActionId.UltimaRepeater, animationLock: 3.1f));
        foreach (var at in RepeaterHitsAt) clock.Add(at, () => kefka.Enemy?.CastFromHelper(UmadP5Actions.UltimaRepeaterHit));
        for (var i = 0; i < FellForcesAt.Length; i++) FellForces(i);
        flood.Play(world, state.Flood, null, kefka.Enemy, solo: false, state.StartsAt - FloodClock);
        for (var i = 0; i < OrchestrasAt.Length; i++) Orchestra(i);
        celestriad.Play(world, state.Celestriad, null, kefka.Enemy, state.StartsAt - CelestriadClock);
        exaflares.Play(world, state.Exaflares, null, kefka.Enemy, state.StartsAt - ExaflaresClock);
        Forsaken();
        clock.Add(EndsAt, () => { });
    }

    public void Tick(float delta, float elapsed)
    {
        strat?.Tick(state, world, delta);
        kefka.Tick();
        FallIntoTheHoles();
    }

    public void OnActionResolved(ActionResolved resolved) => celestriad.OnActionResolved(resolved);

    // An Orchestra's surprises go off as they run out, on whoever has them.
    public void OnStatusLost(StatusLost lost)
    {
        if (lost.Reason != StatusLossReason.Expired) return;
        if (lost.StatusId == P5StatusId.SurpriseFlare) On(lost.Holder, UmadP5Actions.FlareDiffusion);
        else if (lost.StatusId == P5StatusId.SurpriseHoly) On(lost.Holder, UmadP5Actions.ChaoticHoly);
    }

    private void FellForces(int nth)
    {
        clock.Add(FellForcesAt[nth] - FellForcesSwing, () => kefka.Enemy?.Cast(P5ActionId.FellForces, animationLock: 1.1f));
        clock.Add(FellForcesAt[nth], () =>
        {
            On(kefka.Target, UmadP5Actions.FellForcesTanks);
            On(Living(state.FellForces[nth].Healers).FirstOrDefault(), UmadP5Actions.FellForcesHealers);
            On(Living(state.FellForces[nth].Dps).FirstOrDefault(), UmadP5Actions.FellForcesDps);
        });
    }

    private void Orchestra(int nth)
    {
        var at = OrchestrasAt[nth];
        clock.Add(at, () => kefka.Enemy?.Cast(P5ActionId.MaddeningOrchestra, animationLock: 3.1f));
        clock.Add(at + FirstHoliesAfter, () =>
        {
            foreach (var member in Living(state.Holies[nth]).Take(3)) On(member, UmadP5Actions.Holy);
            var first = kefka.Target;
            On(first, UmadP5Actions.FlareOnFirst);
            // Second in enmity is the other tank, or without one whoever is left.
            On(Living(PerRole.All).FirstOrDefault(member => member != first), UmadP5Actions.FlareOnSecond);
        });
        clock.Add(at + EncoreAfter, () => kefka.Enemy?.Cast(P5ActionId.MaddeningOrchestraEncore, animationLock: 1.1f));
        clock.Add(at + SecondHoliesAfter, () =>
        {
            On(kefka.Target, UmadP5Actions.ChaoticFlare);
            if (kefka.Enemy is not { } it) return;
            foreach (var near in world.Party.Find.ClosestN(it.Position, 3)) On(near, UmadP5Actions.Holy);
        });
    }

    private void Forsaken()
    {
        clock.Add(ForsakenAt, () => kefka.Enemy?.Cast(UmadP5Actions.Forsaken));
        clock.Add(DisregardAt, () => kefka.Enemy?.AddStatus(P5StatusId.DirectionalDisregard));
        for (var i = 0; i < MarksAt.Length; i++) ForsakenRound(i);
        // The fight's enrage: nothing here outlasts its bar.
        clock.Add(ForsakenNullAt, () => kefka.Enemy?.Cast(P5ActionId.ForsakenNull, animationLock: 3.1f));
        clock.Add(LastLightAt, () =>
        {
            world.Map.AddEffect(packetFlags: P5MapEffect.LastCastShows, index: P5MapEffect.LastCast);
            for (var i = 0; i < LightsAt.Length; i++)
                world.Map.AddEffect(packetFlags: P5MapEffect.RoundTurns, index: (byte)(P5MapEffect.FirstRound + i));
        });
    }

    private void ForsakenRound(int round)
    {
        SimCharacter? marked = null;
        (int First, int Second) pair = default;
        clock.Add(MarksAt[round], () =>
        {
            if (round > 0) kefka.Enemy?.Cast(UmadP5Actions.ForsakenAgain);
            marked = Living(state.Bonds[round]).FirstOrDefault();
            marked?.AttachLockonVfx(LockonId.Stack);
        });
        clock.Add(CirclesAt[round], () =>
        {
            var bait = Living(state.Baits[round]).Select(member => UmadBots.Flat(member.Position)).FirstOrDefault();
            pair = state.Ground.Pair(round, bait);
            var puddle = UmadP5ForsakenGround.PuddleSpot(bait, [.. state.Holes, pair.First, pair.Second]);
            state.Circles = [ForsakenHoles[pair.First], ForsakenHoles[pair.Second], puddle];
            for (var i = 0; i < state.Circles.Count; i++)
                kefka.Enemy?.CastFromHelper(i < 2 ? UmadP5Actions.ForsakenGround : UmadP5Actions.ForsakenPuddle, at: new Placement(UmadBots.Lift(state.Circles[i]), 0f));
        });
        clock.Add(LightsAt[round], () => world.Map.AddEffect(packetFlags: P5MapEffect.Shows, index: (byte)(P5MapEffect.FirstRound + round)));
        clock.Add(BondsAt[round], () => On(marked, UmadP5Actions.ForsakenBonds));
        clock.Add(HolesAt[round], () =>
        {
            foreach (var hole in new[] { pair.First, pair.Second })
            {
                world.Map.AddEffect(packetFlags: P5MapEffect.Shows, index: (byte)(P5MapEffect.FirstHole + hole));
                state.Holes.Add(hole);
            }
        });
    }

    // UNVERIFIED: how near a hole's edge the floor holds, taken as the circle that opened it.
    private void FallIntoTheHoles()
    {
        if (state.Holes.Count == 0) return;
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()))
        {
            var at = UmadBots.Flat(member.Position);
            if (state.Holes.Any(hole => Vector2.Distance(at, ForsakenHoles[hole]) < P5Geometry.HoleRadius))
                member.Die(SimCharacterDeathExtensions.Environment, "Fell where Forsaken Ground opened the floor");
        }
    }

    private void On(SimCharacter? target, EnemyAction action)
    {
        if (UmadBoss.Living(target) is { } on) kefka.Enemy?.CastFromHelper(action, on);
    }

    private IEnumerable<SimCharacter> Living(IEnumerable<PartyRole> seats)
        => seats.Select(world.Party.Get).OfType<SimCharacter>().Where(member => member.IsAlive());
}
