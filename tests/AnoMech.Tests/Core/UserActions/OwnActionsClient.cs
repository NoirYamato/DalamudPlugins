using System.Reflection;
using System.Runtime.InteropServices;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Implementations.Pointers;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Tests;

// The player's client as far as the UserActions module asks it: their job, their level as the duty syncs it, the job gauge with the countdowns the
// client runs by itself, the combo and a recast. The module that runs on it is the real one, in the zone of `territory` with a
// full party of bots around the player. Nothing has a cast bar: a press resolves at once.
internal sealed unsafe class OwnActionsClient : IDisposable
{
    public const uint LevelHundredDuty = 1238;   // Futures Rewritten
    public const float Frame = 0.05f;

    private const float ComboSeconds = 30f;

    private readonly JobGaugeManager* gauge = (JobGaugeManager*)NativeMemory.AllocZeroed((nuint)sizeof(JobGaugeManager));
    private readonly ActionManager* actions = (ActionManager*)NativeMemory.AllocZeroed((nuint)sizeof(ActionManager));
    private static RecastDetail* recast;
    private readonly List<Action> undo = [];
    private readonly JobId job;
    private readonly UserActions module;

    public FakeGame Fake { get; } = FakeGame.Install();
    public Game Game { get; } = new();
    public SimPlayer Player => Game.Player!;

    // The one recast group there is.
    public RecastDetail* Recast => recast;
    public Func<ActionType, uint, int?> AdjustCastTime => Fake.PlayerInput.AdjustCastTime!;

    public OwnActionsClient(JobId job, byte level = 100, uint territory = LevelHundredDuty)
    {
        this.job = job;
        recast = (RecastDetail*)NativeMemory.AllocZeroed((nuint)sizeof(RecastDetail));
        gauge->CurrentGauge = &gauge->EmptyGauge;
        gauge->ClassJobId = (byte)job;
        Point(typeof(JobGaugeManager), "Instance", (nint)gauge);
        Point(typeof(ActionManager), "Instance", (nint)actions);
        Point(typeof(ActionManager), "GetAdjustedActionId", (nint)(delegate* unmanaged<ActionManager*, uint, uint>)&Adjusted);
        Point(typeof(ActionManager), "GetRecastGroup", (nint)(delegate* unmanaged<ActionManager*, int, uint, int>)&RecastGroup);
        Point(typeof(ActionManager), "GetRecastGroupDetail", (nint)(delegate* unmanaged<ActionManager*, int, RecastDetail*>)&RecastOf);
        Handle(nameof(PacketDispatcherPointers.HandleActorGaugePacket), (PacketDispatcherPointers.HandleActorGaugePacketDelegate)TakeGauge);
        Handle(nameof(PacketDispatcherPointers.HandleUpdateRecastTimesPacket), (PacketDispatcherPointers.HandleUpdateRecastTimesPacketDelegate)((_, _) => { }));

        var classJob = Activator.CreateInstance(typeof(IPlayerState).GetProperty(nameof(IPlayerState.ClassJob))!.PropertyType, null, (uint)job, null);
        Service(nameof(Plugin.PlayerState), Answers.Create<IPlayerState>(("get_ClassJob", classJob)));
        level = Math.Min(level, Natives.Data.DutyLevel(territory) ?? level);
        Service(nameof(Plugin.ObjectTable), Answers.Create<IObjectTable>(("get_LocalPlayer", Answers.Create<IPlayerCharacter>(("get_Level", level)))));
        Service(nameof(Plugin.Config), new Configuration());
        Service(nameof(Plugin.Game), Game);
        Field(typeof(PlayerCombo), "starters", ComboStarters.Value);

        Fake.BattleCharas.Player.ClassJob = (byte)job;
        module = new UserActions(Fake.PlayerInput);
        module.Enable();
        Natives.UserActions = module;
        var seat = PartyPresets.SkipRoleForJob((uint)job);
        Game.World.Map.Enter(territory);
        Game.World.SeatParty(PartyPresets.Standard.Select((preset, i) => (PartyRole)i == seat ? new PlayerSlot() : (PartySlot)new BotSlot(preset)).ToList(), PartySeats.Full, 1);
        module.OnScenarioStart();
    }

    public void Press(uint actionId, ulong targetId = 0)
    {
        var role = PlayerCombo.RoleOf(actionId);
        actions->LastUsedActionSequence++;
        Fake.PlayerInput.Execute(ActionType.Action, actionId, targetId);
        if (role != ComboRole.None) SetCombo(actionId);
    }

    public void Drink(uint itemId)
    {
        actions->LastUsedActionSequence++;
        Fake.PlayerInput.Execute(ActionType.Item, itemId, 0);
    }

    public void Restart() => module.OnScenarioStart();

    public float AnimationLock => actions->AnimationLock;

