using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public class OduncEkrani
{
    private readonly TextField uyeNo, barkod;
    private readonly DropdownField rezervasyonKitabi;
    private readonly Label uyeAdi, uyeBilgi, mesaj;
    private readonly Button borcOde, iptal;
    private readonly VisualElement uyeKutusu;
    private readonly MultiColumnListView oduncTablosu, rezervasyonTablosu;

    private List<OduncKaydi> oduncler = new List<OduncKaydi>();
    private List<RezervasyonKaydi> rezervasyonlar = new List<RezervasyonKaydi>();
    private List<Kitap> kitaplar = new List<Kitap>();
    private Uye uye;   // kartı okutulan üye

    public OduncEkrani(VisualElement ekran)
    {
        uyeNo = ekran.Q<TextField>("uye-no");
        barkod = ekran.Q<TextField>("barkod");
        rezervasyonKitabi = ekran.Q<DropdownField>("rezervasyon-kitabi");
        uyeAdi = ekran.Q<Label>("uye-adi");
        uyeBilgi = ekran.Q<Label>("uye-bilgi");
        mesaj = ekran.Q<Label>("mesaj");
        borcOde = ekran.Q<Button>("borc-ode");
        iptal = ekran.Q<Button>("rezervasyon-iptal");
        uyeKutusu = ekran.Q("uye-kutusu");
        oduncTablosu = ekran.Q<MultiColumnListView>("oduncler");
        rezervasyonTablosu = ekran.Q<MultiColumnListView>("rezervasyonlar");

        Arayuz.TabloAyarla(oduncTablosu);
        Arayuz.SutunEkle(oduncTablosu, "Kitap", 300, i => oduncler[i].Baslik);
        Arayuz.SutunEkle(oduncTablosu, "Barkod", 120, i => oduncler[i].Barkod);
        Arayuz.SutunEkle(oduncTablosu, "Ödünç tarihi", 140, i => oduncler[i].OduncTarihi);
        Arayuz.SutunEkle(oduncTablosu, "Son teslim", 140, i => oduncler[i].SonTeslim);
        Arayuz.SutunEkle(oduncTablosu, "Gecikme", 120, i => oduncler[i].Gecikme > 0 ? oduncler[i].Gecikme + " gün" : "-");
        oduncTablosu.selectionChanged += secim =>
        {
            var kayit = secim.FirstOrDefault() as OduncKaydi;
            if (kayit != null)
                barkod.value = kayit.Barkod;
        };

        Arayuz.TabloAyarla(rezervasyonTablosu);
        Arayuz.SutunEkle(rezervasyonTablosu, "Kitap", 300, i => rezervasyonlar[i].Baslik);
        Arayuz.SutunEkle(rezervasyonTablosu, "Talep", 140, i => rezervasyonlar[i].Talep);
        Arayuz.SutunEkle(rezervasyonTablosu, "Durum", 160, i => rezervasyonlar[i].Durum);
        Arayuz.SutunEkle(rezervasyonTablosu, "Son alma", 140, i => rezervasyonlar[i].SonAlma);

        ekran.Q<Button>("uye-getir").clicked += UyeOku;
        EnterIle(uyeNo, UyeOku);
        ekran.Q<Button>("odunc-ver").clicked += OduncVer;
        ekran.Q<Button>("iade-al").clicked += IadeAl;
        ekran.Q<Button>("rezerve-et").clicked += RezerveEt;
        iptal.clicked += RezervasyonIptal;
        borcOde.clicked += () => Dene(() =>
        {
            OduncIslemleri.BorcOde(uye.Id);
            return "Ceza tahsil edildi.";
        });

        UyeyiGoster();
        try
        {
            KitaplariYenile();
        }
        catch (Exception hata)
        {
            Arayuz.MesajYaz(mesaj, Veritabani.HataMetni(hata), false);
        }
    }

    public void KartOkut(int no)
    {
        uyeNo.value = no.ToString();
        UyeOku();
    }

    public void BarkodOkut(string kod)
    {
        barkod.value = kod;
    }

    private static void EnterIle(TextField alan, Action islem)
    {
        alan.RegisterCallback<KeyDownEvent>(e =>
        {
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                islem();
        }, TrickleDown.TrickleDown);
    }

    private void UyeOku()
    {
        Dene(() =>
        {
            int no;
            Uye bulunan = int.TryParse(uyeNo.value.Trim(), out no) ? UyeIslemleri.Getir(no) : null;
            if (bulunan == null)
                throw new Exception("Bu numarada bir üye yok.");
            uye = bulunan;
            return "";
        });
    }

    private void OduncVer()
    {
        Dene(() =>
        {
            UyeGerekli();
            BarkodGerekli();
            OduncIslemleri.Ver(uye.Id, barkod.value);
            barkod.value = "";
            return "Kitap ödünç verildi.";
        });
    }

    private void IadeAl()
    {
        Dene(() =>
        {
            BarkodGerekli();
            string sonuc;
            int uyeId = OduncIslemleri.IadeAl(barkod.value, out sonuc);
            uye = UyeIslemleri.Getir(uyeId);
            uyeNo.value = uyeId.ToString();
            barkod.value = "";
            return sonuc;
        });
    }

    private void RezerveEt()
    {
        Dene(() =>
        {
            UyeGerekli();
            if (rezervasyonKitabi.index < 0)
                throw new Exception("Rezerve edilecek kitabı seçin.");
            OduncIslemleri.RezerveEt(uye.Id, kitaplar[rezervasyonKitabi.index].Id);
            return "Rezervasyon yapıldı.";
        });
    }

    private void RezervasyonIptal()
    {
        Dene(() =>
        {
            var kayit = rezervasyonTablosu.selectedItem as RezervasyonKaydi;
            if (kayit == null)
                throw new Exception("İptal edilecek rezervasyonu tablodan seçin.");
            OduncIslemleri.RezervasyonIptal(kayit.Id);
            return "Rezervasyon iptal edildi.";
        });
    }

    private void UyeGerekli()
    {
        if (uye == null)
            throw new Exception("Önce üye kartını okutun.");
    }

    private void BarkodGerekli()
    {
        if (barkod.value.Trim() == "")
            throw new Exception("Kitabın barkodunu okutun.");
    }

    // İşlemi çalıştırır, sonucu veya hatayı yazar, ekranı yeniler
    private void Dene(Func<string> islem)
    {
        try
        {
            string sonuc = islem();
            if (uye != null)
                uye = UyeIslemleri.Getir(uye.Id);
            UyeyiGoster();
            KitaplariYenile();
            Arayuz.MesajYaz(mesaj, sonuc, true);
        }
        catch (Exception hata)
        {
            Arayuz.MesajYaz(mesaj, Veritabani.HataMetni(hata), false);
        }
    }

    private void UyeyiGoster()
    {
        Arayuz.Goster(uyeKutusu, uye != null);
        if (uye != null)
        {
            uyeAdi.text = uye.Ad + " " + uye.Soyad;
            uyeBilgi.text = uye.TipAdi + (uye.Aktif ? "" : " (PASİF)") + "\nBorç: " + uye.Borc.ToString("0.00") + " TL";
            Arayuz.Goster(borcOde, uye.Borc > 0);
            oduncler = OduncIslemleri.AcikOduncler(uye.Id);
            rezervasyonlar = OduncIslemleri.Rezervasyonlar(uye.Id);
        }
        oduncTablosu.ClearSelection();
        oduncTablosu.itemsSource = oduncler;
        oduncTablosu.Rebuild();
        rezervasyonTablosu.ClearSelection();
        rezervasyonTablosu.itemsSource = rezervasyonlar;
        rezervasyonTablosu.Rebuild();
        Arayuz.Goster(iptal, rezervasyonlar.Count > 0);
    }

    private void KitaplariYenile()
    {
        kitaplar = KitapIslemleri.Ara("", null);
        rezervasyonKitabi.choices = kitaplar.Select(k => k.Baslik + " (rafta " + k.Rafta + ")").ToList();
        rezervasyonKitabi.index = -1;
    }
}
