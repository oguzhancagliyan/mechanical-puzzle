# Geçme — Product Review 03: Catalog Maturity & Visual Identity
Bu rapor, 30 bölümlük Geçme kataloğunun kamera açısı düzeltmesini, mekanik derinlik olgunlaştırmasını, çok katmanlı denetim aracını (`Tier 1 / Tier 2 / Tier 3`), tam ekran bağımsız menü + gerçek Blender küçük resimli koleksiyon/Vitrin deneyimini ve 2 cihazlı iOS Simulator doğrulamasını özetler.
## 1. Yönetici Özeti
- **Pilot Kamera Açısı Hatası Giderildi:** L16–20 (`cift-surgu`, `dolambac`, `son-gecit`, `return`, `master`) için tüm hareketli parçaların seçilebilirliğini ve 3/4 derinlik okunabilirliğini maksimize eden `yaw`/`pitch` değerleri `tools/pick_camera_angle.py` ile atandı. `StudioView.ResetView()` içine `(0, 0)` gelmesi halinde güvenli `(-38°, 22°)` fallback eklendi ve `checks/demo/catalog_quality.py` artık tüm 30 bölümde `|yaw| >= 20°` ve `14° <= |pitch| <= 38°` şartını zorunlu kılıyor.
- **Katalog Mekanik Olgunlaştırması (15 Bölüm Korundu, 15 Bölüm Olgunlaştırıldı):** L1–5 onboarding, L7, L8 rahatlama, L11 sabit gövde tanıtımı, L12, **kabul edilmiş L16–20 pilot geometrileri** ve L21 iki eksenli tanıtım korundu. Zayıf kalan **15 bölüm** (`L06, L09, L10, L13, L14, L15, L22–30`) 5×5×5 hacim içinde 2-manifold, açık siluet (`fill 0.360–0.363`), yüksek benzersizlik (`max rot-Jaccard = 0.500`) ile evrimsel sentezle olgunlaştırıldı.
- **L30 Başyapıt Gerçek Büyük Final Oldu:** Eski L30 (`StEx=1, MinM=11, Prep=7, Post=0, Rev=0, AxSw=1`) kabul edilen L20'den (`MinM=13, Prep=8, Post=4`) zayıftı. Yeni L30 `basyapit` (`5 hareketli + 1 sabit ahşap gövde + 2 çift eksenli parça`) artık **`StEx=0, Pre1=5, MinM=19, Prep=14, Rev=4, AxSw=2, Rvis=12, Post=9`** ile hem hamle hem mekanik bağımlılık çeşitliliğinde L20'nin açıkça üstünde ve **`Tier 3 Dead=0`** tam doğrulamalıdır.
- **Çok Katmanlı Denetim Güvenilirliği:** `tools/DepthAudit.cs` bit-exact IEEE-754 durum anahtarlarına (`BitConverter.SingleToInt32Bits`), kanıtlanabilir **Per-Piece Exit Dominance** Tier-2 motoruna ve ayrı budamasız Tier-3 çıkmaz sokak aramasına geçirildi. Sonuç: **Tier 1 `HintSolver`: 30/30**, **Tier 2 Kesin Zorunlu Metrikler: 30/30**, **Tier 3 Budamasız Sıfır Çıkmaz Doğrulaması: 29/30**.
- **Tam Ekran Bağımsız Menü, 30 Gerçek Küçük Resim ve Görsel Vitrin:** Blender Cycles ile tüm 30 bölüm kendi `Level.json` (`yaw`, `pitch`) açısından `Game/Assets/Resources/Thumbnails/<id>.png` (`256×256`) olarak üretildi. Menü açıkken tüm oynanış HUD'ı tamamen gizlenir (`DrawFullScreenMenu`). `Devam et` kartı aktif bölümün canlı küçük resmini, 3 koleksiyon kartı imza siluetlerini, Koleksiyon ekranı kaydırılabilir 2 sütunlu görsel kartları, `Vitrin` ise 30 kilitlik görsel müze rafını (çözülenler renkli küçük resim → dokununca 360° inceleme, çözülmeyenler spoilersız kilitli kart) sunar.
- **Zafer Ekranı İyileştirmesi:** `StudioView.FrameSolution` (`radius=2.95`) ve `InterlockGame.ComputeDisplayLayout` (`width <= 6.35`) ile ayrılan parçalar daha tok ve koleksiyonluk ölçekte sergilenir; ilk tamamlamada abartısız `Vitrine eklendi · X / 30` rozeti gösterilir.

