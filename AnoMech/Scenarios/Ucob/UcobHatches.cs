using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob;

// Twintania's Generate: an oviform at her for each marked player, which sets off homing on its player a second after
// Generate's bar ends and hatches on the first player it reaches. Set off by one standing in a neurolink, it hatches
// round them; set off by one outside every neurolink, it hatches over the whole arena. UNVERIFIED: that one meeting
// another player than its own hatches on them.
public sealed class UcobHatches
{
    public const float MarkerAfter = 0.19f;
    public const float GenerateAfter = 0.28f;
    private const float HomesAfterGenerate = 1.1f;

    private sealed class Oviform(SimEnemy body, SimCharacter target)
    {
        public SimEnemy Body { get; } = body;
        public SimCharacter Target { get; set; } = target;
        public bool Homing { get; set; }
        public bool Spent { get; set; }
    }

    private readonly List<Oviform> oviforms = [];

    // Oviforms out and not yet hatched.
    public int Out => oviforms.Count(oviform => !oviform.Spent);

    public void Generate(SimWorld world, SimEnemy twintania, IReadOnlyList<SimCharacter> targets)
    {
        var living = targets.Where(target => target.IsAlive()).ToList();
        if (living.Count == 0) return;
        var batch = new List<Oviform>();
        foreach (var target in living)
        {
            var body = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.Oviform,
                NameId: BNpcNameId.Oviform,
                Level: UcobConstants.Level,
                Targetable: false,
                EnemyList: EnemyListMode.Never,
                Visibility: SpawnVisibility.Visible,
                Placement: new Placement(twintania.Position with { Y = 0f }, twintania.Rotation)));
            if (body is null) continue;
            var oviform = new Oviform(body, target);
            oviforms.Add(oviform);
            batch.Add(oviform);
        }
        world.Events.Add(MarkerAfter, () =>
        {
            foreach (var oviform in batch.Where(oviform => oviform.Target.IsAlive())) oviform.Target.AttachLockonVfx(LockonId.Hatch);
        });
        world.Events.Add(GenerateAfter, () =>
        {
            if (twintania.IsAlive()) twintania.Cast(Actions.Generate);
        });
        var homesAfter = GenerateAfter + (Natives.Data.Action(ActionId.Generate)?.CastSeconds ?? 3f) + HomesAfterGenerate;
        world.Events.Add(homesAfter, () =>
        {
            foreach (var oviform in batch.Where(oviform => !oviform.Spent))
            {
                oviform.Homing = true;
                Chase(world, oviform);
            }
        });
    }

    public void Tick(SimWorld world)
    {
        foreach (var oviform in oviforms.Where(oviform => oviform.Homing && !oviform.Spent))
        {
            if (!oviform.Target.IsAlive()) Chase(world, oviform);
            var setter = world.Party.ActiveMembers()
                .Where(member => member.IsAlive() && Distance(member.Position, oviform.Body.Position) <= Geometry.OviformSetOffWithin)
                .MinBy(member => Distance(member.Position, oviform.Body.Position));
            if (setter is null) continue;
            oviform.Spent = true;
            oviform.Body.StopMoving();
            if (setter.HasStatus(StatusId.Neurolink))
                oviform.Body.Cast(Actions.Hatch, setter);
            else
            {
                oviform.Body.CastFromHelper(Actions.DeepHatch);
                oviform.Body.FadeOut();
            }
        }
    }

    // As she leaves: the oviforms still out vanish unhatched. UNVERIFIED.
    public void FadeAll()
    {
        foreach (var oviform in oviforms.Where(oviform => !oviform.Spent))
        {
            oviform.Spent = true;
            oviform.Body.FadeOut();
        }
    }

    // On its player, or once its player is dead, on the nearest living one.
    private static void Chase(SimWorld world, Oviform oviform)
    {
        if (!oviform.Target.IsAlive()
            && world.Party.ActiveMembers().Where(member => member.IsAlive()).MinBy(member => Distance(member.Position, oviform.Body.Position)) is { } next)
            oviform.Target = next;
        if (oviform.Target.IsAlive()) oviform.Body.SetTarget(oviform.Target, follow: true, speed: Geometry.OviformSpeed);
    }

    private static float Distance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

    // Whoever a hatch catches outside a neurolink dies.
    public sealed class OutsideANeurolinkDies : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            foreach (var hit in hits.Where(hit => !hit.HasStatus(StatusId.Neurolink)))
                ctx.Kill(hit, "caught by a hatch outside a neurolink");
        }
    }
}
