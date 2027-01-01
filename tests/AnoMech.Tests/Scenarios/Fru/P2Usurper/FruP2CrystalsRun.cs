using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2Usurper;
using static AnoMech.Scenarios.Fru.P2Usurper.FruP2Constants;
using static AnoMech.Scenarios.Fru.P2Usurper.FruP2UsurperScenario;

namespace AnoMech.Tests;

// One Sinbound Blizzard III: whom its crystal found nearest as the bar started, where that one stood then, how far the
// fan turns off the line from the middle through the crystal (clockwise above 0), and how near each seat came to it
// while it was up (below 0 inside) and as it landed.
internal sealed record SinboundFan(int Wave, int Crystal, PartyRole Baiter, Vector3 BaitedAt, float OffStraightOut,
    IReadOnlyDictionary<PartyRole, float> Nearest, IReadOnlyDictionary<PartyRole, float> AsItLands);

// The crystals' intermission on the LPDU strat, alone or with a human in the player's seat: `human` puts that one
// somewhere on each frame, by the phase's clock.
internal static class FruP2CrystalsRun
{
    private const int LpduStrat = 0;
    private const float TakesOverAt = 212f;
    private const float FanBar = 3.0f;
    private static readonly float Start = FruP2UsurperParts.FightClock(FruP2UsurperPart.Intermission);

    public static PartyRole OfDarkness(int crystal) => crystal switch
    {
        0 => PartyRole.CasterDps,
        1 => PartyRole.ShieldHealer,
        2 => PartyRole.RegenHealer,
        _ => PartyRole.PhysRangedDps,
    };

    public static bool AtACrystalOfLight(PartyRole seat)
        => seat is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    // Clockwise degrees from north of the crystal a seat plays at.
    public static float Bearing(PartyRole seat) => seat switch
    {
        PartyRole.MainTank => 0f,
        PartyRole.CasterDps => 45f,
        PartyRole.OffTank => 90f,
        PartyRole.ShieldHealer => 135f,
        PartyRole.MeleeDpsB => 180f,
        PartyRole.RegenHealer => 225f,
        PartyRole.MeleeDpsA => 270f,
        _ => 315f,
    };

    public static Vector3 At(float bearing, float ring)
        => new(ring * MathF.Sin(bearing * MathF.PI / 180f), 0f, -ring * MathF.Cos(bearing * MathF.PI / 180f));

    public static (ScenarioRun Run, IReadOnlyList<SinboundFan> Fans) Play(int seed, PartyRole? seat = null, Action<SimCharacter, float, float>? human = null,
        float framesPerSecond = 60f)
    {
        var track = new List<(float At, Vector3[] Spots)>();
        var landed = new List<(float At, AoeQuery Fan)>();
        Game? game = null;
        var last = 0f;
        void Landed(AoeQuery query)
        {
            if (query.ActionId == P2ActionId.SinboundBlizzard) landed.Add((game!.World.Events.Elapsed + Start, query));
        }
        AoeQuery.Evaluated += Landed;
        try
        {
            var run = ScenarioRun.Execute(typeof(FruP2UsurperScenario), LpduStrat, seed, new ScenarioRunOptions
            {
                PlayerRole = seat,
                FrameSeconds = 1f / framesPerSecond,
                StopAt = 256f - Start,
                GodMode = human is not null,
                WriteArtifactsOnFailure = false,
                Takeovers = human is null ? [] : [new Takeover(TakesOverAt - Start, null)],
                Overrides = o => ((FruP2UsurperStateOverrides)o).StartFrom = FruP2UsurperPart.Intermission,
                Probe = p =>
                {
                    game = p.Game;
                    var now = p.Time + Start;
                    if (human is not null && now > TakesOverAt && now > last && p.Member(seat!.Value) is { } me && me.IsAlive())
                        human(me, now, now - last);
                    last = now;
                    track.Add((now, PerRole.All.Select(role => p.Member(role)!.Position).ToArray()));
                },
            });
            return (run, landed.Select(fan => Read(fan.At, fan.Fan, track)).ToList());
        }
        finally
        {
            AoeQuery.Evaluated -= Landed;
        }
    }

    private static SinboundFan Read(float landedAt, AoeQuery fan, List<(float At, Vector3[] Spots)> track)
    {
        var wave = Enumerable.Range(0, SinboundBlizzardsAt.Length).MinBy(i => MathF.Abs(SinboundBlizzardsAt[i] + FanBar - landedAt));
        var from = fan.Source.Position;
        var crystal = Enumerable.Range(0, 4).MinBy(i => Vector3.Distance(from, At(i * 90f + 45f, DarkCrystalsRing)));
        var up = track.Where(frame => frame.At >= SinboundBlizzardsAt[wave] && frame.At <= landedAt).ToList();
        var bait = track.Last(frame => frame.At < SinboundBlizzardsAt[wave]).Spots;
        var baiter = PerRole.All.MinBy(role => Vector3.Distance(bait[(int)role], from));
        var outward = MathF.Atan2(from.X, from.Z);
        return new SinboundFan(wave, crystal, baiter, bait[(int)baiter],
            -MathF.IEEERemainder(fan.Source.Rotation - outward, MathF.Tau) * 180f / MathF.PI,
            PerRole.All.ToDictionary(role => role, role => up.Min(frame => fan.SignedDistance(frame.Spots[(int)role])!.Value)),
            PerRole.All.ToDictionary(role => role, role => fan.SignedDistance(up[^1].Spots[(int)role])!.Value));
    }
}