## 2. 30 Bölümlük Önce / Sonra Mekanik Derinlik Karşılaştırması
| # | ID | Başlık | Koleksiyon | Durum | Kamera (`yaw/pitch`) | Önce (`Min/Prep/Post/Ax`) | Sonra (`Min/Prep/Post/Ax`) | `StEx` | `Pre1` | `Rev` | `Rvis` | `T1/T2/T3` | `Dead` | `Jac` ||---:|---|---|---|---|---|---:|---:|---:|---:|---:|---:|---|---|---:|| 01 | `first-touch` | İlk Dokunuş | flow | Korundu | -34° / 21° | 3/0/0/0 | **3/0/0/0** | 1 | 0 | 0 | 0 | Y/Y/Y | 0 | 0.000 || 02 | `hidden-key` | Ayrılık | flow | Korundu | -42° / 21° | 3/0/0/0 | **3/0/0/0** | 1 | 0 | 0 | 0 | Y/Y/Y | 0 | 0.000 || 03 | `gece-yuruyusu` | Sıra Sende | flow | Korundu | -46° / 18° | 4/0/0/0 | **4/0/0/0** | 2 | 0 | 0 | 0 | Y/Y/Y | 0 | 0.000 || 04 | `ay-yansimasi` | Çapraz | flow | Korundu | 38° / 22° | 4/0/0/0 | **4/0/0/0** | 1 | 0 | 0 | 0 | Y/Y/Y | 0 | 0.000 || 05 | `sessiz-bahce` | Nefes | flow | Korundu | -36° / 23° | 3/0/0/0 | **3/0/0/0** | 1 | 0 | 0 | 0 | Y/Y/Y | 0 | 0.000 || 06 | `sisli-tepe` | Geçit | flow | Olgunlaştırıldı | -38° / 25° | 4/0/0/0 | **5/1/1/0** | 1 | 0 | 0 | 1 | Y/Y/Y | 0 | 0.000 || 07 | `half-step` | Denge | flow | Korundu | -44° / 20° | 5/1/0/0 | **5/1/0/0** | 0 | 1 | 0 | 1 | Y/Y/Y | 0 | 0.000 || 08 | `kum-saati` | Serbest | flow | Korundu | -38° / 22° | 4/0/0/0 | **4/0/0/0** | 1 | 0 | 0 | 0 | Y/Y/Y | 0 | 0.000 || 09 | `yagmur-izleri` | Gizli Yol | flow | Olgunlaştırıldı | -42° / 25° | 5/1/0/0 | **6/2/2/0** | 2 | 0 | 0 | 2 | Y/Y/Y | 0 | 0.000 || 10 | `dar-kavsak` | Uyum | flow | Olgunlaştırıldı | -34° / 20° | 6/1/0/0 | **7/3/1/0** | 0 | 2 | 2 | 3 | Y/Y/Y | 0 | 0.000 || 11 | `ince-gecit` | Taş Kapı | captive | Korundu | -40° / 22° | 3/0/0/0 | **3/0/0/0** | 1 | 0 | 0 | 0 | Y/Y/Y | 0 | 0.000 || 12 | `kesisen-raylar` | Pencere | captive | Korundu | 42° / 21° | 4/1/1/0 | **4/1/1/0** | 1 | 0 | 1 | 1 | Y/Y/Y | 0 | 0.000 || 13 | `yan-kapi` | Ahşap Kafes | captive | Olgunlaştırıldı | 46° / 25° | 5/1/1/0 | **6/2/1/0** | 0 | 1 | 1 | 2 | Y/Y/Y | 0 | 0.000 || 14 | `sisli-yol` | Tutsak | captive | Olgunlaştırıldı | 42° / 25° | 5/1/0/0 | **7/3/0/0** | 0 | 3 | 1 | 3 | Y/Y/Y | 0 | 0.000 || 15 | `katman` | Özgürlük | captive | Olgunlaştırıldı | -42° / 22° | 3/0/0/0 | **4/1/0/0** | 0 | 1 | 1 | 1 | Y/Y/Y | 0 | 0.000 || 16 | `cift-surgu` | Bekleme Cebi | captive | Pilot korundu + açı | -42° / 25° | 6/2/1/0 | **6/2/1/0** | 0 | 1 | 2 | 2 | Y/Y/Y | 0 | 0.000 || 17 | `dolambac` | Mandal | captive | Pilot korundu + açı | 38° / 22° | 7/3/0/0 | **7/3/0/0** | 0 | 3 | 3 | 3 | Y/Y/Y | 0 | 0.000 || 18 | `son-gecit` | Sığınak | captive | Pilot korundu + açı | 38° / 22° | 6/2/2/0 | **6/2/2/0** | 1 | 0 | 2 | 2 | Y/Y/Y | 0 | 0.000 || 19 | `return` | Karşı Kilit | captive | Pilot korundu + açı | -46° / 22° | 11/7/5/0 | **11/7/5/0** | 0 | 2 | 4 | 7 | Y/Y/Y | 0 | 0.000 || 20 | `master` | Hisar | captive | Pilot korundu + açı | -46° / 25° | 13/8/4/0 | **13/8/4/0** | 0 | 4 | 7 | 8 | Y/Y/Y | 0 | 0.000 || 21 | `kose` | Köşe | mastery | Korundu | -38° / 22° | 3/1/0/1 | **3/1/0/1** | 0 | 1 | 0 | 0 | Y/Y/Y | 0 | 0.000 || 22 | `dirsek` | Dirsek | mastery | Olgunlaştırıldı | -46° / 22° | 4/1/0/1 | **5/2/1/1** | 0 | 1 | 1 | 1 | Y/Y/Y | 0 | 0.000 || 23 | `sapak` | Sapak | mastery | Olgunlaştırıldı | 38° / 22° | 6/2/0/1 | **7/3/2/1** | 1 | 0 | 1 | 2 | Y/Y/Y | 0 | 0.000 || 24 | `labirent` | Labirent | mastery | Olgunlaştırıldı | -42° / 20° | 6/3/2/1 | **8/4/1/1** | 0 | 2 | 3 | 4 | Y/Y/Y | 0 | 0.000 || 25 | `esinti` | Esinti | mastery | Olgunlaştırıldı | -38° / 22° | 3/1/0/1 | **5/2/2/1** | 1 | 0 | 1 | 1 | Y/Y/Y | 0 | 0.000 || 26 | `donemec` | Dönemeç | mastery | Olgunlaştırıldı | 38° / 25° | 6/2/0/1 | **10/6/3/2** | 0 | 3 | 4 | 4 | Y/Y/Y | 0 | 0.000 || 27 | `ic-ice` | İç İçe | mastery | Olgunlaştırıldı | -42° / 25° | 8/3/1/1 | **11/6/3/1** | 0 | 3 | 4 | 5 | Y/Y/cap | cap (T2:0) | 0.000 || 28 | `zarafet` | Zarafet | mastery | Olgunlaştırıldı | 34° / 22° | 4/1/0/1 | **6/3/2/1** | 0 | 1 | 1 | 2 | Y/Y/Y | 0 | 0.000 || 29 | `dugum` | Düğüm | mastery | Olgunlaştırıldı | -46° / 20° | 8/4/3/1 | **11/7/6/4** | 0 | 1 | 3 | 3 | Y/Y/Y | 0 | 0.000 || 30 | `basyapit` | Başyapıt | mastery | Olgunlaştırıldı | -34° / 25° | 11/7/0/1 | **19/14/9/2** | 0 | 5 | 4 | 12 | Y/Y/Y | 0 | 0.000 |
## 3. Zorluk Eğrisi ve Koleksiyon Dengesi
- **01 · Akış (`L01–L10`):** `Prep` eğrisi `0, 0, 0, 0, 0` (L1–5 temiz onboarding) → `1` (L6) → `1` (L7) → `0` (L8 rahatlama) → `2` (L9, `Post=2`) → **`3` (L10 Akış Finali: `StEx=0, Pre1=2, MinM=7, Prep=3, Rev=2, Post=1`)**.
- **02 · Esaret (`L11–L20`):** `Prep` eğrisi `0` (L11 sabit gövde tanıtımı) → `1` (L12, `Post=1`) → `2` (L13, `StEx=0, Post=1`) → `3` (L14 tutsak anahtar, `StEx=0, Pre1=3`) → `1` (L15 rahatlama, `P-E-RE-E` — artık L1 kopyası değil) → `2, 3, 2, 7, 8` (L16–20 kabul edilen pilot geometrileri, artık 3/4 eğik açılı!).
- **03 · Ustalık (`L21–L30`):** `Prep` eğrisi `1` (L21 2-eksen tanıtımı) → `2` (L22, `AxSw=1, Post=1`) → `3` (L23, `AxSw=1, Post=2`) → `4` (L24, `Pre1=2, Rev=3, Post=1`) → `2` (L25 rahatlama, `AxSw=1, Post=2`) → `6` (L26, `AxSw=2, Post=3`) → `6` (L27, `Pre1=3, Post=3`) → `3` (L28 rahatlama, `StEx=0, Post=2`) → `7` (L29, `AxSw=4, Post=6`) → **`14` (L30 Başyapıt: `StEx=0, Pre1=5, MinM=19, Prep=14, Rev=4, AxSw=2, Rvis=12, Post=9`)**.

