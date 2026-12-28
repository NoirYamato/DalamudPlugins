using System;

namespace AnoMech.Core.UserActions;

// A countdown on the job gauge. The client counts the one it shows down by itself, so a handler keeps its own only for what
// happens at the end of it, and shows it again once the two have parted: the client's runs on through a pause.
internal struct GaugeTimer
{
    private const float DriftSeconds = 0.5f;

    private float left;
    private float until;

    public readonly bool Running => left > until;
    public readonly ushort Ms => (ushort)(MathF.Max(left, 0f) * 1000f);

    // `endsAt`: what it still shows when the game takes it away.
    public void Start(float seconds, float endsAt = 0f) => (left, until) = (seconds, endsAt);

    public void Stop() => (left, until) = (0f, 0f);

    // True on the tick that ends it.
    public bool Ends(float deltaSeconds) => Running && (left -= deltaSeconds) <= until;

    public readonly bool Drifted(int shownMs) => Running && MathF.Abs(shownMs / 1000f - left) > DriftSeconds;
}
