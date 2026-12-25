using System;
using System.Collections.Generic;
using Npgsql;
using UnityEngine.UIElements;

// Ekranların ortak kullandığı küçük arayüz işlemleri
public static class Arayuz
{
    public static void TabloAyarla(MultiColumnListView tablo)
    {
        tablo.fixedItemHeight = 36;
        tablo.selectionType = SelectionType.Single;
        tablo.columns.stretchMode = Columns.StretchMode.GrowAndFill;
        tablo.makeNoneElement = () => new Label("Kayıt yok");
    }

    // deger: satır numarasını alıp hücrede yazacak metni döndürür
    public static void SutunEkle(MultiColumnListView tablo, string baslik, float genislik, Func<int, string> deger)
    {
        tablo.columns.Add(new Column
        {
            name = baslik,
            title = baslik,
            width = genislik,
            stretchable = genislik >= 200,   // geniş sütunlar boş alanı doldurur
            makeCell = () =>
            {
                var hucre = new Label();
                hucre.AddToClassList("hucre");
                return hucre;
            },
            bindCell = (eleman, sira) => ((Label)eleman).text = deger(sira)
        });
    }

    // Sorgunun sonucunu tabloya yazar, sütun adları sorgudan gelir. Kayıt sayısını döndürür.
    public static int SorguGoster(MultiColumnListView tablo, string sql)
    {
        var satirlar = new List<string[]>();
        string[] basliklar;
        using (var baglanti = Veritabani.BaglantiAc())
        using (var komut = new NpgsqlCommand(sql, baglanti))
        using (var o = komut.ExecuteReader())
        {
            basliklar = new string[o.FieldCount];
            for (int i = 0; i < basliklar.Length; i++)
                basliklar[i] = o.GetName(i);

            while (o.Read())
            {
                var satir = new string[o.FieldCount];
                for (int i = 0; i < satir.Length; i++)
                    satir[i] = DegerMetni(o.GetValue(i));
                satirlar.Add(satir);
            }
        }

        // Çok sütunlu tablolar sıkışmasın, yana kaydırılsın
        bool genis = basliklar.Length > 7;
        tablo.itemsSource = null;
        tablo.columns.Clear();
        tablo.horizontalScrollingEnabled = genis;
        for (int i = 0; i < basliklar.Length; i++)
        {
            int sutun = i;
            SutunEkle(tablo, basliklar[i], genis ? 180 : 200, satir => satirlar[satir][sutun]);
        }
        tablo.itemsSource = satirlar;
        tablo.Rebuild();
        return satirlar.Count;
    }

    private static string DegerMetni(object deger)
    {
        if (deger is DateTime)
        {
            var tarih = (DateTime)deger;
            return tarih.ToString(tarih.TimeOfDay == TimeSpan.Zero ? "dd.MM.yyyy" : "dd.MM.yyyy HH:mm");
        }
        if (deger is bool)
            return (bool)deger ? "evet" : "hayır";
        return Convert.ToString(deger);
    }

    public static void MesajYaz(Label mesaj, string metin, bool basarili)
    {
        mesaj.text = metin;
        mesaj.EnableInClassList("mesaj-tamam", basarili);
        mesaj.EnableInClassList("mesaj-hata", !basarili);
    }

    public static void Goster(VisualElement eleman, bool goster)
    {
        eleman.style.display = goster ? DisplayStyle.Flex : DisplayStyle.None;
    }

    // Boş metin null olur, sayı değilse hata verir
    public static int? SayiOku(TextField alan)
    {
        string metin = alan.value.Trim();
        if (metin == "")
            return null;
        int sayi;
        if (!int.TryParse(metin, out sayi) || sayi < 0 || sayi > 30000)
            throw new Exception(alan.label + " geçerli bir sayı olmalı.");
        return sayi;
    }
}