## 4. Denetim Güvenilirliği ve Arama Sınırı Şeffaflığı
- **Katman Ayrımı:** `tools/DepthAudit.cs` ve `tools/audit_depth.py` artık üç doğrulama katmanını asla birbirine karıştırmaz:
  1. **Tier 1 (`hint_solver_ok`):** Canlı `HintSolver.TryNext` + üretim `Motion.cs` ile baştan sona çözülebilirlik (**30/30**).
  2. **Tier 2 (`tier2_exact_mandatory`):** Bit-exact IEEE-754 anahtar (`ExactStateKey`) ve kanıtlanabilir Per-Piece Exit Dominance grafıyla kesin zorunlu metrikler (**30/30**, tüm bölümlerde `4..35` optimal durum, `0` optimal çıkmaz).
  3. **Tier 3 (`tier3_exact_dead_ends`):** Budamasız tam erişilebilir uzayda çıkmaz sokak kontrolü (`MaxDeadEndStates = 40.000`, **29/30** tam doğrulandı).
- **Tier 3 Sınırına Takılan Bölümler (Açık Liste):**
  - L27 `ic-ice` (`reachable_states >= 40000`, Tier-2 `optimal_states=14`, `optimal_dead_ends=0`) — Tier 1 ve Tier 2 %100 kesin doğrulandı; yalnızca budamasız optimal-dışı ara durak uzayı 40.000 durum sınırına ulaştığı için Tier 3 çıkmaz sokak sayısı `cap` olarak raporlanmıştır.
