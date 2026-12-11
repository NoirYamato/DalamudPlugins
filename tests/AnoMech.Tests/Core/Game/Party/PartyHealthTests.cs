using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Top;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// "Require healing" on TOP's table unless a test says otherwise. Hello, World takes 44,400 HP from anyone but a tank and
// 24,600 from a tank; Critical Error 47,700 and 25,000, a tank's own cooldowns taking 0.10 of a tank's. Max HP: a tank
// 116,454, a healer 74,178, a DPS 81,035; a heal of one potency gives back 28.7 HP. The player sits in the regen healer's
// seat on its job, everyone stands where the run seats them, and both healers' bots heal unless a test seats a human. A test that reads HP right after a hit takes the hit itself
// (PartyHealth.TakeHit) in the same event, before any bot healer can look.
public class PartyHealthTests
{
    private const uint HelloWorld = 0x7B55, CriticalError = 0x7B64, CosmoMeteor = 0x7BB4, Photon = 0x4837;
    private const float Tolerance = 0.0005f;

    private static readonly PartyDamage Top = TopPartyDamage.Table;
    private static readonly EnemyAction HelloWorldHit = new(HelloWorld) { Effects = [Damage()] };

    private static readonly TimelineRunOptions Healing = new() { PlayerRole = RegenHealer, UserActionsEnabled = true, Configure = c => c.EnableHealing = true };

    private static TimelineRunOptions HumanHealer(PartyRole seat) => Healing with { PlayerRole = seat, HumanPlayer = true };

    [Test]
    public void OffNoMemberKeepsHpAndAHitTakesNone()
    {
        bool? active = null;
        var hp = new Dictionary<PartyRole, float>();
        var run = TimelineRun.Execute(world =>
        {
            var alphaOmega = Spawn(world);
            world.Events.Add(1f, () => alphaOmega.Cast(HelloWorldHit));
            world.Events.Add(4f, () =>
            {
                active = world.Party.Health.Active;
                foreach (var role in PerRole.All) hp[role] = world.Party.Get(role)!.TracksHp ? 0f : world.Party.Get(role)!.Hp;
            });
        }, new TimelineRunOptions { UserActionsEnabled = true });

        Assert.That(run.Passed, run.ToString);
        Assert.That(active, Is.False);
        Assert.That(hp.Values, Is.All.EqualTo(1f), "no member tracks HP");
    }

    [Test]
    public void ItTakesResolveYourOwnActions()
    {
        bool? active = null;
        var run = TimelineRun.Execute(world => world.Events.Add(1f, () => active = world.Party.Health.Active),
            Healing with { UserActionsEnabled = false });

        Assert.That(run.Passed, run.ToString);
        Assert.That(active, Is.False);
    }

    // As "Require tank mitigation" holds only a player on a tank's job, this holds only one on a healer's.
    [Test]
    public void ItHoldsOnlyAPlayerOnAHealersJob()
    {
        bool? active = null;
        var run = TimelineRun.Execute(world => world.Events.Add(1f, () => active = world.Party.Health.Active),
            Healing with { PlayerRole = MainTank, HumanPlayer = true });

        Assert.That(run.Passed, run.ToString);
        Assert.That(active, Is.False);
    }

    [Test]
    public void AHitTakesItsShareOfEachMembersMaxHp()
    {
        var hp = TakeAndRead(HelloWorld);

        Assert.Multiple(() =>
        {
            Assert.That(hp[MainTank], Is.EqualTo(1f - 24_600f / Top.TankMaxHp).Within(Tolerance), "a tank");
            Assert.That(hp[RegenHealer], Is.EqualTo(1f - 44_400f / Top.HealerMaxHp).Within(Tolerance), "a healer");
            Assert.That(hp[CasterDps], Is.EqualTo(1f - 44_400f / Top.DpsMaxHp).Within(Tolerance), "a DPS");
        });
    }

