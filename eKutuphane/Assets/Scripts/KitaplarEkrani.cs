using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

public class KitaplarEkrani
{
    private readonly MultiColumnListView tablo;
    private readonly TextField arama, isbn, baslik, yil, sayfa, raf;
    private readonly DropdownField kategoriFiltre, kategori, yayinevi;
    private readonly ScrollView yazarListesi;
    private readonly Label formBasligi, kopyalar, mesaj, sayi;
    private readonly Button kaydet, sil, kopyaEkle;

    private List<Kitap> kitaplar = new List<Kitap>();
    private List<Secenek> kategoriler = new List<Secenek>();
    private List<Secenek> yayinevleri = new List<Secenek>();
    private List<int> seciliYazarlar = new List<int>();
    private readonly Dictionary<int, Toggle> yazarKutulari = new Dictionary<int, Toggle>();
    private int? seciliId;   // null ise yeni kitap ekleniyor

    public KitaplarEkrani(VisualElement ekran, Action<string, Action> onaySor)
    {
        tablo = ekran.Q<MultiColumnListView>("tablo");
        arama = ekran.Q<TextField>("arama");
        kategoriFiltre = ekran.Q<DropdownField>("kategori-filtre");
        isbn = ekran.Q<TextField>("isbn");
        baslik = ekran.Q<TextField>("baslik");
        yil = ekran.Q<TextField>("yil");
        sayfa = ekran.Q<TextField>("sayfa");
        raf = ekran.Q<TextField>("raf");
        kategori = ekran.Q<DropdownField>("kategori");
        yayinevi = ekran.Q<DropdownField>("yayinevi");
        yazarListesi = ekran.Q<ScrollView>("yazarlar");
        formBasligi = ekran.Q<Label>("form-basligi");
        kopyalar = ekran.Q<Label>("kopyalar");
        mesaj = ekran.Q<Label>("mesaj");
        sayi = ekran.Q<Label>("sayi");
        kaydet = ekran.Q<Button>("kaydet");
        sil = ekran.Q<Button>("sil");
        kopyaEkle = ekran.Q<Button>("kopya-ekle");

        Arayuz.TabloAyarla(tablo);
        Arayuz.SutunEkle(tablo, "Kitap", 240, i => kitaplar[i].Baslik);
        Arayuz.SutunEkle(tablo, "Yazar", 240, i => kitaplar[i].Yazarlar);
        Arayuz.SutunEkle(tablo, "Kategori", 195, i => kitaplar[i].Kategori);
        Arayuz.SutunEkle(tablo, "Yayınevi", 195, i => kitaplar[i].Yayinevi);
        Arayuz.SutunEkle(tablo, "Yıl", 70, i => kitaplar[i].Yil);
        Arayuz.SutunEkle(tablo, "Rafta", 80, i => kitaplar[i].Rafta + " / " + kitaplar[i].Toplam);
        tablo.selectionChanged += secim =>
        {
            var kitap = secim.FirstOrDefault() as Kitap;
            if (kitap != null)
                Sec(kitap.Id);
        };

        try
        {
            kategoriler = KitapIslemleri.Kategoriler();
            yayinevleri = KitapIslemleri.Yayinevleri();
            YazarlariHazirla(KitapIslemleri.YazarSecenekleri());
        }
        catch (Exception hata)
        {
            MesajYaz(Veritabani.HataMetni(hata), false);
        }

        kategori.choices = kategoriler.Select(k => k.Ad).ToList();
        var yayineviAdlari = yayinevleri.Select(y => y.Ad).ToList();
        yayineviAdlari.Insert(0, "Yok");
        yayinevi.choices = yayineviAdlari;
        var filtreler = kategoriler.Select(k => k.Ad).ToList();
        filtreler.Insert(0, "Tüm kategoriler");
        kategoriFiltre.choices = filtreler;
        kategoriFiltre.index = 0;

        arama.RegisterValueChangedCallback(e => Listele());
        kategoriFiltre.RegisterValueChangedCallback(e => Listele());
        ekran.Q<Button>("yeni").clicked += YeniKitap;
        kaydet.clicked += Kaydet;
        sil.clicked += () => onaySor(baslik.value + " silinsin mi?", Sil);
        kopyaEkle.clicked += KopyaEkle;

        // Görevli kitapları arar ve görür, düzenlemeyi yönetici yapar
        Arayuz.Goster(ekran.Q<Button>("yeni"), Oturum.Yonetici);
        ekran.Q("form-alanlari").SetEnabled(Oturum.Yonetici);

        FormuDoldur(new KitapDetay());
        Listele();
        if (!Oturum.Yonetici)
            formBasligi.text = "Kitap Bilgisi";
    }

