using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Core.Game.Party;

// "Require healing": the party's HP through one run, on the zone's PartyDamage table. A hit the table names takes its
// share of the member's max HP, less the healers' mitigation and the shields banked on it; a member left at 0 dies. The healers' actions (JobActions' healing
// rows) put HP back, bank shields and start regens, and each bot healer heals about half of what the party takes.
// No crits, no MP and no healer gauge beyond what JobActions already keeps.
public sealed partial class PartyHealth
{
    public const string RanOutOfHp = "ran out of HP";

    // Regens and the other effects over time land on the server's tick.
    private const float ServerTick = 3f;

    // Only a player on a healer's job is held to it, as only one on a tank's job is held to "Require tank mitigation":
    // anyone else plays as before.
    public static bool Required => Plugin.Config.EnableHealing && Natives.UserActions.Enabled && PlaysAHealer;

    private static bool PlaysAHealer
        => PartyPresets.SkipRoleForJob(Natives.BattleCharas.LocalPlayer.ClassJob) is PartyRole.RegenHealer or PartyRole.ShieldHealer;

    private static readonly ushort[] HeldAtOneHp = [409, 810, 1836];   // Holmgang, Living Dead, Superbolide
    private const ushort HallowedGround = 82;

    private readonly SimParty party;
    private readonly Dictionary<SimStatus, Ward> wards = [];
    private readonly Dictionary<SimStatus, Hot> hots = [];
    private readonly Dictionary<SimStatus, Expiry> blooms = [];
    private readonly List<BotHealer> bots = [];
    private readonly HashSet<uint> unmapped = [];
    private readonly Dictionary<SimCharacter, float> recitation = [];
    private float nextServerTick;

    internal PartyHealth(SimParty party) => this.party = party;

    public PartyDamage? Table { get; private set; }

    public bool Active => Table != null;

    // The level the fight syncs to, whose potencies its heals take.
    public int Level => Table?.Level ?? 100;

    // Seconds since Begin, on the sim's clock.
    public float Clock { get; private set; }

    // Actions that hit a tracked member with no number in the table: none, for a zone the table covers.
    public IReadOnlyCollection<uint> Unmapped => unmapped;

    public void Begin(PartyDamage? table)
    {
        End();
        if (table == null) return;
        Table = table;
        foreach (var member in party.AllMembers()) member.TrackHp(true);
        foreach (var role in new[] { PartyRole.RegenHealer, PartyRole.ShieldHealer })
            if (party.Get(role) is { } healer && party.IsBotDriven(healer) && healer is ISimPartyMember seat && HealerKit.BotKit((JobId)seat.ClassJob) is { } kit)
                bots.Add(new BotHealer(healer, kit, firstAt: 1f + bots.Count * BotHealer.Gcd / 2f));
    }

    // The members' own HP goes with SimCharacter.ClearRunState.
    public void End()
    {
        Table = null;
        Clock = 0f;
        nextServerTick = ServerTick;
        wards.Clear();
        hots.Clear();
        blooms.Clear();
        bots.Clear();
        unmapped.Clear();
        kardion.Clear();
        stars.Clear();
        zones.Clear();
        recitation.Clear();
        liturgy = null;
    }

    public void Tick(float deltaSeconds)
    {
        if (Table == null) return;
        Clock += deltaSeconds;
        if (liturgy is { Due: true } bell) RingTheBell(bell);
        Sweep();
        AdoptShields();
        if (Clock >= nextServerTick)
        {
            nextServerTick += ServerTick;
            TickHots();
            HealInZones();
        }
        TickZones();
        TickStars();
        foreach (var bot in bots) bot.Tick(this);
    }

