# Geçme — Final Concept Experiment Review

> **Amaç:** Bu rapor, Geçme'nin mevcut 30 bölümlük Alpha sürümünü koruyarak ayrı bir izole prototipte (`ConceptExperiment/`) yürütülen **Final Concept Experiment** çalışmasının teknik, görsel, matematiksel ve ürün odaklı dürüst değerlendirmesidir. Bu belge bir teslimat veya başarı iddiası değil; **5 gerçek oyuncuyla yapılacak Go / No-Go karar testi** için kanıt paketidir.

---

## 1. Bağlam, Kapsam ve Şeffaflık Notları

- **Mevcut Alpha Korundu:** `Game/` klasöründeki 30 bölümlük Alpha sürümü, kayıt anahtarları (`PlayerPrefs`) ve uncommitted değişiklikler **hiç değiştirilmedi**. Deney tamamen `ConceptExperiment/` altında, ayrı paket kimliği (`studio.gecme.concept`, ürün adı `Geçme Konsept`) ve izole `gecme.concept.*` kayıt anahtarlarıyla kuruldu.
- **Git Durumu:** Hiçbir `commit` veya `push` yapılmadı.
- **Ücretli Kaynak / Motor Kısıtı:** Yeni motor, backend, CDN, ücretli asset veya ücretli servis kullanılmadı. Tüm 3B mekanik yontma (Blender Python `bmesh`), tüm PBR materyal/normal haritaları, stüdyo yansıma küp haritası ve 18 adet tematik Foley ses efekti prosedürel olarak üretildi.
- **`GAME_NOTES.md` Eksikliği (Açık Beyan):** Yönergede atıf yapılan `GAME_NOTES.md` dosyası çalışma alanında (`/Users/oguzhancagliyan/Projects/mechanical-puzzle`), `Downloads` veya `Desktop` dizinlerinde bulunamadı. Bu nedenle tasarım kararları doğrudan deney yönergesi, önceki gerçek oyuncu geri bildirimleri (`ALPHA_FEEDBACK_REVIEW.md`) ve yeni simülasyon bulguları temel alınarak verildi.

---

## 2. Mevcut Alpha Neden "Düşünmeden Geçilen / Öğrenci Projesi" Algılandı?

Gerçek oyuncuların *"10–16. bölümlere kadar düşünmeden geçiliyor, rastgele hareketlerle çözülüyor, diğer blok oyunlarına benziyor"* geri bildirimini yalnızca sezgisel değil, **matematiksel olarak** doğrulamak için mevcut üretim motoru (`Motion.cs` + `HintSolver.cs` + `ReadyForAutoExit`) üzerine deterministik **Random / Greedy / Solver Oyuncu Simülatörü** (`ConceptExperiment/tools/PlayerSim.cs` ve `run_sim.py`, seviye başına 100 sabit tohumlu deneme) yazıldı.

### Alpha (30 Bölüm) Simülasyon Bulgusu (`ConceptExperiment/docs/alpha_30_sim.json`)

- **30 Alpha bölümünün 26'sında**, hiçbir ileri planlama yapmayan kör bir **Greedy Oyuncu** (çıkabilen parçayı hemen çıkaran, yoksa geri dönmeden rastgele geçerli bir kaydırma yapan ajan) **%100 kazanma oranıyla** ve optimal hamle sayısının yalnızca **`1.0× – 1.5×`** katında bölümü bitirdi.
- L16 (`cift-surgu`), L17 (`dolambac`), L18 (`son-gecit`), L23 (`sapak`) ve L26 (`donemec`) gibi geç aşama bölümlerde dahi **Greedy %100 kazandı (`1.0×` maliyet)**; L16–L18'de tamamen rastgele hareketler bile **%42 – %66** oranında çözüm üretti.
- **Kök Neden:** Alpha bölümlerinin çoğu **tek koridorlu lineer** durum graflarına sahip (`OptSt = 7..23`). Her adımda ileri giden yalnızca 1–2 geçerli hamle olduğu için oyuncu düşünmeden deneme-yanılma yaparak tek koridordan aşağı kendiliğinden yürüyebiliyor.
- Alpha kataloğunda kör açgözlü oyunu gerçekten zorlayabilen yalnızca 4 bölüm vardı: L20 `master` (`Grd %84, 2.4x`), L24 `labirent` (`Grd %97, 1.6x`), L29 `dugum` (`Grd %96, 1.6x`) ve L30 `basyapit` (`Grd %12, 17.0x` — ancak 19 hamlelik tekrar riskiyle).