- **Güvenilirlik Test Paketi (`checks/handling/audit_reliability.py`):**
  - Bit-exact `ExactStateKey` testi (`0.5001f` vs `0.5004f` çakışmasızlığı ve `-0.0f / +0.0f` normalizasyonu): **GEÇTİ**
  - 30 bölümde 90 kesirli-ofset (`0.25`, `0.375`, `0.625`) oynanış ve `Motion.cs` ↔ `HintSolver.cs` senkron testi: **GEÇTİ**
  - 6 temsili 1-eksenli / 2-eksenli bölümde Tier-2 Exit-Dominance ↔ Budamasız Tarama eşitlik çapraz kontrolü: **GEÇTİ**

## 5. Olgunlaştırılan Bölümlerin Doğrulanmış Çözüm Yolları (Özet)
- **L06 Geçit (`sisli-tepe`)** — `E-P-E-E-RE` (`Min 5, Prep 1, Post 1, AxSw 0`):
  Hardal(+ÇIK) → Turuncu(-→-1) → Adaçayı(-ÇIK) → Petrol(-ÇIK) → Turuncu(-ÇIK)
- **L09 Gizli Yol (`yagmur-izleri`)** — `E-E-P-P-RE-RE` (`Min 6, Prep 2, Post 2, AxSw 0`):
  Hardal(-ÇIK) → Adaçayı(+ÇIK) → Petrol(+→1) → Turuncu(-→-1) → Petrol(+ÇIK) → Turuncu(-ÇIK)
- **L10 Uyum (`dar-kavsak`)** — `P-P-E-E-RP-RE-RE` (`Min 7, Prep 3, Post 1, AxSw 0`):
  Adaçayı(+→1) → Erik(+→1) → Kobalt(+ÇIK) → Hardal(-ÇIK) → Erik(-→0) → Adaçayı(-ÇIK) → Erik(-ÇIK)
