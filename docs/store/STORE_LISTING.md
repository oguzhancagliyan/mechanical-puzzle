# Moonclasp — App Store & Google Play Store Listing Pack

Ready-to-paste storefront metadata for **Apple App Store Connect (iOS)** and **Google Play Console (Android)**.

## Identifiers & Store Setup
- **Home-Screen Display Name:** `Moonclasp` (9 chars)
- **iOS Bundle ID:** `studio.gecme.moon` *(update to `app.moonclasp.game` if creating a fresh App Store Connect record)*
- **Android Application ID:** `app.moonclasp.game`
- **Primary Category:** Games → Puzzle
- **Secondary Category:** Games → Board / Casual
- **Age Rating:** `4+` (Apple) / `Everyone` (PEGI 3 / ESRB E — no violence, gambling, or UGC)
- **App Icon:** `Game/Assets/MoonKey/AppIcon.png` (`1024×1024` opaque RGB PNG)
- **Screenshots (`1290×2796` iPhone 6.7" & Android Portrait):** `docs/store/screenshots/en/` and `docs/store/screenshots/tr/`

---

## English (US / Global Primary)
- **Title (27 / 30 chars):** `Moonclasp · 3D Lock Puzzles`
- **Apple Subtitle (29 / 30 chars):** `Slide pins, free the gold key`
- **Google Play Short Description (73 / 80 chars):** `Unlock 100 handcrafted 3D brass locks in a tactile mechanical puzzle game.`
- **Apple Keywords (94 / 100 chars):** `mechanical,logic,brain,teaser,spatial,relaxing,metal,ring,strategy,calm,mind,challenge,rotate`
- **Promotional Text (130 / 170 chars):** `A pearl changes hands. A counterweight rises. Two brass rings come apart. Discover the ingenious workings of 100 handcrafted locks.`

### Description (EN)
The gold key is right there. What’s holding it in place?

Turn a brass lock in your hands. Slide a pin, follow the curve of a ring and look behind the enamel face. Sometimes the smallest movement reveals the entire mechanism.

Moonclasp brings together 100 handcrafted 3D locks across 20 series inspired by the night sky. Every lock has a solution, and every position leaves a way forward.

• Explore 15+ mechanisms, from hidden rear latches to interwoven brass rings.
• Pass pearls between dials, balance counterweights and turn screw keys.
• Inspect every angle with smooth 120Hz rotation and pinch zoom.
• Feel each movement through subtle haptics, accompanied by soft felt piano and harp.
• Build your Museum Collection, earn Gold Mastery Seals and revisit solutions in 3D with Master’s Trace.

Return for seven days of Lunar Gifts and put your spatial reasoning to the test in the Weekly Challenge. The optional Master Pack includes Zen mode for a quieter session.

Take your time. Turn the lock once more. There’s a beautiful moment when the last piece slips into place and the gold key slides free.

---

## Türkçe (TR Localization)
- **Title (27 / 30 chars):** `Moonclasp · Kilit Bulmacası`
- **Apple Subtitle (29 / 30 chars):** `Çevir, kaydır, anahtarı çıkar`
- **Google Play Short Description (77 / 80 chars):** `100 özgün 3B pirinç kilidi çöz. Mekanizmaları keşfet, altın anahtarı çıkar.`
- **Apple Keywords (90 / 100 chars):** `zeka,mantık,mekanik,3d,oyun,düşünme,uzamsal,rahatlatıcı,halka,metal,strateji,zihin,sürgü`
- **Promotional Text (144 / 170 chars):** `Bir inci el değiştirir. Karşı ağırlık yükselir. İç içe geçmiş iki halka ayrılır. Tek tek tasarlanmış 100 kilidin ardındaki mekanizmaları keşfet.`

### Description (TR)
Altın anahtar gözünün önünde. Peki onu yerinde tutan ne?

Pirinç kilidi elinde çevir. Bir sürgüyü kaydır, halkanın kıvrımını takip et, mine kaplı yüzeyin arkasına bak. Bazen küçücük bir hareket, bütün mekanizmanın nasıl çalıştığını ortaya çıkarır.

Moonclasp, gökyüzünden ilham alan 20 seride, tek tek tasarlanmış 100 üç boyutlu kilidi bir araya getiriyor. Her kilidin bir çözümü var. Hangi hamleyi yaparsan yap, çözüme ulaşman her zaman mümkün.

• Gizli arka mandallardan iç içe geçen pirinç halkalara kadar 15’ten fazla mekanizmayı keşfet.
• İncileri kadranlar arasında aktar, karşı ağırlıkları dengele, vidalı anahtarları çevir.
• Akıcı 120 Hz dönüş ve iki parmakla yakınlaştırma sayesinde her açıyı incele.
• Piyano ve arpın yumuşak tınıları eşliğinde her hareketi parmak uçlarında hisset.
• Müze Koleksiyonu’nu genişlet, Altın Ustalık Mühürleri kazan ve Ustanın İzi ile çözümleri üç boyutlu izle.

Yedi gün boyunca Ay Hediyeleri’ni topla. Haftalık Mücadele’de becerini sına. İsteğe bağlı Usta Paketi ile Zen modunda kendi ritminde oyna.

Acele etme. Kilidi bir kez daha çevir. Son parça yerine oturduğunda altın anahtar usulca kayıp çıkacak.

---

## In-App Purchase SKUs (Recommended Soft-Launch Pricing)
| SKU | Type | Suggested Price | Entitlement |
|---|---|---|---|
| `app.moonclasp.master_pack` | Non-Consumable | \$4.99 / ₺149,99 | Unlimited Lives, Unlimited Moves, Unlimited Hints, Ad-Free Zen Mode |
| `app.moonclasp.dust_150` | Consumable | \$1.99 / ₺59,99 | +150 Moon Dust (refills / cosmetic key finishes) |
| `app.moonclasp.dust_500` | Consumable | \$4.99 / ₺149,99 | +500 Moon Dust |

## Privacy & App Review Checklist
- **Export Compliance:** `ITSAppUsesNonExemptEncryption = NO` (injected automatically by `MoonIosPostProcess.cs`).
- **ATT Prompt:** Triggered cleanly via `MoonATT.mm` before optional rewarded ads; app remains 100% playable if user taps *Ask App Not to Track*.
- **Restore Purchases:** Accessible inside **Settings (⚙) → Restore Purchases**.
- **Terms & Privacy:** Built-in readable sheets inside **Settings (⚙)** + host web URLs at `https://moonclasp.app/terms` & `https://moonclasp.app/privacy` before public release.
- **QA Diagnostics (Reviewer/Tester Tip):** Tap the version footer (`Moonclasp · v1.0 · 100 Locks`) 5 times inside Settings to inspect build telemetry, ATT state, and active config variant.
