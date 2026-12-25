using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Kütüphanecinin masası: ziyaretçiler gelir, kart ve kitaplar burada okutulur
public class MasaEkrani
{
    private enum Mod { Senaryo, Normal, Serbest }

    private readonly VisualElement ekran;
    private readonly Program program;
    private readonly VisualElement ziyaretciResmi, okuyucu, kart, kitap, balon, baslangic, modlar, sifirlaOnay;
    private readonly Label balonAd, balonMetin, kartAd, kartBilgi1, kartBilgi2, kitapAdi, ipucu, modYazisi, baslangicMesaji;
    private readonly Button gonder;

    private Mod mod = Mod.Serbest;
    private Queue<Ziyaretci> sira = new Queue<Ziyaretci>();
    private Ziyaretci ziyaretci;
    private int istekSirasi;
    private bool gidiyor;
    private bool masadayiz = true;
    private int tur;   // eski zamanlayıcılar yeni ziyaretçiyi etkilemesin diye

    public MasaEkrani(VisualElement alan, Program program, Action programiAc)
    {
        this.program = program;
        ekran = Resources.Load<VisualTreeAsset>("Arayuz/Masa").Instantiate();
        ekran.style.flexGrow = 1;
        alan.Add(ekran);

        ziyaretciResmi = ekran.Q("ziyaretci");
        okuyucu = ekran.Q("okuyucu");
        kart = ekran.Q("kart");
        kitap = ekran.Q("kitap");
        balon = ekran.Q("balon");
        baslangic = ekran.Q("baslangic");
        modlar = ekran.Q("modlar");
        sifirlaOnay = ekran.Q("sifirla-onay");
        balonAd = ekran.Q<Label>("balon-ad");
        balonMetin = ekran.Q<Label>("balon-metin");
        kartAd = ekran.Q<Label>("kart-ad");
        kartBilgi1 = ekran.Q<Label>("kart-bilgi1");
        kartBilgi2 = ekran.Q<Label>("kart-bilgi2");
        kitapAdi = ekran.Q<Label>("kitap-adi");
        ipucu = ekran.Q<Label>("ipucu");
        modYazisi = ekran.Q<Label>("mod");
        baslangicMesaji = ekran.Q<Label>("baslangic-mesaj");
        gonder = ekran.Q<Button>("gonder");

        ResimKoy(ekran.Q("arkaplan"), "arkaplan");
        ResimKoy(ekran.Q("masa"), "masa");
        ResimKoy(ekran.Q("bilgisayar"), "bilgisayar");
        ResimKoy(okuyucu, "kart_okuyucu_bos");
        ResimKoy(kitap, "kitap");

        ekran.Q("bilgisayar").RegisterCallback<ClickEvent>(e =>
        {
            masadayiz = false;
            programiAc();
        });
        kart.RegisterCallback<ClickEvent>(e => KartOkut());
        kitap.RegisterCallback<ClickEvent>(e => KitapOkut());
        gonder.clicked += () => Ugurla("Peki, iyi günler.");
        ekran.Q<Button>("menu").clicked += MenuyuAc;

        ekran.Q<Button>("senaryo").clicked += () => OnayGoster(true);
        ekran.Q<Button>("sifirla-hayir").clicked += () => OnayGoster(false);
        ekran.Q<Button>("sifirla-evet").clicked += SenaryoyuBaslat;
        ekran.Q<Button>("normal").clicked += () => Baslat(Mod.Normal);
        ekran.Q<Button>("serbest").clicked += () => Baslat(Mod.Serbest);
        ekran.Q<Button>("kapat").clicked += Application.Quit;

        MasayiTopla();
        MenuyuAc();
    }

