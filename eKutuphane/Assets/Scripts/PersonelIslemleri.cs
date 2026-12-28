using System.Collections.Generic;
using Npgsql;

public class Personel
{
    public int Id;
    public short RolId;   // 1 yönetici, 2 görevli
    public string RolAdi;
    public string Ad;
    public string Soyad;
    public string Eposta;
    public string Telefon;
    public bool Aktif = true;
}

// Yönetici ve görevlilerle ilgili veritabanı işlemleri
public static class PersonelIslemleri
{
    public static List<Personel> Ara(string metin)
    {
        const string sql =
            "SELECT k.kullanici_id, k.rol_id, r.rol_adi, k.ad, k.soyad, k.eposta, k.telefon, k.aktif " +
            "FROM kullanici k JOIN rol r ON r.rol_id = k.rol_id WHERE k.rol_id IN (1, 2) " +
            "AND (k.ad || ' ' || k.soyad || ' ' || k.eposta) ILIKE '%' || @metin || '%' ORDER BY k.rol_id, k.ad, k.soyad";

        var liste = new List<Personel>();
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("metin", metin.Trim());
            using (var o = komut.ExecuteReader())
            {
                while (o.Read())
                {
                    liste.Add(new Personel
                    {
                        Id = o.GetInt32(0),
                        RolId = o.GetInt16(1),
                        RolAdi = o.GetString(2),
                        Ad = o.GetString(3),
                        Soyad = o.GetString(4),
                        Eposta = o.GetString(5),
                        Telefon = o.IsDBNull(6) ? "" : o.GetString(6),
                        Aktif = o.GetBoolean(7)
                    });
                }
            }
        }
        return liste;
    }

    public static void Ekle(Personel personel, string sifre)
    {
        Veritabani.Calistir("CALL sp_personel_ekle(@ad, @soyad, @eposta, @sifre, @telefon, @rol)",
            komut => BilgileriEkle(komut, personel, sifre));
    }

    // Şifre boş gelirse eski şifre kalır
    public static void Guncelle(Personel personel, string sifre)
    {
        Veritabani.Calistir("CALL sp_personel_guncelle(@id, @ad, @soyad, @eposta, @sifre, @telefon, @rol, @aktif)", komut =>
        {
            BilgileriEkle(komut, personel, sifre);
            komut.Parameters.AddWithValue("id", personel.Id);
            komut.Parameters.AddWithValue("aktif", personel.Aktif);
        });
    }

    public static void Sil(int id)
    {
        Veritabani.Calistir("CALL sp_personel_sil(@id)", komut => komut.Parameters.AddWithValue("id", id));
    }

    private static void BilgileriEkle(NpgsqlCommand komut, Personel personel, string sifre)
    {
        Veritabani.MetinEkle(komut, "ad", personel.Ad);
        Veritabani.MetinEkle(komut, "soyad", personel.Soyad);
        Veritabani.MetinEkle(komut, "eposta", personel.Eposta);
        Veritabani.MetinEkle(komut, "telefon", personel.Telefon);
        komut.Parameters.AddWithValue("sifre", sifre);
        komut.Parameters.AddWithValue("rol", personel.RolId);
    }
}
