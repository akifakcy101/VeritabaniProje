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
    private Action onayIslemi;
    private Action bekleyenOkuma;   // giriş yapılmadan okutulan kart veya kitap
    private OduncEkrani oduncEkrani;
    private string istekMetni = "";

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
        oduncEkrani = null;
        var ekran = EkranYukle(kok, "Giris");
        ekran.Q<Button>("masaya-don").clicked += masayaDon;
        new GirisEkrani(ekran, AnaEkraniGoster);
    }

    // Masada okutulan üye kartı
    public void KartOkut(int uyeNo)
    {
        Oku(() =>
        {
            OduncHazirla();
            oduncEkrani.KartOkut(uyeNo);
        });
    }

    // Masada okutulan kitap barkodu
    public void BarkodOkut(string barkod)
    {
        Oku(() =>
        {
            OduncHazirla();
            oduncEkrani.BarkodOkut(barkod);
        });
    }

    // Masada okutulan kimlik, yeni üye formunu doldurur
    public void KimlikOkut(Uye kimlik)
    {
        Oku(() =>
        {
            MenuSec("menu-uyeler");
            new UyelerEkrani(EkranYukle(icerik, "Uyeler"), OnaySor).KimlikDoldur(kimlik);
        });
    }

    // Önceki ziyaretçinin kartı yeni ziyaretçiye karışmasın
    public void YeniZiyaretci()
    {
        oduncEkrani = null;
        bekleyenOkuma = null;
    }

    // Ziyaretçinin isteği üst çubukta görünür
    public void IstekYaz(string metin)
    {
        istekMetni = metin;
        if (istek != null)
            istek.text = metin;
    }

    private void Oku(Action islem)
    {
        if (Oturum.Acik)
            islem();
        else
            bekleyenOkuma += islem;
    }

    private void OduncHazirla()
    {
        if (oduncEkrani == null)
            OduncGoster();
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
        ekran.Q<Button>("masaya-don").clicked += masayaDon;
        ekran.Q<Button>("cikis").clicked += () =>
        {
            Oturum.CikisYap();
            GirisiGoster();
        };
        menu = ekran.Q("menu");
        MenuBagla("menu-odunc", OduncGoster);
        MenuBagla("menu-uyeler", () => new UyelerEkrani(EkranYukle(icerik, "Uyeler"), OnaySor));
        MenuBagla("menu-kitaplar", () => new KitaplarEkrani(EkranYukle(icerik, "Kitaplar"), OnaySor));
        MenuBagla("menu-yazarlar", () => new YazarlarEkrani(EkranYukle(icerik, "Yazarlar"), OnaySor));
        MenuBagla("menu-raporlar", () => new RaporlarEkrani(EkranYukle(icerik, "Raporlar")));

        MenuBagla("menu-tablolar", () => new TablolarEkrani(EkranYukle(icerik, "Tablolar")));

        // Yazar yönetimi ve tablolar yalnızca yöneticiye açık
        Arayuz.Goster(menu.Q("menu-yazarlar"), Oturum.Yonetici);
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

        if (bekleyenOkuma != null)
        {
            var okuma = bekleyenOkuma;
            bekleyenOkuma = null;
            okuma();
        }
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
