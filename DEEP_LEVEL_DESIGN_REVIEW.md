# Geçme — Faz 2: Mechanical Depth & Level Design Bağımsız İnceleme Raporu

**Tarih:** 2026-12-05  
**Kapsam:** Mevcut 30 bölümün deterministik mekanik derinlik denetimi + **L16–L20** pilot yeniden tasarımı + Alpha RC regresyon ve UI/UX doğrulama paketi.  
**Stratejik Sınır:** Yeni mekanik veya yeni bölüm eklenmedi; 5×5×5 hacim korundu; yalnızca L16–20 pilot olarak yenilendi (eski tasarımlar `backups/l16-20-pre-depth/` altında saklanmaktadır); commit/push yapılmadı.

---

## 1. Deterministik Analiz Metodolojisi (`tools/DepthAudit.cs` + `tools/audit_depth.py`)

Tüm metrikler oyunun **gerçek üretim C# fizik motoru** (`Game/Assets/Scripts/Motion.cs`, `HintCoordinates.cs`, `HintSolver.cs`) derlenip çalıştırılarak hesaplanmıştır. Hiçbir metrik tahmini değildir ve tek bir BFS çözüm yoluna bakılarak "zorunlu" iddiası yapılmaz.

### Durum Grafı ve Tek-Sürükleme Kuralı
- Her düğüm, `Motion.cs` içindeki geçerli bir parça konum/çıkış durumudur.
- Her kenar, bir oyuncunun **tek bir kesintisiz sürüklemeyle** bir parçayı tek bir eksen boyunca ulaşabildiği farklı bir durağa (`ExitTarget` veya etkileşim zarfı içindeki tam sayı konumu) kaydırmasını temsil eder. Dolayısıyla engelsiz bir rayda 3 birim kaymak 3 hamle değil, **1 hamle** sayılır.
- Etkileşim zarfı, parçanın başlangıç 5×5×5 montaj kutusuyla çakışabileceği sonlu aralıkla sınırlıdır (çıkış kenarları her zaman serbesttir). Bu sayede iki serbest parçanın kutu dışında sonsuza sürüklenmesi engellenirken hiçbir fiziksel çözüm yolu veya kısayol kaybedilmez.
- Grafın `MaxGraphStates = 120.000` veya yardımcı 0-1 BFS aramasının `MaxAugmentedStates = 300.000` sınırına ulaştığı bölümler **`Doğrulandı = Hayır (limit)`** olarak açıkça işaretlenir ve doğrulanmış sayılmaz.

### Hesaplanan Metrikler
1. **Hareketli / Sabit / 2-Eksen Parça Sayısı:** Doğrudan `Motion.MovableCount`, `Fixed(i)`, `AxisCount(i)`.
2. **Başlangıçta Doğrudan Çıkış (`StEx`) ve Oranı:** Başlangıç durumunda `CanExit(p, slot, ±1)` sağlayan hareketli parça sayısı.
3. **İlk Çıkış Öncesi Min. Hazırlık (`Pre1`):** `freed == 0` iken bir kazanma durumuna giden ilk `freed == 1` çıkışına ulaşmak için gereken minimum tek-sürükleme hazırlık hamlesi.
4. **Min. Toplam Hamle (`MinM`):** Başlangıçtan `Won` durumuna en kısa tek-sürükleme yolu (BFS).
5. **Zorunlu Hazırlık Hamlesi (`Prep` / `mandatory_partial_moves`):** Çıkış kenarı ağırlığı `0`, çıkış dışı hazırlık kenarı ağırlığı `1` olan **0-1 BFS / Dijkstra** ile **tüm kazanma yolları** üzerindeki kesin minimum hazırlık hamlesi. Aynı zamanda sözlük sırasıyla `(prep, total_moves)` minimize edilerek **en kolay alternatif çözüm** çıkarılır.
6. **Zorunlu Yön Değişimi (`Rev`):** `(state, dirMask)` üzerinde 0-1 BFS. Aynı `(parça, eksen)` üzerinde zıt yönde hareket ağırlığı `1`, aynı yön veya ilk hareket `0`. Tüm kazanma yolları üzerinde kesin alt sınır.
7. **Zorunlu Eksen Değişimi (`AxSw`):** 2-eksenli parçalar için `(state, axisMask)` üzerinde 0-1 BFS; eksen değiştirme ağırlığı `1`.
8. **Zorunlu Parça Geri Dönüşü (`Rvis`):** `(state, lastPiece, movedMask)` üzerinde 0-1 BFS. Bir parçayı hareket ettirip başka bir parçaya geçtikten sonra ilk parçaya geri dönme ağırlığı `1`.
9. **İlk Çıkış Sonrası Kalan Zorunlu Derinlik (`PostAll`):** Tüm `Won` durumlarından geriye doğru 0-1 BFS ile her durum için kalan minimum hazırlık `remPrep[u]` hesaplanır; ardından tüm kazanılabilir ilk-çıkış durumları (`freed == 1`) üzerindeki minimum alınır. **`PostAll >= 1`**, oyuncunun ilk çıkışı nasıl seçerse seçsin (önceden hazırlık yapsa dahi) ilk parça çıktıktan sonra mutlaka yeni bir mekanik hazırlık problemiyle karşılaşacağının matematiksel kanıtıdır.
10. **Ardışık Serbest Çıkış Zinciri (`FreeChain`):** En kolay çözüm yolunda araya hiç hazırlık hamlesi girmeden art arda çıkan maksimum parça sayısı.
11. **Ulaşılabilir Durumlar ve Kurtarılamayan Çıkmazlar (`Dead`):** `Won` durumlarından geriye erişilemeyen tüm ulaşılabilir düğümlerin sayısı.
12. **Geometrik ve Mekanik Benzerlik:** 24 farklı 3B rotasyon altında maksimum voksel Jaccard katsayısı (`MaxJac`) ve çözüm desen kodu (`P`=hazırlık, `E`=çıkış, `R`=geri dönüş, `A`=eksen değişimi).

---

## 2. Mevcut 30 Bölümün Baseline Analizi (Pilot Öncesi)

Pilot öncesi tüm 30 bölümün analizi oyuncu geri bildirimini kesin olarak doğrulamıştır:

