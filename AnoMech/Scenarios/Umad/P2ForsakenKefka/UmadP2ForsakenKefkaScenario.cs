using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P2Forsaken;
using AnoMech.Scenarios.Umad.P2Forsaken.Ai;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadP2Constants;

namespace AnoMech.Scenarios.Umad.P2ForsakenKefka;

// Dancing Mad P2, the six-winged Kefka, from his appearing to the throw that ends him: Ultimate Embrace, Forsaken, which
// plays in its own scenario on this one's Kefka, then Trine with both Wings of Destruction and a second Embrace. He stands
// in the middle throughout, and the phase runs on the fight's clock.
public sealed class UmadP2ForsakenKefkaScenario : IScenario, IStartsFromAPart
{
    // Forsaken swings its own.
    private static readonly float[] SwingsAt =
        [5.17f, 13.22f, 16.25f, 135.72f, 138.75f, 141.78f, 147.85f, 154.90f, 157.93f, 170.01f, 173.82f];

    private static readonly (float At, uint Line)[] LinesAt = [(0.5f, P2Line.UltimateEncounter), (12.8f, P2Line.CraftyLittleBastards)];

    public static readonly float[] EmbracesAt = [7.26f, 164.44f];
    public const float TrineAt = 141.99f;
    public static readonly float[] BurstsAt = [157.84f, 159.85f, 161.85f];
    // Each set is laid by itself, falls, settles and goes off, counted from its own burst.
    private const float TrineLaidBefore = 11.75f;
    private const float TrineFallsBefore = 10.6f;
    private const float TrineSettlesBefore = 9.1f;
    private const float TrineGoesOffBefore = 0.1f;
    private const float TrineGoneAfter = 1.1f;
    public const float WingsAt = 148.1f;
    public const float WingsBusterBarAt = 158.29f;
    public const float WingsBusterAt = 162.34f;
    // UNVERIFIED: how he leaves; he goes in a white flash.
    private const float GodKefkaLeavesAt = 174.5f;
    private const float JesterAppearsAt = 174.9f;
    public const float AeroAt = 175.92f;
    private const float EndsAt = 181f;

    public string Name => "Forsaken Kefka";
    public IPhase Phase => UmadZone.P2;

