using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaScenario;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

public sealed partial class UwuP4UltimaLpduAi
{
    private const float HealerPressAfterTheStun = 18.2f;
    private static readonly Vector2 MainTankUnderTheViscous = new(-0.125f, -1.2f);
    private static readonly Vector2 PartyUnderTheViscous = new(-0.125f, 0.3f);

    private Vector2?[] EveryoneInTheMiddle() => Ring(WaymarkFour, Spread);

    internal sealed record LimitBreakPress(float At, PartyRole Seat, Func<SimCharacter?> Aim, float GivingUpAfter);

    internal IReadOnlyList<LimitBreakPress> Presses()
    {
        var parts = state.Parts;
        var presses = new List<LimitBreakPress>();
        if (parts.Plays(UwuP4Part.BeyondLimits)) presses.AddRange(BeyondLimitsPresses(parts.Start(UwuP4Part.BeyondLimits)));
        if (parts.Plays(UwuP4Part.Suppression)) presses.Add(PressForTheSecondUltima(parts.Start(UwuP4Part.Suppression)));
        return presses;
    }

    private IEnumerable<LimitBreakPress> BeyondLimitsPresses(float s)
    {
        var f = s + FreefireAfterStart;
        return
        [
            new(f + CasterPress, state.TakesIfritsLight, () => null, f + BitsCast + SelfDetonateDecides - MeteorLandsAfter),
            new(f + HealerPressAfterTheStun, state.TakesGarudasLight, () => null, f + BlightAt + DoomLasts),
            new(f + MeleePress, state.TakesTitansLight, () => state.Lahabrea, f + DarkIVAt + DarkIVDecides - MeleeLimitBreakLandsAfter),
            new(f + TankPress, state.TankLimitBreak, () => null, f + UltimaCast + UltimaDecides),
        ];
    }

    private IEnumerable<Beat> BeyondLimitsBeats(float s)
    {
        var f = s + FreefireAfterStart;
        return
        [
            new(f + 85f, ActiveOne),
            new(f + 100.6f, StackUnderTheViscous),
            new(f + 105.6f, ActiveOne),
        ];
    }

    private Vector2?[] StackUnderTheViscous()
    {
        var spots = Ring(PartyUnderTheViscous, Spread);
        spots[(int)PartyRole.MainTank] = MainTankUnderTheViscous;
        return spots;
    }

    private void PressAt(LimitBreakPress press) =>
        world.Events.Add(press.At, () => Press(press.Seat, press.Aim(), press.GivingUpAfter));

    private void Press(PartyRole seat, SimCharacter? aim, float givingUpAfter)
    {
        if (state.LimitBreaks is not { } limitBreaks || world.Party.Get(seat) is not { } member || !member.IsAlive()) return;
        var job = JobOf(member, seat);
        var fits = Fits(seat, job);
        if (fits && member is SimPlayer && (state.PlayerPressesItsOwnLimitBreaks || !world.Party.IsBotDriven(member))) return;
        limitBreaks.Press(seat, fits ? job : BotJob(seat), aim, givingUpAfter);
    }

    private static uint JobOf(SimCharacter member, PartyRole seat) => member switch
    {
        SimPartyNpc bot => bot.ClassJob,
        SimPlayer => Natives.BattleCharas.LocalPlayer.ClassJob,
        _ => BotJob(seat),
    };

    private static uint BotJob(PartyRole seat) => PartyPresets.Standard[(int)seat].ClassJob;

    private static bool Fits(PartyRole seat, uint job) =>
        TopP6LimitBreaks.KindOf(job) == TopP6LimitBreaks.KindOf(seat) && LimitBreakHandler.ActionId(job, TopP6LimitBreaks.Bars) != 0;
}