- **L1–L15 arasında** 10 bölüm tamamen `Prep = 0` (`E-E-E` / `E-E-E-E`), 5 bölüm ise yalnızca `Prep = 1` düzeyindedir.
- **Eski L16–L20 arasında hiçbir bölümde `PostAll >= 1` yoktur (`PostAll = 0`)**:
  - Eski **L16 (`cift-surgu`)**: 1 hazırlık hamlesinden sonra 5 parçanın tamamı (`FreeChain = 5`) domino gibi dökülüyordu.
  - Eski **L17 (`dolambac`)**: 2 hazırlık hamlesinden sonra 5 parçanın tamamı (`FreeChain = 5`) art arda çıkıyordu.
  - Eski **L18 (`son-gecit`)**: `Prep = 0`, `E-E-E-E` — mekanik olarak L3 ile birebir aynıydı.
  - Eski **L19 (`return`)** ve **L20 (`master`)**: Her ikisi de `Prep = 3`, `PostAll = 0` düzeyinde kalıyor; L20 koleksiyon finali olarak L19'dan ayrışmıyordu.
- **L23, L24, L26–L30 (7 Ustalık bölümü):** 2-eksenli parçaların 2B düzlemde geniş hareket serbestliği nedeniyle `120.000` durum sınırına ulaşmıştır (`Doğrulandı = Hayır (limit)`). Bu bölümler dürüst biçimde "tam graf doğrulanmadı" olarak işaretlenmiştir; sonraki iterasyonda 2-eksenli durum sıkıştırması ve Ustalık revizyonu ayrıca ele alınmalıdır.

<details>
<summary>Baseline 30 Bölüm Tam Tablosu (Pilot Öncesi)</summary>

| # | ID | Paket | Hareketli | Sabit | 2-Eksen | Başl. Çıkış | Çıkış Oranı | İlk Çıkış Ön Hazırlık (`Pre1`) | Min. Toplam Hamle | Zorunlu Hazırlık (`Prep`) | Zorunlu Yön Değ. (`Rev`) | Zorunlu Eksen Değ. (`AxSw`) | Zorunlu Geri Dönüş (`Rvis`) | İlk Çıkış Sonrası Zorunlu (`PostAll`) | Ardışık Serbest Çıkış | Ulaşılabilir Durum | Çıkmaz | Doğrulandı | Max Jaccard | Çözüm Deseni |
|---:|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|:---:|---:|---|
| 1 | `first-touch` | flow | 3 | 0 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 46 | 0 | Evet | 0.422 | `E-E-E` |
| 2 | `hidden-key` | flow | 3 | 0 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 228 | 0 | Evet | 0.405 | `E-E-E` |
| 3 | `gece-yuruyusu` | flow | 4 | 0 | 0 | 2 | 50% | 0 | 4 | 0 | 0 | 0 | 0 | 0 | 4 | 148 | 0 | Evet | 0.393 | `E-E-E-E` |
| 4 | `ay-yansimasi` | flow | 4 | 0 | 0 | 1 | 25% | 0 | 4 | 0 | 0 | 0 | 0 | 0 | 4 | 791 | 0 | Evet | 0.467 | `E-E-E-E` |
| 5 | `sessiz-bahce` | flow | 3 | 0 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 57 | 0 | Evet | 0.405 | `E-E-E` |
| 6 | `sisli-tepe` | flow | 4 | 0 | 0 | 1 | 25% | 0 | 4 | 0 | 0 | 0 | 0 | 0 | 4 | 929 | 0 | Evet | 0.426 | `E-E-E-E` |
| 7 | `half-step` | flow | 4 | 0 | 0 | 0 | 0% | 1 | 5 | 1 | 0 | 0 | 1 | 0 | 4 | 2535 | 0 | Evet | 0.477 | `P-E-E-RE-E` |
| 8 | `kum-saati` | flow | 4 | 0 | 0 | 1 | 25% | 0 | 4 | 0 | 0 | 0 | 0 | 0 | 4 | 766 | 0 | Evet | 0.450 | `E-E-E-E` |
| 9 | `yagmur-izleri` | flow | 4 | 0 | 0 | 1 | 25% | 0 | 5 | 1 | 0 | 0 | 1 | 0 | 4 | 1521 | 0 | Evet | 0.492 | `P-E-E-E-RE` |
| 10 | `dar-kavsak` | flow | 5 | 0 | 0 | 1 | 20% | 0 | 6 | 1 | 0 | 0 | 1 | 0 | 4 | 5965 | 0 | Evet | 0.470 | `E-P-E-RE-E-E` |
| 11 | `ince-gecit` | captive | 3 | 1 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 84 | 0 | Evet | 0.463 | `E-E-E` |
| 12 | `kesisen-raylar` | captive | 3 | 1 | 0 | 1 | 33% | 0 | 4 | 1 | 1 | 0 | 1 | 0 | 2 | 59 | 0 | Evet | 0.519 | `E-P-E-RE` |
| 13 | `yan-kapi` | captive | 4 | 1 | 0 | 1 | 25% | 0 | 5 | 1 | 1 | 0 | 1 | 0 | 2 | 324 | 0 | Evet | 0.463 | `E-E-P-E-RE` |
| 14 | `sisli-yol` | captive | 4 | 0 | 0 | 0 | 0% | 1 | 5 | 1 | 1 | 0 | 1 | 0 | 4 | 688 | 0 | Evet | 0.500 | `P-E-RE-E-E` |
| 15 | `katman` | captive | 3 | 1 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 37 | 0 | Evet | 0.500 | `E-E-E` |
| 16 | `cift-surgu` | captive | 5 | 0 | 0 | 0 | 0% | 1 | 6 | 1 | 1 | 0 | 1 | 0 | 5 | 2976 | 0 | Evet | 0.518 | `P-E-RE-E-E-E` |
| 17 | `dolambac` | captive | 5 | 0 | 0 | 0 | 0% | 2 | 7 | 2 | 2 | 0 | 2 | 0 | 5 | 6340 | 0 | Evet | 0.509 | `P-P-E-RE-RE-E-E` |
| 18 | `son-gecit` | captive | 4 | 1 | 0 | 1 | 25% | 0 | 4 | 0 | 0 | 0 | 0 | 0 | 4 | 187 | 0 | Evet | 0.509 | `E-E-E-E` |
| 19 | `return` | captive | 4 | 1 | 0 | 0 | 0% | 2 | 7 | 3 | 3 | 0 | 3 | 0 | 3 | 248 | 0 | Evet | 0.488 | `P-P-E-RP-RE-RE-E` |
| 20 | `master` | captive | 5 | 1 | 0 | 0 | 0% | 2 | 8 | 3 | 3 | 0 | 3 | 0 | 3 | 223 | 0 | Evet | 0.476 | `P-P-E-RE-RP-E-E-RE` |
| 21 | `kose` | mastery | 2 | 1 | 1 | 0 | 0% | 1 | 3 | 1 | 0 | 1 | 0 | 0 | 2 | 172 | 0 | Evet | 0.462 | `P-AE-E` |
| 22 | `dirsek` | mastery | 3 | 1 | 1 | 2 | 67% | 0 | 4 | 1 | 0 | 1 | 0 | 0 | 2 | 2398 | 0 | Evet | 0.500 | `E-P-AE-E` |
| 23 | `sapak` | mastery | 4 | 0 | 1 | 0 | 0% | 2 | 6 | 2 | 0 | 1 | 1 | 0 | 4 | 120000 | 0 | Hayır (limit) | 0.500 | `P-P-AE-E-RE-E` |
| 24 | `labirent` | mastery | 3 | 1 | 1 | 1 | 33% | 0 | 6 | 3 | 1 | 1 | 1 | 0 | 2 | 120000 | 0 | Hayır (limit) | 0.474 | `E-P-P-AP-AE-RE` |
| 25 | `esinti` | mastery | 2 | 1 | 1 | 0 | 0% | 1 | 3 | 1 | 0 | 1 | 0 | 0 | 2 | 238 | 0 | Evet | 0.509 | `P-AE-E` |
| 26 | `donemec` | mastery | 4 | 0 | 1 | 1 | 25% | 0 | 6 | 2 | 0 | 1 | 1 | 0 | 3 | 120000 | 0 | Hayır (limit) | 0.516 | `E-P-P-AE-E-RE` |
| 27 | `ic-ice` | mastery | 5 | 0 | 1 | 0 | 0% | 2 | 8 | 3 | 1 | 1 | 2 | 0 | 3 | 120000 | 0 | Hayır (limit) | 0.519 | `P-P-E-RE-P-E-RAE-RE` |
| 28 | `zarafet` | mastery | 3 | 1 | 1 | 1 | 33% | 0 | 4 | 1 | 0 | 1 | 0 | 0 | 2 | 120000 | 0 | Hayır (limit) | 0.491 | `E-P-AE-E` |
| 29 | `dugum` | mastery | 4 | 1 | 1 | 1 | 25% | 0 | 8 | 4 | 1 | 1 | 3 | 0 | 2 | 120000 | 0 | Hayır (limit) | 0.470 | `E-E-P-P-RP-RP-AE-RE` |
| 30 | `basyapit` | mastery | 4 | 1 | 2 | 1 | 25% | 0 | 11 | 7 | 0 | 1 | 6 | 0 | 2 | 120000 | 0 | Hayır (limit) | 0.514 | `E-P-E-P-RP-RP-RP-RP-RP-AE-RE` |