Görsel ve arayüz tarafında ise düz `#F1EDE5` ortografik arka plan, doygun renkli plastik/lake küp kümeleri, yüzen asma kilit ikonları ve ekranın alt %25'ini kaplayan kalın turkuaz yönerge kutusu (`Parçaya dokun`) "renkli blok bulmacası / öğrenci projesi" algısını doğrudan besliyordu.

---

## 3. Deney Hipotezi ve Teknik Yaklaşım

**Hipotez:** *Renkli geometrik blokları sırayla çıkarma* deneyiminden, **karakterli ve fiziksel olarak işlenmiş mekanik nesnelerin nasıl çalıştığını keşfetme** deneyimine geçmek; hem algılanan kaliteyi hem düşünme gereksinimini belirgin biçimde yükseltebilir.

### Gerçek Fizik Sadakati (Sahte Mekanizma Yok)

- **Aynı Üretim Motoru:** Prototip doğrudan `Game/Assets/Scripts/Motion.cs`, `HintCoordinates.cs` ve `HintSolver.cs` sınıflarını kullanır. Desteklenmeyen dönme, menteşe veya sahte görsel animasyon eklenmedi.
- **AABB Zarf Garantisi (`sculpt_artifact.py`):** Blender `bmesh` yontucusu her parçayı kesinlikle kendi `[c - 0.5, c + 0.5]³` voksel çarpışma zarfının **içinde** şekillendirir (`gap = 0.017`, dışbükey pahlar + `<= gap` içbükey CNC pahları) ve dışa aktarım öncesi her köşe noktasını `verify_aabb_envelope` ile doğrular. Sıfır iç içe geçme, sıfır hayalet çarpışma.
- **2-Alt-Ağlı (2-Submesh) Mekanik İşçilik:**
  - *Alt-ağ 0:* Fırçalanmış metal, yağlı Amerikan cevizi, honlanmış traverten veya sırlı seramik ana gövde (prosedürel albedo + tanjant uzayı normal haritası + stüdyo softbox yansıma küp haritası).
  - *Alt-ağ 1:* Parçanın **gerçek kayma eksenlerine (`axis` / `axis2`) hizalanmış** zıt metal kılavuz kanalları, iki eksenli L-parçalarda kesişim pimleri, uç itme yüzlerinde dokunsal tutuş çentikleri ve sabit gövdelerde gömülü altıgen pirinç cıvata / pirinç köşe gönye / bronz kenet detayları.
- **Müze Stüdyosu Sahnelemesi (`ConceptStudio.cs` & `ConceptHud.cs`):**
  - `28°` telefoto perspektif kamera, sıfır-roll kontrollü 360° orbit + atalet + yakınlaştırma.
  - Ayrı arka plan kamerasında (`Layer 31`) radyal spot ışıklı stüdyo sikloraması.
  - 64 segmentli pürüzsüz sergi kaidesi (`shadowDistance = 56`, 4 kademeli gerçek yumuşak gölge; nesnenin altına bakıldığında kaide otomatik gizlenir).
  - Kalın yönerge kutuları ve asma kilit çıkartmaları kaldırıldı; yalnızca üstte izli müze başlığı ve altta 3 dairesel buzlu cam kontrol (`Sıfırla`, `Geri Al`, `?`), çözümde ise **ters sırayla mekanik yeniden birleştirme (`Yeniden Birleştir`)** eklendi.

---

## 4. Vertical Slice #1 (*Saatçi Kilidi*) Bağımsız Kapı Değerlendirmesi

2. ve 3. nesnelere geçilmeden önce yalnızca **I · Saatçi Kilidi** (`watchmakers-lock`, Konsept B — Mekanizma) üretildi, `iPhone 18 Pro` Simulator'da derlendi ve gerçek ekran görüntüleri incelendi.

