using System;

namespace AnoMech.Core.UserActions;

// The animation lock of each limit break, the same on its every use. It starts as the cast bar ends (a tank's has none), and
// its user neither walks nor acts before it is over.
internal static class LimitBreakLock
{
    // Null for any other action.
    public static float? Seconds(uint actionId) => actionId switch
    {
        197 => 1.93f,                                               // tanks' 1
        198 or 199 or 4240 or 4241 or 17105 => 3.86f,               // tanks' 2 and 3
        200 or 201 => 3.86f,                                        // melees' 1 and 2
        202 or 4242 or 4243 or 7861 or 24858 or 34866 => 3.7f,      // melees' 3
        203 or 4238 or 4239 => 3.1f,                                // casters' 1, physical ranged 1 and 2
        204 => 5.1f,                                                // casters' 2
        4244 or 4245 or 17106 => 3.7f,                              // physical ranged 3
        205 or 4246 or 7862 or 34867 => 8.1f,                       // casters' 3
        206 => 2.1f,                                                // healers' 1
        207 => 5.13f,                                               // healers' 2
        208 or 4247 or 4248 or 24859 => 8.1f,                       // healers' 3
        _ => null,
    };

    // The server's 0x48 p3: the lock in tenths of a second, less one. UNVERIFIED for limit breaks 1 and 2 but the tanks'.
    public static uint InTheResolve(uint actionId) => Seconds(actionId) is { } seconds ? (uint)MathF.Floor(seconds * 10f + 0.01f) - 1 : 0;
}
