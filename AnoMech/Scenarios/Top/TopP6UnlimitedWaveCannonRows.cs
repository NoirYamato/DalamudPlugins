
namespace AnoMech.Scenarios.Top;

// The settings rows for TopP6UnlimitedWaveCannon.Roll, a copy for each of the Gauntlet's two Unlimited Wave Cannons,
// each with its own `id`, which ends their ImGui ids.
internal static class TopP6UnlimitedWaveCannonRows
{
    private static readonly string[] FirstExaflareLabels = ["Auto", "N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    public static int? FirstExaflare(int? current, string id)
    {
        SettingsGrid.Row("First exaflare:");
        var point = (current ?? -1) + 1;
        if (SettingsGrid.Pick($"##p6firstexaflare{id}", ref point, FirstExaflareLabels))
            current = point == 0 ? null : point - 1;
        return current;
    }

    public static bool? Rotation(bool? current, string id)
    {
        SettingsGrid.Row("Rotation:");
        if (SettingsGrid.Option($"Auto##p6exaflareturn{id}", current == null)) current = null;
        if (SettingsGrid.Option($"Clockwise##p6exaflareturn{id}", current == true)) current = true;
        if (SettingsGrid.Option($"Counter-clockwise##p6exaflareturn{id}", current == false)) current = false;
        return current;
    }
}
