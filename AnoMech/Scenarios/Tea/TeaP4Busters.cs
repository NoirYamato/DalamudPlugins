using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP4Actions;

namespace AnoMech.Scenarios.Tea;

// His busters after each Fate Calibration. Ordained Capital Punishment's bar is cast at nobody, and each of its three hits
// goes round his target as it goes out, so a Provoke inside the set moves the hits still to come; each is a tank share
// (TeaTankShare) that a tank may take alone. Ordained Punishment is cast at his target and stays on it whatever Provoke
// follows: as its bar ends a target already carrying Physical Vulnerability Up dies, as does everyone else within the
// sheet's 5 y of it, and P4Duration.PunishmentVulnerabilityLands after it hits
// the target takes the debuff. An invulnerable member is spared both kills and still takes it. UNVERIFIED: that
// Punishment kills a tank beside its target.
public sealed class TeaP4Busters(TeaP4PerfectAlexander fight)
{
    internal const string NonTankInCapitalPunishment =
        "Took Ordained Capital Punishment without being a tank: its hits are the two tanks' to share";
    internal const string CapitalPunishmentWithoutMitigation =
        "Shared Ordained Capital Punishment without a cooldown: each tank needs its own mitigation for it";
    internal const string InOrdainedPunishment =
        "Stood within 5 y of Ordained Punishment's target: it hits everyone near its target";
    internal const string PunishmentOnAVulnerableTarget =
        "Took Ordained Punishment with Physical Vulnerability Up: the tanks swap after each set";

    // Each hit's due time on the run's clock until it is settled, by its own line or by Punishment's.
    private readonly List<float> hitsToCome = [];

    // The bar and its three hits are added as this is called, each on its own time: a hit added from the bar's event
    // would come up to a frame late, after a Punishment line of the same moment.
    public void CapitalPunishment(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        fight.At(castAt, () =>
        {
            if (!fight.Played || fight.Alexander.Enemy is not { } alexander || !alexander.IsAlive()) return;
            fight.AutoAttacks.HoldUntilPunishment();
            alexander.Cast(Actions.CapitalPunishment);
        }, file, line);
        var abilityAt = castAt + SheetCast(P4ActionId.CapitalPunishment);
        foreach (var after in P4Duration.CapitalPunishmentHits)
        {
            var due = abilityAt + after;
            hitsToCome.Add(due);
            fight.At(due, () => Hit(due), file, line);
        }
    }

    // As its line fires it first settles every hit due within SameMoment of it, so a target such a hit kills is not cast at.
    public void Punishment(float castAt, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(castAt, () =>
        {
            foreach (var due in hitsToCome.Where(due => due <= castAt + P4Duration.SameMoment).Order().ToList()) Hit(due);
            if (!fight.Played || fight.Alexander is not { Enemy: { } alexander, Target: { } target } || !alexander.IsAlive() || !target.IsAlive())
                return;
            alexander.Cast(Actions.Punishment, target);
            fight.World.Events.Add(Actions.Punishment.ResolvesAfter(), () => PunishmentLandsOn(target, file, line), file, line);
        }, file, line);

    // A later start's: the debuff a Punishment that landed before the part left on `member`.
    public void LeftFromPunishment(SimCharacter member, float secondsLeft)
    {
        if (member.IsAlive()) member.AddStatus(TeaPlaintIds.PhysicalVulnerabilityUp, secondsLeft);
    }

    // A later start's: the debuff left on `member` by a Punishment whose bar began `secondsAgo`.
    public void LeftFromAPunishmentCast(SimCharacter member, float secondsAgo)
        => LeftFromPunishment(member, PunishmentVulnerabilityRunsOutAfterItsBar() - secondsAgo);

    public static float PunishmentVulnerabilityRunsOutAfterItsBar()
        => Actions.Punishment.ResolvesAfter() + CastSpec.ActionEffectOffset + P4Duration.PunishmentVulnerabilityLands + P4Duration.PunishmentVulnerability;

    private void Hit(float due)
    {
        if (!hitsToCome.Remove(due)) return;
        fight.Presses.CatchUp();
        if (!fight.Played || fight.Alexander.Target is not { } target || !target.IsAlive()) return;
        fight.CastFromHelper(Actions.CapitalPunishmentHit, target, target.Placement());
        var verdicts = new Verdicts();
        TeaTankShare.Judge(new TeaTankShareRule(P4ActionId.CapitalPunishmentHit, SheetRange(P4ActionId.CapitalPunishmentHit),
            Needs: 0, P4Rules.CapitalPunishmentMitigation, NonTankInCapitalPunishment, TooFew: null, CapitalPunishmentWithoutMitigation),
            target.Position, fight.World.Party, verdicts);
        verdicts.Deal();
    }

    private void PunishmentLandsOn(SimCharacter target, string file, int line)
    {
        fight.Presses.CatchUp();
        if (!fight.Played) return;
        fight.AutoAttacks.PunishmentLanded();
        if (!target.IsAlive()) return;
        var verdicts = new Verdicts();
        if (target.HasStatus(TeaPlaintIds.PhysicalVulnerabilityUp) && !TeaParty.Invulnerable(target))
            verdicts.Kill(target, P4ActionId.Punishment, PunishmentOnAVulnerableTarget);
        var reach = SheetRange(P4ActionId.Punishment);
        foreach (var member in fight.World.Party.ActiveMembers())
            if (member != target && member.IsAlive() && !TeaParty.Invulnerable(member) && TeaParty.Apart(member.Position, target.Position) <= reach)
                verdicts.Kill(member, P4ActionId.Punishment, InOrdainedPunishment);
        verdicts.Deal();
        fight.World.Events.Add(CastSpec.ActionEffectOffset + P4Duration.PunishmentVulnerabilityLands, () =>
        {
            if (fight.Played && target.IsAlive()) target.AddStatus(TeaPlaintIds.PhysicalVulnerabilityUp, P4Duration.PunishmentVulnerability);
        }, file, line);
    }

    private static float SheetCast(uint actionId) => Natives.Data.Action(actionId)?.CastSeconds ?? 0f;

    private static float SheetRange(uint actionId) => Natives.Data.Action(actionId)?.EffectRange ?? 0f;
}
