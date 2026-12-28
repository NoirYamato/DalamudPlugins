using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;

namespace AnoMech.Core.Game.Ai;

// The rotations of the jobs PartyPresets seats, written for level 100; a lower level's are worked out from them. Nothing in
// them moves whoever uses it for good (Onslaught, Stardiver and the like, with what only they unlock), and nothing mitigates.
// The idea, and the shape of the tables, are SimGym's (github.com/K1r0h/SimGym, AGPL-3.0).
public static class JobRotations
{
    private const float Melee = 3f, Ranged = 25f;
    private const float Always = float.PositiveInfinity;
    private const int MostWeaves = 2;

    public const int HastenedSpells = 3;
    public const float HastenedSeconds = 15f;

    // The user springs at the target and back, so they have to stand, held by nothing.
    public static bool Leaps(uint action) => action is Jump or HighJump;

    // For the level the duty syncs to. Null for a job no preset seats.
    public static JobRotation? Of(byte classJob, byte level)
    {
        if (Jobs.GetValueOrDefault((JobId)classJob) is not { } rotation) return null;
        if (rotation == BlackMage && level < FlareStarAt) rotation = EarlierBlackMage;
        return AtLevel(rotation, level);
    }

    // The traits that add a charge to what the sheet gives.
    public static int Charges(uint action, byte level) => action switch
    {
        LifeSurge when level >= 88 => 2,
        Bloodletter when level >= 84 => 3,
        _ => Math.Max(1, (int)(Natives.Data.Action(action)?.MaxCharges ?? 0)),
    };

    private const byte FlareStarAt = 100;

    // Below level 76 a monk is that much slower.
    private const byte GreasedLightningAt = 76;
    private const float SlowerMonk = 0.85f / 0.8f;

    private static JobRotation AtLevel(JobRotation rotation, byte level) => rotation with
    {
        Gcd = rotation == Monk && level < GreasedLightningAt ? rotation.Gcd * SlowerMonk : rotation.Gcd,
        Opener = AtLevel(rotation.Opener, level),
        Bursts = rotation.Bursts.Select(steps => AtLevel(steps, level)).ToArray(),
        Loop = rotation.Loop.Select(steps => AtLevel(steps, level)).ToArray(),
        OnTheMove = rotation.OnTheMove.Select(action => KnownAt(action, level)).Where(action => action != 0 && CastSeconds(action, level) == 0f).ToArray(),
        Fallback = KnownAt(rotation.Fallback, level),
        AsReady = rotation.AsReady.Select(action => KnownAt(action, level)).Where(action => action != 0).ToArray(),
        Hastener = KnownAt(rotation.Hastener, level),
    };

    // What is woven after a step that is left out goes to the one before it.
    private static RotationStep[] AtLevel(RotationStep[] steps, byte level)
    {
        var known = new List<RotationStep>();
        foreach (var step in steps)
        {
            var weaves = step.Weaves.Select(weave => KnownAt(weave, level)).Where(weave => weave != 0).ToArray();
            var otherwise = KnownAt(step.Otherwise, level);
            var action = step.OnlyWith != 0 && KnownAt(step.OnlyWith, level) == 0 ? 0 : KnownAt(step.Action, level) is var own and not 0 ? own : otherwise;
            if (action != 0)
                known.Add(step with
                {
                    Action = action,
                    Weaves = weaves,
                    Otherwise = action == otherwise ? 0 : otherwise,
                    CastSeconds = level >= step.InstantFrom ? 0f : step.CastSeconds ?? CastSeconds(action, level),
                });
            else if (known.Count > 0)
                known[^1] = known[^1] with { Weaves = known[^1].Weaves.Concat(weaves).Distinct().Take(MostWeaves).ToArray() };
        }
        return known.ToArray();
    }

    // 0 for none.
    private static uint KnownAt(uint action, byte level)
    {
        while (action != 0 && !(Natives.Data.Action(action)?.ClassJobLevel <= level)) action = Before.GetValueOrDefault(action);
        return action;
    }