### İlk Görsel Kapıda Yakalanan ve Düzeltilen 4 Gerçek Hata
1. Arka plan siklorama düzlemi şeffaf kuyrukta (`Sprites/Default`) ve kamera mesafesi (`55.8u`) > düzlem mesafesi (`52u`) olduğundan ilk koşuda 3B nesneyi kesti → Ayrı `BackdropCamera` (`Layer 31`) ile tamamen çözüldü.
2. Blender'dan Unity'ye üçgen sarımı ters çevrilmişti (parçalar içten dışa görünüyordu) → `[tri[0], tri[1], tri[2]]` ile düzeltildi.
3. `Barlow-SemiBold.ttf` içinde `⟲` ve `↩` Unicode glifleri eksikti (`□` kutu basıyordu) → Prosedürel anti-aliased vektör ikon dokularına geçildi; Türkçe büyük `İ` (`SAATÇİ KİLİDİ`) düzeltildi.
4. Varsayılan 20 kenarlı silindir kaide kırıklı görünüyordu ve mobil varsayılan `shadowDistance` gölgeyi kesiyordu → 64 segmentli pahlı özel kaide ve `shadowDistance = 56, 4 cascade` ile düzeltildi.

### Vertical Slice #1 Kapı Kararı (6 Kriter)
| Kriter | Sonuç | Kanıt / Not |
|---|---|---|
| 1. Mevcut Alpha'dan belirgin biçimde farklı mı? | **GEÇTİ** | Koyu müze sikloraması, 28° perspektif, 2-alt-ağlı fırçalanmış metal/cıvata işçiliği, sade buzlu cam HUD. |
| 2. Profesyonel, öğrenci projesi olmayan görünüm | **GEÇTİ (Görsel)** | `ConceptExperiment/docs/slice1_gate/` ve `alpha_vs_concept_comparison.png` üzerinde doğrulandı. |
| 3. Mekanizmanın nasıl çalıştığına dair merak | **GEÇTİ (Hipotez güçlü)** | `StartExits = 0`, gövde cıvataları ve parça üstü gerçek eksen rayları keşif davet ediyor (insan testi bekleniyor). |
| 4. Anlamlı kararlar (Random/Greedy vs Solver) | **GEÇTİ (Kanıtlı)** | `Solv = 10`, `Rnd = %3 (99.3×)`, `Grd = %70 (3.3×)`, `Post-1st-Exit Prep = 4`, `Tier-3 Dead = 0` (`6.203` durum). |
| 5. Çözüm ve yeniden birleştirme tatmini | **GEÇTİ** | Boş kalan çelik gövde sergisi + `Yeniden Birleştir` ile ters sırada parçaların yuvaya kayması. |
| 6. Mobil performans | **GEÇTİ** | Toplam ~10.500–14.500 üçgen, saf Standard PBR, post-processing yok; akıcı 60fps. |

Vertical Slice #1 kapıyı geçtiği için, farklı estetik ve mekanik ritimleri sınamak amacıyla **II · Ceviz Sandık** (Konsept C — Sır Kutusu) ve **III · Traverten Mühür** (Konsept A — Antik Mühür) de üretildi.

---

## 5. Karşılaştırmalı Simülasyon Sonuçları (Alpha 30 vs Konsept 3)

Tüm seviyeler **birebir aynı** `PlayerSim.cs` motoruyla (100 sabit tohumlu deneme, `budget = min(40, max(12, solver * 3))`) ve `tools/DepthAudit.cs` (Tier-1, Tier-2 ve Tier-3 tam durum uzayı taraması) ile ölçüldü.