</details>

---

## 3. Pilot Yeniden Tasarım: L16–L20 Eski vs Yeni Karşılaştırması

| Bölüm | Versiyon | Mov/Anc | StEx | Pre1 | MinM | Prep | Rev | Rvis | PostAll | FreeChain | States | Dead | Ok | Fill | MaxJac | Desen |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|:---:|---:|---:|---|
| **L16 Bekleme Cebi** | Eski | 5/0 | 0 | 1 | 6 | 1 | 1 | 1 | 0 | 5 | 2976 | 0 | Evet | 0.392 | 0.518 | `P-E-RE-E-E-E` |
| **L16 Bekleme Cebi** | **Yeni** | **4/1** | **0** | **1** | **6** | **2** | **2** | **2** | **1** | **2** | 80 | 0 | **Evet** | 0.380 | **0.458** | **`P-E-RE-P-E-RE`** |
| **L17 Mandal** | Eski | 5/0 | 0 | 2 | 7 | 2 | 2 | 2 | 0 | 5 | 6340 | 0 | Evet | 0.320 | 0.509 | `P-P-E-RE-RE-E-E` |
| **L17 Mandal** | **Yeni** | **4/1** | **0** | **3** | **7** | **3** | **3** | **3** | **0** | **4** | 70 | 0 | **Evet** | 0.384 | **0.442** | **`P-P-P-E-RE-RE-RE`** |
| **L18 Sığınak** | Eski | 4/1 | 1 | 0 | 4 | 0 | 0 | 0 | 0 | 4 | 187 | 0 | Evet | 0.320 | 0.509 | `E-E-E-E` |
| **L18 Sığınak** | **Yeni** | **4/1** | **1** | **0** | **6** | **2** | **2** | **2** | **2** | **3** | 50 | 0 | **Evet** | 0.360 | **0.431** | **`E-P-P-E-RE-RE`** |
| **L19 Karşı Kilit** | Eski | 4/1 | 0 | 2 | 7 | 3 | 3 | 3 | 0 | 3 | 248 | 0 | Evet | 0.520 | 0.488 | `P-P-E-RP-RE-RE-E` |
| **L19 Karşı Kilit** | **Yeni** | **4/1** | **0** | **2** | **11** | **7** | **4** | **7** | **5** | **2** | 80 | 0 | **Evet** | 0.384 | **0.424** | **`P-P-E-RP-RP-P-RP-RE-RP-RE-RE`** |
| **L20 Hisar** | Eski | 5/1 | 0 | 2 | 8 | 3 | 3 | 3 | 0 | 3 | 223 | 0 | Evet | 0.448 | 0.476 | `P-P-E-RE-RP-E-E-RE` |
| **L20 Hisar** | **Yeni** | **5/1** | **0** | **4** | **13** | **8** | **7** | **8** | **4** | **4** | 320 | 0 | **Evet** | 0.384 | **0.458** | **`P-P-RP-P-E-RP-RP-RP-RP-RE-RE-RE-E`** |

### Pilot Kabul Hedefleri Değerlendirmesi (Dürüst Karne)

