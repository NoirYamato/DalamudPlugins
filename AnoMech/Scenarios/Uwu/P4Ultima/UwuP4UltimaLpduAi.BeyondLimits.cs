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

    private void PressTheLimitBreaks(float s)
    {
        var f = s + FreefireAfterStart;
        PressAt(f + CasterPress, state.TakesIfritsLight, () => null, f + BitsCast + SelfDetonateDecides - MeteorLandsAfter);
        PressAt(f + HealerPressAfterTheStun, state.TakesGarudasLight, () => null, f + BlightAt + DoomLasts);
        PressAt(f + MeleePress, state.TakesTitansLight, () => state.Lahabrea, f + DarkIVAt + DarkIVDecides - MeleeLimitBreakLandsAfter);
        PressAt(f + TankPress, state.TankLimitBreak, () => null, f + UltimaCast + UltimaDecides);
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

    private void PressAt(float at, PartyRole seat, Func<SimCharacter?> aim, float givingUpAfter) =>
        world.Events.Add(at, () => Press(seat, aim(), givingUpAfter));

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
