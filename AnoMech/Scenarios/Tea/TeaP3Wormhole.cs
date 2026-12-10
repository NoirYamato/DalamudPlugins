using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea.P3Wormhole;
using static AnoMech.Scenarios.Tea.TeaConstants;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// Wormhole as upstream's Wormhole scenario plays it, on the run's own Alexander Prime and robots: Cruise Chaser's Limit
// Cut, the chakrams, Super Jump and Apocalyptic Ray, the wormholes' three Repentances, Incinerating Heat and the
// Enumerations. Each hit decides itself as upstream's TeaActions and LimitCut have it, so what kills here kills in
// upstream's Wormhole, with its reason. Where upstream picks at random as the fight plays (a chakram's aim, Incinerating
// Heat's target, whom a dead number's hit goes to), this takes the first living seat of an order the State rolled.
public sealed class TeaP3Wormhole(TeaP3AlexanderPrime fight)
{
    private readonly List<SimEnemy> chakrams = [];
    // A pair per size, each size laid as the last one bursts.
    private readonly SimEventObject?[,] wormholes = new SimEventObject?[3, 2];
    private LimitCut? limitCut;
    private IReadOnlyList<PartyRole> deadNumbersHitsGoTo = [];
    private bool mirrored;
    private float rayFacing;

    public IReadOnlyList<SimEnemy> Chakrams => chakrams;

    // The wormholes standing, every size.
    public IEnumerable<SimEventObject> Wormholes => wormholes.Cast<SimEventObject?>().OfType<SimEventObject>().Where(wormhole => wormhole.IsActive);

    // Before any of Wormhole is scheduled: the run's numbers (the k-th seat holds number k + 1), the order a dead number's
    // hit goes down, and the wormholes' pair (false west-north-west and east-south-east, true west-south-west and
    // east-north-east).
    public void Deal(IReadOnlyList<PartyRole> numbers, IReadOnlyList<PartyRole> deadNumbersHitsGoTo, bool wormholesMirrored)
    {
        this.deadNumbersHitsGoTo = deadNumbersHitsGoTo;
        mirrored = wormholesMirrored;
        limitCut = new LimitCut(fight.World, () => fight.Played ? fight.CruiseChaser.Enemy : null, numbers, TeaActions.SuperBlasstyChargeP3,
            _ => FirstLiving(this.deadNumbersHitsGoTo));
    }

    public void MarkTheNumbers(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => OnTheRunsClock(() => limitCut?.MarkNumbersAt(at, file, line));

    public void CruiseChaserWarpsBehind(float at, int number, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => OnTheRunsClock(() => limitCut?.WarpBehindAt(at, number, file, line));

    public void CruiseChaserHits(float at, int number, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => OnTheRunsClock(() => limitCut?.HitAt(at, number, file, line));

    public void TheNumbersEnd(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => OnTheRunsClock(() => limitCut?.EndAt(at, file, line));

    // North and on Brute Justice's side, each turned to the first living seat of its order.
    public void ChakramsCome(float at, bool bruteJusticeNorthWest, IReadOnlyList<IReadOnlyList<PartyRole>> aims,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            chakrams.Clear();
            if (!fight.Played) return;
            var side = bruteJusticeNorthWest ? -P3Geometry.ChakramsOutForWormhole : P3Geometry.ChakramsOutForWormhole;
            Vector3[] spawns = [new(0f, 0f, -P3Geometry.ChakramsOutForWormhole), new(side, 0f, 0f)];
            for (var k = 0; k < spawns.Length; k++)
            {
                var from = spawns[k];
                var aim = FirstLiving(aims[k])?.Position ?? Vector3.Zero;
                if (fight.World.SpawnEnemy(new EnemySpawnConfig(
                        BNpcBaseId: BNpcBaseId.SteamChakram, NameId: BNpcNameId.SteamChakram, Level: TeaConstants.Level,
                        Targetable: false, EnemyList: EnemyListMode.Manual, Visibility: SpawnVisibility.HiddenUntilPopIn,
                        Placement: new Placement(from, 0f).Face(aim), LayoutId: BNpcLayoutId.SteamChakram)) is { } chakram)
                    chakrams.Add(chakram);
            }
        }, file, line);

    public void ChakramsPopIn(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            foreach (var chakram in chakrams.Where(chakram => chakram.IsActive))
            {
                chakram.ActorControl.PopIn();
                chakram.SetVisibleInEnemyList(true);
            }
        }, file, line);

    public void EyeOfTheChakram(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var chakram in chakrams.Where(chakram => chakram.IsActive)) chakram.Cast(TeaActions.EyeOfTheChakram);
        }, file, line);

