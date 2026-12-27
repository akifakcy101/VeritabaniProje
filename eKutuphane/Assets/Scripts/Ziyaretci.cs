using System;
using System.Collections.Generic;

public class Istek
{
    public string Metin;
    public string Kart = "";       // "uye", "kimlik" veya boş
    public string Barkod = "";     // masaya konan kitap, yoksa boş
    public string KitapAdi = "";
    public Func<bool> Tamam;       // isteğin yapılıp yapılmadığını veritabanından kontrol eder
}

public class Ziyaretci
{
    public string AdSoyad;
    public string Resim;
    public int UyeNo;
    public Uye Kimlik;
    public string Liste = "";      // görevlinin getirdiği yeni kitap listesi
    public List<Istek> Istekler = new List<Istek>();
}

// Görevlinin sisteme eklenmesini istediği kitap ve yazarı
public class YeniKitap
{
    public string YazarAd, YazarSoyad, DogumYili, Ulke;
    public string Baslik, Isbn, Yayinevi, Yil, Kategori, Sayfa, Raf;
}

// Senaryodaki ve rastgele gelen ziyaretçileri hazırlar
public static class ZiyaretciUretici
{
    private static readonly Random rastgele = new Random();
    private static readonly string[] resimler = { "elif", "can", "zeynep", "burak" };
    private static readonly string[] adlar = { "Emre", "Selin", "Deniz", "Merve", "Kerem", "Ece", "Onur", "Buse" };
    private static readonly string[] soyadlar = { "Aydın", "Koç", "Polat", "Güneş", "Aslan", "Erdem", "Yavuz", "Tekin" };

    // Yayınevi ve kategoriler örnek verilerdekilerle aynı, ISBN'ler örnek amaçlıdır
    private static readonly YeniKitap[] yeniKitaplar =
    {
        new YeniKitap { YazarAd = "Yaşar", YazarSoyad = "Kemal", DogumYili = "1923", Ulke = "Türkiye", Baslik = "İnce Memed", Isbn = "9789750000103", Yayinevi = "Yapı Kredi Yayınları", Yil = "1955", Kategori = "Roman", Sayfa = "436", Raf = "A-04" },
        new YeniKitap { YazarAd = "İhsan Oktay", YazarSoyad = "Anar", DogumYili = "1960", Ulke = "Türkiye", Baslik = "Puslu Kıtalar Atlası", Isbn = "9789750000110", Yayinevi = "İletişim Yayınları", Yil = "1995", Kategori = "Roman", Sayfa = "238", Raf = "A-05" },
        new YeniKitap { YazarAd = "Orhan", YazarSoyad = "Pamuk", DogumYili = "1952", Ulke = "Türkiye", Baslik = "Kara Kitap", Isbn = "9789750000127", Yayinevi = "Yapı Kredi Yayınları", Yil = "1990", Kategori = "Roman", Sayfa = "480", Raf = "A-06" },
        new YeniKitap { YazarAd = "Andrew S.", YazarSoyad = "Tanenbaum", DogumYili = "1944", Ulke = "ABD", Baslik = "Modern Operating Systems", Isbn = "9780000000134", Yayinevi = "Pearson", Yil = "2014", Kategori = "Bilgisayar Bilimleri", Sayfa = "1136", Raf = "C-40" }
    };

