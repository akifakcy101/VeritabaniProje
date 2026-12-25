using System;
using System.Collections.Generic;
using System.Linq;
using Npgsql;

public class Kitap
{
    public int Id;
    public string Isbn;
    public string Baslik;
    public string Yazarlar;
    public string Kategori;
    public string Yayinevi;
    public string Yil;
    public int Rafta;
    public int Toplam;
}

// Düzenleme formundaki bilgiler
public class KitapDetay
{
    public int Id;
    public string Isbn = "";
    public string Baslik = "";
    public int? YayineviId;
    public int KategoriId;
    public int? Yil;
    public int? Sayfa;
    public string Raf = "";
    public string Kopyalar = "";
    public List<int> YazarIdleri = new List<int>();
}

// Açılır listelerde kullanılan id - ad ikilisi
public class Secenek
{
    public int Id;
    public string Ad;
}

public class Yazar
{
    public int Id;
    public string Ad;
    public string Soyad;
    public string DogumYili;
    public string Ulke;
    public int KitapSayisi;
}

// Kitap ve yazarlarla ilgili veritabanı işlemleri
public static class KitapIslemleri
{
    public static List<Kitap> Ara(string metin, int? kategoriId)
    {
        var liste = new List<Kitap>();
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand("SELECT * FROM fn_kitap_ara(@metin, @kategori)", baglanti))
        {
            komut.Parameters.AddWithValue("metin", metin.Trim());
            Veritabani.SayiEkle(komut, "kategori", kategoriId);
            using (var o = komut.ExecuteReader())
            {
                while (o.Read())
                {
                    liste.Add(new Kitap
                    {
                        Id = o.GetInt32(0),
                        Isbn = o.GetString(1),
                        Baslik = o.GetString(2),
                        Yazarlar = Metin(o, 3),
                        Kategori = o.GetString(4),
                        Yayinevi = Metin(o, 5),
                        Yil = o.IsDBNull(6) ? "" : o.GetInt16(6).ToString(),
                        Rafta = o.GetInt32(7),
                        Toplam = o.GetInt32(8)
                    });
                }
            }
        }
        return liste;
    }

    public static KitapDetay DetayGetir(int id)
    {
        const string sql =
            "SELECT k.kitap_id, k.isbn, k.baslik, k.yayinevi_id, k.kategori_id, k.yayin_yili, k.sayfa_sayisi, " +
            "(SELECT min(raf_konumu) FROM kopya WHERE kitap_id = k.kitap_id), " +
            "(SELECT string_agg(barkod || ' (' || CASE durum WHEN 'RAFTA' THEN 'rafta' WHEN 'ODUNCTE' THEN 'ödünçte' WHEN 'AYRILDI' THEN 'ayrıldı' ELSE lower(durum) END || ')', E'\\n' ORDER BY kopya_no) FROM kopya WHERE kitap_id = k.kitap_id), " +
            "(SELECT string_agg(yazar_id::text, ',' ORDER BY sira) FROM kitap_yazar WHERE kitap_id = k.kitap_id) " +
            "FROM kitap k WHERE k.kitap_id = @id";

        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("id", id);
            using (var o = komut.ExecuteReader())
            {
                if (!o.Read())
                    throw new Exception("Kitap bulunamadı.");

                var kitap = new KitapDetay
                {
                    Id = o.GetInt32(0),
                    Isbn = o.GetString(1),
                    Baslik = o.GetString(2),
                    KategoriId = o.GetInt32(4),
                    Raf = Metin(o, 7),
                    Kopyalar = Metin(o, 8)
                };
                if (!o.IsDBNull(3)) kitap.YayineviId = o.GetInt32(3);
                if (!o.IsDBNull(5)) kitap.Yil = o.GetInt16(5);
                if (!o.IsDBNull(6)) kitap.Sayfa = o.GetInt32(6);
                if (!o.IsDBNull(9)) kitap.YazarIdleri = o.GetString(9).Split(',').Select(int.Parse).ToList();
                return kitap;
            }
        }
    }

    public static void Ekle(KitapDetay kitap)
    {
        Veritabani.Calistir("CALL sp_kitap_ekle(@isbn, @baslik, @yayinevi, @kategori, @yil::smallint, @sayfa, @raf, " +
            "string_to_array(@yazarlar, ',')::int[], NULL)", komut => BilgileriEkle(komut, kitap));
    }

    public static void Guncelle(KitapDetay kitap)
    {
        Veritabani.Calistir("CALL sp_kitap_guncelle(@id, @isbn, @baslik, @yayinevi, @kategori, @yil::smallint, @sayfa, @raf, " +
            "string_to_array(@yazarlar, ',')::int[])", komut =>
        {
            komut.Parameters.AddWithValue("id", kitap.Id);
            BilgileriEkle(komut, kitap);
        });
    }

    public static void Sil(int id)
    {
        Veritabani.Calistir("CALL sp_kitap_sil(@id)", komut => komut.Parameters.AddWithValue("id", id));
    }

    public static void KopyaEkle(int id, string raf)
    {
        Veritabani.Calistir("CALL sp_kopya_ekle(@id, @raf)", komut =>
        {
            komut.Parameters.AddWithValue("id", id);
            Veritabani.MetinEkle(komut, "raf", raf);
        });
    }

    private static void BilgileriEkle(NpgsqlCommand komut, KitapDetay kitap)
    {
        Veritabani.MetinEkle(komut, "isbn", kitap.Isbn);
        Veritabani.MetinEkle(komut, "baslik", kitap.Baslik);
        Veritabani.SayiEkle(komut, "yayinevi", kitap.YayineviId);
        Veritabani.SayiEkle(komut, "kategori", kitap.KategoriId);
        Veritabani.SayiEkle(komut, "yil", kitap.Yil);
        Veritabani.SayiEkle(komut, "sayfa", kitap.Sayfa);
        Veritabani.MetinEkle(komut, "raf", kitap.Raf);
        Veritabani.MetinEkle(komut, "yazarlar", string.Join(",", kitap.YazarIdleri));
    }

    public static List<Secenek> Kategoriler()
    {
        return Secenekler("SELECT kategori_id, ad FROM kategori ORDER BY ad");
    }

    public static List<Secenek> Yayinevleri()
    {
        return Secenekler("SELECT yayinevi_id, ad FROM yayinevi ORDER BY ad");
    }

    public static List<Secenek> YazarSecenekleri()
    {
        return Secenekler("SELECT yazar_id, ad || ' ' || soyad FROM yazar ORDER BY ad, soyad");
    }

    private static List<Secenek> Secenekler(string sql)
    {
        var liste = new List<Secenek>();
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        using (var o = komut.ExecuteReader())
        {
            while (o.Read())
                liste.Add(new Secenek { Id = o.GetInt32(0), Ad = o.GetString(1) });
        }
        return liste;
    }

    public static List<Yazar> YazarAra(string metin)
    {
        const string sql =
            "SELECT y.yazar_id, y.ad, y.soyad, y.dogum_yili, y.ulke, " +
            "(SELECT count(*)::int FROM kitap_yazar ky WHERE ky.yazar_id = y.yazar_id) " +
            "FROM yazar y WHERE (y.ad || ' ' || y.soyad) ILIKE '%' || @metin || '%' ORDER BY y.ad, y.soyad";

        var liste = new List<Yazar>();
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        {
            komut.Parameters.AddWithValue("metin", metin.Trim());
            using (var o = komut.ExecuteReader())
            {
                while (o.Read())
                {
                    liste.Add(new Yazar
                    {
                        Id = o.GetInt32(0),
                        Ad = o.GetString(1),
                        Soyad = o.GetString(2),
                        DogumYili = o.IsDBNull(3) ? "" : o.GetInt16(3).ToString(),
                        Ulke = Metin(o, 4),
                        KitapSayisi = o.GetInt32(5)
                    });
                }
            }
        }
        return liste;
    }

    // id null ise yeni yazar ekler, değilse günceller
    public static void YazarKaydet(int? id, string ad, string soyad, int? dogumYili, string ulke)
    {
        string sql = id == null
            ? "INSERT INTO yazar (ad, soyad, dogum_yili, ulke) VALUES (@ad, @soyad, @yil, @ulke)"
            : "UPDATE yazar SET ad = @ad, soyad = @soyad, dogum_yili = @yil, ulke = @ulke WHERE yazar_id = @id";

        Veritabani.Calistir(sql, komut =>
        {
            Veritabani.MetinEkle(komut, "ad", ad);
            Veritabani.MetinEkle(komut, "soyad", soyad);
            Veritabani.SayiEkle(komut, "yil", dogumYili);
            Veritabani.MetinEkle(komut, "ulke", ulke);
            if (id != null)
                komut.Parameters.AddWithValue("id", id.Value);
        });
    }

    public static void YazarSil(int id)
    {
        Veritabani.Calistir("DELETE FROM yazar WHERE yazar_id = @id", komut => komut.Parameters.AddWithValue("id", id));
    }

    private static string Metin(NpgsqlDataReader okuyucu, int sira)
    {
        return okuyucu.IsDBNull(sira) ? "" : okuyucu.GetString(sira);
    }
}