    // The sheet's, but for what a trait or the rotation's own procs always make instant.
    private static float CastSeconds(uint action, byte level)
        => action == HolySpirit || action == Foul && level >= 80 || action == Despair && level >= 100 ? 0f : Natives.Data.Action(action)?.CastSeconds ?? 0f;

    // The button a trait turned into this one, or what is pressed in its place before the level of it.
    private static readonly Dictionary<uint, uint> Before = new()
    {
        [InnerChaos] = FellCleave,
        [Expiacion] = SpiritsWithin, [Imperator] = Requiescat, [Confiteor] = HolySpirit, [BladeOfFaith] = HolySpirit, [BladeOfTruth] = HolySpirit,
        [BladeOfValor] = HolySpirit,
        [GlareIv] = GlareIii, [GlareIii] = Glare, [Glare] = StoneIv, [Dia] = AeroIi, [AfflatusMisery] = GlareIii, [AfflatusRapture] = AfflatusSolace,
        [MedicaIii] = MedicaIi,
        [BroilIv] = BroilIii, [BroilIii] = BroilIi, [Biolysis] = BioIi, [Concitation] = Succor,
        [RaidenThrust] = TrueThrust, [LanceBarrage] = VorpalThrust, [SpiralBlow] = Disembowel, [HeavensThrust] = FullThrust, [ChaoticSpring] = ChaosThrust,
        [HighJump] = Jump,
        [LeapingOpo] = Bootshine, [RisingRaptor] = TrueStrike, [PouncingCoeurl] = SnapPunch, [ElixirBurst] = ElixirField, [RisingPhoenix] = FlintStrike,
        [PhantomRush] = TornadoKick,
        [BurstShot] = HeavyShot, [HeartbreakShot] = Bloodletter,
        [HighThunder] = ThunderIii, [Xenoglossy] = Foul,
    };

    // What can't be used out of nowhere. An action that isn't here always can.
    public static readonly IReadOnlyDictionary<uint, ActionGrant> Grants = new Dictionary<uint, ActionGrant>
    {
        [InnerChaos] = new([Infuriate]),
        [PrimalWrath] = new([InnerRelease]),
        [GoringBlade] = new([FightOrFlight]),
        [Confiteor] = new([Requiescat, Imperator]),
        [BladeOfFaith] = new([Confiteor]),
        [BladeOfTruth] = new([BladeOfFaith]),
        [BladeOfValor] = new([BladeOfTruth]),
        [BladeOfHonor] = new([BladeOfValor]),
        [Atonement] = new([RoyalAuthority]),
        [Supplication] = new([Atonement]),
        [Sepulchre] = new([Supplication]),
        [GlareIv] = new([PresenceOfMind], Uses: 3),
        [EnergyDrain] = new([Aetherflow], Always, Uses: 3),
        [BanefulImpaction] = new([ChainStratagem]),
        [RaidenThrust] = new([Drakesbane]),
        [WyrmwindThrust] = new([RaidenThrust], Always),
        [MirageDive] = new([Jump, HighJump], 15f),
        [Nastrond] = new([Geirskogul], 20f),
        [LeapingOpo] = new([DragonKick], Always),
        [Bootshine] = new([DragonKick], Always),
        [RisingRaptor] = new([TwinSnakes], Always),
        [TrueStrike] = new([TwinSnakes], Always),
        [PouncingCoeurl] = new([Demolish], Always, Uses: 2),
        [SnapPunch] = new([Demolish], Always, Uses: 2),
        [ElixirField] = new([PerfectBalance]),
        [FlintStrike] = new([PerfectBalance]),
        [TornadoKick] = new([PerfectBalance]),
        [ElixirBurst] = new([PerfectBalance]),
        [RisingPhoenix] = new([PerfectBalance]),
        [PhantomRush] = new([PerfectBalance]),
        [WindsReply] = new([RiddleOfWind], 15f),
        [FiresReply] = new([RiddleOfFire], 20f),
        [PitchPerfect] = new([WanderersMinuet], 45f, Uses: 9),
        [ApexArrow] = new([MagesBallad, ArmysPaeon], 120f),
        [BlastArrow] = new([ApexArrow], 10f),
        [ResonantArrow] = new([Barrage]),
        [RadiantEncore] = new([RadiantFinale]),
    };

