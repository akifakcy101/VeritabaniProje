using System;
using System.Collections.Generic;
using Npgsql;

public class OduncKaydi
{
    public int Id;
    public string Baslik;
    public string Barkod;
    public string OduncTarihi;
    public string SonTeslim;
    public int Gecikme;
}

public class RezervasyonKaydi
{
    public int Id;
    public string Baslik;
    public string Talep;
    public string Durum;
    public string SonAlma;
}

// Ödünç, iade, ceza ve rezervasyon işlemleri
public static class OduncIslemleri
{
    public static List<OduncKaydi> AcikOduncler(int uyeId)
    {
        const string sql =
            "SELECT o.odunc_id, k.baslik, kp.barkod, to_char(o.odunc_tarihi, 'DD.MM.YYYY'), " +
            "to_char(o.son_teslim_tarihi, 'DD.MM.YYYY'), GREATEST(CURRENT_DATE - o.son_teslim_tarihi, 0) " +
            "FROM odunc o JOIN kitap k ON k.kitap_id = o.kitap_id " +
            "JOIN kopya kp ON kp.kitap_id = o.kitap_id AND kp.kopya_no = o.kopya_no " +
            "WHERE o.uye_id = @uye AND o.iade_tarihi IS NULL ORDER BY o.son_teslim_tarihi";

        var liste = new List<OduncKaydi>();
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("uye", uyeId);
            using (var o = komut.ExecuteReader())
            {
                while (o.Read())
                {
                    liste.Add(new OduncKaydi
                    {
                        Id = o.GetInt32(0),
                        Baslik = o.GetString(1),
                        Barkod = o.GetString(2),
                        OduncTarihi = o.GetString(3),
                        SonTeslim = o.GetString(4),
                        Gecikme = o.GetInt32(5)
                    });
                }
            }
        }
        return liste;
    }

    public static List<RezervasyonKaydi> Rezervasyonlar(int uyeId)
    {
        const string sql =
            "SELECT r.rezervasyon_id, k.baslik, to_char(r.talep_tarihi, 'DD.MM.YYYY'), r.durum, " +
            "COALESCE(to_char(r.son_alma_tarihi, 'DD.MM.YYYY'), '') " +
            "FROM rezervasyon r JOIN kitap k ON k.kitap_id = r.kitap_id " +
            "WHERE r.uye_id = @uye AND r.durum IN ('BEKLIYOR', 'HAZIR') ORDER BY r.talep_tarihi";

        var liste = new List<RezervasyonKaydi>();
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("uye", uyeId);
            using (var o = komut.ExecuteReader())
            {
                while (o.Read())
                {
                    liste.Add(new RezervasyonKaydi
                    {
                        Id = o.GetInt32(0),
                        Baslik = o.GetString(1),
                        Talep = o.GetString(2),
                        Durum = o.GetString(3) == "HAZIR" ? "Hazır, ayrıldı" : "Bekliyor",
                        SonAlma = o.GetString(4)
                    });
                }
            }
        }
        return liste;
    }

    public static void Ver(int uyeId, string barkod)
    {
        Veritabani.Calistir("CALL sp_odunc_ver(@uye, NULL, @gorevli, NULL, CURRENT_DATE, @barkod)", komut =>
        {
            komut.Parameters.AddWithValue("uye", uyeId);
            komut.Parameters.AddWithValue("gorevli", Oturum.KullaniciId);
            Veritabani.MetinEkle(komut, "barkod", barkod);
        });
    }

    // Kitabı iade alır, iade eden üyenin numarasını döndürür
    public static int IadeAl(string barkod, out string sonuc)
    {
        const string bul =
            "SELECT o.odunc_id || ',' || o.uye_id FROM odunc o " +
            "JOIN kopya kp ON kp.kitap_id = o.kitap_id AND kp.kopya_no = o.kopya_no " +
            "WHERE kp.barkod = upper(@barkod) AND o.iade_tarihi IS NULL";
        string bulunan = Veritabani.TekDeger(bul, k => k.Parameters.AddWithValue("barkod", barkod.Trim()));
        if (bulunan == "")
            throw new Exception("Bu barkoda ait açık ödünç yok.");

        string[] parca = bulunan.Split(',');
        int oduncId = int.Parse(parca[0]);
        Veritabani.Calistir("CALL sp_kitap_iade(@id)", k => k.Parameters.AddWithValue("id", oduncId));

        // Trigger'ların yazdığı cezayı ve ayrılan rezervasyonu oku
        const string oku =
            "SELECT kt.baslik || ' iade alındı.' " +
            "|| COALESCE(' ' || c.gecikme_gun || ' gün gecikme, ' || c.tutar || ' TL ceza.', '') " +
            "|| COALESCE(' Kitap ' || u.ad || ' ' || u.soyad || ' için ayrıldı.', '') " +
            "FROM odunc o JOIN kitap kt ON kt.kitap_id = o.kitap_id " +
            "LEFT JOIN ceza c ON c.odunc_id = o.odunc_id " +
            "LEFT JOIN rezervasyon r ON r.kitap_id = o.kitap_id AND r.ayrilan_kopya_no = o.kopya_no AND r.durum = 'HAZIR' " +
            "LEFT JOIN kullanici u ON u.kullanici_id = r.uye_id WHERE o.odunc_id = @id";
        sonuc = Veritabani.TekDeger(oku, k => k.Parameters.AddWithValue("id", oduncId));
        return int.Parse(parca[1]);
    }

    // Üyenin ödenmemiş bütün cezalarını tahsil eder
    public static void BorcOde(int uyeId)
    {
        string idler = Veritabani.TekDeger(
            "SELECT string_agg(c.odunc_id::text, ',') FROM ceza c JOIN odunc o ON o.odunc_id = c.odunc_id " +
            "WHERE o.uye_id = @uye AND NOT c.odendi", k => k.Parameters.AddWithValue("uye", uyeId));
        if (idler == "")
            throw new Exception("Ödenmemiş ceza yok.");

        foreach (string id in idler.Split(','))
            Veritabani.Calistir("CALL sp_ceza_ode(@id)", k => k.Parameters.AddWithValue("id", int.Parse(id)));
    }

    public static void RezerveEt(int uyeId, int kitapId)
    {
        Veritabani.Calistir("CALL sp_rezervasyon_yap(@uye, @kitap)", komut =>
        {
            komut.Parameters.AddWithValue("uye", uyeId);
            komut.Parameters.AddWithValue("kitap", kitapId);
        });
    }

    public static void RezervasyonIptal(int id)
    {
        Veritabani.Calistir("CALL sp_rezervasyon_iptal(@id)", k => k.Parameters.AddWithValue("id", id));
    }
}