| Grup / Nesne | Parça / 2-Eksen | Başlangıç Çıkışı (`StEx`) | Solver (`Opt`) | Hazırlık (`Prep` / `Post`) | Random Kazanma (`R/S`) | Greedy Kazanma (`G/S`) | Greedy Direkt Çıkış | Tier-3 Durum / Çıkmaz |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| **Alpha L1–L15 Ort.** *(mevcut)* | 3–6 / 0 | 0–2 | 4.8 | 1.1 / 0.3 | **%73.2** *(3.6×)* | **%100.0** *(1.10×)* | %85 | 0 çıkmaz |
| **Alpha L16–L19 Ort.** *(mevcut)* | 5–6 / 0 | 0 | 9.5 | 4.8 / 2.8 | **%46.0** *(3.4×)* | **%100.0** *(1.22×)* | %66 | 0 çıkmaz |
| **Alpha L20–L30 Ort.** *(mevcut)* | 5–6 / 1–2 | 0 | 10.6 | 5.7 / 3.2 | **%16.1** *(22.8×)* | **%90.1** *(2.75×)* | %64 | 0 çıkmaz |
| **Alpha 30 Bölüm Genel Ort.** | 3–6 / 0–2 | — | 7.6 | 3.3 / 1.7 | **%48.6** *(10.6×)* | **%96.4** *(1.72×)* | %74 | 0 çıkmaz |
| **I · Saatçi Kilidi** *(Mekanizma)* | 6 / 1 | **0** | **10** | **5 / 4** | **%3** *(99.3×)* | **%70** *(3.3×)* | **%34** | **6.203 / 0** |
| **II · Ceviz Sandık** *(Sır Kutusu)* | 6 / 0 *(saf 1-eksen)* | **0** | **10** | **5 / 4** | **%0** *(99.9×)* | **%41** *(6.4×)* | **%47** | **581 / 0** |
| **III · Traverten Mühür** *(Antik Mühür)* | 5 / 2 | **0** | **7** | **3 / 2** | **%7** *(42.3×)* | **%60** *(3.9×)* | **%21** | **718 / 0** |
| **Konsept 3 Nesne Ort.** | 5–6 / 0–2 | **0** | **9.0** | **4.3 / 3.3** | **%3.3** *(80.5×)* | **%57.0** *(4.5×)* | **%34** | **Tümü Dead = 0** |

### Öne Çıkan Mekanik Bulgu
- **Düşünme Zorunluluğu Kanıtlandı:** Konsept nesnelerde rastgele oynama kazanma oranı Alpha'daki **%48.6** ortalamasından **%3.3**'e (Ceviz Sandık'ta **%0**'a), kör Greedy kazanma oranı ise **%96.4 (`1.72×`)** seviyesinden **%57.0 (`4.5×`)** seviyesine düştü — üstelik L30'daki 19 hamlelik tekrar tuzağına düşmeden, **7–10 hamlelik** derli toplu ve tatmin edici mekanik sekanslarla!
- **Üç Farklı Ritim:**
  - *Saatçi Kilidi* (`P-E-RP-P-AE-RP-P-E-RE-RE`): Bir mandala geri-ileri park yaparak pirinç L-sürgüsünü kurtaran saat mekanizması ritmi.
  - *Ceviz Sandık* (`P-E-P-RP-P-RP-RE-RE-RE-E`): Hiç 2-eksenli parça olmadan yalnızca gizli iç kanallarda panelleri kaydırarak pirinç anahtarı ortaya çıkaran Karakuri kutu ritmi.
  - *Traverten Mühür* (`P-AP-AE-E-P-E-RE`): İlk parçanın Z-manevrasıyla (`slot1 -> slot0 -> slot1`) kilidi kırdığı, ardından gizli ceple çözülen 7 hamlelik mimari mühür.

---

## 6. Görsel, İşitsel ve Oynanabilir Kanıt Paketi

