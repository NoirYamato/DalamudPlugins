using System.Runtime.CompilerServices;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP4Actions;

namespace AnoMech.Scenarios.Tea;

public enum TeaP4Order { Motion, Stillness }

// Ordained Motion and Stillness as each resolves: the player's own seat is judged, never a bot, which is taken to keep
// every order. Motion is kept by moving or casting, Stillness by doing nothing at all, as the engine samples them at the
// end of each frame: movement input, any action pressed that frame, a jump and a forced move's hold are moving, a cast
// counts under both orders and an auto-attack only against Stillness. The resolve reads the frame before its own, since
// the scheduler's events run before the sample. UNVERIFIED: which frame the game reads. A turn alone is not moving, so it
// keeps Stillness, a pick: a player seen turning in place and doing nothing else failed it. A broken order kills, no
// invulnerability sparing it; a kept one only shows.
public sealed class TeaP4Ordained(TeaP4PerfectAlexander fight)
{
    internal const string StoodStillUnderMotion =
        "Stood still as Ordained Motion took effect: everyone must be moving, or casting, as it resolves";
    internal const string MovedUnderStillness =
        "Moved, cast or attacked as Ordained Stillness took effect: everyone must be doing nothing at all as it resolves";

    // The bots stop attacking this long before Stillness resolves, and for a moment past it.
    private const float BotsHoldStillFor = 1.5f, AndPastItFor = 0.3f;

    public void Resolve(float resolvesAt, TeaP4Order order, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (order == TeaP4Order.Stillness)
            fight.At(resolvesAt - BotsHoldStillFor, () => fight.World.BotAttacks.HoldFire(BotsHoldStillFor + AndPastItFor), file, line);
        fight.At(resolvesAt, () =>
        {
            fight.Presses.CatchUp();
            if (!fight.Played || fight.World.Party.Player is not { } player || !player.IsAlive()) return;
            var kept = order == TeaP4Order.Motion ? player.IsMoving || player.Proxy.IsCasting : !player.IsActing;
            if (kept)
            {
                fight.CastFromHelper(order == TeaP4Order.Motion ? Actions.OrdainedMotionKept : Actions.OrdainedStillnessKept, player);
                return;
            }
            var failed = order == TeaP4Order.Motion ? Actions.OrdainedMotionFailed : Actions.OrdainedStillnessFailed;
            fight.CastFromHelper(failed, player);
            var verdicts = new Verdicts();
            verdicts.Kill(player, failed.ActionId, order == TeaP4Order.Motion ? StoodStillUnderMotion : MovedUnderStillness);
            verdicts.Deal();
        }, file, line);
    }
}
