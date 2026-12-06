# Geçme — 10 Kişilik Alpha Oyuncu Test Planı (`ALPHA_PLAYTEST.md`)

**Durum:** Feature Freeze · Alpha Final Gate (`v0.1.0`, 30 bölüm)  
**Amaç:** Mevcut 30 bölümlük mekanik derinliği, öğrenilebilirliği, koleksiyon/vitrin hissini, dokunsal geri bildirimi ve gerçek oyuncu tutunmasını sözlü yönlendirme olmadan doğrulamak. Bundan sonraki tüm ürün kararları bu testten gelen kanıtlara dayanacaktır.

---

## 1. Katılımcı Profili (10 Kişi) ve Oturum Kuralları

| Grup | Kişi | Hedef Profil |
|---|---:|---|
| A — Gündelik Mobil Oyuncu | 4 | Bulmaca/kelime oyunu oynayan ama 3B mekanik kilit deneyimi olmayan oyuncular |
| B — Bulmaca / Tasarım Meraklısı | 4 | Monument Valley, Mekorama, fiziksel ahşap/metal kilit veya satranç/mantık severler |
| C — İlk Kez Oynayan / Düşük Sabır | 2 | Mobilde kısa oturumlar yapan, ilk 2 dakikada takılırsa bırakan kullanıcılar |

### Moderatör Kuralları (Kritik)
- **Çözüm veya mekanik ipucu verme.** Oyuncu *"Bu taş neden kıpırdamıyor?"* veya *"Nereye kaydıracağım?"* diye sorduğunda cevap vermek yerine *"Sence neden öyle davranıyor?"* de ve gözlemi not al.
- **Doğrudan ilk açılışı gözlemle.** Oyuncuya cihazı verirken uygulamayı yeni kurulmuş hâliyle aç; menü duvarı olmadan doğrudan L1’e girdiğinde ilk 30 saniyede ne yaptığını izle.
- **İki aşamalı test:**
  1. **Gözlemli Oturum (20–30 dk):** Oyuncu L1’den başlayarak kendi hızında ilerler (hedef en az L1–L14; ileri grup L16–L30’dan seçili bölümleri veya kaldığı yerden devamı dener).
  2. **Serbest Kullanım (48 saat):** Katılımcı oyunu telefonunda tutar; gönüllü olarak tekrar açıp açmadığı, Günlük Kilit’e girip girmediği ve D1 dönüşü yerel analitikten ölçülür.

---

## 2. Test Kapsamı ve Gözlem Başlıkları

### A. İlk 5 Bölüm (L01–L05) — Anlaşılabilirlik
- Oyuncu 360° kamera döndürmeyi ve parça seçip eksen boyunca kaydırmayı sözlü yardım olmadan kaç saniyede kavrıyor?
- İlk parçanın çıkış anı ve ilk kilit açılışı tatmin yaratıyor mu, yoksa fazla basit/belirsiz mi bulunuyor?

### B. L06–L10 — Zorluk Geçişi
- L06 (*Geçit*) ve L07 (*Denge*) ilk ara-konum/hazırlık hamlesi hissini doğal biçimde kuruyor mu?
- L08 (*Serbest*) rahatlama anı olarak çalışıyor mu?
- L09 (*Gizli Yol*) ve L10 (*Uyum* — Akış Finali) "sırayla çekip çıkarma" yerine plan yapma hissine geçişi sağlıyor mu?

### C. L11, L14 ve L21 — Yeni Mekaniklerin Öğrenilebilirliği
- **L11 (*Taş Kapı* — Sabit Gövde):** Oyuncu taş gövdenin hareket etmediğini hata (bug) sanmadan kaç saniyede anlıyor? Hayalet kilit rozeti ve `?` yardım düğmesi fark ediliyor mu?
- **L14 (*Tutsak* — Tutsak Anahtar):** Hiçbir parça tek hamlede çıkmadığında oyuncu bir parçayı yarım kaydırıp kenara park etmeyi kendi keşfediyor mu?
- **L21 (*Köşe* — İki Eksenli L-Kayma):** Çift eksenli parçanın iki yöne birden kayabildiği ve L dönüşü yapılabildiği seçili oklardan ve hayalet ipucundan anlaşılıyor mu?