    // What `actionId` takes off `target`, as a share of its max HP before shields soak it (for the flytext), and
    // whether it leaves the target at 0. Null when the run keeps no HP or the table has no number for the action.
    internal (float Shown, bool Kills)? TakeHit(SimCharacter target, uint actionId, DamageKind kind)
    {
        if (Table is not { } table || !Tracks(target) || target is not ISimPartyMember member) return null;
        if (!table.Hits.TryGetValue(actionId, out var hit))
        {
            if (unmapped.Add(actionId)) DiagnosticLog.Info($"[PartyHealth] No damage for action {actionId}: hit {member.Role} for nothing.");
            return null;
        }
        if (hit.LeavesAtOne)
        {
            var toOne = Math.Max(0f, target.Hp - OneHp(target));
            Lose(target, toOne, soakedAny: false);
            return (toOne, false);
        }
        var role = member.Role;
        var share = (role.IsTank() ? hit.Tank : hit.NonTank) / table.MaxHp(role);
        if (role.IsTank()) share *= 1f - hit.TankOwnMitigation;
        share *= Taken(target, kind);
        if (share <= 0f) return (0f, false);
        var soaked = Soak(target, share);
        var lost = share - soaked;
        if (lost >= target.Hp && HeldAtOneHp.Any(target.HasStatus)) lost = Math.Max(0f, target.Hp - OneHp(target));
        var kills = lost >= target.Hp;
        Lose(target, lost, soaked > 0f);
        if (kills && Plugin.Game is { GodMode: true })
            target.SetHp(1f, ShieldOf(target));
        return (share, kills);
    }

    // Heals `potency` of the caster's healing on `target`, with the target's healing buffs (a spell's caster raises its
    // potency itself, HealerKit.HealingDone). Returns the share of max HP it restored, overheal left out.
    public float Heal(SimCharacter? caster, SimCharacter target, float potency)
        => HealShare(caster, target, potency * PotencyShare(target) * HealerKit.HealingTaken(target));

    public float HealShare(SimCharacter? caster, SimCharacter target, float share)
    {
        if (!Tracks(target) || share <= 0f) return 0f;
        var healed = Math.Min(share, 1f - target.Hp);
        target.SetHp(target.Hp + healed, ShieldOf(target));
        if (caster != null)
            foreach (var bot in bots)
                if (ReferenceEquals(bot.Member, caster)) bot.Covered(target, healed);
        return healed;
    }

    public void HealToFull(SimCharacter? caster, SimCharacter target) => HealShare(caster, target, 1f);

    // One potency of the caster's healing on `target`, as a share of its max HP.
    public float PotencyShare(SimCharacter target)
        => Table is { } table && target is ISimPartyMember member ? table.PotencyShare(member.Role) : 0f;

    // `statusId` on `target` afresh, replacing the copy it holds and any it can't be stacked with.
    public SimStatus Grant(SimCharacter target, ushort statusId, float duration, int stacks = 0)
    {
        target.RemoveStatus(statusId);
        foreach (var other in HealerKit.CantStackWith(statusId)) target.RemoveStatus(other);
        return target.AddStatusParam(statusId, stacks, duration);
    }

    // A shield of `potency`; perStack re-arms it from the status's stacks as each breaks. None when the target holds a
    // larger barrier this one yields to.
    public SimStatus? Shield(SimCharacter target, ushort statusId, float duration, float potency, int stacks = 0, bool perStack = false)
    {
        var amount = potency * PotencyShare(target);
        if (HealerKit.YieldsToALarger.TryGetValue(statusId, out var larger) && ShieldLeft(target, larger) > amount) return null;
        var status = Grant(target, statusId, duration, stacks);
        if (!Tracks(target)) return status;
        wards[status] = new Ward(target, amount, perStack ? amount : 0f);
        Show(target);
        return status;
    }

    // A shield of a share of the target's max HP.
    public SimStatus ShieldShare(SimCharacter target, ushort statusId, float duration, float share)
    {
        var status = Grant(target, statusId, duration);
        if (Tracks(target)) wards[status] = new Ward(target, share, 0f);
        Show(target);
        return status;
    }

