# Geçme · Agent devir ve inceleme notu

2 Aralık 2026 · Unity 6000.3.22f1 · Temel commit `c8b1d32`

Geçme, iOS ve Android hedefli bir 3D mekanik bulmaca. İncelenecek teslimat, üç parçalı ilk prototipi 20 bölümlük demoya taşıyan çalışma ile son kullanıcı testi düzeltmelerini içeriyor. Kontroller ve güncel bölüm sırası [DEMO.md](DEMO.md) dosyasında.

## Uygulama

- **Fizik ve çözüm.** [Motion.cs](Game/Assets/Scripts/Motion.cs) parça ekseninde her iki yöne süpürülmüş hücre çarpışması yapar. Başlangıç konumu yapay sınır değildir. Ayrılma yönü güncel geometriden belirlenir. [InterlockGame.cs](Game/Assets/Scripts/InterlockGame.cs) hareket ve ayrılma animasyonunu yönetir. [HintSolver.cs](Game/Assets/Scripts/HintSolver.cs) ve [HintCoordinates.cs](Game/Assets/Scripts/HintCoordinates.cs) güncel, kesirli konumdan çözüm hamlesi bulur.
- **Etkileşim.** Tek parmakla parça veya ok üzerinden kaydırma, boş alanda veya iki parmakla döndürme ve pinch yakınlaştırma var. [StudioView.cs](Game/Assets/Scripts/StudioView.cs) quaternion tabanlı 360° incelemeyi, [TouchOwnership.cs](Game/Assets/Scripts/TouchOwnership.cs) parmak geçişlerini yönetir. [TableHud.cs](Game/Assets/Scripts/TableHud.cs) tam ve kesik oklarla açık ve engelli yönleri ayırır. Eksen kameraya dönükken ekran düzleminde yedek yön kullanılır. Temas, gerçek engelleyen parça ve temas konumuyla görselleştirilir. Geri bildirimde kısa ses ve iOS titreşimi de var.
- **Katalog.** `Game/Assets/Resources/Demo/<id>/Level.json` tanımları `order` ile sıralanır. Kaydetme sabit `id` üzerinden yapılır. Blender çıktısı 94 parça modeli, 20 bölüm, sayfalı seçim menüsü, yeniden başlatma ve sonraki bölüme geçiş var. İpucu düğmesi ve çağrısı ilk beş bölümle sınırlı.
- **Son kullanıcı testi.** Seçili parça belirginleşir, diğerleri hafif kararır ve HUD renk örneğiyle birlikte “Seçili” etiketini gösterir. Ok hedef alanının altında başka bir parça varsa kısa dokunuş o parçayı, eşik üstü sürükleme mevcut oku hedefler. İptal ve iki parmağa geçiş bekleyen dokunuşu temizler. İlk bölümün başlığının altında boş alanda sürükleyerek 360° döndürme talimatı var. Parça ve ipucu metinlerinde gündelik renk adları kullanılır. 8 ve 11 hamlelik eski 4. ve 5. bölümler ileriye taşındı. Yeni ilk dokuz bölümün en kısa doğrulanan çözümleri 3–5, 10. bölümünki 6 hamle.

## Yerel üretim ve denetim

Aday geometriler deterministik betiklerle üretildi ve gerçek C# motorunda elendi. Inkling, adayları sıraladı, bölüm adları ve ayarları önerdi ve Unity JSON aktarım aracı üretti. Mevcut `tools/make_solids.py` Blender modellerini oluşturdu. Son iterasyonda Inkling katalog ve görsel seçim yamasını önerdi. Codex katalog sırasını doğruladı, aktarımda ortak eksen hatasını giderdi, seçim yamasında dokunma-bırakma akışını tamamladı ve dar ekranda kesilen talimatı kısalttı.

