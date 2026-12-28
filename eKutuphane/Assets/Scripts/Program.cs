using System;
using UnityEngine;
using UnityEngine.UIElements;

// Masadaki bilgisayarda açılan program: giriş ekranı ve menüdeki ekranlar
public class Program
{
    private readonly VisualElement kok;
    private readonly Action masayaDon;
    private VisualElement icerik;
    private VisualElement menu;
    private ScrollView hareketler;
    private VisualElement onayPenceresi;
    private Label onayMetni;
    private Label istek;
    private Label liste;
    private Action onayIslemi;
    private OduncEkrani oduncEkrani;     // o ekran açık değilse null
    private UyelerEkrani uyelerEkrani;
    private string istekMetni = "";
    private string listeMetni = "";

    public Program(VisualElement kok, Action masayaDon)
    {
        this.kok = kok;
        this.masayaDon = masayaDon;
        GirisiGoster();
    }

    private static VisualElement EkranYukle(VisualElement hedef, string ad)
    {
        hedef.Clear();
        var ekran = Resources.Load<VisualTreeAsset>("Arayuz/" + ad).Instantiate();
        ekran.style.flexGrow = 1;
        hedef.Add(ekran);
        return ekran;
    }

    private void GirisiGoster()
    {
        hareketler = null;
        istek = null;
        liste = null;
        oduncEkrani = null;
        uyelerEkrani = null;
        var ekran = EkranYukle(kok, "Giris");
        ekran.Q<Button>("masaya-don").clicked += masayaDon;
        new GirisEkrani(ekran, AnaEkraniGoster);
    }

    // Okutulan kart ve kitaplar yalnızca açık olan ekrana yazılır, ekran kendiliğinden açılmaz.
    // Okuma yapılamazsa nedeni döner, okunduysa null döner.
    public string KartOkut(int uyeNo)
    {
        string engel = OkumaEngeli(oduncEkrani != null, "Ödünç / İade");
        if (engel == null)
            oduncEkrani.KartOkut(uyeNo);
        return engel;
    }

    public string BarkodOkut(string barkod)
    {
        string engel = OkumaEngeli(oduncEkrani != null, "Ödünç / İade");
        if (engel == null)
            oduncEkrani.BarkodOkut(barkod);
        return engel;
    }

    // Kimlik, Üyeler ekranındaki yeni üye formunu doldurur
    public string KimlikOkut(Uye kimlik)
    {
        string engel = OkumaEngeli(uyelerEkrani != null, "Üyeler");
        if (engel == null)
            uyelerEkrani.KimlikDoldur(kimlik);
        return engel;
    }

    private static string OkumaEngeli(bool ekranAcik, string ekranAdi)
    {
        if (!Oturum.Acik)
            return "Okunmadı. Önce bilgisayardan giriş yapın.";
        return ekranAcik ? null : "Okunmadı. Önce programda " + ekranAdi + " ekranını açın.";
    }

    // Önceki ziyaretçinin kartı yeni ziyaretçiye karışmasın
    public void YeniZiyaretci()
    {
        if (oduncEkrani != null)
            OduncGoster();
    }

    // Örnek veriler yüklenince sonradan eklenen personel silinir, o hesapla açık oturum kapatılır
    public void OturumuKontrolEt()
    {
        if (!Oturum.Acik)
            return;
        var s = Veritabani.IlkSatir("SELECT ad || ' ' || soyad FROM kullanici WHERE kullanici_id = " + Oturum.KullaniciId);
        if (s != null && s[0] == Oturum.AdSoyad)
            return;
        Oturum.CikisYap();
        GirisiGoster();
    }

    // Ziyaretçinin isteği üst çubukta görünür
    public void IstekYaz(string metin)
    {
        istekMetni = metin;
        if (istek != null)
            istek.text = metin;
    }

    // Görevlinin getirdiği yeni kitap listesi programın altında da görünür
    public void ListeYaz(string metin)
    {
        listeMetni = metin;
        if (liste == null)
            return;
        liste.text = metin;
        Arayuz.Goster(liste, metin != "");
    }

    private void OduncGoster()
    {
        MenuSec("menu-odunc");
        oduncEkrani = new OduncEkrani(EkranYukle(icerik, "Odunc"));
    }