    public float BgmSecondsAtStart
        => UmadP2ForsakenKefkaParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, UmadP2ForsakenKefkaParts.All));

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;

    private readonly UmadP2ForsakenKefkaSettingsWindow settingsWindow = new();
    private readonly IReadOnlyList<UmadP2ForsakenKefkaLpduAi> strats = [new UmadP2ForsakenKefkaLpduAi(), new UmadP2ForsakenKefkaBuddiesAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private UmadP2ForsakenKefkaState state = null!;
    private PhaseClock clock = null!;
    private UmadP2ForsakenKefkaLpduAi? strat;
    private UmadBoss boss = null!;
    private HeardInvulnerabilities? heard;
    private SimEnemy? kefka;
    private SimEnemy? jester;
    private readonly UmadP2ForsakenScenario forsaken = new();

    internal UmadP2ForsakenKefkaState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UmadP2ForsakenKefkaState(world.Rng, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt);
        heard?.Dispose();
        heard = new HeardInvulnerabilities(world);

        kefka = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.GodKefka, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, float.Pi), LayoutId: BNpcLayoutId.GodKefka));
        state.Kefka = kefka;
        boss = new UmadBoss(world, kefka, PartyRole.MainTank);

        strat = selectedAi is { } idx && idx < strats.Count ? strats[idx] : null;
        strat?.Run(state, world);

        foreach (var at in SwingsAt) clock.Add(at, () => boss.Swing(UmadActions.AutoAttack));
        foreach (var (at, line) in LinesAt) clock.Add(at, () => boss.Say(line));
        foreach (var at in EmbracesAt) clock.Add(at, Embrace);
        clock.Add(UmadP2ForsakenKefkaParts.FightClock(UmadP2ForsakenKefkaPart.Forsaken), Forsaken);
        Trines();
        Wings();
        Leaves();
        if (state.StartsWith == UmadP2ForsakenKefkaPart.Pull)
            world.Events.Add(0f, () => new FightSoFar(world, new PhaseBefore(BNpcBaseId.KefkaP3)).Show([kefka]));
    }

    public void Tick(float delta, float elapsed)
    {
        strat?.Tick(state, world, delta);
        boss.Tick(turns: !forsaken.TurnedToTheParty);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (state.Forsaken is not null) forsaken.OnActionResolved(resolved);
    }

    private void Embrace()
    {
        if (boss.Target is not { } on) return;
        on.AttachLockonVfx(P2LockonId.SharedTankBuster);
        kefka?.Cast(UmadP2Actions.UltimateEmbrace, on);
    }

    private void Forsaken()
    {
        state.Forsaken = new UmadP2ForsakenState(world.Rng.Fork("umad-p2-forsaken"), world.Party, settingsWindow.Overrides.Forsaken());
        forsaken.Play(world, state.Forsaken, strat?.Forsaken, new UmadP2ForsakenScenario.Standing(kefka));
    }

    private void Trines()
    {
        clock.Add(TrineAt, () => kefka?.Cast(P2ActionId.Trine, animationLock: 3.1f));
        var laid = 0u;
        for (var i = 0; i < state.Trines.Count; i++)
        {
            var burstsAt = BurstsAt[i];
            foreach (var slot in state.Trines[i])
            {
                var nth = laid++;
                SimEventObject? prop = null;
                clock.Add(burstsAt - TrineLaidBefore, () => prop = Lay(slot, nth));
                clock.Add(burstsAt - TrineFallsBefore, () => prop?.PlayBeat(0x0010, 0x0020));
                clock.Add(burstsAt - TrineSettlesBefore, () => prop?.PlayBeat(0x0040, 0x0080));
                clock.Add(burstsAt - TrineGoesOffBefore, () => prop?.PlayBeat(0x0004, 0x0008));
                clock.Add(burstsAt, () => Burst(slot));
                clock.Add(burstsAt + TrineGoneAfter, () => prop?.Despawn());
            }
        }
    }

    private SimEventObject? Lay(int slot, uint nth)
        => world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = UmadP2TrineLattice.PointsEast(slot, state.MiddlePointsEast) ? P2EObjId.TrineEast : P2EObjId.TrineWest,
            LayoutId = P2EObjId.TrineLayoutIds[slot],
            EventId = EObjId.PropEventId,
            TargetableStatus = 5,
            Arg2 = P2EObjId.TrineArg2 + (nth << 16),
            TimelineState = P2EObjId.TrineDormant,
            Placement = new Placement(Lift(UmadP2TrineLattice.Centre(slot)), 0f),
        });

    private void Burst(int slot)
    {
        foreach (var burst in UmadP2TrineLattice.Bursts(slot, state.MiddlePointsEast))
            kefka?.CastFromHelper(UmadP2Actions.TrineBurst, at: new Placement(Lift(burst), 0f));
    }

    private void Wings()
    {
        clock.Add(WingsAt, () => kefka?.Cast(state.Wing == UmadP2Wing.Left ? UmadP2Actions.WingsLeft : UmadP2Actions.WingsRight));
        clock.Add(WingsBusterBarAt, () => kefka?.Cast(P2ActionId.WingsBusterBar, animationLock: 1.6f));
        clock.Add(WingsBusterAt, () =>
        {
            if (kefka is not { } it) return;
            var near = world.Party.Find.Closest(it.Position);
            var far = world.Party.Find.Farest(it.Position);
            foreach (var on in new[] { near, far }.OfType<SimCharacter>()) it.CastFromHelper(UmadP2Actions.WingsBuster, on);
        });
    }

    // The jester he was in P1 is back to throw the party out of the arena.
    private void Leaves()
    {
        clock.Add(GodKefkaLeavesAt, () =>
        {
            kefka?.SetTargetable(false);
            kefka?.FadeOut();
        });
        clock.Add(JesterAppearsAt, () => jester = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP3, NameId: BNpcNameId.Kefka, Level: 100, Targetable: false,
            EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, float.Pi), LayoutId: BNpcLayoutId.KefkaP3)));
        clock.Add(AeroAt, () => jester?.Cast(UmadP2Actions.AeroIIIAssault));
        clock.Add(EndsAt, () => { });
    }

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);
}
