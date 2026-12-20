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

10.000 TL sermaye, orta risk, 50 TL alış fiyatı:

- Yatırılacak tutar 1.000 TL, 20 hisse
- Zarar eşiği fiyatı 45 TL, hedef fiyat 60 TL
- Fiyat 60 TL olursa +200 TL (%20), 40 TL olursa −200 TL (−%20)

## Test

Hesaplar elle hesaplanmış değerlerle xUnit testlerine bağlanmıştır:

```bash
dotnet test Finpect.Tests
```

## Ekran

Menüde **Risk Simülatörü** sayfasında kullanıcı sermayeyi, alış fiyatını ve risk seviyesini girer.
**Hesapla** düğmesi yatırım tutarını, hisse adedini, zarar eşiği ve hedef fiyatı ile alış fiyatının
%80–%120'si aralığındaki beş senaryonun kâr/zararını gösterir. Hesapların hiçbiri ekranda yapılmaz,
hepsi `Finpect.Core/Risk` sınıflarını çağırır. Kullanıcı bir şirket seçip hesapladığı kararı "Kararı 
Kaydet" ile SQLite'a kaydedebilir, kayıt Raporlar ekranında görünür.

## Sınırlar

- Risk yüzdeleri varsayımdır, bir yatırım stratejisi ya da kaynak değildir.
- Fiyatlar kullanıcıdan alınır, Alış fiyatı kullanıcıdan alınır, seçilen şirketin fiyatına bağlı değildir. Şirket seçimi yalnızca kaydedilen kararı etiketler.
- Gerçek yatırım tavsiyesi değildir, eğitim amaçlı bir simülasyondur.