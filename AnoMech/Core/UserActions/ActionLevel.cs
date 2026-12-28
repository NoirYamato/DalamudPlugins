using System;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions;

// The level an action goes by. The zone load syncs the player down to the duty's (LevelSync), so `OfPlayer` is already the lower
// of the two. A bot's or another player's is the duty's (`InDuty`).
internal static class ActionLevel
{
    private const int Cap = 100;

    public static int OfPlayer => Plugin.ObjectTable.LocalPlayer?.Level ?? Cap;

    public static int InDuty(SimCharacter caster)
    {
        var duty = Plugin.Game is { } game ? Natives.Data.DutyLevel(game.World.Map.TerritoryId) ?? Cap : Cap;
        return caster is SimPlayer ? Math.Min(duty, OfPlayer) : duty;
    }

    public static bool PlayerHas(uint actionId) => OfPlayer >= (Natives.Data.Action(actionId)?.ClassJobLevel ?? 0);
}
