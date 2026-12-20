# Global demo varlıkları

Yatırımcı analizi, risk simülatörü ve şirket benzerliği aynı `Finpect.Core/Data/companies.csv` veri setini kullanır. Uygulama açılışında CSV, `CompanyDataSource.ImportFromCsv` ile SQLite `Companies` tablosuna aktarılır ve aktif şirket listesi veritabanından okunur.

CSV, Alp Tuğ tarafından eklenen Kaggle veri setidir. Değerler canlı piyasa verisi değildir; eğitim ve algoritma gösterimi için kullanılır. `DemoCompanies.cs` içindeki kurgusal değerler testlerde ve CSV/SQLite bağlantısı başarısız olduğunda uyarı verilerek yedek veri olarak kullanılır.

Ana panel temsili USD portföyü gösterir: NVIDIA, Microsoft, Coca-Cola, Bitcoin, ons altın, SPY ve nakit. İzleme listesi hisse örnekleri içerir. Portföy değerleri adet × örnek fiyat mantığıyla tutarlıdır; toplam 318.450 USD. Risk simülatörü seçilen şirketin örnek fiyatını ve USD sermayeyi kullanır. Önceden kaydedilen TL kararları korunur; raporlarda TL ve USD tutarları ayrı gösterilir.

Şirketler kodlarına göre eklenir veya güncellenir. Yeni bir CSV aktarımı mevcut analiz ve karar kayıtlarını silmez. Test CSV'lerindeki kurgusal isimler gerçek şirket verisi değil, bağımsız test girdileridir.
