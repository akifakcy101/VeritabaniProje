using System;
using System.IO;
using Npgsql;
using NpgsqlTypes;
using UnityEngine;

[Serializable]
public class BaglantiAyari
{
    public string sunucu = "localhost";
    public int port = 5432;
    public string veritabani = "ekutuphane";
    public string kullanici = "postgres";
    public string sifre = "";
}

// Veritabanı bağlantısı ve ortak sorgu işlemleri
public static class Veritabani
{
    public static BaglantiAyari Ayar = new BaglantiAyari();

    // Procedure ve trigger'lardan gelen mesajlar bu olayla ekrana gönderilir
    public static event Action<string> MesajGeldi;

    // Kayıt değiştiren bir işlem başarıyla bitince çalışır
    public static event Action IslemYapildi;

    // Ayar dosyası proje klasöründe değil, bu yüzden şifre GitHub'a gitmez
    private static string AyarDosyasi
    {
        get { return Path.Combine(Application.persistentDataPath, "baglanti.json"); }
    }

    public static void AyarOku()
    {
        if (File.Exists(AyarDosyasi))
            Ayar = JsonUtility.FromJson<BaglantiAyari>(File.ReadAllText(AyarDosyasi));
    }

    public static void AyarKaydet()
    {
        File.WriteAllText(AyarDosyasi, JsonUtility.ToJson(Ayar, true));
    }

    public static NpgsqlConnection BaglantiAc()
    {
        var metin = new NpgsqlConnectionStringBuilder
        {
            Host = Ayar.sunucu,
            Port = Ayar.port,
            Database = Ayar.veritabani,
            Username = Ayar.kullanici,
            Password = Ayar.sifre,
            Timeout = 5,
            Timezone = "Europe/Istanbul"
        };

        var baglanti = new NpgsqlConnection(metin.ConnectionString);
        baglanti.Notice += (s, e) => MesajGonder(e.Notice.MessageText);
        try
        {
            baglanti.Open();

            // İşlem günlüğü trigger'ı, işlemi yapan kişiyi bu ayardan okur
            using (var komut = new NpgsqlCommand("SELECT set_config('app.kullanici_id', @id, false)", baglanti))
            {
                komut.Parameters.AddWithValue("id", Oturum.Acik ? Oturum.KullaniciId.ToString() : "");
                komut.ExecuteNonQuery();
            }
            return baglanti;
        }
        catch
        {
            baglanti.Dispose();
            throw;
        }
    }

    // Procedure çağırmak için: Calistir("CALL sp_uye_sil(@id)", k => k.Parameters.AddWithValue("id", 5));
    public static void Calistir(string sql, Action<NpgsqlCommand> parametreler)
    {
        using (var baglanti = BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        {
            parametreler(komut);
            try
            {
                komut.ExecuteNonQuery();
            }
            catch (PostgresException hata)
            {
                MesajGonder("REDDEDİLDİ: " + HataMetni(hata));
                throw;
            }
        }
        if (IslemYapildi != null)
            IslemYapildi();
    }

    // Sorgunun ilk satırını metin olarak döndürür, sonuç yoksa null
    public static string[] IlkSatir(string sql)
    {
        using (var baglanti = BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        using (var o = komut.ExecuteReader())
        {
            if (!o.Read())
                return null;
            var satir = new string[o.FieldCount];
            for (int i = 0; i < satir.Length; i++)
                satir[i] = Convert.ToString(o.GetValue(i));
            return satir;
        }
    }

    // Bütün kayıtları silip örnek verileri baştan yükler (senaryo modu için)
    public static void OrnekVerileriYukle()
    {
        const string temizle =
            "TRUNCATE islem_log, ceza, rezervasyon, odunc, kopya, kitap_yazar, kitap, yazar, kategori, " +
            "yayinevi, uye, kullanici, uye_tipi, rol RESTART IDENTITY CASCADE;\n";
        using (var baglanti = BaglantiAc())
        using (var komut = new NpgsqlCommand(temizle + Resources.Load<TextAsset>("ornek_veriler").text, baglanti))
            komut.ExecuteNonQuery();
    }

    // Boş metinler veritabanına NULL olarak gider
    public static void MetinEkle(NpgsqlCommand komut, string ad, string deger)
    {
        object veri = string.IsNullOrWhiteSpace(deger) ? (object)DBNull.Value : deger.Trim();
        komut.Parameters.AddWithValue(ad, NpgsqlDbType.Text, veri);
    }

    public static void SayiEkle(NpgsqlCommand komut, string ad, int? deger)
    {
        komut.Parameters.AddWithValue(ad, NpgsqlDbType.Integer, deger.HasValue ? (object)deger.Value : DBNull.Value);
    }

    // Tek değer döndüren sorgular için
    public static string TekDeger(string sql, Action<NpgsqlCommand> parametreler)
    {
        using (var baglanti = BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        {
            parametreler(komut);
            return Convert.ToString(komut.ExecuteScalar());
        }
    }

    // Hataları kullanıcının anlayacağı bir cümleye çevirir
    public static string HataMetni(Exception hata)
    {
        var pg = hata as PostgresException;
        if (pg == null)
            return hata is NpgsqlException ? "Veritabanına bağlanılamadı: " + hata.Message : hata.Message;

        switch (pg.SqlState)
        {
            case "P0001": return pg.MessageText;
            case "23505":
                if (pg.ConstraintName == "kullanici_eposta_key") return "Bu e-posta adresi zaten kayıtlı.";
                if (pg.ConstraintName == "uye_okul_no_key") return "Bu okul numarası zaten kayıtlı.";
                if (pg.ConstraintName == "kitap_isbn_key") return "Bu ISBN zaten kayıtlı.";
                return "Bu kayıt zaten var.";
            case "23514":
                if (pg.ConstraintName == "kullanici_eposta_check") return "E-posta adresi geçerli değil.";
                if (pg.ConstraintName == "kullanici_telefon_check") return "Telefon 10-15 haneli olmalı ve yalnızca rakam içermeli.";
                if (pg.ConstraintName == "kitap_isbn_check") return "ISBN 10 veya 13 rakam olmalı.";
                if (pg.ConstraintName == "kitap_yayin_yili_check") return "Yayın yılı geçerli değil.";
                return "Girilen değerlerden biri geçerli değil.";
            case "23502": return "Zorunlu alanlardan biri boş.";
            case "23503":
            case "23001":
                if (pg.ConstraintName == "kitap_yazar_yazar_id_fkey") return "Yazarın kayıtlı kitabı var, silinemez.";
                return "Bu kayda bağlı başka kayıtlar var, silinemez.";
            case "22001": return "Alanlardan birine çok uzun metin girildi.";
            case "28P01": return "PostgreSQL şifresi yanlış. Bağlantı ayarlarını kontrol edin.";
            case "3D000": return "Veritabanı bulunamadı. Bağlantı ayarlarını kontrol edin.";
            case "42883": return "Procedure veya fonksiyon bulunamadı. SQL dosyalarını yeniden çalıştırın.";
            default: return pg.MessageText;
        }
    }

    private static void MesajGonder(string metin)
    {
        if (MesajGeldi != null)
            MesajGeldi(metin);
    }
}
