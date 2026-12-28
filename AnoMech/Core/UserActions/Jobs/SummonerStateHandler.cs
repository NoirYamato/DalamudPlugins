using System;
using AnoMech.Core.Native.Implementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.UserActions.Jobs;

// Summoner's non-scalar gauge: the demi-summon trance and which demi-summon comes next, the three Arcana it leaves (the gems
// that ready Ifrit, Titan and Garuda), the elemental attunement (a count above two bits of type, and its timer), and the two
// bits that count Aetherflow. The Favor and Trance statuses are granted by the JobActions data table.
//
// Adapted from Gauntlet (github.com/Lestoli/Gauntlet, AGPL-3.0), and replayed against the gauge of real pulls.
internal sealed unsafe class SummonerStateHandler : IUserActionHandler
{
    private const byte Ifrit = 1, Titan = 2, Garuda = 3;

    private const AetherFlags Arcana = AetherFlags.IfritReady | AetherFlags.TitanReady | AetherFlags.GarudaReady;
    // Which demi-summon is out or next, Bahamut without either bit. It moves on as a trance ends.
    private const AetherFlags NextDemi = AetherFlags.PhoenixPrimed | AetherFlags.SolarBahamutFirstPrimed;

    private const uint SummonPhoenix = 25831, SummonSolarBahamut = 36992;

    // An elemental summon shows eight seconds and Carbuncle is back after six.
    private const float TranceSeconds = 15f, AttunedSeconds = 30f, ElementalSeconds = 8f, ElementalLeftOver = 1.9f;
    private const byte Carbuncle = 23, CarbuncleGlam = 1;

    private GaugeTimer summon, attuned;
    private bool trance;

    // A pull opens with Solar Bahamut. Runs after ResetHandler has emptied the gauge.
    public void OnScenarioStart()
    {
        summon.Stop();
        attuned.Stop();
        trance = false;
        if (PlayerJob.Current != JobId.Summoner || !ActionLevel.PlayerHas(SummonSolarBahamut)) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) edit.Gauge->Summoner.AetherFlags = AetherFlags.SolarBahamutFirstPrimed;
    }

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action) return;
        if (PlayerJob.Current != JobId.Summoner) return;
        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;
        var g = &jgm->Summoner;

        switch (actionId)
        {
            // Dreadwyrm Trance, Summon Bahamut / Phoenix / Solar Bahamut
            case 3581 or 7427 or SummonPhoenix or SummonSolarBahamut:
                Summon(g, TranceSeconds);
                EndAttunement(g);
                trance = true;
                g->AetherFlags |= Arcana;
                break;

            // The elemental summons, by their base and level 90 ids
            case 25805 or 25838: Attune(g, Ifrit, 2, AetherFlags.IfritReady); break;
            case 25806 or 25839: Attune(g, Titan, 4, AetherFlags.TitanReady); break;
            case 25807 or 25840: Attune(g, Garuda, 4, AetherFlags.GarudaReady); break;

            // Attunement spenders (Gemshine/Precious Brilliance and their aspected forms) → -1 count.
            case 25883: case 25884:                     // Gemshine / Precious Brilliance
            case 25808: case 25809: case 25810:         // Ruby / Topaz / Emerald Ruin (sub-72)
            case 25811: case 25812: case 25813:         // Ruby / Topaz / Emerald Ruin II (sub-72)
            case 25817: case 25818: case 25819:         // Ruby / Topaz / Emerald Ruin III (sub-72)
            case 25814: case 25815: case 25816:         // Ruby / Topaz / Emerald Outburst (sub-72)
            case 25823: case 25824: case 25825:         // Ruby / Topaz / Emerald Rite
            case 25827: case 25828: case 25829:         // Ruby / Topaz / Emerald Disaster
            case 25832: case 25833: case 25834:         // Ruby / Topaz / Emerald Catastrophe
                SpendAttunement(g); break;

            case 16508 or 16510: SetAetherflow(g, 2); break;                                                       // Energy Drain / Energy Siphon
            case 181 or 3578 or 36990: SetAetherflow(g, (int)(g->AetherFlags & AetherFlags.Aetherflow) - 1); break; // Fester / Painflare / Necrotize
        }
    }

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Summoner || !summon.Running && !attuned.Running) return;
        var summonEnds = summon.Ends(deltaSeconds);
        var attunedEnds = attuned.Ends(deltaSeconds);
        var live = JobGaugeManager.Instance();
        if (live == null) return;
        if (!summonEnds && !attunedEnds && !summon.Drifted(live->Summoner.SummonTimer) && !attuned.Drifted(live->Summoner.AttunementTimer)) return;

        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        var g = &edit.Gauge->Summoner;
        if (summonEnds)
        {
            if (trance) g->AetherFlags = g->AetherFlags & ~NextDemi | After(g->AetherFlags & NextDemi);
            trance = false;
            (g->SummonTimer, g->ReturnSummon, g->ReturnSummonGlam) = (0, 0, 0);
        }
        else if (summon.Running) g->SummonTimer = summon.Ms;
        if (attunedEnds) EndAttunement(g);
        else if (attuned.Running) g->AttunementTimer = attuned.Ms;
    }

    private static AetherFlags After(AetherFlags demi)
    {
        if (ActionLevel.PlayerHas(SummonSolarBahamut))
            return demi switch
            {
                AetherFlags.SolarBahamutFirstPrimed => AetherFlags.None,
                AetherFlags.None => AetherFlags.SolarBahamutSecondPrimed,
                AetherFlags.SolarBahamutSecondPrimed => AetherFlags.PhoenixPrimed,
                _ => AetherFlags.SolarBahamutFirstPrimed,
            };
        return ActionLevel.PlayerHas(SummonPhoenix) && demi == AetherFlags.None ? AetherFlags.PhoenixPrimed : AetherFlags.None;
    }

    private void Summon(SummonerGauge* g, float seconds, float endsAt = 0f)
    {
        summon.Start(seconds, endsAt);
        g->SummonTimer = summon.Ms;
        (g->ReturnSummon, g->ReturnSummonGlam) = (Carbuncle, CarbuncleGlam);
    }

    private void Attune(SummonerGauge* g, byte type, byte count, AetherFlags arcanum)
    {
        Summon(g, ElementalSeconds, ElementalLeftOver);
        trance = false;
        g->AetherFlags &= ~arcanum;
        attuned.Start(AttunedSeconds);
        g->AttunementTimer = attuned.Ms;
        g->AttunementType = type;
        g->AttunementCount = count;
    }

    private void SpendAttunement(SummonerGauge* g)
    {
        if (g->AttunementCount == 0) return;
        g->AttunementCount--;
        if (g->AttunementCount == 0) EndAttunement(g);
    }

    private void EndAttunement(SummonerGauge* g)
    {
        attuned.Stop();
        (g->AttunementTimer, g->AttunementType, g->AttunementCount) = (0, 0, 0);
    }

    private static void SetAetherflow(SummonerGauge* g, int count)
        => g->AetherFlags = g->AetherFlags & ~AetherFlags.Aetherflow | (AetherFlags)Math.Max(count, 0);
}
