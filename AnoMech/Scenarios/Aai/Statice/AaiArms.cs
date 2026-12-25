using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

public enum AaiTurn { Clockwise, Counterclockwise }

// The three fire arms of the second dartboard: a third of a turn apart, each on the line between two slices as they start.
public sealed record AaiArms(int FirstLine, AaiTurn Turn)
{
    public const int Count = 3;
    public const float EachStepTurns = 10f;

    public int Way => Turn == AaiTurn.Clockwise ? 1 : -1;

    public float Bearing(int arm, int step) => Geometry.Around(30f * FirstLine + 120f * arm + Way * EachStepTurns * step);

    // The line between two outer slices neither of which is of the forbidden colour: one of the three arms always starts there.
    public float BetweenTheAllowed(AaiColour forbidden)
    {
        var arm = 0;
        while (AaiDartboard.Outer(FirstLine + 4 * arm + 1) != forbidden) arm++;
        return Bearing(arm, 0);
    }
}
