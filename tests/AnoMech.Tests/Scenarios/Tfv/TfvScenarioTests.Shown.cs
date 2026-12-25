using System.Globalization;
using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tfv;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Tests;

// What the client draws of a hit before it lands, and what others can read of it.
public partial class TfvScenarioTests
{
    private static float Number(Dictionary<string, string> row, string column) => float.Parse(row[column], CultureInfo.InvariantCulture);

    private static Vector2 SentFrom(Dictionary<string, string> row) => new Vector2(Number(row, "x"), Number(row, "z")) - Flat(TfvZone.Instance.Origin);

    private static Vector2 SentToward(Dictionary<string, string> row) => new(MathF.Sin(Number(row, "rot")), MathF.Cos(Number(row, "rot")));

    private static List<Dictionary<string, string>> Sent(Played run, string kind, params uint[] actions) =>
        [.. run.Rows.Where(r => r["kind"] == kind && actions.Any(action => r["id"] == $"{action}"))];

    [Test]
    public void EveryBlastFacesTheWayItsRowRuns([Values] TfvWall safeWall)
    {
        var run = Play(null, Random.Shared.Next(), o => { Rolled(o); o.FirstSafeWall = safeWall; }, stopAt: 64f);
        var crystals = Sent(run, "cast", ActionId.BlazeFirst);
        var blasts = Sent(run, "ability", ActionId.BlazeRest);

        Assert.That(crystals, Has.Count.EqualTo(12));
        Assert.That(crystals.Select(r => Number(r, "rot")), Has.All.EqualTo(0f).Within(0.01f));
        Assert.That(blasts, Has.Count.GreaterThan(40));
        foreach (var blast in blasts)
        {
            var step = MathF.Round((Time(blast) - 46.03f - 7.87f) / 0.85f) + 1f;
            var from = SentFrom(blast) - SentToward(blast) * TfvBlazeRoll.StepEvery * step;
            Assert.That(crystals.Min(r => Vector2.Distance(SentFrom(r), from)), Is.LessThan(0.1f), $"{SentFrom(blast)} at {Time(blast)}, step {step}");
        }
    }

    // In before the middle goes off, out before all else does.
    [Test]
    public void EveryIcicleFacesAsItsWallsArrow([Values] TfvWallArrows arrows)
    {
        var run = Play(null, Random.Shared.Next(), o => { Rolled(o); o.FirstBounds = arrows; }, stopAt: 45f);
        var icicles = Sent(run, "cast", ActionId.BoundsIcicle);

        Assert.That(icicles, Has.Count.EqualTo(12));
        foreach (var icicle in icicles)
            Assert.That(Vector2.Dot(SentToward(icicle), Vector2.Normalize(SentFrom(icicle))), Is.EqualTo(arrows == TfvWallArrows.Inward ? -1f : 1f).Within(0.01f));
    }

