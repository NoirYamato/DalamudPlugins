using System.Globalization;
using System.Runtime.CompilerServices;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;

namespace AnoMech.Tests;

// What a real player of each job pressed in a pull, played through the module: the job gauge and the job's own buffs are what the
// game gave that player at every step. After each check the run goes on from what the game had, so a difference is one step's.
//
// A replay's lines are milliseconds into the pull and: `c` an action, `g` the gauge the game sent, `+` a buff of the player's own
// with its stacks, `-` one gone. A buff at zero was up before the pull.
public class JobReplayTests
{
    private const float GaugeGrace = 0.3f, BuffGrace = 1.5f, TimerSlack = 1.5f, WithAPress = 0.003f;

    private static readonly string Folder = Path.Combine(Path.GetDirectoryName(Here())!, "Replays");
    private static string Here([CallerFilePath] string path = "") => path;

    private static IEnumerable<TestCaseData> Replays()
        => Directory.GetFiles(Folder, "*.txt").Order()
            .Select(path => new TestCaseData(path).SetName($"{Path.GetFileNameWithoutExtension(path)} plays as in the game"));

    [TestCaseSource(nameof(Replays))]
    public void PlaysAsInTheGame(string path)
    {
        var job = Enum.Parse<JobId>(Path.GetFileNameWithoutExtension(path));
        var lines = File.ReadLines(path).Select(line => line.Split(' ')).Select(p => new Line(int.Parse(p[0]) / 1000f, p[1][0], p[2], p.Length > 3 ? int.Parse(p[3]) : 0)).ToList();
        using var client = new OwnActionsClient(job);
        var replay = new Replay(job, client, lines);
        replay.Run();
        TestContext.Out.WriteLine($"{replay.GaugeChecks} gauges, {replay.BuffChecks} buffs");
        Assert.That(replay.Differences, Is.Empty, () => string.Join(Environment.NewLine, replay.Differences.Take(60)));
    }

    private sealed record Line(float At, char Kind, string Value, int Stacks);

    // The bytes of the gauge a pull decides by more than the player's presses, and those the client doesn't need.
    private static bool Ignored(JobId job, int at, bool elementalLeaving) => job switch
    {
        JobId.Bard => at is 2 or 3 or 4 or 5,        // the time to the next Repertoire, Repertoire and the Soul Voice it brings
        JobId.Warrior => at > 0,
        JobId.Reaper => at > 5,
        JobId.Viper => at is 4 or 5,                 // the time left on a coil's or a Generation's turn, which runs out unnoticed
        JobId.Summoner => at is 0 or 1 or 4 or 5 && elementalLeaving,
        _ => false,
    };

    // A hit taken under Tengentsu ends it and gives Kenki, which the sim doesn't play.
    private const string TengentsusForesight = "3853";
    private const int KenkiAt = 3;

    // An elemental leaves once its last attack is out, a little sooner or later.
    private const float ElementalLeaves = 2f;

    // The jobs whose gauge changes by itself in ways the module plays: elsewhere such a packet is a hit taken or a roll.
    private static bool MovesByItself(JobId job) => job is JobId.BlackMage or JobId.Summoner or JobId.Reaper;

    private static readonly Dictionary<JobId, ushort[]> Buffs = new()
    {
        [JobId.BlackMage] = [3870, 165, 737, 738, 1211, 167],
        [JobId.Summoner] = [2703, 3873, 3874, 2701, 2724, 2725, 2853, 4403],
        [JobId.Samurai] = [1233, 3856, 2959, 3855, 3852, 4216, 4217, 4218, 1298, 1299, 1236],
        [JobId.Reaper] = [2587, 2588, 2589, 2590, 2591, 2592, 2593, 2594, 2599, 2972, 3857, 3858, 3859, 3860, 3905],
        [JobId.Warrior] = [1177, 1897, 2624, 2677, 3834, 3833, 3901],
        [JobId.Bard] = [128, 2692, 2722, 2964, 3862, 3863, 2216, 2217, 2218, 125, 141],
        [JobId.Viper] = [3645, 3646, 3647, 3648, 3649, 3650, 3657, 3658, 3659, 3660, 3665, 3666, 3668, 3669, 3670, 3671, 3672, 3772],
    };

    // As many as acted beside the Reaper in time.
    private const ushort ImmortalSacrifice = 2592;

    private sealed class Replay(JobId job, OwnActionsClient client, List<Line> lines)
    {
        private readonly Dictionary<ushort, int> game = [];
        private readonly ushort[] buffs = Buffs[job];
        private readonly HashSet<ushort> given = [];
        private float now;
        private string pressed = "the pull";
        private Line? packet;
        private float lastPress = -1f;
        private bool pressedNow, started, hitUnderTengentsu;

