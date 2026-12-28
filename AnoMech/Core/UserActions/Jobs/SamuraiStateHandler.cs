using System;
using System.Numerics;
using AnoMech.Core.Native.Implementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.UserActions.Jobs;

// Samurai's Sen (Setsu/Getsu/Ka bitfield), the Kaeshi: Namikiri window and Meikyo Shisui — the state a plain ResourceGauge
// can't hold. Sen count drives the Iaijutsu button (1→Higanbana, 2→Tenka Goken, 3→Midare Setsugekka) via
// GetAdjustedActionId. Kaeshi and its timer are Namikiri's alone: which Tsubame-gaeshi an iaijutsu leaves is a status of its
// own, in the JobActions data table with Kenki and Meditation.
//
// This is the reference example for a per-job state handler: gate on job, switch on the executed
// action id, write the gauge struct through a JobGaugeEdit, and combo-gate anything the sheet marks a combo
// bonus (read PRE-advance combo via PlayerCombo — so state handlers run before ActionEffectHandler).
internal sealed unsafe class SamuraiStateHandler : IUserActionHandler
{
    private const ushort MeikyoShisui = 1233, Fugetsu = 1298, Fuka = 1299;
    private const float BuffSeconds = 40f, NamikiriSeconds = 30f;
    private const int KenkiPerSen = 10, MaxKenki = 100;

    private GaugeTimer namikiri;

    public void OnScenarioStart() => namikiri.Stop();

    // Under Meikyo Shisui the steps after the first count as following their combo, whatever came before.
    public static bool MeikyoMeetsCombo(uint actionId)
        => IsComboStep(actionId) && PlayerJob.Current == JobId.Samurai && Plugin.Game?.Player?.HasStatus(MeikyoShisui) == true;

    // Jinpu, Shifu, Yukikaze, Gekko, Kasha, Mangetsu, Oka
    private static bool IsComboStep(uint actionId) => actionId is 7478 or 7479 or 7480 or 7481 or 7482 or 7484 or 7485;

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action) return;
        if (PlayerJob.Current != JobId.Samurai) return;
        WriteGauge(actionId);
        if (MeikyoMeetsCombo(actionId)) SpendMeikyo(actionId);
    }

    private void WriteGauge(uint actionId)
    {
        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;
        var g = &jgm->Samurai;

        switch (actionId)
        {
            // Sen generators — only on a valid combo finisher (off-combo grants no Sen):
            case 7480 when Combo(actionId): g->SenFlags |= SenFlags.Setsu; break;   // Yukikaze
            case 7481 when Combo(actionId): g->SenFlags |= SenFlags.Getsu; break;   // Gekko
            case 7482 when Combo(actionId): g->SenFlags |= SenFlags.Ka;    break;   // Kasha
            case 7484 when Combo(actionId): g->SenFlags |= SenFlags.Getsu; break;   // Mangetsu (AoE)
            case 7485 when Combo(actionId): g->SenFlags |= SenFlags.Ka;    break;   // Oka (AoE)
            // Higanbana, Tenka Goken, Midare Setsugekka and the Tendo two spend all Sen; Hagakure turns it into Kenki.
            case 7489 or 7488 or 7487 or 36965 or 36966: g->SenFlags = SenFlags.None; break;
            case 7495:
                g->Kenki = (byte)Math.Min(g->Kenki + KenkiPerSen * BitOperations.PopCount((uint)g->SenFlags), MaxKenki);
                g->SenFlags = SenFlags.None;
                break;
            case 25781:   // Ogi Namikiri
                namikiri.Start(NamikiriSeconds);
                g->Kaeshi = KaeshiAction.Namikiri;
                *NamikiriTimer(g) = namikiri.Ms;
                break;
            case 25782:   // Kaeshi: Namikiri
                EndNamikiri(g);
                break;
        }
    }

    // Gekko and Kasha give their buff through it, which their own combo has from Jinpu and Shifu.
    private static void SpendMeikyo(uint actionId)
    {
        if (Plugin.Game?.Player is not { } player) return;
        if (actionId == 7481) player.AddStatus(Fugetsu, BuffSeconds);
        if (actionId == 7482) player.AddStatus(Fuka, BuffSeconds);
        player.RemoveStatus(MeikyoShisui, stacks: 1);
    }

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Samurai || !namikiri.Running) return;
        var ends = namikiri.Ends(deltaSeconds);
        var live = JobGaugeManager.Instance();
        if (live == null || !ends && !namikiri.Drifted(*NamikiriTimer(&live->Samurai))) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        var g = &edit.Gauge->Samurai;
        if (ends) EndNamikiri(g);
        else *NamikiriTimer(g) = namikiri.Ms;
    }

    private void EndNamikiri(SamuraiGauge* g)
    {
        namikiri.Stop();
        g->Kaeshi = default;
        *NamikiriTimer(g) = 0;
    }

    // The gauge's first field, which SamuraiGauge has no name for.
    private static ushort* NamikiriTimer(SamuraiGauge* g) => (ushort*)((byte*)g + sizeof(JobGauge));

    private static bool Combo(uint actionId) => PlayerCombo.IsActiveContinuation(actionId);
}
