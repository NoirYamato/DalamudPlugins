using AnoMech.Scenarios.Ucob;
using static AnoMech.Scenarios.Ucob.P2Nael.UcobP2NaelScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// P2 Nael's timeline in two parts as the scenario counts them: from Heavensfall's hit (N), then the divebombs from their
// first marker (D, with her fourth quote, which comes early in a pull that pushes her).
internal sealed class UcobP2TimelinePullLogs : UcobTimelinePullLogs
{
    private const string Main = "AnoMech/Scenarios/Ucob/P2Nael/UcobP2NaelScenario.cs";

    private static readonly UcobPart Heavensfall = new("Heavensfall", "N", p => UcobPart.Nth(p.Uses(ActionId.Heavensfall), 1), D - N + 1);
    private static readonly UcobPart Divebombs = new("the divebombs", "D", p => UcobPart.Nth(BeforeP3(p, p.Markers(LockonId.Divebomb)), 1), 27);

    private static readonly uint[] Dragons =
        [BNpcBaseId.Firehorn, BNpcBaseId.Iceclaw, BNpcBaseId.Thunderwing, BNpcBaseId.TailOfDarkness, BNpcBaseId.FangOfLight];

    private static readonly uint[] QuoteMoves = [ActionId.IronChariot, ActionId.LunarDynamo, ActionId.ThermionicBeam, ActionId.RavenDive];

    protected override string Section => "P2 timeline";

    // Grand Octet's dives take the same marker, and a pull that brings her down before her divebombs has none of hers.
    private static List<DateTimeOffset> BeforeP3(UcobPull p, List<DateTimeOffset> times) =>
        p.Uses(ActionId.SeventhUmbralEra) is [var p3, ..] ? times.Where(time => time < p3).ToList() : times;

    internal override IReadOnlyList<UcobTimelineRow> Rows { get; } = BuildRows();