    // Örnek verilere göre sırayla gelen ziyaretçiler
    public static List<Ziyaretci> Senaryo()
    {
        var burak = YeniUye("Burak", "Koç", "21118080010", "burak");
        burak.Istekler.Add(OduncIstegi(burak, "B000201", "Kürk Mantolu Madonna", "Teşekkürler! Bir de Kürk Mantolu Madonna'yı ödünç almak istiyorum."));

        var can = new Ziyaretci { AdSoyad = "Can Öztürk", Resim = "can", UyeNo = 5 };
        can.Istekler.Add(IadeIstegi("B000501", "Database System Concepts", "Merhaba, bu kitabı geri getirdim."));

        var zeynep = new Ziyaretci { AdSoyad = "Zeynep Arslan", Resim = "zeynep", UyeNo = 6 };
        zeynep.Istekler.Add(OduncIstegi(zeynep, "B000501", "Database System Concepts", "Merhaba, rezerve ettiğim kitap gelmiş, almak istiyorum."));

        var elif = new Ziyaretci { AdSoyad = "Elif Yıldız", Resim = "elif", UyeNo = 4 };
        elif.Istekler.Add(IadeIstegi("B000701", "Clean Code", "Merhaba, bu kitabı getirdim ama biraz geciktim."));
        elif.Istekler.Add(OduncIstegi(elif, "B000301", "Saatleri Ayarlama Enstitüsü", "Bu kitabı da ödünç alabilir miyim?"));

        return new List<Ziyaretci> { burak, can, zeynep, elif, Gorevli(yeniKitaplar[0]) };
    }

    // Veritabanındaki duruma uygun rastgele bir ziyaretçi
    public static Ziyaretci Rastgele()
    {
        switch (rastgele.Next(7))
        {
            case 0: return RastgeleYeniUye();
            case 1: return RastgeleIade() ?? RastgeleOdunc() ?? RastgeleYeniUye();
            case 2: return RastgeleRezervasyon() ?? RastgeleOdunc() ?? RastgeleYeniUye();
            case 3: return RastgeleBorc() ?? RastgeleIade() ?? RastgeleYeniUye();
            case 4: return RastgeleAyrilan() ?? RastgeleOdunc() ?? RastgeleYeniUye();
            case 5: return RastgeleGorevli() ?? RastgeleOdunc() ?? RastgeleYeniUye();
            default: return RastgeleOdunc() ?? RastgeleYeniUye();
        }
    }

    private static Ziyaretci RastgeleYeniUye()
    {
        string okulNo = "2211" + rastgele.Next(1000000, 9999999);
        return YeniUye(adlar[rastgele.Next(adlar.Length)], soyadlar[rastgele.Next(soyadlar.Length)], okulNo,
            resimler[rastgele.Next(resimler.Length)]);
    }

    private static Ziyaretci RastgeleOdunc()
    {
        var s = Veritabani.IlkSatir(
            "SELECT k.kullanici_id, k.ad || ' ' || k.soyad, kp.barkod, kt.baslik " +
            "FROM uye u JOIN kullanici k ON k.kullanici_id = u.kullanici_id " +
            "CROSS JOIN kopya kp JOIN kitap kt ON kt.kitap_id = kp.kitap_id " +
            "WHERE k.aktif AND kp.durum = 'RAFTA' AND NOT EXISTS (SELECT 1 FROM odunc o " +
            "WHERE o.uye_id = k.kullanici_id AND o.kitap_id = kp.kitap_id AND o.iade_tarihi IS NULL) " +
            "ORDER BY random() LIMIT 1");
        if (s == null)
            return null;
        var z = UyeZiyaretci(s);
        z.Istekler.Add(OduncIstegi(z, s[2], s[3], "Merhaba, bu kitabı ödünç almak istiyorum."));
        return z;
    }

    private static Ziyaretci RastgeleAyrilan()
    {
        var s = Veritabani.IlkSatir(
            "SELECT k.kullanici_id, k.ad || ' ' || k.soyad, kp.barkod, kt.baslik " +
            "FROM rezervasyon r JOIN kullanici k ON k.kullanici_id = r.uye_id " +
            "JOIN kopya kp ON kp.kitap_id = r.kitap_id AND kp.kopya_no = r.ayrilan_kopya_no " +
            "JOIN kitap kt ON kt.kitap_id = r.kitap_id WHERE r.durum = 'HAZIR' ORDER BY random() LIMIT 1");
        if (s == null)
            return null;
        var z = UyeZiyaretci(s);
        z.Istekler.Add(OduncIstegi(z, s[2], s[3], "Merhaba, rezerve ettiğim kitabı almaya geldim."));
        return z;
    }

