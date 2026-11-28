using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP2Actions;

namespace AnoMech.Scenarios.Tea;

public enum TeaP2Element { Water, Lightning }

// Compressed Water and Compressed Lightning: each element's carrier from its landing until it goes off, its next
// carrier from then until it lands again, and who carries each Resistance Down until when. Kept here, since a status
// that runs out is gone before anything can see it go: each debuff runs out a moment before its element goes off.
//
// As they go off each stack takes in everyone within the sheet's 8 y of its carrier, and the piece decides it: a
// member that carries that element's Resistance Down dies (UNVERIFIED: never seen), and so does everyone in a wave of
// fewer than P2Rules.CrashingWaveNeeds or a thunder of more than P2Rules.CrashingThunderTakes, short of a tank's
// invulnerability (UNVERIFIED: nobody under one was seen in a stack). The water moves to the first seat of the run's
// order it took in, other than its carrier, the lightning to another player it took in, nearest its carrier first
// (UNVERIFIED: it was only seen to take two), or back to its carrier alone in it; one nobody alive in it can take kills
// everyone. Both landing on one seat kill everyone as they land (UNVERIFIED: one source, never seen). A carrier that
// dies before passing its element on sets off its element's Punishing, which kills everyone here. In the fight one
// Punishing hits everyone and kills only those already hurt, and the party falls once it kills the other element's
// carrier, whose own Punishing then kills everyone: with no health played, the wipe stands in for that chain.
// UNVERIFIED for a party at full health, which one Punishing alone would leave standing.
public sealed class TeaP2Compressed
{
    internal const string WaterSharedByTooFew =
        "Crashing Wave was shared by fewer than three: Compressed Water goes off 8 y round its carrier and needs three or more in it";
    internal const string SecondCrashingWave =
        "Hit by Crashing Wave while carrying Water Resistance Down: whoever carried Compressed Water last cannot take the next one";
    internal const string NobodyToTakeTheWater =
        "Compressed Water found nobody to move to: it moves to another living player it hit, and with none everyone dies";
    internal const string ThunderCaughtTooMany =
        "Crashing Thunder caught three or more: Compressed Lightning goes off 8 y round its carrier and needs exactly two in it";
    internal const string SecondCrashingThunder =
        "Hit by Crashing Thunder while carrying Lightning Resistance Down: whoever carried Compressed Lightning last cannot take the next one, and a carrier left alone in its stack takes it back";
    internal const string NobodyToTakeTheLightning =
        "Crashing Thunder left nobody alive to take Compressed Lightning: it moves to the other player it hit, and with all of them dead everyone dies";
    internal const string WaterCarrierDied =
        "Compressed Water's carrier died before passing it on: Punishing Wave hits everyone, and with it the lightning's carrier and its Punishing Thunder, which wipes the party";
    internal const string LightningCarrierDied =
        "Compressed Lightning's carrier died before passing it on: Punishing Thunder hits everyone, and with it the water's carrier and its Punishing Wave, which wipes the party";
    internal const string TookBothCompressed = "One player took both Compressed Water and Compressed Lightning: that kills everyone";

    private static readonly TeaP2Element[] Elements = [TeaP2Element.Water, TeaP2Element.Lightning];

    private readonly SimWorld world;
    private readonly Func<bool> played;
    private readonly Action<EnemyAction, Placement> castFromAHelper;
    private readonly Dictionary<TeaP2Element, SimCharacter> carriers = [];
    private readonly Dictionary<TeaP2Element, SimCharacter> nextCarriers = [];
    private readonly Dictionary<(SimCharacter Member, TeaP2Element Element), float> resistanceDownUntil = [];
    private readonly HashSet<TeaP2Element> punished = [];

    // `castFromAHelper` casts an action from a helper standing at a placement, for the look of the stacks and the
    // Punishings; `played` says whether the fight still plays.
    public TeaP2Compressed(SimWorld world, Func<bool> played, Action<EnemyAction, Placement> castFromAHelper)
    {
        this.world = world;
        this.played = played;
        this.castFromAHelper = castFromAHelper;
    }

