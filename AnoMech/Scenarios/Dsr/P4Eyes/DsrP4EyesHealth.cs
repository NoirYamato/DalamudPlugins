using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

// Both eyes' health in percent of their own. The party wears them down on a fixed clock; the rest is what hits on the
// chains do: one on a red player cuts the left eye, one on a blue player heals the right one. A red eye still up after the
// last dives, or a blue one that was healed, takes that much longer to fall.
public sealed class DsrP4EyesHealth
{
    public const float OrbCutsLeft = 4f;
    public const float DiveCutsLeft = 5f;
    public const float RaidwideCutsLeft = 0.5f;
    // UNVERIFIED for the yellow orbs: taken as the blue ones'.
    public const float OrbHealsRight = 30f;
    public const float DiveHealsRight = 10f;
    public const float RaidwideHealsRight = 0.1f;

    public const float RightBegins = 50f;

    // Once the dives are over the whole party works on the left eye while it is up, and nobody on the right one.
    public const float AllOnTheLeftFrom = 61.46f;
    public const float LeftWornEachSecond = 1.15f;
    public const float RightWornEachSecond = 1f;

    // Percent of the left eye gone by a time on the phase's clock, the chains' hits left out.
    private static readonly (float At, float Percent)[] LeftWorn =
    [
        (2.95f, 0f), (7.2f, 2.1f), (10.3f, 4.3f), (18.6f, 10.8f), (22.8f, 14f), (26f, 16.5f), (29.1f, 19.1f), (32.3f, 21.9f),
        (35.4f, 24f), (38.5f, 25.7f), (45f, 27.5f), (46.1f, 27.7f), (51.2f, 27.9f), (56f, 28.1f),
    ];

    private static readonly (float At, float Percent)[] RightUntilTheDivesEnd =
    [
        (2.95f, 50f), (7.2f, 48.1f), (10.3f, 46.3f), (18.6f, 41.5f), (22.8f, 39.4f), (26f, 37.6f), (29.1f, 35.8f), (32.3f, 33.7f),
        (35.4f, 31.8f), (38.5f, 29.5f), (44.7f, 23.3f), (49f, 19.2f), (52.1f, 16.1f), (55.3f, 13.5f), (58.4f, 10.3f), (61.5f, 7.5f),
    ];

    // Down 1.1 s after its Steep in Rage lands, or while it still casts it.
    private static readonly (float At, float Percent)[] RightWithSteepInRage =
        [.. RightUntilTheDivesEnd, (64.7f, 5.2f), (68.9f, 2f), (71.6f, 0.05f), (71.8f, -0.41f)];
    private static readonly (float At, float Percent)[] RightWithout = [.. RightUntilTheDivesEnd, (64.7f, 4.2f), (68.89f, 0f)];

    private readonly (float At, float Percent)[] rightTable;
    private float at;
    private float rightAt;
    private float cut;
    private float wornLate;
    private float healed;
    private float wornOff;

    public bool LeftUp { get; private set; } = true;
    public bool RightUp { get; private set; } = true;

    public float Left => LeftUp ? Math.Clamp(LeftNow, 0f, 100f) : 0f;
    public float Right => RightUp ? Math.Clamp(RightNow, 0f, 100f) : 0f;

    // `cutSoFar`: what the chains' hits before `startsAt` took from the left eye.
    public DsrP4EyesHealth(float startsAt, float cutSoFar, bool steepInRageLands)
    {
        rightTable = steepInRageLands ? RightWithSteepInRage : RightWithout;
        at = rightAt = startsAt;
        cut = cutSoFar;
        LeftUp = LeftNow > 0f;
    }

    private float LeftNow => 100f - Read(LeftWorn, at) - cut - wornLate;
    private float RightNow => Read(rightTable, rightAt) + healed - wornOff;

    // On to `time`. Returns whether either eye fell.
    public bool Tick(float time)
    {
        var passed = MathF.Max(0f, time - at);
        at = time;
        if (time >= AllOnTheLeftFrom && LeftUp)
        {
            wornLate += LeftWornEachSecond * passed;
        }
        else
        {
            if (rightAt >= rightTable[^1].At) wornOff += RightWornEachSecond * passed;
            rightAt += passed;
        }
        return Fell();
    }

    public void CutLeft(float percent) => cut += percent;

    public void HealRight(float percent) => healed += MathF.Min(percent, 100f - Right);

    private bool Fell()
    {
        var before = (LeftUp, RightUp);
        LeftUp = LeftUp && LeftNow > 0f;
        RightUp = RightUp && RightNow > 0f;
        return before != (LeftUp, RightUp);
    }

    private static float Read(IReadOnlyList<(float At, float Percent)> table, float time)
    {
        if (time <= table[0].At) return table[0].Percent;
        for (var i = 1; i < table.Count; i++)
            if (time < table[i].At)
            {
                var (from, to) = (table[i - 1], table[i]);
                return from.Percent + (to.Percent - from.Percent) * (time - from.At) / (to.At - from.At);
            }
        return table[^1].Percent;
    }
}
