using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;

namespace AnoMech.Scenarios.Ass.ZelessGah;

// The four red lasers that part the floor into rows at Banishment. A portal carries over them unharmed.
internal sealed class AssLasers(SimWorld world, Mistakes mistakes, Func<SimCharacter, bool> isCarried)
{
    private static readonly float[] Rows = [-10f, -1f, 1f, 10f];

    // UNVERIFIED: how soon one can hurt the same player again.
    private const float SparesFor = 5f;

    private readonly List<SimEnemy?> emitters = [];
    private readonly Dictionary<SimCharacter, float> stood = [];
    private readonly Dictionary<SimCharacter, float> sparedUntil = [];
    private bool on;

    public void Come() => emitters.AddRange(Rows.Select(row => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Emitter,
        NameId: BNpcNameId.Emitter, Level: Level, EnemyList: EnemyListMode.Never,
        Placement: new Placement(new Vector3(Geometry.WestWall, 0f, row), AssPortal.East)))));

    public void Show() => Each(emitter => emitter.AddStatus(StatusId.InfernBrand, statusParam: StatusParam.Laser));

    public void LightUp() => Each(emitter => emitter.Cast(ActionId.LightUp));

    public void TurnOn()
    {
        on = true;
        Each(emitter =>
        {
            emitter.RemoveStatus(StatusId.InfernBrand);
            emitter.AddStatus(StatusId.InfernBrand, statusParam: StatusParam.LaserOn);
        });
    }

    public void TurnOff()
    {
        on = false;
        Each(emitter =>
        {
            emitter.RemoveStatus(StatusId.InfernBrand);
            emitter.FadeOut();
        });
    }

    private void Each(Action<SimEnemy> act)
    {
        foreach (var emitter in emitters)
            if (emitter is not null) act(emitter);
    }

    public void Tick()
    {
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList())
        {
            var now = member.Position.Z;
            var before = stood.GetValueOrDefault(member, now);
            stood[member] = now;
            if (!on || isCarried(member) || world.Events.Elapsed < sparedUntil.GetValueOrDefault(member, float.NegativeInfinity)) continue;
            for (var row = 0; row < Rows.Length; row++)
            {
                if (!Crossing.Touches(before - Rows[row], now - Rows[row])) continue;
                sparedUntil[member] = world.Events.Elapsed + SparesFor;
                emitters[row]?.CastFromHelper(AssZelessGahActions.TrespassersPyre, member);
                mistakes.Tell([member], "touched a red laser");
                break;
            }
        }
    }
}
