using System.Linq;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions.Jobs;

// Reaper's Arcane Circle, whose Immortal Sacrifice opens Plentiful Harvest, and the Enshroud window on the gauge. Runs before
// JobActionHandler, which would end the Perfectio Occulta a Communio asks for.
internal sealed unsafe class ReaperStateHandler : IUserActionHandler
{
    private const uint ArcaneCircle = 24405, PlentifulHarvest = 24385, Enshroud = 24394, Communio = 24398;
    private const ushort ImmortalSacrifice = 2592, Enshrouded = 2593, EnhancedVoidReaping = 2590, EnhancedCrossReaping = 2591, PerfectioOcculta = 3859, PerfectioParata = 3860;
    private const float SacrificeSeconds = 30f, PerfectioSeconds = 30f, EnshroudSeconds = 30f;

    // A stack comes with each member's next action after the circle, the party's within about three seconds. Bloodsown Circle
    // holds Plentiful Harvest back for longer than that.
    private const float SacrificeDelay = 2f;

    private const uint BloodStalk = 24389, GrimSwathe = 24392, UnveiledGibbet = 24390, UnveiledGallows = 24391, Gluttony = 24393;
    private const uint Gibbet = 24382, Gallows = 24383, Guillotine = 24384, Soulsow = 24387;
    private const uint ExecutionersGibbet = 36970, ExecutionersGallows = 36971, ExecutionersGuillotine = 36972;
    private const ushort SoulReaver = 2587, Executioner = 3858;

    private float sacrificeIn;
    private GaugeTimer enshroud;

    public void OnScenarioStart()
    {
        sacrificeIn = 0f;
        enshroud.Stop();
    }

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action || PlayerJob.Current != JobId.Reaper) return;
        if (WastesTheReaver(actionId))
        {
            Plugin.Game?.Player?.RemoveStatus(SoulReaver);
            Plugin.Game?.Player?.RemoveStatus(Executioner);
        }
        switch (actionId)
        {
            case ArcaneCircle when ActionLevel.PlayerHas(PlentifulHarvest):
                sacrificeIn = SacrificeDelay;
                break;
            case PlentifulHarvest:
                Plugin.Game?.Player?.RemoveStatus(ImmortalSacrifice);
                break;
            case Enshroud:
                enshroud.Start(EnshroudSeconds);
                ShowEnshroud();
                break;
            case Communio:
                if (Plugin.Game?.Player is { } player && player.HasStatus(PerfectioOcculta))
                {
                    player.RemoveStatus(PerfectioOcculta);
                    player.AddStatus(PerfectioParata, PerfectioSeconds);
                }
                EndEnshroud();
                break;
        }
    }

    // Soul Reaver and Executioner end with any weaponskill or attack spell that isn't one of theirs, and are given afresh, neither
    // beside the other nor on top of what is left.
    private static bool WastesTheReaver(uint actionId) => actionId switch
    {
        Gibbet or Gallows or Guillotine or ExecutionersGibbet or ExecutionersGallows or ExecutionersGuillotine or Soulsow => false,
        BloodStalk or GrimSwathe or UnveiledGibbet or UnveiledGallows or Gluttony => true,
        _ => Natives.Data.Action(actionId)?.ActionCategory is 2 or 3,
    };

    private static void Sacrifice()
    {
        if (Plugin.Game is { Player: { Dead: false } player } game)
            player.AddStatus(ImmortalSacrifice, SacrificeSeconds, (ushort)game.World.Party.ActiveMembers().Count());
    }

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Reaper) return;
        if (sacrificeIn > 0f && (sacrificeIn -= deltaSeconds) <= 0f) Sacrifice();
        if (!enshroud.Running) return;
        var live = JobGaugeManager.Instance();
        if (enshroud.Ends(deltaSeconds) || live != null && live->Reaper.LemureShroud == 0) { EndEnshroud(); return; }
        if (live != null && enshroud.Drifted(live->Reaper.EnshroudedTimeRemaining)) ShowEnshroud();
    }

    private void ShowEnshroud()
    {
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) edit.Gauge->Reaper.EnshroudedTimeRemaining = enshroud.Ms;
    }

    // What is left of the Lemure and Void Shroud goes with it, and so does the next Reaping's bonus.
    private void EndEnshroud()
    {
        enshroud.Stop();
        Plugin.Game?.Player?.RemoveStatus(Enshrouded);
        Plugin.Game?.Player?.RemoveStatus(EnhancedVoidReaping);
        Plugin.Game?.Player?.RemoveStatus(EnhancedCrossReaping);
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        var g = &edit.Gauge->Reaper;
        (g->EnshroudedTimeRemaining, g->LemureShroud, g->VoidShroud) = (0, 0, 0);
    }
}
