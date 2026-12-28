using System;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions;

// The two levels an action can go by. The sim doesn't sync the player's level, so their buttons are those of `OfPlayer`; how
// strong a cooldown is follows the duty (`InDuty`), as the fight's own hits do.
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