    // Not again within these seconds: what it left on the target isn't due yet.
    public static readonly IReadOnlyDictionary<uint, float> Apart = new Dictionary<uint, float>
    {
        [Dia] = 20f, [AeroIi] = 20f, [Biolysis] = 20f, [BioIi] = 20f,
    };

    private static readonly ActionPrice Lily = new(20f, 3), Polyglot = new(30f, 2);

    public static readonly IReadOnlyDictionary<uint, ActionPrice> Prices = new Dictionary<uint, ActionPrice>
    {
        [AfflatusSolace] = Lily, [AfflatusRapture] = Lily,
        [Foul] = Polyglot, [Xenoglossy] = Polyglot,
    };

    // What puts one more on the gauge at once.
    public static readonly IReadOnlyDictionary<uint, ActionPrice> Pays = new Dictionary<uint, ActionPrice> { [Amplifier] = Polyglot };

    private static RotationStep Use(uint action, params uint[] weaves) => new(action, weaves);

    // Halved by the other element.
    private static RotationStep Quickened(uint action, params uint[] weaves) => new(action, weaves) { CastSeconds = 1.75f };

    private static RotationStep Or(this RotationStep step, uint otherwise) => step with { Otherwise = otherwise };

    // ── Warrior ─────────────────────────────────────────────────────────

    private const uint HeavySwing = 31, Maim = 37, StormsPath = 42, StormsEye = 45, Tomahawk = 46, Infuriate = 52, FellCleave = 3549, Upheaval = 7387,
        InnerRelease = 7389, InnerChaos = 16465, PrimalWrath = 36924;

    private static readonly RotationStep[] Path = [Use(HeavySwing), Use(Maim), Use(StormsPath)];
    private static readonly RotationStep[] Eye = [Use(HeavySwing), Use(Maim), Use(StormsEye)];
    private static readonly RotationStep[] Beast = [Use(FellCleave)];

    private static readonly JobRotation Warrior = new(2.5f, Melee,
        Opener:
        [
            Use(HeavySwing, Infuriate), Use(Maim), Use(StormsEye, InnerRelease), Use(InnerChaos, Upheaval).Or(FellCleave), Use(FellCleave), Use(FellCleave),
            Use(FellCleave, PrimalWrath, Infuriate), Use(InnerChaos).Or(FellCleave),
        ],
        BurstOn: InnerRelease,
        Bursts: [[Use(FellCleave, InnerRelease), Use(FellCleave), Use(FellCleave), Use(FellCleave, PrimalWrath, Infuriate), Use(InnerChaos).Or(FellCleave)]],
        Loop: [Path, Eye, Beast, Path, Path, Beast, Eye, Path])
    {
        Fallback = Tomahawk,
        AsReady = [Upheaval],
    };

    // ── Paladin ─────────────────────────────────────────────────────────

    private const uint FastBlade = 9, RiotBlade = 15, FightOrFlight = 20, CircleOfScorn = 23, ShieldLob = 24, SpiritsWithin = 29, GoringBlade = 3538,
        RoyalAuthority = 3539, Requiescat = 7383, HolySpirit = 7384, Confiteor = 16459, Atonement = 16460, Expiacion = 25747, BladeOfFaith = 25748,
        BladeOfTruth = 25749, BladeOfValor = 25750, Supplication = 36918, Sepulchre = 36919, Imperator = 36921, BladeOfHonor = 36922;

