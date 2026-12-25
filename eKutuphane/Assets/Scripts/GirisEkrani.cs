using System;
using UnityEngine;
using UnityEngine.UIElements;

public class GirisEkrani
{
    private readonly VisualElement ekran;
    private readonly Action girisYapildi;
    private readonly TextField eposta;
    private readonly TextField sifre;
    private readonly Label mesaj;
    private readonly VisualElement ayarPaneli;

    public GirisEkrani(VisualElement ekran, Action girisYapildi)
    {
        this.ekran = ekran;
        this.girisYapildi = girisYapildi;

        eposta = ekran.Q<TextField>("eposta");
        sifre = ekran.Q<TextField>("sifre");
        mesaj = ekran.Q<Label>("mesaj");
        ayarPaneli = ekran.Q("ayar-paneli");
        sifre.isPasswordField = true;
        ekran.Q<TextField>("ayar-sifre").isPasswordField = true;

        ekran.Q<Button>("giris").clicked += GirisYap;
        sifre.RegisterCallback<KeyDownEvent>(e =>
        {
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                GirisYap();
        }, TrickleDown.TrickleDown);

        ekran.Q<Button>("ayar-ac").clicked += () => AyarGoster(ayarPaneli.style.display == DisplayStyle.None);
        ekran.Q<Button>("ayar-kaydet").clicked += AyarKaydet;

        AyarlariDoldur();
        // İlk açılışta şifre girilmemişse ayarlar açık gelsin
        AyarGoster(Veritabani.Ayar.sifre == "");
    }

    private void GirisYap()
    {
        mesaj.text = "";
        try
        {
            Oturum.GirisYap(eposta.value, sifre.value);
        }
        catch (Exception hata)
        {
            MesajYaz(Veritabani.HataMetni(hata), false);
            return;
        }
        girisYapildi();
    }

    private void AyarGoster(bool acik)
    {
        ayarPaneli.style.display = acik ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void AyarlariDoldur()
    {
        var ayar = Veritabani.Ayar;
        ekran.Q<TextField>("ayar-sunucu").value = ayar.sunucu;
        ekran.Q<TextField>("ayar-port").value = ayar.port.ToString();
        ekran.Q<TextField>("ayar-veritabani").value = ayar.veritabani;
        ekran.Q<TextField>("ayar-kullanici").value = ayar.kullanici;
        ekran.Q<TextField>("ayar-sifre").value = ayar.sifre;
    }

    private void AyarKaydet()
    {
        int port;
        if (!int.TryParse(ekran.Q<TextField>("ayar-port").value, out port))
        {
            MesajYaz("Port bir sayı olmalı.", false);
            return;
        }

        var ayar = Veritabani.Ayar;
        ayar.sunucu = ekran.Q<TextField>("ayar-sunucu").value.Trim();
        ayar.port = port;
        ayar.veritabani = ekran.Q<TextField>("ayar-veritabani").value.Trim();
        ayar.kullanici = ekran.Q<TextField>("ayar-kullanici").value.Trim();
        ayar.sifre = ekran.Q<TextField>("ayar-sifre").value;

        try
        {
            using (Veritabani.BaglantiAc()) { }
            Veritabani.AyarKaydet();
            MesajYaz("Bağlantı başarılı, ayarlar kaydedildi.", true);
            AyarGoster(false);
        }
        catch (Exception hata)
        {
            MesajYaz(Veritabani.HataMetni(hata), false);
        }
    }

    private void MesajYaz(string metin, bool basarili)
    {
        mesaj.text = metin;
        mesaj.EnableInClassList("mesaj-tamam", basarili);
        mesaj.EnableInClassList("mesaj-hata", !basarili);
    }
}
