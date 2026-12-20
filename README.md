# Teklif Sepeti 📄🛒

**Teklif Sepeti**, serbest çalışanların ve küçük işletmelerin müşterilerine hızlı ve profesyonel görünümlü fiyat teklifleri oluşturmasını kolaylaştıran web tabanlı bir uygulamadır. Word veya Excel ile uğraşmak yerine, teklif kalemlerinizi girip anında hesaplanmış, şık bir PDF çıktısı alabilirsiniz. Proje nihayete erdirilmemiştir. Geliştirilmeye devam edecektir.

## 🎯 Amaç ve Hedef Kitle

Bu proje, özellikle aşağıdaki kullanıcı gruplarının hayatını kolaylaştırmayı hedefler:
* Serbest Çalışanlar (Freelancerlar)
* Küçük Atölyeler ve İşletmeler
* Hızlı ve standart tekliflere ihtiyaç duyan satış ekipleri.

## ✨ Temel Özellikler (MVP - Minimum Uygulanabilir Ürün)

Projenin bu ilk versiyonu aşağıdaki temel işlevleri sunmaktadır:

* **Teklif Oluşturma:**
    * Müşteri bilgilerini (Ad/Unvan, E-posta, Adres) her teklif için manuel olarak girme.
    * Dinamik olarak teklif kalemleri (ürün/hizmet) ekleme ve silme.
    * Her kalem için Açıklama, Miktar, Birim Fiyat ve KDV Oranını manuel girme.
    * Arayüzde anlık (real-time) ara toplam, KDV ve genel toplam hesaplaması (JavaScript ile).
* **Veri Kaydı:**
    * Oluşturulan tekliflerin tüm detayları ve sunucu tarafında (C#) yeniden hesaplanmış güvenli toplamlarla SQLite veritabanına kaydedilmesi.
    * Otomatik Teklif Numarası ve Teklif Tarihi ataması.
* **Listeleme ve Görüntüleme:**
    * Kaydedilen tüm tekliflerin ana sayfada listelenmesi (`Index`).
    * Bir teklife tıklandığında tüm detaylarının ayrı bir sayfada gösterilmesi (`ProposalDetails`).
* **PDF Üretimi:**
    * Teklif detay sayfasından, seçili teklifin profesyonel bir PDF dosyası olarak indirilmesi (QuestPDF kullanılarak).

## 💻 Teknoloji Yığını

* **Backend:** C#, ASP.NET Core Razor Pages (.NET 10 LTS)
* **Veritabanı:** SQLite, Entity Framework Core
* **Frontend:** HTML, CSS, Bootstrap 5, JavaScript
* **PDF Üretimi:** QuestPDF

## 🚧 Mevcut Durum

Proje şu anda yukarıda listelenen MVP özelliklerini içeren, çalışır durumdadır. Kod tabanı GitHub'a yüklenmiştir.

## ✅ Sonradan Eklenenler

* Kullanıcı profili ve şirket bilgileri (PDF'e otomatik eklenir, vergi bilgileri dahil)
* Gelişmiş iskonto (yüzde / sabit tutar). KDV iskontolu matrah üzerinden hesaplanır.
* Kesirli miktar ve birim (2,5 saat, 12 m² …), oran bazında KDV dökümü
* Teklif düzenleme, kopyalama ve silme
* Teklif durumu (Taslak, Gönderildi, Kabul Edildi, Reddedildi) ve süresi dolan tekliflerin işaretlenmesi
* Teklifi PDF ekiyle müşteriye e-postayla gönderme
* Teklif listesinde arama, durum filtresi ve sayfalama
* Önceki müşterilerden otomatik tamamlama
* Ana sayfada özet panosu
* Hesap ve verileri silme (KVKK)

## 🚀 Gelecek Planları

* Müşteri adresi için il/ilçe seçimi
* Ürün/hizmet kataloğu (sık kullanılan kalemleri kaydetme)
* Çoklu para birimi (USD, EUR)
* Teklifin müşteri tarafından link üzerinden onaylanması

## 🛠️ Kurulum ve Çalıştırma (Geliştirme Ortamı)

1.  [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)'nın kurulu olduğundan emin olun.
2.  Bu depoyu klonlayın: `git clone https://github.com/BalciAbdulkadir/Teklif_Sepeti.git`
3.  Proje klasörüne gidin: `cd Teklif_Sepeti/Teklif_Sepeti`
4.  SMTP şifresini **User Secrets** ile tanımlayın (asla `appsettings.json`'a yazmayın):
    `dotnet user-secrets set "SmtpSettings:Password" "<gmail-uygulama-şifresi>"`
    Sunucuda ise `SmtpSettings__Password` ortam değişkenini kullanın.
    Geliştirme ortamında şifre tanımlı değilse e-postalar gönderilmez, onay bağlantısı konsola yazılır.
5.  Uygulamayı çalıştırın: `dotnet run` (veritabanı migration'ları açılışta otomatik uygulanır)
6.  Tarayıcınızda açılan adrese gidin (genellikle `https://localhost:XXXX`).

Testleri çalıştırmak için depo kök dizininde: `dotnet test`

## 📜 License

This project is licensed under the Apache License 2.0 - see the [LICENSE](LICENSE) file for details.
