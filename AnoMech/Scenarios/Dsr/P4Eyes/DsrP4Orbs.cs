using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P4Eyes.DsrP4Constants;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

// Hatebound's two yellow orbs and four blue ones. The first to touch one pops it, whatever their chain and however far it
// has grown; one still up a while after its last growth goes off on the whole party by itself.
public sealed class DsrP4Orbs(SimWorld world)
{
    // From the orb's middle to the player's, at any size. UNVERIFIED.
    public const float TouchDistance = 2.2f;
    private const float FadesAfterThePop = 0.3f;

    public sealed class Orb(bool yellow, Vector3 at)
    {
        public bool Yellow => yellow;
        public Vector3 At => at;
        public bool Spent { get; internal set; }
        internal SimEnemy? Enemy { get; set; }
    }

    private readonly List<Orb> orbs = [];

    public IReadOnlyList<Orb> All => orbs;

    public IEnumerable<Orb> Up(bool yellow) => orbs.Where(orb => orb.Yellow == yellow && !orb.Spent);

    internal void Appear()
    {
        foreach (var at in P4Geometry.YellowOrbs) Appear(new Orb(true, at), P4BNpcBaseId.YellowOrb, P4BNpcNameId.TheGildedPrice, HeadingToTheMiddle(at));
        foreach (var at in P4Geometry.BlueOrbs) Appear(new Orb(false, at), P4BNpcBaseId.BlueOrb, P4BNpcNameId.TheAzurePrice, at.Z > 0f ? MathF.PI : 0f);
    }

    private void Appear(Orb orb, uint bnpcBaseId, uint nameId, float facing)
    {
        orb.Enemy = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: new Placement(orb.At, facing)));
        orbs.Add(orb);
    }

    private static float HeadingToTheMiddle(Vector3 from) => MathF.Atan2(-from.X, -from.Z);

    // UNVERIFIED that this control takes the sheet's row, as other fights' orbs and heads that change size do.
    internal void Grow(bool yellow, float scale)
    {
        if (Natives.Data.ModelScaleRow(scale) is not { } row) return;
        foreach (var orb in Up(yellow)) orb.Enemy?.Activate(row);
    }

    internal void Tick()
    {
        foreach (var orb in orbs)
            if (!orb.Spent && world.Party.ActiveMembers().Any(member => Touches(orb, member.Position)))
            {
                orb.Spent = true;
                orb.Enemy?.Cast(orb.Yellow ? DsrP4Actions.FlareNova : DsrP4Actions.FlareStar);
                Fade(orb);
            }
    }

    // Each one still up hits everybody. UNVERIFIED for several at once.
    internal void GoOffByThemselves(bool yellow)
    {
        foreach (var orb in Up(yellow).ToList())
        {
            orb.Spent = true;
            orb.Enemy?.Cast(yellow ? DsrP4Actions.FlareNovaFailed : DsrP4Actions.FlareStarFailed);
            Fade(orb);
        }
    }

    public static bool Touches(Orb orb, Vector3 position)
        => Vector2.Distance(new Vector2(orb.At.X, orb.At.Z), new Vector2(position.X, position.Z)) <= TouchDistance;

    private void Fade(Orb orb) => world.Events.Add(FadesAfterThePop, () => orb.Enemy?.FadeOut());
}
