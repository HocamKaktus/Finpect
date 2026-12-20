# Risk Seçenekleri ve Karar Simülasyonu – Berke Yalçın

Bu modül, kullanıcının sermayesine ve seçtiği risk seviyesine göre ne kadar yatırım yapılacağını,
kaç hisse alınacağını ve fiyat değişirse ne kadar kâr veya zarar edileceğini hesaplar.
Hesap katmanı arayüzden bağımsızdır (`Finpect.Core/Risk`), ekran ayrı bir dosyadadır.

## Dosyalar

| Dosya | Görevi |
|---|---|
| `Finpect.Core/Risk/RiskLevel.cs` | Düşük, orta, yüksek risk seviyeleri |
| `Finpect.Core/Risk/RiskProfile.cs` | Her seviyenin pozisyon sınırı, zarar eşiği ve hedef kâr yüzdeleri |
| `Finpect.Core/Risk/PositionCalculator.cs` | Yatırım tutarı, hisse adedi, zarar eşiği ve hedef fiyat hesapları |
| `Finpect.Core/Risk/ScenarioResults.cs` | Tek bir senaryonun sonucu |
| `Finpect.Core/Risk/Simulator.cs` | Birden fazla fiyat senaryosunu hesaplar |
| `Finpect.Tests/RiskTests.cs`, `SimulatorTests.cs` | Birim testleri |
| `Finpect.WinForms/Views/RiskPage.cs` | Risk Simülatörü ekranı |

## Risk seviyeleri

| Seviye | Pozisyon sınırı | Zarar eşiği | Hedef kâr | Tek işlemde en fazla kayıp (sermayenin) |
|---|---|---|---|---|
| Düşük | %5 | %5 | %10 | %0,25 |
| Orta | %10 | %10 | %20 | %1 |
| Yüksek | %20 | %20 | %40 | %4 |

Bu yüzdeler bir kaynağa dayanmaz, **varsayılan parametrelerdir** ve `RiskProfile.cs` içinden değiştirilebilir.

## Formüller

- Yatırılacak tutar = sermaye × pozisyon sınırı
- Hisse adedi = yatırılacak tutar ÷ alış fiyatı (aşağı yuvarlanır, hisse bölünemez)
- Zarar eşiği fiyatı = alış fiyatı × (1 − zarar eşiği)
- Hedef fiyat = alış fiyatı × (1 + hedef kâr)
- Risk/getiri oranı = hedef kâr ÷ zarar eşiği
- Kâr/zarar = hisse adedi × (senaryo fiyatı − alış fiyatı)
- Değişim = (senaryo fiyatı − alış fiyatı) ÷ alış fiyatı

Para ve fiyat hesaplarında `double` yerine `decimal` kullanılır, çünkü `double` küçük yuvarlama hataları yapabilir.

## Örnek

10.000 USD sermaye, orta risk, 50 USD alış fiyatı:

- Yatırılacak tutar 1.000 USD, 20 hisse
- Zarar eşiği fiyatı 45 USD, hedef fiyat 60 USD
- Fiyat 60 USD olursa +200 USD (%20), 40 USD olursa −200 USD (−%20)

## Test

Hesaplar elle hesaplanmış değerlerle xUnit testlerine bağlanmıştır:

```bash
dotnet test Finpect.Tests
```

## Ekran

Menüde **Risk Simülatörü** sayfasında kullanıcı şirketi, sermayeyi (USD) ve risk seviyesini seçer. Alış fiyatı seçilen şirketin verisinden otomatik gelir.
**Hesapla** düğmesi yatırım tutarını, hisse adedini, zarar eşiği ve hedef fiyatı ile alış fiyatının
%80–%120'si aralığındaki beş senaryonun kâr/zararını gösterir. Hesapların hiçbiri ekranda yapılmaz,
hepsi `Finpect.Core/Risk` sınıflarını çağırır. Kullanıcı hesapladığı kararı "Kararı Kaydet" ile SQLite'a kaydedebilir, kayıt Raporlar ekranında görünür. Girdiler değiştiğinde önce yeniden hesaplama yapılır. Yeni kayıtlar USD, önceki TL kayıtları TL olarak gösterilir. Raporlar ekranında istenmeyen bir karar seçilip "Seçili Kararı Sil" ile onaylanarak yalnızca o karar ve senaryoları kaldırılabilir.

## Sınırlar

- Risk yüzdeleri varsayımdır, bir yatırım stratejisi ya da kaynak değildir.
- Alış fiyatı seçilen şirketin örnek veri setindeki fiyatıdır; canlı piyasa verisi değildir.
- Gerçek yatırım tavsiyesi değildir, eğitim amaçlı bir simülasyondur.
