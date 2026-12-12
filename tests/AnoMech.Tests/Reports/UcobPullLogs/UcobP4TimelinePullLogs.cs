using AnoMech.Scenarios.Ucob;
using static AnoMech.Scenarios.Ucob.P4TwintaniaNael.UcobP4TwintaniaNaelScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// P4 Twintania and Nael's timeline, from Bahamut Prime's favour landing on both (A).
internal sealed class UcobP4TimelinePullLogs : UcobTimelinePullLogs
{
    private const string Main = "AnoMech/Scenarios/Ucob/P4TwintaniaNael/UcobP4TwintaniaNaelScenario.cs";

    private static readonly UcobPart Favour = new("Bahamut Prime's favour", "A", p => UcobPart.Nth(p.Uses(ActionId.BahamutPrimesFavor), 1), TwintaniaFalls - A + 1);

    private static readonly uint[] QuoteMoves = [ActionId.IronChariot, ActionId.LunarDynamo, ActionId.ThermionicBeam, ActionId.RavenDive];

    protected override string Section => "P4 timeline";

    internal override IReadOnlyList<UcobTimelineRow> Rows { get; } = BuildRows();

    private static List<UcobTimelineRow> BuildRows()
    {
        static Func<UcobPull, List<DateTimeOffset>> Bars(uint action) => p => p.Bars(action);
        static Func<UcobPull, List<DateTimeOffset>> Uses(params uint[] actions) => p => p.Uses(actions);

        UcobTimelineRow OnA(string name, double at, string text, Func<UcobPull, List<DateTimeOffset>> events, int occurrence = 1)
            => new(name, Favour, at - A, Main, text, events, occurrence);
        UcobTimelineRow Literal(string name, string text, Func<UcobPull, List<DateTimeOffset>> events)
            => UcobTimelineRow.Literal(name, Favour, Main, text, events);

        var rows = new List<UcobTimelineRow>
        {
            OnA("Twintania turns targetable", Targetable, "public const float Targetable =", p => p.Turns(BNpcBaseId.Twintania, true)),
            OnA("Nael turns targetable", Targetable, "public const float Targetable =", p => p.Turns(BNpcBaseId.Nael, true)),
            Literal("Twintania's first swing", "private const float TwintaniaFirstSwing = A + 1.42f;", Uses(ActionId.TwintaniaAutoAttack)),
            Literal("Nael's first swing", "private const float NaelFirstSwing = A + 2.44f;", Uses(ActionId.NaelAutoAttack)),
        };
        for (var round = 0; round < 2; round++)
        {
            var n = round + 1;
            rows.Add(OnA($"Plummet {n}", PlummetsAt[round], "public static readonly IReadOnlyList<float> PlummetsAt =", Uses(ActionId.Plummet), n));
            rows.Add(OnA($"Bahamut's Claw set {n}, first hit", ClawsAt[round], "public static readonly IReadOnlyList<float> ClawsAt =", Uses(ActionId.BahamutsClaw), 5 * round + 1));
            rows.Add(OnA($"Bahamut's Claw set {n}, last hit", ClawsAt[round] + 4 * UcobActions.ClawHitsApart, "public static readonly IReadOnlyList<float> ClawsAt =",
                         Uses(ActionId.BahamutsClaw), 5 * round + 5));
            rows.Add(OnA($"Liquid Hell set {n}, first drop", LiquidHellsAt[round], "public static readonly IReadOnlyList<float> LiquidHellsAt =",
                         Uses(ActionId.LiquidHell), 5 * round + 1));
            rows.Add(OnA($"Liquid Hell set {n}, last drop", LiquidHellsAt[round] + (LiquidHellDrops - 1) * LiquidHellApart, "public const float LiquidHellApart =",
                         Uses(ActionId.LiquidHell), 5 * round + LiquidHellDrops));
            rows.Add(OnA($"Generate {n}, the oviforms appear", GeneratesAt[round], "public static readonly IReadOnlyList<float> GeneratesAt =",
                         p => p.Joining(BNpcBaseId.Oviform), n));
            rows.Add(OnA($"Generate {n}, hatch markers", GeneratesAt[round] + UcobHatches.MarkerAfter, "public static readonly IReadOnlyList<float> GeneratesAt =",
                         p => p.Markers(LockonId.Hatch), n));
            rows.Add(OnA($"Generate {n}, bar", GeneratesAt[round] + UcobHatches.GenerateAfter, "public static readonly IReadOnlyList<float> GeneratesAt =",
                         Bars(ActionId.Generate), n));
            for (var move = 0; move < QuoteMovesAfter.Count; move++)
                rows.Add(OnA($"Quote {n}'s move {move + 1}", QuotesAt[round] + QuoteMovesAfter[move], "public static readonly IReadOnlyList<float> QuoteMovesAfter =",
                             Uses(QuoteMoves), QuoteMovesAfter.Count * round + move + 1));
        }
        for (var set = 0; set < TwisterBarsAt.Count; set++)
        {
            rows.Add(OnA($"Twisters {set + 1}, bar", TwisterBarsAt[set], "public static readonly IReadOnlyList<float> TwisterBarsAt =", Bars(ActionId.Twister), set + 1));
            rows.Add(OnA($"Twisters {set + 1}, twisters drop", TwisterBarsAt[set] + TwistersDropAfter, "public const float TwistersDropAfter =",
                         p => p.Appearing(EObjId.Twister), set + 1));
        }
        for (var round = 0; round < 2; round++)
        {
            var n = round + 1;
            rows.Add(OnA($"Megaflare {n}, bar", MegaflaresAt[round], "public static readonly IReadOnlyList<float> MegaflaresAt =", Bars(ActionId.Megaflare), n));
            rows.Add(OnA($"Death Sentence {n}, bar", DeathSentencesAt[round], "public static readonly IReadOnlyList<float> DeathSentencesAt =", Bars(ActionId.DeathSentence), n));
            rows.Add(OnA($"Ravensbeak {n}, bar", RavensbeaksAt[round], "public static readonly IReadOnlyList<float> RavensbeaksAt =", Bars(ActionId.Ravensbeak), n));
        }
        rows.Add(Literal("Everyone is tethered to Nael", "private const float TetheredToNaelAt = A + 131.89f;", p => p.TethersOf(TetherId.NaelsFall)));
        rows.Add(OnA("Twin Fury's bar", TwinFuryAt, "public const float TwinFuryAt =", Bars(ActionId.TwinFury)));
        return rows;
    }
}
