# YMH219 - ML.NET ile Görüntü Sınıflandırma

C# ve .NET Windows Forms kullanılarak geliştirilmiş, etiketli görüntü veri setleri üzerinden sınıflandırma yapmayı ve tahmin sonuçları ile güven skorlarını arayüzde göstermeyi amaçlayan masaüstü uygulaması. Nesne Tabanlı Programlama (YMH 219) ek uygulama ödevi kapsamında hazırlanmıştır.

## Kullanılan Teknolojiler
- C#
- .NET (`net10.0-windows`, Windows Forms)
- Microsoft.ML ve Microsoft.ML.Vision
- SciSharp.TensorFlow.Redist
- Visual Studio

## Kurulum ve Çalıştırma
1. Repoyu klonla: `git clone https://github.com/saryaasu/YMH219-ImageClassifier.git`
2. Proje dosyasını (`.csproj` veya `.sln` / `.slnx`) Visual Studio ile aç
3. NuGet paketlerinin geri yüklendiğinden emin ol ve **F5** ile derleyip çalıştır

## Uygulama Kontrolleri ve Özellikleri
- **Veri Seti Seçimi ve Eğitim:** `Cam`, `Kagit` ve `Plastik` alt klasörlerinden oluşan veri seti klasörünü seçme ve **Modeli Eğit** butonuyla modeli eğitme
- **Görüntü Seçme ve Tahmin:** **Görüntü Seç ve Tahmin Et** ile seçilen görseli `PictureBox` üzerinde görüntüleme; tahmin edilen etiketi ve güven skorunu ekranda gösterme
- **Sınıf Güven Skorları ve Toplu İşlemler:** Tüm sınıfların güven skorlarını listeleme, **Klasörü Toplu Tahmin Et** ile klasördeki görüntüleri toplu değerlendirme ve **Sonucu Dosyaya Kaydet (.txt)** ile sonucu dosyaya kaydetme
- **Durum ve Hata Yönetimi:** Geçersiz/bulunamayan dosya veya klasör, eğitilmemiş model ve çalışma zamanı hatalarında arayüzde durum ve uyarı mesajı gösterme
- **Nesne Tabanlı Yapı:** Model eğitimi, tahmin ve raporlama işlemleri `ImageClassifierService`, `ImageInput`, `ImagePrediction`, `ClassScoreItem`, `ClassificationReport` ve `Form1` sınıfları üzerinden düzenlenmiştir

## Veri Seti ve Eğitim Ortamı
- **Kategoriler:** `Cam`, `Kagit`, `Plastik` (3 kategori)
- **Eğitim Ortamı:** Yerel bilgisayar üzerinde CPU kullanılarak .NET Windows Forms ortamında çalıştırılmıştır

## Ekran Görüntüleri

### Başlangıç Ekranı
![Başlangıç Ekranı](screenshots/baslangic_ekrani.png)

### Cam Tahmini
![Cam Tahmini Ekranı](screenshots/cam_tahmin.png)

### Plastik Tahmini
![Plastik Tahmini Ekranı](screenshots/plastik_tahmin.png)

### Kağıt Tahmini
![Kağıt Tahmini Ekranı](screenshots/kagit_tahmin.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Eğitim süresi ve sınıflandırma başarımı, kullanılan veri setindeki görsel sayısına, görsellerin kalitesine ve donanım ortamına bağlıdır
- `.NET 10` (`net10.0-windows`) üzerinde `Microsoft.ML.Vision` ve `SciSharp.TensorFlow.Redist` yerel kütüphane sürümleri arasında ortam kaynaklı çalışma zamanı hataları görülebilmektedir; alternatif olarak ML.NET Model Builder entegrasyonu veya uyumlu sürüm/ortam yapılandırması geliştirilebilir

## Öğrenci
Sarya Su Toğyıldız - 250542024