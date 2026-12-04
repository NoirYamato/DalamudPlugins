using AnoMech.Core.Game.Party;

namespace AnoMech.Tests;

// A player's speeds; a sprinter sprints the long walks.
public enum TeaP4HumanPace { Walk, Sprint }

// How a scripted human plays its seat: its pace, and how late it sets off after each cue. Each part extends it with the
// stances its own cases ask for.
public sealed record TeaP4PerfectAlexanderHumanPlay(PartyRole Seat, TeaP4HumanPace Pace, float Late);

// The scripted human the human suites seat from the first frame, which sees only what a player sees. Its behaviour lands
// with its first user, the Final Word part.
internal sealed class TeaP4PerfectAlexanderHuman
{
    internal const int LpduStrat = 0;
}
