<#
Builds once, then runs the tests as parallel `dotnet test --no-build` processes and prints one summary.

  powershell -ExecutionPolicy Bypass -File tools\test.ps1                  # full: every test, the release gate
  powershell -ExecutionPolicy Bypass -File tools\test.ps1 -Preset quick    # no human suites, fewer seeds
  powershell -ExecutionPolicy Bypass -File tools\test.ps1 -Phase P3        # one TOP phase's tests
  powershell -ExecutionPolicy Bypass -File tools\test.ps1 -Phase TeaP3     # TEA P3's tests
  powershell -ExecutionPolicy Bypass -File tools\test.ps1 -Phase TeaP4     # TEA P4's tests
  powershell -ExecutionPolicy Bypass -File tools\test.ps1 -Phase DsrP5     # DSR P5's tests (DsrP1 to DsrP7, DsrRewind)
  powershell -ExecutionPolicy Bypass -File tools\test.ps1 -Phase P3 -Preset quick
  powershell -ExecutionPolicy Bypass -File tools\test.ps1 -Phase P3 -SunnySeeds 2000   # with its soak
  powershell -ExecutionPolicy Bypass -File tools\test.ps1 -Plan            # print the shards, run nothing

Gentle by default: before it starts any process, git included, it drops itself to Idle priority on the -Affinity
CPUs (0xF0: 4 of them), so the build, every test process and the test hosts those start are born there too, and it
runs one shard per CPU in the mask. It restores its own priority on its way out. Test processes at normal priority
on every CPU have frozen the PC.

A run fails on a failed test, a test run twice, a process that exits non-zero or leaves no readable trx, a process
that ran no tests in a full or quick run, and on AnoMech.Tests running none.

AnoMech.Tests runs as -Shards processes, each its own since a run installs statics. The buckets below are dealt to
the shards by their time; a shard takes the tests its buckets match that no earlier shard took, and the shard
holding the rest takes everything else, so together they run every test once, a test added later included.
AnoMech.Relay.Tests runs as one more process, except for a phase.

A green full run of a clean tree writes "green <commit> full" to TestResults\green-stamp.txt, which the release
script requires: the gate runs in the cloud (tools/cloud-gate.sh) and its stamp is copied to the PC. A full run
removes it first, so one that fails or is stopped leaves none.
#>
[CmdletBinding()]
param(
    [ValidateSet('full', 'quick', 'phase')][string]$Preset = 'full',
    [ValidateSet('P1', 'P2', 'P3', 'P4', 'P5', 'P6', 'TeaP3', 'TeaP4',
        'DsrP1', 'DsrP2', 'DsrP3', 'DsrP4', 'DsrRewind', 'DsrP5', 'DsrP6', 'DsrP7')][string]$Phase,
    # A hex mask, 0x optional; a number typed in a PowerShell session arrives already parsed. Default: 0xF0 on
    # Windows, every CPU elsewhere (a cloud container has nothing else to keep responsive).
    [object]$Affinity,
    [ValidateRange(1, 64)][int]$Shards,
    [ValidateRange(1, 100000)][int]$SunnySeeds,
    [switch]$NoBuild,
    [switch]$Plan
)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$TestProject = Join-Path $Root 'tests\AnoMech.Tests\AnoMech.Tests.csproj'
$RelayProject = Join-Path $Root 'tests\AnoMech.Relay.Tests\AnoMech.Relay.Tests.csproj'
$RunSettings = Join-Path $Root 'tests\AnoMech.Tests\test.runsettings'
$Stamp = Join-Path $Root 'TestResults\green-stamp.txt'
$Runs = Join-Path $Root 'TestResults\gate'
$KeepRuns = 10

