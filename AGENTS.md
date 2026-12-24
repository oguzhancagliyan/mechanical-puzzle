# Geçme · Ay Kapısı — Agent Çalışma Sözleşmesi

Bu repo, Unity `6000.3.22f1` ile geliştirilen 3B mekanik kilit bulmacası **Geçme · Ay Kapısı** projesidir (`Game/Assets/MoonKey/`). Yeni bölüm veya mekanik üretirken aşağıdaki kurallar zorunludur.

## 1. Başlamadan Önce Oku
- `docs/studio/QUALITY.md` ve `docs/studio/ART_DIRECTION.md` (`game-studio` v0.2.5 — 5 görsel zanaat katmanı, placeholder yasağı, doğrulama kanıtı).
- `AY_KAPISI.md`, `Game/Assets/MoonKey/MoonDrive.cs`, `MoonLinks.cs`, `KeyPath.cs`, `MoonGame.cs`, `MoonHud.cs`, `MoonGallery.cs`, `MoonCollection.cs` ve `Game/Assets/Editor/MoonBuild.cs`.
- Görsel çıta referansları: `Game/Assets/MoonKey/Backdrops/29_saat.png`, `30_safak.png` ve `docs/moon/` görüntüleri.

## 2. Mevcut İçerik ve Kayıt Koruması
- Mevcut **L01–L30** bölümlerine, onların `Piece*.json` / `Level.json` dosyalarına ve kayıt anahtarlarına (`moon.key.<id>`, `moon.key.moves.<id>`, `moon.key.last`) dokunma.
- Ücretli üçüncü parti sağlayıcı ekleme.

## 3. Gıdım Gıdım Zorluk ve Gerçek Mekanik Kuralı (Seri Üretim)
- Yeni bölümler mevcut son bölümden (L30 sonrası) yumuşak geçişle devam eder; zorluk **gıdım gıdım** artar, aniden sıçrama yapmaz ve birbirinin kopyası dizilimler üretilmez.
- **Gerçek yeni mekanik istendiğinde:** Sadece mevcut X/Y/Z ray sürgülerinin yeni bir dizilimiyle yetinme. L10 (Yörünge), L11 (Yankı), L12 (Asansör) veya L14 (Burgu) gibi `MoonDrive.cs` / `MoonLinks.cs` içine gerçek bir yeni mekanik kuralı ekle ve `KeyPath.cs` çözücüsünün bu yeni kuralı eksiksiz desteklediğinden emin ol.
- **Mekanik öğretim ritmi (birden çok bölüm eklendiğinde):**
  1. Yeni mekaniğin ilk bölümü mekaniği temiz, tek bakışta okunur ve ulaşılabilir hamle sayısında (örn. 5–7 hamle) öğretir.
  2. Sonraki bölümler aynı mekaniği mevcut kilit elemanlarıyla adım adım birleştirir (örn. 7–11 hamle, dengeli durum uzayı, 0 çıkmaz).
- **Çoklu bölüm planı:** 3 veya daha fazla yeni bölüm istendiğinde, kullanıcı doğrudan "sormadan yap" demedikçe önce kısa bir plan tablosu (bölüm no, `slug`/başlık, mekanik, hedef hamle sayısı, arka plan teması) sunup onay al.

## 4. 3B Geometri ve Matematik Doğrulaması (Zorunlu)
1. Bölümü `tools/moon_keys.py` içine ekle ve Blender (`tools/make_solids.py`) ile kapalı pahlı 3B mesh (`Game/Assets/MoonKey/Art/<slug>/Piece*.json` ve `Level.json`) üret.
2. `MESH_ROOT=Game/Assets/MoonKey/Art python3 checks/demo/meshes.py` temiz geçsin (kapalı 2-manifold, geçerli normaller, 0 kopuk hücre, 0 çakışma).
3. `checks/moon/locks.py` ve `checks/moon/Locks.cs` içine yeni bölümü (altın çözüm yolu + mekaniğe özel edge-case testi + beklenen erişilebilir durum sayısıyla) ekle; `python3 checks/moon/locks.py` temiz geçsin (**0 çıkmaz**, tüm erişilebilir durumlar çözülebilir, undo/resume birebir geçer).
4. Toplam otomatik gölge kutusu sayısı (`BuildMergedVolumes` in `MoonGame.cs`) **<= 32** olsun.

## 5. Müze Kalitesi Görsellik ve Sahne Güncellemeleri
- Her yeni bölüm için merkez %50'si sakin negatif alan bırakan özgün **`862×1825`** atmosferik arka plan (`Game/Assets/MoonKey/Backdrops/<NN>_<slug>.png`) üret. Düz renk, basit gradient veya kaba vektör silüet kullanma; görsel üretim aracı yoksa Blender Cycles 3B sahne + boyamsı doku ile yüksek kalitede üret (veya kullanıcıdan görsel iste).
- Şu dosyaları eksiksiz güncelle:
  - `MoonGame.cs` (kamera açısı/genişliği/merkezi, `ApplySkyTheme`, `ThemeLights`, gerekiyorsa seçim/etkileşim)
  - `MoonHud.cs` (ok konumları, Türkçe ipucu ve durum metinleri)
  - `Relic.shader` (gerekiyorsa parça/yıldız/yüzey detayı)
  - `MoonGallery.cs` / `MoonCollection.cs` (yeni bölüm sayısı için `series` başlıkları ve sayfalama taşmadan çalışsın)
  - `Game/Assets/Editor/MoonBuild.cs` (`ids` dizisi)

## 6. Unity Derleme ve Canlı Görsel Denetim
- **Unity `6000.3.22f1` kurulu ortamda (yerel Mac / CI):**
  1. Sırasıyla Unity batchmode ile `MoonBuild.Prepare`, `MoonPortraits.Bake` ve `-buildTarget WebGL -executeMethod MoonBuild.Build` çalıştır.
  2. `checks/moon/web.cjs` regresyon testini canlı WebGL sunucusu üstünde geçir (L01–L02 regresyonu olmasın).
  3. Yeni bölümü canlı WebGL'de **`390×844`** mobil boyutta aç, ekran görüntüsü al ve **bizzat görsel olarak incele**; çerçeveleme, ok çakışması, kontrast veya kesilme varsa düzeltip tekrar derle.
- **Unity Editor olmayan bulut ortamında:**
  - Tüm C#, Blender mesh, `862×1825` backdrop, `meshes.py` ve `locks.py` doğrulamalarını eksiksiz tamamla; Unity batchmode build ve canlı WebGL görsel incelemesini açıkça `unverified (Unity Editor gerekiyor)` olarak raporla. Yapılmamış adımı asla geçmiş gibi yazma.

## 7. Teslimat ve Git Kuralları
- Kullanıcı açıkça onaylamadan `git push` yapma (yerel model kullanılırsa `tools/local-run.sh` akışında ilk adaydan sonra en fazla 5 düzeltme yapılır).
- Raporunda yalnızca fiilen çalıştırıp doğruladığın kanıtları paylaş; test edilmeyen kanalları (canlı ses, fiziksel telefon vb.) `unverified` olarak işaretle.