    public void ChakramsTakeTheMainTank(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            foreach (var chakram in chakrams.Where(chakram => chakram.IsActive))
                chakram.SetTarget(fight.LivingOrNext(PartyRole.MainTank), follow: false);
        }, file, line);

    public void ChakramsGo(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            foreach (var chakram in chakrams) chakram.Despawn();
        }, file, line);

    // Each size is a new pair of objects on the same spots.
    public void WormholesLie(float at, int size, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            uint[] objects = [EObjId.Wormhole1, EObjId.Wormhole2, EObjId.Wormhole3];
            uint[] arg2s = [0x400003u, 0x420003u, 0x400003u];
            var spots = TeaP3WormholeScenario.WormholeSpots(mirrored);
            for (var k = 0; k < 2; k++)
                wormholes[size, k] = fight.World.SpawnEventObject(new EventObjectSpawnConfig
                {
                    EObjId = objects[size],
                    Placement = new Placement(spots[k], 0f),
                    EventId = EObjId.DirectorEventId,
                    EntityId = EObjId.WormholesEntityId + (uint)(2 * size + k),
                    TargetableStatus = 5,
                    Arg2 = arg2s[size] + ((uint)k << 16),
                    TimelineState = 4,
                });
        }, file, line);

    public void WormholesBeat(float at, int size, uint beat, uint mask, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            for (var k = 0; k < 2; k++) wormholes[size, k]?.PlayBeat(beat, mask);
        }, file, line);

    public void WormholesGo(float at, int size, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            for (var k = 0; k < 2; k++)
            {
                wormholes[size, k]?.Despawn();
                wormholes[size, k] = null;
            }
        }, file, line);

    // Each wormhole takes its soak from a helper on its centre; one nobody soaks confesses on everyone (Heard).
    public void Repentance(float at, EnemyAction repentance, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var spot in TeaP3WormholeScenario.WormholeSpots(mirrored)) fight.CastFromHelper(repentance, at: new Placement(spot, 0f));
        }, file, line);

    // From the scenario's OnActionResolved.
    public void Heard(ActionResolved resolved)
    {
        if (fight.Played && resolved is { Action.ActionId: ActionId.Repentance1 or ActionId.Repentance2 or ActionId.Repentance3, Hits.Count: 0 })
            fight.CastFromHelper(TeaActions.Confession, at: resolved.Origin);
    }

    // On his farthest player: the hit goes out from where he stood, and the server stands him on the spot as it lands.
    public void SuperJumpOnTheFarthest(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || fight.BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()
                || fight.World.Party.Find.Farest(bruteJustice.Position) is not { } bait) return;
            var landing = new Placement(bait.Position, bruteJustice.Rotation);
            bruteJustice.Cast(TeaActions.SuperJumpHit, bait);
            fight.World.Events.Add(P3Duration.WormholeSuperJumpLandsAfterItsCast, () =>
            {
                if (fight.Played) fight.BruteJustice.Stand(landing);
            }, file, line);
        }, file, line);

    public void Sacrament(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played && fight.Alexander.Enemy is { } alexander && alexander.IsAlive()) alexander.Cast(TeaActions.SacramentWormhole);
        }, file, line);

    // At whoever is farthest from Brute Justice as he turns; the five hits keep that line.
    public void AimTheRay(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || fight.BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive()
                || fight.World.Party.Find.Farest(bruteJustice.Position) is not { } aim) return;
            rayFacing = bruteJustice.Placement().Face(aim.Position).Rotation;
            bruteJustice.TurnTo(rayFacing);
        }, file, line);

    public void RayHits(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (fight.Played && fight.BruteJustice.Enemy is { } bruteJustice && bruteJustice.IsAlive())
                bruteJustice.CastFromHelper(TeaActions.ApocalypticRayHit, at: new Placement(bruteJustice.Position, rayFacing));
        }, file, line);

    // At the first living seat of `order`, which he turns to a little into the cast.
    public void IncineratingHeat(float at, IReadOnlyList<PartyRole> order, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || fight.Alexander.Enemy is not { } alexander || !alexander.IsAlive() || FirstLiving(order) is not { } target) return;
            target.AttachLockonVfx(LockonId.IncineratingHeat);
            alexander.Cast(TeaActions.IncineratingHeat, target);
            fight.World.Events.Add(P3Duration.IncineratingHeatTurnsHimAfter, () =>
            {
                if (fight.Played) alexander.SetRotation(alexander.Placement().Face(target.Position).Rotation);
            }, file, line);
        }, file, line);

    public void MarkTheEnumerations(float at, IReadOnlyList<PartyRole> marked, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var member in Living(marked)) member.AttachLockonVfx(LockonId.Enumeration);
        }, file, line);

    public void Enumerations(float at, IReadOnlyList<PartyRole> marked, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played || fight.BruteJustice.Enemy is not { } bruteJustice) return;
            foreach (var member in Living(marked))
                bruteJustice.CastFromHelper(TeaActions.Enumeration, member.Position, at: new Placement(member.Position, 0f));
        }, file, line);

    private IEnumerable<SimCharacter> Living(IReadOnlyList<PartyRole> seats)
        => seats.Select(fight.World.Party.Get).OfType<SimCharacter>().Where(member => member.IsAlive()).ToList();

    private SimCharacter? FirstLiving(IReadOnlyList<PartyRole> order) => Living(order).FirstOrDefault();

    // LimitCut schedules on the world's queue as it is called: from the run's start, as the fight's own pieces do.
    private void OnTheRunsClock(Action schedule)
        => fight.World.Events.FromRunStart(() =>
        {
            schedule();
            return true;
        });
}