    public SimCharacter? Carrier(TeaP2Element element) => carriers.GetValueOrDefault(element);

    public SimCharacter? Next(TeaP2Element element) => nextCarriers.GetValueOrDefault(element);

    public bool HasResistanceDown(SimCharacter member, TeaP2Element element)
        => resistanceDownUntil.TryGetValue((member, element), out var until) && world.Events.Elapsed < until;

    public Vector3? WaterLastWentOffAt { get; private set; }

    // `on` carries `element` for `secondsLeft`, with its head marker, until the element goes off.
    public void Land(TeaP2Element element, SimCharacter on, float secondsLeft)
    {
        if (!on.IsAlive()) return;
        nextCarriers.Remove(element);
        carriers[element] = on;
        on.AddStatus(StatusOf(element), secondsLeft);
        on.AttachLockonVfx(element == TeaP2Element.Water ? P2LockonId.CompressedWater : P2LockonId.CompressedLightning);
    }

    public void GiveResistanceDown(SimCharacter member, TeaP2Element element, float secondsLeft)
    {
        if (!member.IsAlive()) return;
        member.AddStatus(ResistanceDownOf(element), secondsLeft);
        resistanceDownUntil[(member, element)] = world.Events.Elapsed + secondsLeft;
    }

    // Gavel's clearing: every debuff and Resistance Down off, both carriers' slots empty, so a death sets off nothing.
    public void Clear()
    {
        foreach (var element in Elements)
        {
            if (Carrier(element) is { } carrier) carrier.RemoveStatus(StatusOf(element));
            if (Next(element) is { } next) next.RemoveStatus(StatusOf(element));
        }
        foreach (var (member, element) in resistanceDownUntil.Keys) member.RemoveStatus(ResistanceDownOf(element));
        carriers.Clear();
        nextCarriers.Clear();
        resistanceDownUntil.Clear();
    }

    // Both elements go off, the water first. Returns the carrier the water went off on, if it did. One seat due both
    // dies with everyone once both have landed on it, after their own landings, which are scheduled first.
    internal SimCharacter? GoOff(IReadOnlyList<PartyRole> waterMovesTo)
    {
        var water = TheWaterGoesOff(waterMovesTo);
        TheLightningGoesOff();
        if (Next(TeaP2Element.Water) is { } next && ReferenceEquals(next, Next(TeaP2Element.Lightning)))
            world.Events.Add(P2Duration.CompressedMovesAfterItGoesOff, () =>
            {
                if (played() && ReferenceEquals(Carrier(TeaP2Element.Water), next) && ReferenceEquals(Carrier(TeaP2Element.Lightning), next))
                    world.Party.WipeAllPlayers(P2ActionId.CrashingThunder, TookBothCompressed);
            });
        return water;
    }

    private SimCharacter? TheWaterGoesOff(IReadOnlyList<PartyRole> movesTo)
    {
        if (Carrier(TeaP2Element.Water) is not { } carrier || !carrier.IsAlive()) return null;
        carriers.Remove(TeaP2Element.Water);
        WaterLastWentOffAt = carrier.Position;
        var inIt = TheStack(TeaP2Element.Water, carrier);
        var verdicts = new Verdicts();
        foreach (var member in inIt.Where(member => !TeaParty.Invulnerable(member)))
        {
            if (HasResistanceDown(member, TeaP2Element.Water)) verdicts.Kill(member, P2ActionId.CrashingWave, SecondCrashingWave);
            else if (inIt.Count < P2Rules.CrashingWaveNeeds) verdicts.Kill(member, P2ActionId.CrashingWave, WaterSharedByTooFew);
        }
        verdicts.Deal();
        var next = movesTo.Select(seat => world.Party.Get(seat))
            .FirstOrDefault(member => member is not null && !ReferenceEquals(member, carrier) && inIt.Contains(member) && member.IsAlive());
        MovesOn(TeaP2Element.Water, carrier, next);
        return carrier;
    }