    // The banked shield `statusId` holds on `target`, as a share of its max HP.
    public float ShieldLeft(SimCharacter target, ushort statusId)
        => wards.Where(w => ReferenceEquals(w.Value.Owner, target) && w.Key.IsActive && w.Key.StatusId == statusId).Sum(w => w.Value.Left);

    public SimStatus Regen(SimCharacter? caster, SimCharacter target, ushort statusId, float duration, float potencyPerTick)
    {
        var status = Grant(target, statusId, duration);
        if (Tracks(target)) hots[status] = new Hot(target, caster, potencyPerTick);
        return status;
    }

    // `go` runs as `status` runs out on its own, its holder alive; Excogitation's also as its holder falls to half its
    // HP or below, at once if it already has, and Macrocosmos's is handed the share of max HP its holder lost under it.
    public void OnExpiry(SimStatus status, SimCharacter owner, Action<float> go, bool belowHalf = false)
    {
        if (!Tracks(owner)) return;
        if (belowHalf && owner.Hp <= 0.5f)
        {
            go(0f);
            status.Despawn();
            return;
        }
        blooms[status] = new Expiry(owner, go, belowHalf);
    }

    // Sets off `status`'s expiry effect now and takes the status off (Microcosmos, Horoscope's second press). The
    // press may have cleared the status in this frame already (JobActions.ClearStatuses), before its effects ran.
    public void Bloom(SimCharacter owner, ushort statusId)
    {
        foreach (var (status, bloom) in blooms.Where(b => ReferenceEquals(b.Value.Owner, owner) && b.Key.StatusId == statusId).ToList())
        {
            blooms.Remove(status);
            if (!owner.Dead) bloom.Go(bloom.Taken);
            owner.RemoveStatus(statusId);
        }
    }

    // A scholar's Recitation: its next Adloquium, Succor, Concitation, Indomitability or Excogitation heals as a
    // critical one. Kept here, since the press of each clears the status before its heal is worked out.
    public void Recite(SimCharacter scholar, float duration) => recitation[scholar] = Clock + duration;

    // Whether the scholar's Recitation is up, using it.
    public bool TakeRecitation(SimCharacter scholar) => recitation.Remove(scholar, out var until) && Clock <= until;

    public IEnumerable<SimCharacter> MembersAround(Vector3 point, float radius)
        => party.ActiveMembers().Where(m => Within(m, point, radius)).ToList();

    public IEnumerable<SimCharacter> Members => party.ActiveMembers();

    internal static bool Within(SimCharacter member, Vector3 point, float radius)
    {
        var dx = member.Position.X - point.X;
        var dz = member.Position.Z - point.Z;
        var reach = radius + member.HitboxRadius;
        return dx * dx + dz * dz <= reach * reach;
    }

    private bool Tracks(SimCharacter target) => Table != null && target.TracksHp && !target.Dead;

    private static float OneHp(SimCharacter target) => 1f / Math.Max(1u, target.Proxy?.MaxHealth ?? 100_000u);

    // What of a hit the healers' mitigation lets through. Everyone else's is in the table's numbers.
    private static float Taken(SimCharacter target, DamageKind kind)
    {
        var taken = 1f;
        foreach (var status in target.ActiveStatuses)
        {
            var id = status.StatusId;
            if (id == HallowedGround) return 0f;
            if (HealerKit.Mitigation.TryGetValue(id, out var healers)) taken *= Through(healers, kind);
        }
        return taken;
    }

    private static float Through(Mitigation m, DamageKind kind)
        => (1f - m.Damage) * (1f - kind switch { DamageKind.Magic => m.Magic, DamageKind.Physical => m.Physical, _ => 0f });

    private float Soak(SimCharacter target, float share)
    {
        var soaked = 0f;
        foreach (var (status, ward) in wards.Where(w => ReferenceEquals(w.Value.Owner, target) && w.Key.IsActive).ToList())
        {
            if (share - soaked <= 0f) break;
            var take = Math.Min(ward.Left, share - soaked);
            ward.Left -= take;
            soaked += take;
            if (ward.Left > 1e-6f) continue;
            if (ward.PerStack > 0f && status.Stacks > 1)
            {
                target.AddStatus(status.StatusId, 0f, -1);
                ward.Left = ward.PerStack;
                continue;
            }
            wards.Remove(status);
            status.Despawn();
        }
        return soaked;
    }

