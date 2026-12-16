using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP3Actions;

namespace AnoMech.Scenarios.Tea;

// His busters between his mechanics. Chastening Heat is cast at his target and decided as its bar ends round where that
// target stands then, whatever Provoke follows: a tank buster shared by everyone within the sheet's 5 y of it
// (TeaTankShare), each tank in it left with Magic Vulnerability Up. Each Divine Spear goes at his target as it goes out,
// a cone from his spot: a non-tank in it dies, and so does a tank still carrying the Heat's vulnerability, short of an
// invulnerability. So the tank that took the Heat hands him over, or takes the spears under its invulnerability.
// UNVERIFIED: that a spear asks no cooldown of a tank, and that the Heat's vulnerability lands on everyone in it.
public sealed class TeaP3Busters(TeaP3AlexanderPrime fight)
{
    internal const string NonTankInChasteningHeat =
        "Took Chastening Heat without being a tank: it is a tank buster on Alexander Prime's target, hitting everyone within 5 y of it";
    internal const string ChasteningHeatWithoutMitigation =
        "Took Chastening Heat without enough mitigation: it needs a tank's cooldown";
    internal const string NonTankInDivineSpear =
        "Stood in Divine Spear without being a tank: each spear is a cone at Alexander Prime's target";
    internal const string DivineSpearOnAVulnerable =
        "Took Divine Spear with Chastening Heat's Magic Vulnerability Up: the tanks swap, or take them under an invulnerability";

    private readonly Dictionary<SimCharacter, float> heatVulnerableUntil = [];
    private readonly List<float> spearsToCome = [];

    public void ChasteningHeat(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(castAt, () =>
        {
            if (!fight.Played || fight.Alexander is not { Enemy: { } alexander, Target: { } target } || !alexander.IsAlive() || !target.IsAlive())
                return;
            alexander.Cast(Actions.ChasteningHeat, target);
            fight.World.Events.Add(Actions.ChasteningHeat.ResolvesAfter(), () => HeatLandsOn(target, file, line), file, line);
        }, file, line);

    // His swings wait out the whole set: each spear holds them until the next.
    public void DivineSpear(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        spearsToCome.Add(at);
        fight.At(at - P3Duration.RobotTurnsAheadOfACone, () =>
        {
            if (fight.Played && fight.Alexander.Target is { } target && target.IsAlive()) TeaP3AlexanderPrime.Turn(fight.Alexander, target.Position);
        }, file, line);
        fight.At(at, () =>
        {
            spearsToCome.Remove(at);
            fight.Presses.CatchUp();
            if (!fight.Played || fight.Alexander.Target is not { } target || !target.IsAlive()
                || fight.AlexandersCone.Fire(Actions.DivineSpear, target.Position) is not { } shot) return;
            fight.AutoAttacks.HisActionLands();
            if (spearsToCome.Count > 0) fight.AutoAttacks.HoldUntil(spearsToCome.Min());
            var verdicts = new Verdicts();
            foreach (var member in fight.World.Party.ActiveMembers().Where(member => shot.Covers(member.Position) && !TeaParty.Invulnerable(member)).ToList())
            {
                if (!TeaParty.OnATankSeat(member)) verdicts.Kill(member, P3ActionId.DivineSpear, NonTankInDivineSpear);
                else if (heatVulnerableUntil.GetValueOrDefault(member, float.NegativeInfinity) > at)
                    verdicts.Kill(member, P3ActionId.DivineSpear, DivineSpearOnAVulnerable);
            }
            fight.World.Events.Add(P3Duration.DivineSpearDeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);
    }

    // A later start's: the vulnerability a Heat before the part left on `member`.
    public void LeftFromAHeat(SimCharacter member, float secondsLeft)
    {
        if (!member.IsAlive() || secondsLeft <= 0f) return;
        member.AddStatus(P3StatusId.MagicVulnerabilityUp, secondsLeft);
        heatVulnerableUntil[member] = fight.World.Events.Elapsed + secondsLeft;
    }

    private void HeatLandsOn(SimCharacter target, string file, int line)
    {
        fight.Presses.CatchUp();
        if (!fight.Played) return;
        fight.AutoAttacks.HisActionLands(CastSpec.ActionEffectOffset);
        var verdicts = new Verdicts();
        var inIt = TeaTankShare.Judge(new TeaTankShareRule(P3ActionId.ChasteningHeat, SheetRange(P3ActionId.ChasteningHeat), Needs: 0,
            P3Rules.ChasteningHeatMitigation, NonTankInChasteningHeat, TooFew: null, ChasteningHeatWithoutMitigation),
            target.Position, fight.World.Party, verdicts);
        fight.World.Events.Add(P3Duration.ChasteningHeatDeathShowsAfter, verdicts.Deal, file, line);
        var lands = CastSpec.ActionEffectOffset + P3Duration.ChasteningHeatVulnerabilityLands;
        foreach (var member in inIt.Where(member => member.IsAlive() && TeaParty.OnATankSeat(member)))
        {
            heatVulnerableUntil[member] = fight.World.Events.Elapsed + lands + P3Duration.ChasteningHeatVulnerability;
            fight.World.Events.Add(lands, () =>
            {
                if (fight.Played && member.IsAlive()) member.AddStatus(P3StatusId.MagicVulnerabilityUp, P3Duration.ChasteningHeatVulnerability);
            }, file, line);
        }
    }

    private static float SheetRange(uint actionId) => Natives.Data.Action(actionId)?.EffectRange ?? 0f;
}