    // A tank, every one a bot, has the hit's own cooldowns up without pressing.
    [Test]
    public void ABotTankHasItsOwnCooldownsUp()
    {
        var hp = TakeAndRead(CriticalError);

        Assert.That(hp[MainTank], Is.EqualTo(1f - 25_000f * 0.9f / Top.TankMaxHp).Within(Tolerance));
    }

    [Test]
    public void AHealersMitigationTakesItsShareOffEveryone()
    {
        var hp = TakeAndRead(HelloWorld, HumanHealer(RegenHealer), before: world => Press(world, RegenHealer, 16536, RegenHealer));

        Assert.That(hp[CasterDps], Is.EqualTo(1f - 44_400f * 0.9f / Top.DpsMaxHp).Within(Tolerance), "Temperance");
    }

    // Adloquium banks 540 potency on its target; the hit spends it first, and the shield goes once it is spent.
    [Test]
    public void AShieldSoaksTheHitFirst()
    {
        var shieldUp = (bool?)null;
        var hp = TakeAndRead(HelloWorld, HumanHealer(ShieldHealer), before: world => Press(world, ShieldHealer, 185, CasterDps),
            after: world => shieldUp = world.Party.Get(CasterDps)!.HasStatus(297));

        Assert.That(hp[CasterDps], Is.EqualTo(1f - (44_400f - 540f * Top.HpPerPotency) / Top.DpsMaxHp).Within(Tolerance));
        Assert.That(shieldUp, Is.False, "Galvanize is spent");
    }

    [Test]
    public void AMembersHealGivesBackItsPotency()
    {
        var hp = TakeAndRead(HelloWorld, HumanHealer(RegenHealer), after: world => Press(world, RegenHealer, 135, CasterDps));

        Assert.That(hp[CasterDps], Is.EqualTo(1f - (44_400f - 800f * Top.HpPerPotency) / Top.DpsMaxHp).Within(Tolerance), "Cure II");
    }

    [Test]
    public void AMemberLeftAtNoHpDiesOfIt()
    {
        var run = TimelineRun.Execute(world =>
        {
            var alphaOmega = Spawn(world);
            world.Events.Add(1f, () =>
            {
                var caster = world.Party.Get(CasterDps)!;
                caster.SetHp(0.3f, 0f);
                alphaOmega.Cast(HelloWorldHit);
            });
        }, Healing);

        Assert.That(run.Deaths.Select(d => (d.Role, d.Cause.Contains(PartyHealth.RanOutOfHp))), Is.EqualTo(new[] { (CasterDps, true) }), run.ToString);
    }

    [Test]
    public void HolmgangHoldsItsTankAtOneHp()
    {
        var hp = -1f;
        var run = TimelineRun.Execute(world => world.Events.Add(1f, () =>
        {
            var tank = world.Party.Get(MainTank)!;
            tank.AddStatusParam(409, 0, 10f);
            tank.SetHp(0.1f, 0f);
            world.Party.Health.TakeHit(tank, HelloWorld, DamageKind.Magic);
            hp = tank.Hp;
        }), Healing);

        Assert.That(run.Passed, run.ToString);
        Assert.That(hp, Is.GreaterThan(0f).And.LessThan(0.0001f));
    }

    // TEA's Photon leaves its target at 1 HP whatever shields it carries.
    [Test]
    public void PhotonLeavesEveryoneAtOneHp()
    {
        var hp = TakeAndRead(Photon, Healing with { Phase = TeaZone.P2 });

        Assert.That(hp.Values.ToArray(), Has.All.InRange(1e-7f, 0.0001f));
    }

    [Test]
    public void AnActionTheTableLacksTakesNothingAndIsNamed()
    {
        IReadOnlyCollection<uint> unmapped = [];
        var hp = TakeAndRead(1u, after: world => unmapped = world.Party.Health.Unmapped.ToList());

        Assert.That(hp.Values, Is.All.EqualTo(1f));
        Assert.That(unmapped, Is.EqualTo(new[] { 1u }));
    }