    private static List<UcobTimelineRow> BuildRows()
    {
        static Func<UcobPull, List<DateTimeOffset>> Bars(params uint[] actions) => p => p.Bars(actions);
        static Func<UcobPull, List<DateTimeOffset>> Uses(params uint[] actions) => p => p.Uses(actions);

        UcobTimelineRow OnN(string name, double at, string text, Func<UcobPull, List<DateTimeOffset>> events, int occurrence = 1)
            => new(name, Heavensfall, at - N, Main, text, events, occurrence);
        UcobTimelineRow OnD(string name, double at, string text, Func<UcobPull, List<DateTimeOffset>> events, int occurrence = 1)
            => new(name, Divebombs, at - D, Main, text, events, occurrence);

        var heavensfallsBar = UcobTimelineRow.Literal("Heavensfall's bar", Heavensfall, Main, "clock.Add(N - 5.09f, () => nael?.Cast(Actions.HeavensfallBar));",
                                                      Bars(ActionId.HeavensfallBar));
        var rows = new List<UcobTimelineRow> { heavensfallsBar with { Sim = -heavensfallsBar.Sim } };
        for (var set = 0; set < ConeBarsAt.Count; set++)
            rows.Add(OnN($"Thermionic Burst set {set + 1}, bars", ConeBarsAt[set], "public static readonly IReadOnlyList<float> ConeBarsAt =", Bars(ActionId.ThermionicBurst), set + 1));
        for (var set = 0; set < MeteorStreamsAt.Count; set++)
            rows.Add(OnN($"Meteor Stream set {set + 1}", MeteorStreamsAt[set], "public static readonly IReadOnlyList<float> MeteorStreamsAt =", Uses(ActionId.MeteorStream), set + 1));
        rows.Add(OnN("Dalamud Dive", DalamudDiveAt, "public const float DalamudDiveAt =", Uses(ActionId.DalamudDive)));
        rows.Add(UcobTimelineRow.Literal("She turns targetable", Heavensfall, Main, "private const float SheTurnsTargetable = N + 13.55f;",
                                         p => p.Turns(BNpcBaseId.Nael, true)));
        rows.Add(UcobTimelineRow.Literal("Her first swing", Heavensfall, Main, "private const float SheTurnsTargetable = N + 13.55f;", Uses(ActionId.NaelAutoAttack)));
        for (var set = 0; set < 3; set++)
        {
            rows.Add(OnN($"Bahamut's Claw set {set + 1}, first hit", ClawsAt[set], "public static readonly IReadOnlyList<float> ClawsAt =", Uses(ActionId.BahamutsClaw), 5 * set + 1));
            rows.Add(OnN($"Bahamut's Claw set {set + 1}, last hit", ClawsAt[set] + 4 * UcobActions.ClawHitsApart, "public static readonly IReadOnlyList<float> ClawsAt =",
                         Uses(ActionId.BahamutsClaw), 5 * set + 5));
        }
        rows.Add(UcobTimelineRow.Literal("Bahamut's Favor's bar", Heavensfall, Main, "clock.Add(N + 19.88f, () => nael?.Cast(Actions.BahamutsFavor));",
                                         Bars(ActionId.BahamutsFavor)));
        rows.Add(OnN("The dragons appear", DragonsArrive, "public const float DragonsArrive =",
                     p => Dragons.SelectMany(p.Joining).Order().ToList()));
        rows.Add(UcobTimelineRow.Literal("The dragons turn untargetable", Heavensfall, Main, "private const float DragonsTurnUntargetable = N + 20.81f;",
                                         p => Dragons.SelectMany(dragon => p.Turns(dragon, false)).Order().ToList()));
        for (var quote = 0; quote < 3; quote++)
        {
            rows.Add(OnN($"Quote {quote + 1}'s first move", QuoteAt[quote] + QuoteFirstMoveAfter, "public const float QuoteFirstMoveAfter =",
                         Uses(QuoteMoves), 2 * quote + 1));
            rows.Add(OnN($"Quote {quote + 1}'s second move", QuoteAt[quote] + QuoteSecondMoveAfter, "public const float QuoteSecondMoveAfter =",
                         Uses(QuoteMoves), 2 * quote + 2));
        }
        for (var thunder = 0; thunder < ThundersAt.Count; thunder++)
        {
            rows.Add(OnN($"Thunder {thunder + 1}", ThundersAt[thunder], "public static readonly IReadOnlyList<float> ThundersAt =", Uses(ActionId.ChainLightning), thunder + 1));
            rows.Add(OnN($"Thunder {thunder + 1}'s bursts", ThundersAt[thunder] + ThunderBurstAfter, "public const float ThunderBurstAfter =",
                         BurstsOfThunder(thunder)));
        }
        for (var fire = 0; fire < FiresAt.Count; fire++)
        {
            rows.Add(OnN($"Fire {fire + 1}'s tether", FiresAt[fire] - FireTetherBefore, "public const float FireTetherBefore =",
                         p => p.TethersOf(TetherId.Fireball), fire + 1));
            rows.Add(OnN($"Fire {fire + 1}", FiresAt[fire], "public static readonly IReadOnlyList<float> FiresAt =", Uses(ActionId.NaelFireball), fire + 1));
        }
        var ice = 0;
        for (var sequence = 0; sequence < IcesAt.Count; sequence++)
            for (var each = 0; each < IcesAt[sequence].Count; each++)
            {
                ice++;
                if (each % 4 == 0)
                    rows.Add(OnN($"Iceball sequence {sequence + 1}, Iceball {each + 1}", IcesAt[sequence][each], "public static readonly IReadOnlyList<IReadOnlyList<float>> IcesAt =",
                                 Uses(ActionId.Iceball), ice));
            }
        for (var storm = 0; storm < DeathstormsAt.Count; storm++)
            rows.Add(OnN($"Deathstorm {storm + 1}", DeathstormsAt[storm], "public static readonly IReadOnlyList<float> DeathstormsAt =", Uses(ActionId.Deathstorm), storm + 1));
        var wings = 0;
        foreach (var round in WingsBarsAt)
            foreach (var bar in round)
            {
                wings++;
                rows.Add(OnN($"Wings of Salvation {wings}, bar", bar, "public static readonly IReadOnlyList<IReadOnlyList<float>> WingsBarsAt =",
                             Bars(ActionId.WingsOfSalvation), wings));
            }
        rows.Add(OnN("Ravensbeak's bar", RavensbeakBarAt, "public const float RavensbeakBarAt =", Bars(ActionId.Ravensbeak)));
        rows.Add(OnN("The first divebomb marker", D, "public const float D = N + 131.25f;", p => BeforeP3(p, p.Markers(LockonId.Divebomb))));

        for (var marker = 1; marker < DiveMarkersAt.Count; marker++)
            rows.Add(OnD($"Divebomb marker {marker + 1}", DiveMarkersAt[marker], "public static readonly IReadOnlyList<float> DiveMarkersAt =",
                         p => p.Markers(LockonId.Divebomb), marker + 1));
        var cauterizes = Enumerable.Range(0, 5).Select(dragon => ActionId.CauterizeFirst + (uint)dragon).ToArray();
        for (var dive = 0; dive < CauterizeBarsAt.Count; dive++)
            rows.Add(OnD($"Cauterize {dive + 1}, bars", CauterizeBarsAt[dive], "public static readonly IReadOnlyList<float> CauterizeBarsAt =", Bars(cauterizes), dive + 1));
        for (var nova = 0; nova < HypernovasAt.Count; nova++)
        {
            rows.Add(OnD($"Hypernova {nova + 1}", HypernovasAt[nova], "public static readonly IReadOnlyList<float> HypernovasAt =", Uses(ActionId.Hypernova), nova + 1));
            rows.Add(OnD($"Hypernova {nova + 1}'s puddle", HypernovasAt[nova] + HypernovaPuddleAfter, "public const float HypernovaPuddleAfter =",
                         p => p.Appearing(EObjId.Hypernova), nova + 1));
        }
        rows.Add(OnD("Quote 4's first move", QuoteFourMovesAt[0], "public static readonly IReadOnlyList<float> QuoteFourMovesAt =",
                     Uses(ActionId.MeteorStream, ActionId.DalamudDive)));
        rows.Add(OnD("Quote 4's Dalamud Dive after its Meteor Streams", QuoteFourMovesAt[1], "public static readonly IReadOnlyList<float> QuoteFourMovesAt =",
                     DalamudDivesAfterMeteorStreams));
        rows.Add(OnD("Quote 4's Thermionic Beam", QuoteFourBeamAt, "public const float QuoteFourBeamAt =", Uses(ActionId.ThermionicBeam)));
        rows.Add(OnD("The last Bahamut's Claw, first hit", ClawsAt[3], "public static readonly IReadOnlyList<float> ClawsAt =", Uses(ActionId.BahamutsClaw)));
        return rows;
    }

    // A round's bursts, read from its own Chain Lightning: bursts come at other times too (the logs show some between
    // rounds), and counted through the phase one of those would take a later round's place.
    private const double BurstsLookFrom = 5.0, BurstsLookTo = 8.0;

    private static Func<UcobPull, List<DateTimeOffset>> BurstsOfThunder(int round) => pull =>
        UcobPart.Nth(pull.Uses(ActionId.ChainLightning), round + 1) is { } cast
            ? pull.Uses(ActionId.ChainLightningBurst).Where(burst => PullLog.Seconds(cast, burst) is >= BurstsLookFrom and <= BurstsLookTo).ToList()
            : [];

    private static List<DateTimeOffset> DalamudDivesAfterMeteorStreams(UcobPull pull)
    {
        var meteors = pull.Uses(ActionId.MeteorStream);
        return pull.Uses(ActionId.DalamudDive).Where(dive => meteors.Any(m => m < dive && PullLog.Seconds(m, dive) < 5)).ToList();
    }
}