### D. L16–L20 — Mekanik Derinlik ve Çözüm Tatmini
- L16–L20 yeni 3/4 kamera açılarıyla açıldığında parçalar net seçilebiliyor mu?
- Özellikle **L19 (*Karşı Kilit*)** ve **L20 (*Hisar*)** çözüldüğünde "gerçek bir mekanik kilit açtım" tatmini oluşuyor mu, yoksa sürtünme/yorgunluk mu baskın?

### E. L26–L30 — İleri Seviye Ergonomi ve Zorluk
- Küçük/dar ekranlarda 5–6 parçalı 2-eksenli bölümlerde yanlış parça seçimi veya yanlış eksene sürükleme (eksen kilidi karışıklığı) yaşanıyor mu?
- L26–L29 zorluk artışı ve L28 (*Zarafet*) rahatlama bölümü dengeli hissediliyor mu?
- **L30 (*Başyapıt*) Özel Gözlem Noktası — Ardışık Hardal / Turuncu Hareketleri:**
  - Oyuncu L30'daki çok adımlı Hardal/Turuncu karşılıklı yol açma dizisini *"mekanizmayı kademeli çözme / keşif"* olarak mı, yoksa *"aynı iki parçayı ileri-geri itme / mekanik tekrar"* olarak mı deneyimliyor?
  - Oyuncunun yüz ifadesini, geri alma/ipucu başvurma anını ve L30 bitimindeki yorumunu ayrıca işaretle (karar kriteri: 10 oyuncunun ≥4'ü L30 orta kısmını "tekrarlayıcı/yorucu" bulursa Alpha sonrası L30 adımları kısaltılır).

### F. İpucu (`Hint`) ve Geri Al (`Undo`) Kullanımı
- Oyuncu sıkıştığında `Geri Al` düğmesini doğal refleksle kullanıyor mu?
- `İpucu` kullanımı suçluluk yaratmadan mekaniği kavramaya yardım ediyor mu?
- Derin bölümlerde karmaşık bir konumda arama sınırına ulaşılırsa gösterilen yönlendirici mesaj (`Karmaşık konum · Geri al dene`) anlaşılır bulunuyor mu?
- Çift dokunuşlu `Sıfırla` koruması yanlışlıkla ilerleme kaybını önlüyor mu?

### G. Menü, Koleksiyon ve Vitrin Deneyimi
- Menü açıldığında oynanış kontrollerinden tamamen ayrışması temiz ve ferah hissettiriyor mu?
- `Kaldığın yerden devam et` kartı hem yarım kalan bölümde hem de az önce bitirilen bölümden sonra beklendiği gibi bir sonraki bölüme geçiriyor mu?
- 3 koleksiyon kartı (*01 · Akış*, *02 · Esaret*, *03 · Ustalık*) ve kaydırılabilir görsel ızgara koleksiyon isteği uyandırıyor mu?
- İlk kilit açılışındaki *Vitrine eklendi* anı, `Birleştir` (tersine montaj) animasyonu ve `Vitrin` galerisinden 360° incelemeye geçiş değer katıyor mu?

### H. Haptics ve Foley (Fiziksel iPhone Zorunlu Gözlem)
- Temas (blocked), parça ayrılma (release) ve zafer (win) titreşimleri tatmin edici mi, yoksa fazla güçlü/zayıf mı?
- Ahşap/seramik sürtünme ve zafer sesleri hoparlörde ve kulaklıkta dengeli mi? Sessize alma (`Ayarlar` ve üst bar) beklendiği gibi çalışıyor mu?

### I. Gönüllü Tekrar Oynama İsteği (48 Saat)
- Test bittikten sonra moderatör hatırlatması olmadan katılımcı oyunu ertesi gün tekrar açtı mı?
- `Günün Kilidi` veya `Vitrin` üzerinden gönüllü tekrar etkileşimi oldu mu?

---

## 3. Oyunculara Sorulacak Kısa, Yönlendirici Olmayan Sorular

*Çözüm veya tasarım amacı ima etmeden, oturum sonunda 3–5 dakikada sorulur:*

1. **İlk izlenim:** *"İlk iki dakikada oyunun ne yapmanı istediğini anlamakta zorlandığın bir an oldu mu? Hangisiydi?"*
2. **Yeni mekanikler:** *"İlerledikçe kuralı farklı davranan parçalarla karşılaştığında ne düşündün? Hata sandığın bir şey oldu mu?"*
3. **Zorluk ve akış:** *"Hangi bölümde en çok keyif aldın, hangisinde gereksiz yere oyalandığını hissettin?"*
4. **L30 özel (oynayanlara):** *"Son bölümde (Başyapıt) parçaları sırayla hareket ettirmek sana nasıl hissettirdi — keşif mi, tekrar mı?"*
5. **Yardım araçları:** *"İpucu veya Geri Al kullandığın anlarda ne bekliyordun, oyun seni doğru yere götürdü mü?"*
6. **Menü & Vitrin:** *"Bölümler ekranı ve Vitrin sana ne hissettirdi? Çözdüğün kilitlere tekrar bakma isteği uyandı mı?"*
7. **Ses & Dokunsal his:** *"Parçalar birbirine çarptığında veya çıktığında hissettiğin ses ve titreşim hakkında ne söylersin?"*
8. **Tutunma niyeti:** *"Bu oyun telefonunda kalsa yarın akşam 5 dakikan boşken tekrar açar mısın? Neden / neden değil?"*

---

## 4. Yerel Analitik Verilerinin Dışa Aktarılması ve Analizi

Uygulama hiçbir kişisel veri veya donanım kimliği toplamadan anonim yerel oturum kaydı (`player_id`, `session_id`, `attempt_id`, `event_id`, aktif oynama süresi, D1 dönüşü, `level_start`, `level_complete`, `hint_used`, `undo_used`, `reset_used`, `tutorial_complete`) tutar. Vitrin ve Günlük Kilit normal bölüm hunisinden izoledir.

### Veri Toplama Adımları (Her Katılımcı İçin)
1. 48 saatlik test süresi sonunda katılımcı cihazında uygulamayı açar.
2. **Bölümler → Ayarlar → Test verisi → Kopyala** (`Levels → Settings → Test data → Copy`) düğmesine dokunur.
3. Panoya kopyalanan JSONL metnini test koordinatörüne mesaj/AirDrop/not olarak gönderir.
4. Koordinatör her katılımcının çıktısını `alpha-logs/p01.jsonl` … `alpha-logs/p10.jsonl` şeklinde bir klasöre kaydeder.

### Toplu Analiz Komutu
```bash
python3 tools/analyze_alpha.py alpha-logs/*.jsonl
```
Araç otomatik olarak şunları raporlar:
- Oyuncu bazlı bölüm hunisi (`L01..L30` başlayan / tamamlayan benzersiz katılımcı sayısı)
- Deneme (`attempt`) bazlı başarı oranı ve bölüm başına ortalama aktif süre
- Bölüm başına `Hint` ve `Undo` yoğunluğu
- Öğretici tamamlanma oranları (`orbit_basics`, `fixed_anchor`, `captive_key`, `corner_slide`)
- Gerçek D1 dönüş oranı (`true_d1_retention`) ve herhangi bir sonraki gün dönüşü

---

## 5. Alpha Sonrası Karar Eşikleri (Özet)

| Sinyal | Yeşil (Devam) | Sarı / Kırmızı (Müdahale) |
|---|---|---|
| L01–L05 tamamlama | ≥ %90 (9/10 oyuncu) | < %80 → ilk 3 bölüm onboarding gözden geçir |
| L11/L14/L21 bug sanılma | ≤ 1/10 oyuncu | ≥ 3/10 oyuncu → görsel/dokunsal ipucu güçlendir |
| L30 Hardal/Turuncu algısı | Çoğunluk "keşif / tatmin" | ≥ 4/10 "mekanik tekrar" → L30 adımlarını sıkılaştır |
| İpucu takılma / gecikme | 0 fark edilir donma | Herhangi bir cihazda belirgin takılma → async/budget ayarı |
| 48 saat gönüllü dönüş | ≥ 4/10 katılımcı | ≤ 1/10 → temel döngü ve günlük kilit değerini değerlendir |
