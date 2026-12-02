# Geçme · Üçlü kilit

Birbirini tutan üç parçalı, tek sahnelik bir 3D mekanik bulmaca. Hedef üç parçayı da ayırmak. Parçaya dokunup kendi ekseninde sürükleyin. Boş alanda sürüklemek bakış açısını değiştirir. İpucu düğmesi sıradaki parçayı ve çekme yönünü gösterir. Sağ üstteki dairesel ok bulmacayı baştan kurar.

## Oyna

Mac derlemesi yerel çalışma kopyasında `Builds/Geçme.app` konumundadır. Unity Hub ile `Game` klasörünü Unity **6000.3.22f1** sürümünde açabilir, `Assets/Scenes/UcluKilit.unity` sahnesinde **Play** düğmesine basabilirsiniz.

## Bulmaca ve doğrulama

`Game/Assets/Resources/Interlock.json` üç katı parçanın hücrelerini ve hareket eksenlerini tanımlar. Blender üretim betiği aynı hücrelerden iç yüzeysiz, pahlı yüzeyler üretir. Unity’de hareket kodu bütün sürükleme mesafesi boyunca en yakın teması bulur. Seçim, ekranda görülen parçanın üçgen ağı üzerinden yapılır.

Depo kökünden `python3 checks/interlock/reachability.py` kabul denetimini tekrarlar. Python denetleyicisi yarım hücre aralıklı durumları tarar ve C# motorunu aynı 5.982 geçişte bağımsız geometri hesabıyla karşılaştırır. Bunun için Mono araçları `mcs` ve `mono` gerekir.


## Yerel görevi çalıştırma

Depo kökünde Python 3.11+, Git, OpenCode ve açık bir Ollama sunucusu gerekir. Örnek görevin denetleyicisi geliştirme Mac’inde bulunan `/usr/bin/sandbox-exec` aracını kullanır.

```sh
python3 tools/agent.py tasks/color-smoke.json
```

Ollama modeli proje kökündeki `opencode.json` dosyasında tanımlıdır. Farklı bir yerel modeli oraya ekledikten sonra seçmek için `--model ollama/MODEL_ADI` kullanılır. Bu görev için Unity veya Blender başlatmak gerekmez.

## Bir görevin yaşam döngüsü

1. Tasarım ve denetim sorumlusu tek bir teslimat tanımlar. `tasks/color-smoke.json` örneğindeki `instructions` gereksinimleri, `context` modele okunacak depo dosyalarını, `outputs` ise beklenen metin dosyalarını belirtir. `tests` ve `verify` ayrı komut dizileridir. Görevi veren kişi bu komutları ve kabul ölçütlerini üretimden önce inceler.
2. Yürütücü aynı Git deposunda tek seferde bir görev çalıştırır. OpenCode geçici bir dizinde yerel modele bağlanır. Model dosya içeriklerini yanıt olarak verir. Yürütücü bu içerikleri yalnızca görev için ayrılan aday dizinine yazar.
3. Yürütücü önce modelin teslim ettiği testleri, ardından denetleyicinin belirlediği bağımsız kabul komutunu çalıştırır. Komutlardaki `{python}` çalışan Python yorumlayıcısıyla, `{root}` depo köküyle değiştirilir. Örnek görevin kabul komutu renk aracını ayrı süreçlerde çağırır ve dönüş kodunu, stdout ve stderr akışlarını kontrol eder.
4. Hatalı aday ve kontrol tanısı sonraki düzeltme istemine girer. İlk üretimin ardından en fazla beş düzeltme yapılır. Sağlayıcı veya araç hatası ayrı raporlanır. Her koşunun adayları ve raporu `.agent-runs/` altında tutulur.
5. Denetim sorumlusu geçen adayın kodunu, testlerini ve gerçek çıktısını inceler. Uygun bulunan dosyaları hedef konuma alır, ilgili kontrolleri yeniden çalıştırır ve Git’e kaydeder. Görsel ölçüt içeren görevler için inceleme gerçek render veya cihaz görüntüsü üzerinde yapılır.

## Yeni görev hazırlama

Bağlam dosyalarını ve beklenen çıktı yollarını açıkça listeleyin. Görev ve kabul komutları denetim sorumlusunun kontrolündedir. Üretilen kodu çalıştırma sınırlarını görevin denetleyicisinde tanımlayın. Renk örneği modelin programını ve testini yazma ve ağ erişimi kapalı bir macOS alt sürecinde çalıştırır.

İlk Unity veya Blender görevinde bu sözleşme bir C# dosyası ya da Blender Python üretim betiği taşıyabilir. Sahne, model veya render gerektiren teslimat için görev sahibi ilgili araçla çıktıyı üreten komutu, ölçülebilir kontrolleri ve görsel incelemeyi ayrıca tanımlar.

Yürütücünün hata davranışlarını model çağırmadan tekrar sınamak için `python3 checks/agent_workflow.py` çalıştırılır. Bu kontrol geçici bir Git deposu ve kayıtlı yanıtlar üreten bir OpenCode taklidi kullanır. Gerçek model bağlantısını sınamak için yukarıdaki renk görevi çalıştırılır.

İlk gerçek Qwen koşusunda model boş bir JSON nesnesi döndürdü. Yürütücü eksik dosyaları reddetti ve tanıyı modele iletti. İkinci adayda modelin yazdığı 8 test ve denetleyicinin 26 ayrı komut satırı örneği geçti. İncelenmiş örnek ve testleri [examples/color-smoke](examples/color-smoke/) dizinindedir.
