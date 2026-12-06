# Geçme — Alpha Player Feedback & Premium Feel İnceleme Raporu (`ALPHA_FEEDBACK_REVIEW.md`)

Bu rapor, ilk gerçek oyuncu testlerinden gelen geri bildirimler doğrultusunda uygulanan **7 deneyimsel iyileştirmeyi** (yeni bölüm veya yeni mekanik eklemeden), davranışsal regresyon sonuçlarını, önce/sonra görsel kanıtlarını ve L10–L16 zorluk geri bildirimi analizini sunar.

---

## 1. Uygulanan İyileştirmeler (Özet)

### 1.1 Sabit Gövdelerin Görsel ve Dokunsal Okunabilirliği
- **Prosedürel Yüzey Dokuları + Normal Haritası (`StudioArt.cs`, `TableData.cs`):**
  - `SolidData.MakeMesh` içine pahlı 3B küp yüzeylerine bozulmasız oturan triplanar kutu UV eşlemesi ve tanjant hesabı (`RecalculateTangents`) eklendi.
  - İki sakin, yerel prosedürel 128×128 yüzey + normal haritası eklendi: **Gözenekli Traverten Taş** (*Taş Gövde*) ve **Fırçalanmış Ceviz Ahşap Damarı** (*Ahşap Gövde*).
  - Hareketli renkli lake parçaların parlaklığı `_Glossiness = 0.62`, sabit gövdelerin matlığı `_Glossiness = 0.06` + `_BumpScale = 0.58–0.72` olarak ayarlandı; renk farkına ek olarak belirgin doku ve yüzey parlaklık kontrastı oluşturuldu.
- **Sabit Gövde Dokunuş Geri Bildirimi (`StudioView.cs`, `InterlockGame.cs`, `ContactFeedback.cs`):**
  - Sabit gövdeye dokunulduğunda sönümlü mikro-titreme (`PulseFixed`, 180 ms) + ağır mat taş/ahşap tok sesi (`AnchorThud.wav`) + sert iOS `UIImpactFeedbackStyleRigid` titreşimi (`GecmeFixedThud`) tetiklenir.
  - Sabit gövde üzerinden sürükleyerek kamera döndürme davranışı korundu.

### 1.2 Bağlamsal, Dünya-Uzayı Görsel Öğreticiler (`TableHud.cs`, `InterlockGame.cs`)
- Pasif sağ-üst `?` metin bağımlılığı kaldırıldı; yeni mekaniklerle ilk karşılaşmada **doğrudan 3B bulmacanın üzerine/yanına** dokunuşu engellemeyen animasyonlu görsel gösterimler eklendi:
  - **L01 (*İlk Dokunuş*):** Bulmacanın hemen altında 360° kıvrımlı yörünge yayı + kayan parmak noktası.
  - **L11 (*Taş Kapı* — Sabit Gövde):** Sabit taş bloğun üzerinde titreşen kilit rozeti + renkli hareketli parçada yumuşak vurgu.
  - **L14 (*Tutsak* — Tutsak Anahtar):** Hareketli bir parçanın gerçek ekran ekseninde yarıya kadar kayıp durma çentiğinde bekleyen hayalet ray animasyonu (çözüm sırasını ifşa etmeden).
  - **L21 (*Köşe* — 2 Eksenli L-Kayma):** Çift eksenli parçanın iki gerçek ekran ekseni boyunca 90° dönen L-yolu ve kayan nokta animasyonu.
- **Takılma Durumunda Otomatik Tekrar (`stuckCueUntil`):** Oyuncu sabit gövdeye üst üste ≥2 kez dokunur veya bloklu çarpışmaya ≥3 kez girerse ilgili görsel gösterim otomatik olarak yeniden canlanır. `?` düğmesi yalnızca isteğe bağlı tekrar gösterim için bırakıldı.

### 1.3 Sıfır-Roll Kontrollü 360° Orbit Kamera (`StudioView.cs`)
- İstemsiz çapraz yatma (roll) biriktiren serbest Trackball (`Quaternion.FromToRotation`) kaldırıldı.
- Yeni Euler kontrollü orbit:
  - Yatay eksende sınırsız 360° dönüş (`yaw`).
  - Dikey eksende alt ve üst incelemeye izin veren geniş `[-82°, +82°]` aralığı (`pitch`) — kutup sıçraması ve yön tersine dönmesi yok.
  - Kamera roll açısı matematiksel olarak daima `0°` (`Quaternion.Euler(pitch, yaw, 0)`).
  - Parmak bırakıldığında çok kısa sönümlü atalet (`exp(-14·dt)`) ve herhangi bir dokunuş/parça seçiminde anında durma (`StopOrbitInertia`).
  - `Bakışı sıfırla` için 240 ms yumuşak ease-out-cubic geçiş (`ResetViewAnimated`).
  - `Motion.cs` fizik koordinatları ve çarpışma kuralları hiç değiştirilmedi.

