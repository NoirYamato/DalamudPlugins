using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;

namespace AnoMech.Scenarios.Ass.ZelessGah;

// The eight wires of an Infern Brand and the numbers the party cuts them by: each player the two of theirs, each colour in
// order. Anyone who touches another, dies with a number on or keeps it until it runs out takes everyone with them.
// UNVERIFIED: that a wire does nothing until the Flames come.
internal sealed class AssWires(SimWorld world, SimEnemy? zelessGah, Mistakes mistakes, IReadOnlyList<AssWire> wires,
    IReadOnlyDictionary<PartyRole, AssNumber> numbers)
{
    private const float BrandsLast = 11f;
    private const float BurstsAfterTheStun = AssZelessGahActions.StunnedByAWire;

    private readonly Dictionary<SimCharacter, Vector2> stood = [];
    private bool areOut, burn;

    public void Come()
    {
        foreach (var wire in wires)
            wire.Enemy = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Emitter, NameId: BNpcNameId.Emitter, Level: Level,
                EnemyList: EnemyListMode.Never, Placement: wire.EmitterStands));
    }

    public void ShowTheirNumbers()
    {
        areOut = true;
        foreach (var wire in wires) wire.Enemy?.AddStatus(StatusId.InfernBrand, statusParam: wire.Param);
        foreach (var (role, number) in numbers) world.Party.Living(role)?.AddStatus((ushort)(StatusId.FirstBrand + (int)number), BrandsLast);
    }

    public void Light(float flamesLast)
    {
        burn = true;
        foreach (var (role, number) in numbers) world.Party.Living(role)?.AddStatus(Flame(number), flamesLast);
    }

    public void Leave()
    {
        areOut = burn = false;
        foreach (var wire in wires) wire.Enemy?.FadeOut();
    }

    // As he falls nobody's number is left to run out.
    public void GoOut()
    {
        Leave();
        foreach (var (role, number) in numbers) world.Party.Get(role)?.RemoveStatus(Flame(number));
    }

    private static ushort Flame(AssNumber number) => (ushort)(StatusId.FirstFlame + (int)number);

    public void Tick()
    {
        foreach (var member in world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList())
        {
            var now = member.Position.Flat();
            var before = stood.GetValueOrDefault(member, now);
            stood[member] = now;
            if (!burn) continue;
            foreach (var wire in wires.Where(wire => !wire.IsCut).ToList())
                if (burn && wire.Touches(before, now)) Touch(member, wire);
        }
    }

    private void Touch(SimCharacter member, AssWire wire)
    {
        var number = numbers[((ISimPartyMember)member).Role];
        if (number != wire.Number || !IsNext(wire))
        {
            burn = false;
            wire.Enemy?.Cast(AssZelessGahActions.WireFailure, member);
            mistakes.Tell([member], $"touched {wire.Colour.ToString().ToLowerInvariant()} wire {(int)wire.Number + 1} "
                + (number == wire.Number ? "before the ones ahead of it were cut" : $"with number {(int)number + 1}"));
            world.Events.Add(BurstsAfterTheStun, () => Burst(member));
            return;
        }
        wire.IsCut = true;
        wire.Enemy?.Cast(AssZelessGahActions.CutAWire, member);
        wire.Enemy?.RemoveStatus(StatusId.InfernBrand);
        if (wires.All(other => other.Number != number || other.IsCut)) member.RemoveStatus(Flame(number));
    }

    private bool IsNext(AssWire wire) => wires.All(other => other.Colour != wire.Colour || other.IsCut || other.Number >= wire.Number);

    private void Burst(SimCharacter member) => zelessGah?.CastFromHelper(AssZelessGahActions.BigBurst, at: member.Placement());

    public void Hear(StatusLost lost)
    {
        if (!areOut || lost.Holder is not ISimPartyMember) return;
        var flame = lost.StatusId is >= StatusId.FirstFlame and < StatusId.FirstFlame + 4;
        var brand = lost.StatusId is >= StatusId.FirstBrand and < StatusId.FirstBrand + 4;
        if (flame && lost.Reason == StatusLossReason.Expired || (flame || brand) && lost.Reason == StatusLossReason.Died) Burst(lost.Holder);
    }
}
