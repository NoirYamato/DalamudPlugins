using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Hellish Earth: whoever stands farthest from Grief is dragged into a gaol, the others are drawn toward it, and five arcane
// fonts hold it shut. No damage is played: a font falls to whoever fights it from within reach.
internal sealed class TfvGaol(TfvFight fight)
{
    public const float SettlesAfter = 4.27f;
    private const float BindsAfter = 4.97f, BindsTheTaken = 3f, BindsTheRest = 1f;
    private const float DrawsAfter = 5.97f, HeldAfter = 6.5f, FliesAt = 26f, DrawnBy = 10f, DrawnAt = 15f;
    // UNVERIFIED: to a few tenths.
    private const float FontsComeAfter = 7.6f;
    private const float TormentAfter = 59.67f;
    // How long one player takes over a font; the healer has a party to keep up.
    private const float FontLasts = 15f, HealersShare = 0.5f;
    private const float MeleeReach = 5.5f, RangedReach = 27f;

    private static readonly Vector2 South = new(0f, 5f);
    public static readonly IReadOnlyList<Vector2> FontSpots = [new(-13f, -8f), new(13f, -8f), new(-13f, 5f), new(13f, 5f), South];

    private sealed class Font(SimEnemy enemy, Vector2 at)
    {
        public SimEnemy Enemy => enemy;
        public Vector2 At => at;
        public float Left { get; set; } = FontLasts;
    }

    private readonly List<Font> fonts = [];
    private readonly HashSet<SimCharacter> inside = [];
    private SimTether? tether;
    private bool shut;

    public SimCharacter? Taken { get; private set; }

    public bool IsShut => shut;

    public IReadOnlyList<Vector2> FontsUp => [.. fonts.Select(font => font.At)];

    public void Play(float bar)
    {
        fight.Bar(bar, fight.Grief, ActionId.HellishEarth);
        fight.Clock.Add(bar, () =>
        {
            if (fight.Grief is { } grief) tether = fight.World.TetherFarestPlayer(grief, TetherId.HellishEarth);
            foreach (var actionId in (uint[])[ActionId.HellishEarthPulls, ActionId.HellishEarthTakes])
                fight.Grief?.CastFromHelper(actionId, at: TfvFight.FacingSouth(Geometry.Gaol));
        });
        fight.Clock.Add(bar + SettlesAfter, () => Taken = tether?.B ?? fight.Tank);
        fight.Clock.Add(bar + BindsAfter, () =>
        {
            tether?.Despawn();
            foreach (var (_, member) in fight.Living) fight.Binds.Hold(member, member == Taken ? BindsTheTaken : BindsTheRest);
        });
        fight.Clock.Add(bar + DrawsAfter - TfvActions.HellishEarthPulls.ReleasesAfter(), () =>
        {
            foreach (var (_, member) in fight.Living)
                fight.Grief?.CastFromHelper(member == Taken ? TfvActions.HellishEarthTakes : TfvActions.HellishEarthPulls, member, at: TfvFight.FacingSouth(Geometry.Gaol));
        });
        fight.Clock.Add(bar + DrawsAfter, DrawEveryone);
        fight.Clock.Add(bar + HeldAfter, () =>
        {
            if (Taken.IsAlive()) Taken!.AddStatus(StatusId.HellishEarth);
        });
        fight.Clock.Add(bar + FontsComeAfter, () =>
        {
            foreach (var at in FontSpots)
                if (fight.World.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.ArcaneFont, NameId: BNpcNameId.ArcaneFont, Level: Level, Targetable: true,
                        Placement: TfvFight.FacingSouth(at))) is { } font) fonts.Add(new Font(font, at));
        });
        fight.Clock.Add(bar + TormentAfter, () =>
        {
            if (fonts.Count == 0) return;
            fight.HitEveryone(TfvActions.HellishTorment, Vector2.Zero);
            foreach (var font in fonts) font.Enemy.FadeOut();
            fonts.Clear();
            Open();
        });
    }

    private void DrawEveryone()
    {
        foreach (var (_, member) in fight.Living)
        {
            var from = member.Position.Flat();
            var way = Geometry.Gaol - from;
            var taken = member == Taken;
            if (way.Length() < 0.05f || !taken && EnemyActionContext.KnockbackImmunityStatuses.Any(member.HasStatus)) continue;
            var far = taken ? way.Length() : MathF.Min(DrawnBy, way.Length());
            var takes = far / (taken ? FliesAt : DrawnAt);
            member.Push(MathF.Atan2(way.X, way.Y), far, takes);
            if (!taken) continue;
            fight.Binds.HoldAt(member, Geometry.Gaol);
            fight.Clock.Add(fight.Now + takes, Shut);
        }
    }

    private void Shut()
    {
        if (!Taken.IsAlive()) return;
        shut = true;
        inside.Clear();
        foreach (var (_, member) in fight.Living.Where(seat => IsInside(seat.Member))) inside.Add(member);
    }

    private void Open()
    {
        shut = false;
        Taken?.RemoveStatus(StatusId.HellishEarth);
    }

    private static bool IsInside(SimCharacter member) => Vector2.Distance(member.Position.Flat(), Geometry.Gaol) <= Geometry.GaolRadius;

    // UNVERIFIED: that the wall kills whoever goes in through it, as it does whoever goes out.
    public void Tick(float delta)
    {
        if (!shut) return;
        foreach (var (_, member) in fight.Living.ToList())
        {
            if (member.ConfusedChaseHeld || IsInside(member) == inside.Contains(member)) continue;
            if (!inside.Remove(member)) inside.Add(member);
            fight.Grief?.CastFromHelper(TfvActions.LeavesTheGaol, member, at: TfvFight.FacingSouth(Geometry.Gaol));
        }
        Fight(delta);
    }

    private void Fight(float delta)
    {
        if (fonts.Count == 0) return;
        foreach (var (role, member) in fight.Living)
            if (member != Taken && FoughtBy(role, member.Position.Flat()) is { } font) font.Left -= delta * (role == PartyRole.RegenHealer ? HealersShare : 1f);
        foreach (var font in fonts.ToList())
        {
            font.Enemy.ShowHealth(Math.Max(0f, font.Left / FontLasts));
            if (font.Left > 0f) continue;
            font.Enemy.Defeat();
            fonts.Remove(font);
        }
        if (fonts.Count == 0) Open();
    }

    // The melee takes the nearest it reaches, the ranged the two on the melee's other side first, the healer the southern one.
    private Font? FoughtBy(PartyRole role, Vector2 from)
    {
        var reach = role == PartyRole.MeleeDpsA || role == PartyRole.MainTank ? MeleeReach : RangedReach;
        var inReach = fonts.Where(font => Vector2.Distance(font.At, from) <= reach);
        if (role is PartyRole.MeleeDpsA or PartyRole.MainTank) return inReach.OrderBy(font => Vector2.Distance(font.At, from)).FirstOrDefault();
        if (role == PartyRole.RegenHealer) return inReach.OrderBy(font => font.At != South).ThenByDescending(font => font.Left).FirstOrDefault();
        var melee = fight.World.Party.Living(PartyRole.MeleeDpsA)?.Position.X ?? Geometry.EastWall;
        return inReach.OrderBy(font => font.At == South).ThenBy(font => font.At.X * melee > 0f).ThenBy(font => font.At.Y).FirstOrDefault();
    }
}
