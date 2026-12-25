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

// Spinelash: both bosses slide along the wall after whoever is marked, who is then bound, and Grief's charge runs from there
// through the south wall, where it breaks a window and lets a minion in.
internal sealed class TfvSpinelash(TfvFight fight)
{
    private const float FirstBarBeforeTheMark = 2.74f;
    private const float SetsOffAfter = 0.35f, SlidesAt = 7.7f;
    private const float BindsAfter = 5.28f, BoundFor = 6f;
    private const float LineShowsAfter = 7.39f;
    public const float HitsAfter = 10.37f;
    private const float SlidesBackAfterTheHit = 1.3f, SlidesBackAt = 14f;
    private const float PosesInTheMiddleAfterTheHit = 1.09f, PosesOnTheWayBackAfterTheHit = 1.83f;
    // How long one push takes, whatever its length.
    private const float APushTakes = 0.5f;
    private const float WindowsApart = 14f;
    // UNVERIFIED: how near the pillar between two windows breaks both.
    private const float PillarHalfWidth = 1f;

    private readonly HashSet<int> broken = [];
    private readonly List<TfvMinion> minions = [];
    private (Func<float> To, float Speed)? slides;
    private float slidesOnAt;

    // Which windows are gone, counted from the west.
    public bool IsBroken(int window) => broken.Contains(window);

    public static float WindowAt(int window) => (window - 1) * WindowsApart;

    public void Play(int time, float mark)
    {
        SimCharacter? marked = null;
        fight.Bar(mark - FirstBarBeforeTheMark, () => fight.Grief, ActionId.SpinelashMark);
        fight.Clock.Add(mark, () =>
        {
            marked = fight.OnOrInsteadOf(fight.State.SpinelashOn[time]);
            marked?.AttachLockonVfx(LockonId.SpinelashTarget);
            fight.Grief?.AddStatus(StatusId.Form, statusParam: Forms.GriefSpinelash);
        });
        fight.Clock.Add(mark + SetsOffAfter, () =>
        {
            if (marked is not null) slides = (() => marked.Position.X, SlidesAt);
        });
        var line = 0f;
        fight.Clock.Add(mark + BindsAfter, () =>
        {
            line = marked?.Position.X ?? 0f;
            if (marked.IsAlive()) fight.Binds.Hold(marked!, BoundFor);
        });
        fight.Clock.Add(mark + LineShowsAfter, () =>
        {
            slides = null;
            // UNVERIFIED: that it names the marked player and not another.
            fight.Grief?.AttachLockonVfx(LockonId.LineStack, marked);
            fight.Grief?.Cast(ActionId.Spinelash);
        });
        fight.Clock.Add(mark + HitsAfter - TfvActions.Spinelash.ReleasesAfter(), () => fight.Grief?.CastFromHelper(TfvActions.Spinelash, at: TfvFight.FacingSouth(Geometry.Grief with { X = line })));
        fight.Clock.Add(mark + HitsAfter, () =>
        {
            fight.Grief?.RemoveStatus(StatusId.Form);
            Break(line);
        });
        fight.Clock.Add(mark + HitsAfter + SlidesBackAfterTheHit, () => slides = (() => 0f, SlidesBackAt));
        foreach (var (after, inTheMiddle) in ((float, bool)[])[(PosesInTheMiddleAfterTheHit, true), (PosesOnTheWayBackAfterTheHit, false)])
            fight.Clock.Add(mark + HitsAfter + after, () =>
            {
                if (MathF.Abs(line) < WindowsApart / 2f == inTheMiddle) fight.Grief?.Cast(ActionId.SpinelashPose, animationLock: 0f);
            });
    }

    // Windows broken before a run's later start, each with when; the minion the last of them let in may still be up.
    public void BrokenAlready(IEnumerable<(int Window, float At)> windows)
    {
        foreach (var (window, at) in windows)
        {
            broken.Add(window);
            fight.OnceTakenUp(() => fight.World.Map.AddEffect(MapEffect.WindowBreaks, (byte)(MapEffect.FirstWindow + window)));
            if (TfvMinion.IsUpAt(fight.Now, at)) fight.Clock.Add(fight.Now, () => minions.Add(new TfvMinion(fight, WindowAt(window), at)));
        }
    }

    // The client keeps the Eater on Grief by itself; the push moves the sim's own the same way.
    private IEnumerable<SimEnemy> Bosses => new[] { fight.Grief, fight.Eater }.OfType<SimEnemy>();

    // Pushed along rather than walked, since they face south all the while.
    private static void SlideOn(SimEnemy boss, float to, float speed)
    {
        var way = to - boss.Position.X;
        if (MathF.Abs(way) > 0.05f) boss.Push(MathF.CopySign(MathF.PI / 2f, way), MathF.Min(MathF.Abs(way), speed * APushTakes), APushTakes);
    }

    // The windows a line at `x` breaks, one or the two beside a pillar.
    private static List<int> WindowsAt(float x)
    {
        var pillars = (float[])[-WindowsApart / 2f, WindowsApart / 2f];
        for (var i = 0; i < pillars.Length; i++)
            if (MathF.Abs(x - pillars[i]) < PillarHalfWidth) return [i, i + 1];
        return [Math.Clamp((int)MathF.Round(x / WindowsApart) + 1, 0, 2)];
    }

    private void Break(float x)
    {
        var windows = WindowsAt(x);
        var gone = windows.Where(broken.Contains).ToList();
        foreach (var window in windows.Where(broken.Add))
        {
            fight.World.Map.AddEffect(MapEffect.WindowBreaks, (byte)(MapEffect.FirstWindow + window));
            minions.Add(new TfvMinion(fight, WindowAt(window), fight.Now));
        }
        // UNVERIFIED: what it does at a window that is already gone.
        if (gone.Count > 0) fight.Mistakes.Give([.. fight.Living.Select(seat => seat.Member)], "Spinelash went through a window that was already broken; take each one to a window of its own");
        else if (windows.Count > 1) fight.Mistakes.Tell([.. fight.Living.Select(seat => seat.Member)], "Spinelash hit the pillar between two windows and broke both");
    }

    public void Tick()
    {
        foreach (var minion in minions) minion.Tick();
        if (slides is not { } slide || fight.Now < slidesOnAt) return;
        slidesOnAt = fight.Now + APushTakes;
        foreach (var boss in Bosses) SlideOn(boss, slide.To(), slide.Speed);
    }
}