| Kabul Hedefi | Durum | Kanıt / Not |
|---|:---:|---|
| 5 bölümün en az 3'ünde başlangıçta doğrudan çıkış olmamalı (`StEx = 0`) | **Karşılandı (4/5)** | L16, L17, L19, L20'de `StEx = 0`; L18 bilinçli olarak `StEx = 1` (akıcı açılışlı rahatlama). |
| İlk çıkış için birden fazla hazırlık hamlesi gereken bölümler (`Pre1 >= 2`) | **Karşılandı (3/5)** | L17 (`Pre1=3`), L19 (`Pre1=2`), L20 (`Pre1=4`). |
| İlk çıkıştan sonra da anlamlı mekanik bağımlılıklar kalmalı (`PostAll >= 1`) | **Karşılandı (4/5)** | L16 (`PostAll=1`), L18 (`PostAll=2`), L19 (`PostAll=5`), L20 (`PostAll=4`). L17 bilinçli olarak 3 mandallı ön kilit (`P-P-P-E-RE-RE-RE`) ritmiyle çeşitlilik sağlar. |
| En az 2 bölümde aynı parçaya tekrar dönmek zorunlu olmalı (`Rvis >= 1`) | **Karşılandı (5/5)** | L16 (`2`), L17 (`3`), L18 (`2`), L19 (`7`), L20 (`8`) — tamamı tüm kazanma yolları üzerinde ispatlandı. |
| L19 ve L20'de yüzeysel kolay alternatif çözüm olmamalı | **Karşılandı** | Tüm graf taramasında (`Ok=Evet`) L19'da min `7` hazırlık (`PostAll=5`), L20'de min `8` hazırlık (`PostAll=4`) zorunludur. |
| L18 görece rahatlama bölümü olarak kalmalı | **Karşılandı** | `StEx=1`, `MinM=6`, `Prep=2`, `States=50` — akıcı ama mekanik derinlikli (`PostAll=2`). |
| L20 Hisar koleksiyonun gerçek finali olmalı | **Karşılandı** | En yüksek `Mov=5`, `Pre1=4`, `MinM=13`, `Prep=8`, `Rev=7`, `Rvis=8`, açık taş hisar silüeti (`fill=0.384`). |
| Kalıcı ve kurtarılamayan çıkmaz bulunmamalı (`Dead = 0`) | **Karşılandı (5/5)** | 5 bölümün tamamı `Ok=Evet` (100% eksiksiz) ve `Dead=0`. |
| Benzersiz geometriler & 5×5×5 hacim & 2-manifold mesh | **Karşılandı** | Tüm pilotlarda `MaxJac <= 0.458`, doluluk `0.360–0.384`, 126/126 kapalı bevel mesh geçti. |

---

## 4. Yeni Pilot Bölümler: Adım Adım Çözüm Yolları ve Kanıtlar

### L16 · Bekleme Cebi (Pocket) (`cift-surgu`)

- **Tasarım amacı:** Bir parçayı geçici konumlandırarak başka bir parçanın yolunu açma — iki ayrı cep döngüsü (`P-E-RE-P-E-RE`).
- **Hacim ve silüet:** `5x4x5`, `38` voksel, doluluk `0.380`, en yakın geometrik komşu `L20(master)` (`rot-Jaccard = 0.458`).
- **Zorunlu mekanik kanıtlar (tüm kazanma yolları üzerinde 100% eksiksiz graf, `80` durum, `0` çıkmaz):**
  - Başlangıçta doğrudan çıkış: `0` (eski: `0`)
  - İlk çıkış öncesi zorunlu hazırlık (`Pre1`): `1` (eski: `1`)
  - İlk çıkış sonrası tüm yollar üzerinde kalan minimum zorunlu hazırlık (`PostAll`): `1` (eski: `0`)
  - Zorunlu yön değişimi (`Rev`): `2` | Zorunlu parça geri dönüşü (`Rvis`): `2`
- **Alternatif kolay çözüm analizi:** En kısa toplam hamleli çözüm (`6` hamle) ile en az hazırlık hamleli en kolay çözüm (`6` hamle, `2` hazırlık) örtüşmektedir; hazırlık hamlesini atlayan daha yüzeysel bir alternatif yol mevcut değildir.
- **En kolay / minimum çözüm yolu (`P-E-RE-P-E-RE`):**

1. **P4 (Mavi)** · yön `-1` · `0 → -1` (hazırlık)
2. **P2 (Sarı)** · yön `+1` · **ÇIKIŞ**
3. **P4 (Mavi)** · yön `+1` · **ÇIKIŞ**
4. **P1 (Yeşil)** · yön `+1` · `0 → 1` (hazırlık)
5. **P3 (Mor)** · yön `+1` · **ÇIKIŞ**
6. **P1 (Yeşil)** · yön `-1` · **ÇIKIŞ**

- **Görseller:** `docs/depth-review/renders/L16_cift-surgu/` (`00_old_geometry.png`, `01_new_angle1_hero.png`, `02_new_angle2_rear.png`, `03_new_angle3_top.png`, `04_stage_after_step1.png`, `05_stage_first_exit.png`, `06_stage_next_lock.png`)

### L17 · Mandal (Latch) (`dolambac`)

- **Tasarım amacı:** Birbirine bağımlı üç sıralı mandal hazırlık hareketi (`P-P-P-E-RE-RE-RE`) ile ilk çıkış kilidini açma.
- **Hacim ve silüet:** `5x5x5`, `48` voksel, doluluk `0.384`, en yakın geometrik komşu `L27(ic-ice)` (`rot-Jaccard = 0.442`).
- **Zorunlu mekanik kanıtlar (tüm kazanma yolları üzerinde 100% eksiksiz graf, `70` durum, `0` çıkmaz):**
  - Başlangıçta doğrudan çıkış: `0` (eski: `0`)
  - İlk çıkış öncesi zorunlu hazırlık (`Pre1`): `3` (eski: `2`)
  - İlk çıkış sonrası tüm yollar üzerinde kalan minimum zorunlu hazırlık (`PostAll`): `0` (eski: `0`)
  - Zorunlu yön değişimi (`Rev`): `3` | Zorunlu parça geri dönüşü (`Rvis`): `3`
- **Alternatif kolay çözüm analizi:** En kısa toplam hamleli çözüm (`7` hamle) ile en az hazırlık hamleli en kolay çözüm (`7` hamle, `3` hazırlık) örtüşmektedir; hazırlık hamlesini atlayan daha yüzeysel bir alternatif yol mevcut değildir.
- **En kolay / minimum çözüm yolu (`P-P-P-E-RE-RE-RE`):**

1. **P3 (Sarı)** · yön `-1` · `0 → -1` (hazırlık)
2. **P1 (Turuncu)** · yön `-1` · `0 → -1` (hazırlık)
3. **P4 (Mor)** · yön `-1` · `0 → -1` (hazırlık)
4. **P2 (Yeşil)** · yön `+1` · **ÇIKIŞ**
5. **P4 (Mor)** · yön `+1` · **ÇIKIŞ**
6. **P1 (Turuncu)** · yön `+1` · **ÇIKIŞ**
7. **P3 (Sarı)** · yön `+1` · **ÇIKIŞ**

- **Görseller:** `docs/depth-review/renders/L17_dolambac/` (`00_old_geometry.png`, `01_new_angle1_hero.png`, `02_new_angle2_rear.png`, `03_new_angle3_top.png`, `04_stage_after_step1.png`, `05_stage_first_exit.png`, `06_stage_next_lock.png`)

### L18 · Sığınak (Sanctuary) (`son-gecit`)