# A term is atoms joined by & (Property~Value, Property=Value or their negations !~ and !=, no spaces). The NUnit
# adapter reads ~ as a case-sensitive substring and !~ as exactly its complement, so negating the earlier shards'
# terms leaves no test out and none twice. Keep [Explicit] tests (the catalog's Replay ones) out of every term: a
# filter that selects one can run it.
# Seconds: the sum of the bucket's tests' times on the PC with every shard busy (4 at Idle on 0xF0) at the run settings'
# seeds, and the rest's QuickSeconds the part of it outside the human suites. A test that ran after the other shards
# had finished ran about 1.5 times as fast, so it counts at its time in a cloud gate's busy stretch, scaled to the PC.
# SunnySeeds and PauseSeeds buckets scale with those seeds, a Human bucket drops out of quick, and a bucket of one Phase out of another phase's run. When the
# summary's shard times drift apart, refresh the times from the trx durations or split a bucket; give a new fight's
# tests buckets of their own, or they pile into the rest's shard. catalog-other is for a family without a bucket: the
# empty rooms' few seconds now, and its 0 s leaves it to the rest.
$HelloWorldHumans = 'FullyQualifiedName~TopP3HelloWorldLpduHumanTests'
$Catalog = 'FullyQualifiedName~ScenarioCatalogTests'
$Buckets = @(
    @{ Name = 'hello-sprinting'; Terms = @("$HelloWorldHumans&Name~Sprinting"); Seconds = 367; Human = $true; Phase = 'P3' }
    @{ Name = 'hello-early'; Terms = @("$HelloWorldHumans&Name~Early"); Seconds = 366; Human = $true; Phase = 'P3' }
    @{ Name = 'hello-lanes'; Terms = @("$HelloWorldHumans&Name~Lanes"); Seconds = 372; Human = $true; Phase = 'P3' }
    @{ Name = 'hello-straight'; Terms = @("$HelloWorldHumans&Name~Straight"); Seconds = 364; Human = $true; Phase = 'P3' }
    @{ Name = 'hello-curving'; Terms = @("$HelloWorldHumans&Name~Curving"); Seconds = 368; Human = $true; Phase = 'P3' }
    @{ Name = 'hello-stretching'; Terms = @("$HelloWorldHumans&Name~Stretching"); Seconds = 364; Human = $true; Phase = 'P3' }
    @{ Name = 'p3-intermission-human'; Terms = @('FullyQualifiedName~TopP3IntermissionLpduHumanTests'); Seconds = 140; Human = $true; Phase = 'P3' }
    @{ Name = 'p1-loop-human'; Terms = @('FullyQualifiedName~TopP1OmegaLpduHumanTests&Name~ProgramLoop'); Seconds = 360; Human = $true; Phase = 'P1' }
    @{ Name = 'p1-pantokrator-human'; Terms = @('FullyQualifiedName~TopP1OmegaLpduHumanTests&Name~Pantokrator'); Seconds = 235; Human = $true; Phase = 'P1' }
    @{ Name = 'p1-whole-human'; Terms = @('FullyQualifiedName~TopP1OmegaLpduHumanTests&Name~WholePhase'); Seconds = 110; Human = $true; Phase = 'P1' }
    @{ Name = 'p1'; Terms = @('FullyQualifiedName~AnoMech.Tests.TopP1&FullyQualifiedName!~HumanTests'); Seconds = 45; Phase = 'P1' }
    @{ Name = 'p2-human'; Terms = @('FullyQualifiedName~TopP2OmegaMFLpduHumanTests'); Seconds = 95; Human = $true; Phase = 'P2' }
    @{ Name = 'p4-human'; Terms = @('FullyQualifiedName~TopP4BlueScreenLpduHumanTests'); Seconds = 136; Human = $true; Phase = 'P4' }
    @{ Name = 'p5-delta-human'; Terms = @('FullyQualifiedName~TopP5DeltaLpduHumanTests'); Seconds = 245; Human = $true; Phase = 'P5' }
    @{ Name = 'p5-delta-margin'; Terms = @('FullyQualifiedName~TopP5DeltaLpduMarginTests'); Seconds = 239; Phase = 'P5' }
    @{ Name = 'p5-omega-human'; Terms = @('FullyQualifiedName~TopP5OmegaLpduHumanTests'); Seconds = 179; Human = $true; Phase = 'P5' }
    @{ Name = 'p5-omega-margin'; Terms = @('FullyQualifiedName~TopP5OmegaLpduMarginTests'); Seconds = 87; Phase = 'P5' }
    @{ Name = 'p6-human'; Terms = @('FullyQualifiedName~TopP6Gauntlet&FullyQualifiedName~HumanTests'); Seconds = 259; Human = $true; Phase = 'P6' }
    @{ Name = 'p6-margin'; Terms = @('FullyQualifiedName~TopP6Gauntlet&FullyQualifiedName~MarginTests'); Seconds = 55; Phase = 'P6' }
    @{ Name = 'tea-p1-human'; Terms = @('FullyQualifiedName~TeaP1LimitCutLpduHumanTests'); Seconds = 683; Human = $true; Phase = 'TeaP1' }
    @{ Name = 'tea-p1-protean-human'; Terms = @('FullyQualifiedName~TeaP1LivingLiquidProtean1LpduHumanTests'); Seconds = 129; Human = $true; Phase = 'TeaP1' }
    @{ Name = 'tea-p1-pull-human'; Terms = @('FullyQualifiedName~TeaP1LivingLiquidPullLpduHumanTests'); Seconds = 257; Human = $true; Phase = 'TeaP1' }
    @{ Name = 'tea-p1-cascade-human'; Terms = @('FullyQualifiedName~TeaP1LivingLiquidCascade2LpduHumanTests'); Seconds = 242; Human = $true; Phase = 'TeaP1' }
    @{ Name = 'tea-p1-liquid'; Terms = @('FullyQualifiedName~TeaP1LivingLiquid&FullyQualifiedName!~HumanTests'); Seconds = 136; Phase = 'TeaP1' }
    @{ Name = 'tea-p2-jump-human'; Terms = @('FullyQualifiedName~TeaP2BjccSuperJumpLpduHumanTests'); Seconds = 30; Human = $true; Phase = 'TeaP2' }
    @{ Name = 'tea-p2-chakrams-human'; Terms = @('FullyQualifiedName~TeaP2BjccChakramsLpduHumanTests'); Seconds = 121; Human = $true; Phase = 'TeaP2' }
    @{ Name = 'tea-p2-missile-human'; Terms = @('FullyQualifiedName~TeaP2BjccMissileCommandLpduHumanTests'); Seconds = 85; Human = $true; Phase = 'TeaP2' }
    @{ Name = 'tea-p2-verdict-human'; Terms = @('FullyQualifiedName~TeaP2BjccVerdictLpduHumanTests'); Seconds = 195; Human = $true; Phase = 'TeaP2' }
    @{ Name = 'tea-p2-whole-human'; Terms = @('FullyQualifiedName~TeaP2BjccWholeRunLpduHumanTests'); Seconds = 63; Human = $true; Phase = 'TeaP2' }
    @{ Name = 'tea-p2-bjcc'; Terms = @('FullyQualifiedName~TeaP2&FullyQualifiedName!~HumanTests'); Seconds = 104; Phase = 'TeaP2' }
    @{ Name = 'tea-p3-wormhole-human'; Terms = @('FullyQualifiedName~TeaP3WormholeLpduHumanTests'); Seconds = 18; Human = $true; Phase = 'TeaP3' }
    @{ Name = 'tea-p3-human'; Terms = @('FullyQualifiedName~TeaP3AlexanderPrimeLpduHumanTests'); Seconds = 85; Human = $true; Phase = 'TeaP3' }
    @{ Name = 'tea-p3'; Terms = @('FullyQualifiedName~TeaP3AlexanderPrime&FullyQualifiedName!~HumanTests'); Seconds = 57; Phase = 'TeaP3' }
    @{ Name = 'tea-p4-finalword-human'; Terms = @('FullyQualifiedName~TeaP4PerfectAlexanderFinalWordLpduHumanTests'); Seconds = 57; Human = $true; Phase = 'TeaP4' }
    @{ Name = 'tea-p4-alpha-human'; Terms = @('FullyQualifiedName~TeaP4PerfectAlexanderAlphaLpduHumanTests'); Seconds = 93; Human = $true; Phase = 'TeaP4' }
    @{ Name = 'tea-p4-beta-human'; Terms = @('FullyQualifiedName~TeaP4PerfectAlexanderBetaLpduHumanTests'); Seconds = 105; Human = $true; Phase = 'TeaP4' }
    @{ Name = 'tea-p4'; Terms = @('FullyQualifiedName~TeaP4&FullyQualifiedName!~HumanTests'); Seconds = 84; Phase = 'TeaP4' }
    @{ Name = 'uwu-p4-human'; Terms = @('FullyQualifiedName~UwuP4UltimaLpduHumanTests'); Seconds = 826; Human = $true; Phase = 'Uwu' }
    @{ Name = 'uwu-human'; Terms = @('FullyQualifiedName~AnoMech.Tests.Uwu&FullyQualifiedName~HumanTests&FullyQualifiedName!~UwuP4UltimaLpduHumanTests'); Seconds = 202; Human = $true; Phase = 'Uwu' }
    @{ Name = 'uwu'; Terms = @('FullyQualifiedName~AnoMech.Tests.Uwu&FullyQualifiedName!~HumanTests'); Seconds = 9; Phase = 'Uwu' }
    @{ Name = 'ucob'; Terms = @('FullyQualifiedName~AnoMech.Tests.Ucob'); Seconds = 218; Phase = 'Ucob' }
    @{ Name = 'fru'; Terms = @('FullyQualifiedName~AnoMech.Tests.Fru'); Seconds = 250; Phase = 'Fru' }
    @{ Name = 'dmu'; Terms = @('FullyQualifiedName~AnoMech.Tests.Umad'); Seconds = 135; Phase = 'Dmu' }
    @{ Name = 'dsr-p1-human'; Terms = @('FullyQualifiedName~DsrP1TheVaultLpduHumanTests'); Seconds = 118; Human = $true; Phase = 'DsrP1' }
    @{ Name = 'dsr-p2-human'; Terms = @('FullyQualifiedName~DsrP2KingThordanLpduHumanTests'); Seconds = 266; Human = $true; Phase = 'DsrP2' }
    @{ Name = 'dsr-p3-human'; Terms = @('FullyQualifiedName~DsrP3NidhoggLpduHumanTests'); Seconds = 149; Human = $true; Phase = 'DsrP3' }
    @{ Name = 'dsr-p4-human'; Terms = @('FullyQualifiedName~DsrP4EyesLpduHumanTests'); Seconds = 176; Human = $true; Phase = 'DsrP4' }
    @{ Name = 'dsr-rewind-human'; Terms = @('FullyQualifiedName~DsrRewindLpduHumanTests'); Seconds = 64; Human = $true; Phase = 'DsrRewind' }
    @{ Name = 'dsr-p5-human'; Terms = @('FullyQualifiedName~DsrP5KingThordanLpduHumanTests'); Seconds = 313; Human = $true; Phase = 'DsrP5' }
    @{ Name = 'dsr-p6-human'; Terms = @('FullyQualifiedName~DsrP6NidhoggHraesvelgrLpduHumanTests'); Seconds = 172; Human = $true; Phase = 'DsrP6' }
    @{ Name = 'dsr-p7-human'; Terms = @('FullyQualifiedName~DsrP7DragonKingLpduHumanTests'); Seconds = 195; Human = $true; Phase = 'DsrP7' }
    @{ Name = 'dsr'; Terms = @('FullyQualifiedName~AnoMech.Tests.Dsr&FullyQualifiedName!~HumanTests'); Seconds = 129; Phase = 'Dsr' }
    @{ Name = 'ass-silkie-human'; Terms = @('FullyQualifiedName~AssSilkiePartyFinderHumanTests'); Seconds = 116; Human = $true; Phase = 'Ass' }
    @{ Name = 'ass-gladiator-human'; Terms = @('FullyQualifiedName~AssGladiatorPartyFinderHumanTests'); Seconds = 61; Human = $true; Phase = 'Ass' }
    @{ Name = 'ass-zeless-human'; Terms = @('FullyQualifiedName~AssZelessGahPartyFinderHumanTests'); Seconds = 700; Human = $true; Phase = 'Ass' }
    @{ Name = 'ass'; Terms = @('FullyQualifiedName~AnoMech.Tests.Ass&FullyQualifiedName!~HumanTests'); Seconds = 26; Phase = 'Ass' }
    @{ Name = 'amr-shishio-human'; Terms = @('FullyQualifiedName~AmrShishioPartyFinderHumanTests'); Seconds = 600; Human = $true; Phase = 'Amr' }
    @{ Name = 'amr-gorai-human'; Terms = @('FullyQualifiedName~AmrGoraiPartyFinderHumanTests'); Seconds = 830; Human = $true; Phase = 'Amr' }
    @{ Name = 'amr-moko-human'; Terms = @('FullyQualifiedName~AmrMokoPartyFinderHumanTests'); Seconds = 760; Human = $true; Phase = 'Amr' }
    @{ Name = 'amr'; Terms = @('FullyQualifiedName~AnoMech.Tests.Amr&FullyQualifiedName!~HumanTests'); Seconds = 40; Phase = 'Amr' }
    @{ Name = 'aai-ketuduke-human'; Terms = @('FullyQualifiedName~AaiKetudukePartyFinderHumanTests'); Seconds = 600; Human = $true; Phase = 'Aai' }
    @{ Name = 'aai-lala-human'; Terms = @('FullyQualifiedName~AaiLalaPartyFinderHumanTests'); Seconds = 800; Human = $true; Phase = 'Aai' }
    @{ Name = 'aai-statice-human'; Terms = @('FullyQualifiedName~AaiStaticePartyFinderHumanTests'); Seconds = 740; Human = $true; Phase = 'Aai' }
    @{ Name = 'aai'; Terms = @('FullyQualifiedName~AnoMech.Tests.Aai&FullyQualifiedName!~HumanTests'); Seconds = 40; Phase = 'Aai' }
    @{ Name = 'amt-darya-human'; Terms = @('FullyQualifiedName~AmtDaryaPartyFinderHumanTests'); Seconds = 900; Human = $true; Phase = 'Amt' }
    @{ Name = 'amt-swordmaster-human'; Terms = @('FullyQualifiedName~AmtSwordmasterPartyFinderHumanTests'); Seconds = 1100; Human = $true; Phase = 'Amt' }
    @{ Name = 'amt-pari-human'; Terms = @('FullyQualifiedName~AmtPariPartyFinderHumanTests'); Seconds = 700; Human = $true; Phase = 'Amt' }
    @{ Name = 'amt'; Terms = @('FullyQualifiedName~AnoMech.Tests.Amt&FullyQualifiedName!~HumanTests'); Seconds = 140; Phase = 'Amt' }
    @{ Name = 'tfv-human'; Terms = @('FullyQualifiedName~TfvPartyFinderHumanTests'); Seconds = 900; Human = $true; Phase = 'Tfv' }
    @{ Name = 'tfv'; Terms = @('FullyQualifiedName~AnoMech.Tests.Tfv&FullyQualifiedName!~HumanTests'); Seconds = 90; Phase = 'Tfv' }
    @{ Name = 'debug-bot-replay'; Terms = @('FullyQualifiedName~DebugBotReplayTests'); Seconds = 90 }
    @{ Name = 'peer-parity'; Terms = @('FullyQualifiedName~PeerParityTests'); Seconds = 49 }
    @{ Name = 'catalog-dmu'; Terms = @("$Catalog&Name~Dancing"); Seconds = 125; Seeds = 'SunnySeeds'; Phase = 'Dmu' }
    @{ Name = 'catalog-top'; Terms = @("$Catalog&Name~Protocol"); Seconds = 78; Seeds = 'SunnySeeds' }
    @{ Name = 'catalog-fru'; Terms = @("$Catalog&Name~Futures&Name!~Replay"); Seconds = 47; Seeds = 'SunnySeeds'; Phase = 'Fru' }
    @{ Name = 'catalog-tea'; Terms = @("$Catalog&Name~Alexander&Name!~Replay"); Seconds = 52; Seeds = 'SunnySeeds' }
    @{ Name = 'catalog-uwu'; Terms = @("$Catalog&Name~Refrain&Name!~Replay"); Seconds = 129; Seeds = 'SunnySeeds'; Phase = 'Uwu' }
    @{ Name = 'catalog-ucob'; Terms = @("$Catalog&Name~Unending&Name!~Replay"); Seconds = 80; Seeds = 'SunnySeeds'; Phase = 'Ucob' }
    @{ Name = 'catalog-dsr'; Terms = @("$Catalog&Name~Reprise&Name!~Replay"); Seconds = 95; Seeds = 'SunnySeeds' }
    @{ Name = 'catalog-ass'; Terms = @("$Catalog&Name~Subterrane&Name!~Replay"); Seconds = 33; Seeds = 'SunnySeeds'; Phase = 'Ass' }
    @{ Name = 'catalog-amr'; Terms = @("$Catalog&Name~Rokkon&Name!~Replay"); Seconds = 25; Seeds = 'SunnySeeds'; Phase = 'Amr' }
    @{ Name = 'catalog-aai'; Terms = @("$Catalog&Name~Aloalo&Name!~Replay"); Seconds = 25; Seeds = 'SunnySeeds'; Phase = 'Aai' }
    @{ Name = 'catalog-amt'; Terms = @("$Catalog&Name~Merchant&Name!~Replay"); Seconds = 30; Seeds = 'SunnySeeds'; Phase = 'Amt' }
    @{ Name = 'catalog-tfv'; Terms = @("$Catalog&Name~Verse&Name!~Replay"); Seconds = 25; Seeds = 'SunnySeeds'; Phase = 'Tfv' }
    @{ Name = 'catalog-other'; Terms = @("$Catalog&Name!~Dancing&Name!~Protocol&Name!~Futures&Name!~Alexander&Name!~Refrain&Name!~Unending&Name!~Reprise&Name!~Subterrane&Name!~Rokkon&Name!~Aloalo&Name!~Merchant&Name!~Verse&Name!~Replay"); Seconds = 0; Seeds = 'SunnySeeds' }
    @{ Name = 'pause'; Terms = @('FullyQualifiedName~GamePauseTests'); Seconds = 91; Seeds = 'PauseSeeds' }
    @{ Name = 'rest'; Terms = @(); Seconds = 420; QuickSeconds = 396 }
)

