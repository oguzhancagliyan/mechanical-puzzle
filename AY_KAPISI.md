# Geçme · Ay Kapısı

On beş bölümlük bağımsız Unity denemesi. Alpha'nın açılış sahnesi, otuz bölümü, kayıtları ve hareket motoru korunuyor. Unity'de `Game/Assets/MoonKey/Moon.unity` sahnesini açıp Play'e bas.

## Ana menü ve koleksiyon

<img src="docs/moon/ana-menu.png" alt="Ana menü" width="205"> <img src="docs/moon/bolumler.png" alt="Bölüm seçimi" width="205"> <img src="docs/moon/koleksiyon.png" alt="Koleksiyon" width="205">

- **Başla ve Devam et** · Son oynadığın kilit açılır. İlk kez çözdüğünde oyun sıradaki çözülmemiş kilidi önerir. Sona gelirsen arada bıraktığın kilitleri baştan tarar.
- **Bölümler** · İlk Işık, Gökyüzü ve Gece Yarısı sayfalarındaki tüm kilitleri istediğin sırada dene. Oyun içinde dört kareye dokununca bölüm listesi açılır. Sol ok aynı oyuna döner, ev simgesi ana menüye götürür.
- **Koleksiyon** · Yıldızlı bir kilidi seçip sürükleyerek döndür veya iki parmakla yakınlaştır. Oklar sadece kazandığın kilitler arasında gezinir. Gölgeli bir nesneye dokunursan ilgili bölüm başlar. Zafer ekranındaki koleksiyon düğmesi yeni kazandığın kilidi gösterir.

<img src="docs/moon/ilk-yildiz.png" alt="İlk yıldız" width="205"> <img src="docs/moon/incele.png" alt="Kilit inceleme" width="205">

### Kayıt ve kontrol

Eski `moon.key.<id>` yıldızları ve ses tercihi korunur. İlerleme bu cihazda tutulur. `moon.key.last` önerilen bölümün kimliğidir. `moon.key.moves.<id>` her bölümün bitmiş hamlelerini saklar. Yeniden açılışta hamleler C# motorunda sırayla oynatılır ve geri alma geçmişi oluşur. Yarım sürükleme, kamera açısı ve ipucu seçimi kayda girmez. Yeniden başlatma sadece o kilidin hamlelerini siler. Yıldızlar korunur.

Kabul testi için bir kilitte birkaç hamle yap, uygulamayı kapat, yeniden aç ve devam et. Önceki hamleyi geri al. Başka bir bölüme geçip önceki kilide dön. Çözülen kilidi koleksiyonda çevir, tekrar çöz ve toplam yıldız sayısının artmadığını doğrula. Testi hem yeni kurulumda hem eski sürümün kayıtlarıyla yap.

## İlk bölümün gece görünümü

[Önceki sürüm](docs/moon/ay-kapisi.png) ve [yeni WebGL görüntüsü](docs/moon/ay-kapisi-gece.png) aynı bulmacayı gösteriyor. [Kısa WebGL kaydında](docs/moon/ay-kapisi-gece.mp4) kilidin dönüşünü ve iki hamlelik çözümü izleyebilirsin. Gece görünümü ilk bölümün oyun ve zafer ekranlarında etkin. Koleksiyon ve diğer bölümler önceki malzemeyi kullanıyor.

- Kilidi çevirdiğinde pirinçteki parlama yer değiştirmeli, işlemeler yüzeye bağlı kalmalı ve arkada ay kadranı görünmeli. Kırmızı sürgüyü indirince gölge yeni konuma geçmeli.
- `python3 checks/moon/locks.py` ilk kilidin dokuz erişilebilir durumunu ve iki hamlelik açılışını diğer bölümlerle birlikte denetler.
- Derlenmiş WebGL sürümünü aşağıdaki komutlarla sun. Chrome, Playwright WebKit, `playwright-core` ve `pngjs` kurulu bir ortamda `node checks/moon/web.cjs http://127.0.0.1:17867/` çalıştır. Test gökyüzünü, anahtarı ve sürgünün hareketini denetler. Zafer ekranında sürgünün kaybolmasını ve Tutulma açıldığında önceki arka plana dönülmesini doğrular. PNG kayıtları geçerli dizine yazılır.