- **Tasarım amacı:** Görece rahatlama bölümü: ilk parça akıcı biçimde çıkar (`StEx=1`), ancak ardından 2 zorunlu hazırlık hamleli gerçek bir iç kilit (`PostAll=2`) ortaya çıkar.
- **Hacim ve silüet:** `5x5x5`, `45` voksel, doluluk `0.360`, en yakın geometrik komşu `L20(master)` (`rot-Jaccard = 0.431`).
- **Zorunlu mekanik kanıtlar (tüm kazanma yolları üzerinde 100% eksiksiz graf, `50` durum, `0` çıkmaz):**
  - Başlangıçta doğrudan çıkış: `1` (eski: `1`)
  - İlk çıkış öncesi zorunlu hazırlık (`Pre1`): `0` (eski: `0`)
  - İlk çıkış sonrası tüm yollar üzerinde kalan minimum zorunlu hazırlık (`PostAll`): `2` (eski: `0`)
  - Zorunlu yön değişimi (`Rev`): `2` | Zorunlu parça geri dönüşü (`Rvis`): `2`
- **Alternatif kolay çözüm analizi:** En kısa toplam hamleli çözüm (`6` hamle) ile en az hazırlık hamleli en kolay çözüm (`6` hamle, `2` hazırlık) örtüşmektedir; hazırlık hamlesini atlayan daha yüzeysel bir alternatif yol mevcut değildir.
- **En kolay / minimum çözüm yolu (`E-P-P-E-RE-RE`):**

1. **P2 (Yeşil)** · yön `+1` · **ÇIKIŞ**
2. **P4 (Mavi)** · yön `-1` · `0 → -1` (hazırlık)
3. **P1 (Turuncu)** · yön `+1` · `0 → 1` (hazırlık)
4. **P3 (Sarı)** · yön `+1` · **ÇIKIŞ**
5. **P1 (Turuncu)** · yön `-1` · **ÇIKIŞ**
6. **P4 (Mavi)** · yön `+1` · **ÇIKIŞ**

- **Görseller:** `docs/depth-review/renders/L18_son-gecit/` (`00_old_geometry.png`, `01_new_angle1_hero.png`, `02_new_angle2_rear.png`, `03_new_angle3_top.png`, `04_stage_after_step1.png`, `05_stage_first_exit.png`, `06_stage_next_lock.png`)

### L19 · Karşı Kilit (Counterlock) (`return`)

- **Tasarım amacı:** Yalnızca 4 hareketli parça ile üç ardışık kilit aşaması, 4 zorunlu yön değişimi ve 7 zorunlu parça geri dönüşü (`Pre1=2`, `PostAll=5`).
- **Hacim ve silüet:** `5x5x5`, `48` voksel, doluluk `0.384`, en yakın geometrik komşu `L07(half-step)` (`rot-Jaccard = 0.424`).
- **Zorunlu mekanik kanıtlar (tüm kazanma yolları üzerinde 100% eksiksiz graf, `80` durum, `0` çıkmaz):**
  - Başlangıçta doğrudan çıkış: `0` (eski: `0`)
  - İlk çıkış öncesi zorunlu hazırlık (`Pre1`): `2` (eski: `2`)
  - İlk çıkış sonrası tüm yollar üzerinde kalan minimum zorunlu hazırlık (`PostAll`): `5` (eski: `0`)
  - Zorunlu yön değişimi (`Rev`): `4` | Zorunlu parça geri dönüşü (`Rvis`): `7`
- **Alternatif kolay çözüm analizi:** En kısa toplam hamleli çözüm (`11` hamle) ile en az hazırlık hamleli en kolay çözüm (`11` hamle, `7` hazırlık) örtüşmektedir; hazırlık hamlesini atlayan daha yüzeysel bir alternatif yol mevcut değildir.
- **En kolay / minimum çözüm yolu (`P-P-E-RP-RP-P-RP-RE-RP-RE-RE`):**

1. **P1 (Turuncu)** · yön `+1` · `0 → 2` (hazırlık)
2. **P4 (Mor)** · yön `+1` · `0 → 1` (hazırlık)
3. **P3 (Sarı)** · yön `-1` · **ÇIKIŞ**
4. **P4 (Mor)** · yön `-1` · `1 → 0` (hazırlık)
5. **P1 (Turuncu)** · yön `-1` · `2 → -1` (hazırlık)
6. **P2 (Yeşil)** · yön `-1` · `0 → -1` (hazırlık)
7. **P4 (Mor)** · yön `-1` · `0 → -1` (hazırlık)
8. **P1 (Turuncu)** · yön `-1` · **ÇIKIŞ**
9. **P4 (Mor)** · yön `+1` · `-1 → 1` (hazırlık)
10. **P2 (Yeşil)** · yön `-1` · **ÇIKIŞ**
11. **P4 (Mor)** · yön `-1` · **ÇIKIŞ**

- **Görseller:** `docs/depth-review/renders/L19_return/` (`00_old_geometry.png`, `01_new_angle1_hero.png`, `02_new_angle2_rear.png`, `03_new_angle3_top.png`, `04_stage_after_step1.png`, `05_stage_first_exit.png`, `06_stage_next_lock.png`)

### L20 · Hisar (Citadel) (`master`)

- **Tasarım amacı:** Koleksiyon 2 finali: 5 hareketli parça + taş gövde; dış kapıyı açmak için 4 hazırlık hamlesi (`Pre1=4`), ardından iç hisar için 4 ardışık hazırlık hamlesi (`PostAll=4`).
- **Hacim ve silüet:** `5x5x5`, `48` voksel, doluluk `0.384`, en yakın geometrik komşu `L16(cift-surgu)` (`rot-Jaccard = 0.458`).
- **Zorunlu mekanik kanıtlar (tüm kazanma yolları üzerinde 100% eksiksiz graf, `320` durum, `0` çıkmaz):**
  - Başlangıçta doğrudan çıkış: `0` (eski: `0`)
  - İlk çıkış öncesi zorunlu hazırlık (`Pre1`): `4` (eski: `2`)
  - İlk çıkış sonrası tüm yollar üzerinde kalan minimum zorunlu hazırlık (`PostAll`): `4` (eski: `0`)
  - Zorunlu yön değişimi (`Rev`): `7` | Zorunlu parça geri dönüşü (`Rvis`): `8`
- **Alternatif kolay çözüm analizi:** En kısa toplam hamleli çözüm (`13` hamle) ile en az hazırlık hamleli en kolay çözüm (`13` hamle, `8` hazırlık) örtüşmektedir; hazırlık hamlesini atlayan daha yüzeysel bir alternatif yol mevcut değildir.
- **En kolay / minimum çözüm yolu (`P-P-RP-P-E-RP-RP-RP-RP-RE-RE-RE-E`):**

