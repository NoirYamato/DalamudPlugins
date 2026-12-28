using System.Collections.Generic;
using AnoMech.Core.UserActions;

namespace AnoMech.Core.Game.Party;

// Item rows. Shield only for a Paladin, whose off hand is an item of its own.
public readonly record struct BotWeapon(uint MainHand, uint Shield = 0);

// What the party's doppels fight with: an ultimate's own reward weapons in that ultimate, and FRU's in every other duty and
// for a job the duty's set was made before.
public static class BotWeapons
{
    private static readonly Dictionary<JobId, BotWeapon> UnendingCoil = new()
    {
        [JobId.Paladin] = new(20959, Shield: 20974),
        [JobId.Monk] = new(20960),
        [JobId.Warrior] = new(20961),
        [JobId.Dragoon] = new(20962),
        [JobId.Bard] = new(20963),
        [JobId.Ninja] = new(20964),
        [JobId.DarkKnight] = new(20965),
        [JobId.Machinist] = new(20966),
        [JobId.WhiteMage] = new(20967),
        [JobId.BlackMage] = new(20968),
        [JobId.Summoner] = new(20969),
        [JobId.Scholar] = new(20970),
        [JobId.Astrologian] = new(20971),
        [JobId.Samurai] = new(20972),
        [JobId.RedMage] = new(20973),
    };

    private static readonly Dictionary<JobId, BotWeapon> WeaponsRefrain = new()
    {
        [JobId.Paladin] = new(22868, Shield: 22883),
        [JobId.Monk] = new(22869),
        [JobId.Warrior] = new(22870),
        [JobId.Dragoon] = new(22871),
        [JobId.Bard] = new(22872),
        [JobId.Ninja] = new(22873),
        [JobId.DarkKnight] = new(22874),
        [JobId.Machinist] = new(22875),
        [JobId.WhiteMage] = new(22876),
        [JobId.BlackMage] = new(22877),
        [JobId.Summoner] = new(22878),
        [JobId.Scholar] = new(22879),
        [JobId.Astrologian] = new(22880),
        [JobId.Samurai] = new(22881),
        [JobId.RedMage] = new(22882),
    };

    private static readonly Dictionary<JobId, BotWeapon> EpicOfAlexander = new()
    {
        [JobId.Paladin] = new(28289, Shield: 28306),
        [JobId.Monk] = new(28290),
        [JobId.Warrior] = new(28291),
        [JobId.Dragoon] = new(28292),
        [JobId.Bard] = new(28293),
        [JobId.Ninja] = new(28294),
        [JobId.DarkKnight] = new(28295),
        [JobId.Machinist] = new(28296),
        [JobId.WhiteMage] = new(28297),
        [JobId.BlackMage] = new(28298),
        [JobId.Summoner] = new(28299),
        [JobId.Scholar] = new(28300),
        [JobId.Astrologian] = new(28301),
        [JobId.Samurai] = new(28302),
        [JobId.RedMage] = new(28303),
        [JobId.Gunbreaker] = new(28304),
        [JobId.Dancer] = new(28305),
    };

    private static readonly Dictionary<JobId, BotWeapon> DragonsongsReprise = new()
    {
        [JobId.Paladin] = new(36943, Shield: 36962),
        [JobId.Monk] = new(36944),
        [JobId.Warrior] = new(36945),
        [JobId.Dragoon] = new(36946),
        [JobId.Bard] = new(36947),
        [JobId.Ninja] = new(36948),
        [JobId.DarkKnight] = new(36949),
        [JobId.Machinist] = new(36950),
        [JobId.WhiteMage] = new(36951),
        [JobId.BlackMage] = new(36952),
        [JobId.Summoner] = new(36953),
        [JobId.Scholar] = new(36954),
        [JobId.Astrologian] = new(36955),
        [JobId.Samurai] = new(36956),
        [JobId.RedMage] = new(36957),
        [JobId.Gunbreaker] = new(36958),
        [JobId.Dancer] = new(36959),
        [JobId.Sage] = new(36960),
        [JobId.Reaper] = new(36961),
    };

