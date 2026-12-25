using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

public class YazarlarEkrani
{
    private readonly MultiColumnListView tablo;
    private readonly TextField arama, ad, soyad, dogumYili, ulke;
    private readonly Label formBasligi, mesaj, sayi;
    private readonly Button kaydet, sil;

    private List<Yazar> yazarlar = new List<Yazar>();
    private Yazar secili;   // null ise yeni yazar ekleniyor

    public YazarlarEkrani(VisualElement ekran, Action<string, Action> onaySor)
    {
        tablo = ekran.Q<MultiColumnListView>("tablo");
        arama = ekran.Q<TextField>("arama");
        ad = ekran.Q<TextField>("ad");
        soyad = ekran.Q<TextField>("soyad");
        dogumYili = ekran.Q<TextField>("dogum-yili");
        ulke = ekran.Q<TextField>("ulke");
        formBasligi = ekran.Q<Label>("form-basligi");
        mesaj = ekran.Q<Label>("mesaj");
        sayi = ekran.Q<Label>("sayi");
        kaydet = ekran.Q<Button>("kaydet");
        sil = ekran.Q<Button>("sil");

        Arayuz.TabloAyarla(tablo);
        Arayuz.SutunEkle(tablo, "Ad", 200, i => yazarlar[i].Ad);
        Arayuz.SutunEkle(tablo, "Soyad", 200, i => yazarlar[i].Soyad);
        Arayuz.SutunEkle(tablo, "Doğum yılı", 120, i => yazarlar[i].DogumYili);
        Arayuz.SutunEkle(tablo, "Ülke", 200, i => yazarlar[i].Ulke);
        Arayuz.SutunEkle(tablo, "Kitap sayısı", 120, i => yazarlar[i].KitapSayisi.ToString());
        tablo.selectionChanged += secim =>
        {
            var yazar = secim.FirstOrDefault() as Yazar;
            if (yazar == null)
                return;
            Arayuz.MesajYaz(mesaj, "", true);
            FormuDoldur(yazar);
        };

        arama.RegisterValueChangedCallback(e => Listele());
        ekran.Q<Button>("yeni").clicked += () =>
        {
            tablo.ClearSelection();
            Arayuz.MesajYaz(mesaj, "", true);
            FormuDoldur(null);
            ad.Focus();
        };
        kaydet.clicked += Kaydet;
        sil.clicked += () => onaySor(secili.Ad + " " + secili.Soyad + " silinsin mi?",
            () => Uygula(() => KitapIslemleri.YazarSil(secili.Id), "Yazar silindi."));

        FormuDoldur(null);
        Listele();
    }

    private void Listele()
    {
        try
        {
            yazarlar = KitapIslemleri.YazarAra(arama.value);
        }
        catch (Exception hata)
        {
            Arayuz.MesajYaz(mesaj, Veritabani.HataMetni(hata), false);
            return;
        }
        tablo.itemsSource = yazarlar;
        tablo.Rebuild();
        sayi.text = yazarlar.Count + " yazar";
    }

    private void FormuDoldur(Yazar yazar)
    {
        secili = yazar;
        bool yeni = yazar == null;
        formBasligi.text = yeni ? "Yeni Yazar" : "Yazar Düzenle";
        kaydet.text = yeni ? "Ekle" : "Güncelle";
        Arayuz.Goster(sil, !yeni);

        ad.value = yeni ? "" : yazar.Ad;
        soyad.value = yeni ? "" : yazar.Soyad;
        dogumYili.value = yeni ? "" : yazar.DogumYili;
        ulke.value = yeni ? "" : yazar.Ulke;
    }

    private void Kaydet()
    {
        Uygula(() =>
        {
            if (ad.value.Trim() == "" || soyad.value.Trim() == "")
                throw new Exception("Ad ve soyad zorunludur.");
            int? id = secili == null ? (int?)null : secili.Id;
            KitapIslemleri.YazarKaydet(id, ad.value, soyad.value, Arayuz.SayiOku(dogumYili), ulke.value);
        }, secili == null ? "Yazar eklendi." : "Yazar güncellendi.");
    }

    private void Uygula(Action islem, string basariMesaji)
    {
        try
        {
            islem();
        }
        catch (Exception hata)
        {
            Arayuz.MesajYaz(mesaj, Veritabani.HataMetni(hata), false);
            return;
        }
        tablo.ClearSelection();
        FormuDoldur(null);
        Listele();
        Arayuz.MesajYaz(mesaj, basariMesaji, true);
    }
}
