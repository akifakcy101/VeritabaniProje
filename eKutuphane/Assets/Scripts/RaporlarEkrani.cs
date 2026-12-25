using System;
using System.Collections.Generic;
using Npgsql;
using UnityEngine.UIElements;

public class RaporlarEkrani
{
    private class Rapor
    {
        public string Ad;
        public string Sql;
    }

    private readonly DropdownField secim;
    private readonly MultiColumnListView tablo;
    private readonly Label mesaj;
    private readonly List<Rapor> raporlar = new List<Rapor>();
    private List<string[]> satirlar = new List<string[]>();

    public RaporlarEkrani(VisualElement ekran)
    {
        secim = ekran.Q<DropdownField>("rapor");
        tablo = ekran.Q<MultiColumnListView>("tablo");
        mesaj = ekran.Q<Label>("mesaj");
        Arayuz.TabloAyarla(tablo);

        // Sütun adları sorgudan geldiği için tabloya olduğu gibi yazılır
        RaporEkle("Ödünçteki kitaplar",
            "SELECT uye AS \"Üye\", baslik AS \"Kitap\", to_char(odunc_tarihi, 'DD.MM.YYYY') AS \"Ödünç tarihi\", " +
            "to_char(son_teslim_tarihi, 'DD.MM.YYYY') AS \"Son teslim\", gecikme_gun::text AS \"Gecikme (gün)\" " +
            "FROM v_aktif_odunc ORDER BY son_teslim_tarihi");
        RaporEkle("En çok ödünç alınan kitaplar",
            "SELECT baslik AS \"Kitap\", odunc_sayisi::text AS \"Ödünç sayısı\" FROM fn_en_cok_odunc(10)");
        RaporEkle("Kategori istatistiği",
            "SELECT kategori AS \"Kategori\", kitap_sayisi::text AS \"Kitap sayısı\", odunc_sayisi::text AS \"Ödünç sayısı\" " +
            "FROM v_kategori_istatistik ORDER BY odunc_sayisi DESC, kategori");

        if (Oturum.Yonetici)
        {
            RaporEkle("İşlem günlüğü (trigger ile yazılır)",
                "SELECT to_char(l.zaman, 'DD.MM.YYYY HH24:MI:SS') AS \"Zaman\", COALESCE(k.ad || ' ' || k.soyad, '-') AS \"Yapan\", " +
                "l.tablo_adi AS \"Tablo\", l.islem AS \"İşlem\", l.kayit_id AS \"Kayıt no\", " +
                "COALESCE(l.yeni_veri ->> 'baslik', l.eski_veri ->> 'baslik', " +
                "concat_ws(' ', COALESCE(l.yeni_veri, l.eski_veri) ->> 'ad', COALESCE(l.yeni_veri, l.eski_veri) ->> 'soyad')) AS \"Kayıt\" " +
                "FROM islem_log l LEFT JOIN kullanici k ON k.kullanici_id = l.kullanici_id ORDER BY l.log_id DESC LIMIT 200");
        }

        secim.choices = raporlar.ConvertAll(r => r.Ad);
        secim.index = 0;
        secim.RegisterValueChangedCallback(e => Goster());
        ekran.Q<Button>("yenile").clicked += Goster;
        Goster();
    }

    private void RaporEkle(string ad, string sql)
    {
        raporlar.Add(new Rapor { Ad = ad, Sql = sql });
    }

    private void Goster()
    {
        try
        {
            var yeniSatirlar = new List<string[]>();
            string[] basliklar;
            using (var baglanti = Veritabani.BaglantiAc())
            using (var komut = new NpgsqlCommand(raporlar[secim.index].Sql, baglanti))
            using (var o = komut.ExecuteReader())
            {
                basliklar = new string[o.FieldCount];
                for (int i = 0; i < basliklar.Length; i++)
                    basliklar[i] = o.GetName(i);

                while (o.Read())
                {
                    var satir = new string[o.FieldCount];
                    for (int i = 0; i < satir.Length; i++)
                        satir[i] = o.IsDBNull(i) ? "" : o.GetString(i);
                    yeniSatirlar.Add(satir);
                }
            }

            tablo.itemsSource = null;
            tablo.columns.Clear();
            satirlar = yeniSatirlar;
            for (int i = 0; i < basliklar.Length; i++)
            {
                int sutun = i;
                Arayuz.SutunEkle(tablo, basliklar[i], 180, satir => satirlar[satir][sutun]);
            }
            tablo.itemsSource = satirlar;
            tablo.Rebuild();
            Arayuz.MesajYaz(mesaj, satirlar.Count + " kayıt", true);
        }
        catch (Exception hata)
        {
            Arayuz.MesajYaz(mesaj, Veritabani.HataMetni(hata), false);
        }
    }
}
