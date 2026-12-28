using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// Kütüphanecinin masası: ziyaretçiler gelir, kart ve kitaplar burada okutulur.
// Masadaki nesneler sahnede durur, konuşma balonu ve menü Masa.uxml dosyasındadır.
public class MasaEkrani : MonoBehaviour
{
    private enum Mod { Senaryo, Normal, Serbest }

    [Header("Sahnedeki nesneler")]
    [SerializeField] private SpriteRenderer ziyaretciResmi;
    [SerializeField] private SpriteRenderer okuyucu;
    [SerializeField] private SpriteRenderer kart;
    [SerializeField] private SpriteRenderer kitap;
    [SerializeField] private SpriteRenderer bilgisayar;
    [SerializeField] private TextMesh kartAd;
    [SerializeField] private TextMesh kartBilgi1;
    [SerializeField] private TextMesh kartBilgi2;
    [SerializeField] private TextMesh kitapAdi;

    [Header("Çizimler")]
    [SerializeField] private Sprite uyeKarti;
    [SerializeField] private Sprite kimlik;
    [SerializeField] private Sprite okuyucuBos;
    [SerializeField] private Sprite okuyucuDolu;

    private Program program;
    private Action programiAc;
    private VisualElement balon, baslangic, modlar, sifirlaOnay;
    private Label balonAd, balonMetin, liste, ipucu, modYazisi, baslangicMesaji;
    private Button gonder, devam;

    private Mod mod = Mod.Serbest;
    private Queue<Ziyaretci> sira = new Queue<Ziyaretci>();
    private Ziyaretci ziyaretci;
    private int istekSirasi;
    private bool gidiyor;
    private bool masadayiz = true;
    private bool menuAcik;
    private bool basladi;   // bir mod seçildiyse menüden geri dönülebilir
    private Vector3 ziyaretciYeri;
    private SpriteRenderer uzerindeki;   // farenin üstünde olduğu nesne
    private Vector3 uzerindekiBoyut;

    private AudioSource ses;
    private AudioClip okumaSesi;
    private Vector3 kartYeri, kitapYeri;
    private SpriteRenderer suruklenen;   // farenin tuttuğu kart veya kitap
    private Vector3 tutmaFarki;
    private bool okutuldu;               // okuyucunun üstünde bir kez okunsun diye

    public void Kur(VisualElement alan, Program program, Action programiAc)
    {
        this.program = program;
        this.programiAc = programiAc;
        var ekran = Resources.Load<VisualTreeAsset>("Arayuz/Masa").Instantiate();
        ekran.style.flexGrow = 1;
        alan.Add(ekran);

        balon = ekran.Q("balon");
        baslangic = ekran.Q("baslangic");
        modlar = ekran.Q("modlar");
        sifirlaOnay = ekran.Q("sifirla-onay");
        balonAd = ekran.Q<Label>("balon-ad");
        balonMetin = ekran.Q<Label>("balon-metin");
        liste = ekran.Q<Label>("liste");
        ipucu = ekran.Q<Label>("ipucu");
        modYazisi = ekran.Q<Label>("mod");
        baslangicMesaji = ekran.Q<Label>("baslangic-mesaj");
        gonder = ekran.Q<Button>("gonder");

        gonder.clicked += () => Ugurla("Peki, iyi günler.");
        ekran.Q<Button>("menu").clicked += MenuyuAc;
        devam = ekran.Q<Button>("devam");
        devam.clicked += MenuyuKapat;
        ekran.Q<Button>("senaryo").clicked += () => OnayGoster(true);
        ekran.Q<Button>("sifirla-hayir").clicked += () => OnayGoster(false);
        ekran.Q<Button>("sifirla-evet").clicked += SenaryoyuBaslat;
        ekran.Q<Button>("normal").clicked += () => Baslat(Mod.Normal);
        ekran.Q<Button>("serbest").clicked += () => Baslat(Mod.Serbest);
        ekran.Q<Button>("kapat").clicked += Kapat;

        ziyaretciYeri = ziyaretciResmi.transform.position;
        kartYeri = kart.transform.position;
        kitapYeri = kitap.transform.position;
        ses = gameObject.AddComponent<AudioSource>();
        okumaSesi = Resources.Load<AudioClip>("Sesler/okuma");
        ziyaretciResmi.gameObject.SetActive(false);
        MasayiTopla();
        MenuyuAc();
    }