    private static readonly JobRotation Paladin = new(2.5f, Melee,
        Opener: [],
        BurstOn: FightOrFlight,
        Bursts:
        [
            [
                Use(FastBlade), Use(RiotBlade), Use(RoyalAuthority, FightOrFlight, Imperator), Use(GoringBlade, Expiacion, CircleOfScorn), Use(Confiteor),
                Use(BladeOfFaith), Use(BladeOfTruth), Use(BladeOfValor, BladeOfHonor), Use(Atonement), Use(Supplication), Use(Sepulchre), Use(HolySpirit),
            ],
        ],
        Loop:
        [
            [
                Use(FastBlade), Use(RiotBlade), Use(RoyalAuthority), Use(Atonement), Use(Supplication), Use(Sepulchre), Use(HolySpirit),
            ],
        ])
    {
        Fallback = ShieldLob,
        AsReady = [Expiacion, CircleOfScorn],
    };

    // ── White mage ──────────────────────────────────────────────────────

    private const uint AeroIi = 132, MedicaIi = 133, PresenceOfMind = 136, Assize = 3571, StoneIv = 7431, LucidDreaming = 7562, AfflatusSolace = 16531, Dia = 16532,
        Glare = 16533, AfflatusRapture = 16534, AfflatusMisery = 16535, GlareIii = 25859, GlareIv = 37009, MedicaIii = 37010;

    private static readonly RotationStep DiaIfDue = Use(Dia).Or(GlareIii);

    private static readonly JobRotation WhiteMage = new(2.4f, Ranged,
        Opener: [Use(GlareIii)],
        BurstOn: PresenceOfMind,
        Bursts: [[Use(Dia, PresenceOfMind, Assize).Or(GlareIii), Use(GlareIv).Or(GlareIii), Use(GlareIv).Or(GlareIii), Use(GlareIv).Or(GlareIii)]],
        Loop:
        [
            [DiaIfDue, Use(GlareIii), Use(GlareIii), Use(GlareIii, LucidDreaming), Use(GlareIii), Use(GlareIii)],
            [DiaIfDue, Use(GlareIii), Use(AfflatusSolace), Use(GlareIii), Use(GlareIii), Use(GlareIii)],
            [DiaIfDue, Use(AfflatusRapture), Use(GlareIii), Use(GlareIii), Use(GlareIii), Use(GlareIii)],
            [DiaIfDue, Use(GlareIii), Use(GlareIii), Use(AfflatusSolace), Use(GlareIii), Use(GlareIii)],
            [DiaIfDue, Use(MedicaIii), Use(GlareIii), Use(GlareIii, LucidDreaming), Use(GlareIii), Use(GlareIii)],
            [DiaIfDue, Use(GlareIii), Use(AfflatusRapture), Use(AfflatusMisery), Use(GlareIii), Use(GlareIii)],
            [DiaIfDue, Use(GlareIii), Use(AfflatusSolace), Use(GlareIii), Use(GlareIii), Use(GlareIii)],
        ])
    {
        OnTheMove = [Dia, AfflatusRapture],
        AsReady = [Assize],
    };

    // ── Scholar ─────────────────────────────────────────────────────────

    private const uint Aetherflow = 166, EnergyDrain = 167, Succor = 186, BroilIi = 7435, ChainStratagem = 7436, Biolysis = 16540, BroilIii = 16541, BioIi = 17865,
        RuinIi = 17870, BroilIv = 25865, BanefulImpaction = 37012, Concitation = 37013;

    private static readonly RotationStep BiolysisIfDue = Use(Biolysis).Or(BroilIv);

