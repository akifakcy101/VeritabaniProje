# e-Kütüphane Otomasyonu

BMT-311 Veri Tabanı Yönetim Sistemleri dersi projesi. Kütüphanecinin masasındaki bilgisayardan üyelik, ödünç, iade ve ceza işlemlerinin yapıldığı masaüstü uygulaması.

- **Uygulama:** Unity 6.3 LTS (6000.3.29f1), C#, UI Toolkit
- **Veritabanı:** PostgreSQL, bağlantı için Npgsql 8.0.9

## Kaynak kodlar

| Konum | İçerik |
|---|---|
| `Veritabani/` | SQL kodları |
| `Veritabani/1_tablolar.sql` | Tablolar, kısıtlar ve indeksler |
| `Veritabani/2_trigger_procedure.sql` | Trigger, stored procedure, fonksiyon ve görünümler |
| `Veritabani/3_ornek_veriler.sql` | Örnek veriler |
| `Veritabani/4_personel.sql` | Personel işlemleri ve son yönetici koruması |
| `eKutuphane/Assets/Scripts/` | Uygulamanın C# kodları |
| `eKutuphane/Assets/Resources/Arayuz/` | Ekran tasarımları (UXML, USS) |
| `eKutuphane/Assets/Resources/Cizimler/` | Çizimler |
| `eKutuphane/Assets/Editor/` | Unity editörü için yardımcı kodlar |

Veritabanı bağlantısı `Scripts/Veritabani.cs` dosyasındadır. `...Islemleri.cs` dosyaları sorguların ve procedure çağrılarının çoğunu, `...Ekrani.cs` dosyaları ekranları içerir.

## Kurulum

1. pgAdmin'de `ekutuphane` adında bir veritabanı oluşturun.
2. `Veritabani` klasöründeki dosyaları sırayla çalıştırın: 1, 2, 3, 4.
3. `eKutuphane` klasörünü Unity Hub'da **Add project from disk** ile açın. Npgsql ilk açılışta kendiliğinden kurulur.