    private static readonly Dictionary<JobId, BotWeapon> OmegaProtocol = new()
    {
        [JobId.Paladin] = new(39164, Shield: 39183),
        [JobId.Monk] = new(39165),
        [JobId.Warrior] = new(39166),
        [JobId.Dragoon] = new(39167),
        [JobId.Bard] = new(39168),
        [JobId.Ninja] = new(39169),
        [JobId.DarkKnight] = new(39170),
        [JobId.Machinist] = new(39171),
        [JobId.WhiteMage] = new(39172),
        [JobId.BlackMage] = new(39173),
        [JobId.Summoner] = new(39174),
        [JobId.Scholar] = new(39175),
        [JobId.Astrologian] = new(39176),
        [JobId.Samurai] = new(39177),
        [JobId.RedMage] = new(39178),
        [JobId.Gunbreaker] = new(39179),
        [JobId.Dancer] = new(39180),
        [JobId.Sage] = new(39181),
        [JobId.Reaper] = new(39182),
        [JobId.Viper] = new(43642),
        [JobId.Pictomancer] = new(43663),
    };

    private static readonly Dictionary<JobId, BotWeapon> FuturesRewritten = new()
    {
        [JobId.Paladin] = new(44721, Shield: 44742),
        [JobId.Monk] = new(44722),
        [JobId.Warrior] = new(44723),
        [JobId.Dragoon] = new(44724),
        [JobId.Bard] = new(44725),
        [JobId.WhiteMage] = new(44726),
        [JobId.BlackMage] = new(44727),
        [JobId.Summoner] = new(44728),
        [JobId.Scholar] = new(44729),
        [JobId.Ninja] = new(44730),
        [JobId.DarkKnight] = new(44731),
        [JobId.Machinist] = new(44732),
        [JobId.Astrologian] = new(44733),
        [JobId.Samurai] = new(44734),
        [JobId.RedMage] = new(44735),
        [JobId.Gunbreaker] = new(44736),
        [JobId.Dancer] = new(44737),
        [JobId.Reaper] = new(44738),
        [JobId.Sage] = new(44739),
        [JobId.Viper] = new(44740),
        [JobId.Pictomancer] = new(44741),
    };

    // The Palazzo Diamond weapons. UNVERIFIED that they are this duty's: read off their name, Kefka's, and their item level.
    private static readonly Dictionary<JobId, BotWeapon> DancingMad = new()
    {
        [JobId.Paladin] = new(52299, Shield: 52320),
        [JobId.Monk] = new(52300),
        [JobId.Warrior] = new(52301),
        [JobId.Dragoon] = new(52302),
        [JobId.Bard] = new(52303),
        [JobId.WhiteMage] = new(52304),
        [JobId.BlackMage] = new(52305),
        [JobId.Summoner] = new(52306),
        [JobId.Scholar] = new(52307),
        [JobId.Ninja] = new(52308),
        [JobId.DarkKnight] = new(52309),
        [JobId.Machinist] = new(52310),
        [JobId.Astrologian] = new(52311),
        [JobId.Samurai] = new(52312),
        [JobId.RedMage] = new(52313),
        [JobId.Gunbreaker] = new(52314),
        [JobId.Dancer] = new(52315),
        [JobId.Reaper] = new(52316),
        [JobId.Sage] = new(52317),
        [JobId.Viper] = new(52318),
        [JobId.Pictomancer] = new(52319),
    };

    // By the duty's TerritoryType.
    private static readonly Dictionary<uint, Dictionary<JobId, BotWeapon>> Sets = new()
    {
        [733] = UnendingCoil,
        [777] = WeaponsRefrain,
        [887] = EpicOfAlexander,
        [968] = DragonsongsReprise,
        [1122] = OmegaProtocol,
        [1238] = FuturesRewritten,
        [1363] = DancingMad,
    };

    // Nothing in hand for a class or a job of none of the sets.
    public static BotWeapon Of(uint classJob, uint territoryId)
    {
        var job = (JobId)classJob;
        if (Sets.TryGetValue(territoryId, out var set) && set.TryGetValue(job, out var weapon)) return weapon;
        return FuturesRewritten.GetValueOrDefault(job);
    }
}