    private static void ResimKoy(VisualElement eleman, string ad)
    {
        eleman.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("Cizimler/" + ad));
    }

    private void MenuyuAc()
    {
        baslangicMesaji.text = "";
        OnayGoster(false);
        Arayuz.Goster(baslangic, true);
    }

    private void OnayGoster(bool goster)
    {
        Arayuz.Goster(modlar, !goster);
        Arayuz.Goster(sifirlaOnay, goster);
    }

    private void SenaryoyuBaslat()
    {
        try
        {
            Veritabani.OrnekVerileriYukle();
        }
        catch (Exception hata)
        {
            OnayGoster(false);
            Arayuz.MesajYaz(baslangicMesaji, Veritabani.HataMetni(hata) + " Ziyaretçisiz modda bilgisayarı açıp bağlantı ayarlarını yapın.", false);
            return;
        }
        Baslat(Mod.Senaryo);
    }

    private void Baslat(Mod yeniMod)
    {
        mod = yeniMod;
        tur++;
        ziyaretci = null;
        gidiyor = false;
        sira = mod == Mod.Senaryo ? new Queue<Ziyaretci>(ZiyaretciUretici.Senaryo()) : new Queue<Ziyaretci>();
        modYazisi.text = mod == Mod.Senaryo ? "Senaryo Modu" : mod == Mod.Normal ? "Normal Mod" : "Ziyaretçisiz";
        ziyaretciResmi.AddToClassList("ziyaretci-disarida");
        MasayiTopla();
        Arayuz.Goster(baslangic, false);
        ipucu.text = Oturum.Acik ? "Bilgisayara tıklayıp programı açın." : "Bilgisayara tıklayıp giriş yapın.";
        Sonra(900, SiradakiGelsin);
    }

    private void SiradakiGelsin()
    {
        if (mod == Mod.Serbest)
            return;
        try
        {
            if (mod == Mod.Normal)
                ziyaretci = ZiyaretciUretici.Rastgele();
            else
                ziyaretci = sira.Count > 0 ? sira.Dequeue() : null;
        }
        catch (Exception hata)
        {
            ipucu.text = Veritabani.HataMetni(hata);
            return;
        }

        if (ziyaretci == null)
        {
            ipucu.text = "Senaryo bitti. Yönetici girişiyle kitap, yazar ve işlem günlüğü gösterilebilir.";
            return;
        }

        gidiyor = false;
        istekSirasi = 0;
        program.YeniZiyaretci();
        ResimKoy(ziyaretciResmi, ziyaretci.Resim);
        ziyaretciResmi.RemoveFromClassList("ziyaretci-disarida");
        Sonra(600, IstegiGoster);
    }

    private void IstegiGoster()
    {
        var istek = ziyaretci.Istekler[istekSirasi];
        balonAd.text = ziyaretci.AdSoyad;
        balonMetin.text = istek.Metin;
        Arayuz.Goster(balon, true);
        Arayuz.Goster(gonder, true);

        Arayuz.Goster(kart, istek.Kart != "");
        if (istek.Kart == "uye")
        {
            ResimKoy(kart, "uye_kartı");
            kartAd.text = ziyaretci.AdSoyad;
            kartBilgi1.text = "Üye no: " + ziyaretci.UyeNo;
            kartBilgi2.text = "";
        }
        else if (istek.Kart == "kimlik")
        {
            ResimKoy(kart, "kimlik");
            kartAd.text = ziyaretci.AdSoyad;
            kartBilgi1.text = "No: " + ziyaretci.Kimlik.OkulNo;
            kartBilgi2.text = "Tel: " + ziyaretci.Kimlik.Telefon;
        }

        Arayuz.Goster(kitap, istek.Barkod != "");
        kitapAdi.text = istek.KitapAdi;
        ipucu.text = istek.Barkod != "" ? "Okutmak için karta ve kitaba tıklayın." : "Okutmak için karta tıklayın.";
        program.IstekYaz(ziyaretci.AdSoyad + ": " + istek.Metin);
    }

    private void KartOkut()
    {
        if (ziyaretci == null || gidiyor)
            return;
        if (ziyaretci.Istekler[istekSirasi].Kart == "kimlik")
            program.KimlikOkut(ziyaretci.Kimlik);
        else
            program.KartOkut(ziyaretci.UyeNo);
        Okundu("Kart okundu: " + ziyaretci.AdSoyad);
    }

    private void KitapOkut()
    {
        if (ziyaretci == null || gidiyor)
            return;
        var istek = ziyaretci.Istekler[istekSirasi];
        program.BarkodOkut(istek.Barkod);
        Okundu("Barkod okundu: " + istek.Barkod);
    }

    private void Okundu(string metin)
    {
        ipucu.text = metin + ". İşlem için bilgisayara tıklayın.";
        ResimKoy(okuyucu, "kart_okuyucu_dolu");
        ekran.schedule.Execute(() => ResimKoy(okuyucu, "kart_okuyucu_bos")).StartingIn(1500);
    }

    // Programda yapılan her işlemden sonra ziyaretçinin isteği yerine geldi mi diye bakar
    public void IstegiKontrolEt()
    {
        if (ziyaretci == null || gidiyor || !ziyaretci.Istekler[istekSirasi].Tamam())
            return;

        if (istekSirasi + 1 < ziyaretci.Istekler.Count)
        {
            istekSirasi++;
            IstegiGoster();
        }
        else
        {
            gidiyor = true;
            program.IstekYaz("İstek tamamlandı, masaya dönebilirsiniz.");
            if (masadayiz)
                Goruldu();
        }
    }

    // Programdan masaya dönülünce çağrılır
    public void Goruldu()
    {
        masadayiz = true;
        if (ziyaretci != null && gidiyor)
            Ugurla("Teşekkür ederim, iyi günler!");
    }

    private void Ugurla(string sozu)
    {
        if (ziyaretci == null)
            return;
        ziyaretci = null;
        gidiyor = false;
        MasayiTopla();
        balonMetin.text = sozu;
        Arayuz.Goster(balon, true);
        Sonra(1600, () =>
        {
            Arayuz.Goster(balon, false);
            ziyaretciResmi.AddToClassList("ziyaretci-disarida");
            Sonra(1000, SiradakiGelsin);
        });
    }

    private void MasayiTopla()
    {
        Arayuz.Goster(balon, false);
        Arayuz.Goster(kart, false);
        Arayuz.Goster(kitap, false);
        Arayuz.Goster(gonder, false);
        ipucu.text = "";
        program.IstekYaz("");
    }

    private void Sonra(int milisaniye, Action islem)
    {
        int buTur = tur;
        ekran.schedule.Execute(() =>
        {
            if (buTur == tur)
                islem();
        }).StartingIn(milisaniye);
    }
}
