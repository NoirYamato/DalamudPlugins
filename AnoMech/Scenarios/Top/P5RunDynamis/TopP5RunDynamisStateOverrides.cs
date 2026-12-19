using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Top.P5Delta;
using AnoMech.Scenarios.Top.P5Omega;
using AnoMech.Scenarios.Top.P5Sigma;
using DeltaHelloWorldOption = AnoMech.Scenarios.Top.P5Delta.HelloWorldOption;
using SigmaHelloWorldOption = AnoMech.Scenarios.Top.P5Sigma.HelloWorldOption;

namespace AnoMech.Scenarios.Top.P5RunDynamis;

// Sigma's glitch as an enum: upstream's GlitchType holds a predicate, which a kept setup or settings sync can't write.
public enum TopP5SigmaGlitch { Mid, Far }

// Each part's rows as its own scenario had them, flat, so that settings sync, the summary and a kept setup read them as any
// scenario's. Both Hello World rows are named for their part, since the two parts' options differ.
public sealed class TopP5RunDynamisStateOverrides
{
    public TopP5RunDynamisPart? StartFrom { get; set; }

    public NorthSouth? EyeSpawn { get; set; }
    public Side? SwivelCannonSide { get; set; }
    public Automarkers Automarkers { get; set; } = Automarkers.On;
    public PerRoleSetting<PlayerTetherAssignment> Tether { get; set; } = new();
    public PerRoleSetting<bool> Monitor { get; set; } = new();
    public PerRoleSetting<DeltaHelloWorldOption> DeltaHelloWorld { get; set; } = new();
    public PerRoleSetting<bool> BeyondDefence { get; set; } = new();

    public Direction? NewNorthA { get; set; }
    public TopP5SigmaGlitch? CloseFarTether { get; set; }
    public bool? TowerNorthFlip { get; set; }
    public Direction? NewNorthB { get; set; }
    public Rotation? SpinnerRotation { get; set; }
    public OmegaAttack? OmegaFForm { get; set; }
    public PerRoleSetting<SigmaHelloWorldOption> SigmaHelloWorld { get; set; } = new();
    public PerRoleSetting<bool> Dynamis { get; set; } = new();

    public OmegaAttack? FirstFAttack { get; set; }
    public OmegaAttack? FirstMAttack { get; set; }
    public OmegaAttack? SecondFAttack { get; set; }
    public OmegaAttack? SecondMAttack { get; set; }
    public bool? FirstWaveCannonFront { get; set; }
    public MonitorSide? MonitorSide { get; set; }
    public Direction? BettleSpawnDirection { get; set; }
    public PerRoleSetting<HelloWorldOrderOption> HelloWorldOrder { get; set; } = new();
    public PerRoleSetting<HelloWorldTypeOption> HelloWorldType { get; set; } = new();
    public PerRoleSetting<bool> ExtraDynamis { get; set; } = new();

    // Headless runs pin both ends and the parts' rolls. Internal, so settings sync, the summary and a kept setup skip them.
    internal TopP5RunDynamisParts? Parts { get; set; }

    internal IReadOnlyList<PartyRole>? TetherOrder { get; set; }
    internal IReadOnlyList<uint>? FistColors { get; set; }
    internal IReadOnlyList<Side>? ArmHandedness { get; set; }
    internal IReadOnlyList<ArmRotation>? ArmRotations { get; set; }
    internal Side? OmegaMonitorSide { get; set; }
    internal Side? PlayerMonitorSide { get; set; }

    internal IReadOnlyList<PartyRole>? SigmaOrder { get; set; }
    internal (int First, int Second)? WaveCannonSkips { get; set; }
    internal IReadOnlyList<PartyRole>? HandBait { get; set; }
    internal IReadOnlyList<PartyRole>? HelloWorldJumpOrder { get; set; }
    internal IReadOnlyList<PartyRole>? DynamisPin { get; set; }

    internal Direction? FirstAttackDirection { get; set; }
    internal Direction? SecondAttackDirection { get; set; }
    internal IReadOnlyList<PartyRole>? MonitorTargets { get; set; }
    internal IReadOnlyList<PartyRole>? HelloWorld1JumpOrder { get; set; }
    internal IReadOnlyList<PartyRole>? BlasterTethers { get; set; }
    internal IReadOnlyList<PartyRole>? HelloWorld2 { get; set; }
    internal IReadOnlyList<PartyRole>? DoubleDynamisPin { get; set; }

    internal TopP5DeltaStateOverrides Delta => new()
    {
        EyeSpawn = EyeSpawn,
        SwivelCannonSide = SwivelCannonSide,
        Automarkers = Automarkers,
        Tether = Tether,
        Monitor = Monitor,
        HelloWorld = DeltaHelloWorld,
        BeyondDefence = BeyondDefence,
        TetherOrder = TetherOrder,
        FistColors = FistColors,
        ArmHandedness = ArmHandedness,
        ArmRotations = ArmRotations,
        OmegaMonitorSide = OmegaMonitorSide,
        PlayerMonitorSide = PlayerMonitorSide,
    };

    internal TopP5SigmaStateOverrides Sigma => new()
    {
        NewNorthA = NewNorthA,
        CloseFarTether = CloseFarTether switch
        {
            TopP5SigmaGlitch.Mid => GlitchType.Mid,
            TopP5SigmaGlitch.Far => GlitchType.Far,
            _ => null,
        },
        TowerNorthFlip = TowerNorthFlip,
        NewNorthB = NewNorthB,
        SpinnerRotation = SpinnerRotation,
        OmegaFForm = OmegaFForm,
        HelloWorld = SigmaHelloWorld,
        Dynamis = Dynamis,
        Order = SigmaOrder,
        WaveCannonSkips = WaveCannonSkips,
        HandBait = HandBait,
        HelloWorldJumpOrder = HelloWorldJumpOrder,
        DynamisPin = DynamisPin,
    };

    internal TopP5OmegaStateOverrides Omega => new()
    {
        FirstFAttack = FirstFAttack,
        FirstMAttack = FirstMAttack,
        SecondFAttack = SecondFAttack,
        SecondMAttack = SecondMAttack,
        FirstWaveCannonFront = FirstWaveCannonFront,
        MonitorSide = MonitorSide,
        BettleSpawnDirection = BettleSpawnDirection,
        HelloWorldOrder = HelloWorldOrder,
        HelloWorldType = HelloWorldType,
        ExtraDynamis = ExtraDynamis,
        FirstAttackDirection = FirstAttackDirection,
        SecondAttackDirection = SecondAttackDirection,
        MonitorTargets = MonitorTargets,
        HelloWorld1JumpOrder = HelloWorld1JumpOrder,
        BlasterTethers = BlasterTethers,
        HelloWorld2 = HelloWorld2,
        DoubleDynamisPin = DoubleDynamisPin,
    };

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        foreach (var part in new[] { Delta.Validate(), Sigma.Validate(), Omega.Validate() })
        foreach (var problem in part.Problems)
            conflicts.Add(problem);
        return conflicts;
    }
}
