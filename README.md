# FINPECT – Yatırım Analiz ve Karar Destek Sistemi

İleri Programlama grup projesi. Finpect; Warren Buffett, Peter Lynch ve Benjamin Graham'ın yayımlanmış
ilkelerinden oluşturulan profillerle şirketleri değerlendiren, risk seviyesine göre sanal yatırım
kararlarını simüle eden ve sonuçları kaydedip raporlayan bir Windows masaüstü uygulamasıdır.

> Eğitim amaçlı bir projedir. Hiçbir çıktısı yatırım tavsiyesi değildir.

## Modüller

| Modül | Sorumlu | Ne yapar |
|---|---|---|
| Yatırımcı analizi | Ali Kağan Yüksel | Buffett, Lynch ve Graham kriterleriyle puanlama, profilleri karşılaştırma, özel kriterler |
| Veri ve şirket benzerliği | Alp Tuğ Avcı | CSV'den şirket verisi okuma, ML.NET K-Means ile şirketleri kümeleme |
| Risk ve karar simülasyonu | Berke Yalçın | Düşük/orta/yüksek risk seviyesine göre pozisyon büyüklüğü, zarar eşiği, hedef fiyat ve fiyat senaryolarında kâr/zarar |
| Kayıt ve raporlama | Ahmet Faik Dinçer | SQLite kayıtları, analiz geçmişi, kayıtlı kararlar ve dönemsel özetler |

## Teknolojiler

C# (.NET 11), WinForms, SQLite (Microsoft.Data.Sqlite), ML.NET (K-Means), xUnit, Git/GitHub.

## Gereksinimler

- Windows (WinForms arayüzü yalnızca Windows'ta çalışır)
- .NET 11 SDK
- Visual Studio kullanılacaksa .NET 11'i destekleyen bir sürüm ve ".NET masaüstü geliştirme" iş yükü

## Çalıştırma

```bash
git clone https://github.com/HocamKaktus/Finpect.git
cd Finpect
dotnet build
dotnet run --project Finpect.WinForms
```

Visual Studio ile çalıştırmak için `Finpect.slnx` dosyasını açın ve `Finpect.WinForms` projesini
başlangıç projesi yapın.

## Testler

```bash
dotnet test Finpect.Tests
```

## Proje yapısı

```
Finpect.Core/       Arayüzden bağımsız mantık
  Models/             Şirket ve analiz modelleri
  Profiles/           Buffett, Lynch, Graham ve özel profiller
  Services/           Puanlama ve karşılaştırma
  Risk/               Risk seviyeleri, pozisyon hesabı, simülatör
  Data/               CSV okuma, şirket kümeleme (ML.NET), veri seti
  Reports/            SQLite kayıt katmanı
Finpect.Tests/      xUnit birim testleri
Finpect.WinForms/   Arayüz (menü, sayfalar, grafikler)
docs/               Modül dokümanları
```

## Veri

Şirket verisi `Finpect.Core/Data/companies.csv` dosyasından gelir ve uygulama açılırken SQLite'a aktarılır.
Değerler canlı piyasa verisi değildir, eğitim ve algoritma gösterimi içindir. CSV okunamazsa
`DemoCompanies.cs` içindeki kurgusal veriler uyarı verilerek yedek olarak kullanılır.
Ayrıntı: [docs/DEMO_VERI.md](docs/DEMO_VERI.md)

**Veri kaynağı:** `companies.csv` içindeki şirket verileri, Kaggle'daki
[Financial Statements of Major Companies (2009-2023)](https://www.kaggle.com/datasets/rish59/financial-statements-of-major-companies2009-2023)
veri setinden (yükleyen: rish59) alınmıştır. Veri seti 10-K raporlarına ve bilançolara dayanır.

## Bilinen sınırlar

- Risk seviyelerinin yüzdeleri (pozisyon sınırı, zarar eşiği, hedef kâr) bir kaynağa dayanmaz, varsayılan parametrelerdir.
- Şirket benzerliği ekranı şirketleri sabit 3 kümeye ayırır ve küçük bir veri seti kullanır.
- Raporlar gerçek işlem değil, simüle edilen kararların kayıtlarını özetler.

## Modül dokümanları

- [Yatırımcı analizi](docs/ALI_KAGAN_MODULU.md)
- [Özel kriterler](docs/OZEL_KRITERLER.md)
- [Risk ve karar simülasyonu](docs/BERKE_MODULU.md)
- [Veri](docs/DEMO_VERI.md)

## Ekip

Ali Kağan Yüksel (25118080036), Alp Tuğ Avcı (24118080097), Berke Yalçın (25118080071),
Ahmet Faik Dinçer (25118080077)
