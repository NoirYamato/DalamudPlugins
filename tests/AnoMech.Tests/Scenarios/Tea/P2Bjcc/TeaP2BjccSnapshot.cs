using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// What stands as one part of Brute Justice and Cruise Chaser hands over to the next, which a start at that next part has
// to put in place: both bosses' spots, facings and targets, each standing tornado's centre and how long to its next
// check, the Nisi on every living seat with its seconds left, both compressed debuffs' carriers and each Resistance
// Down's, with their seconds left, every living seat's spot, the Gelid Gaol's centre once it stands, and where the ice
// landed with which of its two puddles stand. Seconds are counted from the read.
internal sealed record TeaP2BjccSnapshot(
    float At,
    (Vector2 At, float Facing, PartyRole? Target) BruteJustice,
    (Vector2 At, float Facing, PartyRole? Target) CruiseChaser,
    IReadOnlyList<(Vector2 Centre, float NextCheckIn)> Tornadoes,
    IReadOnlyDictionary<PartyRole, (TeaP2NisiColour Colour, float SecondsLeft)> Nisi,
    IReadOnlyDictionary<TeaP2Element, (PartyRole Seat, float SecondsLeft)> Compressed,
    IReadOnlyDictionary<TeaP2Element, (PartyRole Seat, float SecondsLeft)> ResistanceDown,
    IReadOnlyDictionary<PartyRole, Vector2> Seats,
    Vector2? Gaol,
    (Vector2 LandedOn, bool Small, bool Grown)? Ice)
{
    private static readonly TeaP2Element[] Elements = [TeaP2Element.Water, TeaP2Element.Lightning];

    public static TeaP2BjccSnapshot Of(ScenarioProbe p)
    {
        var fight = Stage.Fight(p);
        var now = p.Time;
        var living = PerRole.All.Where(seat => p.Member(seat).IsAlive()).ToDictionary(seat => seat, seat => p.Member(seat)!);
        (Vector2, float, PartyRole?) Boss(TeaBoss boss) => (Flat(boss.Position()), boss.Enemy?.Rotation ?? 0f, Seat(boss.Target));

        var nisi = new Dictionary<PartyRole, (TeaP2NisiColour, float)>();
        foreach (var (seat, member) in living)
            if (fight.Nisi.Held(member) is { } colour) nisi[seat] = (colour, fight.Nisi.SecondsLeft(member));
        var compressed = new Dictionary<TeaP2Element, (PartyRole, float)>();
        var resistanceDown = new Dictionary<TeaP2Element, (PartyRole, float)>();
        foreach (var element in Elements)
        {
            if (fight.Compressed.Carrier(element) is { } carrier && Seat(carrier) is { } seat)
                compressed[element] = (seat, carrier.FindStatus(TeaP2Compressed.StatusOf(element))?.RemainingTime ?? 0f);
            foreach (var (each, member) in living.Where(pair => fight.Compressed.HasResistanceDown(pair.Value, element)))
                resistanceDown[element] = (each, member.FindStatus(TeaP2Compressed.ResistanceDownOf(element))?.RemainingTime ?? 0f);
        }
        return new TeaP2BjccSnapshot(now, Boss(fight.BruteJustice), Boss(fight.CruiseChaser),
            fight.Tornadoes.Where(tornado => !tornado.Gone).Select(tornado => (Flat(tornado.Centre), tornado.NextCheckAt - now)).ToList(),
            nisi, compressed, resistanceDown, living.ToDictionary(pair => pair.Key, pair => Flat(pair.Value.Position)),
            fight.Gaol.StandsOn is { } gaol ? Flat(gaol) : null,
            fight.Ice.LandedOn is { } ice ? (Flat(ice), fight.Ice.SmallStands, fight.Ice.GrownStands) : null);
    }
}
