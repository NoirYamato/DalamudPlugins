using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Abyssal Sun: four towers, each for a holder of Light Vengeance.
internal sealed class TfvTowers(TfvFight fight)
{
    private const float FromTheMiddle = 7.78f;
    // UNVERIFIED: how long before they go off they show.
    private const float ShownFor = 7.5f;

    public static readonly Vector2 NorthWest = new(-FromTheMiddle, -FromTheMiddle), NorthEast = new(FromTheMiddle, -FromTheMiddle),
        SouthWest = new(-FromTheMiddle, FromTheMiddle), SouthEast = new(FromTheMiddle, FromTheMiddle);

    private static readonly (byte Slot, Vector2 At)[] All =
        [(MapEffect.TowerNorthWest, NorthWest), (MapEffect.TowerNorthEast, NorthEast), (MapEffect.TowerSouthWest, SouthWest), (MapEffect.TowerSouthEast, SouthEast)];

    private List<MapEffectTower> standing = [];
    private readonly HashSet<SimCharacter> bleeding = [];

    public void Play(float goOff)
    {
        fight.Clock.Add(goOff - ShownFor, () =>
        {
            foreach (var (slot, _) in All) fight.World.Map.AddEffect(MapEffect.TowerComes, slot);
            standing = [.. All.Select(tower => new MapEffectTower(fight.World.Map, tower.Slot, tower.At.OnTheFloor(), Geometry.TowerRadius, [MapEffect.TowerStoodIn], MapEffect.TowerComes))];
        });
        fight.Clock.Add(goOff, () =>
        {
            standing = [];
            var empty = 0;
            foreach (var (slot, at) in All)
            {
                var held = fight.Living.Any(seat => IsIn(seat.Member, at) && TfvVengeance.ColourOf(seat.Member) == TfvColour.Light);
                fight.World.Map.AddEffect(held ? MapEffect.TowerGoes : MapEffect.TowerExplodes, slot);
                if (!held) empty++;
            }
            fight.HitEveryone(TfvActions.AbyssalSun, Vector2.Zero);
            if (empty > 0) fight.Mistakes.Give([.. fight.Living.Select(seat => seat.Member)], $"{empty} of the four towers went off without a holder of Light Vengeance in it");
        });
    }

    private static bool IsIn(SimCharacter member, Vector2 tower) => Vector2.Distance(member.Position.Flat(), tower) <= Geometry.TowerRadius;

    public void Tick()
    {
        foreach (var tower in standing) tower.Tick(fight.World.Party);
        foreach (var (_, member) in fight.Living)
        {
            var stands = standing.Count > 0 && All.Any(tower => IsIn(member, tower.At));
            // UNVERIFIED: that it stops as soon as one steps out.
            if (stands && bleeding.Add(member)) member.AddStatus(StatusId.InATower);
            else if (!stands && bleeding.Remove(member)) member.RemoveStatus(StatusId.InATower);
        }
    }
}
