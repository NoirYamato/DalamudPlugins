using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P4Eyes.DsrP4Constants;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

// What a hit on a chain does to its eye, whom each dive goes for, and what counts as a mistake.
public sealed partial class DsrP4EyesScenario
{
    private const float ClonesPlacedBefore = 0.10f;
    private const float BarsMoveEvery = 1f;
    private static readonly string[] RedSpots = ["far north", "near north", "near south", "far south"];

    private DsrP4EyesHealth health = null!;
    private readonly List<(SimEnemy Clone, SimCharacter Target)> diving = [];
    private float barsMoveAt;
    private int steepsLanded;

    private void ResetRules()
    {
        health = new DsrP4EyesHealth(state.StartsAt, state.StartsWith switch
        {
            DsrP4EyesPart.MirageDive => 8 * DsrP4EyesHealth.OrbCutsLeft,
            DsrP4EyesPart.SteepInRage => 8 * (DsrP4EyesHealth.OrbCutsLeft + DsrP4EyesHealth.DiveCutsLeft),
            _ => 0f,
        }, state.SteepInRageLands);
        diving.Clear();
        barsMoveAt = 0f;
        steepsLanded = 0;
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        switch (resolved.Action.ActionId)
        {
            case P4ActionId.FlareNova:
                HitTheChains(resolved, DsrP4EyesHealth.OrbCutsLeft, DsrP4EyesHealth.OrbHealsRight, "Flare Nova");
                if (resolved.Hits is [ISimPartyMember alone] && resolved.Killed.Count == 0)
                    world.Announce($"{SettingsGrid.RoleLabel(alone.Role)} took a yellow orb alone: it is shared by two, and the red eye loses only half as much.");
                break;
            case P4ActionId.FlareStar:
                HitTheChains(resolved, DsrP4EyesHealth.OrbCutsLeft, DsrP4EyesHealth.OrbHealsRight, "Flare Star");
                break;
            case P4ActionId.MirageDiveHit:
                HitTheChains(resolved, DsrP4EyesHealth.DiveCutsLeft, DsrP4EyesHealth.DiveHealsRight, "Mirage Dive");
                break;
            case P4ActionId.FlareNovaFailed or P4ActionId.FlareStarFailed:
                HitTheChains(resolved, DsrP4EyesHealth.RaidwideCutsLeft, DsrP4EyesHealth.RaidwideHealsRight, null);
                break;
            case P4ActionId.SteepInRage:
                HitTheChains(resolved, DsrP4EyesHealth.RaidwideCutsLeft, DsrP4EyesHealth.RaidwideHealsRight, null);
                if (++steepsLanded == 2) BothSteepsLand(resolved);
                break;
        }
    }

    // The bars move as the hit lands. A blue player in the way of an orb or a dive is a mistake; a raidwide heals the
    // blue eye by a sliver whatever anybody does.
    private void HitTheChains(ActionResolved resolved, float cuts, float heals, string? blueMayNot)
    {
        var reds = new List<PartyRole>();
        var blues = new List<PartyRole>();
        foreach (var member in resolved.Hits.OfType<ISimPartyMember>())
            if (state.Chains.Of(member.Role) is { } chain)
                (chain == DsrP4Chain.Red ? reds : blues).Add(member.Role);
        world.Events.Add(resolved.Action.Timing.ImpactDelay, () =>
        {
            foreach (var _ in reds) health.CutLeft(cuts);
            foreach (var _ in blues) health.HealRight(heals);
            if (reds.Count + blues.Count > 0) ShowHealth();
        });
        if (blueMayNot is not null && blues.Count > 0)
            world.Fail($"{Names(blues)}: took {blueMayNot} on a blue chain, which heals the blue eye by {heals * blues.Count:0}%");
    }

    // One can be healed through, two at once can't.
    private void BothSteepsLand(ActionResolved second)
        => world.Events.Add(second.Action.Timing.ImpactDelay, () =>
        {
            foreach (var member in party.ActiveMembers().ToList()) member.Die(P4ActionId.SteepInRage, "both eyes finished Steep in Rage");
        });

    // Who should have been on it, since whoever it hits need not be who left it.
    private void OrbsLeftUpGoOff(bool yellow)
    {
        foreach (var orb in state.Orbs.Up(yellow))
        {
            var reds = state.Chains.With(DsrP4Chain.Red).Where(role => party.Living(role) is not null).ToList();
            var burning = reds.Where(role => party.Living(role)!.HasStatus(StatusId.FireResistanceDownII)).ToList();
            var free = reds.Except(burning).Where(role => DsrP4Orbs.Apart(orb, party.Living(role)!.Position) > P4Geometry.OrbRadius).ToList();
            var why = free.Count > 0 ? $"; {Names(free)} had red and no burn, and stood elsewhere"
                : !yellow && burning.Count > 0 ? $"; {Names(burning)} still burned and had passed the red chain to nobody"
                : "";
            world.Announce($"The {orb.Name} was left up. It takes {(yellow ? "two red players" : "one red player")} without a burn{why}.");
        }
        state.Orbs.GoOffByThemselves(yellow);
    }