        public List<string> Differences { get; } = [];
        public int GaugeChecks { get; private set; }
        public int BuffChecks { get; private set; }

        public void Run()
        {
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (packet is { } due && due.At + GaugeGrace < line.At)
                {
                    TickTo(due.At + GaugeGrace);
                    CheckGauge();
                }
                TickTo(line.At);
                switch (line.Kind)
                {
                    case 'c':
                        if (packet is not null) CheckGauge();
                        CheckGiven();
                        CheckBuffs(i);
                        (pressed, lastPress) = (line.Value, line.At);
                        client.Press(uint.Parse(line.Value));
                        break;
                    // One action's changes can come in two packets.
                    case 'g': packet = line; pressedNow |= line.At == lastPress; break;
                    case '+':
                        game[ushort.Parse(line.Value)] = Math.Max(line.Stacks, 1);
                        if (line.At > 0f && line.At - lastPress < WithAPress) given.Add(ushort.Parse(line.Value));
                        if (line.At == 0f) client.Player.AddStatus(ushort.Parse(line.Value), 0f, (ushort)Math.Max(line.Stacks, 1));
                        break;
                    case '-' when line.Value == TengentsusForesight: hitUnderTengentsu = true; break;
                    case '-': game.Remove(ushort.Parse(line.Value)); break;
                }
            }
        }

        private void TickTo(float at)
        {
            if (at > now) client.Tick(at - now);
            now = Math.Max(at, now);
        }

        private void CheckGauge()
        {
            var sent = packet!;
            packet = null;
            var real = Convert.FromHexString(sent.Value);
            var countdowns = OwnActionsClient.Countdowns(job);
            foreach (var at in countdowns)
                BitConverter.TryWriteBytes(real.AsSpan(at), (ushort)Math.Max(0, BitConverter.ToUInt16(real, at) - (int)((now - sent.At) * 1000f)));

            var fromPress = pressedNow;
            pressedNow = false;
            if (started && (fromPress || MovesByItself(job)))
            {
                GaugeChecks++;
                var mine = client.Gauge.ToArray();
                for (var at = 0; at < mine.Length; at++)
                {
                    if (hitUnderTengentsu && at == KenkiAt || Ignored(job, at, MathF.Max(Seconds(mine, 0), Seconds(real, 0)) < ElementalLeaves)) continue;
                    if (countdowns.Contains(at))
                    {
                        var (ours, theirs) = (Seconds(mine, at), Seconds(real, at));
                        if (MathF.Abs(ours - theirs) > TimerSlack || ours == 0f != (theirs == 0f)) Differ(sent.At, $"the time at {at} is {ours:0.0}, {theirs:0.0} in the game");
                        at++;
                    }
                    else if (mine[at] != real[at]) Differ(sent.At, $"gauge byte {at} is {mine[at]:X2}, {real[at]:X2} in the game");
                }
            }
            hitUnderTengentsu = false;
            started = true;
            real.CopyTo(client.Gauge);
        }

        private static float Seconds(byte[] gauge, int at) => BitConverter.ToUInt16(gauge, at) / 1000f;

        // What came with a press itself: one the module doesn't give would else be spent by the next before the two are compared.
        private void CheckGiven()
        {
            foreach (var buff in given)
                if (buffs.Contains(buff) && buff != ImmortalSacrifice && game.ContainsKey(buff) && !client.Player.HasStatus(buff))
                    Differ(now, $"{Natives.Data.StatusName(buff)} ({buff}) didn't come");
            given.Clear();
        }

        // Before each press, once whatever the last ones gave has had time to land.
        private void CheckBuffs(int index)
        {
            foreach (var buff in buffs)
            {
                var real = game.GetValueOrDefault(buff);
                var mine = client.Player.FindStatus(buff)?.Stacks ?? 0;
                if (real == mine || buff == ImmortalSacrifice && real > 0 && mine > 0) continue;
                if (lines.Skip(index).TakeWhile(l => l.At < now + BuffGrace).Concat(lines.Take(index).Reverse().TakeWhile(l => l.At > now - BuffGrace))
                    .Any(l => l.Kind is '+' or '-' && l.Value == buff.ToString(CultureInfo.InvariantCulture))) continue;
                if (started) Differ(now, $"{Natives.Data.StatusName(buff)} ({buff}) has {mine}, {real} in the game");
                client.Player.RemoveStatus(buff);
                if (real > 0) client.Player.AddStatus(buff, 30f, (ushort)real);
            }
            BuffChecks += buffs.Length;
        }

        private void Differ(float at, string what)
            => Differences.Add($"{at,7:0.00} after {Name(pressed)}: {what}");

        private static string Name(string action)
            => uint.TryParse(action, out var id) ? $"{Natives.Data.Action(id)?.Name} ({id})" : action;
    }
}