    [Test]
    public void TheWallsGoAsTheEndGoesOff()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var go = run.Rows.Where(r => r["kind"] == "map_effect" && Number(r, "id") < MapEffect.FirstWindow && r["detail"].EndsWith($"flags=0x{MapEffect.WallGoes:X}")).Select(Time).ToList();
        Assert.That(go, Is.EqualTo(Sent(run, "ability", ActionId.BoundsCircle, ActionId.BoundsDonut).SelectMany(r => Enumerable.Repeat(Time(r), 12))).Within(0.05f));
    }

    // The client draws its omen forward from where it is cast.
    [Test]
    public void TheBladeIsCastFromTheNorthWall()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var blades = Sent(run, "cast", ActionId.BladeShortHit, ActionId.BladeLongHit);

        Assert.That(blades.Select(SentFrom), Is.EqualTo(new Vector2[] { new(0f, -15f), new(-12.5f, -15f), new(12.5f, -15f), new(-12.5f, -15f), new(12.5f, -15f), new(0f, -15f) }));
        Assert.That(blades.Select(r => Number(r, "rot")), Has.All.EqualTo(0f).Within(0.01f));
    }

    private const string OnAnActor = "0xB8", Resizes = "0x30";

    [Test]
    public void EveryRingThatTouchedAnotherShowsIt()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var shown = Shown(run, OnAnActor, 0, VfxId.RingsMet);

        Assert.That(shown.Select(Time), Is.EqualTo(Times(4, 42.05f, 214.6f, 310.85f, 433.05f)).Within(0.08f));
        Assert.That(shown.Select(r => run.Seats[r["actor"]]).Chunk(4), Has.All.EquivalentTo(All));
    }

    // Whoever is marked, not Grief himself, is what his sign names.
    [Test]
    public void TheLinesSignNamesWhoeverIsMarked()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        Assert.That(Shown(run, Marker, 0, LockonId.LineStack).Select(r => run.Seats.GetValueOrDefault($"{Convert.ToUInt64(r["p"].Split(',')[1], 16):X8}")),
            Is.EqualTo(new[] { PhysRangedDps, MeleeDpsA, RegenHealer }));
    }

    // By one merge and another, and back once it has been through light at its largest.
    [Test]
    public void AFlamebornIsAsBigAsItsForm()
    {
        Dictionary<(string Actor, int Frame), int> forms = [];
        var run = Play(TfvPart.FeveredFlame, Random.Shared.Next(), o => o.FlamePlan = TfvFlamePlan.TripleMerge, stopAt: 43f, probe: p =>
        {
            foreach (var flame in p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == BNpcBaseId.Flameborn))
            foreach (var status in flame.ActiveStatuses.Where(status => status.StatusId == StatusId.Form)) forms[($"{(ulong)flame.GameObjectId:X8}", (int)MathF.Round(p.Time * 60f))] = status.StatusParam;
        });
        var sizes = run.Rows.Where(r => r["kind"] is "ac" or "ac_self" && r["id"] == Resizes).ToList();

        Assert.That(sizes.Select(r => r["p"]), Is.EqualTo(new[] { 1.5f, 2f, 1f }.Select(scale => $"0x{(byte)Natives.Data.ModelScaleRow(scale)!:X}")));
        // Each on the one whose form changes.
        Assert.That(sizes.Select(r => forms[(r["actor"], (int)MathF.Round(Time(r) * 60f) + 1)]), Is.EqualTo(new[] { 2, 3, 1 }.Select(size => (int)Forms.Flameborn(size))));
    }

    // Whoever follows the fight looks for the Eater only until Grief can be targeted.
    [Test]
    public void TheEaterCanBeTargetedBeforeGrief([Values] TfvPart part, [Range(1, 4)] int seed)
    {
        var both = false;
        List<float> griefAlone = [];
        Play(part, seed, spawnFrames: (2, 6), stopAt: 2f, probe: p =>
        {
            bool Targetable(SimEnemy? boss) => boss?.Proxy is { } proxy && (proxy.TargetableStatus & 0x02) != 0;
            var (grief, eater) = (Targetable(State(p).Fight.Grief), Targetable(State(p).Fight.Eater));
            if (grief && !eater) griefAlone.Add(p.Time);
            both |= grief && eater;
        });
        Assert.That((both, griefAlone), Is.EqualTo((true, new List<float>())));
    }

    // What an earlier part has left goes out once the fight has begun for whoever follows it.
    [Test]
    public void BrokenWindowsShowOnceTheFightHasBegun([Values(TfvPart.CrimeAndPunishment, TfvPart.FeveredFlame, TfvPart.SecondTowers)] TfvPart part)
    {
        var begins = float.NaN;
        var run = Play(part, Random.Shared.Next(), Rolled, stopAt: 3f, spawnFrames: (2, 6), probe: p =>
        {
            if (float.IsNaN(begins) && State(p).Fight.Grief?.Proxy is { } grief && (grief.TargetableStatus & 0x02) != 0) begins = p.Time;
        });
        var windows = run.Rows.Where(r => r["kind"] == "map_effect" && Number(r, "id") is >= MapEffect.FirstWindow and < MapEffect.TowerNorthWest).ToList();
        Assert.That(windows, Is.Not.Empty);
        Assert.That(windows.Select(Time), Has.All.InRange(begins + 0.2f, begins + 0.6f));
    }

    // A row runs as the cast ahead of its crystal says, in a start after both as well.
    [Test]
    public void ACrystalsWayIsToldBeforeItComes([Values(TfvPart.Pull, TfvPart.SecondTowers)] TfvPart part, [Values] TfvWall safeWall)
    {
        var run = Play(part, Random.Shared.Next(), o => { Rolled(o); o.FirstSafeWall = o.ThirdSafeWall = safeWall; }, stopAt: part == TfvPart.Pull ? 32f : 3f, spawnFrames: (2, 6));
        string? told = null;
        var crystals = 0;
        foreach (var row in run.Rows)
        {
            if (row["kind"] is "cast" or "ability" && row["id"] is var id && new[] { ActionId.BlazeRows, ActionId.BlazeColumns, ActionId.BlazeRowsSecond, ActionId.BlazeColumnsSecond }.Any(cast => id == $"{cast}")) told = id;
            if (row["kind"] != "eobj_spawn" || row["id"] != $"{EObjId.Crystal}") continue;
            crystals++;
            Assert.That(told, Is.Not.Null, "a crystal before its cast");
            var alongTheRoom = told == $"{ActionId.BlazeRows}" || told == $"{ActionId.BlazeRowsSecond}";
            Assert.That(MathF.Abs(alongTheRoom ? SentToward(row).X : SentToward(row).Y), Is.EqualTo(1f).Within(0.01f), $"{told} at {Time(row)}");
        }
        Assert.That(crystals, Is.EqualTo(12));
    }

    [Test]
    public void TheTowersShowWellBeforeTheyGoOff()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        byte[] towers = [MapEffect.TowerNorthWest, MapEffect.TowerNorthEast, MapEffect.TowerSouthWest, MapEffect.TowerSouthEast];
        Assert.That(run.Rows.Where(r => r["kind"] == "map_effect" && towers.Contains((byte)Number(r, "id")) && r["detail"].EndsWith($"flags=0x{MapEffect.TowerComes:X}")).Select(Time),
            Is.EqualTo(Times(4, 31.89f, 397.88f)).Within(0.05f));
    }

    // One bar for whoever is taken and one for the rest, from the gaol's middle.
    [Test]
    public void HellishEarthIsCastOnceForAll()
    {
        var run = Play(TfvPart.HellishEarth, Random.Shared.Next(), Rolled, stopAt: 20f);
        var starts = TfvParts.FightClock(TfvPart.HellishEarth);
        foreach (var (action, on) in new[] { (ActionId.HellishEarthPulls, 3), (ActionId.HellishEarthTakes, 1) })
        {
            var cast = Sent(run, "cast", action).Single();
            Assert.That((Time(cast) + starts, SentFrom(cast)), Is.EqualTo((114.33f, Geometry.Gaol)).Using<(float At, Vector2 From)>((a, b) => MathF.Abs(a.At - b.At) < 0.06f && Vector2.Distance(a.From, b.From) < 0.05f));
            Assert.That(Sent(run, "ability", action).Single()["detail"], Does.StartWith($"hits={on} "), Natives.Data.ActionName(action));
        }
    }

    [Test]
    public void TheGaolStandsForAsLongAsItHolds()
    {
        List<(float At, bool Shut)> turns = [(0f, false)];
        var run = Play(TfvPart.HellishEarth, Random.Shared.Next(), Rolled, stopAt: 75f, probe: p =>
        {
            if (State(p).Fight.Gaol.IsShut != turns[^1].Shut) turns.Add((p.Time, !turns[^1].Shut));
        });
        var gaol = run.Rows.Single(r => r["kind"] == "eobj_spawn" && r["id"] == $"{EObjId.Gaol}");
        var goes = run.Rows.First(r => r["actor"] == gaol["actor"] && r["kind"] != "eobj_spawn" && Time(r) > Time(gaol) + 1f);
        Assert.That(turns, Has.Count.EqualTo(3));
        Assert.That((SentFrom(gaol), new[] { Time(gaol), Time(goes) }), Is.EqualTo((Geometry.Gaol, new[] { turns[1].At, turns[2].At })).Using<(Vector2 At, float[] Times)>(
            (a, b) => Vector2.Distance(a.At, b.At) < 0.05f && a.Times.Zip(b.Times, (one, other) => MathF.Abs(one - other)).All(off => off < 0.05f)));
    }

    // Nobody is ever near enough to one of the bots' own.
    [Test]
    public void TheBotsShacklesGoOffOnNobody()
    {
        var run = Play(null, Random.Shared.Next(), Rolled);
        var abilities = Sent(run, "ability", ActionId.PenitenceAbilities);
        Assert.That(abilities.Count, Is.InRange(13, 32));
        Assert.That(Sent(run, "ability", ActionId.PenitenceHealing).Count, Is.InRange(1, 11));
        Assert.That(abilities.Concat(Sent(run, "ability", ActionId.PenitenceHealing)).Select(Time), Has.All.InRange(110.7f, 176f));
        Assert.That(abilities.Concat(Sent(run, "ability", ActionId.PenitenceHealing)).Select(r => r["detail"]), Has.All.Contain("hits=0"));
    }
}