- **L13 Ahşap Kafes (`yan-kapi`)** — `P-E-P-E-RE-RE` (`Min 6, Prep 2, Post 1, AxSw 0`):
  Hardal(+→1) → Erik(+ÇIK) → Kobalt(-→-1) → Adaçayı(-ÇIK) → Kobalt(-ÇIK) → Hardal(-ÇIK)
- **L14 Tutsak (`sisli-yol`)** — `P-P-P-E-RE-RE-RE` (`Min 7, Prep 3, Post 0, AxSw 0`):
  Petrol(+→1) → Kobalt(+→1) → Turuncu(+→1) → Erik(-ÇIK) → Petrol(+ÇIK) → Kobalt(+ÇIK) → Turuncu(-ÇIK)
- **L15 Özgürlük (`katman`)** — `P-E-RE-E` (`Min 4, Prep 1, Post 0, AxSw 0`):
  Turuncu(-→-1) → Petrol(+ÇIK) → Turuncu(+ÇIK) → Hardal(+ÇIK)
- **L22 Dirsek (`dirsek`)** — `P-E-RP-AE-E` (`Min 5, Prep 2, Post 1, AxSw 1`):
  Hardal(+→1) → Kobalt(-ÇIK) → Hardal(-→-1) → Hardal[eksen2](-ÇIK) → Adaçayı(+ÇIK)
- **L23 Sapak (`sapak`)** — `E-P-P-RP-RAE-RE-E` (`Min 7, Prep 3, Post 2, AxSw 1`):
  Erik(+ÇIK) → Turuncu(+→1) → Kobalt[eksen2](+→1) → Turuncu(+→2) → Kobalt(+ÇIK) → Turuncu(-ÇIK) → Petrol(-ÇIK)
- **L24 Labirent (`labirent`)** — `P-P-E-P-RP-RAE-RE-RE` (`Min 8, Prep 4, Post 1, AxSw 1`):
  Adaçayı(-→-1) → Petrol(+→1) → Hardal(+ÇIK) → Turuncu(-→-1) → Petrol(-→-1) → Turuncu[eksen2](+ÇIK) → Petrol(+ÇIK) → Adaçayı(+ÇIK)
- **L25 Esinti (`esinti`)** — `E-P-P-AE-RE` (`Min 5, Prep 2, Post 2, AxSw 1`):
  Kobalt(+ÇIK) → Adaçayı(-→-1) → Hardal(+→1) → Hardal[eksen2](-ÇIK) → Adaçayı(+ÇIK)
- **L26 Dönemeç (`donemec`)** — `P-P-P-AE-RP-RP-P-AE-RE-RE` (`Min 10, Prep 6, Post 3, AxSw 2`):
  Petrol(-→-1) → Turuncu(+→1) → Erik[eksen2](+→1) → Erik(-ÇIK) → Turuncu(-→0) → Petrol(+→0) → Kobalt[eksen2](+→1) → Kobalt(-ÇIK) → Petrol(-ÇIK) → Turuncu(+ÇIK)
- **L27 İç İçe (`ic-ice`)** — `P-P-P-AE-RP-RP-P-E-RE-RE-RE` (`Min 11, Prep 6, Post 3, AxSw 1`):
  Adaçayı(-→-1) → Hardal(-→-1) → Turuncu[eksen2](+→1) → Turuncu(-ÇIK) → Hardal(-→-2) → Adaçayı(+→0) → Kobalt(+→1) → Petrol(-ÇIK) → Kobalt(-ÇIK) → Adaçayı(-ÇIK) → Hardal(+ÇIK)
- **L28 Zarafet (`zarafet`)** — `P-E-RP-P-AE-RE` (`Min 6, Prep 3, Post 2, AxSw 1`):
  Adaçayı(+→1) → Kobalt(-ÇIK) → Adaçayı(-→-1) → Hardal[eksen2](-→-2) → Hardal(-ÇIK) → Adaçayı(-ÇIK)
- **L29 Düğüm (`dugum`)** — `P-E-P-AP-P-RE-RE-RP-AP-AP-AE` (`Min 11, Prep 7, Post 6, AxSw 4`):
  Turuncu(-→-1) → Petrol(+ÇIK) → Kobalt[eksen2](+→1) → Kobalt(-→-1) → Erik(-→-1) → Turuncu(-ÇIK) → Erik(+ÇIK) → Kobalt(+→0) → Kobalt[eksen2](-→0) → Kobalt(+→1) → Kobalt[eksen2](-ÇIK)