    // Without both Souls a player's hits do nothing to one of the eyes.
    private void WhoMissedTheSouls()
    {
        Missed(P4StatusId.SoulOfFriendship, "Soul of Friendship, round the marked player, and can't hurt the blue eye");
        Missed(P4StatusId.SoulOfDevotion, "Soul of Devotion, round Alphinaud, and can't hurt the red eye");

        void Missed(ushort status, string what)
        {
            var missing = PerRole.All.Where(role => party.Living(role) is { } member && !member.HasStatus(status)).ToList();
            if (missing.Count > 0) world.Fail($"{Names(missing)}: missed {what}");
        }
    }

    private static string Names(IEnumerable<PartyRole> roles) => string.Join(", ", roles.Order().Select(SettingsGrid.RoleLabel));

    // Two different red players, each clone on top of its own and turned as it is.
    private void PlaceClones(int dive)
    {
        diving.Clear();
        foreach (var target in TargetsOf(dive))
            if (diving.Count < clones.Count)
            {
                var clone = clones[diving.Count];
                clone.TeleportTo(new Placement(target.Position, target.Rotation));
                diving.Add((clone, target));
            }
    }

    private void Dive()
    {
        foreach (var (_, target) in diving)
            if (target is ISimPartyMember member && target.HasStatus(P4StatusId.PiercingResistanceDown)) WhyRedAgain(member.Role);
        state.DivesTaken.Add(diving.Select(one => one.Target).OfType<ISimPartyMember>().Select(member => member.Role).ToList());
        foreach (var (clone, target) in diving)
            if (target.IsAlive()) clone.Cast(DsrP4Actions.MirageDive, target);
        diving.Clear();
    }

    // Dived on a second time while the first still tells.
    private void WhyRedAgain(PartyRole role)
    {
        var pair = state.DivesTaken.FindLastIndex(taken => taken.Contains(role));
        if (pair < 0) return;
        var relieved = state.Chains.Trades.Any(trade => trade.NowBlue == role && trade.At > DivesAt[pair] - clock.StartsAt);
        world.Announce($"{SettingsGrid.RoleLabel(role)} was hit by pair {pair + 1} of the dives "
                       + (relieved ? "and took a red chain again too soon." : "and nobody took the red chain from them."));
    }

    // The rolled spots among the reds as they stand: the two farthest north and the two farthest south, of each two the
    // one farther from the middle its far one. With fewer than four reds up a spot nobody holds falls to whoever is left,
    // blue players once there is no red one.
    internal IReadOnlyList<SimCharacter> TargetsOf(int dive)
    {
        var reds = state.Chains.With(DsrP4Chain.Red).Select(party.Living).OfType<SimCharacter>().OrderBy(member => member.Position.Z).ToList();
        var spots = new SimCharacter?[RedSpots.Length];
        var north = reds.Take((reds.Count + 1) / 2).OrderByDescending(FromTheMiddle).ToList();
        var south = reds.Skip(north.Count).OrderBy(FromTheMiddle).ToList();
        for (var i = 0; i < north.Count; i++) spots[(int)DsrP4RedSpot.NorthFar + i] = north[i];
        for (var i = 0; i < south.Count; i++) spots[(int)DsrP4RedSpot.SouthFar - (south.Count - 1 - i)] = south[i];

        var (first, second) = DsrP4EyesState.SpotsOf(state.DivePairs[dive]);
        var targets = new List<SimCharacter>();
        foreach (var spot in new[] { first, second })
            if (spots[(int)spot] is { } target) targets.Add(target);
        targets.AddRange(reds.Except(targets).Take(2 - targets.Count).ToList());
        var others = PerRole.All.Select(party.Living).OfType<SimCharacter>().Except(reds).ToList();
        while (targets.Count < 2 && others.Count > 0)
        {
            var other = others[world.Rng.Next(others.Count)];
            others.Remove(other);
            targets.Add(other);
        }
        return targets.OrderBy(target => target.Position.Z).ToList();
    }

    private static float FromTheMiddle(SimCharacter member) => new Vector2(member.Position.X, member.Position.Z).Length();

    private void TickHealth()
    {
        if (leaving) return;
        var (left, right) = (health.LeftUp, health.RightUp);
        var fell = health.Tick(clock.Now);
        if (left && !health.LeftUp) Fall(leftEye);
        if (right && !health.RightUp) Fall(rightEye);
        if (fell && !health.LeftUp && !health.RightUp) TheLastEyeFalls();
        if (!fell && clock.Now < barsMoveAt) return;
        barsMoveAt = clock.Now + BarsMoveEvery;
        ShowHealth();
    }

    // It stays up at 1 of its health, past being targeted. UNVERIFIED that it leaves the enemy list at once.
    private static void Fall(SimEnemy? eye)
    {
        eye?.CancelCast(CastCancelReason.Interrupted);
        eye?.SetTargetable(false);
        eye?.SetVisibleInEnemyList(false);
    }

    private void ShowHealth()
    {
        Show(leftEye, health.Left);
        Show(rightEye, health.Right);

        static void Show(SimEnemy? eye, float percent)
        {
            if (eye?.Proxy is { } proxy) eye.ShowHealth(MathF.Max(percent / 100f, 1.5f / proxy.MaxHealth));
        }
    }
}