    private static Ziyaretci RastgeleIade()
    {
        var s = Veritabani.IlkSatir(
            "SELECT k.kullanici_id, k.ad || ' ' || k.soyad, kp.barkod, kt.baslik " +
            "FROM odunc o JOIN kullanici k ON k.kullanici_id = o.uye_id " +
            "JOIN kopya kp ON kp.kitap_id = o.kitap_id AND kp.kopya_no = o.kopya_no " +
            "JOIN kitap kt ON kt.kitap_id = o.kitap_id WHERE o.iade_tarihi IS NULL ORDER BY random() LIMIT 1");
        if (s == null)
            return null;
        var z = UyeZiyaretci(s);
        z.Istekler.Add(IadeIstegi(s[2], s[3], "Merhaba, bu kitabı geri getirdim."));
        return z;
    }

    private static Ziyaretci RastgeleRezervasyon()
    {
        var s = Veritabani.IlkSatir(
            "SELECT k.kullanici_id, k.ad || ' ' || k.soyad, kt.kitap_id, kt.baslik " +
            "FROM uye u JOIN kullanici k ON k.kullanici_id = u.kullanici_id CROSS JOIN kitap kt WHERE k.aktif " +
            "AND NOT EXISTS (SELECT 1 FROM kopya kp WHERE kp.kitap_id = kt.kitap_id AND kp.durum = 'RAFTA') " +
            "AND EXISTS (SELECT 1 FROM kopya kp WHERE kp.kitap_id = kt.kitap_id AND kp.durum = 'ODUNCTE') " +
            "AND NOT EXISTS (SELECT 1 FROM odunc o WHERE o.uye_id = k.kullanici_id AND o.kitap_id = kt.kitap_id AND o.iade_tarihi IS NULL) " +
            "AND NOT EXISTS (SELECT 1 FROM rezervasyon r WHERE r.uye_id = k.kullanici_id AND r.kitap_id = kt.kitap_id " +
            "AND r.durum IN ('BEKLIYOR', 'HAZIR')) ORDER BY random() LIMIT 1");
        if (s == null)
            return null;
        var z = UyeZiyaretci(s);
        z.Istekler.Add(new Istek
        {
            Metin = "Merhaba, " + s[3] + " rafta yokmuş. Benim için rezerve eder misiniz?",
            Kart = "uye",
            Tamam = () => Say("SELECT count(*) FROM rezervasyon WHERE uye_id = " + z.UyeNo + " AND kitap_id = " + s[2] +
                              " AND durum IN ('BEKLIYOR', 'HAZIR')") > 0
        });
        return z;
    }

    private static Ziyaretci RastgeleBorc()
    {
        var s = Veritabani.IlkSatir(
            "SELECT k.kullanici_id, k.ad || ' ' || k.soyad, sum(c.tutar) FROM ceza c JOIN odunc o ON o.odunc_id = c.odunc_id " +
            "JOIN kullanici k ON k.kullanici_id = o.uye_id WHERE NOT c.odendi GROUP BY 1, 2 ORDER BY random() LIMIT 1");
        if (s == null)
            return null;
        var z = UyeZiyaretci(s);
        z.Istekler.Add(new Istek
        {
            Metin = "Merhaba, gecikme cezamı ödemek istiyorum.",
            Kart = "uye",
            Tamam = () => Say("SELECT count(*) FROM ceza c JOIN odunc o ON o.odunc_id = c.odunc_id " +
                              "WHERE NOT c.odendi AND o.uye_id = " + z.UyeNo) == 0
        });
        return z;
    }

    // Listedeki kitaplardan sistemde olmayan birini getirir
    private static Ziyaretci RastgeleGorevli()
    {
        var eksikler = Array.FindAll(yeniKitaplar, k => !KitapVar(k));
        return eksikler.Length == 0 ? null : Gorevli(eksikler[rastgele.Next(eksikler.Length)]);
    }

