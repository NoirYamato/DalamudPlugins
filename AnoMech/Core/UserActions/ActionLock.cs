using System;

namespace AnoMech.Core.UserActions;

// The animation lock the server sends with each of the player's own actions: no other action goes off before it is over. No
// sheet holds it. The client starts one of half a second by itself at the press, and this takes its place.
internal static class ActionLock
{
    // From the end of a cast bar. The lock of a cast doesn't start before.
    public const float AfterCast = 0.1f;

    private const float Usual = 0.6f;
    public const float OfItem = Usual;

    public static float OfInstant(uint actionId) => LimitBreakLock.Seconds(actionId) ?? actionId switch
    {
        92 or 94 or 96 or 16478 => 0.8f,                        // Jump, Elusive Jump, Dragonfire Dive, High Jump
        16480 => 1.5f,                                          // Stardiver
        2262 => 0.8f,                                           // Shukuchi
        2259 or 2261 or 2263 => 0.35f,                          // Ten, Chi, Jin
        18805 or 18806 or 18807 => 0.35f,                       // the mudras after the first
        7493 => 0.8f,                                           // Hissatsu: Yaten
        24401 or 24402 or 24403 => 0.8f,                        // Hell's Ingress, Hell's Egress, Regress
        25753 => 1.15f,                                         // Primal Rend
        16146 => 0.7f,                                          // Gnashing Fang
        16147 => 0.5f,                                          // Savage Claw
        16150 => 0.77f,                                         // Wicked Talon
        25835 => 0.75f,                                         // Crimson Cyclone
        34684 => 0.8f,                                          // Smudge
        // UNVERIFIED: rarely pressed in a fight, so seen in no log.
        112 or 155 or 7419 or 7515 => 0.8f,                     // Repelling Shot, Aetherial Manipulation, Between the Lines, Displacement
        24295 => 0.7f,                                          // Icarus
        _ => Usual,
    };

    // What the action's ActionEffect carries. A cast's lock isn't in it (AfterCastBar) but for a limit break's: with no server to
    // wait for, a plugin that takes the player's latency out of each lock would read the 0.1s as latency and lengthen it.
    public static float InTheEffect(uint actionId, bool cast) => cast ? LimitBreakLock.Seconds(actionId) ?? 0f : OfInstant(actionId);

    // The lock to leave as a cast resolves. `running` is the one of an action queued behind the cast, which can go off first.
    public static float AfterCastBar(uint actionId, float running) => MathF.Max(running, LimitBreakLock.Seconds(actionId) ?? AfterCast);
}
