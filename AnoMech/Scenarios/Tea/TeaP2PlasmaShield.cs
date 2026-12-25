using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea;

// Cruise Chaser's Plasma Shield from Limit Cut: it stands P2Geometry.ShieldAhead ahead of his centre along the facing he
// had as Limit Cut's cast began and P2Geometry.ShieldRight to its right, turned as he was, and only its front takes
// damage, seen from its own centre. Its actor is a part of him, which the game keeps there itself, its name raised onto
// the shield; his own model (P2ModelState) lights it as it stands and until his Invincibility ends. No damage is played,
// so it is judged at one moment: with P2Rules.ShieldBreaksWith or more living players in front of it it breaks and he
// loses his Invincibility; with fewer it stands, and he loses his Invincibility and gains Damage Up, as the fight leaves
// him once an unbroken shield's time is up, and Whirlwind then kills everyone. UNVERIFIED: the count, which stands in for
// the party's damage, and what Whirlwind does with the shield standing.
public sealed class TeaP2PlasmaShield(SimWorld world)
{
    internal const string ThePlasmaShieldStood =
        "Cruise Chaser's Plasma Shield was not broken: only its front takes damage, where he faced as Limit Cut began, and while it stands Whirlwind kills everyone";

    // Cruise Chaser as Limit Cut's cast began.
    public Placement? LimitCutFacing { get; private set; }

    public SimEnemy? Shield { get; private set; }

    public bool Broke { get; private set; }

    public bool Stood { get; private set; }

    public void KeepTheFacing(Placement cruiseChaser) => LimitCutFacing = cruiseChaser;

    // Targetable and listed, with the sheet's Directional Invincibility.
    public void Raise(SimEnemy? cruiseChaser)
    {
        if (LimitCutFacing is not { } facing || Shield is not null) return;
        Shield = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P2BNpcBaseId.PlasmaShield,
            NameId: P2BNpcNameId.PlasmaShield,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.Visible,
            Placement: facing.MoveForward(P2Geometry.ShieldAhead).MoveRight(P2Geometry.ShieldRight),
            Statuses: [new SpawnStatus(P2StatusId.DirectionalInvincibility)],
            PartOf: cruiseChaser?.EntityId ?? 0));
        Shield?.SetVisibleInEnemyList(true);
        ShowOn(cruiseChaser, raised: true);
    }

    // The living players within its front's half-angle of its facing, seen from its centre; one on its centre faces no
    // side of it.
    public IReadOnlyList<SimCharacter> InFront()
    {
        if (Shield is not { } shield) return [];
        var from = shield.Placement();
        var ahead = new Vector2(MathF.Sin(from.Rotation), MathF.Cos(from.Rotation));
        var edge = MathF.Cos(P2Geometry.ShieldFrontHalfAngle);
        return world.Party.ActiveMembers().Where(member =>
        {
            var offset = new Vector2(member.Position.X - from.Position.X, member.Position.Z - from.Position.Z);
            var apart = offset.Length();
            return apart >= P2Geometry.ShieldCountsFrom && Vector2.Dot(offset / apart, ahead) >= edge;
        }).ToList();
    }

    // As Cruise Chaser's invincibility ends: the shield breaks, or stands.
    public void Judge(SimEnemy? cruiseChaser)
    {
        if (Shield is not { } shield || Broke || Stood) return;
        ShowOn(cruiseChaser, raised: false);
        if (InFront().Count >= P2Rules.ShieldBreaksWith)
        {
            Broke = true;
            shield.Defeat();
            cruiseChaser?.RemoveStatus(P2StatusId.Invincibility);
            return;
        }
        Stood = true;
        if (cruiseChaser is not { } chaser || !chaser.IsAlive()) return;
        chaser.RemoveStatus(P2StatusId.Invincibility);
        chaser.AddStatus(P2StatusId.DamageUp);
    }

    private static void ShowOn(SimEnemy? cruiseChaser, bool raised)
    {
        cruiseChaser?.SetModelState(raised ? P2ModelState.Shielded : P2ModelState.Standing);
        cruiseChaser?.SetAnimationState(P2AnimationState.ShieldSlot, raised ? P2AnimationState.On : P2AnimationState.Off);
    }
}