    // Bilgisayara tıklamayı, kart ve kitabı sürüklemeyi kontrol eder
    private void Update()
    {
        if (program == null || Mouse.current == null)
            return;

        // Esc menüyü açar, tekrar basınca kapatır
        if (masadayiz && basladi && suruklenen == null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (menuAcik)
                MenuyuKapat();
            else
                MenuyuAc();
        }

        if (suruklenen != null)
        {
            Surukle();
            return;
        }

        SpriteRenderer nesne = masadayiz && !menuAcik ? FareninAltindaki() : null;
        if (nesne != uzerindeki)
        {
            if (uzerindeki != null)
                uzerindeki.transform.localScale = uzerindekiBoyut;
            uzerindeki = nesne;
            if (nesne != null)
            {
                uzerindekiBoyut = nesne.transform.localScale;
                nesne.transform.localScale = uzerindekiBoyut * 1.05f;
            }
        }

        if (nesne == null || !Mouse.current.leftButton.wasPressedThisFrame)
            return;
        if (nesne == bilgisayar)
        {
            masadayiz = false;
            programiAc();
        }
        else
        {
            suruklenen = nesne;
            okutuldu = false;
            tutmaFarki = nesne.transform.position - FareYeri();
            KatmanDegistir(nesne, 10);   // tutulan nesne en önde görünsün
        }
    }

    private void Surukle()
    {
        suruklenen.transform.position = FareYeri() + tutmaFarki;

        // Okuyucunun üstüne gelince okur, üstünden çekilip tekrar getirilirse yeniden okur
        bool ustunde = okuyucu.bounds.Contains(suruklenen.transform.position);
        if (ustunde && !okutuldu)
        {
            if (suruklenen == kart)
                KartOkut();
            else
                KitapOkut();
        }
        okutuldu = ustunde;

        if (!Mouse.current.leftButton.isPressed)
        {
            var birakilan = suruklenen;
            suruklenen = null;   // dönüş başlamadan önce bırakılmış sayılmalı
            KatmanDegistir(birakilan, -10);
            StartCoroutine(YerineDon(birakilan, birakilan == kart ? kartYeri : kitapYeri));
        }
    }

    private static void KatmanDegistir(SpriteRenderer nesne, int fark)
    {
        foreach (var cizici in nesne.GetComponentsInChildren<Renderer>())
            cizici.sortingOrder += fark;
    }

    private IEnumerator YerineDon(SpriteRenderer nesne, Vector3 yer)
    {
        while (suruklenen != nesne && (nesne.transform.position - yer).sqrMagnitude > 0.0001f)
        {
            nesne.transform.position = Vector3.MoveTowards(nesne.transform.position, yer, 25f * Time.deltaTime);
            yield return null;
        }
    }

    private static Vector3 FareYeri()
    {
        var yer = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        yer.z = 0;
        return yer;
    }

    private static SpriteRenderer FareninAltindaki()
    {
        var carpan = Physics2D.OverlapPoint(FareYeri());
        return carpan == null ? null : carpan.GetComponent<SpriteRenderer>();
    }

