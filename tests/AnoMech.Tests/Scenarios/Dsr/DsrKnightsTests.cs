using System.Linq;
using System.Reflection;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios.Dsr;
using NUnit.Framework;

namespace AnoMech.Tests;

public sealed class DsrKnightsTests
{
    [SetUp]
    public void InstallGame() => FakeGame.Install();

    [Test]
    public void TheSheetArmsAndDressesEveryKnight()
    {
        var knights = typeof(DsrKnights).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (DsrActor)field.GetValue(null)!)
            .Where(one => one.Name.StartsWith("Ser ")).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(knights, Has.Count.EqualTo(12));
            Assert.That(knights.Select(knight => knight.BNpcBaseId), Is.Unique);
            foreach (var knight in knights)
            {
                var looks = Natives.Data.BNpcBase(knight.BNpcBaseId)?.Looks;
                Assert.That(looks?.MainHand, Is.Not.Null.And.Not.Zero, knight.Name);
                Assert.That(looks?.Equipment?.Any(piece => piece != 0), Is.True, knight.Name);
            }
        });
    }
}
