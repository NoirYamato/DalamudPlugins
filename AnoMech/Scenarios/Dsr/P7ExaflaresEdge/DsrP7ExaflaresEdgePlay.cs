using System;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

// One Exaflare's Edge and the sword that comes with each of Thordan's Edges, played from the moment his bar starts. His
// facing then is the one the whole mechanic keeps, so everything is laid out from it at once.
internal static class DsrP7ExaflaresEdgePlay
{
    public const float SwordGlowsAfter = 0.94f;
    public const float FirstBlastsAfter = 0.02f;
    public const float SwordAfter = 7.13f;
    public static readonly float[] WavesAfter = [8.80f, 10.67f, 12.54f, 14.41f, 16.29f];

    private const float GlowEndsBeforeTheSword = 0.04f;

    public static void Play(SimWorld world, SimEnemy? thordan, DsrP7ExaflaresEdgeState state)
    {
        if (thordan is null) return;
        var exaflares = state.ExaflaresFacing(thordan.Rotation);
        thordan.Cast(ActionId.ExaflaresEdge, animationLock: 4.1f);
        world.Events.Add(FirstBlastsAfter, () =>
        {
            foreach (var exaflare in exaflares) thordan.CastFromHelper(Actions.ExaflaresEdgeHit, at: exaflare.Start);
        });
        Sword(world, thordan, state.FlamesOfAscalon, SwordAfter);
        for (var wave = 0; wave < WavesAfter.Length; wave++)
        {
            var step = wave;
            world.Events.Add(WavesAfter[wave], () =>
            {
                foreach (var line in exaflares.SelectMany(e => e.Lines).Where(l => l.Steps.Count > step))
                    thordan.CastFromHelper(Actions.ExaflaresEdgeFollowUp, at: new Placement(line.Steps[step], line.Rotation));
            });
        }
    }

    // Red is Flames of Ascalon, blue Ice.
    public static void Sword(SimWorld world, SimEnemy thordan, bool flames, float landsAfter)
    {
        world.Events.Add(SwordGlowsAfter, () => thordan.AddStatus(StatusId.AscalonGlow,
            statusParam: flames ? StatusId.FlamesOfAscalonGlow : StatusId.IceOfAscalonGlow));
        world.Events.Add(MathF.Max(0f, landsAfter - GlowEndsBeforeTheSword), () => thordan.RemoveStatus(StatusId.AscalonGlow));
        world.Events.Add(landsAfter, () => thordan.CastFromHelper(flames ? Actions.FlamesOfAscalon : Actions.IceOfAscalon));
    }
}