    // With a human healer that heals nobody, the other healer's bot gives back about half of what the party lost. Its
    // party heals overheal those who lost least, so it is held to the party's total.
    [Test]
    public void TheOtherHealersBotHealsAboutHalf()
    {
        var lost = 0f;
        var left = 0f;
        var run = TimelineRun.Execute(world =>
        {
            world.Events.Add(1f, () =>
            {
                foreach (var role in PerRole.All)
                {
                    var member = world.Party.Get(role)!;
                    world.Party.Health.TakeHit(member, HelloWorld, DamageKind.Magic);
                    lost += 1f - member.Hp;
                }
            });
            world.Events.Add(16f, () => left = PerRole.All.Sum(role => 1f - world.Party.Get(role)!.Hp));
        }, HumanHealer(RegenHealer));

        Assert.That(run.Passed, run.ToString);
        Assert.That((lost - left) / lost, Is.InRange(0.3f, 0.6f), $"healed {lost - left:F3} of {lost:F3}");
    }

    [Test]
    public void TwoBotHealersBringEveryoneBack()
    {
        var hp = new Dictionary<PartyRole, float>();
        var run = TimelineRun.Execute(world =>
        {
            world.Events.Add(1f, () => { foreach (var role in PerRole.All) world.Party.Health.TakeHit(world.Party.Get(role)!, HelloWorld, DamageKind.Magic); });
            world.Events.Add(20f, () => { foreach (var role in PerRole.All) hp[role] = world.Party.Get(role)!.Hp; });
        }, Healing);

        Assert.That(run.Passed, run.ToString);
        Assert.That(hp.Values, Is.All.GreaterThan(0.85f));
    }

