using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.UserActions.Jobs;

// Bard's songs, their Repertoire and Codas — the Song Gauge a ResourceGauge can't hold — written as retail
// writes them. A song sets SongFlags to itself plus its last-played bits and its Coda, and the 45s SongTimer, and
// clears Repertoire; while it plays with the player's DoTs on an enemy, every 3s of it rolls a
// Repertoire: a stack for the Minuet (Pitch Perfect) or the Paeon, a Bloodletter charge for the
// Ballad. The song statuses and the DoTs themselves stay in the JobActions data table. Runs before JobActionHandler,
// which would spend the sheet's 20 Soul Voice of an Apex Arrow that takes all of it.
internal sealed unsafe class BardStateHandler : IUserActionHandler
{
    private const uint MagesBallad = 114, ArmysPaeon = 116, WanderersMinuet = 3559;
    private const uint PitchPerfect = 7404, EmpyrealArrow = 3558, Bloodletter = 110;
    private const uint IronJaws = 3560, RadiantFinale = 25785, ApexArrow = 16496, BlastArrow = 25784;
    private const uint RefulgentArrow = 7409, Shadowbite = 16494, WideVolley = 36974;
    private const ushort Barrage = 128, HawksEye = 3861, BlastArrowReady = 2692;
    private const float BlastArrowSeconds = 10f;
    private const int BlastArrowSoulVoice = 80;
    private const ushort MagesBalladStatus = 2217, ArmysPaeonStatus = 2218, WanderersMinuetStatus = 2216;
    private static readonly ushort[] Dots = [124, 129, 1200, 1201];   // Venomous Bite, Windbite, Caustic Bite, Stormbite

    private const ushort SongMs = 45000;
    private const float TickSeconds = 3f, DotSeconds = 45f;
    private const float RepertoireChance = 0.8f;
    private const int MinuetMaxRepertoire = 3, PaeonMaxRepertoire = 4;
    // Each Repertoire also fills Soul Voice from the trait that unlocks it. UNVERIFIED in game.
    private const int SoulVoicePerRepertoire = 5, SoulVoiceLevel = 80, SoulVoiceMax = 100;
    private const float RepertoireCutSeconds = 7.5f;
    private const SongFlags SongMask = (SongFlags)3;
    private const SongFlags Codas = SongFlags.MagesBalladCoda | SongFlags.ArmysPaeonCoda | SongFlags.WanderersMinuetCoda;

    private readonly Random rng = new();
    private float tickIn;

    public void OnScenarioStart() => tickIn = 0f;