1. **P2 (Yeşil)** · yön `+1` · `0 → 1` (hazırlık)
2. **P3 (Sarı)** · yön `-1` · `0 → -2` (hazırlık)
3. **P2 (Yeşil)** · yön `-1` · `1 → 0` (hazırlık)
4. **P4 (Mor)** · yön `-1` · `0 → -2` (hazırlık)
5. **P5 (Mavi)** · yön `+1` · **ÇIKIŞ**
6. **P4 (Mor)** · yön `+1` · `-2 → 1` (hazırlık)
7. **P2 (Yeşil)** · yön `+1` · `0 → 1` (hazırlık)
8. **P3 (Sarı)** · yön `+1` · `-2 → 0` (hazırlık)
9. **P2 (Yeşil)** · yön `-1` · `1 → 0` (hazırlık)
10. **P3 (Sarı)** · yön `+1` · **ÇIKIŞ**
11. **P2 (Yeşil)** · yön `+1` · **ÇIKIŞ**
12. **P4 (Mor)** · yön `-1` · **ÇIKIŞ**
13. **P1 (Turuncu)** · yön `+1` · **ÇIKIŞ**

- **Görseller:** `docs/depth-review/renders/L20_master/` (`00_old_geometry.png`, `01_new_angle1_hero.png`, `02_new_angle2_rear.png`, `03_new_angle3_top.png`, `04_stage_after_step1.png`, `05_stage_first_exit.png`, `06_stage_next_lock.png`)


---

## 5. Güncel 30 Bölüm Zorluk Eğrisi Değerlendirmesi (Pilot Sonrası)

| # | ID | Paket | Hareketli | Sabit | 2-Eksen | Başl. Çıkış | Çıkış Oranı | İlk Çıkış Ön Hazırlık (`Pre1`) | Min. Toplam Hamle | Zorunlu Hazırlık (`Prep`) | Zorunlu Yön Değ. (`Rev`) | Zorunlu Eksen Değ. (`AxSw`) | Zorunlu Geri Dönüş (`Rvis`) | İlk Çıkış Sonrası Zorunlu (`PostAll`) | Ardışık Serbest Çıkış | Ulaşılabilir Durum | Çıkmaz | Doğrulandı | Max Jaccard | Çözüm Deseni |
|---:|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|:---:|---:|---|
| 1 | `first-touch` | flow | 3 | 0 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 46 | 0 | Evet | 0.409 | `E-E-E` |
| 2 | `hidden-key` | flow | 3 | 0 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 228 | 0 | Evet | 0.452 | `E-E-E` |
| 3 | `gece-yuruyusu` | flow | 4 | 0 | 0 | 2 | 50% | 0 | 4 | 0 | 0 | 0 | 0 | 0 | 4 | 148 | 0 | Evet | 0.393 | `E-E-E-E` |
| 4 | `ay-yansimasi` | flow | 4 | 0 | 0 | 1 | 25% | 0 | 4 | 0 | 0 | 0 | 0 | 0 | 4 | 791 | 0 | Evet | 0.467 | `E-E-E-E` |
| 5 | `sessiz-bahce` | flow | 3 | 0 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 57 | 0 | Evet | 0.405 | `E-E-E` |
| 6 | `sisli-tepe` | flow | 4 | 0 | 0 | 1 | 25% | 0 | 4 | 0 | 0 | 0 | 0 | 0 | 4 | 929 | 0 | Evet | 0.426 | `E-E-E-E` |
| 7 | `half-step` | flow | 4 | 0 | 0 | 0 | 0% | 1 | 5 | 1 | 0 | 0 | 1 | 0 | 4 | 2535 | 0 | Evet | 0.477 | `P-E-E-RE-E` |
| 8 | `kum-saati` | flow | 4 | 0 | 0 | 1 | 25% | 0 | 4 | 0 | 0 | 0 | 0 | 0 | 4 | 766 | 0 | Evet | 0.450 | `E-E-E-E` |
| 9 | `yagmur-izleri` | flow | 4 | 0 | 0 | 1 | 25% | 0 | 5 | 1 | 0 | 0 | 1 | 0 | 4 | 1521 | 0 | Evet | 0.436 | `P-E-E-E-RE` |
| 10 | `dar-kavsak` | flow | 5 | 0 | 0 | 1 | 20% | 0 | 6 | 1 | 0 | 0 | 1 | 0 | 4 | 5965 | 0 | Evet | 0.470 | `E-P-E-RE-E-E` |
| 11 | `ince-gecit` | captive | 3 | 1 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 84 | 0 | Evet | 0.463 | `E-E-E` |
| 12 | `kesisen-raylar` | captive | 3 | 1 | 0 | 1 | 33% | 0 | 4 | 1 | 1 | 0 | 1 | 0 | 2 | 59 | 0 | Evet | 0.519 | `E-P-E-RE` |
| 13 | `yan-kapi` | captive | 4 | 1 | 0 | 1 | 25% | 0 | 5 | 1 | 1 | 0 | 1 | 0 | 2 | 324 | 0 | Evet | 0.463 | `E-E-P-E-RE` |
| 14 | `sisli-yol` | captive | 4 | 0 | 0 | 0 | 0% | 1 | 5 | 1 | 1 | 0 | 1 | 0 | 4 | 688 | 0 | Evet | 0.500 | `P-E-RE-E-E` |
| 15 | `katman` | captive | 3 | 1 | 0 | 1 | 33% | 0 | 3 | 0 | 0 | 0 | 0 | 0 | 3 | 37 | 0 | Evet | 0.500 | `E-E-E` |
| 16 | `cift-surgu` | captive | 4 | 1 | 0 | 0 | 0% | 1 | 6 | 2 | 2 | 0 | 2 | 1 | 2 | 80 | 0 | Evet | 0.458 | `P-E-RE-P-E-RE` |
| 17 | `dolambac` | captive | 4 | 1 | 0 | 0 | 0% | 3 | 7 | 3 | 3 | 0 | 3 | 0 | 4 | 70 | 0 | Evet | 0.442 | `P-P-P-E-RE-RE-RE` |
| 18 | `son-gecit` | captive | 4 | 1 | 0 | 1 | 25% | 0 | 6 | 2 | 2 | 0 | 2 | 2 | 3 | 50 | 0 | Evet | 0.431 | `E-P-P-E-RE-RE` |
| 19 | `return` | captive | 4 | 1 | 0 | 0 | 0% | 2 | 11 | 7 | 4 | 0 | 7 | 5 | 2 | 80 | 0 | Evet | 0.424 | `P-P-E-RP-RP-P-RP-RE-RP-RE-RE` |
| 20 | `master` | captive | 5 | 1 | 0 | 0 | 0% | 4 | 13 | 8 | 7 | 0 | 8 | 4 | 4 | 320 | 0 | Evet | 0.458 | `P-P-RP-P-E-RP-RP-RP-RP-RE-RE-RE-E` |
| 21 | `kose` | mastery | 2 | 1 | 1 | 0 | 0% | 1 | 3 | 1 | 0 | 1 | 0 | 0 | 2 | 172 | 0 | Evet | 0.411 | `P-AE-E` |
| 22 | `dirsek` | mastery | 3 | 1 | 1 | 2 | 67% | 0 | 4 | 1 | 0 | 1 | 0 | 0 | 2 | 2398 | 0 | Evet | 0.500 | `E-P-AE-E` |
| 23 | `sapak` | mastery | 4 | 0 | 1 | 0 | 0% | 2 | 6 | 2 | 0 | 1 | 1 | 0 | 4 | 120000 | 0 | Hayır (limit) | 0.500 | `P-P-AE-E-RE-E` |
| 24 | `labirent` | mastery | 3 | 1 | 1 | 1 | 33% | 0 | 6 | 3 | 1 | 1 | 1 | 0 | 2 | 120000 | 0 | Hayır (limit) | 0.470 | `E-P-P-AP-AE-RE` |
| 25 | `esinti` | mastery | 2 | 1 | 1 | 0 | 0% | 1 | 3 | 1 | 0 | 1 | 0 | 0 | 2 | 238 | 0 | Evet | 0.500 | `P-AE-E` |
| 26 | `donemec` | mastery | 4 | 0 | 1 | 1 | 25% | 0 | 6 | 2 | 0 | 1 | 1 | 0 | 3 | 120000 | 0 | Hayır (limit) | 0.516 | `E-P-P-AE-E-RE` |
| 27 | `ic-ice` | mastery | 5 | 0 | 1 | 0 | 0% | 2 | 8 | 3 | 1 | 1 | 2 | 0 | 3 | 120000 | 0 | Hayır (limit) | 0.519 | `P-P-E-RE-P-E-RAE-RE` |
| 28 | `zarafet` | mastery | 3 | 1 | 1 | 1 | 33% | 0 | 4 | 1 | 0 | 1 | 0 | 0 | 2 | 120000 | 0 | Hayır (limit) | 0.491 | `E-P-AE-E` |
| 29 | `dugum` | mastery | 4 | 1 | 1 | 1 | 25% | 0 | 8 | 4 | 1 | 1 | 3 | 0 | 2 | 120000 | 0 | Hayır (limit) | 0.441 | `E-E-P-P-RP-RP-AE-RE` |
| 30 | `basyapit` | mastery | 4 | 1 | 2 | 1 | 25% | 0 | 11 | 7 | 0 | 1 | 6 | 0 | 2 | 120000 | 0 | Hayır (limit) | 0.514 | `E-P-E-P-RP-RP-RP-RP-RP-AE-RE` |

