using System;
using Npgsql;

// Giriş yapan personelin bilgisi
public static class Oturum
{
    public static int KullaniciId;
    public static string AdSoyad;
    public static string Rol;

    public static bool Acik { get { return KullaniciId > 0; } }
    public static bool Yonetici { get { return Rol == "Yönetici"; } }

    public static void GirisYap(string eposta, string sifre)
    {
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand("SELECT kullanici_id, ad_soyad, rol_adi FROM fn_giris_kontrol(@eposta, @sifre)", baglanti))
        {
            komut.Parameters.AddWithValue("eposta", eposta.Trim());
            komut.Parameters.AddWithValue("sifre", sifre);
            using (var okuyucu = komut.ExecuteReader())
            {
                if (!okuyucu.Read())
                    throw new Exception("E-posta veya şifre hatalı.");

                string rol = okuyucu.GetString(2);
                if (rol == "Üye")
                    throw new Exception("Bu programı yalnızca kütüphane personeli kullanabilir.");

                KullaniciId = okuyucu.GetInt32(0);
                AdSoyad = okuyucu.GetString(1);
                Rol = rol;
            }
        }
    }

    public static void CikisYap()
    {
        KullaniciId = 0;
        AdSoyad = "";
        Rol = "";
    }
}
