using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Aai;
using AnoMech.Scenarios.Ass;
using AnoMech.Scenarios.Tfv;

namespace AnoMech.Scenarios.EmptyRoom;

public sealed record EmptyRoomBoss(uint BNpcBaseId, uint NameId, Vector3 Position);

// Not a fight: a look at a four-player duty the plugin has no fight for yet. The room's bosses, and one each of what a
// fight lays on its floor, all at fixed spots.
public abstract class EmptyRoomScenario(string name, IPhase phase, byte level, uint raidwide, params EmptyRoomBoss[] bosses) : IScenario
{
    private const uint Neurolink = 0x1E88FF;
    private const ushort Chain = 84;

    public static readonly Vector3 CircleSpot = new(-9f, 0f, 0f);
    private static readonly Vector3 MarkSpot = new(0f, 0f, 10f);

    public string Name => $"{name} (empty room)";
    public IPhase Phase => phase;

    private readonly IReadOnlyList<IScenarioAi<EmptyRoomScenario>> strats = [new EmptyRoomAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public void Run(SimWorld world, int? selectedAi)
    {
        if (selectedAi is { } picked) strats[picked].Run(this, world);

        SimEnemy? boss = null;
        world.Events.Add(0.0f, () =>
        {
            foreach (var each in bosses) boss = Spawn(world, each) ?? boss;
            world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = Neurolink, Placement = new Placement(MarkSpot, 0f), TargetableStatus = 5 });
        });
        world.Events.Add(4.0f, () => boss?.Cast(raidwide));
        world.Events.Add(6.0f, () => world.Tether(boss, world.Party.Player, Chain, duration: 8f));
        world.Events.Add(14.0f, () => boss?.CastFromHelper(EmptyRoomActions.Circle, CircleSpot, new Placement(CircleSpot, 0f)));
        world.Events.Add(20.0f, () => boss?.CastFromHelper(EmptyRoomActions.Cone, at: new Placement(Vector3.Zero, MathF.PI)));
        world.Events.Add(28.0f, () => boss?.CastFromHelper(EmptyRoomActions.Shove, at: new Placement(Vector3.Zero, 0f)));
        world.Events.Add(40.0f, () => boss?.Cast(raidwide));
    }

    private SimEnemy? Spawn(SimWorld world, EmptyRoomBoss boss) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: boss.BNpcBaseId,
        NameId: boss.NameId,
        Level: level,
        Targetable: true,
        Placement: new Placement(boss.Position, 0f)));
}

public sealed class ZelessGahRoomScenario() : EmptyRoomScenario("Zeless Gah", new Phase(AssZone.ZelessGah, "", 2, 936), 90,
    raidwide: 30405, new EmptyRoomBoss(0x39E1, 11393, Vector3.Zero));

public sealed class LalaRoomScenario() : EmptyRoomScenario("Lala", new Phase(AaiZone.Lala, "", 2, 991), 90,
    raidwide: 35845, new EmptyRoomBoss(0x40DC, 12639, Vector3.Zero));

public sealed class FinalVerseRoomScenario() : EmptyRoomScenario("The Final Verse", new Phase(TfvZone.Instance, "", 171, 0), 100,
    raidwide: 44163, new EmptyRoomBoss(0x48EE, 14037, new Vector3(0f, 0f, -30f)), new EmptyRoomBoss(0x48EF, 14038, new Vector3(0f, 0f, -15f)));