    private void AnaEkraniGoster()
    {
        var ekran = EkranYukle(kok, "AnaEkran");
        icerik = ekran.Q("icerik");
        hareketler = ekran.Q<ScrollView>("hareketler");
        onayPenceresi = ekran.Q("onay-penceresi");
        onayMetni = ekran.Q<Label>("onay-metni");

        ekran.Q<Label>("kullanici").text = Oturum.AdSoyad + " (" + Oturum.Rol + ")";
        istek = ekran.Q<Label>("istek");
        istek.text = istekMetni;
        liste = ekran.Q<Label>("liste");
        ListeYaz(listeMetni);
        ekran.Q<Button>("masaya-don").clicked += masayaDon;
        ekran.Q<Button>("cikis").clicked += () =>
        {
            Oturum.CikisYap();
            GirisiGoster();
        };
        menu = ekran.Q("menu");
        MenuBagla("menu-odunc", OduncGoster);
        MenuBagla("menu-uyeler", () => uyelerEkrani = new UyelerEkrani(EkranYukle(icerik, "Uyeler"), OnaySor));
        MenuBagla("menu-kitaplar", () => new KitaplarEkrani(EkranYukle(icerik, "Kitaplar"), OnaySor));
        MenuBagla("menu-yazarlar", () => new YazarlarEkrani(EkranYukle(icerik, "Yazarlar"), OnaySor));
        MenuBagla("menu-personel", () => new PersonelEkrani(EkranYukle(icerik, "Personel"), OnaySor));
        MenuBagla("menu-raporlar", () => new RaporlarEkrani(EkranYukle(icerik, "Raporlar")));

        MenuBagla("menu-tablolar", () => new TablolarEkrani(EkranYukle(icerik, "Tablolar")));

        // Yazarlar, personel ve tablolar yalnızca yöneticiye açık
        Arayuz.Goster(menu.Q("menu-yazarlar"), Oturum.Yonetici);
        Arayuz.Goster(menu.Q("menu-personel"), Oturum.Yonetici);
        Arayuz.Goster(menu.Q("menu-tablolar"), Oturum.Yonetici);
        ekran.Q<Button>("hareket-temizle").clicked += () => hareketler.Clear();

        ekran.Q<Button>("onay-evet").clicked += () =>
        {
            onayPenceresi.style.display = DisplayStyle.None;
            onayIslemi();
        };
        ekran.Q<Button>("onay-hayir").clicked += () => onayPenceresi.style.display = DisplayStyle.None;
        onayPenceresi.style.display = DisplayStyle.None;

        OduncGoster();
    }

    private void MenuBagla(string ad, Action ekraniAc)
    {
        menu.Q<Button>(ad).clicked += () =>
        {
            MenuSec(ad);
            ekraniAc();
        };
    }

    // Açık olan ekranın düğmesini renklendirir
    private void MenuSec(string ad)
    {
        oduncEkrani = null;
        uyelerEkrani = null;
        foreach (var dugme in menu.Children())
            dugme.EnableInClassList("menu-secili", dugme.name == ad);
    }

    private void OnaySor(string metin, Action islem)
    {
        onayMetni.text = metin;
        onayIslemi = islem;
        onayPenceresi.style.display = DisplayStyle.Flex;
    }

    // Veritabanından gelen mesajı alttaki panele yazar
    public void HareketEkle(string metin)
    {
        if (hareketler == null)
            return;

        var satir = new Label(DateTime.Now.ToString("HH:mm:ss") + "   " + metin);
        satir.AddToClassList("hareket");
        if (metin.StartsWith("PROCEDURE", StringComparison.Ordinal))
            satir.AddToClassList("hareket-procedure");
        else if (metin.StartsWith("TRIGGER", StringComparison.Ordinal))
            satir.AddToClassList("hareket-trigger");
        else if (metin.StartsWith("REDDED", StringComparison.Ordinal))
            satir.AddToClassList("hareket-hata");

        hareketler.Add(satir);
        // Yeni satır yerleştikten sonra en alta kaydır
        satir.RegisterCallbackOnce<GeometryChangedEvent>(e =>
        {
            if (satir.panel != null && hareketler != null)
                hareketler.ScrollTo(satir);
        });
    }
}
