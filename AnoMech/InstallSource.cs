using System;
using AnoMech.Core.Game;
using Dalamud.Plugin.Internal.Types.Manifest;

namespace AnoMech;

// Whether NoirMech was installed from its repository's current address. The repository's GitHub account was renamed,
// and an install from its old address still updates through GitHub's redirect from the old name, so nothing else would
// tell its player to move: nothing runs from one until it is installed again. Only the current address is named here,
// and anything else counts as moved.
internal sealed class InstallSource
{
    public const string CurrentRepository =
        "https://raw.githubusercontent.com/NoirYamato/DalamudPlugins/main/repo.json";

    public const string MovedRefusal =
        Plugin.DisplayName + " wasn't installed from its repository's current address, so it won't start a run. "
        + "Remove " + Plugin.DisplayName + " in /xlplugins, remove the old repository address from /xlsettings > "
        + "Experimental > Custom Plugin Repositories, restart the game, then add " + CurrentRepository
        + " there and install " + Plugin.DisplayName + " again.";

    // Worded as ZoneControl.StartBlockedReason's other reasons, which callers put in sentences of their own.
    public const string MovedStartBlock =
        Plugin.DisplayName + " wasn't installed from its repository's current address (install it again from "
        + CurrentRepository + ", as the main window says)";

    // What Plugin holds until it reads its own as it loads, and a headless run, which never loads it, throughout: a dev
    // build's, which plays.
    public static readonly InstallSource Unread = new(SpecialPluginSource.DevPlugin);

    // Any branch or file of the repository.
    private const string RepositoryPath = "/NoirYamato/DalamudPlugins/";

    // Dalamud's SourceRepository: the repository's URL as the player added it, or a special value for a dev plugin and
    // for the main repository.
    public InstallSource(string? sourceRepository) => Moved = !IsCurrent(sourceRepository);

    public bool Moved { get; }

    // Null unless moved.
    public string? Refusal => Moved ? MovedRefusal : null;
    public string? StartBlock => Moved ? MovedStartBlock : null;

    // Plugin's one read, as it loads: a moved install hears why in chat then, or, loaded with the game, at the first
    // login, since Dalamud prints a queued line at the title screen too and the chat log may keep nothing from then.
    public static InstallSource ReadAtLoad(string? sourceRepository)
    {
        var source = new InstallSource(sourceRepository);
        if (source.Moved) SayOnceLoggedIn(MovedRefusal);
        return source;
    }

    // A handler still waiting as NoirMech unloads goes with it: Dalamud clears a plugin's own Login event then.
    private static void SayOnceLoggedIn(string line)
    {
        if (Plugin.ClientState.IsLoggedIn)
        {
            Game.Print(line);
            return;
        }
        Plugin.ClientState.Login += Say;

        void Say()
        {
            Plugin.ClientState.Login -= Say;
            Game.Print(line);
        }
    }

    private static bool IsCurrent(string? sourceRepository)
    {
        if (sourceRepository == SpecialPluginSource.DevPlugin) return true;
        return Uri.TryCreate(sourceRepository, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
               && (IsHost(uri, "raw.githubusercontent.com") || IsHost(uri, "github.com"))
               && uri.AbsolutePath.StartsWith(RepositoryPath, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsHost(Uri uri, string host)
        => string.Equals(uri.Host, host, StringComparison.OrdinalIgnoreCase);
}