    // The bell heals once its white mage's hit has landed on everyone it hits, so that no member is healed between two
    // members' hits. HP is set low first, which no bot heals, and Cosmo Meteor's small hit leaves the bots nothing to heal.
    [Test]
    public void TheBellRingsOnceTheHitHasLandedOnEveryone()
    {
        var hit = new Dictionary<PartyRole, float>();
        var rung = new Dictionary<PartyRole, float>();
        Run(world =>
        {
            world.Events.Add(1f, () => Press(world, RegenHealer, 25862, RegenHealer));
            world.Events.Add(1.5f, () => { foreach (var role in PerRole.All) world.Party.Get(role)!.SetHp(0.5f, 0f); });
            world.Events.Add(2f, () =>
            {
                foreach (var role in PerRole.All) world.Party.Health.TakeHit(world.Party.Get(role)!, CosmoMeteor, DamageKind.Magic);
                foreach (var role in PerRole.All) hit[role] = world.Party.Get(role)!.Hp;
            });
            world.Events.Add(2.5f, () => { foreach (var role in PerRole.All) rung[role] = world.Party.Get(role)!.Hp; });
        }, HumanHealer(RegenHealer));

        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
            {
                var max = Top.MaxHp(role);
                var took = (role.IsTank() ? 4_300f : 7_000f) / max;
                Assert.That(hit[role], Is.EqualTo(0.5f - took).Within(Tolerance), $"{role} as the hit lands");
                Assert.That(rung[role], Is.EqualTo(0.5f - took + 400f * Top.HpPerPotency / max).Within(Tolerance), $"{role} once the bell rings");
            }
        });
    }

    // Galvanize and Eukrasian Diagnosis can't be stacked: the one put on last replaces the other, so one barrier soaks.
    // The sage's presses come from a bot's seat, since the player's would spend Eukrasia from a gauge no test has.
    [Test]
    public void AnEukrasianDiagnosisReplacesGalvanize()
    {
        var galvanize = (bool?)null;
        var hp = TakeAndRead(HelloWorld, HumanHealer(RegenHealer), before: world =>
        {
            Press(world, ShieldHealer, 185, CasterDps);
            Press(world, ShieldHealer, 24291, CasterDps);
            galvanize = world.Party.Get(CasterDps)!.HasStatus(297);
        });

        Assert.That(galvanize, Is.False);
        Assert.That(hp[CasterDps], Is.EqualTo(1f - (44_400f - 540f * Top.HpPerPotency) / Top.DpsMaxHp).Within(Tolerance));
    }

    // Eukrasian Prognosis leaves a larger Eukrasian Diagnosis where it is, and shields the others.
    [Test]
    public void AnEukrasianPrognosisLeavesALargerDiagnosisBe()
    {
        var hp = TakeAndRead(HelloWorld, HumanHealer(RegenHealer), before: world =>
        {
            Press(world, ShieldHealer, 24291, CasterDps);
            Press(world, ShieldHealer, 24292, ShieldHealer);
        });

        Assert.Multiple(() =>
        {
            Assert.That(hp[CasterDps], Is.EqualTo(1f - (44_400f - 540f * Top.HpPerPotency) / Top.DpsMaxHp).Within(Tolerance), "under the diagnosis");
            Assert.That(hp[MeleeDpsA], Is.EqualTo(1f - (44_400f - 320f * Top.HpPerPotency) / Top.DpsMaxHp).Within(Tolerance), "under the prognosis");
        });
    }

    [Test]
    public void KeracholeAndTaurocholeTakeOneTenthTogether()
    {
        var kerachole = (bool?)null;
        var hp = TakeAndRead(HelloWorld, HumanHealer(ShieldHealer), before: world =>
        {
            Press(world, ShieldHealer, 24298, ShieldHealer);
            Press(world, ShieldHealer, 24303, CasterDps);
            kerachole = world.Party.Get(CasterDps)!.HasStatus(2618);
        });

        Assert.That(kerachole, Is.False, "Taurochole replaces Kerachole");
        Assert.That(hp[CasterDps], Is.EqualTo(1f - 44_400f * 0.9f / Top.DpsMaxHp).Within(Tolerance));
    }

    [Test]
    public void EssentialDignityHealsNineHundredAtThirtyPercentOrLess()
    {
        var hp = 0f;
        Run(world => world.Events.Add(1f, () =>
        {
            world.Party.Get(CasterDps)!.SetHp(0.25f, 0f);
            Press(world, RegenHealer, 3614, CasterDps);
            hp = world.Party.Get(CasterDps)!.Hp;
        }), HumanHealer(RegenHealer));

        Assert.That(hp, Is.EqualTo(0.25f + 900f * Top.HpPerPotency / Top.DpsMaxHp).Within(Tolerance));
    }

    // Plenary Indulgence's Confession takes a tenth off, and adds nothing to a single-target heal.
    [Test]
    public void ConfessionMitigatesAndLeavesCureIIAsItIs()
    {
        var hp = TakeAndRead(HelloWorld, HumanHealer(RegenHealer), before: world => Press(world, RegenHealer, 7433, RegenHealer),
            after: world => Press(world, RegenHealer, 135, CasterDps));

        Assert.That(hp[CasterDps], Is.EqualTo(1f - (44_400f * 0.9f - 800f * Top.HpPerPotency) / Top.DpsMaxHp).Within(Tolerance));
    }

    // Temperance raises what a spell heals by a fifth, and an ability's not.
    [Test]
    public void TemperanceRaisesASpellsHealButNotAnAbilitys()
    {
        var hp = TakeAndRead(HelloWorld, HumanHealer(RegenHealer), before: world => Press(world, RegenHealer, 16536, RegenHealer),
            after: world =>
            {
                Press(world, RegenHealer, 135, CasterDps);
                Press(world, RegenHealer, 3570, MeleeDpsA);
            });

        Assert.Multiple(() =>
        {
            Assert.That(hp[CasterDps], Is.EqualTo(1f - (44_400f * 0.9f - 800f * 1.2f * Top.HpPerPotency) / Top.DpsMaxHp).Within(Tolerance), "Cure II");
            Assert.That(hp[MeleeDpsA], Is.EqualTo(1f - (44_400f * 0.9f - 700f * Top.HpPerPotency) / Top.DpsMaxHp).Within(Tolerance), "Tetragrammaton");
        });
    }

    // Microcosmos heals everyone under Macrocosmos, the astrologian too, whose own copy the press has already taken off.
    [Test]
    public void MicrocosmosHealsTheAstrologianToo()
    {
        var hp = TakeAndRead(HelloWorld, HumanHealer(RegenHealer), before: world => Press(world, RegenHealer, 25874, RegenHealer),
            after: world =>
            {
                JobActions.ClearStatuses((SimPlayer)world.Party.Get(RegenHealer)!, 25875);
                Press(world, RegenHealer, 25875, RegenHealer);
            });

        Assert.Multiple(() =>
        {
            foreach (var (role, max) in new[] { (RegenHealer, Top.HealerMaxHp), (CasterDps, Top.DpsMaxHp) })
            {
                var lost = 44_400f / max;
                Assert.That(hp[role], Is.EqualTo(1f - lost + 200f * Top.HpPerPotency / max + lost / 2f).Within(Tolerance), role.ToString());
            }
        });
    }

    [Test]
    public void ExcogitationOnAMemberAlreadyAtHalfGoesOffAtOnce()
    {
        var hp = 0f;
        var held = (bool?)null;
        Run(world => world.Events.Add(1f, () =>
        {
            var caster = world.Party.Get(CasterDps)!;
            caster.SetHp(0.4f, 0f);
            Press(world, ShieldHealer, 7434, CasterDps);
            hp = caster.Hp;
            held = caster.HasStatus(1220);
        }), HumanHealer(ShieldHealer));

        Assert.That(hp, Is.EqualTo(0.4f + 800f * Top.HpPerPotency / Top.DpsMaxHp).Within(Tolerance));
        Assert.That(held, Is.False);
    }

    // Recitation makes the next Adloquium a critical heal, which also leaves Catalyze, as large as Galvanize; the one
    // after it heals as usual.
    [Test]
    public void RecitationMakesOneAdloquiumCritical()
    {
        float galvanize = 0f, catalyze = 0f, nextGalvanize = 0f;
        var hp = TakeAndRead(HelloWorld, HumanHealer(ShieldHealer), after: world =>
        {
            var caster = world.Party.Get(CasterDps)!;
            Press(world, ShieldHealer, 16542, ShieldHealer);
            Press(world, ShieldHealer, 185, CasterDps);
            galvanize = world.Party.Health.ShieldLeft(caster, 297);
            catalyze = world.Party.Health.ShieldLeft(caster, 1918);
            var member = world.Party.Get(MeleeDpsA)!;
            Press(world, ShieldHealer, 185, MeleeDpsA);
            nextGalvanize = world.Party.Health.ShieldLeft(member, 297);
        });

        var share = Top.HpPerPotency / Top.DpsMaxHp;
        Assert.Multiple(() =>
        {
            Assert.That(hp[CasterDps], Is.EqualTo(1f - 44_400f / Top.DpsMaxHp + 300f * 1.6f * share).Within(Tolerance), "the heal");
            Assert.That(galvanize, Is.EqualTo(540f * 1.6f * share).Within(Tolerance), "Galvanize");
            Assert.That(catalyze, Is.EqualTo(540f * 1.6f * share).Within(Tolerance), "Catalyze");
            Assert.That(nextGalvanize, Is.EqualTo(540f * share).Within(Tolerance), "the next Adloquium");
        });
    }

    // Earthly Dominance gives way to Giant Dominance as the star grows, and the star set off then heals 720.
    [Test]
    public void EarthlyStarGrowsIntoGiantDominance()
    {
        bool? earthly = null, giant = null, grownEarthly = null, grownGiant = null, giantAfter = null;
        var hp = 0f;
        Run(world =>
        {
            var ast = world.Party.Get(RegenHealer)!;
            world.Events.Add(1f, () => Press(world, RegenHealer, 7439, RegenHealer));
            world.Events.Add(10.5f, () => (earthly, giant) = (ast.HasStatus(1224), ast.HasStatus(1248)));
            world.Events.Add(11.5f, () => (grownEarthly, grownGiant) = (ast.HasStatus(1224), ast.HasStatus(1248)));
            world.Events.Add(12f, () =>
            {
                world.Party.Get(CasterDps)!.SetHp(0.3f, 0f);
                Press(world, RegenHealer, 8324, RegenHealer);
                hp = world.Party.Get(CasterDps)!.Hp;
                giantAfter = ast.HasStatus(1248);
            });
        }, HumanHealer(RegenHealer));

        Assert.Multiple(() =>
        {
            Assert.That(earthly, Is.True, "Earthly Dominance before it grows");
            Assert.That(giant, Is.False, "Giant Dominance before it grows");
            Assert.That(grownEarthly, Is.False, "Earthly Dominance grown");
            Assert.That(grownGiant, Is.True, "Giant Dominance grown");
            Assert.That(hp, Is.EqualTo(0.3f + 720f * Top.HpPerPotency / Top.DpsMaxHp).Within(Tolerance), "set off");
            Assert.That(giantAfter, Is.False, "set off");
        });
    }

    // TEA syncs to level 80, under the healers' level-85 trait: Cure II heals 700 there and Adloquium banks 375.
    [Test]
    public void AFightSyncedBelowEightyFiveHealsAtItsOwnPotencies()
    {
        float cure = 0f, galvanize = 0f;
        Run(world => world.Events.Add(1f, () =>
        {
            var caster = world.Party.Get(CasterDps)!;
            caster.SetHp(0.3f, 0f);
            Press(world, RegenHealer, 135, CasterDps);
            cure = caster.Hp;
            Press(world, RegenHealer, 185, MeleeDpsA);
            galvanize = world.Party.Health.ShieldLeft(world.Party.Get(MeleeDpsA)!, 297);
        }), HumanHealer(RegenHealer) with { Phase = TeaZone.P2 });

        var tea = TeaPartyDamage.Table;
        Assert.That(cure, Is.EqualTo(0.3f + 700f * tea.HpPerPotency / tea.DpsMaxHp).Within(Tolerance), "Cure II");
        Assert.That(galvanize, Is.EqualTo(375f * tea.HpPerPotency / tea.DpsMaxHp).Within(Tolerance), "Adloquium's Galvanize");
    }

    private static TopP6AlphaOmega Spawn(SimWorld world)
    {
        var alphaOmega = new TopP6AlphaOmega(world);
        world.Events.Add(0f, alphaOmega.Spawn);
        return alphaOmega;
    }

    // Everyone takes `actionId` at 2.0 in one event, `before` running at 1.0 and `after` right after the hit; each member's
    // HP is read after `after`.
    private static Dictionary<PartyRole, float> TakeAndRead(uint actionId, TimelineRunOptions? options = null, Action<SimWorld>? before = null,
        Action<SimWorld>? after = null)
    {
        var hp = new Dictionary<PartyRole, float>();
        var run = TimelineRun.Execute(world =>
        {
            if (before != null) world.Events.Add(1f, () => before(world));
            world.Events.Add(2f, () =>
            {
                foreach (var role in PerRole.All) world.Party.Health.TakeHit(world.Party.Get(role)!, actionId, DamageKind.Magic);
                after?.Invoke(world);
                foreach (var role in PerRole.All) hp[role] = world.Party.Get(role)!.Hp;
            });
        }, options ?? Healing);
        Assert.That(run.Passed, run.ToString);
        return hp;
    }

    private static void Run(Action<SimWorld> build, TimelineRunOptions options)
    {
        var run = TimelineRun.Execute(build, options);
        Assert.That(run.Passed, run.ToString);
    }

    // `seat`'s action on `target`, resolved as the client's press would resolve it.
    private static void Press(SimWorld world, PartyRole seat, uint actionId, PartyRole target)
        => JobActions.ApplyEffects(world.Party.Get(seat)!, actionId, (ulong)world.Party.Get(target)!.GameObjectId, new Random(1));
}
