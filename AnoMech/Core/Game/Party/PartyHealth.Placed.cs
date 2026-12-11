using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Party;

// What a healer leaves somewhere rather than on someone: a sage's Kardion, an astrologian's Earthly Star, a white
// mage's Liturgy of the Bell. Each stands where its healer stood as they pressed it.
public sealed partial class PartyHealth
{
    public const ushort LiturgyStatus = 2709;
    private const float StarGrows = 10f, StarGoesOff = 20f, StarReach = 20f, BellReach = 20f, BellRingsEvery = 1f;

    private readonly Dictionary<SimCharacter, SimCharacter> kardion = [];
    private readonly List<Star> stars = [];
    private readonly List<Zone> zones = [];
    private Bell? liturgy;

    // A healer's ground effect (Asylum, Sacred Soil): each member inside carries `statusId` while it stands, and is
    // healed `potencyPerTick` on each server tick. One per caster and status: a second press moves it.
    public void PlaceZone(SimCharacter caster, float radius, float duration, float potencyPerTick, ushort statusId)
    {
        zones.RemoveAll(z => ReferenceEquals(z.Caster, caster) && z.StatusId == statusId);
        zones.Add(new Zone(caster, caster.Position, radius, Clock + duration, potencyPerTick, statusId));
        TickZones();
    }

    // Hands what is left of `from`'s shield `statusId` to each of `to` (Deployment Tactics), as much HP each, for the
    // time it has left.
    public void SpreadShield(SimCharacter from, ushort statusId, IEnumerable<SimCharacter> to)
    {
        if (!Tracks(from) || from.ActiveStatuses.FirstOrDefault(s => s.StatusId == statusId) is not { } source) return;
        var share = PotencyShare(from);
        if (share <= 0f) return;
        var potency = ShieldLeft(from, statusId) / share;
        if (potency <= 0f) return;
        foreach (var member in to)
        {
            if (ReferenceEquals(member, from)) continue;
            var status = Grant(member, statusId, source.RemainingTime);
            if (!Tracks(member)) continue;
            wards[status] = new Ward(member, potency * PotencyShare(member), 0f);
            Show(member);
        }
    }

    public void SetKardion(SimCharacter sage, SimCharacter target) => kardion[sage] = target;

    public SimCharacter? KardionOf(SimCharacter sage) => kardion.GetValueOrDefault(sage);

    public void PlaceStar(SimCharacter caster)
    {
        stars.RemoveAll(s => ReferenceEquals(s.Caster, caster));
        stars.Add(new Star(caster, caster.Position, Clock));
    }

    public void DetonateStar(SimCharacter caster)
    {
        if (stars.FirstOrDefault(s => ReferenceEquals(s.Caster, caster)) is { } star) Detonate(star);
    }

    private void TickZones()
    {
        zones.RemoveAll(z => Clock >= z.EndsAt);
        foreach (var statusId in zones.Select(z => z.StatusId).Distinct().ToList())
        {
            var mine = zones.Where(z => z.StatusId == statusId).ToList();
            foreach (var member in party.ActiveMembers())
            {
                var inside = mine.Where(z => Within(member, z.At, z.Radius)).Select(z => z.EndsAt).DefaultIfEmpty(0f).Max();
                var holds = member.HasStatus(statusId);
                if (inside > 0f && !holds) Grant(member, statusId, inside - Clock);
                else if (inside <= 0f && holds) member.RemoveStatus(statusId);
            }
        }
    }

    private void HealInZones()
    {
        foreach (var zone in zones)
            foreach (var member in MembersAround(zone.At, zone.Radius)) Heal(zone.Caster, member, zone.Potency);
    }

    private void TickStars()
    {
        foreach (var star in stars.Where(s => Clock - s.PlacedAt >= StarGoesOff).ToList()) Detonate(star);
    }

    private void Detonate(Star star)
    {
        stars.Remove(star);
        var potency = Clock - star.PlacedAt >= StarGrows ? 720f : 540f;
        foreach (var member in MembersAround(star.At, StarReach)) Heal(star.Caster, member, potency);
    }

    public void HangTheBell(SimCharacter whm, float duration, int stacks)
    {
        var status = Grant(whm, LiturgyStatus, duration, stacks);
        var bell = new Bell(whm, whm.Position, status);
        liturgy = bell;
        OnExpiry(status, whm, _ => RingOut(bell, 200f * status.Stacks));
    }

    // The bell's second press: what is left of it goes off at once.
    public void RingOut(SimCharacter whm)
    {
        if (liturgy is not { } bell || !ReferenceEquals(bell.Whm, whm) || !bell.Status.IsActive) return;
        var potency = 200f * bell.Status.Stacks;
        blooms.Remove(bell.Status);
        bell.Status.Despawn();
        RingOut(bell, potency);
    }

    private void RingOut(Bell bell, float potency)
    {
        if (ReferenceEquals(liturgy, bell)) liturgy = null;
        foreach (var member in MembersAround(bell.At, BellReach)) Heal(bell.Whm, member, potency);
    }

    private void RingTheBell(Bell bell)
    {
        if (!bell.Status.IsActive || Clock < bell.NextAt) return;
        bell.NextAt = Clock + BellRingsEvery;
        foreach (var member in MembersAround(bell.At, BellReach)) Heal(bell.Whm, member, 400f);
        bell.Whm.AddStatus(LiturgyStatus, 0f, -1);
    }

    private sealed record Zone(SimCharacter Caster, Vector3 At, float Radius, float EndsAt, float Potency, ushort StatusId);

    private sealed record Star(SimCharacter Caster, Vector3 At, float PlacedAt);

    private sealed class Bell(SimCharacter whm, Vector3 at, SimStatus status)
    {
        public SimCharacter Whm { get; } = whm;
        public Vector3 At { get; } = at;
        public SimStatus Status { get; } = status;
        public float NextAt { get; set; }
    }
}
