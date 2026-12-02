using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class GameLocale
{
    const string PrefKey = "gecme.lang";
    static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");
    static readonly CultureInfo EnCulture = CultureInfo.InvariantCulture;

    static string current;

    public static string Code
    {
        get
        {
            if (current == null)
            {
                string saved = PlayerPrefs.GetString(PrefKey, "");
                if (saved == "tr" || saved == "en") current = saved;
                else current = Application.systemLanguage == SystemLanguage.Turkish ? "tr" : "en";
            }
            return current;
        }
    }

    public static bool IsTurkish => Code == "tr";

    public static void Set(string code)
    {
        current = code == "tr" ? "tr" : "en";
        PlayerPrefs.SetString(PrefKey, current);
        PlayerPrefs.Save();
    }

    public static void Toggle() => Set(IsTurkish ? "en" : "tr");

    public static string Number(float value) =>
        Mathf.Abs(value).ToString("0.##", IsTurkish ? TrCulture : EnCulture);

    static readonly Dictionary<string, (string tr, string en)> Ui = new Dictionary<string, (string, string)>
    {
        { "levels",         ("Bölümler",                          "Levels") },
        { "close",          ("Kapat",                             "Close") },
        { "reset_view",     ("Bakışı sıfırla",                    "Reset view") },
        { "done",           ("Bitti",                             "Done") },
        { "unlocked",       ("Kilit açıldı",                      "Unlocked") },
        { "replay",         ("Yeniden oyna",                      "Play again") },
        { "next_level",     ("Sonraki bölüm",                     "Next level") },
        { "tap_piece",      ("Parçaya dokun",                     "Tap a piece") },
        { "selected_fmt",   ("Seçili: {0}",                       "Selected: {0}") },
        { "drag_prompt",    ("Seçince parçayı veya oku sürükle",  "Drag piece or arrow to slide") },
        { "drag_depth",     ("Yukarı / aşağı sürükle",            "Drag up or down") },
        { "drag_piece",     ("Parçayı veya oku sürükle",          "Drag the piece or arrow") },
        { "hint",           ("İpucu",                             "Hint") },
        { "freed_fmt",      ("{0} / {1} ayrıldı",                 "{0} / {1} freed") },
        { "exit_fmt",       ("Çıkış · {0} birim",                 "Exit · {0} units") },
        { "exit_one_fmt",   ("Çıkış · {0} birim",                 "Exit · {0} unit") },
        { "hint_back_fmt",  ("İpucu · Geri {0} birim",            "Hint · Back {0}") },
        { "hint_fwd_fmt",   ("İpucu · İleri {0} birim",           "Hint · Forward {0}") },
        { "undone",         ("Geri alındı.",                      "Undone.") },
        { "no_path",        ("Bir çözüm yolu bulunamadı.",        "No path found.") },
        { "move_done",      ("Hamle tamamlandı.",                 "Move complete.") },
        { "piece_freed",    ("{0} ayrıldı.",                      "{0} freed.") },
        { "blocked",        ("Temas · Bir parça yolu tutuyor",    "Blocked · Piece in the way") },
        { "onboard_orbit",  ("360° döndür",                       "Rotate 360°") },
    };

    static readonly Dictionary<string, string> ColorEn = new Dictionary<string, string>
    {
        { "Turuncu", "Orange" },
        { "Yeşil",   "Green" },
        { "Sarı",    "Yellow" },
        { "Mor",     "Purple" },
        { "Mavi",    "Blue" },
        { "Pembe",   "Pink" },
    };

    static readonly Dictionary<string, string> TitleEn = new Dictionary<string, string>
    {
        { "first-touch",    "First Touch" },
        { "hidden-key",     "Hidden Key" },
        { "gece-yuruyusu",  "Night Walk" },
        { "ay-yansimasi",   "Moon Reflection" },
        { "sessiz-bahce",   "Quiet Garden" },
        { "sisli-tepe",     "Misty Hill" },
        { "half-step",      "Half Step" },
        { "kum-saati",      "Hourglass" },
        { "yagmur-izleri",  "Rain Trails" },
        { "dar-kavsak",     "Tight Crossing" },
        { "ince-gecit",     "Narrow Pass" },
        { "kesisen-raylar", "Crossing Rails" },
        { "yan-kapi",       "Side Gate" },
        { "sisli-yol",      "Foggy Path" },
        { "katman",         "Layers" },
        { "cift-surgu",     "Twin Bolt" },
        { "dolambac",       "Labyrinth" },
        { "return",         "Reversal" },
        { "master",         "Master Lock" },
        { "son-gecit",      "Final Pass" },
    };

    static readonly Dictionary<string, string> LessonEn = new Dictionary<string, string>
    {
        { "first-touch", "Drag empty space to rotate 360°." },
        { "hidden-key",  "Find which rail is free." },
        { "half-step",   "Some pieces must slide halfway first." },
    };

    public static string T(string key)
    {
        if (Ui.TryGetValue(key, out var pair)) return IsTurkish ? pair.tr : pair.en;
        return key;
    }

    public static string F(string key, params object[] args) => string.Format(T(key), args);

    public static string PieceName(string rawName)
    {
        if (IsTurkish || string.IsNullOrEmpty(rawName)) return rawName ?? "";
        return ColorEn.TryGetValue(rawName, out string en) ? en : rawName;
    }

    public static string LevelTitle(TableData level)
    {
        if (level == null) return "";
        if (IsTurkish) return level.title ?? "";
        return TitleEn.TryGetValue(level.id, out string en) ? en : (level.title ?? "");
    }

    public static string LevelLesson(TableData level)
    {
        if (level == null || string.IsNullOrEmpty(level.lesson)) return "";
        if (IsTurkish) return level.lesson;
        return LessonEn.TryGetValue(level.id, out string en) ? en : level.lesson;
    }

    public static string HintDetail(bool canExit, float remaining)
    {
        float abs = Mathf.Abs(remaining);
        string amt = Number(abs);
        if (canExit) return F(Mathf.Abs(abs - 1f) < 0.001f ? "exit_one_fmt" : "exit_fmt", amt);
        return F(remaining < 0f ? "hint_back_fmt" : "hint_fwd_fmt", amt);
    }
}
