# Geçme · Ay Kapısı

İki bölümlük bağımsız Unity denemesi. Alpha'nın açılış sahnesi, otuz bölümü, kayıtları ve hareket motoru korunuyor. Unity'de `Game/Assets/MoonKey/Moon.unity` sahnesini açıp Play'e bas.

<img src="docs/moon/ay-kapisi.png" alt="Ay Kapısı" width="265"> <img src="docs/moon/tutulma.png" alt="Tutulma" width="265">

## Neyi test ediyoruz?

- **Hedefin okunması.** Önceki nesnelerde oyuncunun dağılması gereken parçaları, sabit gövdeyi ve ilk hareketi aynı anda çözmesi gerekiyordu. Burada altın halka, üzerindeki yıldızlar ve tek satırlık hedef aynı parçaya işaret ediyor. Sabit gövde mor. Sürgülerde tutma çizgileri var.
- **İlk dokunuş.** İlk sürgü seçili geliyor. Oyuncu sürgüyü çekebilir veya yön okuna dokunabilir. Anahtarı halkanın içinden tutmak da çalışır. Gövdeyi veya arka planı sürüklemek kamerayı döndürür. İki parmakla yakınlaşılır. Alt sırada geri al, yeniden başlat, kamerayı ortala ve ipucu bulunur.
- **İkinci keşif.** Alpha'daki pek çok düzende açılan parçayı çekmek yeterliydi. Son konseptin ilk nesnesi ise on hamle istiyordu. Burada ilk başarı iki hamle sürüyor. İkinci kilitte ilk öğrendiğin hareketi tersine çevirmek gerekiyor. Sürgüler gövdenin içinde kalıyor. Anahtar kurtulunca bölüm bitiyor.
- **Deneme maliyeti.** Kaydırma sürekli, bırakınca en yakın yuvaya oturur. Çarpışan parça parlar. Geri alma tek hareketi geri sarar. İpucu her istekte mevcut konumdan hesaplanır. Altın oka dokunmak o adımı uygular.

Kullanıcı testinde ilk dokunuştan önce oyuncuya yön tarif etme. Hedefi kendi sözcükleriyle söyleyebiliyor mu? Hangi parçaya ilk dokunuyor? Tutulma'da yarım çekilmiş anahtarı gördüğünde kilidi mi inceliyor, yeniden mi başlatıyor? Bu gözlemler yapılmadan yeni tasarımın daha kolay anlaşıldığını varsaymıyoruz.

## Üretim ve denetim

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

Bu sayılar sürükleme sırasında geçilen kesirli konumları kapsamaz. Denetim her erişilebilir duraktan C# hareket motoruyla ipuçlarını oynatır. Her iki kilitte de yalnızca anahtar ayrılabilmelidir.

</details>