Başlıkta [Cormorant Garamond SemiBold](https://github.com/CatharsisFonts/Cormorant) kullanıldı. [SIL OFL 1.1 lisansı](Game/Assets/MoonKey/Cormorant-OFL.txt) yazı tipinin yanında. [Koy manzarası](Game/Assets/MoonKey/MoonBay.png) yerleşik görsel üretim aracıyla oluşturuldu. Kilidi ve hareketli yıldızları Unity çiziyor.

<details>
<summary>Manzara için kullanılan istem</summary>

Tall 9:19 portrait full bleed background illustration for an exquisite mobile puzzle game, background environment only. A quiet, magical Aegean midnight, painted like a lavish hand crafted animated fantasy feature, elegant shape design and exquisite layered light. Inky navy blue upper 25% of sky kept very dark and empty for future title, tiny gold pinprick stars. A small, razor sharp luminous ivory crescent moon with a soft halo at x=24%, y=29% from top. Ethereal blue-violet clouds lit at their edges framing the sides of a luminous deep sapphire, periwinkle and turquoise sky in the middle. Leave the central 70% of frame clear and calm for a floating game object that will be added later. At 69% from top a thin warm peach horizon separating a misty mountain archipelago from a tranquil shimmering sea below. Tiny elegant old observatory domes and tall cypress trees silhouetted on cliffs at far right and far left edges with just a few glowing golden windows. Broken moonlight ripples on water. Very dark midnight blue in bottom quarter, subtle foreground leaves on very bottom corners only. Beautiful gradients, painterly, premium, immersive depth, restrained stars, rich jewel tones. No lettering, no UI, no borders, no game pieces, no people, no objects in the center, no logos, no constellations.

</details>

## İlk beş kilit

<img src="docs/moon/ay-kapisi-gece.png" alt="Ay Kapısı" width="265"> <img src="docs/moon/tutulma.png" alt="Tutulma" width="265">

<img src="docs/moon/arka-yuz.png" alt="Ayın Arka Yüzü" width="205"> <img src="docs/moon/gelgit.png" alt="Gelgit" width="205"> <img src="docs/moon/yildiz-yolu.png" alt="Yıldız Yolu" width="205">

## Neyi test ediyoruz?

- **Hedefin okunması.** Önceki nesnelerde oyuncunun dağılması gereken parçaları, sabit gövdeyi ve ilk hareketi aynı anda çözmesi gerekiyordu. Burada altın halka, üzerindeki yıldızlar ve tek satırlık hedef aynı parçaya işaret ediyor. Gövde sabit kalır. Sürgülerde tutma çizgileri var.
- **İlk dokunuş.** İlk sürgü seçili geliyor. Oyuncu sürgüyü çekebilir veya yön okuna dokunabilir. Anahtarı halkanın içinden tutmak da çalışır. Gövdeyi veya arka planı sürüklemek kamerayı döndürür. İki parmakla yakınlaşılır. Alt sırada geri al, yeniden başlat, kamerayı ortala ve ipucu bulunur.
- **İkinci keşif.** Alpha'daki pek çok düzende açılan parçayı çekmek yeterliydi. Son konseptin ilk nesnesi ise on hamle istiyordu. Burada ilk başarı iki hamle sürüyor. İkinci kilitte ilk öğrendiğin hareketi tersine çevirmek gerekiyor. Sürgüler gövdenin içinde kalıyor. Anahtar kurtulunca bölüm bitiyor.
- **Deneme maliyeti.** Kaydırma sürekli, bırakınca en yakın yuvaya oturur. Çarpışan parça parlar. Geri alma tek hareketi geri sarar. İpucu her istekte mevcut konumdan hesaplanır. Altın oka dokunmak o adımı uygular.

Kullanıcı testinde ilk dokunuştan önce oyuncuya yön tarif etme. Hedefi kendi sözcükleriyle söyleyebiliyor mu? Hangi parçaya ilk dokunuyor? Tutulma'da yarım çekilmiş anahtarı gördüğünde kilidi mi inceliyor, yeniden mi başlatıyor? Bu gözlemler yapılmadan yeni tasarımın daha kolay anlaşıldığını varsaymıyoruz.

## Üç yeni keşif

- **Ayın Arka Yüzü** · Ön yüz kapalı. Çevirince birbirinin yolunu açan üç sürgü görünüyor. İpucu istenirse kamera arka yüze döner.
- **Gelgit** · Pembe parçanın alt ve üst sıraları tek bir gövdeyle bağlı. Anahtarın ucu her kapıdan geçtikçe o kapıyı yeniden kapatmak gerekebilir.
- **Yıldız Yolu** · Anahtardaki yıldız fiziksel kanalda ilerler. Sürüklemenin ilk yönü o hareketin eksenini belirler. Köşede bırakıp yeniden tut veya okları kullan. Turuncu köprü iki koridoru aynı anda açık bırakamaz.

## İkinci sayfa

Bölüm menüsünün üstündeki oklar üç sayfa arasında geçiş yapar. Önceki kayıtların bölüm kimlikleri değişmedi.

<img src="docs/moon/fener.png" alt="Fener" width="175"> <img src="docs/moon/ters-mandal.png" alt="Ters Mandal" width="175"> <img src="docs/moon/ikizler.png" alt="İkizler" width="175">

<img src="docs/moon/mozaik.png" alt="Mozaik" width="210"> <img src="docs/moon/yorunge.png" alt="Yörünge" width="210">

- **Fener** · Üç renkli pencereyi tek bir geçide dönüştür. Sürgünün okuna dokunmak bir kademe ilerletir.
- **Ters Mandal** · Anahtar, bir kanca ve derinlik ekseninde hareket eden düğme birbirini tutuyor. Düğmeyi yandan incelemek için gövdeyi döndür.
- **İkizler** · Birbirini kesen iki anahtar var. Gümüş anahtarı çıkardıktan sonra da son hamleyi geri alabilirsin.
- **Mozaik** · Taşlar aynı boşluğu paylaşır. Taşın üzerindeki çizgiler hareket yönüne diktir.
- **Yörünge** · Halkayı kenarından sürükle veya oka dokun. Her hareket çeyrek turdur. Dış ve orta halkalar, içlerindeki ilk komşuyu ters yöne çevirir. Yarığa giren pim halkanın dönüşünü fiziksel olarak engeller.

## Üçüncü sayfa

İlk bölümden sol üstteki dört kareye, ardından sola bakan oka dokun. Üçüncü sayfa açılır.

<img src="docs/moon/yanki.png" alt="Yankı" width="175"> <img src="docs/moon/asansor.png" alt="Asansör" width="175"> <img src="docs/moon/koza.png" alt="Koza" width="175">

<img src="docs/moon/burgu.png" alt="Burgu" width="210"> <img src="docs/moon/cifte-iz.png" alt="Çifte İz" width="210">

- **Yankı** · Bir tuşa dokununca hem o tuş hem bitişik tuşlar konum değiştirir. Her tuşun kendi sesi var. Sesi kapalı oynarken de tuşların yüksekliklerini izleyebilirsin.
- **Asansör** · Yıldız kabine girince anahtarla kabin birlikte hareket eder. Kabini sürükleyebilir veya altın halkayı tutup kat değiştirebilirsin.
- **Koza** · Kafesi üç farklı yönden sök. Her sökülen parçayı geri al düğmesiyle yerine takabilirsin.
- **Burgu** · Anahtarı dikey sürükleyerek kendi ekseninde çeyrek tur döndür. Yatay çekerek dişini halkaların yarıklarından geçir. Diş bir yarığın içindeyken anahtar dönmez.
- **Çifte İz** · Aynı anahtara bağlı iki yıldızın farklı kanallardan geçmesi gerekir. Bir yıldızın önündeki açık yol diğerinin önünde kapalı olabilir.

## Üretim ve denetim

Model veya renk değişirse Unity’de **Geçme → Ay Kapısı → Koleksiyon görsellerini üret** komutunu kullan. Komut sahnedeki kilitleri çizip `Miniatures.png` dosyasına yazar. Ekran kartları bu tek dokuyu kullanır. Tam boy incelemede bölümün gerçek 3D modelleri yüklenir.

```sh
python3 tools/moon_keys.py  # yalnızca geometriyi yeniden üretmek için, Blender gerekir
python3 checks/moon/locks.py
MESH_ROOT=Game/Assets/MoonKey/Art python3 checks/demo/meshes.py
UNITY=/Applications/Unity/Hub/Editor/6000.3.22f1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -quit -projectPath "$PWD/Game" -buildTarget WebGL -executeMethod MoonBuild.Build
python3 -m http.server 17867 --bind 127.0.0.1 --directory Builds/MoonKey/Web
```

Aynı komutta `StandaloneOSX` Mac uygulaması, `iOS` ARM64 simülatör Xcode projesi üretir. Fiziksel iPhone için `-buildTarget iOS -executeMethod MoonBuild.Build -moonDevice` kullan. Çıktı `Builds/MoonKey/Device/Unity-iPhone.xcodeproj` altındadır. Yeniden dışa aktarırken Unity-iPhone hedefinde mevcut Apple geliştirme takımını ve otomatik imzalamayı kontrol et. `studio.gecme.moon` kimliği ana oyundan ayrıdır.

Derlenen uygulamada `codesign --verify --deep --strict "$APP"` geçmeli. `Info.plist` içinde `DTPlatformName` değeri `iphoneos`, görünen ad `Ay Kapısı` olmalı.
 Simülatörde `studio.gecme.moon` yüklüyken ekran testi için `checks/moon` içindeki Swift ve Ruby dosyalarını boş bir geçici dizine kopyala. Bu dizinde `ruby make_xcode.rb` (xcodeproj gem) ve `xcodebuild test -project TouchQA.xcodeproj -scheme TouchQA -destination 'platform=iOS Simulator,name=iPhone 18 Pro' -parallel-testing-enabled NO` çalıştır. XCTest kayıtları ekran görüntülerini içerir.

<details>
<summary>Çözüm ve kontroller</summary>

1. Ay Kapısı · Kırmızıyı aşağı indir, anahtarı sola çek. 9 erişilebilir yuva düzeni, en uzun kalan çözüm 2 hamle.
2. Tutulma · Kırmızıyı aşağı indir, anahtarı iki birim sola çek. Kırmızıyı kaldır, yeşili sağa kaydır, maviyi indir, anahtarı çıkar. 26 erişilebilir yuva düzeni, en uzun kalan çözüm 8 hamle.

3. Ayın Arka Yüzü · Arkadan bakınca maviyi yukarı, yeşili sağa ve kırmızıyı aşağı kaydır. Anahtarı çek. 21 düzen, en kısa açılış 4 hamle.
4. Gelgit · Pembeyi indir, anahtarı iki birim çek. Pembeyi kaldır, iki birim daha çek. Pembeyi indir ve anahtarı çıkar. 9 düzen, en kısa açılış 6 hamle.
5. Yıldız Yolu · Yıldızı yukarı ve sola götür. Köprüyü sola al. Yıldızı aşağı, sonra sola götür. Köprüyü sağa geri al. Yıldızı iki birim yukarı ve sonra sola çek. 28 düzen, en kısa açılış 8 hamle.

6. Fener · Maviyi indir, pembeyi kaldır, yeşili indir. Anahtarı çek. 108 düzen, 4 hamle.
7. Ters Mandal · Anahtarı bir birim içeri it, düğmeye bastır, kancayı iki birim indir ve anahtarı çıkar. 14 düzen, 4 hamle.
8. İkizler · Kırmızıyı sola al, gümüşü yukarı çıkar. Kırmızıyı sağa geri al, yeşili kaldır ve altını çıkar. 61 düzen, 5 hamle.
9. Mozaik · Üstteki açık yeşili iki birim sola, kırmızıyı yukarı, yıldızı iki birim sola al. Moru yukarı, turuncuyu sağa, yeşili ve açık maviyi aşağı kaydır. Anahtarı çek. 139 düzen, 8 hamle.
10. Yörünge · Dışı iki, ortayı iki, içi bir çeyrek tur saat yönünün tersine döndür. Anahtarı çek. 176 düzen, 6 hamle.

11. Yankı · Soldan 1, 2, 3, 4 ve 6. tuşlara dokun. Anahtarı çek. 176 düzen, 6 hamle.
12. Asansör · İki birim sola git, kırmızı kabini iki birim kaldır. İki birim sola git, yeşil kabini üç birim indir. Anahtarı çek. 92 düzen, 5 hamle.
13. Koza · Anahtarı sağa it, pembe mandalı indir. Yeşil pimi kendine doğru, kırmızı sürgüyü sağa ve mavi kapağı yukarı çıkar. Mandalı kaldır, anahtarı çek. 429 düzen, 7 hamle.
14. Burgu · Yukarı sürükleyerek bir çeyrek tur döndür, iki birim sola çek. İki çeyrek tur döndür, iki birim sola çek. Bir çeyrek tur daha yukarı döndür ve anahtarı çıkar. 15 düzen, 7 hamle.
15. Çifte İz · Yıldızları iki birim indir ve pembeyi kaldır. Dört birim sola, iki birim yukarı git. Pembeyi indir. İki birim sağa, iki birim yukarı git. Yeşili indir ve anahtarı sola çek. 57 düzen, 9 hamle.

Bu sayılar sürükleme sırasında geçilen kesirli konumları kapsamaz. Denetim her erişilebilir duraktan C# hareket motoruyla ipuçlarını oynatır. İkizler'de gümüş anahtar da çıkabilir. Koza'da pim, sürgü ve kapak çıkar. Her bölüm altın anahtar çıktığında tamamlanır. Sayım motorun birer birimlik hareketlerle ulaşabildiği 1.360 düzeni içerir. Arayüzde otomatik çıkışın atlayabildiği ara duraklar da bu sayıya dahildir. Yörünge ve Burgu için tam tur farkları aynı düzen sayılır.

</details>
