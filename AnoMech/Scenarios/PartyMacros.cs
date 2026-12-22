using System;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using Dalamud.Game.Text;

namespace AnoMech.Scenarios;

// The chat macros a strat's players press: calls to the party, and a player's echo to themselves.
internal static class PartyMacros
{
    // From the first of `callers` that a bot plays.
    public static void Call(SimWorld world, ReadOnlySpan<PartyRole> callers, string text)
    {
        foreach (var seat in callers)
        {
            if (world.Party.Get(seat) is not SimPartyNpc caller) continue;
            Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.Party, Name = caller.DisplayName, Message = text });
            return;
        }
    }

    public static void Echo(string text) => Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.Echo, Message = text });
}