    public void SetCombo(uint actionId) => (actions->Combo.Action, actions->Combo.Timer) = (actionId, ComboSeconds);

    public void Tick(float seconds)
    {
        for (var left = seconds; left > 1e-4f; left -= Frame)
        {
            var delta = MathF.Min(left, Frame);
            foreach (var at in Countdowns(job))
            {
                var timer = (ushort*)((byte*)gauge + ActorGaugePacket.ManagerValuesOffset + at);
                *timer = (ushort)Math.Max(0, *timer - (int)MathF.Round(delta * 1000f));
            }
            actions->Combo.Timer = MathF.Max(0f, actions->Combo.Timer - delta);
            Game.World.Tick(delta);
            module.Tick(delta);
        }
    }

    // A pause: the client's own countdowns go on, the module's don't.
    public void Pause(float seconds)
    {
        foreach (var at in Countdowns(job))
        {
            var timer = (ushort*)((byte*)gauge + ActorGaugePacket.ManagerValuesOffset + at);
            *timer = (ushort)Math.Max(0, *timer - (int)(seconds * 1000f));
        }
    }

    // The bytes a gauge packet fills, which start with the job's own fields.
    public Span<byte> Gauge => new((byte*)gauge + ActorGaugePacket.ManagerValuesOffset, ActorGaugePacket.ValuesLength);

    public JobGaugeManager* Gauges => gauge;

    // Where in them the client counts a time down, in milliseconds.
    public static IReadOnlyList<int> Countdowns(JobId job) => job switch
    {
        JobId.Bard or JobId.BlackMage or JobId.Samurai => [0],
        JobId.Summoner => [0, 2],
        JobId.Reaper => [2],
        JobId.Viper => [4, 6],
        _ => [],
    };

    public void Dispose()
    {
        for (var i = undo.Count - 1; i >= 0; i--) undo[i]();
        module.Dispose();
        Game.Dispose();
        NativeMemory.Free(gauge);
        NativeMemory.Free(actions);
        NativeMemory.Free(recast);
    }

    // The buttons that change with the level alone, in the jobs these tests press through a combo.
    [UnmanagedCallersOnly]
    private static uint Adjusted(ActionManager* self, uint actionId) => actionId switch
    {
        7477 => 36963,    // Hakaze → Gyofu
        7483 => 25780,    // Fuga → Fuko
        _ => actionId,
    };

    [UnmanagedCallersOnly]
    private static int RecastGroup(ActionManager* self, int type, uint actionId) => 0;

    [UnmanagedCallersOnly]
    private static RecastDetail* RecastOf(ActionManager* self, int group) => recast;

    private static void TakeGauge(JobGaugeManager* to, ActorGaugePacket* packet)
        => new ReadOnlySpan<byte>(packet->Values, ActorGaugePacket.ValuesLength)
            .CopyTo(new Span<byte>((byte*)to + ActorGaugePacket.ManagerValuesOffset, ActorGaugePacket.ValuesLength));

    private static readonly Lazy<HashSet<uint>> ComboStarters = new(() =>
        Enumerable.Range(1, 50_000).Select(id => Natives.Data.Action((uint)id)?.ComboFrom ?? 0).Where(from => from != 0).ToHashSet());

    private void Point(Type owner, string function, nint to)
    {
        var address = owner.GetNestedType("Addresses", BindingFlags.Public | BindingFlags.NonPublic)!.GetField(function)!.GetValue(null)!;
        var value = address.GetType().GetField("Value")!;
        var was = value.GetValue(address);
        undo.Add(() => value.SetValue(address, was));
        value.SetValue(address, to);
    }

    private void Handle(string packet, Delegate handler) => Property(typeof(PacketDispatcherPointers).GetProperty(packet)!, handler);

    private void Service(string name, object service)
        => Property(typeof(Plugin).GetProperty(name, BindingFlags.NonPublic | BindingFlags.Static)!, service);

    private void Property(PropertyInfo property, object value)
    {
        var was = property.GetValue(null);
        undo.Add(() => property.GetSetMethod(true)!.Invoke(null, [was]));
        property.GetSetMethod(true)!.Invoke(null, [value]);
    }

    private void Field(Type owner, string name, object value)
    {
        var field = owner.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;
        var was = field.GetValue(null);
        undo.Add(() => field.SetValue(null, was));
        field.SetValue(null, value);
    }

    // A null object that knows a few answers.
    public class Answers : DalamudServices.NullService
    {
        private Dictionary<string, object?> known = [];

        public static T Create<T>(params (string Method, object? Answer)[] answers) where T : class
        {
            var proxy = DispatchProxy.Create<T, Answers>();
            ((Answers)(object)proxy).known = answers.ToDictionary(a => a.Method, a => a.Answer);
            return proxy;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method is not null && known.TryGetValue(method.Name, out var answer) ? answer : base.Invoke(method, args);
    }
}
