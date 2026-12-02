# Projede çalışma

- Tasarım, teknik kararlar, cerrahi C# düzenlemeleri, üretim/test betikleri, bağımsız kabul ve son Git incelemesi doğrudan ajan tarafından yürütülebilir; izole veya toplu yardımcı görevler gerektiğinde `tools/local-run.sh` üzerinden yerel modele verilebilir.
- Her teslimat için doğrulanabilir kabul koşulları ve ilgili `checks/` denetimleri tanımla. Ücretli üçüncü parti sağlayıcı ekleme.
- Test çıktısını, farkları ve gerçek teslimatı incele. Gerektiğinde Unity veya Blender ile çıktıyı yeniden üret, geometriyi, renderı veya cihaz görüntüsünü görev ölçütlerine göre incele. Görsel onay gerektiren bir görevde otomatik kontrolün geçmesi son onay için yeterli değildir.
- Yerel model kullanıldığında bir görevde ilk adaydan sonra en fazla beş düzeltme yapılır; başarısız koşu sıfırlanmadan raporlanır.
- Kabul edilen dosyaları ilgili testlerle Git’e kaydet.