    public void OnAction(ActionType actionType, uint actionId, ulong targetId)
    {
        if (actionType != ActionType.Action || PlayerJob.Current != JobId.Bard) return;
        if (actionId == IronJaws) RefreshDots(targetId);
        if (actionId is RefulgentArrow or Shadowbite or WideVolley) SpendProc();

        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;
        var g = &jgm->Bard;
        switch (actionId)
        {
            case MagesBallad: Sing(g, SongFlags.MagesBallad, SongFlags.MagesBalladLastPlayed, SongFlags.MagesBalladCoda); break;
            case ArmysPaeon: Sing(g, SongFlags.ArmysPaeon, SongFlags.ArmysPaeonLastPlayed, SongFlags.ArmysPaeonCoda); break;
            case WanderersMinuet: Sing(g, SongFlags.WanderersMinuet, SongFlags.WanderersMinuetLastPlayed, SongFlags.WanderersMinuetCoda); break;
            case PitchPerfect: g->Repertoire = 0; break;
            case EmpyrealArrow: Repertoire(g); break;
            // It plays the Codas held: how many stays on the gauge, and they are gone.
            case RadiantFinale:
                g->RadiantFinaleCoda = (byte)BitOperations.PopCount((uint)(g->SongFlags & Codas));
                g->SongFlags &= ~Codas;
                break;
            case ApexArrow:
                if (g->SoulVoice >= BlastArrowSoulVoice && ActionLevel.PlayerHas(BlastArrow))
                    Plugin.Game?.Player?.AddStatus(BlastArrowReady, BlastArrowSeconds);
                g->SoulVoice = 0;
                break;
        }
    }

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Bard || Plugin.Game is not { Player: { } player } game) return;
        var jgm = JobGaugeManager.Instance();
        if (jgm == null || (jgm->Bard.SongFlags & SongMask) == 0) return;

        if (!player.HasStatus(SongStatus(jgm->Bard.SongFlags)))
        {
            using var ended = JobGaugeEdit.Begin();
            if (ended.Gauge == null) return;
            ended.Gauge->Bard.SongFlags &= ~SongMask;
            ended.Gauge->Bard.SongTimer = 0;
            ended.Gauge->Bard.Repertoire = 0;
            return;
        }

        tickIn -= deltaSeconds;
        if (tickIn > 0f) return;
        tickIn += TickSeconds;
        if (!DotsUp(game) || rng.NextSingle() >= RepertoireChance) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) Repertoire(&edit.Gauge->Bard);
    }

    private static bool DotsUp(Game.Game game)
        => game.World.Children.OfType<SimEnemy>().Any(e => e.IsActive && Dots.Any(e.HasStatus));

    // Iron Jaws renews the DoTs already on its target, and applies none.
    private static void RefreshDots(ulong targetId)
    {
        if (Plugin.Game?.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && (ulong)e.GameObjectId == targetId) is not { } enemy) return;
        foreach (var dot in Dots.Where(enemy.HasStatus))
            enemy.AddStatus(dot, DotSeconds);
    }

    // Barrage opens the same arrows as Hawk's Eye and goes first.
    private static void SpendProc()
    {
        if (Plugin.Game?.Player is not { } player) return;
        player.RemoveStatus(player.HasStatus(Barrage) ? Barrage : HawksEye);
    }

    private void Sing(BardGauge* g, SongFlags song, SongFlags lastPlayed, SongFlags coda)
    {
        if (!ActionLevel.PlayerHas(RadiantFinale)) coda = SongFlags.None;
        g->SongFlags = (g->SongFlags & ~(SongMask | SongFlags.WanderersMinuetLastPlayed)) | song | lastPlayed | coda;
        g->SongTimer = SongMs;
        g->Repertoire = 0;
        tickIn = TickSeconds;
    }

    // A Repertoire for the song playing; none outside one.
    private static void Repertoire(BardGauge* g)
    {
        switch (g->SongFlags & SongMask)
        {
            case SongFlags.WanderersMinuet: g->Repertoire = (byte)Math.Min(g->Repertoire + 1, MinuetMaxRepertoire); break;
            case SongFlags.ArmysPaeon: g->Repertoire = (byte)Math.Min(g->Repertoire + 1, PaeonMaxRepertoire); break;
            case SongFlags.MagesBallad: CutBloodletter(); break;
            default: return;
        }
        if (ActionLevel.OfPlayer >= SoulVoiceLevel)
            g->SoulVoice = (byte)Math.Min(g->SoulVoice + SoulVoicePerRepertoire, SoulVoiceMax);
    }

    // Bloodletter's recast is client-side, so the Ballad's proc runs it on.
    private static void CutBloodletter()
    {
        var am = ActionManager.Instance();
        if (am == null) return;
        var recast = am->GetRecastGroupDetail(am->GetRecastGroup((int)ActionType.Action, Bloodletter));
        if (recast == null || !recast->IsActive) return;
        recast->Elapsed = Math.Min(recast->Elapsed + RepertoireCutSeconds, recast->Total);
    }

    private static ushort SongStatus(SongFlags flags) => (flags & SongMask) switch
    {
        SongFlags.MagesBallad => MagesBalladStatus,
        SongFlags.ArmysPaeon => ArmysPaeonStatus,
        _ => WanderersMinuetStatus,
    };
}
