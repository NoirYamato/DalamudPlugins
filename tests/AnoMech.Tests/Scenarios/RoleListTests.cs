using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai;
using AnoMech.Scenarios.Top;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// A light party's rolls name its four seats and no other, and a list asked for eight comes back with the four.
public class RoleListTests
{
    private static readonly IPhase Light = new Phase(AaiZone.Lala, "", null, 0);

    private static void WithParty(IPhase phase, Action<SimWorld> act)
    {
        var run = TimelineRun.Execute(world => world.Events.Add(0.1f, () => act(world)), new TimelineRunOptions { Phase = phase });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void EveryRollOfALightPartyNamesItsSeats() => WithParty(Light, world =>
    {
        foreach (var seed in Enumerable.Range(0, 50))
        {
            var rng = new Rng(seed);
            Assert.That(RoleList.Random(rng, world.Party).List, Is.EquivalentTo(PartySeats.Light.Roles));
            Assert.That(RoleList.Random(rng, world.Party, 2).List, Is.Unique.And.SubsetOf(PartySeats.Light.Roles));
            Assert.That(RoleList.AllExcept(rng, world.Party, MainTank).List, Is.EquivalentTo(new[] { RegenHealer, MeleeDpsA, PhysRangedDps }));
            var stable = RoleList.RandomRoleStable(rng, world.Party).List.ToList();
            Assert.That(stable.Take(2), Is.EquivalentTo(new[] { MainTank, RegenHealer }));
            Assert.That(stable.Skip(2), Is.EquivalentTo(new[] { MeleeDpsA, PhysRangedDps }));
            Assert.That(PartySeats.Light.Roles, Does.Contain(((ISimPartyMember)world.Party.GetRandom(rng)!).Role));
        }
    });

    [Test]
    public void ABuiltLightListKeepsWhoItWasTold() => WithParty(Light, world =>
    {
        foreach (var seed in Enumerable.Range(0, 50))
        {
            var pair = new RoleListBuilder { Size = 2, Membership = new Dictionary<PartyRole, bool> { [RegenHealer] = true, [MainTank] = false } }.Build(new Rng(seed), world.Party);
            Assert.That(pair.List, Has.Exactly(2).Items.And.Member(RegenHealer).And.No.Member(MainTank).And.SubsetOf(PartySeats.Light.Roles));
            var all = new RoleListBuilder { Slots = new Dictionary<PartyRole, int[]> { [MeleeDpsA] = [3] } }.Build(new Rng(seed), world.Party);
            Assert.That(all.List, Is.EquivalentTo(PartySeats.Light.Roles));
            Assert.That(all[3], Is.EqualTo(MeleeDpsA));
        }
    });

    [Test]
    public void AFullPartysRollsStillNameAllEight() => WithParty(TopZone.P6, world =>
        Assert.That(RoleList.Random(new Rng(1), world.Party).List, Is.EquivalentTo(PerRole.All)));
}
