using AnoMech.Scenarios.Ucob.P5GoldenBahamut;
using static AnoMech.Scenarios.Ucob.P5GoldenBahamut.UcobP5GoldenBahamutScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// P5 Golden Bahamut's timeline. The run starts 40 s after Teraflare, which nothing on the run's clock marks, so its rows
// are held from his first Morn Afah's bar (5.04 into the run): M. Each Akh Morn's follow-up hits are held from its own
// first hit, and the enrage's from its own.
internal sealed class UcobP5TimelinePullLogs : UcobTimelinePullLogs
{
    private const string Main = "AnoMech/Scenarios/Ucob/P5GoldenBahamut/UcobP5GoldenBahamutScenario.cs";
    private const string State = "AnoMech/Scenarios/Ucob/P5GoldenBahamut/UcobP5GoldenBahamutState.cs";
    private const double FirstMornAfah = 5.04;
    private const double EnrageAt = 202.10;

    private static readonly UcobPart MornAfah1 = new("the first Morn Afah", "M", p => UcobPart.Nth(p.Bars(ActionId.MornAfah), 1), EnrageAt - FirstMornAfah + 15);

    private static readonly (string Text, int Hits)[] AkhMorns =
    [
        ("AkhMorn(13.17f, Actions.AkhMornShared, Actions.AkhMornSharedRest, hits: 3);", 3),
        ("AkhMorn(44.64f, Actions.AkhMornAlone, Actions.AkhMornAloneRest, hits: 4);", 4),
        ("AkhMorn(107.64f, Actions.AkhMornAlone, Actions.AkhMornAloneRest, hits: 5);", 5),
        ("AkhMorn(157.57f, Actions.AkhMornShared, Actions.AkhMornSharedRest, hits: 6);", 6),
    ];

    private static readonly string[] MornAfahs =
    [
        "clock.Add(60.14f, () => MornAfah(Actions.MornAfah, state.MornAfahTargets[1]));",
        "private const float MornAfah3At = 93.48f;",
        "clock.Add(143.39f, () => MornAfah(Actions.MornAfah, state.MornAfahTargets[3]));",
        "clock.Add(194.00f, () => MornAfah(Actions.MornAfah, state.MornAfahTargets[4]));",
    ];

    protected override string Section => "P5 timeline";

    internal override IReadOnlyList<UcobTimelineRow> Rows { get; } = BuildRows();

    private static List<UcobTimelineRow> BuildRows()
    {
        static Func<UcobPull, List<DateTimeOffset>> Bars(uint action) => p => p.Bars(action);

        UcobTimelineRow OnM(string name, string path, string text, Func<UcobPull, List<DateTimeOffset>> events, int occurrence = 1)
            => UcobTimelineRow.Literal(name, MornAfah1, path, text, events, occurrence, -FirstMornAfah);

        var rows = new List<UcobTimelineRow>
        {
            OnM("He turns targetable", Main, "clock.Add(4.95f, HeTurnsTargetableOnTheMainTank);", p => p.TurnsOfCaster(ActionId.MornAfah, true)),
        };
        for (var morn = 0; morn < MornAfahs.Length; morn++)
            rows.Add(OnM($"Morn Afah {morn + 2}, bar", Main, MornAfahs[morn], Bars(ActionId.MornAfah), morn + 2));
        for (var akh = 0; akh < AkhMorns.Length; akh++)
        {
            var (text, hits) = AkhMorns[akh];
            var nth = akh + 1;
            rows.Add(OnM($"Akh Morn {nth}, bar", Main, text, Bars(ActionId.AkhMorn), nth));
            var firstHit = new UcobPart($"Akh Morn {nth}'s first hit", $"Akh Morn {nth}'s first hit", p => UcobPart.Nth(p.Uses(ActionId.AkhMorn), nth), 10);
            rows.Add(new($"Akh Morn {nth}, second hit", firstHit, AkhMornSecondHitAfter, Main, "public const float AkhMornSecondHitAfter =",
                         p => p.Uses(ActionId.AkhMornRest)));
            rows.Add(new($"Akh Morn {nth}, last hit", firstHit, AkhMornSecondHitAfter + (hits - 2) * AkhMornHitsApart, Main, "public const float AkhMornHitsApart =",
                         p => p.Uses(ActionId.AkhMornRest), hits - 1));
        }
        for (var set = 0; set < UcobP5GoldenBahamutState.ExaflareCasts.Count; set++)
            rows.Add(new($"Exaflare {set + 1}, bar", MornAfah1, UcobP5GoldenBahamutState.ExaflareCasts[set] - FirstMornAfah, State,
                         "public static readonly IReadOnlyList<float> ExaflareCasts =", Bars(ActionId.Exaflare), set + 1));
        rows.Add(OnM("His first swing", Main, "private const float FirstSwing = 21.35f;", p => p.Uses(ActionId.AutoAttack)));
        rows.Add(OnM("The enrage's bar", Main, "MornAfahEnrage(202.10f, state.MornAfahTargets[5]);", Bars(ActionId.MornAfahEnrage)));
        var enrage = new UcobPart("the enrage's first hit", "the enrage's first hit", p => UcobPart.Nth(p.Uses(ActionId.MornAfahEnrage), 1), 12);
        rows.Add(new("The enrage's second hit", enrage, EnrageSecondHitAfter, Main, "public const float EnrageSecondHitAfter =", p => p.Uses(ActionId.MornAfahEnrageRest)));
        rows.Add(new("The enrage's third hit", enrage, EnrageSecondHitAfter + EnrageHitsApart, Main, "public const float EnrageHitsApart =",
                     p => p.Uses(ActionId.MornAfahEnrageRest), 2));
        rows.Add(new("The enrage's last hit", enrage, EnrageSecondHitAfter + (EnrageFollowUps - 1) * EnrageHitsApart, Main, "public const int EnrageFollowUps =",
                     p => p.Uses(ActionId.MornAfahEnrageRest), EnrageFollowUps));
        return rows;
    }
}
