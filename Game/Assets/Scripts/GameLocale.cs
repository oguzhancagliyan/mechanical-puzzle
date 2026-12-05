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
        { "levels",            ("Bölümler",                          "Levels") },
        { "close",             ("Kapat",                             "Close") },
        { "reset_view",        ("Bakışı sıfırla",                    "Reset view") },
        { "done",              ("Bitti",                             "Done") },
        { "unlocked",          ("Kilit açıldı",                      "Unlocked") },
        { "added_collection",  ("Vitrine eklendi · {0} / {1}",       "Added to Collection · {0} / {1}") },
        { "replay",            ("Yeniden oyna",                      "Play again") },
        { "next_level",        ("Sonraki bölüm",                     "Next level") },
        { "reassemble",        ("Birleştir",                         "Reassemble") },
        { "reassembling",      ("Birleştiriliyor…",                  "Reassembling…") },
        { "tap_piece",         ("Parçaya dokun",                     "Tap a piece") },
        { "selected_fmt",      ("Seçili: {0}",                       "Selected: {0}") },
        { "selected_dual_fmt", ("{0} · 2 eksen",                     "{0} · 2 axes") },
        { "drag_prompt",       ("Seçince parçayı veya oku sürükle",  "Drag piece or arrow to slide") },
        { "drag_depth",        ("Yukarı / aşağı sürükle",            "Drag up or down") },
        { "drag_piece",        ("Parçayı veya oku sürükle",          "Drag the piece or arrow") },
        { "drag_dual",         ("İki eksenden birine sürükle",       "Slide along either axis") },
        { "hint",              ("İpucu",                             "Hint") },
        { "freed_fmt",         ("{0} / {1} ayrıldı",                 "{0} / {1} freed") },
        { "exit_fmt",          ("Çıkış · {0} birim",                 "Exit · {0} units") },
        { "exit_one_fmt",      ("Çıkış · {0} birim",                 "Exit · {0} unit") },
        { "hint_back_fmt",     ("İpucu · Geri {0} birim",            "Hint · Back {0}") },
        { "hint_fwd_fmt",      ("İpucu · İleri {0} birim",           "Hint · Forward {0}") },
        { "undone",            ("Geri alındı.",                      "Undone.") },
        { "no_path",           ("Bir çözüm yolu bulunamadı.",        "No path found.") },
        { "move_done",         ("Hamle tamamlandı.",                 "Move complete.") },
        { "piece_freed",       ("{0} ayrıldı.",                      "{0} freed.") },
        { "blocked",           ("Temas · Bir parça yolu tutuyor",    "Blocked · Piece in the way") },
        { "fixed_notice",      ("Sabit gövde · Renkli parçaları kaydır", "Fixed frame · Slide colored pieces") },
        { "onboard_orbit",     ("360° döndür",                       "Rotate 360°") },
        { "onboard_anchor",    ("Sabit gövde",                       "Fixed frame") },
        { "onboard_captive",   ("Yarım kaydır",                      "Slide halfway") },
        { "onboard_corner",    ("L-kayma · 2 eksen",                 "L-slide · 2 axes") },
        { "lesson_anchor",     ("Taş ve ahşap gövdeler sabittir; renkli parçaları çıkar.", "Stone & wood frames are fixed; free the colored pieces.") },
        { "lesson_captive",    ("Bazı parçalar önce kenara kaydırılır.", "Some pieces must park aside first.") },
        { "lesson_corner",     ("Çift eksenli parça iki yöne kayabilir.", "Dual-axis pieces can slide in two directions.") },
        { "coll_flow",         ("01 · Akış",                         "01 · Flow") },
        { "coll_captive",      ("02 · Esaret",                       "02 · Captive") },
        { "coll_mastery",      ("03 · Ustalık",                      "03 · Mastery") },
        { "copy_log",          ("Veri",                              "Data") },
        { "log_copied",        ("Test verisi kopyalandı.",           "Test data copied.") },
        { "daily_lock",        ("Günün Kilidi",                      "Daily Lock") },
        { "daily_done",        ("Günün Kilidi ✓",                    "Daily Lock ✓") },
        { "showcase",          ("Vitrin",                            "Collection") },
        { "showcase_sub",      ("360° incelemek için döndür",        "Drag to inspect 360°") },
        { "showcase_empty",    ("Önce bir kilit çöz.",               "Solve a lock first.") },
        { "play_lock",         ("Oyna",                              "Play") },
    };

    static readonly Dictionary<string, string> ColorEn = new Dictionary<string, string>
    {
        { "Turuncu",      "Orange" },
        { "Yeşil",        "Green" },
        { "Sarı",         "Yellow" },
        { "Mor",          "Purple" },
        { "Mavi",         "Blue" },
        { "Pembe",        "Pink" },
        { "Taş Gövde",    "Stone Frame" },
        { "Ahşap Gövde",  "Wood Frame" },
    };

    static readonly Dictionary<string, string> TitleEn = new Dictionary<string, string>
    {
        // Collection 01: Flow (1-10)
        { "first-touch",    "First Touch" },
        { "hidden-key",     "Separation" },
        { "gece-yuruyusu",  "Your Turn" },
        { "ay-yansimasi",   "Crosswise" },
        { "sessiz-bahce",   "Breather" },
        { "sisli-tepe",     "Passage" },
        { "half-step",      "Balance" },
        { "kum-saati",      "Release" },
        { "yagmur-izleri",  "Hidden Path" },
        { "dar-kavsak",     "Harmony" },
        // Collection 02: Captive (11-20)
        { "ince-gecit",     "Stone Gate" },
        { "kesisen-raylar", "Window" },
        { "yan-kapi",       "Wooden Cage" },
        { "sisli-yol",      "Captive" },
        { "katman",         "Freedom" },
        { "cift-surgu",     "Pocket" },
        { "dolambac",       "Latch" },
        { "son-gecit",      "Sanctuary" },
        { "return",         "Counterlock" },
        { "master",         "Citadel" },
        // Collection 03: Mastery (21-30)
        { "kose",           "Corner" },
        { "dirsek",         "Elbow" },
        { "sapak",          "Detour" },
        { "labirent",       "Maze" },
        { "esinti",         "Breeze" },
        { "donemec",        "Bend" },
        { "ic-ice",         "Nested" },
        { "zarafet",        "Elegance" },
        { "dugum",          "Knot" },
        { "basyapit",       "Masterpiece" },
    };

    static readonly Dictionary<string, string> LessonEn = new Dictionary<string, string>
    {
        { "first-touch", "Drag empty space to rotate 360°." },
        { "hidden-key",  "Find which rail is free." },
        { "ince-gecit",  "Stone frame is fixed; free the colored pieces." },
        { "sisli-yol",   "Some pieces must park aside first." },
        { "kose",        "Dual-axis pieces can slide in two directions." },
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

    public static string CollectionName(string collectionId)
    {
        if (collectionId == "mastery") return T("coll_mastery");
        if (collectionId == "captive") return T("coll_captive");
        return T("coll_flow");
    }

    public static string HintDetail(bool canExit, float remaining)
    {
        float abs = Mathf.Abs(remaining);
        string amt = Number(abs);
        if (canExit) return F(Mathf.Abs(abs - 1f) < 0.001f ? "exit_one_fmt" : "exit_fmt", amt);
        return F(remaining < 0f ? "hint_back_fmt" : "hint_fwd_fmt", amt);
    }
}