`tools/local-run.sh`, yerel llama-server ve `tools/agent.py` üzerinden seri görev yürütür. Akış bağımsız doğrulayıcı, izinli dosyalar ve sınırlı düzeltme turları kullanır. `opencode.json` içindeki Inkling model anahtarı bu Mac'in model yoluna bağlıdır. Başka bir makinede bu anahtarı ve `PUZZLE_MODEL_FILE` değerini eşleştirin, gerekirse `LLAMA_SERVER` yolunu da verin. Ham agent kayıtları ve geçici görev dosyaları `.agent-runs/` altında yereldir.

## Kanıt ve yeniden çalıştırma

Kök dizinde Python 3 ve Mono (`mcs`, `mono`) ile:

```sh
python3 checks/demo/solutions.py
python3 checks/demo/meshes.py
python3 checks/bidirectional/physics.py
(cd Game/Assets/Scripts && python3 ../../../checks/bidirectional/coordinates.py)
(cd Game/Assets/Scripts && python3 ../../../checks/handling/ownership.py)
(cd Game/Assets/Scripts && python3 ../../../checks/demo/guide.py)
python3 checks/handling/contact.py
```

- Çözüm denetimi gerçek `Motion` ve `HintSolver` kodunu çalıştırır. 20 bölüm çözülür, taranan indirgenmiş durumlarda kalıcı çıkmaz bulunmaz. Bölüm başına 20 kesirli başlangıç tekrar oynatılır. Bu sonlu tarama, tüm sürekli koordinatların matematiksel ispatı yerine geçmez.
- Model denetimi 94 parçada kapalı ağ, normaller, hacim ve hücre sınırlarını doğrular.
- [DemoPlaytest.swift](checks/demo/DemoPlaytest.swift) son iPhone simülatörü koşusunda 2/2 geçti. İlk beş bölüm dokunmatik girdilerle çözüldü. Çarpışma, seçim, döndürme, zoom, tamamlanmanın saklanması, 20 bölümün menüden açılması ve 6. bölümde ipucunun bulunmaması kontrol edildi. Unity QA derlemesi için `GECME_QA_BUILD=1` kullanılır. Swift sürücüsü Unity'nin QA durumunu `127.0.0.1:41937/state` üzerinden okur. Xcode test kabuğu ve durum köprüsü bu koşuda yerel araçlardı.
- Son macOS ve imzalı iOS derlemeleri ve Unity Web derlemesi başarılı. Web sürümü iPhone simülatöründe Safari ile yerel olarak açıldı. Geçici dış paylaşım bağlantısı kapalıdır. Derlemeler, imza profilleri, ekran görüntüleri ve test günlükleri Git'e dahil edilmez. macOS ve iOS için Unity'deki [PrototypeBuild.cs](Game/Assets/Editor/PrototypeBuild.cs) girişlerini kullanın. Web için Unity Hub'da ilgili sürümün **Web Build Support** modülünü kurup Web hedefinde `Assets/Scenes/UcluKilit.unity` sahnesini derleyin.

## İnceleme öncelikleri

1. İlk kez oynayan biri 360° kamerayı ilk bölümde keşfediyor mu? Bir testçi yönlendirme olmadan ilk seçim ve döndürmeyi yaparken davranışı gözlemleyin.
2. Ok üstünde kısa dokunma, gerçek sürükleme, ikinci parmak ve iptal geçişlerini fiziksel iPhone'da deneyin. Gölgelenen komşu blokların hâlâ seçilebilir göründüğünü küçük ekranda değerlendirin.
3. Hamle sayısını oyuncu zorluğunun bir göstergesi olarak kullanın. İlk 10 bölümde yanlış deneme, ilk doğru hamle süresi ve bırakma noktası daha iyi kullanıcı verisi sağlar.
4. Son iterasyon fiziksel iPhone veya Android cihazda doğrulanmadı. Safari kontrolü simülatörde açılış ve görsel incelemeyle sınırlı. Cihaz titreşimi, tarayıcıda ayrıntılı çoklu dokunma ve eski kayıtla yeni katalog sırası incelemeye açık.
