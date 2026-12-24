using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;

namespace AnoMech.Scenarios.Aai.Ketuduke;

// What the Spring Crystals bring: both Fluke Gales, the snakes and Fluke Typhoon.
public sealed partial class AaiKetudukeScenario
{
    // UNVERIFIED: how long before it lands a crystal shows, and how long after it bursts it goes.
    private const float CrystalsShowBefore = 0.6f, CrystalsGoAfter = 1.7f;

    // UNVERIFIED: when they come, how long before the burst the four towers show.
    private const float SnakesCome = 150.4f, SnakesGo = 188.5f;
    private const float TowersShow = 229.5f;

    private SimCharacter? rider;

    private List<SimEnemy?> Land(uint baseId, uint landing, IReadOnlyList<Placement> crystals, float at, float burst)
    {
        var standing = new List<SimEnemy?>();
        clock.Add(at - CrystalsShowBefore, () => standing.AddRange(crystals.Select(crystal => world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId,
            NameId: BNpcNameId.SpringCrystal, Level: Level, EnemyList: EnemyListMode.Never, Placement: crystal)))));
        clock.Add(at, () => standing.ForEach(crystal => crystal?.Cast(landing)));
        clock.Add(burst, () => standing.ForEach(crystal => crystal?.Cast(baseId == BNpcBaseId.Block ? AaiKetudukeActions.BlockBursts : AaiKetudukeActions.OrbBursts)));
        clock.Add(burst + CrystalsGoAfter, () => standing.ForEach(crystal => crystal?.FadeOut()));
        return standing;
    }

    private static List<Placement> PlacementsOf(IReadOnlyList<AaiBlock> blocks) => blocks.Select(block => block.Placement).ToList();

    private void Pop(float at, IReadOnlyList<SimEnemy?> inBubbles) => clock.Add(at, () =>
    {
        foreach (var popped in inBubbles) popped?.RemoveStatus(StatusId.InABubble);
    });

    // -- Fluke Gale --

    // Both rounds run on the first one's times, the last `later` than it.
    private void FlukeGale(AaiGale gale, float later)
    {
        var bubbled = AaiKetudukeState.Of(gale.Bubbled);
        Bar(24.33f + later, ActionId.SpringCrystals);
        var blocks = Land(BNpcBaseId.Block, ActionId.BlockLands, PlacementsOf(gale.Blocks), 27.50f + later, burst: 63.95f + later);
        Bar(29.48f + later, ActionId.BubbleNet);
        clock.Add(29.48f + later, () => ketuduke?.CastFromHelper(AaiKetudukeActions.BubbleNet));
        clock.Add(34.95f + later, () => blocks.ForEach(block => PutInABubble(block)));
        GiveNets(world.Party.Seats.Roles.ToDictionary(role => role, role => bubbled.Contains(role) ? AaiNet.Bubble : AaiNet.Bind),
            at: 34.95f + later, takeHold: 58.92f + later, letGo: 65.14f + later);
        Hydro(gale.Hydro, bar: 36.65f + later, marks: 41.45f + later, debuffs: 42.0f + later,
            goesOff: (gale.Hydro == AaiHydro.Stacks ? 65.05f : 65.18f) + later, stacks: bubbled);
        Bar(46.80f + later, ActionId.FlukeGale);
        Number(gale.MiddlesOf(gale.FirstWind), LockonId.FirstWind, shows: 51.80f + later, blows: 59.88f + later);
        Number(gale.MiddlesOf(gale.SecondWind), LockonId.SecondWind, shows: 51.80f + later, blows: 61.85f + later);
        clock.Add(51.89f + later, () =>
        {
            foreach (var wind in gale.FirstWind) ketuduke?.CastFromHelper(AaiKetudukeActions.FirstGale, at: wind);
            foreach (var wind in gale.SecondWind) ketuduke?.CastFromHelper(AaiKetudukeActions.SecondGale, at: wind);
        });
        Pop(63.86f + later, blocks);
    }

    // UNVERIFIED: that a wind's number stands over the middle of its quarter.
    private void Number(IReadOnlyList<Vector2> winds, uint number, float shows, float blows)
    {
        var signs = new List<SimEnemy?>();
        clock.Add(shows, () =>
        {
            foreach (var middle in winds)
            {
                var sign = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Helper, Level: Level, EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.InvisibleHelper, Placement: Standing(middle)));
                sign?.AttachLockonVfx(number);
                signs.Add(sign);
            }
        });
        clock.Add(blows, () => signs.ForEach(sign => sign?.Despawn()));
    }

    // -- The snakes --

    private void Snakes()
    {
        var (snakes, standing) = (state.Snakes, new Dictionary<AaiCardinal, SimEnemy?>());
        Bar(146.95f, ActionId.Roar);
        clock.Add(SnakesCome, () =>
        {
            foreach (var cardinal in AaiSnakes.Clockwise)
                standing[cardinal] = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Snake, NameId: BNpcNameId.Snake, Level: Level,
                    EnemyList: EnemyListMode.Never, Placement: AaiSnakes.StandsAt(cardinal)));
        });
        Bar(152.60f, ActionId.SpringCrystals);
        Land(BNpcBaseId.Block, ActionId.BlockLands, PlacementsOf(snakes.Blocks), 155.75f, burst: 176.93f);
        Bar(160.76f, ActionId.BubbleNetOverTheSnakes);
        clock.Add(160.76f, () => ketuduke?.CastFromHelper(AaiKetudukeActions.BubbleNetOverTheSnakes));
        clock.Add(166.23f, () =>
        {
            foreach (var cardinal in snakes.Bubbled) PutInABubble(standing.GetValueOrDefault(cardinal), StatusParam.SnakeAfloat);
        });
        GiveNets(state.SnakeNets, at: 166.23f, takeHold: 180.22f, letGo: 186.98f);
        Bar(178.97f, ActionId.Updraft);
        clock.Add(178.97f, () => ketuduke?.CastFromHelper(ActionId.UpdraftLifts));
        clock.Add(182.53f, () =>
        {
            foreach (var (cardinal, snake) in standing) Lash(cardinal, snake, snakes.Bubbled.Contains(cardinal));
        });
        clock.Add(185.91f, () =>
        {
            foreach (var snake in standing.Values.OfType<SimEnemy>())
                foreach (var held in new[] { StatusId.InABubble, StatusId.Afloat }) snake.RemoveStatus(held);
        });
        clock.Add(SnakesGo, () =>
        {
            foreach (var snake in standing.Values) snake?.FadeOut();
        });
    }

    // Each at whoever is nearest it as its bar begins. UNVERIFIED: that it aims no later.
    private void Lash(AaiCardinal cardinal, SimEnemy? snake, bool inABubble)
    {
        if (snake is null || TheLiving.MinBy(member => member.Position.FlatDistance(snake.Position)) is not { } nearest) return;
        if (!inABubble)
        {
            snake.Cast(AaiKetudukeActions.LashingsOnTheFloor, nearest);
            return;
        }
        snake.Cast(ActionId.SnakesOwnBar, nearest);
        ketuduke?.CastFromHelper(AaiKetudukeActions.LashingsInTheAir, nearest, at: AaiSnakes.StandsAt(cardinal));
    }

    // -- Fluke Typhoon --

    private void FlukeTyphoon()
    {
        var orbs = state.Orbs;
        Bar(213.24f, ActionId.SpringCrystals);
        var staying = Land(BNpcBaseId.Orb, ActionId.OrbLands, orbs.Stay.Select(Standing).ToList(), 216.40f, burst: 236.19f);
        var crossing = Land(BNpcBaseId.Orb, ActionId.OrbLands, orbs.Cross.Select(Standing).ToList(), 216.40f, burst: 236.19f);
        Bar(218.36f, ActionId.BubbleNet);
        clock.Add(218.36f, () => ketuduke?.CastFromHelper(AaiKetudukeActions.BubbleNet));
        clock.Add(223.84f, () => crossing.ForEach(orb => PutInABubble(orb)));
        Bar(225.48f, ActionId.FlukeTyphoon);
        clock.Add(TheFreeBubbleComes, () => freeBubble = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.FreeBubble, NameId: BNpcNameId.FreeBubble,
            Level: Level, EnemyList: EnemyListMode.Never, Placement: Standing(orbs.FreeBubble))));
        clock.Add(229.59f, () => ketuduke?.CastFromHelper(AaiKetudukeActions.FlukeTyphoon, at: orbs.Wind));
        clock.Add(TowersShow, () => ShowTowers(MapEffect.TowerAppears));
        Pop(236.10f, crossing);
        // UNVERIFIED: when a bubble nobody took goes.
        clock.Add(237.3f, () =>
        {
            if (rider is not null) LetGo(rider);
            else freeBubble?.FadeOut();
        });
        clock.Add(239.53f, () =>
        {
            ShowTowers(MapEffect.TowerGoes);
            foreach (var tower in orbs.Towers) ketuduke?.CastFromHelper(AaiKetudukeActions.Burst, at: Standing(tower));
        });
    }

    private static Placement Standing(Vector2 spot) => new(spot.OnTheFloor(), Geometry.South);

    private void ShowTowers(uint beat)
    {
        foreach (var tower in state.Orbs.Towers) world.Map.AddEffect(beat, (byte)Array.IndexOf(Geometry.Towers, tower));
    }
}
