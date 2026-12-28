using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// Yöneticinin yönetici ve görevli hesaplarını düzenlediği ekran
public class PersonelEkrani
{
    private readonly MultiColumnListView tablo;
    private readonly TextField arama, ad, soyad, eposta, telefon, sifre;
    private readonly DropdownField rol;
    private readonly Toggle aktif;
    private readonly Label formBasligi, sifreNotu, mesaj, sayi;
    private readonly Button kaydet, sil;

    private List<Personel> personeller = new List<Personel>();
    private Personel secili;   // null ise yeni personel ekleniyor

    public PersonelEkrani(VisualElement ekran, Action<string, Action> onaySor)
    {
        tablo = ekran.Q<MultiColumnListView>("tablo");
        arama = ekran.Q<TextField>("arama");
        ad = ekran.Q<TextField>("ad");
        soyad = ekran.Q<TextField>("soyad");
        eposta = ekran.Q<TextField>("eposta");
        telefon = ekran.Q<TextField>("telefon");
        sifre = ekran.Q<TextField>("sifre");
        rol = ekran.Q<DropdownField>("rol");
        aktif = ekran.Q<Toggle>("aktif");
        formBasligi = ekran.Q<Label>("form-basligi");
        sifreNotu = ekran.Q<Label>("sifre-notu");
        mesaj = ekran.Q<Label>("mesaj");
        sayi = ekran.Q<Label>("sayi");
        kaydet = ekran.Q<Button>("kaydet");
        sil = ekran.Q<Button>("sil");
        sifre.isPasswordField = true;
        rol.choices = new List<string> { "Yönetici", "Görevli" };   // sıra rol numarasıyla aynı: 1, 2

        Arayuz.TabloAyarla(tablo);
        Arayuz.SutunEkle(tablo, "Ad Soyad", 220, i => personeller[i].Ad + " " + personeller[i].Soyad);
        Arayuz.SutunEkle(tablo, "Rol", 130, i => personeller[i].RolAdi);
        Arayuz.SutunEkle(tablo, "E-posta", 340, i => personeller[i].Eposta);
        Arayuz.SutunEkle(tablo, "Telefon", 160, i => personeller[i].Telefon);
        Arayuz.SutunEkle(tablo, "Durum", 90, i => personeller[i].Aktif ? "Aktif" : "Pasif");
        tablo.selectionChanged += secim =>
        {
            var personel = secim.FirstOrDefault() as Personel;
            if (personel == null)
                return;
            Arayuz.MesajYaz(mesaj, "", true);
            FormuDoldur(personel);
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
            () => Uygula(() => PersonelIslemleri.Sil(secili.Id), "Personel silindi."));

        FormuDoldur(null);
        Listele();
    }

    private void Listele()
    {
        try
        {
            personeller = PersonelIslemleri.Ara(arama.value);
        }
        catch (Exception hata)
        {
            Arayuz.MesajYaz(mesaj, Veritabani.HataMetni(hata), false);
            return;
        }
        tablo.itemsSource = personeller;
        tablo.Rebuild();
        sayi.text = personeller.Count + " personel";
    }

    private void FormuDoldur(Personel personel)
    {
        secili = personel;
        bool yeni = personel == null;
        formBasligi.text = yeni ? "Yeni Personel" : "Personel Düzenle";
        kaydet.text = yeni ? "Ekle" : "Güncelle";
        sifreNotu.text = yeni ? "En az 6 karakter olmalı." : "Boş bırakılırsa şifre değişmez.";
        Arayuz.Goster(sil, !yeni);
        Arayuz.Goster(aktif, !yeni);

        ad.value = yeni ? "" : personel.Ad;
        soyad.value = yeni ? "" : personel.Soyad;
        eposta.value = yeni ? "" : personel.Eposta;
        telefon.value = yeni ? "" : personel.Telefon;
        sifre.value = "";
        rol.index = yeni ? 1 : personel.RolId - 1;
        aktif.value = yeni || personel.Aktif;
    }

    private void Kaydet()
    {
        if (ad.value.Trim() == "" || soyad.value.Trim() == "" || eposta.value.Trim() == "")
        {
            Arayuz.MesajYaz(mesaj, "Ad, soyad ve e-posta zorunludur.", false);
            return;
        }

        var personel = new Personel
        {
            Id = secili == null ? 0 : secili.Id,
            RolId = (short)(rol.index + 1),
            Ad = ad.value,
            Soyad = soyad.value,
            Eposta = eposta.value,
            Telefon = telefon.value,
            Aktif = aktif.value
        };

        if (secili == null)
            Uygula(() => PersonelIslemleri.Ekle(personel, sifre.value), "Personel eklendi.");
        else
            Uygula(() => PersonelIslemleri.Guncelle(personel, sifre.value), "Personel güncellendi.");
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