    private void TheLightningGoesOff()
    {
        if (Carrier(TeaP2Element.Lightning) is not { } carrier || !carrier.IsAlive()) return;
        carriers.Remove(TeaP2Element.Lightning);
        var inIt = TheStack(TeaP2Element.Lightning, carrier);
        var verdicts = new Verdicts();
        foreach (var member in inIt.Where(member => !TeaParty.Invulnerable(member)))
        {
            if (HasResistanceDown(member, TeaP2Element.Lightning)) verdicts.Kill(member, P2ActionId.CrashingThunder, SecondCrashingThunder);
            else if (inIt.Count > P2Rules.CrashingThunderTakes) verdicts.Kill(member, P2ActionId.CrashingThunder, ThunderCaughtTooMany);
        }
        verdicts.Deal();
        var alive = inIt.Where(member => member.IsAlive()).ToList();
        var next = alive.Where(member => !ReferenceEquals(member, carrier)).MinBy(member => TeaParty.Apart(member.Position, carrier.Position))
                   ?? alive.FirstOrDefault(member => ReferenceEquals(member, carrier));
        MovesOn(TeaP2Element.Lightning, carrier, next);
    }

    // Everyone living within the sheet's reach of the carrier, the carrier among them, as the element goes off.
    private List<SimCharacter> TheStack(TeaP2Element element, SimCharacter carrier)
    {
        var action = element == TeaP2Element.Water ? Actions.CrashingWave : Actions.CrashingThunder;
        castFromAHelper(action, carrier.Placement());
        var reach = Natives.Data.Action(action.ActionId)?.EffectRange ?? 0f;
        return world.Party.ActiveMembers().Where(member => TeaParty.Apart(member.Position, carrier.Position) <= reach).ToList();
    }

    private void MovesOn(TeaP2Element element, SimCharacter from, SimCharacter? to)
    {
        if (to is null)
        {
            world.Party.WipeAllPlayers(element == TeaP2Element.Water ? P2ActionId.CrashingWave : P2ActionId.CrashingThunder,
                element == TeaP2Element.Water ? NobodyToTakeTheWater : NobodyToTakeTheLightning);
            return;
        }
        nextCarriers[element] = to;
        world.Events.Add(P2Duration.ResistanceDownAfterItGoesOff, () =>
        {
            if (played()) GiveResistanceDown(from, element, P2Duration.ResistanceDown);
        });
        world.Events.Add(P2Duration.CompressedMovesAfterItGoesOff, () =>
        {
            if (played() && ReferenceEquals(Next(element), to)) Land(element, to, P2Duration.CompressedAfterItMoves);
        });
    }

    // A carrier, or a next carrier, that has died sets off its element's Punishing.
    internal void Tick()
    {
        foreach (var element in Elements)
        {
            if (punished.Contains(element)) continue;
            var dead = Carrier(element) is { } carrier && !carrier.IsAlive() ? carrier
                : Next(element) is { } next && !next.IsAlive() ? next
                : null;
            if (dead is null) continue;
            punished.Add(element);
            var fell = dead.Placement();
            world.Events.Add(P2Duration.PunishingAfterItsCarrierDies, () =>
            {
                var water = element == TeaP2Element.Water;
                castFromAHelper(water ? Actions.PunishingWave : Actions.PunishingThunder, fell);
                world.Party.WipeAllPlayers(water ? P2ActionId.PunishingWave : P2ActionId.PunishingThunder, water ? WaterCarrierDied : LightningCarrierDied);
            });
        }
    }

    public static ushort StatusOf(TeaP2Element element)
        => element == TeaP2Element.Water ? P2StatusId.CompressedWater : P2StatusId.CompressedLightning;

    public static ushort ResistanceDownOf(TeaP2Element element)
        => element == TeaP2Element.Water ? P2StatusId.WaterResistanceDown : P2StatusId.LightningResistanceDown;
}