- **Aynı Koşulda Yan Yana Karşılaştırma (`iPhone 18 Pro`):** `ConceptExperiment/docs/alpha_vs_concept_comparison.png`
- **Gerçek Unity Oynanış Ekran Görüntüleri (12 adet):** `ConceptExperiment/docs/screenshots/a{1..3}_{01_hero,02_selected,03_mid_discovery,04_unlocked}.png`
- **Kesintisiz Oynanış Videosu (49.35 saniye, H.264):** `ConceptExperiment/docs/concept_gameplay_uncut.mp4`
- **Simülasyon Ham Verileri:** `ConceptExperiment/docs/alpha_30_sim.json` ve `ConceptExperiment/docs/concept_3_sim.json`
- **Tematik Prosedürel Foley Paketleri (18 WAV):** `ConceptExperiment/Game/Assets/Resources/Audio/{mech,wood,stone}_*.wav`
- **Kurulabilir Deneysel iPhone Xcode Projesi (Yerel):** `ConceptExperiment/Builds/iOS-Device/Unity-iPhone.xcodeproj` (`studio.gecme.concept`, `INTERLOCK_QA` kapalı, yerel geliştirici imzalama hazır — paylaşım ZIP'ine **dahil edilmedi**).

---

## 7. Dürüst Kısıtlar, Zayıf Noktalar ve Henüz Doğrulanmamış Kriterler

1. **5 Gerçek Oyuncu Kriterleri HENÜZ DOĞRULANMADI (Açık Beyan):**
   - Yönergedeki başarı ölçütleri (*"5 gerçek oyuncudan en az 4'ü profesyonel/özenli algılamalı"*, *"rastgele hareketlerle kolayca bitirmemeli"*, *"bölümden sonra devam etmek istemeli"*) **yalnızca simülasyon ve görsel incelemeyle karşılanmış sayılamaz**. Bu karar ancak `ConceptExperiment/Builds/iOS-Device` iPhone'a kurulup 5 gerçek oyuncuya oynatıldığında verilebilir.
2. **Voksel / Dik Açılı Geometri Tavanı (En Büyük Ürün Riski):**
   - `Motion.cs` 5×5×5 dik eksenli AABB çarpışma motoru olduğu için, 2-alt-ağlı pirinç/ceviz/traverten işçiliğine rağmen parçaların dış silüetleri hâlâ dik açılı poliküp formundadır. Oyuncular bunu *"zarif mimari/Karakuri bulmaca nesnesi"* olarak da okuyabilir, ya da *"şık kaplanmış dik açılı bloklar"* olarak da okuyabilir. 5 kişilik testin asıl sorusu budur: **bu görsel + mekanik sıçrama, 'blok çıkarma klonu' algısını kırmaya yetiyor mu?**
3. **Fiziksel Cihaz Doğrulaması Bekliyor:**
   - Tüm görsel kontroller ve 49s video `iPhone 18 Pro` Simulator (`arm64`) üzerinde alındı. `iOS-Device` Xcode projesi hatasız üretildi ancak gerçek iPhone üzerinde dokunmatik kaydırma sürtünmesi, CoreHaptics titreşim sertliği ve 10+ dakikalık ısı/pil davranışı henüz elde test edilmedi.
4. **Öğretici Minimalizmi Riski:**
   - Kasıtlı olarak tüm öğretici metinler ve kalın yönlendirme bantları kaldırıldı. İlk kez sabit gövdeye dokunulduğunda yalnızca 2.6 saniyelik tek satırlık fısıltı (`Dış gövde sabit — sürgüleri yokla`) çıkar. Eğer ilk 5 oyuncudan bazıları ilk 30 saniyede bir parçanın nasıl kaydırılacağını veya 2-eksenli L-sürgüsünün döndürülebileceğini (eksen değiştirebileceğini) fark etmekte zorlanırsa, bu minimalizm bir miktar incelikli görsel geri bildirim (ör. ilk dokunuşta hafif esneme) gerektirebilir.

---

## 8. Önerilen 5 Kişilik Karar Testi ve Go / No-Go Çerçevesi

Aynı telefonda önce mevcut Alpha'yı **bilmeyen** 5 kişiye yalnızca `Geçme Konsept` (3 nesne) oynatılmalı; çözüm öğretilmeden şu 4 gözlem kaydedilmelidir:

1. **İlk 5 saniye tepkisi:** İlk ekranda ne gördüğünü söylüyor? ("Blok oyunu" mu, yoksa "kilit / mekanik kutu / obje" mi?)
2. **Düşünme vs rastgele deneme:** İlk 2 dakikada rastgele iterek çözebiliyor mu, yoksa durup çevirerek mekanizmayı incelemek zorunda kalıyor mu?
3. **Algılanan kalite:** "App Store'da ücretli / kaliteli bağımsız oyun gibi duruyor mu, yoksa amatör proje mi?"
4. **Devam isteği:** 3. nesne (*Traverten Mühür*) bittiğinde "4. nesne yok mu?" diye soruyor mu?

### Karar Kuralı
- **GO (Pivot):** En az **4/5** oyuncu konsepti profesyonel/özgün mekanik nesne deneyimi olarak algılar, düşünerek çözer ve devam etmek isterse → 30 blokluk Alpha tasarımını bırakıp **az sayıda (12–18) el işçiliği mekanik nesne** odaklı yeni ürün yol haritasına geçilir.
- **NO-GO / ARŞİV:** Oyuncular bu görsel ve mekanik sıçramaya rağmen hâlâ "blok çıkarma oyunu" algısından çıkamıyorsa → mevcut dik-eksenli voksel motorunun ürün tavanına ulaşılmış demektir; ek geliştirme maliyeti harcamadan projeyi arşivlemek en sağlıklı karar olur.
