using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.P2Usurper.FruP2UsurperScenario;
using static AnoMech.Tests.FruP2CrystalsRun;

namespace AnoMech.Tests;

// The LPDU strat through the crystals' intermission beside a human in the player's seat, who plays as public clears do,
// at four frame rates: a melee 17.3 y out, a step to either side of its crystal of light as each Hiemal Storm drops, then in to
// the veil; a ranged one 2.5 y behind its crystal of darkness, a step off the fan and back.
public class FruP2CrystalsLpduHumanTests
{
    private const float WalkSpeed = 6f;
    private const float Reaction = 0.5f;
    private const float MeleeRing = 17.3f;
    private const float MeleeStep = 13.5f;
    private const float RangedRing = 10.5f;
    private const float RangedStep = 1.5f;
    private const float FanGone = 3.1f;
    private const float AtTheVeil = 4f;
    private const float RoomForTheHuman = 3f;
    private const float RoomForABait = 7.6f;
    private const float StraightOut = 5f;
    private const float TheSameSpot = 0.3f;
    private static readonly float[] FrameRates = [60f, 144f, 90f, 45f];

    private sealed record Slip(float Late, float Aside);

    private static readonly Slip[] Slips = [new(0f, 0f), new(0.3f, 0.5f), new(0.7f, 0f), new(0f, 1f), new(0.7f, 1f)];

    [Test]
    public void AHumanPlayingItLosesNobodyAndNoFanComesItsWay([Values] PartyRole seat)
    {
        var faults = new List<string>();
        foreach (var (slip, i) in Slips.Select((slip, i) => (slip, i)))
        {
            var seed = 400 + (int)seat * 10 + i;
            var aside = At(seed * 73f, slip.Aside);
            var (run, fans) = Play(seed, seat, (me, now, delta) => Walk(me, Spot(seat, now - slip.Late) + aside, delta), FrameRates[i % 4]);
            var who = $"{seat}, {slip}, seed {seed}";
            faults.AddRange(Deaths(run).Select(death => $"{death} ({who})"));
            faults.AddRange(FansAmiss(fans, seat).Select(fault => $"{fault} ({who})"));
        }
        Assert.That(faults, Is.Empty, string.Join("\n", faults));
    }

    // Anywhere a melee can hit its crystal of light from, the inside included, and on its way in to the veil. Only where a
    // ranged one baits is no place for its Hiemal Storm.
    [Test]
    public void AHumanRoamingAroundItsCrystalOfLightMeetsNoFanAndItsStormsCatchNobody([Values(PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB)] PartyRole seat)
    {
        var faults = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            var seed = 600 + (int)seat * 10 + i;
            var roll = new Random(seed);
            var crystal = At(Bearing(seat), LightCrystalsRing);
            var spot = crystal;
            var (run, fans) = Play(seed, seat, (me, now, delta) =>
            {
                if (now > LightCrystalsFallAt[^1]) spot = At(Bearing(seat), AtTheVeil);
                else if (Vector3.Distance(me.Position, spot) < 0.1f)
                    do spot = crystal + At((float)roll.NextDouble() * 360f, (float)roll.NextDouble() * 6f);
                    while (spot.Length() > 19.5f || PassesARangedOnesBait(me.Position, spot));
                Walk(me, spot, delta);
            }, FrameRates[i % 4]);
            faults.AddRange(FansAmiss(fans, seat).Select(fault => $"{fault} ({seat}, seed {seed})"));
            faults.AddRange(Deaths(run).Where(death => !death.Contains($"Kill: {seat} ")).Select(death => $"{death} ({seat}, seed {seed})"));
        }
        Assert.That(faults, Is.Empty, string.Join("\n", faults));
    }

    private static bool PassesARangedOnesBait(Vector3 from, Vector3 to)
        => Enumerable.Range(0, 21).Select(step => Vector3.Lerp(from, to, step / 20f)).Any(at => Enumerable.Range(0, 4)
            .Any(crystal => Vector3.Distance(at, At(Bearing(OfDarkness(crystal)), RangedRing)) < RoomForABait));

    private static IEnumerable<string> FansAmiss(IReadOnlyList<SinboundFan> fans, PartyRole human)
    {
        if (fans.Count != SinboundBlizzardsAt.Length * 4) yield return $"{fans.Count} fans landed";
        foreach (var fan in fans)
        {
            var which = $"wave {fan.Wave + 1}, crystal {fan.Crystal}";
            if (fan.Baiter != OfDarkness(fan.Crystal)) yield return $"{which}: {fan.Baiter} baits it";
            foreach (var (seat, near) in fan.AsItLands)
                if (near <= 0f) yield return $"{which}: lands on {seat}";
            if (fan.Baiter == human) continue;
            if (MathF.Abs(fan.OffStraightOut) > StraightOut) yield return $"{which}: {fan.Baiter} turns it {fan.OffStraightOut:F0} degrees";
            if (fan.Nearest[human] < RoomForTheHuman && AtACrystalOfLight(human)) yield return $"{which}: {fan.Nearest[human]:F1} y from the human";
        }
        foreach (var mine in fans.Where(fan => fan.Baiter != human).GroupBy(fan => fan.Baiter))
            if (mine.Max(fan => Vector3.Distance(fan.BaitedAt, mine.First().BaitedAt)) is var off and > TheSameSpot)
                yield return $"{mine.Key} baits from spots {off:F1} y apart";
    }

    private static IEnumerable<string> Deaths(ScenarioRun run)
    {
        if (run.Failure is { } failure) yield return failure;
        foreach (var death in run.Warnings.Where(warning => warning.Contains("Kill: ")).Distinct()) yield return death;
    }

    private static Vector3 Spot(PartyRole seat, float now)
    {
        if (!AtACrystalOfLight(seat))
        {
            var behind = At(Bearing(seat), RangedRing);
            var bait = Array.FindLastIndex(SinboundBlizzardsAt, at => now >= at + Reaction);
            if (bait < 0 || now > SinboundBlizzardsAt[bait] + FanGone) return behind;
            return behind + At(Bearing(seat) + (bait % 2 == 0 ? 90f : -90f), RangedStep);
        }
        if (now > LightCrystalsFallAt[^1]) return At(Bearing(seat), AtTheVeil);
        var storms = HiemalStormsAt.Count(at => now >= at + Reaction);
        return At(Bearing(seat) + (storms % 2 == 0 ? -MeleeStep : MeleeStep), MeleeRing);
    }

    private static void Walk(SimCharacter me, Vector3 to, float delta)
    {
        if (me.MovementLocked || me.ConfusedChaseHeld) return;
        var way = to - me.Position with { Y = to.Y };
        var step = WalkSpeed * delta;
        me.SetPosition(way.Length() <= step ? to : me.Position + Vector3.Normalize(way) * step);
    }
}
