using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using AnoMech.Scenarios.Fru.P4UsurperOracle;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Tests;

// How a scripted human plays its seat in Crystallize Time: the walks the strat gives the seat, `Late` seconds after, a
// yalm toward `AsideBearing` of them when `Aside` is one. `TakesItsPuddle` off, one with Wyrmfang goes with the party to
// where the strips leave room and never fetches it.
internal sealed record FruP4CrystallizeTimePlay(PartyRole Seat, CrystallizeDebuff Debuff, CrystallizeCorner Corner, bool SlowNorthwest,
    float Late = 0f, float Aside = 0f, float AsideBearing = 0f, bool TakesItsPuddle = true, float FramesPerSecond = 60f);

// A seat's place as a strip lands, outside it by `Clear` seconds: how long before that it left the strip's floor or how
// long after it steps on it, whichever is less.
internal sealed record TidalLightCut(string Strip, PartyRole Role, CrystallizeDebuff Debuff, float Clear, Vector3 At);

// The bots take a seat with a human in it otherwise than one they play themselves: they leave it its puddle. So the seat's
// walks are taken from a run the bots play alone, and walked in a second one by somebody the strat does not move.
internal sealed class FruP4CrystallizeTimeHuman
{
    private const int LpduStrat = 0;
    private const float SprintSpeed = 7.8f;
    private const float EndsAt = 46f;
    private const float TakesOverAt = 1f;
    // The run's clock as the blue ones part from the party for their puddles.
    private const float PuddlesFrom = 34.8f;
    private const float StripDepth = 10f;

    private readonly List<(float At, Vector3[] Spots)> track = [];

    public static (ScenarioRun Run, IReadOnlyList<TidalLightCut> Cuts) Play(FruP4CrystallizeTimePlay play, int seed)
    {
        var script = new FruP4CrystallizeTimeHuman();
        script.Execute(play, seed, human: false);
        var walked = new FruP4CrystallizeTimeHuman();
        return walked.Execute(play, seed, human: true, script);
    }

    private (ScenarioRun, IReadOnlyList<TidalLightCut>) Execute(FruP4CrystallizeTimePlay play, int seed, bool human, FruP4CrystallizeTimeHuman? script = null)
    {
        var strips = new List<(float At, Placement From)>();
        FruP4CrystallizeTimeState? state = null;
        var now = 0f;
        var last = 0f;
        Game? game = null;
        void Landed(AoeQuery query)
        {
            if (query.ActionId is ActionId.TidalLightFirst or ActionId.TidalLightRest) strips.Add((game?.World.Events.Elapsed ?? now, query.Source));
        }
        AoeQuery.Evaluated += Landed;
        try
        {
            var run = ScenarioRun.Execute(typeof(FruP4UsurperOracleScenario), LpduStrat, seed, new ScenarioRunOptions
            {
                PlayerRole = play.Seat,
                StopAt = EndsAt,
                FrameSeconds = 1f / play.FramesPerSecond,
                WriteArtifactsOnFailure = false,
                GodMode = true,
                Takeovers = human ? [new Takeover(TakesOverAt, null)] : [],
                Overrides = o =>
                {
                    var overrides = (FruP4UsurperOracleStateOverrides)o;
                    overrides.StartFrom = FruP4UsurperOraclePart.CrystallizeTime;
                    overrides.PlayerDebuffs = [play.Debuff];
                    overrides.Corner = play.Corner;
                    overrides.SlowNorthwest = play.SlowNorthwest;
                },
                Probe = p =>
                {
                    game = p.Game;
                    state ??= ((FruP4UsurperOracleScenario)p.Game.ActiveScenario!).State!.Crystallize;
                    now = p.Time;
                    if (script is not null && p.Time > TakesOverAt && p.Time > last) Walk(p, play, script, state, p.Time - last);
                    last = p.Time;
                    track.Add((p.Time, PerRole.All.Select(role => p.Member(role)!.Position).ToArray()));
                },
            });
            return (run, Cuts(strips, state!));
        }
        finally
        {
            AoeQuery.Evaluated -= Landed;
        }
    }

    private static void Walk(ScenarioProbe p, FruP4CrystallizeTimePlay play, FruP4CrystallizeTimeHuman script, FruP4CrystallizeTimeState state, float delta)
    {
        if (p.Member(play.Seat) is not { } me || !me.IsAlive() || me.ConfusedChaseHeld || me.MovementLocked) return;
        var seen = p.Time - play.Late;
        var seat = !play.TakesItsPuddle && !FruP4CrystallizeTimeState.IsRed(play.Debuff) && seen >= PuddlesFrom ? state.Holders(CrystallizeDebuff.RedIce).First() : play.Seat;
        var spot = script.SpotAt(seat, seen) + play.Aside * new Vector3(MathF.Sin(play.AsideBearing), 0f, -MathF.Cos(play.AsideBearing));
        var way = spot - me.Position with { Y = spot.Y };
        var step = SprintSpeed * delta;
        me.SetPosition(way.Length() <= step ? spot : me.Position + Vector3.Normalize(way) * step);
    }

    private Vector3 SpotAt(PartyRole role, float at)
    {
        var index = track.FindIndex(frame => frame.At >= at);
        return track[index < 0 ? track.Count - 1 : index].Spots[(int)role];
    }

    private List<TidalLightCut> Cuts(List<(float At, Placement From)> strips, FruP4CrystallizeTimeState state)
    {
        var cuts = new List<TidalLightCut>();
        foreach (var (at, from) in strips)
        {
            var ahead = new Vector3(MathF.Sin(from.Rotation), 0f, MathF.Cos(from.Rotation));
            var second = MathF.Abs(ahead.Z) > 0.5f;
            var name = $"{(second ? "second" : "first")} wave, strip {(int)MathF.Round((20f + Vector3.Dot(from.Position, ahead)) / StripDepth) + 1}";
            foreach (var role in PerRole.All)
            {
                var near = track.Where(frame => Vector3.Dot(frame.Spots[(int)role] - from.Position, ahead) is >= 0f and <= StripDepth)
                    .OrderBy(frame => MathF.Abs(frame.At - at)).FirstOrDefault();
                if (near.Spots is not null) cuts.Add(new TidalLightCut(name, role, state.Debuff(role), MathF.Abs(near.At - at), near.Spots[(int)role]));
            }
        }
        return cuts;
    }
}
