# Özel kriter analizi

Yatırımcı Analizi ekranında şirketi seçip **Özel Kriterler** düğmesine basın.
Gösterge, karşılaştırma operatörü ve sınır değerini seçerek birden fazla kriter ekleyin.
Örnek: F/K <= 20, özkaynak kârlılığı >= 15, borç/özkaynak <= 0,5.
Sonuçlar kriter eklendiğinde veya silindiğinde otomatik hesaplanır. Başka bir şirket seçip pencereyi yeniden açarak aynı kuralları o şirkette değerlendirebilirsiniz.

- `CustomCriterion`: finansal alanı okur ve karşılaştırmayı yapar.
- `CustomInvestorProfile`: `InvestorProfile` sınıfından türer, özel kuralları değerlendirir.
- `InvestorAnalysisService.Analyze`: mevcut puanlama sistemini değişiklik yapmadan kullanır.
- `CustomCriteriaForm`: kriter ekleme/silme, sonuçlar, puan.
- `CustomInvestorProfileTests`: operatör, puan, eksik veri ve giriş kontrolü testleri.

Puan, karşılanan kriter sayısının değerlendirilebilir kriter sayısına oranıdır.
Hesaplanamayan F/K, PEG ve PD/DD kriterleri puanın paydasına alınmaz.
Hiç değerlendirilebilir kriter yoksa ekranda puan yerine çizgi gösterilir.
Aynı kriter iki kez eklenemez. Hazır Buffett, Lynch ve Graham profilleri aynen korunur.

Özel kriter listesi uygulama oturumu boyunca saklanır; kalıcı dosya/veritabanı kaydı, doğal dil veya PDF analizi bu sürüme dahil değildir.
Uygulama mevcut örnek şirket verilerini kullanır. Bu puan yatırım tavsiyesi değildir.
