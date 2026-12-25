using System;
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