# Heavy human suites: every seat scripted through every roll.
$HumanSuites = 'FullyQualifiedName~HumanTests'

# Upstream's tests every run leaves out, for a fault of upstream's own; a plain dotnet test still runs them. None now:
# FRU P3 Ultimate Relativity's NA strat, which loses a bot to Sinbound Meltdown in about 1 seed in 1,500, is off the
# menu, so no sunny day or pause sweep plays it. Its scenario tests stay in and meet the same death about 1 gate in 270:
# a gate that fails on one of them with it is run again.
$LeftOut = @()

# A phase's own classes, and the catalog-wide tests' cases for its scenarios ("The Omega Protocol - P3 ..."). TEA's P3 and
# P4 have their own: their classes are TeaP3* (upstream Wormhole's, off the menu, and Alexander Prime's) and TeaP4*, the family pieces'
# (TeaPlaintsTests and the like) left out, and each tea-p3-* and tea-p4-* bucket carries its phase as TOP's buckets carry
# theirs. TEA's other buckets carry their phase too (TeaP1, TeaP2), as UCoB's, UWU's, FRU's, DMU's, ASS's, AMR's, AAI's, AMT's and TFV's carry
# theirs (Ucob, Uwu, Fru, Dmu, Ass, Amr, Aai, Amt, Tfv, their sunny days included), which no -Phase offers, so they drop out of every phase's run. DSR's phases are
# all offered, each with its human suite's bucket; the 'dsr' bucket, every other Dsr class, carries Dsr, so a phase's
# run takes that phase's classes with the rest.
$PhaseTerms = @{
    P1 = @('FullyQualifiedName~AnoMech.Tests.TopP1', 'Name~Protocol&Name~P1')
    P2 = @('FullyQualifiedName~AnoMech.Tests.TopP2', 'Name~Protocol&Name~P2')
    P3 = @('FullyQualifiedName~AnoMech.Tests.TopP3', 'Name~Protocol&Name~P3')
    P4 = @('FullyQualifiedName~AnoMech.Tests.TopP4', 'Name~Protocol&Name~P4')
    P5 = @('FullyQualifiedName~AnoMech.Tests.TopP5', 'Name~Protocol&Name~P5')
    P6 = @('FullyQualifiedName~AnoMech.Tests.TopP6', 'Name~Protocol&Name~P6')
    TeaP3 = @('FullyQualifiedName~AnoMech.Tests.TeaP3', 'Name~Alexander&Name~Prime')
    TeaP4 = @('FullyQualifiedName~AnoMech.Tests.TeaP4', 'Name~Perfect&Name~Alexander')
    DsrP1 = @('FullyQualifiedName~AnoMech.Tests.DsrP1', 'Name~Reprise&Name~P1')
    DsrP2 = @('FullyQualifiedName~AnoMech.Tests.DsrP2', 'Name~Reprise&Name~P2')
    DsrP3 = @('FullyQualifiedName~AnoMech.Tests.DsrP3', 'Name~Reprise&Name~P3')
    DsrP4 = @('FullyQualifiedName~AnoMech.Tests.DsrP4', 'Name~Reprise&Name~P4')
    DsrRewind = @('FullyQualifiedName~AnoMech.Tests.DsrRewind', 'Name~Reprise&Name~Rewind')
    DsrP5 = @('FullyQualifiedName~AnoMech.Tests.DsrP5', 'Name~Reprise&Name~P5')
    DsrP6 = @('FullyQualifiedName~AnoMech.Tests.DsrP6', 'Name~Reprise&Name~P6')
    DsrP7 = @('FullyQualifiedName~AnoMech.Tests.DsrP7', 'Name~Reprise&Name~P7')
}

