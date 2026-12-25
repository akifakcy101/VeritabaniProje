using System;
using UnityEngine;
using UnityEngine.UIElements;

// Ana sınıf: giriş ekranı ile ana ekran arasında geçiş yapar
[RequireComponent(typeof(UIDocument))]
public class Uygulama : MonoBehaviour
{
    private VisualElement kok;
    private VisualElement icerik;
    private ScrollView hareketler;
    private VisualElement onayPenceresi;
    private Label onayMetni;
    private Action onayIslemi;

    private void OnEnable()
    {
        kok = GetComponent<UIDocument>().rootVisualElement;
        Veritabani.AyarOku();
        Veritabani.MesajGeldi += HareketEkle;
        GirisiGoster();
    }

    private void OnDisable()
    {
        Veritabani.MesajGeldi -= HareketEkle;
        Oturum.CikisYap();
    }

    private VisualElement EkranYukle(VisualElement hedef, string ad)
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
        new GirisEkrani(EkranYukle(kok, "Giris"), AnaEkraniGoster);
    }

    private void AnaEkraniGoster()
    {
        var ekran = EkranYukle(kok, "AnaEkran");
        icerik = ekran.Q("icerik");
        hareketler = ekran.Q<ScrollView>("hareketler");
        onayPenceresi = ekran.Q("onay-penceresi");
        onayMetni = ekran.Q<Label>("onay-metni");

        ekran.Q<Label>("kullanici").text = Oturum.AdSoyad + " (" + Oturum.Rol + ")";
        ekran.Q<Button>("cikis").clicked += () =>
        {
            Oturum.CikisYap();
            GirisiGoster();
        };
        ekran.Q<Button>("menu-odunc").clicked += OduncGoster;
        ekran.Q<Button>("menu-uyeler").clicked += UyeleriGoster;
        ekran.Q<Button>("menu-kitaplar").clicked += () => new KitaplarEkrani(EkranYukle(icerik, "Kitaplar"), OnaySor);
        ekran.Q<Button>("menu-raporlar").clicked += () => new RaporlarEkrani(EkranYukle(icerik, "Raporlar"));

        // Yazar yönetimi yalnızca yöneticiye açık
        var yazarlar = ekran.Q<Button>("menu-yazarlar");
        yazarlar.clicked += () => new YazarlarEkrani(EkranYukle(icerik, "Yazarlar"), OnaySor);
        yazarlar.style.display = Oturum.Yonetici ? DisplayStyle.Flex : DisplayStyle.None;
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

    private void OduncGoster()
    {
        new OduncEkrani(EkranYukle(icerik, "Odunc"));
    }

    private void UyeleriGoster()
    {
        new UyelerEkrani(EkranYukle(icerik, "Uyeler"), OnaySor);
    }

    private void OnaySor(string metin, Action islem)
    {
        onayMetni.text = metin;
        onayIslemi = islem;
        onayPenceresi.style.display = DisplayStyle.Flex;
    }

    // Veritabanından gelen mesajı alttaki panele yazar
    private void HareketEkle(string metin)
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