    private void YazarlariHazirla(List<Secenek> yazarlar)
    {
        foreach (var yazar in yazarlar)
        {
            int id = yazar.Id;
            var kutu = new Toggle { text = yazar.Ad };
            kutu.RegisterValueChangedCallback(e =>
            {
                seciliYazarlar.Remove(id);
                if (e.newValue)
                    seciliYazarlar.Add(id);
            });
            yazarKutulari[id] = kutu;
            yazarListesi.Add(kutu);
        }
    }

    private void Listele()
    {
        int? filtre = null;
        if (kategoriFiltre.index > 0)
            filtre = kategoriler[kategoriFiltre.index - 1].Id;

        try
        {
            kitaplar = KitapIslemleri.Ara(arama.value, filtre);
        }
        catch (Exception hata)
        {
            MesajYaz(Veritabani.HataMetni(hata), false);
            return;
        }
        tablo.itemsSource = kitaplar;
        tablo.Rebuild();
        sayi.text = kitaplar.Count + " kitap";
    }

    private void Sec(int id)
    {
        try
        {
            FormuDoldur(KitapIslemleri.DetayGetir(id));
            MesajYaz("", true);
        }
        catch (Exception hata)
        {
            MesajYaz(Veritabani.HataMetni(hata), false);
        }
    }

    private void YeniKitap()
    {
        tablo.ClearSelection();
        MesajYaz("", true);
        FormuDoldur(new KitapDetay());
        isbn.Focus();
    }

    private void FormuDoldur(KitapDetay kitap)
    {
        bool yeni = kitap.Id == 0;
        seciliId = yeni ? (int?)null : kitap.Id;
        formBasligi.text = !Oturum.Yonetici ? "Kitap Bilgisi" : yeni ? "Yeni Kitap" : "Kitap Düzenle";
        kaydet.text = yeni ? "Ekle" : "Güncelle";
        Arayuz.Goster(kaydet, Oturum.Yonetici);
        Arayuz.Goster(sil, Oturum.Yonetici && !yeni);
        Arayuz.Goster(kopyaEkle, Oturum.Yonetici && !yeni);

        isbn.value = kitap.Isbn;
        baslik.value = kitap.Baslik;
        yil.value = kitap.Yil.ToString();
        sayfa.value = kitap.Sayfa.ToString();
        raf.value = kitap.Raf;
        kopyalar.text = kitap.Kopyalar;
        kategori.index = yeni ? 0 : kategoriler.FindIndex(k => k.Id == kitap.KategoriId);
        yayinevi.index = kitap.YayineviId == null ? 0 : yayinevleri.FindIndex(y => y.Id == kitap.YayineviId) + 1;

        foreach (var kutu in yazarKutulari)
            kutu.Value.SetValueWithoutNotify(kitap.YazarIdleri.Contains(kutu.Key));
        // Kitabın yazarları listenin başında görünsün
        foreach (var kutu in yazarKutulari.Values.OrderByDescending(k => k.value).ThenBy(k => k.text))
            yazarListesi.Add(kutu);
        seciliYazarlar = new List<int>(kitap.YazarIdleri);
    }

    private void Kaydet()
    {
        Uygula(() =>
        {
            if (isbn.value.Trim() == "" || baslik.value.Trim() == "")
                throw new Exception("ISBN ve kitap adı zorunludur.");
            if (kategori.index < 0)
                throw new Exception("Kategori seçin.");

            var kitap = new KitapDetay
            {
                Id = seciliId ?? 0,
                Isbn = isbn.value,
                Baslik = baslik.value,
                KategoriId = kategoriler[kategori.index].Id,
                YayineviId = yayinevi.index > 0 ? yayinevleri[yayinevi.index - 1].Id : (int?)null,
                Yil = Arayuz.SayiOku(yil),
                Sayfa = Arayuz.SayiOku(sayfa),
                Raf = raf.value,
                YazarIdleri = seciliYazarlar
            };
            if (seciliId == null)
                KitapIslemleri.Ekle(kitap);
            else
                KitapIslemleri.Guncelle(kitap);
        }, seciliId == null ? "Kitap eklendi." : "Kitap güncellendi.");
    }

    private void Sil()
    {
        Uygula(() => KitapIslemleri.Sil(seciliId.Value), "Kitap silindi.");
    }

    private void KopyaEkle()
    {
        int id = seciliId.Value;
        try
        {
            KitapIslemleri.KopyaEkle(id, raf.value);
        }
        catch (Exception hata)
        {
            MesajYaz(Veritabani.HataMetni(hata), false);
            return;
        }
        Listele();
        Sec(id);
        MesajYaz("Yeni kopya eklendi.", true);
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
        FormuDoldur(new KitapDetay());
        Listele();
        MesajYaz(basariMesaji, true);
    }

    private void MesajYaz(string metin, bool basarili)
    {
        Arayuz.MesajYaz(mesaj, metin, basarili);
    }
}
