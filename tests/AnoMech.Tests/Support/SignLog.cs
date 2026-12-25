using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

// The signs a run put over the party's heads, read from what it sent the client.
internal sealed class SignLog
{
    public sealed record Placed(float At, PartyRole Seat, Sign Sign);

    private readonly List<(float At, Sign Sign, PartyRole? Seat)> sent;

    private SignLog(List<(float, Sign, PartyRole?)> sent) => this.sent = sent;

    // Who is who among the timeline's targets, asked while the party stands.
    public static IReadOnlyDictionary<string, PartyRole> SeatsOf(SimWorld world)
        => PerRole.All.Where(role => world.Party.Get(role) is not null)
            .ToDictionary(role => world.Party.Get(role)!.GameObjectId.ObjectId.ToString("X8"), role => role);

    // What the run's end takes off is left out: it is sent with the run's clock back at zero.
    public static SignLog Read(IEnumerable<Dictionary<string, string>> rows, IReadOnlyDictionary<string, PartyRole> seats)
    {
        var sent = new List<(float At, Sign, PartyRole?)>();
        foreach (var row in rows.Where(r => r["kind"] == "ac_target" && r["id"] == "0x1F6"))
        {
            var at = float.Parse(row["t"], CultureInfo.InvariantCulture);
            if (sent.Count > 0 && at < sent[^1].At) break;
            sent.Add((at, SignOf(row["p"]), row["target"] == "" ? null : seats[row["target"]]));
        }
        return new SignLog(sent);
    }

    public IReadOnlyList<Placed> Placements(float from = 0f, float until = float.MaxValue)
        => sent.Where(s => s.Seat is not null && s.At >= from && s.At < until).Select(s => new Placed(s.At, s.Seat!.Value, s.Sign)).ToList();

    // Who carries which sign then, as the client keeps them: each sign on the last it was put on.
    public IReadOnlyDictionary<Sign, PartyRole> Up(float at)
    {
        var up = new Dictionary<Sign, PartyRole>();
        foreach (var (_, sign, seat) in sent.Where(s => s.At <= at))
            if (seat is { } on) up[sign] = on;
            else up.Remove(sign);
        return up;
    }

    public override string ToString() => string.Join(", ", sent.Select(s => $"{s.At:F2} {s.Sign} {(s.Seat is { } seat ? $"on {seat}" : "off")}"));

    private static Sign SignOf(string p) => p == "" ? Sign.Attack1 : (Sign)Convert.ToUInt32(p.Split(',')[0], 16);
}