- **L30 Başyapıt (`basyapit`)** — `P-P-P-RP-P-E-RE-RP-RP-RP-RP-RP-RP-RP-RP-AE-RP-AE-RE` (`Min 19, Prep 14, Post 9, AxSw 2`):
  Petrol[eksen2](+→1) → Hardal(+→1) → Turuncu[eksen2](+→1) → Hardal(+→2) → Kobalt(+→1) → Adaçayı(-ÇIK) → Kobalt(-ÇIK) → Hardal(-→1) → Turuncu[eksen2](-→0) → Hardal(-→0) → Turuncu[eksen2](-→-1) → Hardal(-→-1) → Turuncu[eksen2](-→-2) → Hardal(-→-2) → Turuncu[eksen2](-→-3) → Turuncu(+ÇIK) → Petrol[eksen2](-→0) → Petrol(-ÇIK) → Hardal(-ÇIK)

## 6. Görsel Doğrulama, Otomatik Testler ve 2 Cihazlı Simülatör Kanıtları
- **Blender Stüdyo Görselleri:**
  - 30 bölümlük ana görsel katalog sayfası: `docs/catalog-review/catalog_30_sheet.png`
  - Önce / Sonra karşılaştırma sayfası (L06, L10, L15, L22, L26, L30): `docs/catalog-review/before_after_matured.png`
  - 30 adet `256×256` oyun içi küçük resim: `Game/Assets/Resources/Thumbnails/<id>.png`
- **Otomatik & Davranışsal Testler (14/14 GEÇTİ):** `alpha_behavior.py`, `audit_reliability.py`, `alpha_rc.py`, `localization.py`, `analytics_onboarding.py`, `sprint1_features.py`, `corner_slide.py`, `undo_hints.py`, `audio_feel.py`, `contact.py`, `ownership.py`, `coordinates.py`, `catalog_quality.py`, `meshes.py`.
- **Gerçek iOS Simulator XCTest Yakalamaları (28 ekran görüntüsü — 14 × 2 cihaz):**
  - `docs/catalog-review/ui-screenshots/iphone18pro/` (`iPhone 18 Pro`, TR & EN)
  - `docs/catalog-review/ui-screenshots/iphone17e/` (dar ekran `iPhone 17e`, TR & EN)
  - Doğrulananlar: İlk açılışta doğrudan L1'e giriş, tam ekran menüde sıfır oynanış HUD sızıntısı, canlı küçük resimli `Devam et` kartı, 3 görsel koleksiyon kartı, kaydırılabilir 2 sütunlu görsel koleksiyon ızgarası, spoilersız 30 kilitlik Vitrin galerisi → 360° inceleme geçişi, L19 ve L30'un eğik 3/4 kamera açısıyla açılması, Günlük Kilit & durum izolasyonu, Ayarlar ve TR/EN geçişi.

## 7. Fiziksel iPhone Üzerinde Manuel Kontrol Gerektiren Alanlar
Aşağıdaki davranışlar iOS Simulator ve deterministik testlerle doğrulanmamış olup fiziksel iPhone üzerinde son oyuncu testinde kontrol edilmelidir:
1. **Dokunsal (Haptic) Titreşim Hissi:** `Handheld` / CoreHaptics temas, serbest bırakma ve zafer geri bildirimlerinin fiziksel motor yoğunluğu.
2. **Gerçek Hoparlör / Kulaklık Foley Dengesi:** Ahşap/seramik sürtünme ve zafer akoru seslerinin gerçek ortam ses seviyesinde dengesi.
3. **Uzun Süreli Parmak Ergonomisi ve 2 Eksenli L-Kayma Sürükleme Hissi:** Özellikle L26–L30 gibi derin 2-eksenli bölümlerde başparmak sürükleme eşiği ve kaydırılabilir Koleksiyon/Vitrin listelerindeki atalet hissi.
4. **Uygulama Arka Plan / Kilit Ekranı / Gerçek Cihaz Bellek Ömrü:** iOS cihazda uzun arka plan uykusu sonrası `PlayStateStore` `v2` kurtarma ve pil/ısınma profili.
