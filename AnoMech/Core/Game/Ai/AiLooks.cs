using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Ai;

// For a strat that looks at its spots again and again, as a human or the fight moves what they are read from: sends each bot
// to its spot at once, and leaves alone one that is there or on its way.
public sealed class AiLooks(SimWorld world)
{
    private const float AMoveWorthMaking = 0.6f;
    private const float TheSameSpot = 0.05f;

    // worthMaking: how far off its spot a bot that stands still is sent there, less for a strat with little room to spare.
    public void Send(IAiMove spots, float worthMaking = AMoveWorthMaking)
    {
        foreach (var role in world.Party.Seats.Roles)
        {
            if (spots[(int)role] is not { } spot || !world.Party.IsBotDriven(role) || world.Party.Living(role) is not { } bot) continue;
            if (bot.MoveDestination is { } going ? Vector2.Distance(going.Flat(), spot) < TheSameSpot : Vector2.Distance(bot.Position.Flat(), spot) < worthMaking) continue;
            bot.MoveTo(spot.OnTheFloor(), AiManager.RunSpeed);
        }
    }
}