function Find-Tool([string]$name, [string]$fallback) {
    $cmd = Get-Command $name -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    if (Test-Path $fallback) { return $fallback }
    throw "$name not found."
}

function Write-Utf8([string]$path, [string]$text) {
    [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding $false))
}

function Get-Negation([string]$term) {
    $atoms = foreach ($atom in $term -split '&') {
        if ($atom -notmatch '^(\w+)(!?)([~=])([^\s&|()!]+)$') { throw "Filter atom '$atom' isn't Property~Value, Property=Value or a negation." }
        '{0}{1}{2}{3}' -f $Matches[1], $(if ($Matches[2]) { '' } else { '!' }), $Matches[3], $Matches[4]
    }
    '(' + ($atoms -join '|') + ')'
}

function Get-AnyOf([string[]]$terms) {
    '(' + (($terms | ForEach-Object { "($_)" }) -join '|') + ')'
}

function Get-RunParameter([string]$name) {
    $node = @(([xml](Get-Content -Raw $RunSettings)).RunSettings.TestRunParameters.Parameter | Where-Object { $_.name -eq $name })[0]
    if (-not $node) { throw "$RunSettings sets no $name." }
    [int]$node.value
}

function Get-Seconds($bucket) {
    if ($Phase -and $bucket.Phase -and $bucket.Phase -ne $Phase) { return 0.0 }
    if ($quick -and $bucket.Human) { return 0.0 }
    $seconds = if ($quick -and $bucket.ContainsKey('QuickSeconds')) { $bucket.QuickSeconds } else { $bucket.Seconds }
    if ($bucket.Seeds) { $seconds = $seconds * $seeds[$bucket.Seeds] / $defaultSeeds[$bucket.Seeds] }
    [double]$seconds
}