### Zorluk Eğrisi Yorumu
- **Akış (L1–10):** Mevcut hali korundu (L1–6 temel kontrol, L7/L9/L10 ilk 1 hamlelik hazırlık).
- **Esaret (L11–20):** L11–15 öğrenme bandı korundu; **L16–20 pilotu ile gerçek bir dalgalı mekanik derinlik eğrisi** oluştu:
  - `L16` (`Prep 2`, `PostAll 1`, iki cep) → `L17` (`Prep 3`, `Pre1 3`, üçlü mandal) → `L18` (`StEx 1`, `Prep 2`, `PostAll 2`, derinlikli nefes) → `L19` (`Prep 7`, `PostAll 5`, karşı kilit) → `L20` (`Pre1 4`, `PostAll 4`, `MinM 13`, Hisar finali).
- **Ustalık (L21–30) için Gözlem (Sonraki İterasyon Önerisi):** Yeni L19 (`MinM 11, Prep 7`) ve L20 (`MinM 13, Prep 8`) derinliği şu an mevcut L21–28 bölümlerinin önemli bir kısmını (özellikle L22/L25/L28 `Prep=1` ve L23/L26 `Prep=2`) aşmaktadır. Bağımsız değerlendirme sonrası onaylanırsa bir sonraki fazda Ustalık (L21–30) paketinin iki eksenli derinliğini L19–20 çıtasının üzerine taşıyan hedefli revizyon ve L19'un zorluk/hamle temposunun (`11` hamle) oyuncu testlerinde nasıl hissedildiğinin ölçülmesi önerilir.

---

## 6. Versiyonlu Kayıt Sistemi & Geometri Hash Koruması

- `Game/Assets/Scripts/PlayStateStore.cs` `v2` şemasına yükseltildi ve her bölüm için parça hücreleri, eksenler, sabit gövde bayrakları ve ikinci eksenler üzerinden deterministik 64-bit FNV-1a **`ComputeGeometryHash(...)`** eklendi.
- Değiştirilen L16–20 bölümlerinde eski geometriye ait geçici bir yarım puzzle kaydı (`v1` veya farklı `GeometryHash`) varsa, `TryLoadNormal` / `TryLoadDaily` yalnızca ilgili geçici puzzle kaydını temizleyip o bölümü temiz başlatır; oyuncunun tüm bölüm tamamlamaları (`gecme.done.*`), günlük kilit kayıtları, öğreticileri ve analitiği **eksiksiz korunur**.

---

## 7. Görsel İnceleme Paketi Envanteri

### A. Gerçek Blender Cycles Stüdyo Render'ları (`docs/depth-review/renders/`)
Tamamı oyunun gerçek `Piece*.json` bevel mesh'lerinden, `StudioArt` krem arka planı (`#F1EDE5`), mat taş/ahşap ve saten lake materyalleriyle üretilmiştir (toplam **35 görsel**, her pilot bölüm için 7 kare):
- `00_old_geometry.png` — Eski tasarım (karşılaştırma)
- `01_new_angle1_hero.png`, `02_new_angle2_rear.png`, `03_new_angle3_top.png` — Yeni tasarım 3 farklı kamera açısı
- `04_stage_after_step1.png` — İlk hazırlık/açılış hamlesi sonrası durum
- `05_stage_first_exit.png` — İlk parçanın çıkış anı
- `06_stage_next_lock.png` — Sonraki mekanik kilit problemi

