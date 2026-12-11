using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea;

// What TEA's hits take off the party under "Require healing" (PartyDamage), in HP at the fight's item level.
internal static class TeaPartyDamage
{
    public static readonly PartyDamage Table = new(Level: 80, HpPerPotency: 12.7f, TankMaxHp: 46_530f, HealerMaxHp: 29_378f, DpsMaxHp: 32_236f,
        Hits: new Dictionary<uint, HitDamage>
        {
            [0x481E] = new(3700f, 2400f),   // Exhaust
            [0x4820] = new(9200f, 6700f, TankOwnMitigation: 0.07f),   // Reducible Complexity
            [0x4825] = new(16800f, 11200f),   // Protean Wave
            [0x4826] = new(20000f, 10900f, TankOwnMitigation: 0.10f),   // Cascade
            [0x4827] = new(53200f, 30500f, TankOwnMitigation: 0.39f),   // Drainage
            [0x482C] = new(1700f, 1100f),   // Hand of Parting
            [0x482D] = new(2700f, 2100f),   // Hand of Pain
            [0x4834] = new(12900f, 6600f),   // Alpha Sword
            [0x4837] = HitDamage.ToOneHp,   // Photon
            [0x483C] = new(1500f, 1100f),   // Gavel
            [0x4840] = new(18100f, 10800f),   // Crashing Wave
            [0x4841] = new(14100f, 11400f, TankOwnMitigation: 0.15f),   // Crashing Thunder
            [0x4846] = new(21100f, 11200f),   // Flarethrower
            [0x4847] = new(38400f, 23000f, TankOwnMitigation: 0.32f),   // Double Rocket Punch
            [0x484A] = new(4600f, 24400f, TankOwnMitigation: 0.50f),   // Super Jump
            [0x484F] = new(19400f, 11600f, TankOwnMitigation: 0.29f),   // Earth Missile
            [0x4852] = new(48300f, 24200f, TankOwnMitigation: 0.52f),   // Hidden Mine
            [0x4854] = new(16700f, 10100f),   // J Kick
            [0x485C] = new(8000f, 4500f),   // Judgment Crystal
            [0x4860] = new(18600f, 13100f),   // Plaint of Obloquy
            [0x4861] = new(18600f, 10100f),   // Plaint of Severity
            [0x4862] = new(20100f, 15600f),   // Plaint of Solidarity
            [0x4863] = new(0f),   // Plaint of Surety
            [0x4867] = new(8200f, 5400f),   // Repentance
            [0x4868] = new(5600f, 2600f),   // Repentance
            [0x4869] = new(5400f, 2500f),   // Repentance
            [0x486B] = new(17700f, 9800f),   // Alpha Sword
            [0x486C] = new(13700f, 8000f),   // Flarethrower
            [0x4872] = new(5900f, 2400f),   // Aetheroplasm
            [0x4876] = new(18200f, 8200f),   // J Storm
            [0x4877] = new(9600f, 5200f),   // J Wave
            [0x487A] = new(27200f, 17300f),   // Divine Judgment
            [0x4885] = new(14000f, 8400f),   // J Jump, through TeaP4Actions.JJump
            [0x488C] = new(7500f, 5500f, TankOwnMitigation: 0.11f),   // Individual Reprobation, through TeaP4Actions
            [0x488D] = new(12000f, 8100f),   // Collective Reprobation, through TeaP4Actions
            [0x4891] = new(89300f, 53600f, TankOwnMitigation: 0.43f),   // Ordained Punishment, through TeaP4Actions.Punishment
            [0x4893] = new(21200f, 12700f, TankOwnMitigation: 0.50f),   // Ordained Capital Punishment
            [0x4894] = new(17600f, 9500f),   // Irresistible Grace, through TeaP4Actions
            [0x497C] = new(15200f, 9100f),   // auto-attack (P3), through TeaP3Actions.AutoAttack
            [0x49B0] = new(37200f, 21200f, TankOwnMitigation: 0.28f),   // Fluid Swing
            [0x49B2] = new(2100f, 3200f, TankOwnMitigation: 0.30f),   // Splash
            [0x49B5] = new(80200f, 53900f),   // Protean Wave
            [0x49B6] = new(16000f, 11000f),   // Protean Wave
            [0x49B7] = new(37200f, 21200f, TankOwnMitigation: 0.41f),   // Fluid Strike
            [0x49C2] = new(12800f, 10600f, TankOwnMitigation: 0.07f),   // Whirlwind
            [0x49C3] = new(13300f, 9900f),   // Super Blassty Charge
            [0x4A51] = new(23300f, 13400f),   // Incinerating Heat
            [0x4A80] = new(93600f, 55300f, TankOwnMitigation: 0.37f),   // Chastening Heat
            [0x4A82] = new(54500f, 36700f),   // Divine Spear
            [0x4A83] = new(21600f, 12900f),   // Mega Holy
            [0x4A88] = new(2800f, 1900f),   // Tetrashatter
            [0x4A8B] = new(13600f, 8200f),   // auto-attack (P4), through TeaP4Actions.AutoAttack
            [0x4B4F] = new(13000f, 6600f),   // Super Blassty Charge
        });
}
