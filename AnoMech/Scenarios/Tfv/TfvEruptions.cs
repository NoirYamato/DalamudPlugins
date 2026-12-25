using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tfv;

// Eruption: three times in a row, a circle where each player stands.
internal sealed class TfvEruptions(TfvFight fight)
{
    public const float Every = 2f;
    public const int Times = 3;
    public const float Radius = 6f;

    private readonly List<(Vector2 At, float Until)> burning = [];

    // Those that have not gone off yet.
    public IReadOnlyList<Vector2> Burning => [.. burning.Where(one => one.Until > fight.Now).Select(one => one.At)];

    public void Play(float first, Func<SimCharacter, bool> on)
    {
        for (var time = 0; time < Times; time++)
            fight.Clock.Add(first + time * Every, () =>
            {
                foreach (var (_, member) in fight.Living.Where(seat => on(seat.Member)))
                {
                    var at = member.Position.Flat();
                    burning.Add((at, fight.Now + TfvActions.Eruption.ReleasesAfter()));
                    fight.Grief?.CastFromHelper(TfvActions.Eruption, at: TfvFight.FacingSouth(at));
                }
            });
    }
}
