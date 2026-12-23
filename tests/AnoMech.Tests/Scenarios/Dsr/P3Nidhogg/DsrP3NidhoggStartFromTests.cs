using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Dsr.P3Nidhogg;

namespace AnoMech.Tests;

// A later Start from in a host's session, every seat but the host's a bot-controlled peer: each peer's strat
// starts at the part its synced setting names, so it heads where the host's strat sends its seat, and the party clears
// the rest of the phase. The harness's host publishes no settings (the main window does), so each peer is given the
// setting as the lobby's sync leaves it; that the setting travels is StartFromTests', as is the host's own later start.
public partial class DsrP3NidhoggStartFromTests
{
    private const PartyRole HostSeat = PartyRole.MeleeDpsA;
    private const float SpotTolerance = 0.05f;
    private const double ReactionAfter = 1.0;

    [TestCase(DsrP3NidhoggPart.Drachenlance, 0)]
    [TestCase(DsrP3NidhoggPart.Drachenlance, 1)]
    [TestCase(DsrP3NidhoggPart.LastStand, 0)]
    [TestCase(DsrP3NidhoggPart.LastStand, 1)]
    public void EveryBotPeerWalksWhereTheHostsStratSendsItsSeat(DsrP3NidhoggPart part, int strat)
    {
        var peers = Enum.GetValues<PartyRole>().Where(r => r != HostSeat).Select(r => new PlayerSeat(r)).ToList();
        var run = MultiplayerRun.Play(typeof(DsrP3NidhoggScenario), strat, 1, new PlayerSeat(HostSeat), peers,
            configure: client => Overrides(client).StartFrom = part);
        Assert.That(run.Failure, Is.Null);

        var wrong = new List<string>();
        foreach (var peer in run.Peers)
        {
            var planned = Moves(run.Host, peer.Seat);
            var walked = Moves(peer, peer.Seat);
            if (planned.Count == 0 && part != DsrP3NidhoggPart.LastStand) wrong.Add($"{peer.Seat}: the host's strat never moved it");
            if (planned.Count != walked.Count)
                wrong.Add($"{peer.Seat}: the host's strat moved it {planned.Count} times, its own peer {walked.Count}");
            for (var i = 0; i < Math.Min(planned.Count, walked.Count); i++)
                if (planned[i].At != walked[i].At || Vector2.Distance(planned[i].To, walked[i].To) > SpotTolerance)
                    wrong.Add($"{peer.Seat}: the host's strat sent it to {planned[i]}, its peer went to {walked[i]}");
        }
        foreach (var line in wrong.Take(20)) TestContext.Out.WriteLine(line);
        Assert.Multiple(() =>
        {
            Assert.That(wrong, Is.Empty, "seats a peer's strat played differently from the host's");
            Assert.That(run.Deaths, Is.Empty, () => string.Join(", ", run.Deaths.Select(d => $"{d.Role}: {d.Cause} at {d.Time:F1}s")));
        });
    }

    private static DsrP3NidhoggStateOverrides Overrides(TestClient client)
        => (DsrP3NidhoggStateOverrides)client.Game.Catalog.Scenarios.OfType<DsrP3NidhoggScenario>().Single().SettingsOverrides!;

    private sealed record Move(string At, Vector2 To)
    {
        public override string ToString() => $"({To.X:F2},{To.Y:F2}) at {At}s";
    }

    private static List<Move> Moves(TestClient client, PartyRole seat)
    {
        var moves = new List<Move>();
        foreach (var line in client.Log.Lines)
            if (AiMove().Match(line) is { Success: true } move && move.Groups["role"].Value == seat.ToString()
                && !(move.Groups["at"].Value == "0.0" && double.Parse(move.Groups["t"].Value, CultureInfo.InvariantCulture) > ReactionAfter))
                moves.Add(new Move(move.Groups["at"].Value,
                    new Vector2(float.Parse(move.Groups["x"].Value, CultureInfo.InvariantCulture), float.Parse(move.Groups["z"].Value, CultureInfo.InvariantCulture))));
        return moves;
    }

    [GeneratedRegex(@"t=\s*(?<t>[\d.]+) .*\[AiManager\] Move@(?<at>[\d.]+): (?<role>\w+) \([-\d.]+,[-\d.]+\) -> \([-\d.]+,[-\d.]+\) for \((?<x>-?[\d.]+),(?<z>-?[\d.]+)\)")]
    private static partial Regex AiMove();
}