# The heaviest bucket goes onto the lightest shard, again and again. The shard holding the rest goes last: its filter
# is every other shard's terms negated. A bucket that has nothing to run in this preset is left to the rest.
function Get-Plan([int]$count) {
    $shards = @(for ($i = 0; $i -lt $count; $i++) { [pscustomobject]@{ Buckets = New-Object Collections.Generic.List[object]; Seconds = 0.0 } })
    $order = @(for ($i = 0; $i -lt $Buckets.Count; $i++) {
            [pscustomobject]@{ Index = $i; Bucket = $Buckets[$i]; Seconds = Get-Seconds $Buckets[$i] }
        }) | Where-Object { $_.Seconds -gt 0 -or $_.Bucket.Terms.Count -eq 0 } |
        Sort-Object @{ Expression = 'Seconds'; Descending = $true }, @{ Expression = 'Index'; Descending = $false }
    foreach ($item in $order) {
        $lightest = $shards[0]
        foreach ($shard in $shards) { if ($shard.Seconds -lt $lightest.Seconds) { $lightest = $shard } }
        $lightest.Buckets.Add($item.Bucket)
        $lightest.Seconds += $item.Seconds
    }
    $rest = @($shards | Where-Object { @($_.Buckets | Where-Object { $_.Terms.Count -eq 0 }).Count -gt 0 })[0]
    @($shards | Where-Object { $_ -ne $rest -and $_.Buckets.Count -gt 0 }) + @($rest)
}