    private static readonly JobRotation Scholar = new(2.4f, Ranged,
        Opener: [Use(BroilIv), Use(Biolysis, Aetherflow)],
        BurstOn: ChainStratagem,
        Bursts:
        [
            [
                Use(BroilIv, ChainStratagem), Use(BroilIv, BanefulImpaction), Use(BroilIv, Aetherflow), Use(BroilIv, EnergyDrain), Use(BroilIv, EnergyDrain),
                Use(BroilIv, EnergyDrain),
            ],
        ],
        Loop:
        [
            [BiolysisIfDue, Use(BroilIv), Use(BroilIv), Use(BroilIv, LucidDreaming), Use(BroilIv), Use(BroilIv)],
            [BiolysisIfDue, Use(Concitation), Use(BroilIv), Use(BroilIv), Use(BroilIv), Use(BroilIv)],
            [BiolysisIfDue, Use(BroilIv), Use(BroilIv), Use(BroilIv), Use(BroilIv), Use(BroilIv)],
            [BiolysisIfDue, Use(BroilIv), Use(BroilIv), Use(BroilIv), Use(Concitation), Use(BroilIv)],
        ])
    {
        Fallback = RuinIi,
        AsReady = [Aetherflow, EnergyDrain],
    };

    // ── Dragoon ─────────────────────────────────────────────────────────

    private const uint TrueThrust = 75, VorpalThrust = 78, LifeSurge = 83, FullThrust = 84, LanceCharge = 85, Disembowel = 87, ChaosThrust = 88, PiercingTalon = 90,
        Jump = 92, FangAndClaw = 3554, Geirskogul = 3555, WheelingThrust = 3556, BattleLitany = 3557, MirageDive = 7399, Nastrond = 7400, HighJump = 16478,
        RaidenThrust = 16479, HeavensThrust = 25771, ChaoticSpring = 25772, WyrmwindThrust = 25773, Drakesbane = 36952, LanceBarrage = 36954, SpiralBlow = 36955;

    private static readonly JobRotation Dragoon = new(2.5f, Melee,
        Opener:
        [
            Use(TrueThrust), Use(SpiralBlow, LanceCharge), Use(ChaoticSpring, BattleLitany, Geirskogul), Use(WheelingThrust, HighJump, LifeSurge),
            Use(Drakesbane, Nastrond, MirageDive),
        ],
        BurstOn: 0,
        Bursts: [],
        Loop:
        [
            [Use(RaidenThrust).Or(TrueThrust), Use(LanceBarrage, LifeSurge), Use(HeavensThrust), Use(FangAndClaw, LifeSurge), Use(Drakesbane)],
            [Use(RaidenThrust, WyrmwindThrust).Or(TrueThrust), Use(SpiralBlow), Use(ChaoticSpring), Use(WheelingThrust, LifeSurge), Use(Drakesbane)],
        ])
    {
        Fallback = PiercingTalon,
        AsReady = [LanceCharge, BattleLitany, Geirskogul, HighJump, MirageDive, Nastrond],
    };

    // ── Monk ────────────────────────────────────────────────────────────

    private const uint Bootshine = 53, TrueStrike = 54, SnapPunch = 56, TwinSnakes = 61, Demolish = 66, PerfectBalance = 69, DragonKick = 74, TornadoKick = 3543,
        ElixirField = 3545, ForbiddenChakra = 3547, RiddleOfFire = 7395, Brotherhood = 7396, RiddleOfWind = 25766, RisingPhoenix = 25768, PhantomRush = 25769,
        FlintStrike = 25882, LeapingOpo = 36945, RisingRaptor = 36946, PouncingCoeurl = 36947, ElixirBurst = 36948, WindsReply = 36949, FiresReply = 36950;

    // Of each form the button that spends what the other one gave, or that other one.
    private static RotationStep Opo(params uint[] weaves) => Use(LeapingOpo, weaves).Or(DragonKick);
    private static readonly RotationStep Raptor = Use(RisingRaptor).Or(TwinSnakes);
    private static readonly RotationStep Coeurl = Use(PouncingCoeurl).Or(Demolish);

