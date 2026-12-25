using System.Collections.Generic;
using UnityEngine;

// Bilingual Localization Engine (Turkish TR + Museum-Grade Global English EN)
// for Geçme · Ay Kapısı / Interlock · Moon Gate.
// Auto-selects TR on Turkish devices and EN everywhere else; persisted under moon.cfg.lang.
public static class MoonLoc
{
    const string PrefKey = "moon.cfg.lang";
    static bool initialized;
    static bool isEn;

    public static bool IsEn
    {
        get { EnsureInit(); return isEn; }
    }

    public static string Code => IsEn ? "en" : "tr";

    public static void EnsureInit()
    {
        if (initialized) return;
        initialized = true;
        if (PlayerPrefs.HasKey(PrefKey))
        {
            isEn = PlayerPrefs.GetString(PrefKey, "tr") == "en";
        }
        else
        {
            isEn = Application.systemLanguage != SystemLanguage.Turkish;
        }
    }

    public static void Toggle()
    {
        EnsureInit();
        isEn = !isEn;
        PlayerPrefs.SetString(PrefKey, isEn ? "en" : "tr");
        PlayerPrefs.Save();
    }

    public static string T(string tr, string en) => IsEn ? en : tr;

    static readonly string[] SeriesEn = {
        "First Light", "The Heavens", "Midnight", "Star Chart", "Celestial Vault",
        "Daybreak", "Observatory", "Full Moon", "Nacre Cove", "Pin Socket",
        "Wandering Stones", "Front Arch", "Side Arch", "Counterweight", "Janus Latch",
        "Lunar Knot", "Balance Arch", "Twin Rivets", "Nacre Knot", "Hundredth Moon",
        "Crystal Dome"
    };

    static readonly string[] InstrumentsEn = {
        "Lunar Compass", "Stellar Globe", "Night Clock", "Celestial Atlas", "Pocket Star Globe",
        "Solar Dial", "Grand Astrolabe", "Lunar Projector", "Nacre Moon Globe", "Twin-Train Clock",
        "Mechanical Sun", "Celestial Arch", "Side Gallery Clock", "Golden Scales", "Janus Seal",
        "Lunar Knot Sphere", "Balance Arch", "Twin Seals", "Nacre Knot", "Hundredth Moon Crown",
        "Crystal Orrery"
    };

    static readonly string[] SkinsEn = {
        "Antique Brass", "Pearlescent Platinum", "Obsidian Copper", "Iznik Glaze"
    };

    static readonly Dictionary<string, string> LockTitlesEn = new Dictionary<string, string>
    {
        ["dawn"] = "Moon Gate", ["eclipse"] = "Eclipse", ["shadow"] = "Far Side", ["tide"] = "High Tide", ["maze"] = "Star Path",
        ["lantern"] = "Lantern", ["return"] = "Reverse Latch", ["twins"] = "Gemini", ["mosaic"] = "Mosaic", ["orbit"] = "Orbit",
        ["echo"] = "Echo", ["lift"] = "Lift", ["cocoon"] = "Cocoon", ["auger"] = "Helix", ["duet"] = "Twin Trails",
        ["kutup"] = "Pole Star", ["kemer"] = "Arch", ["sarkac"] = "Pendulum", ["pusula"] = "Compass", ["kervan"] = "Caravan",
        ["kiragi"] = "Hoarfrost", ["koz"] = "Ember", ["mercan"] = "Coral", ["kubbe"] = "Dome", ["firtina"] = "Tempest",
        ["buzul"] = "Glacier", ["sarnic"] = "Cistern", ["can"] = "Bell", ["saat"] = "Sundial", ["safak"] = "First Dawn",
        ["usturlab"] = "Astrolabe", ["mercek"] = "Lens", ["muhur"] = "Seal", ["mahzen"] = "Vault", ["kopru"] = "Hanging Bridge",
        ["cini"] = "Iznik Tile", ["kama"] = "Wedge", ["terazi"] = "Scales", ["kule"] = "Tower", ["dolunay"] = "Full Moon",
        ["emanet"] = "Heirloom", ["nobet"] = "Night Watch", ["iskele"] = "Pier", ["medcezir"] = "Ebb Tide", ["sedef"] = "Last Pearl",
        ["yuva"] = "Cradle", ["civi"] = "Pin", ["soket"] = "Socket", ["mengene"] = "Vise", ["hazne"] = "Grand Chamber",
        ["gezgin"] = "Wandering Stone", ["kavsak"] = "Crossroads", ["kosegen"] = "Diagonal", ["labirent"] = "Inner Passage", ["sancak"] = "Grand Standard",
        ["derin"] = "Depth Seeker", ["kademe"] = "Step", ["esik"] = "Threshold", ["dehliz"] = "Tunnel", ["mihrap"] = "Grand Mihrab",
        ["galeri"] = "Gallery", ["sundurma"] = "Portico", ["gecit"] = "Passage", ["koridor"] = "Corridor", ["hisar"] = "Grand Citadel",
        ["makara"] = "Pulley", ["denge"] = "Balance Stone", ["kefe"] = "Twin Pans", ["askida"] = "Suspended", ["kantar"] = "Lunar Scales",
        ["percin"] = "Rivet", ["otekiyuz"] = "Other Face", ["bogum"] = "Knuckle", ["ciftemuhur"] = "Twin Seals", ["janus"] = "Janus Gate",
        ["halka"] = "Ring", ["ilmek"] = "Loop", ["zincir"] = "Chain", ["kordugum"] = "Gordian Knot", ["sonsuzluk"] = "Infinity",
        ["kefekemer"] = "Scale Arch", ["salkim"] = "Cluster", ["dengekapi"] = "Balance Gate", ["salinim"] = "Oscillation", ["terazitac"] = "Libra's Crown",
        ["ikizpercin"] = "Twin Rivets", ["tersyuz"] = "Reverse", ["ayna"] = "Mirror", ["kilitliayna"] = "Locked Mirror", ["kralkapi"] = "King's Gate",
        ["dugumyolu"] = "Knot Trail", ["buka"] = "Bight", ["cengel"] = "Hook", ["halat"] = "Hawser", ["burma"] = "Twist",
        ["rasat"] = "Star Watch", ["goktasi"] = "Meteorite", ["yildiztaci"] = "Star Crown", ["aytac"] = "Moon Crown", ["yuzuncuay"] = "Hundredth Moon",
        ["billur"] = "Crystal"
    };

    public static string Series(int index, string trFallback)
    {
        if (!IsEn) return trFallback;
        return index >= 0 && index < SeriesEn.Length ? SeriesEn[index] : trFallback;
    }

    public static string Instrument(int index, string trFallback)
    {
        if (!IsEn) return trFallback;
        return index >= 0 && index < InstrumentsEn.Length ? InstrumentsEn[index] : trFallback;
    }

    public static string Skin(int index, string trFallback)
    {
        if (!IsEn) return trFallback;
        return index >= 0 && index < SkinsEn.Length ? SkinsEn[index] : trFallback;
    }

    public static string LockTitle(string id, string trFallback)
    {
        if (!IsEn || string.IsNullOrEmpty(id)) return trFallback;
        return LockTitlesEn.TryGetValue(id, out string en) ? en : trFallback;
    }
}
