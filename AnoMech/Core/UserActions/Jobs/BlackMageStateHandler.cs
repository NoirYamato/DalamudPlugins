using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.UserActions.Jobs;

// Black Mage's elemental gauge, which a scalar ResourceGauge can't hold: Astral Fire and Umbral Ice, Umbral Hearts, Astral Soul,
// the Paradox marker, and Enochian with its countdown to the next Polyglot. An element lasts until something changes it; the
// countdown is Enochian's alone. With it the two buffs that hang on the element, Thunderhead and Paradox's Firestarter.
// Spending Polyglot stays in the JobActions data table.
//
// Adapted from Gauntlet (github.com/Lestoli/Gauntlet, AGPL-3.0), and replayed against the gauge of real pulls.
internal sealed unsafe class BlackMageStateHandler : IUserActionHandler
{
    // Resolved (post-GetAdjustedActionId) ids. Fire and Blizzard resolve to Paradox while its marker is up.
    private const uint Fire = 141, FireII = 147, HighFireII = 25794, FireIII = 152, FireIV = 3577;
    private const uint Blizzard = 142, BlizzardII = 25793, HighBlizzardII = 25795, BlizzardIII = 154, BlizzardIV = 3576;
    private const uint Freeze = 159, Flare = 162, FlareStar = 36989, Despair = 16505;
    private const uint UmbralSoul = 16506, Transpose = 149, Manafont = 158, Paradox = 25797;
    private const uint Amplifier = 25796, Foul = 7422, LeyLines = 3573, Retrace = 36988;

    private const ushort Thunderhead = 3870, Firestarter = 165, LeyLinesStatus = 737, CircleOfPower = 738;
    private const float NoExpiry = 0f;

    private const float PolyglotSeconds = 30f;
    private const int MaxHearts = 3, MaxSouls = 6;
    private const int TwoPolyglots = 80, ThreePolyglots = 98;

    // The lines give the haste to whoever stands in them, again and again.
    private const float LinesRadius = 3f, CircleEverySeconds = 3f, CircleSeconds = 5f;

    private GaugeTimer enochian;
    private Vector3 lines;
    private float circleIn;

    public void OnScenarioStart()
    {
        enochian.Stop();
        circleIn = 0f;
    }

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action) return;
        if (PlayerJob.Current != JobId.BlackMage || Plugin.Game?.Player is not { } player) return;
        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;
        var g = &jgm->BlackMage;
        var before = Math.Sign(g->ElementStance);

        switch (actionId)
        {
            // From the other element these two only take it away.
            case Fire:
                ConsumeHearts(g, 1);
                if (before < 0) LoseElement(g);
                else SetStance(g, Math.Min(g->ElementStance + 1, 3));
                break;
            case Blizzard:
                if (before > 0) LoseElement(g);
                else SetStance(g, Math.Max(g->ElementStance - 1, -3));
                break;

            // The heart it would spend readies Paradox first.
            case FireII or HighFireII:
                SetStance(g, 3);
                ConsumeHearts(g, 1);
                break;
            case FireIII or Despair:
                SetStance(g, 3);
                break;
            case Flare:
                SetStance(g, 3);
                ConsumeHearts(g, MaxHearts);
                AddAstralSoul(g, 3);
                break;
            case FireIV:
                ConsumeHearts(g, 1);
                AddAstralSoul(g, 1);
                break;
            case FlareStar:
                g->AstralSoulStacks = 0;
                break;
            case Manafont:
                SetStance(g, 3);
                g->UmbralHearts = MaxHearts;
                ReadyParadox(g);
                player.AddStatus(Thunderhead, NoExpiry);
                break;

            case BlizzardII or HighBlizzardII or BlizzardIII:
                SetStance(g, -3);
                break;
            case BlizzardIV or Freeze:
                g->UmbralHearts = MaxHearts;
                break;
            case UmbralSoul:
                SetStance(g, Math.Max(g->ElementStance - 1, -3));
                g->UmbralHearts = (byte)Math.Min(g->UmbralHearts + 1, MaxHearts);
                break;

            case Transpose when before != 0:
                SetStance(g, -before);
                break;

            case Paradox:
                g->ParadoxActive = false;
                if (before > 0) player.AddStatus(Firestarter, NoExpiry);
                break;

            case Amplifier:
                AddPolyglot(g);
                break;

            case LeyLines or Retrace:
                (lines, circleIn) = (player.Position, 0f);
                break;
        }

        var after = Math.Sign(g->ElementStance);
        if (after != 0 && after != before) player.AddStatus(Thunderhead, NoExpiry);
    }

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.BlackMage) return;
        TickLines(deltaSeconds);
        if (!enochian.Running) return;
        var ends = enochian.Ends(deltaSeconds);
        var live = JobGaugeManager.Instance();
        if (live == null || !ends && !enochian.Drifted(live->BlackMage.EnochianTimer)) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        var g = &edit.Gauge->BlackMage;
        if (ends)
        {
            AddPolyglot(g);
            enochian.Start(PolyglotSeconds);
        }
        g->EnochianTimer = (short)enochian.Ms;
    }

    private void TickLines(float deltaSeconds)
    {
        if (Plugin.Game?.Player is not { } player) return;
        if (!player.HasStatus(LeyLinesStatus))
        {
            player.RemoveStatus(CircleOfPower);
            return;
        }
        circleIn -= deltaSeconds;
        if (circleIn > 0f) return;
        circleIn += CircleEverySeconds;
        if (player.Position.FlatDistance(lines) <= LinesRadius) player.AddStatus(CircleOfPower, CircleSeconds);
    }

    // Leaving Astral Fire III, or Umbral Ice III with all three Umbral Hearts, for the other element readies Paradox. Astral
    // Soul goes with Astral Fire.
    private void SetStance(BlackMageGauge* g, int stance)
    {
        if (g->ElementStance == 3 && stance < 0 || g->ElementStance == -3 && g->UmbralHearts == MaxHearts && stance > 0) ReadyParadox(g);
        if (stance < 0) g->AstralSoulStacks = 0;
        g->ElementStance = (sbyte)stance;
        if (g->EnochianActive) return;
        g->EnochianActive = true;
        enochian.Start(PolyglotSeconds);
        g->EnochianTimer = (short)enochian.Ms;
    }

    private void LoseElement(BlackMageGauge* g)
    {
        enochian.Stop();
        g->ElementStance = 0;
        g->UmbralHearts = 0;
        g->AstralSoulStacks = 0;
        g->EnochianTimer = 0;
        g->EnochianActive = false;
        g->ParadoxActive = false;
    }

    private static void ConsumeHearts(BlackMageGauge* g, int count) => g->UmbralHearts = (byte)Math.Max(g->UmbralHearts - count, 0);

    private static void AddAstralSoul(BlackMageGauge* g, int count)
    {
        if (ActionLevel.PlayerHas(FlareStar)) g->AstralSoulStacks = Math.Min(g->AstralSoulStacks + count, MaxSouls);
    }

    private static void ReadyParadox(BlackMageGauge* g)
    {
        if (ActionLevel.PlayerHas(Paradox)) g->ParadoxActive = true;
    }

    private static void AddPolyglot(BlackMageGauge* g)
    {
        var most = !ActionLevel.PlayerHas(Foul) ? 0 : ActionLevel.OfPlayer < TwoPolyglots ? 1 : ActionLevel.OfPlayer < ThreePolyglots ? 2 : 3;
        g->PolyglotStacks = (byte)Math.Min(g->PolyglotStacks + 1, most);
    }
}
