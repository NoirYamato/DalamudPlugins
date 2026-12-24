using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// What this phase's tests share: one roll with everything pinned, and a whole run's rows on the phase's own clock, whose
// 0 is both dragons turning targetable.
//
// The pinned roll: only Hraesvelgr glows the first time and only Nidhogg the second. Fire on H1, R1 and M1 the first
// time, and ice on H2, R2 and M2, so nobody trades; fire on H1, M1 and M2 the second, ice on H2, R1 and R2. The first
// Mortal Vow on M1. The first wing strikes the north with the plumes near, Nidhogg diving the west half from the north,
// which leaves the south-east quarter; the second strikes the south, the plumes far, under Hot Wing. Second orbs
// north-west, so the third south-east, and Hraesvelgr down the east lane from the south: Akh Morn begins at the west
// wall, south, and ends in Hot Tail. The spreads on H1 M1 R1 R2, the stacks on MT and H2, nothing on OT and M2. Nidhogg
// dives the west lane last.
internal static class DsrP6Runs
{
    public static readonly PartyRole[] FirstFire = [RegenHealer, PhysRangedDps, MeleeDpsA];
    public static readonly PartyRole[] SecondFire = [RegenHealer, MeleeDpsA, MeleeDpsB];
    public static readonly PartyRole[] NonTanks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    public static void Pin(DsrP6NidhoggHraesvelgrStateOverrides o)
    {
        o.FirstGlow = DsrP6Glow.Hraesvelgr;
        o.SecondGlow = DsrP6Glow.Nidhogg;
        foreach (var seat in NonTanks)
        {
            o.FirstTether[seat] = FirstFire.Contains(seat) ? DsrP6Breath.Fire : DsrP6Breath.Ice;
            o.SecondTether[seat] = SecondFire.Contains(seat) ? DsrP6Breath.Fire : DsrP6Breath.Ice;
        }
        o.FirstMortalVow = MeleeDpsA;
        o.FirstNidhoggStack = RegenHealer;
        o.SecondNidhoggStack = ShieldHealer;
        o.FirstHealthLead = DsrP6HealthLead.Nidhogg;
        o.SecondHealthLead = DsrP6HealthLead.Hraesvelgr;
        o.FirstWing = DsrP6Half.North;
        o.FirstPlumes = DsrP6Plumes.Near;
        o.NidhoggDives = DsrP6Side.West;
        o.NidhoggDivesFrom = DsrP6Half.North;
        o.SecondWing = DsrP6Half.South;
        o.SecondPlumes = DsrP6Plumes.Far;
        foreach (var seat in PerRole.All)
            o.Flame[seat] = seat switch
            {
                RegenHealer or MeleeDpsA or PhysRangedDps or CasterDps => WrothFlame.Spreading,
                MainTank or ShieldHealer => WrothFlame.Entangled,
                _ => WrothFlame.None,
            };
        o.SecondWave = Direction.NW;
        o.HraesvelgrDives = DsrP6Lane.East;
        o.HraesvelgrDivesFrom = DsrP6Half.South;
        o.FirstBand = DsrP6Band.HotTail;
        o.SecondBand = DsrP6Band.HotWing;
        o.NidhoggDivesLast = DsrP6Side.West;
    }

    public sealed record Played(ScenarioRun Run, IReadOnlyList<Dictionary<string, string>> Rows, Dictionary<string, PartyRole> Seats,
        DsrP6NidhoggHraesvelgrState State)
    {
        // When a row came on the phase's clock.
        public float At(Dictionary<string, string> row) => float.Parse(row["t"], CultureInfo.InvariantCulture) + State.StartsAt;

        public List<Dictionary<string, string>> Of(string kind, params uint[] ids)
            => Rows.Where(row => row["kind"] == kind && ids.Any(id => row["id"] == $"{id}")).ToList();

        // Whoever fights in the battle to the south.
        public HashSet<string> SouthernFighters()
            => Of("spawn", 13563, 13564, 13565, 13566, 13567, DsrActors.Haurchefant.BNpcBaseId, DsrActors.Ysayle.BNpcBaseId).Select(row => row["actor"]).ToHashSet();

        public float[] Times(string kind, params uint[] ids) => Of(kind, ids).Select(At).ToArray();

        public List<PartyRole> Hit(Dictionary<string, string> row)
            => row.GetValueOrDefault("targets", "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(Seats.ContainsKey).Select(id => Seats[id]).Order().ToList();
    }

    // A run with the bots alone that has to clear.
    public static Played Clears(Action<DsrP6NidhoggHraesvelgrStateOverrides>? set, int? seed = null, PartyRole? player = null,
        Action<ScenarioProbe>? probe = null, float? stopAt = null, (int Min, int Max) spawnFrames = default)
    {
        SimTimeline? timeline = null;
        DsrP6NidhoggHraesvelgrState? state = null;
        var seats = new Dictionary<string, PartyRole>();
        var run = ScenarioRun.Execute(typeof(DsrP6NidhoggHraesvelgrScenario), 0, seed ?? Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            PlayerRole = player,
            StopAt = stopAt,
            SpawnFrames = spawnFrames,
            Overrides = o => set?.Invoke((DsrP6NidhoggHraesvelgrStateOverrides)o),
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                state ??= Scenario(p).State;
                foreach (var role in PerRole.All)
                    if (p.World.Party.Get(role) is { } member) seats.TryAdd($"{(ulong)member.GameObjectId:X8}", role);
                probe?.Invoke(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
        return new Played(run, timeline!.Rows, seats, state!);
    }

    public static DsrP6NidhoggHraesvelgrScenario Scenario(ScenarioProbe p) => (DsrP6NidhoggHraesvelgrScenario)p.Game.ActiveScenario!;

    // The one part alone, from its start to the next one's.
    public static Action<DsrP6NidhoggHraesvelgrStateOverrides> Only(DsrP6NidhoggHraesvelgrPart part,
        Action<DsrP6NidhoggHraesvelgrStateOverrides>? tweak = null) => o =>
    {
        Pin(o);
        o.Parts = (part, part);
        tweak?.Invoke(o);
    };

    public static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    // Shown health in percent.
    public static float Health(SimEnemy dragon) => dragon.Proxy is { Exists: true, MaxHealth: > 0 } proxy ? 100f * proxy.Health / proxy.MaxHealth : float.NaN;
}
