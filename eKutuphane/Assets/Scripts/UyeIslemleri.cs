using System;
using System.Collections.Generic;
using Npgsql;

public class Uye
{
    public int Id;
    public string Ad;
    public string Soyad;
    public string Eposta;
    public string Telefon;
    public short TipId;
    public string TipAdi;
    public string OkulNo;
    public bool Aktif = true;
    public int AcikOdunc;
    public decimal Borc;
}

public class UyeTipi
{
    public short Id;
    public string Ad;
}

// Üyelerle ilgili veritabanı işlemleri
public static class UyeIslemleri
{
    public static List<Uye> Ara(string metin)
    {
        return Oku("SELECT * FROM fn_uye_ara(@metin)", komut => komut.Parameters.AddWithValue("metin", metin.Trim()));
    }

    // Üye bulunamazsa null döner
    public static Uye Getir(int id)
    {
        var liste = Oku("SELECT * FROM fn_uye_ara('') WHERE uye_id = @id", komut => komut.Parameters.AddWithValue("id", id));
        return liste.Count > 0 ? liste[0] : null;
    }

    private static List<Uye> Oku(string sql, Action<NpgsqlCommand> parametreler)
    {
        var liste = new List<Uye>();
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        {
            parametreler(komut);
            using (var o = komut.ExecuteReader())
            {
                while (o.Read())
                {
                    liste.Add(new Uye
                    {
                        Id = o.GetInt32(0),
                        Ad = o.GetString(1),
                        Soyad = o.GetString(2),
                        Eposta = o.GetString(3),
                        Telefon = o.IsDBNull(4) ? "" : o.GetString(4),
                        TipId = o.GetInt16(5),
                        TipAdi = o.GetString(6),
                        OkulNo = o.IsDBNull(7) ? "" : o.GetString(7),
                        Aktif = o.GetBoolean(8),
                        AcikOdunc = o.GetInt32(9),
                        Borc = o.GetDecimal(10)
                    });
                }
            }
        }
        return liste;
    }

    public static List<UyeTipi> TipleriGetir()
    {
        var liste = new List<UyeTipi>();
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand("SELECT uye_tipi_id, tip_adi FROM uye_tipi ORDER BY uye_tipi_id", baglanti))
        using (var o = komut.ExecuteReader())
        {
            while (o.Read())
                liste.Add(new UyeTipi { Id = o.GetInt16(0), Ad = o.GetString(1) });
        }
        return liste;
    }

    public static void Ekle(Uye uye, string sifre)
    {
        Veritabani.Calistir("CALL sp_uye_ekle(@ad, @soyad, @eposta, @sifre, @telefon, @tip, @okul, NULL)", komut =>
        {
            BilgileriEkle(komut, uye);
            komut.Parameters.AddWithValue("sifre", sifre);
        });
    }

    public static void Guncelle(Uye uye)
    {
        Veritabani.Calistir("CALL sp_uye_guncelle(@id, @ad, @soyad, @eposta, @telefon, @tip, @okul, @aktif)", komut =>
        {
            BilgileriEkle(komut, uye);
            komut.Parameters.AddWithValue("id", uye.Id);
            komut.Parameters.AddWithValue("aktif", uye.Aktif);
        });
    }

    public static void Sil(int id)
    {
        Veritabani.Calistir("CALL sp_uye_sil(@id)", komut => komut.Parameters.AddWithValue("id", id));
    }

    private static void BilgileriEkle(NpgsqlCommand komut, Uye uye)
    {
        Veritabani.MetinEkle(komut, "ad", uye.Ad);
        Veritabani.MetinEkle(komut, "soyad", uye.Soyad);
        Veritabani.MetinEkle(komut, "eposta", uye.Eposta);
        Veritabani.MetinEkle(komut, "telefon", uye.Telefon);
        Veritabani.MetinEkle(komut, "okul", uye.OkulNo);
        komut.Parameters.AddWithValue("tip", uye.TipId);
    }
}