    private void Lose(SimCharacter target, float lost, bool soakedAny)
    {
        target.SetHp(target.Hp - lost, ShieldOf(target), show: soakedAny);
        if (lost <= 0f) return;
        foreach (var bot in bots) bot.Took(target, lost);
        foreach (var bloom in blooms.Where(b => ReferenceEquals(b.Value.Owner, target) && b.Key.IsActive))
            bloom.Value.Taken += lost;
        foreach (var (status, bloom) in blooms.Where(b => b.Value.BelowHalf && ReferenceEquals(b.Value.Owner, target) && b.Key.IsActive).ToList())
        {
            if (target.Hp > 0.5f || target.Hp <= 0f) continue;
            blooms.Remove(status);
            bloom.Go(bloom.Taken);
            status.Despawn();
        }
        if (liturgy is { } bell && ReferenceEquals(bell.Whm, target)) bell.Struck(Clock);
    }

    private float ShieldOf(SimCharacter target)
        => wards.Where(w => ReferenceEquals(w.Value.Owner, target) && w.Key.IsActive).Sum(w => w.Value.Left);

    private void Show(SimCharacter target)
    {
        if (target.TracksHp) target.SetHp(target.Hp, ShieldOf(target));
    }

    // Drops what ended, and sets off what ran out on its own.
    private void Sweep()
    {
        foreach (var status in wards.Keys.Where(s => !s.IsActive).ToList())
        {
            var owner = wards[status].Owner;
            wards.Remove(status);
            Show(owner);
        }
        foreach (var status in hots.Keys.Where(s => !s.IsActive).ToList()) hots.Remove(status);
        foreach (var (status, bloom) in blooms.Where(b => !b.Key.IsActive).ToList())
        {
            blooms.Remove(status);
            if (status.RemainingTime <= 0.001f && Tracks(bloom.Owner)) bloom.Go(bloom.Taken);
        }
    }

    // A shield its holder got some other way (a tank's own) holds what its status is worth.
    private void AdoptShields()
    {
        foreach (var member in party.ActiveMembers())
        {
            if (!member.TracksHp) continue;
            foreach (var status in member.ActiveStatuses)
            {
                if (wards.ContainsKey(status)) continue;
                var worth = ShieldWorth(member, status.StatusId);
                if (worth <= 0f) continue;
                wards[status] = new Ward(member, worth, 0f);
                Show(member);
            }
        }
    }

    private float ShieldWorth(SimCharacter member, ushort statusId)
    {
        if (HealerKit.Shields.TryGetValue(statusId, out var potency)) return potency * PotencyShare(member);
        if (!Mitigation.ByStatusId.TryGetValue(statusId, out var m) || !m.IsShield) return 0f;
        return m.ShieldHp + m.ShieldPotency * PotencyShare(member);
    }

    // A regen heals what it was cast for, whatever its caster's buffs have done since.
    private void TickHots()
    {
        foreach (var (status, hot) in hots.ToList())
            if (status.IsActive && Tracks(hot.Owner)) Heal(hot.Caster, hot.Owner, hot.Potency);
    }

    private sealed class Ward(SimCharacter owner, float left, float perStack)
    {
        public SimCharacter Owner { get; } = owner;
        public float Left { get; set; } = left;
        public float PerStack { get; } = perStack;
    }

    private sealed record Hot(SimCharacter Owner, SimCharacter? Caster, float Potency);

    private sealed class Expiry(SimCharacter owner, Action<float> go, bool belowHalf)
    {
        public SimCharacter Owner { get; } = owner;
        public Action<float> Go { get; } = go;
        public bool BelowHalf { get; } = belowHalf;
        public float Taken { get; set; }
    }
}
