"""Verify TR/EN bilingual localization coverage, concise UI strings, and script compilation."""
import json
import re
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / "checks/interlock"))
import compile_overlay


def need(ok, message):
    if not ok:
        raise SystemExit(message)


def main():
    locale_path = root / "Game/Assets/Scripts/GameLocale.cs"
    need(locale_path.exists(), "Missing GameLocale.cs")
    locale_src = locale_path.read_text(encoding="utf-8")

    # 1. Verify systemLanguage auto-detection and PlayerPrefs persistence
    need("Application.systemLanguage" in locale_src, "GameLocale.cs must detect Application.systemLanguage")
    need("gecme.lang" in locale_src, "GameLocale.cs must persist language in PlayerPrefs gecme.lang")
    need("public static void Toggle()" in locale_src, "GameLocale.cs must expose Toggle()")

    # 2. Verify every shipped level id, lesson, and piece color name has an EN mapping
    demo_dir = root / "Game/Assets/Resources/Demo"
    level_files = sorted(demo_dir.glob("*/Level.json"))
    need(len(level_files) == 30, f"Expected 30 levels, found {len(level_files)}")

    piece_names = set()
    for path in level_files:
        data = json.loads(path.read_text(encoding="utf-8"))
        lid = data["id"]
        need(f'"{lid}"' in locale_src, f"Missing EN title mapping in GameLocale.cs for level id '{lid}'")
        if data.get("lesson"):
            # Must appear at least twice (TitleEn + LessonEn)
            need(locale_src.count(f'"{lid}"') >= 2, f"Missing EN lesson mapping for level id '{lid}'")
        for p in data["pieces"]:
            piece_names.add(p["name"])

    for cname in sorted(piece_names):
        need(f'"{cname}"' in locale_src, f"Missing EN color name mapping for '{cname}'")

    # 3. Verify all UI tuple entries are non-empty and concise enough for narrow iPhones
    pairs = re.findall(r'\{\s*"([^"]+)",\s*\("([^"]+)",\s*"([^"]+)"\)\s*\}', locale_src)
    need(len(pairs) >= 20, f"Expected >= 20 UI string pairs, found {len(pairs)}")
    for key, tr, en in pairs:
        need(tr.strip() and en.strip(), f"Empty translation for key '{key}'")
        limit = 64 if key.startswith("lesson_") else 40
        need(len(tr) <= limit and len(en) <= limit, f"UI string too long for narrow portrait bar: {key} ({len(tr)}/{len(en)})")

    # 4. Verify TableHud.cs and InterlockGame.cs use GameLocale and don't leave hardcoded TR UI literals
    hud_src = (root / "Game/Assets/Scripts/TableHud.cs").read_text(encoding="utf-8")
    game_src = (root / "Game/Assets/Scripts/InterlockGame.cs").read_text(encoding="utf-8")

    for forbidden in ("\"Bölümler\"", "\"Bakışı sıfırla\"", "\"Kilit açıldı\"", "\"Parçaya dokun\"", "\"İpucu\"", "\"Yeniden oyna\""):
        need(forbidden not in hud_src, f"TableHud.cs still contains hardcoded literal {forbidden}")
    for forbidden in ("\"Geri alındı.\"", "\"Hamle tamamlandı.\"", "\"Temas · Bir parça yolu tutuyor\""):
        need(forbidden not in game_src, f"InterlockGame.cs still contains hardcoded literal {forbidden}")

    need("LangToggle()" in hud_src and "ToggleLanguage()" in hud_src, "TableHud.cs must expose language toggle")
    need("ToggleLanguage()" in game_src and "GameLocale." in game_src, "InterlockGame.cs must wire GameLocale")

    # 5. Compile all C# scripts against Unity managed assemblies (runs on import of compile_overlay)
    print(f"Localization OK: {len(pairs)} UI keys, {len(level_files)} level titles, {len(piece_names)} piece colors, TR/EN toggle and compilation passed")


if __name__ == "__main__":
    main()