### 1.4 Sadeleştirilmiş Navigasyon Hiyerarşisi (`TableHud.cs`, `GameLocale.cs`)
- **Oyun Ekranı:** Aktif bölüm numarası ve toplam sayı (`01 / 30` … `30 / 30`) başlığın hemen yanında daima görünür.
- **Ana Menü Hiyerarşisi:**
  1. Üst şerit: `Geçme` marka kimliği + `Ayarlar` + `Kapat`.
  2. En baskın kart: Büyük aktif bulmaca stüdyo görseli (`126×126`), büyük `#02 / 30` numarası, bölüm adı ve tam genişlikte `Oyna` / `Devam et` ana düğmesi (tamamlanmış bölümden sonra otomatik sıradaki tamamlanmamış bölüme yönlenir).
  3. Belirgin `Bölümler` kartı → tek bir kaydırılabilir ekranda 30 bölümün tamamını `01 · Akış`, `02 · Esaret`, `03 · Ustalık` başlıkları altında gruplu olarak açar (`Tümü / Akış / Esaret / Ustalık` hızlı filtre çubuğuyla; koleksiyon kavramını öğrenmeden doğrudan bölüm seçilebilir).
  4. İkincil alt satır: `Günün Bulmacası` (*Daily Puzzle*) ve `Koleksiyonum` (*My Collection* — 30 kilitlik görsel raf → 360° inceleme).

### 1.5 Erken, Çarpışmasız Otomatik Parça Ayrılması (`Motion.cs`, `InterlockGame.cs`)
- **Kök Neden:** Önceki `Motion.Separation()` kuralı, parçanın tüm kalan parçaların global eksen kutusunu geçmesini beklediği için oyuncular fiziksel olarak serbest kalmış parçaları 3–5 birim boyunca ekran dışına sürüklemek zorunda kalıyordu.
- **Çözüm (`Motion.ReadyForAutoExit`):**
  - Yalnızca `CanExit(piece, axisSlot, direction) == true` olduğunda (kalan tüm çıkış yolu %100 çarpışmasızsa) çalışır.
  - Kilit dişlerini geçip `>= 0.48` birim (veya net açık yolda `>= 1.15` birim; parmak bırakıldığında `>= 0.55–0.65` birim) çekildiğinde manuel sürükleme sonlanır ve 340 ms yumuşak ease-out-cubic çıkış animasyonuyla parça ayrılır.
  - Kısmi duraklar (`CanExit == false`), 0.20 birimlik küçük dokunuşlar ve kısmi ipucu hedefleri asla yanlışlıkla otomatik çıkışa dönüşmez.
  - Undo (`pendingUndo`) ve Tersine Montaj (`solveSteps`) bütünlüğü ile `HintSolver`/`DepthAudit` kuralları %100 korundu.

### 1.6 Premium Game Feel ve Foley Ses Yenilemesi (`tools/make_audio.py`, `ContactFeedback.cs`, `GecmeContact.mm`)
- Tüm sesler fiziksel rezonans modellemesiyle (gül ağacı/seramik modları, bant geçiren kayma sürtünmesi, sıcak kalimba/vibrafon zafer akoru, sıfır lisanssız/ücretli paket) **8 ayrı WAV** dosyasına genişletildi: `Select.wav`, `Settle.wav`, `Contact.wav`, `AnchorThud.wav`, `UiTap.wav`, `Slide.wav`, `Release.wav`, `Win.wav`.
- Ayrı akor/serbest bırakma ses kanalı (`chordSpeaker`), organik perde varyasyonu (`±4%`) ve art arda çıkan parçalarda yükselen müzikal ivme (`+3.2% / parça`) eklendi.
- Native iOS haptics 6 olaya genişletildi: `GecmeSelectTick`, `GecmeSettleTick`, `GecmeContactTick`, `GecmeFixedThud`, `GecmeReleasePop`, `GecmeWinPulse`.
- Mikro-animasyonlar: bölüm açılış yerleşimi (`190 ms`), parça seçme yay vurgusu (`140 ms`), sabit gövde kilitli titremesi (`180 ms`), yumuşak kamera sıfırlama (`240 ms`) ve menü yumuşak geçişi (`140 ms`).

---

## 2. Zorluk Geri Bildirimi İncelemesi (L10–L16 Analizi — Geometri Değişikliği Yapılmadı)

Bir oyuncu L16'ya ulaşmasına rağmen oyunun yeterince zorlaşmadığını veya farklılaşmadığını bildirdi. Mevcut olgunlaştırılmış katalog, eski Alpha RC kataloğu ve öğretici davranışları karşılaştırıldığında iki temel bulgu ortaya çıktı:

1. **Test Edilen Build / Katalog Hizası Kontrolü:**
   - Eski Alpha RC (Review 03 öncesi) kataloğunda **L10–L15 arası neredeyse tamamen tek hamlelik çıkışlardan oluşuyordu** (`L10: Prep=1`, `L11: Prep=0`, `L12–14: Prep=1`, `L15: E-E-E Prep=0`). Eğer oyuncunun test ettiği build Review 03 öncesi katalogla alınmışsa L16'ya kadar belirgin bir zorluk artışı hissetmemesi doğrudan beklenen sonuçtur.
   - Güncel olgunlaştırılmış katalogda ise L10–L16 profili şöyledir:
     - **L10 (*Uyum*):** `StEx=0, Pre1=2, MinM=7, Prep=3, Rev=2, Post=1`
     - **L11 (*Taş Kapı*):** `StEx=1, MinM=3, Prep=0` (Sabit gövde tanıtımı)
     - **L12 (*Pencere*):** `StEx=1, MinM=4, Prep=1, Post=1`
     - **L13 (*Ahşap Kafes*):** `StEx=0, Pre1=1, MinM=6, Prep=2, Post=1`
     - **L14 (*Tutsak*):** `StEx=0, Pre1=3, MinM=7, Prep=3` (0 sabit gövde, Tutsak anahtar)
     - **L15 (*Özgürlük*):** `StEx=0, Pre1=1, MinM=4, Prep=1` (Rahatlama bölümü)
     - **L16 (*Bekleme Cebi*):** `StEx=0, Pre1=1, MinM=6, Prep=2, Rev=2, Post=1`
2. **Gerçek Zorluk vs. Mekanik Farkındalık Farkı:**
   - Oyuncuların sabit gövdeyi (L11–L13) ve kısmi park etme kuralını (L14) görsel olarak fark edememesi, L11–L15 arasındaki tasarım çeşitliliğini gizledi; yeni mekanik *"yeni kural"* gibi değil, *"aynı bulmacanın biraz farklı şekli"* gibi algılandı.
   - Bu iterasyonda sabit gövdelerin taş/ahşap materyal ayrımı + dokunuş tepkisi + dünya-uzayı L11/L14/L21 animasyonları ile **algı açığı** kapatıldı.
3. **İleride Geometri Değişikliği Düşünülebilecek Notlar (Bu İterasyonda Dokunulmadı):**
   - Yeni 10 kişilik testte (güncel katalog + yeni görsel öğreticilerle) yerel analitikteki `L10–L16` çözüm süreleri, `hint_used` ve `undo_used` oranları hâlâ düz bir eğri gösterirse:
     - **L12 (`Prep=1`) ve L15 (`Prep=1`)** arasına 1–2 ekstra hazırlık bağımlılığı eklenmesi,
     - **L14 (*Tutsak*)** sonrasında `Post >= 1` zorunlu ikinci aşama derinliği eklenmesi değerlendirilebilir.
   - Şu aşamada mevcut 30 bölüm geometrisi korunmuştur; karar güncel build ile toplanacak analitik verilerine bırakılmıştır.

---

## 3. Doğrulama Sonuçları ve Görsel Kanıtlar

- **16 / 16 Otomatik & Davranışsal Test GEÇTİ:**
  - Yeni [feedback_feel.py](checks/handling/feedback_feel.py): **30/30 bölümde `112` erken otomatik çıkış (`<= 1.35` birim) doğrulandı, `84` kısmi ara durak hamlesi %100 korundu**, 8 Foley WAV + taş/ahşap dokular + sıfır-roll kamera + sade navigasyon doğrulandı.
  - `final_gate.py`, `alpha_behavior.py`, `audit_reliability.py`, `alpha_rc.py`, `localization.py` (`71` UI anahtarı), `analytics_onboarding.py`, `sprint1_features.py`, `corner_slide.py`, `undo_hints.py`, `audio_feel.py`, `contact.py`, `ownership.py`, `coordinates.py`, `catalog_quality.py`, `meshes.py`.
- **2 Cihazlı Gerçek iOS Simulator Testleri (`iPhone 18 Pro` + Dar Ekran `iPhone 17e`):**
  - Çapraz ve dairesel kamera sürüklemeleri sonrası `roll < 0.1°` ve `|pitch| <= 82°` doğrulandı.
  - Ekran görüntüleri: `docs/alpha-feedback/ui-screenshots/iphone18pro/` ve `docs/alpha-feedback/ui-screenshots/iphone17e/`.
  - Önce / Sonra karşılaştırma görseli: `docs/alpha-feedback/before_after_ui_materials.png`.
  - Kısa oynanış kaydı: `docs/alpha-feedback/gecme_feel_demo.mp4`.
- **Production iOS Device Build:** `Builds/iOS-Device` (`INTERLOCK_QA` kapalı, Automatic signing `studio.gecme.interlock` korundu).

---

## 4. Açık Kalan Sınırlamalar (Gerçek Cihaz Zorunluluğu)

**Önemli not:** Premium hissiyat — özellikle fiziksel CoreHaptics/Taptic Engine ağırlığı (`GecmeFixedThud`, `GecmeSettleTick`, `GecmeReleasePop`), gerçek iPhone hoparlör/kulaklık üzerindeki Foley ses dengesi, başparmakla 360° orbit ataleti ve erken otomatik çıkışın eldeki zamanlama hissi — **simülatör ve otomatik testlerle kesin olarak doğrulanamaz**. Son kalite onayı mutlaka fiziksel iPhone üzerinde gerçek oyuncularla test edilerek verilmelidir.