    // Every string starts and ends in the first form. The first blitz is lunar at the pull, and from then on the one both nadi open.
    private static RotationStep[] Brotherhoods(uint firstBlitz) =>
    [
        Opo(PerfectBalance), Opo(Brotherhood, RiddleOfFire), Opo(ForbiddenChakra), Opo(), Use(firstBlitz, RiddleOfWind, ForbiddenChakra), Opo(),
        Use(WindsReply), Use(FiresReply, PerfectBalance, ForbiddenChakra), Opo(), Opo(), Opo(ForbiddenChakra), Use(ElixirBurst), Opo(ForbiddenChakra),
        Raptor, Coeurl,
    ];

    // Fire's Reply leaves its user in no form, which the step after it takes for the first.
    private static readonly RotationStep[] SolarBurst =
    [
        Opo(PerfectBalance), Opo(RiddleOfFire), Raptor, Coeurl, Use(RisingPhoenix, ForbiddenChakra), Opo(), Use(FiresReply, ForbiddenChakra),
        Opo() with { OnlyWith = FiresReply }, Raptor, Coeurl,
    ];

    private static readonly JobRotation Monk = new(1.95f, Melee,
        Opener: Brotherhoods(ElixirBurst),
        BurstOn: RiddleOfFire,
        Bursts: [SolarBurst, Brotherhoods(PhantomRush)],
        Loop: [[Opo(ForbiddenChakra), Raptor, Coeurl], [Opo(), Raptor, Coeurl]]);

    // ── Bard ────────────────────────────────────────────────────────────

    private const uint HeavyShot = 97, RagingStrikes = 101, Barrage = 107, Bloodletter = 110, MagesBallad = 114, ArmysPaeon = 116, BattleVoice = 118,
        EmpyrealArrow = 3558, WanderersMinuet = 3559, IronJaws = 3560, Sidewinder = 3562, PitchPerfect = 7404, CausticBite = 7406, Stormbite = 7407,
        RefulgentArrow = 7409, BurstShot = 16495, ApexArrow = 16496, BlastArrow = 25784, RadiantFinale = 25785, HeartbreakShot = 36975, ResonantArrow = 36976,
        RadiantEncore = 36977;

    private static readonly JobRotation Bard = new(2.5f, Ranged,
        Opener: [Use(Stormbite, HeartbreakShot), Use(CausticBite, EmpyrealArrow)],
        BurstOn: WanderersMinuet,
        Bursts:
        [
            [
                Use(BurstShot, WanderersMinuet, RagingStrikes), Use(RefulgentArrow, RadiantFinale, BattleVoice), Use(RadiantEncore, Barrage, HeartbreakShot).Or(BurstShot),
                Use(RefulgentArrow, PitchPerfect), Use(ResonantArrow).Or(BurstShot), Use(BurstShot, HeartbreakShot), Use(ApexArrow, PitchPerfect).Or(BurstShot),
                Use(BlastArrow).Or(BurstShot), Use(IronJaws, PitchPerfect),
            ],
        ],
        Loop:
        [
            [Use(BurstShot, HeartbreakShot), Use(RefulgentArrow), Use(BurstShot), Use(BurstShot, PitchPerfect)],
            [Use(BurstShot), Use(BurstShot, HeartbreakShot), Use(RefulgentArrow), Use(BurstShot, PitchPerfect)],
            [Use(BurstShot, MagesBallad), Use(RefulgentArrow, HeartbreakShot), Use(BurstShot), Use(BurstShot, HeartbreakShot)],
            [Use(BurstShot), Use(BurstShot, HeartbreakShot), Use(RefulgentArrow), Use(BurstShot, HeartbreakShot)],
            [Use(IronJaws, HeartbreakShot), Use(BurstShot), Use(ApexArrow, HeartbreakShot).Or(BurstShot), Use(BlastArrow).Or(RefulgentArrow)],
            [Use(BurstShot, HeartbreakShot), Use(RefulgentArrow), Use(BurstShot, HeartbreakShot), Use(BurstShot)],
            [Use(BurstShot), Use(BurstShot, HeartbreakShot), Use(RefulgentArrow, ArmysPaeon), Use(BurstShot)],
            [Use(BurstShot), Use(RefulgentArrow), Use(BurstShot, HeartbreakShot), Use(BurstShot)],
            [Use(IronJaws), Use(BurstShot), Use(RefulgentArrow, HeartbreakShot), Use(BurstShot)],
            [Use(BurstShot), Use(BurstShot), Use(RefulgentArrow), Use(BurstShot)],
        ])
    {
        AsReady = [EmpyrealArrow, Sidewinder],
    };