    private static Ziyaretci Gorevli(YeniKitap k)
    {
        var z = new Ziyaretci
        {
            AdSoyad = "Mehmet Demir (Görevli)",
            Resim = "gorevli",
            Liste = "YENİ KİTAP LİSTESİ\n" +
                    "Yazar: " + k.YazarAd + " " + k.YazarSoyad + " (" + k.DogumYili + ", " + k.Ulke + ")\n" +
                    "Kitap: " + k.Baslik + "\n" +
                    "ISBN: " + k.Isbn + "\n" +
                    "Yayınevi: " + k.Yayinevi + ", " + k.Yil + "\n" +
                    "Kategori: " + k.Kategori + "\n" +
                    "Sayfa: " + k.Sayfa + "     Raf: " + k.Raf
        };
        if (!YazarVar(k))
            z.Istekler.Add(new Istek
            {
                Metin = "Merhaba, yeni kitap geldi. Önce yazarını sisteme ekler misin?",
                Tamam = () => YazarVar(k)
            });
        z.Istekler.Add(new Istek
        {
            Metin = "Yazar sistemde var. Şimdi de " + k.Baslik + " kitabını ekler misin?",
            Tamam = () => KitapVar(k)
        });
        return z;
    }

    private static bool YazarVar(YeniKitap k)
    {
        return Say("SELECT count(*) FROM yazar WHERE ad = '" + k.YazarAd + "' AND soyad = '" + k.YazarSoyad + "'") > 0;
    }

    private static bool KitapVar(YeniKitap k)
    {
        return Say("SELECT count(*) FROM kitap WHERE isbn = '" + k.Isbn + "'") > 0;
    }

    private static Ziyaretci UyeZiyaretci(string[] satir)
    {
        int no = int.Parse(satir[0]);
        string ad = satir[1];
        string resim = ad.StartsWith("Burak", StringComparison.Ordinal) ? "burak" : resimler[no % resimler.Length];
        return new Ziyaretci { AdSoyad = ad, Resim = resim, UyeNo = no };
    }

    private static Ziyaretci YeniUye(string ad, string soyad, string okulNo, string resim)
    {
        var z = new Ziyaretci
        {
            AdSoyad = ad + " " + soyad,
            Resim = resim,
            Kimlik = new Uye
            {
                Ad = ad,
                Soyad = soyad,
                OkulNo = okulNo,
                Eposta = okulNo + "@gazi.edu.tr",
                Telefon = "0532" + okulNo.Substring(okulNo.Length - 7)
            }
        };
        z.Istekler.Add(new Istek
        {
            Metin = "Merhaba, kütüphaneye üye olmak istiyorum.",
            Kart = "kimlik",
            Tamam = () =>
            {
                // Üye olunca kartında yeni üye numarası yazar
                var s = Veritabani.IlkSatir("SELECT kullanici_id FROM uye WHERE okul_no = '" + okulNo + "'");
                if (s != null)
                    z.UyeNo = int.Parse(s[0]);
                return s != null;
            }
        });
        return z;
    }

    private static Istek OduncIstegi(Ziyaretci z, string barkod, string kitap, string metin)
    {
        return new Istek
        {
            Metin = metin,
            Kart = "uye",
            Barkod = barkod,
            KitapAdi = kitap,
            Tamam = () => AcikOdunc(barkod, " AND o.uye_id = " + z.UyeNo) > 0
        };
    }

    private static Istek IadeIstegi(string barkod, string kitap, string metin)
    {
        return new Istek { Metin = metin, Kart = "uye", Barkod = barkod, KitapAdi = kitap, Tamam = () => AcikOdunc(barkod, "") == 0 };
    }

    private static int AcikOdunc(string barkod, string kosul)
    {
        return Say("SELECT count(*) FROM odunc o JOIN kopya kp ON kp.kitap_id = o.kitap_id AND kp.kopya_no = o.kopya_no " +
                   "WHERE o.iade_tarihi IS NULL AND kp.barkod = '" + barkod + "'" + kosul);
    }

    private static int Say(string sql)
    {
        return int.Parse(Veritabani.IlkSatir(sql)[0]);
    }
}