function Get-Terms($shard) { @($shard.Buckets | ForEach-Object { $_.Terms }) }

function Get-ShardFilter([object[]]$plan, [int]$index, [string[]]$restrictions) {
    $parts = @()
    if ($index -lt $plan.Count - 1) { $parts += Get-AnyOf (Get-Terms $plan[$index]) }
    for ($j = 0; $j -lt $index; $j++) { foreach ($term in (Get-Terms $plan[$j])) { $parts += Get-Negation $term } }
    $parts += $restrictions
    $parts -join '&'
}

function Quote([string]$argument) {
    if ($argument -notmatch '[\s"]') { return $argument }
    '"' + ($argument -replace '(\\*)"', '$1$1\"' -replace '(\\+)$', '$1$1') + '"'
}

function New-RunSettings([hashtable]$parameters, [string]$path) {
    $xml = [xml](Get-Content -Raw $RunSettings)
    $list = $xml.RunSettings.TestRunParameters
    foreach ($name in $parameters.Keys) {
        $node = @($list.Parameter | Where-Object { $_.name -eq $name })[0]
        if (-not $node) {
            $node = $xml.CreateElement('Parameter')
            $node.SetAttribute('name', $name)
            [void]$list.AppendChild($node)
        }
        $node.SetAttribute('value', [string]$parameters[$name])
    }
    $xml.Save($path)
}

