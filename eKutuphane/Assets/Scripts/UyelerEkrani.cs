using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

public class UyelerEkrani
{
    private readonly Action<string, Action> onaySor;
    private readonly MultiColumnListView tablo;
    private readonly TextField arama, ad, soyad, eposta, telefon, okulNo, sifre;
    private readonly DropdownField tip;
    private readonly Toggle aktif;
    private readonly Label formBasligi, mesaj, sayi;
    private readonly Button kaydet, sil;

    private List<Uye> uyeler = new List<Uye>();
    private List<UyeTipi> tipler = new List<UyeTipi>();
    private Uye secili;   // null ise yeni üye ekleniyor

    public UyelerEkrani(VisualElement ekran, Action<string, Action> onaySor)
    {
        this.onaySor = onaySor;
        tablo = ekran.Q<MultiColumnListView>("tablo");
        arama = ekran.Q<TextField>("arama");
        ad = ekran.Q<TextField>("ad");
        soyad = ekran.Q<TextField>("soyad");
        eposta = ekran.Q<TextField>("eposta");
        telefon = ekran.Q<TextField>("telefon");
        okulNo = ekran.Q<TextField>("okul-no");
        sifre = ekran.Q<TextField>("sifre");
        tip = ekran.Q<DropdownField>("tip");
        aktif = ekran.Q<Toggle>("aktif");
        formBasligi = ekran.Q<Label>("form-basligi");
        mesaj = ekran.Q<Label>("mesaj");
        sayi = ekran.Q<Label>("sayi");
        kaydet = ekran.Q<Button>("kaydet");
        sil = ekran.Q<Button>("sil");
        sifre.isPasswordField = true;

        Arayuz.TabloAyarla(tablo);
        Arayuz.SutunEkle(tablo, "No", 50, i => uyeler[i].Id.ToString());
        Arayuz.SutunEkle(tablo, "Ad Soyad", 170, i => uyeler[i].Ad + " " + uyeler[i].Soyad);
        Arayuz.SutunEkle(tablo, "E-posta", 260, i => uyeler[i].Eposta);
        Arayuz.SutunEkle(tablo, "Üye tipi", 150, i => uyeler[i].TipAdi);
        Arayuz.SutunEkle(tablo, "Okul no", 145, i => uyeler[i].OkulNo);
        Arayuz.SutunEkle(tablo, "Ödünç", 85, i => uyeler[i].AcikOdunc.ToString());
        Arayuz.SutunEkle(tablo, "Borç (TL)", 110, i => uyeler[i].Borc.ToString("0.00"));
        Arayuz.SutunEkle(tablo, "Durum", 85, i => uyeler[i].Aktif ? "Aktif" : "Pasif");
        tablo.selectionChanged += secim => Sec(secim.FirstOrDefault() as Uye);

        arama.RegisterValueChangedCallback(e => Listele());
        ekran.Q<Button>("yeni").clicked += YeniUye;
        kaydet.clicked += Kaydet;
        sil.clicked += () => this.onaySor(secili.Ad + " " + secili.Soyad + " silinsin mi?", Sil);

        try
        {
            tipler = UyeIslemleri.TipleriGetir();
            tip.choices = tipler.Select(t => t.Ad).ToList();
        }
        catch (Exception hata)
        {
            MesajYaz(Veritabani.HataMetni(hata), false);
        }
        FormuDoldur(null);
        Listele();
    }

    // Okutulan kimlikteki bilgileri yeni üye formuna yazar, şifre elle girilir
    public void KimlikDoldur(Uye kimlik)
    {
        YeniUye();
        ad.value = kimlik.Ad;
        soyad.value = kimlik.Soyad;
        eposta.value = kimlik.Eposta;
        telefon.value = kimlik.Telefon;
        okulNo.value = kimlik.OkulNo;
        MesajYaz("Kimlik okundu, üye tipini seçip şifre girin.", true);
    }

    private void Listele()
    {
        try
        {
            uyeler = UyeIslemleri.Ara(arama.value);
        }
        catch (Exception hata)
        {
            MesajYaz(Veritabani.HataMetni(hata), false);
            return;
        }
        tablo.itemsSource = uyeler;
        tablo.Rebuild();
        sayi.text = uyeler.Count + " üye";
    }

    private void Sec(Uye uye)
    {
        if (uye == null)
            return;
        MesajYaz("", true);
        FormuDoldur(uye);
    }

    private void YeniUye()
    {
        tablo.ClearSelection();
        MesajYaz("", true);
        FormuDoldur(null);
        ad.Focus();
    }

    private void FormuDoldur(Uye uye)
    {
        secili = uye;
        bool yeni = uye == null;
        formBasligi.text = yeni ? "Yeni Üye" : "Üye Düzenle";
        kaydet.text = yeni ? "Ekle" : "Güncelle";
        sil.style.display = yeni ? DisplayStyle.None : DisplayStyle.Flex;
        aktif.style.display = yeni ? DisplayStyle.None : DisplayStyle.Flex;
        sifre.style.display = yeni ? DisplayStyle.Flex : DisplayStyle.None;

        ad.value = yeni ? "" : uye.Ad;
        soyad.value = yeni ? "" : uye.Soyad;
        eposta.value = yeni ? "" : uye.Eposta;
        telefon.value = yeni ? "" : uye.Telefon;
        okulNo.value = yeni ? "" : uye.OkulNo;
        sifre.value = "";
        aktif.value = yeni || uye.Aktif;
        tip.index = yeni ? 0 : tipler.FindIndex(t => t.Id == uye.TipId);
    }

    private void Kaydet()
    {
        if (ad.value.Trim() == "" || soyad.value.Trim() == "" || eposta.value.Trim() == "")
        {
            MesajYaz("Ad, soyad ve e-posta zorunludur.", false);
            return;
        }
        if (tip.index < 0 || tip.index >= tipler.Count)
        {
            MesajYaz("Üye tipi seçin.", false);
            return;
        }

        var uye = new Uye
        {
            Id = secili == null ? 0 : secili.Id,
            Ad = ad.value,
            Soyad = soyad.value,
            Eposta = eposta.value,
            Telefon = telefon.value,
            OkulNo = okulNo.value,
            TipId = tipler[tip.index].Id,
            Aktif = aktif.value
        };

        if (secili == null)
            Uygula(() => UyeIslemleri.Ekle(uye, sifre.value), "Üye eklendi.");
        else
            Uygula(() => UyeIslemleri.Guncelle(uye), "Üye güncellendi.");
    }

    private void Sil()
    {
        int id = secili.Id;
        Uygula(() => UyeIslemleri.Sil(id), "Üye silindi.");
    }

    private void Uygula(Action islem, string basariMesaji)
    {
        try
        {
            islem();
        }
        catch (Exception hata)
        {
            MesajYaz(Veritabani.HataMetni(hata), false);
            return;
        }
        tablo.ClearSelection();
        FormuDoldur(null);
        Listele();
        MesajYaz(basariMesaji, true);
    }

    private void MesajYaz(string metin, bool basarili)
    {
        Arayuz.MesajYaz(mesaj, metin, basarili);
    }
}