    private static void Kapat()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // editörde Play'i durdurur
#else
        Application.Quit();
#endif
    }

    private void MenuyuAc()
    {
        baslangicMesaji.text = "";
        OnayGoster(false);
        menuAcik = true;
        Arayuz.Goster(devam, basladi);
        Arayuz.Goster(baslangic, true);
    }

    // Oyuna kaldığı yerden devam eder
    private void MenuyuKapat()
    {
        menuAcik = false;
        Arayuz.Goster(baslangic, false);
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
            program.OturumuKontrolEt();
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
        StopAllCoroutines();
        okuyucu.sprite = okuyucuBos;
        basladi = true;
        ziyaretci = null;
        gidiyor = false;
        sira = mod == Mod.Senaryo ? new Queue<Ziyaretci>(ZiyaretciUretici.Senaryo()) : new Queue<Ziyaretci>();
        modYazisi.text = mod == Mod.Senaryo ? "Senaryo Modu" : mod == Mod.Normal ? "Normal Mod" : "Ziyaretçisiz";
        ziyaretciResmi.gameObject.SetActive(false);
        MasayiTopla();
        MenuyuKapat();
        ipucu.text = Oturum.Acik ? "Bilgisayara tıklayıp programı açın." : "Bilgisayara tıklayıp giriş yapın.";
        Sonra(0.9f, SiradakiGelsin);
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
            ipucu.text = "Senaryo bitti. Raporlar ve Tablolar ekranları gösterilebilir.";
            return;
        }

        gidiyor = false;
        istekSirasi = 0;
        program.YeniZiyaretci();
        ziyaretciResmi.sprite = Resources.Load<Sprite>("Cizimler/" + ziyaretci.Resim);
        StartCoroutine(Yuru(true, IstegiGoster));
    }

    private void IstegiGoster()
    {
        var istek = ziyaretci.Istekler[istekSirasi];
        balonAd.text = ziyaretci.AdSoyad;
        balonMetin.text = istek.Metin;
        Arayuz.Goster(balon, true);
        Arayuz.Goster(gonder, true);

        kart.gameObject.SetActive(istek.Kart != "");
        if (istek.Kart == "uye")
        {
            kart.sprite = uyeKarti;
            kartAd.text = ziyaretci.AdSoyad;
            kartBilgi1.text = "Üye no: " + ziyaretci.UyeNo;
            kartBilgi2.text = "";
        }
        else if (istek.Kart == "kimlik")
        {
            kart.sprite = kimlik;
            kartAd.text = ziyaretci.AdSoyad;
            kartBilgi1.text = "No: " + ziyaretci.Kimlik.OkulNo;
            kartBilgi2.text = "Tel: " + ziyaretci.Kimlik.Telefon;
        }

        kitap.gameObject.SetActive(istek.Barkod != "");
        kitapAdi.text = istek.KitapAdi;
        ListeGoster(ziyaretci.Liste);
        if (ziyaretci.Liste != "")
            ipucu.text = Oturum.Yonetici ? "Bilgisayara tıklayıp listedekileri ekleyin." : "Bilgisayardan yönetici olarak giriş yapıp listedekileri ekleyin.";
        else
            ipucu.text = istek.Barkod != "" ? "Kartı ve kitabı okuyucunun üstüne sürükleyin." : "Kartı okuyucunun üstüne sürükleyin.";
        program.IstekYaz(ziyaretci.AdSoyad + ": " + istek.Metin);
    }

    // Görevlinin listesi hem masada hem programda görünür
    private void ListeGoster(string metin)
    {
        liste.text = metin;
        Arayuz.Goster(liste, metin != "");
        program.ListeYaz(metin);
    }

    private void KartOkut()
    {
        if (ziyaretci == null || gidiyor)
            return;
        string engel = ziyaretci.Istekler[istekSirasi].Kart == "kimlik"
            ? program.KimlikOkut(ziyaretci.Kimlik)
            : program.KartOkut(ziyaretci.UyeNo);
        OkumaSonucu(engel, "Kart okundu: " + ziyaretci.AdSoyad);
    }

    private void KitapOkut()
    {
        if (ziyaretci == null || gidiyor)
            return;
        var istek = ziyaretci.Istekler[istekSirasi];
        OkumaSonucu(program.BarkodOkut(istek.Barkod), "Barkod okundu: " + istek.Barkod);
    }

    // Okuma yapılamadıysa ses çıkmaz, ışık yanmaz, nedeni yazar
    private void OkumaSonucu(string engel, string metin)
    {
        if (engel != null)
        {
            ipucu.text = engel;
            return;
        }
        ipucu.text = metin + ". İşlem için bilgisayara tıklayın.";
        okuyucu.sprite = okuyucuDolu;
        ses.PlayOneShot(okumaSesi);
        Sonra(1.5f, () => okuyucu.sprite = okuyucuBos);
    }

    // Programda yapılan her işlemden sonra ziyaretçinin isteği yerine geldi mi diye bakar
    public void IstegiKontrolEt()
    {
        if (ziyaretci == null || gidiyor || !ziyaretci.Istekler[istekSirasi].Tamam())
            return;

        // Sıradaki istek önceden yapılmışsa onu da geçer
        do
            istekSirasi++;
        while (istekSirasi < ziyaretci.Istekler.Count && ziyaretci.Istekler[istekSirasi].Tamam());

        if (istekSirasi < ziyaretci.Istekler.Count)
            IstegiGoster();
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
        Sonra(1.6f, () =>
        {
            Arayuz.Goster(balon, false);
            StartCoroutine(Yuru(false, () => Sonra(0.5f, SiradakiGelsin)));
        });
    }

    private void MasayiTopla()
    {
        Arayuz.Goster(balon, false);
        kart.gameObject.SetActive(false);
        kitap.gameObject.SetActive(false);
        kart.transform.position = kartYeri;
        kitap.transform.position = kitapYeri;
        Arayuz.Goster(gonder, false);
        ListeGoster("");
        ipucu.text = "";
        program.IstekYaz("");
    }

    private void Sonra(float saniye, Action islem)
    {
        StartCoroutine(Bekle(saniye, islem));
    }

    private static IEnumerator Bekle(float saniye, Action islem)
    {
        yield return new WaitForSeconds(saniye);
        islem();
    }

    // Ziyaretçiyi soldan masanın önüne getirir veya geri götürür
    private IEnumerator Yuru(bool geliyor, Action bitince)
    {
        var disari = ziyaretciYeri + Vector3.left * 5f;
        ziyaretciResmi.gameObject.SetActive(true);
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)
        {
            float oran = Mathf.SmoothStep(0, 1, geliyor ? t : 1 - t);
            ziyaretciResmi.transform.position = Vector3.Lerp(disari, ziyaretciYeri, oran);
            ziyaretciResmi.color = new Color(1, 1, 1, oran);
            yield return null;
        }
        ziyaretciResmi.transform.position = ziyaretciYeri;
        ziyaretciResmi.color = Color.white;
        ziyaretciResmi.gameObject.SetActive(geliyor);
        bitince();
    }
}
