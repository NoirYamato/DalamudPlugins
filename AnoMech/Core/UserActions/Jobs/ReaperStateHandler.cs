using System.Linq;
using AnoMech.Core.Native.Implementations;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions.Jobs;

// Reaper's Arcane Circle, whose Immortal Sacrifice opens Plentiful Harvest, and the Enshroud window on the gauge. Runs before
// JobActionHandler, which would end the Perfectio Occulta a Communio asks for.
internal sealed unsafe class ReaperStateHandler : IUserActionHandler
{
    private const uint ArcaneCircle = 24405, PlentifulHarvest = 24385, Enshroud = 24394, Communio = 24398;
    private const ushort ImmortalSacrifice = 2592, EnhancedVoidReaping = 2590, EnhancedCrossReaping = 2591, PerfectioOcculta = 3859, PerfectioParata = 3860;
    private const float SacrificeSeconds = 30f, PerfectioSeconds = 30f, EnshroudSeconds = 30f;

    // A stack comes with each member's next action after the circle, the party's within about three seconds. Bloodsown Circle
    // holds Plentiful Harvest back for longer than that.
    private const float SacrificeDelay = 2f;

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
        if (enshroud.Ends(deltaSeconds)) { EndEnshroud(); return; }
        var live = JobGaugeManager.Instance();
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
        Plugin.Game?.Player?.RemoveStatus(EnhancedVoidReaping);
        Plugin.Game?.Player?.RemoveStatus(EnhancedCrossReaping);
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        var g = &edit.Gauge->Reaper;
        (g->EnshroudedTimeRemaining, g->LemureShroud, g->VoidShroud) = (0, 0, 0);
    }
}
