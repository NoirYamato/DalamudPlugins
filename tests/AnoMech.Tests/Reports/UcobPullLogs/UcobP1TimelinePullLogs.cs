using AnoMech.Scenarios.Ucob;
using static AnoMech.Scenarios.Ucob.P1Twintania.UcobP1TwintaniaScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Tests;

// P1 Twintania's timeline in three parts as the scenario counts them: the pull from the combat flag, then each stretch
// from its neurolink's appearing (she drops one as her health crosses a threshold, so a party that pushes her early
// brings it early and her timeline with it). What ends a stretch (the next neurolink, her leaving) is held only against
// the pulls that played the stretch's last event before it, as the sim plays a party that pushes nothing early.
internal sealed class UcobP1TimelinePullLogs : UcobTimelinePullLogs
{
    private const string Main = "AnoMech/Scenarios/Ucob/P1Twintania/UcobP1TwintaniaScenario.cs";
    private const string Hatches = "AnoMech/Scenarios/Ucob/UcobHatches.cs";

    private static readonly UcobPart Pull = new("the pull", "the pull", p => p.Start, 28);
    private static readonly UcobPart First = new("the first neurolink", "N1", p => UcobPart.Nth(p.Appearing(EObjId.Neurolink), 1), 45.5);
    private static readonly UcobPart Second = new("the second neurolink", "N2", p => UcobPart.Nth(p.Appearing(EObjId.Neurolink), 2), 69.5);

    protected override string Section => "P1 timeline";

    internal override IReadOnlyList<UcobTimelineRow> Rows { get; } = BuildRows();