    // ── Black mage ──────────────────────────────────────────────────────

    private const uint FireIii = 152, ThunderIii = 153, BlizzardIii = 154, Manafont = 158, BlizzardIv = 3576, FireIv = 3577, Triplecast = 7421, Foul = 7422,
        Despair = 16505, Xenoglossy = 16507, Amplifier = 25796, Paradox = 25797, HighThunder = 36986, FlareStar = 36989;

    private static readonly RotationStep[] UmbralIce = [Quickened(BlizzardIii), Use(BlizzardIv), Use(Paradox), Use(HighThunder, Triplecast)];

    // Paradox under fire makes the next one instant.
    private static readonly RotationStep FireAgain = Quickened(FireIii) with { InstantFrom = 90 };

    // As far as the mana goes from full, with three umbral hearts.
    private static readonly RotationStep[] FireSpells =
        [Use(FireIv), Use(FireIv), Use(FireIv), Use(Paradox).Or(FireIv), Use(FireIv), Use(FireIv), Use(FireIv), Use(FlareStar)];
    private static readonly RotationStep[] FireSpellsWithThunder =
        [Use(FireIv), Use(FireIv), Use(FireIv), Use(Paradox).Or(FireIv), Use(HighThunder), Use(FireIv), Use(FireIv), Use(FireIv), Use(FlareStar)];

    private static readonly JobRotation BlackMage = new(2.4f, Ranged,
        Opener:
        [
            Use(FireIii), Use(HighThunder, Amplifier, Triplecast), Use(FireIv), Use(FireIv), Use(FireIv), Use(FireIv), Use(FireIv), Use(Xenoglossy, Manafont, Triplecast),
            Use(FireIv), Use(FlareStar), Use(FireIv), Use(FireIv), Use(FireIv), Use(HighThunder), Use(FireIv), Use(FireIv), Use(FireIv), Use(FlareStar), Use(Despair),
        ],
        BurstOn: Manafont,
        Bursts: [[.. UmbralIce, FireAgain, .. FireSpells, Use(Despair, Manafont), .. FireSpellsWithThunder, Use(Despair), Use(Xenoglossy, Amplifier)]],
        Loop: [[.. UmbralIce, FireAgain, .. FireSpells, Use(Despair), Use(Xenoglossy, Amplifier)]])
    {
        OnTheMove = [Xenoglossy],
        Hastener = Triplecast,
    };

    // Before Flare Star nothing asks for two times six Fire IV.
    private static readonly JobRotation EarlierBlackMage = BlackMage with
    {
        Opener =
        [
            Use(FireIii), Use(HighThunder, Amplifier, Triplecast), Use(FireIv), Use(FireIv), Use(FireIv), Use(FireIv), Use(Despair, Manafont), Use(FireIv),
            Use(FireIv), Use(Xenoglossy, Triplecast), Use(FireIv), Use(FireIv), Use(Paradox).Or(FireIv), Use(HighThunder), Use(FireIv), Use(FireIv), Use(Despair),
        ],
    };

    // Last, so that everything it lists is there.
    private static readonly Dictionary<JobId, JobRotation> Jobs = new()
    {
        [JobId.Warrior] = Warrior,
        [JobId.Paladin] = Paladin,
        [JobId.WhiteMage] = WhiteMage,
        [JobId.Scholar] = Scholar,
        [JobId.Dragoon] = Dragoon,
        [JobId.Monk] = Monk,
        [JobId.Bard] = Bard,
        [JobId.BlackMage] = BlackMage,
    };
}