# A process writes its trx even when its filter matches nothing, so a missing one means it broke.
function Read-Trx([string]$path) {
    $result = [ordered]@{
        Read = $false; Total = 0; Passed = 0; Failed = 0; Skipped = 0
        Failures = New-Object Collections.Generic.List[string]
        Tests = New-Object 'Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    }
    if (-not (Test-Path $path)) { return $result }
    try { $trx = [xml](Get-Content -Raw -Encoding UTF8 $path) } catch { return $result }
    $result.Read = $true
    $counters = $trx.TestRun.ResultSummary.Counters
    $result.Total = [int]$counters.total
    $result.Passed = [int]$counters.passed
    $result.Failed = [int]$counters.failed + [int]$counters.error + [int]$counters.timeout + [int]$counters.aborted
    $result.Skipped = $result.Total - $result.Passed - $result.Failed
    $classes = @{}
    foreach ($test in @($trx.TestRun.TestDefinitions.UnitTest)) { if ($test) { $classes[$test.id] = $test.TestMethod.className } }
    foreach ($run in @($trx.TestRun.Results.UnitTestResult)) {
        if (-not $run) { continue }
        $name = '{0}.{1}' -f $classes[$run.testId], $run.testName
        [void]$result.Tests.Add($name)
        if ($run.outcome -in 'Failed', 'Error', 'Timeout', 'Aborted') { $result.Failures.Add($name) }
    }
    $result
}

# Why a finished process can't count as green, past the failed tests its trx names. The NUnit adapter only warns when
# it can't load the test assembly, and that process then exits 0 with a trx of no tests: in a full or quick run every
# process holds tests, so there one that ran none is broken.
function Get-Trouble($run, [bool]$mustRunTests) {
    if (-not $run.Trx.Read) { return "exited $($run.Exit) with no readable trx" }
    if ($run.Trx.Failures.Count -eq 0 -and ($run.Exit -ne 0 -or $run.Trx.Failed -gt 0)) {
        return "exited $($run.Exit) counting $($run.Trx.Failed) failed but naming no failed test"
    }
    if ($mustRunTests -and $run.Trx.Total -eq 0) { return 'ran no tests' }
}

function Format-Span([TimeSpan]$span) { '{0}:{1:00}' -f [int][Math]::Floor($span.TotalMinutes), $span.Seconds }

if ($Preset -eq 'phase' -and -not $Phase) { throw '-Preset phase needs -Phase P1, P2, P3, P4, P5, P6, TeaP3, TeaP4, DsrP1 to DsrP7 or DsrRewind.' }
if ($Phase -and $Preset -eq 'full') { $Preset = 'phase' }
$quick = $Preset -eq 'quick'
# Windows PowerShell 5.1 has no $IsWindows; pwsh has it on every platform.
$OnWindows = $PSVersionTable.PSEdition -eq 'Desktop' -or $IsWindows
if ($null -eq $Affinity) {
    $Affinity = if ($OnWindows) { '0xF0' } else { '0x{0:X}' -f (([int64]1 -shl [Math]::Min(62, [Environment]::ProcessorCount)) - 1) }
}
$label = "$Preset$(if ($Phase) { " $Phase" })"

$mask = if ($Affinity -is [string]) { [Convert]::ToInt64(($Affinity -replace '^0[xX]', ''), 16) } else { [int64]$Affinity }
$cpus = @(0..([Environment]::ProcessorCount - 1) | Where-Object { $mask -band ([int64]1 -shl $_) })
if ($mask -le 0 -or $mask -ge ([int64]1 -shl [Math]::Min(62, [Environment]::ProcessorCount))) {
    throw "-Affinity $Affinity isn't a mask of this PC's $([Environment]::ProcessorCount) CPUs."
}
if (-not $PSBoundParameters.ContainsKey('Shards')) { $Shards = $cpus.Count }

$defaultSeeds = @{ SunnySeeds = Get-RunParameter 'SunnySeeds'; PauseSeeds = Get-RunParameter 'PauseSeeds' }
$seeds = $defaultSeeds.Clone()
$parameters = @{}
$restrictions = @($LeftOut | ForEach-Object { Get-Negation $_ })
if ($quick) {
    $restrictions += Get-Negation $HumanSuites
    $parameters.SunnySeeds = 4
    $parameters.PauseSeeds = 1
}
if ($Phase) { $restrictions += Get-AnyOf $PhaseTerms[$Phase] }
if ($PSBoundParameters.ContainsKey('SunnySeeds')) { $parameters.SunnySeeds = $SunnySeeds }
foreach ($name in $parameters.Keys) { $seeds[$name] = $parameters[$name] }

$shardPlan = @(Get-Plan $Shards)
if ($Plan) {
    for ($i = 0; $i -lt $shardPlan.Count; $i++) {
        $filter = Get-ShardFilter $shardPlan $i $restrictions
        Write-Host ('shard{0}  ~{1:F0}s  {2}' -f ($i + 1), $shardPlan[$i].Seconds, (($shardPlan[$i].Buckets | ForEach-Object { $_.Name }) -join ', '))
        Write-Host "  $(if ($filter) { $filter } else { '(no filter: every test)' })"
    }
    exit 0
}

$git = Find-Tool 'git' 'C:\Program Files\Git\cmd\git.exe'
$dotnet = Find-Tool 'dotnet' 'C:\Program Files\dotnet\dotnet.exe'
$stampable = $Preset -eq 'full' -and -not $PSBoundParameters.ContainsKey('SunnySeeds') -and -not $NoBuild
if ($Preset -eq 'full' -and (Test-Path $Stamp)) { Remove-Item -Force $Stamp }

$results = Join-Path $Runs ('{0:yyyyMMdd-HHmmss}-{1}' -f (Get-Date), ($label -replace ' ', '-'))
New-Item -ItemType Directory -Force $results | Out-Null
Get-ChildItem $Runs -Directory | Sort-Object Name -Descending | Select-Object -Skip $KeepRuns |
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
$settings = $null
if ($parameters.Count -gt 0) {
    $settings = Join-Path $results 'test.runsettings'
    New-RunSettings $parameters $settings
}

function New-Run([string]$name, [string]$what, [string[]]$arguments, [string[]]$runSettings = @()) {
    $all = $arguments + @('--disable-build-servers', '--logger', "trx;LogFileName=$name.trx", '--results-directory', (Join-Path $results $name))
    if ($runSettings.Count -gt 0) { $all += @('--') + $runSettings }
    [pscustomobject]@{
        Name      = $name
        What      = $what
        Arguments = $all
        Trx       = Join-Path $results "$name\$name.trx"
        Log       = Join-Path $results "$name.log"
    }
}

$planned = New-Object Collections.Generic.List[object]
for ($i = 0; $i -lt $shardPlan.Count; $i++) {
    $arguments = @('test', $TestProject, '--no-build')
    $filter = Get-ShardFilter $shardPlan $i $restrictions
    if ($filter) { $arguments += @('--filter', $filter) }
    if ($settings) { $arguments += @('--settings', $settings) }
    # Past this many selected tests (2000 by default) the NUnit adapter runs the whole assembly and only drops the
    # others' results.
    $planned.Add((New-Run "shard$($i + 1)" (($shardPlan[$i].Buckets | ForEach-Object { $_.Name }) -join ', ') $arguments @('NUnit.AssemblySelectLimit=1000000')))
}
if (-not $Phase) { $planned.Add((New-Run 'relay' 'AnoMech.Relay.Tests' @('test', $RelayProject, '--no-build'))) }

$self = [Diagnostics.Process]::GetCurrentProcess()
$saved = @{ Priority = $self.PriorityClass; Affinity = $self.ProcessorAffinity }
$running = @()
$done = @()
$exitCode = 1
$wall = [Diagnostics.Stopwatch]::StartNew()
try {
    # Before its first process, git included, so every process it starts is born at Idle on the mask.
    $self.ProcessorAffinity = [IntPtr]$mask
    $self.PriorityClass = [Diagnostics.ProcessPriorityClass]::Idle
    $where = "at Idle on CPUs $($cpus -join ',') (0x$('{0:X}' -f $mask))"
    $commit = (& $git -C $Root rev-parse HEAD).Trim()
    $dirty = [bool](& $git -C $Root status --porcelain)

    if (-not $NoBuild) {
        Write-Host "Building $(Split-Path -Leaf $Root) @ $($commit.Substring(0, 7))$(if ($dirty) { ' (uncommitted changes)' }) $where"
        # Optimized, as publish.ps1's Release build is, still in Debug so the DEBUG-only code is tested: the tests run
        # more than twice as fast. An incremental build wouldn't notice the switch in a tree built without it.
        & $dotnet build (Join-Path $Root 'AnoMech.sln') -nologo -v:minimal "-m:$($cpus.Count)" --disable-build-servers --no-incremental -p:Optimize=true
        if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    }

    Write-Host "Running $($planned.Count) processes at once, $where ($label)"
    foreach ($next in $planned) {
        $process = Start-Process -FilePath $dotnet -ArgumentList (($next.Arguments | ForEach-Object { Quote $_ }) -join ' ') `
            -NoNewWindow -PassThru -RedirectStandardOutput $next.Log -RedirectStandardError "$($next.Log).err"
        $null = $process.Handle
        $running += [pscustomobject]@{ Run = $next; Process = $process; Clock = [Diagnostics.Stopwatch]::StartNew() }
    }
    while ($running.Count -gt 0) {
        Start-Sleep -Milliseconds 500
        foreach ($shard in @($running | Where-Object { $_.Process.HasExited })) {
            $shard.Clock.Stop()
            $run = [pscustomobject]@{
                Name = $shard.Run.Name; Log = $shard.Run.Log; Exit = $shard.Process.ExitCode; Time = $shard.Clock.Elapsed
                Trx = Read-Trx $shard.Run.Trx; Trouble = $null
            }
            $run.Trouble = Get-Trouble $run (-not $Phase)
            $done += $run
            $running = @($running | Where-Object { $_ -ne $shard })
            $state = if ($run.Trx.Failures.Count -eq 0 -and -not $run.Trouble) { 'ok' } else { 'FAILED' }
            Write-Host ('  {0,-7} {1,-6} {2,5} passed {3,3} failed {4,3} skipped in {5,6}  {6}' -f $run.Name, $state, $run.Trx.Passed, $run.Trx.Failed, $run.Trx.Skipped, (Format-Span $run.Time), $shard.Run.What)
        }
    }
    $wall.Stop()

    $failures = @($done | ForEach-Object { $_.Trx.Failures })
    $troubled = @($done | Where-Object { $_.Trouble })
    $seen = New-Object 'Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    $twice = @($done | ForEach-Object { $_.Trx.Tests } | Where-Object { -not $seen.Add($_) })
    $total = ($done | ForEach-Object { $_.Trx.Total } | Measure-Object -Sum).Sum
    $passed = ($done | ForEach-Object { $_.Trx.Passed } | Measure-Object -Sum).Sum
    $skipped = ($done | ForEach-Object { $_.Trx.Skipped } | Measure-Object -Sum).Sum
    $ranAnoMech = [int](@($done | Where-Object { $_.Name -ne 'relay' }) | ForEach-Object { $_.Trx.Total } | Measure-Object -Sum).Sum

    Write-Host ''
    Write-Host "$label @ $($commit.Substring(0, 7)): $passed passed, $($failures.Count) failed, $skipped skipped of $total in $(Format-Span $wall.Elapsed) ($($planned.Count) processes on $($cpus.Count) CPUs)"
    foreach ($failure in $failures | Select-Object -First 50) { Write-Host "  failed: $failure" -ForegroundColor Red }
    foreach ($run in $troubled) { Write-Host "  $($run.Name) $($run.Trouble): see $($run.Log)" -ForegroundColor Red }
    if ($ranAnoMech -eq 0) { Write-Host '  AnoMech.Tests ran no tests' -ForegroundColor Red }
    foreach ($test in $twice | Select-Object -First 20) { Write-Host "  ran in more than one shard: $test" -ForegroundColor Red }
    Write-Host "  logs and results: $results"

    $green = $failures.Count -eq 0 -and $troubled.Count -eq 0 -and $twice.Count -eq 0 -and $ranAnoMech -gt 0
    if ($green -and $stampable) {
        $now = (& $git -C $Root rev-parse HEAD).Trim()
        $stillClean = -not (& $git -C $Root status --porcelain)
        if ($dirty -or -not $stillClean -or $now -ne $commit) {
            Write-Host '  no stamp: the tree had uncommitted changes, or HEAD moved during the run'
        }
        else {
            Write-Utf8 $Stamp "green $commit full`n"
            Write-Host "  stamped: green $commit full"
        }
    }
    if ($green) { $exitCode = 0 }
}
catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
}
finally {
    $ErrorActionPreference = 'Continue'
    foreach ($shard in $running) {
        if ($shard.Process.HasExited) { continue }
        if ($OnWindows) { & taskkill.exe /T /F /PID $shard.Process.Id 2>&1 | Out-Null } else { try { $shard.Process.Kill($true) } catch { } }
    }
    # Off Windows only root may raise a process's priority back, so a failed restore is let go.
    try { $self.PriorityClass = $saved.Priority } catch { }
    try { $self.ProcessorAffinity = $saved.Affinity } catch { }
    $ErrorActionPreference = 'Stop'
}
exit $exitCode