### B. Gerçek iOS Simülatör UI/UX Ekran Görüntüleri (`docs/depth-review/ui-screenshots/`)
Hem **iPhone 18 Pro** (standart ekran) hem **iPhone 17e** (dar ekran) üzerinde TR/EN olarak canlı alındı (**32 ekran görüntüsü**):
- **iPhone 18 Pro (`docs/depth-review/ui-screenshots/iphone18pro/`):** `rc2-collection2-tr.png`, `rc2-daily-lock-tr.png`, `rc2-l1-won-tr.png`, `rc2-l11-cue-selected-tr.png`, `rc2-l11-reopened-tr.png`, `rc2-l21-cue-selected-tr.png`, `rc2-menu-home-en.png`, `rc2-menu-home-tr.png`, `rc2-pilot-l16-start-tr.png`, `rc2-pilot-l16-won-tr.png`, `rc2-pilot-l19-start-tr.png`, `rc2-pilot-l20-start-tr.png`, `rc2-reset-armed-tr.png`, `rc2-settings-en.png`, `rc2-settings-tr.png`, `rc2-showcase-tr.png`
- **iPhone 17e (`docs/depth-review/ui-screenshots/iphone17e/`):** `rc2-collection2-tr.png`, `rc2-daily-lock-tr.png`, `rc2-l1-won-tr.png`, `rc2-l11-cue-selected-tr.png`, `rc2-l11-reopened-tr.png`, `rc2-l21-cue-selected-tr.png`, `rc2-menu-home-en.png`, `rc2-menu-home-tr.png`, `rc2-pilot-l16-start-tr.png`, `rc2-pilot-l16-won-tr.png`, `rc2-pilot-l19-start-tr.png`, `rc2-pilot-l20-start-tr.png`, `rc2-reset-armed-tr.png`, `rc2-settings-en.png`, `rc2-settings-tr.png`, `rc2-showcase-tr.png`

---

## 8. Teknik Regresyon ve Test Sonuçları

| Test / Kontrol | Sonuç | Kapsam |
|---|:---:|---|
| `checks/handling/alpha_behavior.py` | **GEÇTİ (4/4)** | `v2` kayıt + geometri hash uyumsuzluğu + Daily izolasyonu + bozuk kayıt reddi; sahte saatle Gün 0→1 (gerçek D1)→Gün 3 + arka plan uyku dışlama; Cinematic production build izolasyonu (`IsBuildEnabled=False`); `analyze_alpha.py` oyuncu funnel vs deneme başarı + tekilleştirme. |
| `checks/handling/alpha_rc.py` | **GEÇTİ** | Zafer koleksiyon rozeti, mekanik öğreticiler, CinematicMode, Alpha analitik, offline analiz aracı. |
| `checks/handling/localization.py` | **GEÇTİ** | 63 UI anahtarı, 30 bölüm başlığı, 8 parça rengi, TR/EN geçişi, dar ekran uzunluk sınırları. |
| `checks/handling/analytics_onboarding.py` | **GEÇTİ** | Yerel JSONL analitik, `IAnalyticsSink`, L1 etkileşimli öğretici. |
| `checks/handling/sprint1_features.py` | **GEÇTİ** | Sabit gövde fiziği, 3 koleksiyon, Tersine Montaj, veri kopyalama. |
| `checks/handling/corner_slide.py` | **GEÇTİ** | 2-eksenli L-kayma süpürmeli çarpışma + `HintSolver` + Vitrin + Günün Kilidi. |
| `checks/handling/undo_hints.py` | **GEÇTİ** | 30 bölümün tamamında canlı BFS ipucu ve çok adımlı Undo geri yükleme. |
| `checks/handling/audio_feel.py` | **GEÇTİ** | 5 WAV foley varlığı, haptics, ses kapatma. |
| `checks/handling/contact.py` | **GEÇTİ** | Temas noktaları, sıfır managed allocation. |
| `checks/handling/ownership.py` | **GEÇTİ** | Çoklu dokunuş sahipliği, yeniden tabanlama, iptal. |
| `checks/bidirectional/coordinates.py` | **GEÇTİ** | `HintCoordinates` çift yönlü durak koordinatları. |
| `checks/demo/catalog_quality.py` | **GEÇTİ** | 30 benzersiz açık silüet, doluluk ≤ 52.0%, max rot-Jaccard 0.519. |
| `checks/demo/meshes.py` | **GEÇTİ** | 30 bölüm, 126 kapalı bevel mesh, geçerli normaller ve sınırlar. |
| XCTest `testAlphaHardeningSuite` (iPhone 18 Pro) | **GEÇTİ (39.4s)** | İlk açılış, TR/EN koleksiyon/ayarlar, 2-tık reset koruması, Vitrin/Günün Kilidi durum izolasyonu, kapat/aç geri yükleme, L11/L21 parça seçilince kaybolmayan öğretici + `?` yeniden açma, yeni Pilot L16 canlı çözüm + L19/L20 yükleme. |
| XCTest `testAlphaHardeningSuite` (iPhone 17e) | **GEÇTİ (43.7s)** | Dar ekranda aynı uçtan uca davranış paketi + sıfır kırpılma görsel onayı. |

---

## 9. iOS Build Durumu ve Gerçek Cihazda Doğrulanması Gerekenler

- **Güncel iOS Device Build:** `Builds/iOS-Device/Unity-iPhone.xcodeproj` yeni L16–20 pilot geometrileri, `v2` geometri hash kayıt sistemi ve **production izolasyonuyla** (Cinematic Mode ve QA probe kapalı) yeniden derlendi; mevcut otomatik imzalama ayarları yerel proje dosyasında korundu (ZIP arşivine dahil edilmedi).
- **Gerçek iPhone üzerinde doğrulanmamış ve manuel test edilmesi gereken noktalar:**
  1. Yeni L16–L20 pilot bölümlerinin gerçek parmak dokunuşuyla oynanış hissi, özellikle **L19 (11 hamle)** ve **L20 (13 hamle)** tempolarının eğlenceli keşif mi yoksa uzunluk hissi mi verdiğinin oyuncu testi.
  2. Gerçek cihazda Taptic Engine haptics ve hoparlör foley ses dengesi (sabit gövdeye temas, sürtünme, çıkış, zafer ve Tersine Montaj).
  3. Eski bir Alpha sürümünden güncel build'e yükseltildiğinde L16–20 üzerinde yarım bırakılmış bir kaydın güvenle sıfırlanıp diğer koleksiyon tamamlamalarının korunduğunun cihazda teyidi.
  4. Gerçek gece aşımında (arka plandan ertesi gün dönüş) D1 retention ve aktif oturum süresinin `Ayarlar → Test verisi → Kopyala` çıktısında doğrulanması.