    private static List<UcobTimelineRow> BuildRows()
    {
        static Func<UcobPull, List<DateTimeOffset>> Bars(uint action) => p => p.Bars(action);
        static Func<UcobPull, List<DateTimeOffset>> Uses(uint action) => p => p.Uses(action);
        static Func<UcobPull, List<DateTimeOffset>> Markers(uint id) => p => p.Markers(id);
        static Func<UcobPull, List<DateTimeOffset>> Appearing(uint eobj) => p => p.Appearing(eobj);
        var swings = Uses(ActionId.TwintaniaAutoAttack);

        UcobTimelineRow Row(string name, UcobPart part, string text, Func<UcobPull, List<DateTimeOffset>> events, int occurrence = 1, double plus = 0)
            => UcobTimelineRow.Literal(name, part, Main, text, events, occurrence, plus);

        IEnumerable<UcobTimelineRow> Generate(string name, UcobPart part, string text, int occurrence)
        {
            yield return UcobTimelineRow.Literal($"{name}, hatch markers", part, Main, text, Markers(LockonId.Hatch), occurrence, UcobHatches.MarkerAfter);
            yield return UcobTimelineRow.Literal($"{name}, bar", part, Main, text, Bars(ActionId.Generate), occurrence, UcobHatches.GenerateAfter);
        }

        IEnumerable<UcobTimelineRow> Twisters(string name, UcobPart part, string text, int occurrence)
        {
            yield return Row($"{name}, bar", part, text, Bars(ActionId.Twister), occurrence);
            yield return Row($"{name}, twisters drop", part, text, Appearing(EObjId.Twister), occurrence, TwistersDropAfter);
        }

        IEnumerable<UcobTimelineRow> LiquidHells(string name, UcobPart part, string text, int set)
        {
            yield return Row($"{name}, first drop", part, text, Uses(ActionId.LiquidHell), 5 * set + 1);
            yield return Row($"{name}, last drop", part, text, Uses(ActionId.LiquidHell), 5 * set + 5, 4 * LiquidHellApart);
        }

        var rows = new List<UcobTimelineRow>
        {
            Row("Her first swing", Pull, "private const float FirstSwing = 3.38f;", swings),
            Row("Plummet", Pull, "clock.Add(6.50f, () => AtHerTarget(Actions.Plummet));", Uses(ActionId.Plummet)),
            Row("The first Fireball's marker", Pull, "clock.Add(10.56f, () => Mark(state.FirstFireball, LockonId.Fireball));", Markers(LockonId.Fireball)),
        };
        rows.AddRange(Twisters("The first twisters", Pull, "Twisters(10.63f, state.Twisters[0]);", 1));
        rows.AddRange(
        [
            Row("The first Fireball", Pull, "clock.Add(15.81f, () => FireballOn(Actions.FireballForFive, state.FirstFireball));", Uses(ActionId.Fireball)),
            Row("The first Death Sentence's bar", Pull, "private const float FirstDeathSentence = 19.92f;", Bars(ActionId.DeathSentence)),
            Row("The first neurolink", Pull, "public const float Neurolink1 = 26.93f;", Appearing(EObjId.Neurolink)),
        ]);

        rows.AddRange(LiquidHells("N1's first Liquid Hells", First, "LiquidHells(Neurolink1 + 8.57f, Farthest);", 0));
        rows.AddRange(Generate("N1's first Generate", First, "clock.Add(Neurolink1 + 14.14f, () => Generate(state.Hatches[0]));", 1));
        rows.AddRange(LiquidHells("N1's second Liquid Hells", First, "LiquidHells(Neurolink1 + 20.79f, Farthest);", 1));
        rows.Add(Row("N1's Death Sentence's bar", First, "private const float SecondDeathSentence = Neurolink1 + 28.64f;", Bars(ActionId.DeathSentence)));
        rows.AddRange(Generate("N1's second Generate", First, "private const float SecondGenerate = Neurolink1 + 36.55f;", 2));
        var firstTwisters = Twisters("N1's twisters", First, "Twisters(Neurolink1 + 40.94f, state.Twisters[1]);", 1).ToList();
        rows.AddRange(firstTwisters);
        rows.Add(Row("The second neurolink", First, "public const float Neurolink2 = Neurolink1 + 44.87f;", Appearing(EObjId.Neurolink), 2)
                 with { PlayedFirst = firstTwisters[^1] });

        rows.AddRange(LiquidHells("N2's first Liquid Hells", Second, "LiquidHells(Neurolink2 + 8.58f, Farthest);", 0));
        rows.AddRange(Generate("N2's first Generate", Second, "clock.Add(Neurolink2 + 14.13f, () => Generate(state.Hatches[2]));", 1));
        rows.Add(Row("N2's Fireball's marker", Second, "clock.Add(Neurolink2 + 20.54f, () => Mark(state.LateFireball, LockonId.Fireball));", Markers(LockonId.Fireball)));
        rows.AddRange(LiquidHells("N2's chased Liquid Hells", Second, "LiquidHells(Neurolink2 + 20.75f,", 1));
        rows.AddRange(
        [
            Row("N2's Fireball", Second, "clock.Add(Neurolink2 + 27.73f, () => FireballOn(Actions.FireballForSix, state.LateFireball));", Uses(ActionId.Fireball)),
            Row("N2's Death Sentence's bar", Second, "clock.Add(Neurolink2 + 32.86f, () => AtHerTarget(Actions.DeathSentence));", Bars(ActionId.DeathSentence)),
            Row("N2's first Plummet", Second, "clock.Add(Neurolink2 + 40.01f, () => AtHerTarget(Actions.Plummet));", Uses(ActionId.Plummet)),
        ]);
        rows.AddRange(Generate("N2's second Generate", Second, "clock.Add(Neurolink2 + 43.85f, () => Generate(state.Hatches[3]));", 2));
        rows.AddRange(Twisters("N2's twisters", Second, "Twisters(Neurolink2 + 48.24f, state.Twisters[2]);", 1));
        rows.Add(Row("N2's second Plummet", Second, "clock.Add(Neurolink2 + 55.41f, () => AtHerTarget(Actions.Plummet));", Uses(ActionId.Plummet), 2));
        var lastLiquidHells = LiquidHells("N2's last Liquid Hells", Second, "LiquidHells(Neurolink2 + 57.71f, Farthest);", 2).ToList();
        rows.AddRange(lastLiquidHells);
        var thirdGenerate = Generate("N2's third Generate", Second, "clock.Add(Neurolink2 + 63.41f, () => Generate(state.Hatches[4]));", 3)
            .Select(row => row with { PlayedFirst = lastLiquidHells[^1] }).ToList();
        rows.AddRange(thirdGenerate);
        rows.AddRange(
            new[]
            {
                Row("She turns untargetable", Second, "public const float SheTurnsUntargetable = Neurolink2 + 67.57f;", p => p.Turns(BNpcBaseId.Twintania, false)),
                Row("The third neurolink", Second, "public const float Neurolink3 = Neurolink2 + 68.51f;", Appearing(EObjId.Neurolink), 2),
            }.Select(row => row with { PlayedFirst = thirdGenerate[0] }));
        return rows;
    }
}
