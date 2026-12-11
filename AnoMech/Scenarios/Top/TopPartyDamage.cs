using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top;

// What TOP's hits take off the party under "Require healing" (PartyDamage), in HP at the fight's item level.
internal static class TopPartyDamage
{
    public static readonly PartyDamage Table = new(Level: 90, HpPerPotency: 28.7f, TankMaxHp: 116_454f, HealerMaxHp: 74_178f, DpsMaxHp: 81_035f,
        Hits: new Dictionary<uint, HitDamage>
        {
            [0x7B04] = new(32200f, 20900f),   // Storage Violation
            [0x7B05] = new(23100f, 12400f),   // Storage Violation
            [0x7B28] = new(30600f, 18100f),   // Beyond Defense
            [0x7B29] = new(17900f, 11000f, TankOwnMitigation: 0.07f),   // Pile Pitch
            [0x7B2F] = new(21500f, 10600f),   // Optimized Fire III
            [0x7B30] = new(38400f, 21500f),   // Spotlight
            [0x7B53] = new(61900f, 36200f),   // Sniper Cannon
            [0x7B54] = new(62800f, 36600f),   // High-powered Sniper Cannon
            [0x7B55] = new(44400f, 24600f),   // Hello, World
            [0x7B56] = new(21400f, 12100f),   // Critical Synchronization Bug
            [0x7B57] = new(20200f, 14100f),   // Critical Overflow Bug
            [0x7B5A] = new(0f),   // Critical Underflow Bug
            [0x7B5B] = new(0f),   // Critical Performance Bug
            [0x7B63] = new(14400f, 6000f),   // Patch
            [0x7B64] = new(47700f, 25000f, TankOwnMitigation: 0.10f),   // Critical Error
            [0x7B6D] = new(40900f, 29200f),   // Oversampled Wave Cannon
            [0x7B72] = new(56700f, 31200f),   // Hyper Pulse
            [0x7B74] = new(56100f, 27900f),   // Wave Cannon
            [0x7B7E] = new(18200f, 12100f),   // Wave Cannon
            [0x7B7F] = new(35900f, 17400f),   // Wave Cannon
            [0x7B88] = new(42300f, 21900f, TankOwnMitigation: 0.10f),   // Run: mi (Delta Version)
            [0x7B89] = new(37400f, 20300f),   // Hello, Near World
            [0x7B8A] = new(35900f, 18300f),   // Hello, Near World
            [0x7BA1] = new(54800f, 33800f),   // Cosmo Memory
            [0x7BA7] = new(318900f, 152600f, TankOwnMitigation: 0.39f),   // Cosmo Dive
            [0x7BA8] = new(54500f, 32700f),   // Cosmo Dive
            [0x7BAA] = new(63700f, 139900f, TankOwnMitigation: 0.48f),   // Wave Cannon
            [0x7BAB] = new(55100f, 27800f),   // Wave Cannon
            [0x7BB3] = new(21900f, 13300f),   // Cosmo Meteor
            [0x7BB4] = new(7000f, 4300f),   // Cosmo Meteor
            [0x7BB6] = new(54100f, 36900f),   // Magic Number
            [0x7C02] = new(49100f, 30600f),   // Omega-M's auto-attack (P5 Omega), through TopP5Actions.OmegaMAutoAttack
            [0x7DDF] = new(52700f, 31700f),   // Flash Gale
            [0x7E75] = new(33900f, 12700f),   // Blaster
            [0x7FBB] = new(42600f, 27800f, TankOwnMitigation: 0.07f),   // Cosmo Meteor
            [0x8014] = new(41400f, 22500f, TankOwnMitigation: 0.04f),   // Run: mi (Sigma Version)
            [0x8015] = new(41300f, 17700f, TankOwnMitigation: 0.10f),   // Run: mi (Omega Version)
            [0x8110] = new(35500f, 21200f),   // Hello, Distant World
            [0x8111] = new(36400f, 19300f),   // Hello, Distant World
        });
}
