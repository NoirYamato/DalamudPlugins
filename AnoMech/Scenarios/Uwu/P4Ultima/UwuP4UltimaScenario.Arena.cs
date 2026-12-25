using System.Linq;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

// The arena's look and the Ultima Aether gauge, each on its part's clock. The ring of fire Titan's fall leaves stands
// until Ultima wakes: the white-out he wakes in hides the turn to the stone floor and the gold round it. A later start
// opens on what the parts before it have left.
public sealed partial class UwuP4UltimaScenario
{
    private const float UltimaWakes = FreefireAfterStart + Absorbs + UltimaWakesAfterTheAbsorb;

    // As long as upstream's drills give a run before its first.
    private const float GoldAtALaterStart = 1f;

    // UNVERIFIED: whether the gold grows once more after the third.
    private static readonly (UwuP4Part Part, float At, byte Value)[] Golds =
    [
        (UwuP4Part.BeyondLimits, UltimaWakes, 1),
        (UwuP4Part.Predation, 72.07f, 2),
        (UwuP4Part.Suppression, 25.20f, 4),
    ];

    // As a clean run fills it: a mistake's extra 4% isn't played, nor is a full gauge.
    private static readonly (UwuP4Part Part, float At, uint Value)[] AetherSteps =
    [
        (UwuP4Part.BeyondLimits, FreefireAfterStart + UltimaTargetable, 0),
        (UwuP4Part.Predation, 2.91f, 400),
        (UwuP4Part.Predation, 30.16f, 800),
        (UwuP4Part.Predation, 37.34f, 1200),
        (UwuP4Part.Predation, 55.36f, 1600),
        (UwuP4Part.Predation, 74.01f, 2000),
        (UwuP4Part.Annihilation, 23.30f, 2400),
        (UwuP4Part.Annihilation, 29.10f, 2800),
        (UwuP4Part.Annihilation, 37.42f, 3200),
        (UwuP4Part.Annihilation, 37.74f, 3300),
        (UwuP4Part.Annihilation, 42.55f, 3400),
        (UwuP4Part.Suppression, 2.91f, 3800),
        (UwuP4Part.Suppression, 24.87f, 4200),
        (UwuP4Part.Suppression, 50.71f, 4600),
        (UwuP4Part.AethericBoom, 50.34f, 5000),
        (UwuP4Part.AethericBoom, 70.45f, 5400),
        (UwuP4Part.AethericBoom, 84.50f, 5800),
        (UwuP4Part.AethericBoom, 90.57f, 6200),
    ];

    // His last cast fills it by the second until he falls.
    private const float AetherPoursAt = 98.09f;
    private const float AetherPoursEvery = 1.0f;
    private const int AetherPours = 11;
    private const uint AetherPour = 200;

    private void TheArena()
    {
        var parts = state.Parts;
        if (parts.First != UwuP4Part.BeyondLimits)
        {
            When(0f, () =>
            {
                UwuZone.TurnTo(world, UwuZone.UltimasWeather, UwuZone.UltimasTrack);
                SetAether(AetherSteps.Last(step => step.Part < parts.First).Value);
            });
            When(GoldAtALaterStart, () =>
            {
                foreach (var gold in Golds.Where(gold => gold.Part < parts.First)) utils.UpdateArena(gold.Value);
            });
        }
        if (parts.Plays(UwuP4Part.BeyondLimits))
            When(parts.Start(UwuP4Part.BeyondLimits) + UltimaWakes, () => world.Map.SetWeather(UwuZone.UltimasWeather));
        foreach (var gold in Golds.Where(gold => parts.Plays(gold.Part)))
            When(parts.Start(gold.Part) + gold.At, () => utils.UpdateArena(gold.Value));
        foreach (var step in AetherSteps.Where(step => parts.Plays(step.Part)))
            When(parts.Start(step.Part) + step.At, () => SetAether(step.Value));
        if (!parts.Plays(UwuP4Part.AethericBoom)) return;
        var boom = parts.Start(UwuP4Part.AethericBoom);
        for (var i = 0; i < AetherPours; i++)
        {
            var value = AetherSteps[^1].Value + AetherPour * (uint)(i + 1);
            When(boom + AetherPoursAt + i * AetherPoursEvery, () => SetAether(value));
        }
        When(boom + ArenaClears, () => SetAether(UltimaAether.Gone));
    }

    private void SetAether(uint value) => world.Map.DirectorUpdate(UltimaAether.Category, UltimaAether.Row, value);
}
