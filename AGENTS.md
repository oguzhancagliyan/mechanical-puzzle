# Projede çalışma

- Codex tasarım, teknik kararlar, görev tanımı, bağımsız kabul ve son Git incelemesinden sorumludur. Uygulama, test, model üretim betiği ve hata düzeltme işlerini OpenCode üzerinden yerel modele ver.
- Her teslimat için girdileri, izin verilen çıktıları ve doğrulanabilir kabul koşullarını tanımla. `tasks/color-smoke.json` ve `checks/color_smoke.py` çalıştırılabilir örnektir. Yürütücünün kullanımını README açıklar.
- Tek görev yürütücüsü kullan. Görev sürerken aynı teslimatı başka bir ajanla düzenleme. Ücretli sağlayıcı kullanma. Modeli OpenCode yapılandırmasından seç.
- Test çıktısını, farkları ve gerçek teslimatı incele. Gerektiğinde Unity veya Blender ile çıktıyı yeniden üret, geometriyi, renderı veya cihaz görüntüsünü görev ölçütlerine göre incele. Görsel onay gerektiren bir görevde otomatik kontrolün geçmesi son onay için yeterli değildir.
- Bir görevde ilk adaydan sonra otomatik ve elle istenen düzeltmelerin toplamı en fazla beştir. Başarısız koşuyu yeni çalıştırma ile sıfırlama. Son hatayı ve inceleme kanıtını raporla.
- Kabul edilen dosyaları ilgili testlerle Git’e kaydet. Oyun implementasyonu ayrı bir kullanıcı talebiyle başlayacak.
