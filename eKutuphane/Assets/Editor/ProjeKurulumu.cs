using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

// Üst menüdeki "e-Kütüphane > Sahneyi Hazırla" ana sahneyi baştan oluşturur.
// Sahnede elle yapılan değişiklikler silinir.
public static class ProjeKurulumu
{
    private const string PanelYolu = "Assets/Resources/Arayuz/PanelAyarlari.asset";
    private const string SahneYolu = "Assets/Scenes/Ana.unity";
    private const string CizimYolu = "Assets/Resources/Cizimler/";

    [MenuItem("e-Kütüphane/Sahneyi Hazırla")]
    private static void SahneyiHazirla()
    {
        if (!EditorUtility.DisplayDialog("Sahneyi Hazırla",
            "Ana sahnesi baştan oluşturulacak, sahnede elle yaptığınız değişiklikler silinecek.", "Devam", "Vazgeç"))
            return;

        PanelHazirla();
        foreach (string yol in System.IO.Directory.GetFiles(CizimYolu, "*.png"))
            CizimAyarla(yol.Replace('\\', '/'));

        var sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        KameraEkle();
        var masa = MasaEkle();

        var uygulama = new GameObject("Uygulama");
        uygulama.AddComponent<UIDocument>().panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelYolu);
        Ata(uygulama.AddComponent<Uygulama>(), "masa", masa);

        EditorSceneManager.SaveScene(sahne, SahneYolu);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SahneYolu, true) };
        Debug.Log("Ana sahne hazır, Play'e basabilirsiniz.");
    }

    private static void PanelHazirla()
    {
        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelYolu);
        if (panel == null)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panel, PanelYolu);
        }
        panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Resources/Arayuz/Tema.tss");
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(1920, 1080);
        panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panel.match = 0.5f;
        EditorUtility.SetDirty(panel);
        AssetDatabase.SaveAssets();
    }

    // Her çizim tek parça sprite olsun
    private static void CizimAyarla(string yol)
    {
        var ayar = (TextureImporter)AssetImporter.GetAtPath(yol);
        ayar.textureType = TextureImporterType.Sprite;
        ayar.spriteImportMode = SpriteImportMode.Single;
        ayar.spritePixelsPerUnit = 100;
        ayar.mipmapEnabled = false;
        ayar.alphaIsTransparency = true;
        ayar.textureCompression = TextureImporterCompression.Uncompressed;
        ayar.SaveAndReimport();
    }

    private static void KameraEkle()
    {
        var nesne = new GameObject("Kamera");
        nesne.tag = "MainCamera";
        nesne.transform.position = new Vector3(0, 0, -10);
        var kamera = nesne.AddComponent<Camera>();
        kamera.orthographic = true;
        kamera.orthographicSize = 5.4f;   // 1080 piksel / 100 / 2
        kamera.clearFlags = CameraClearFlags.SolidColor;
        kamera.backgroundColor = new Color(0.12f, 0.14f, 0.17f);
        nesne.AddComponent<AudioListener>();
    }

    private static MasaEkrani MasaEkle()
    {
        var masa = new GameObject("Masa").transform;
        NesneEkle(masa, "Arkaplan", "arkaplan", 0, 0, 1920, 1080, 0);
        var ziyaretci = NesneEkle(masa, "Ziyaretci", "burak", 500, 130, 640, 820, 1);
        NesneEkle(masa, "MasaUstu", "masa", 0, 780, 1920, 300, 2);
        var okuyucu = NesneEkle(masa, "KartOkuyucu", "kart_okuyucu_bos", 130, 850, 300, 200, 3);

        var kart = NesneEkle(masa, "Kart", "uye_kartı", 470, 850, 315, 195, 4);
        kart.transform.localScale = Vector3.one * 0.75f;
        var koyu = new Color(0.12f, 0.13f, 0.16f);
        var kartAd = YaziEkle(kart, "Ad", "Ad Soyad", -0.79f, 0.32f, 0.04f, koyu, TextAnchor.MiddleLeft, FontStyle.Bold);
        var bilgi1 = YaziEkle(kart, "Bilgi1", "Üye no: 0", -0.79f, -0.11f, 0.036f, koyu, TextAnchor.MiddleLeft, FontStyle.Normal);
        var bilgi2 = YaziEkle(kart, "Bilgi2", "", -0.79f, -0.5f, 0.036f, koyu, TextAnchor.MiddleLeft, FontStyle.Normal);

        var kitap = NesneEkle(masa, "Kitap", "kitap", 850, 835, 300, 220, 4);
        var kitapAdi = YaziEkle(kitap, "KitapAdi", "Kitap adı", 0, -1.02f, 0.032f, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

        var bilgisayar = NesneEkle(masa, "Bilgisayar", "bilgisayar", 1300, 520, 560, 520, 4);
        YaziEkle(bilgisayar, "Yazi", "e-Kütüphane\nAçmak için tıkla", 0, 0.7f, 0.045f, Color.white, TextAnchor.MiddleCenter, FontStyle.Normal);

        kart.gameObject.AddComponent<BoxCollider2D>();
        kitap.gameObject.AddComponent<BoxCollider2D>();
        bilgisayar.gameObject.AddComponent<BoxCollider2D>();

        var ekran = masa.gameObject.AddComponent<MasaEkrani>();
        Ata(ekran, "ziyaretciResmi", ziyaretci);
        Ata(ekran, "okuyucu", okuyucu);
        Ata(ekran, "kart", kart);
        Ata(ekran, "kitap", kitap);
        Ata(ekran, "bilgisayar", bilgisayar);
        Ata(ekran, "kartAd", kartAd);
        Ata(ekran, "kartBilgi1", bilgi1);
        Ata(ekran, "kartBilgi2", bilgi2);
        Ata(ekran, "kitapAdi", kitapAdi);
        Ata(ekran, "ziyaretciCizimleri", Cizim("burak"), Cizim("can"), Cizim("zeynep"), Cizim("elif"));
        Ata(ekran, "uyeKarti", Cizim("uye_kartı"));
        Ata(ekran, "kimlik", Cizim("kimlik"));
        Ata(ekran, "okuyucuBos", Cizim("kart_okuyucu_bos"));
        Ata(ekran, "okuyucuDolu", Cizim("kart_okuyucu_dolu"));
        return ekran;
    }

    private static Sprite Cizim(string ad)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(CizimYolu + ad + ".png");
    }

    // x, y: 1920x1080 ekranda sol üst köşe (piksel)
    private static SpriteRenderer NesneEkle(Transform ust, string ad, string cizim, float x, float y, float en, float boy, int katman)
    {
        var nesne = new GameObject(ad);
        nesne.transform.SetParent(ust);
        nesne.transform.position = new Vector3((x + en / 2 - 960) / 100, (540 - y - boy / 2) / 100, 0);
        var resim = nesne.AddComponent<SpriteRenderer>();
        resim.sprite = Cizim(cizim);
        resim.sortingOrder = katman;
        return resim;
    }

    private static TextMesh YaziEkle(SpriteRenderer ust, string ad, string metin, float x, float y, float boyut,
        Color renk, TextAnchor hiza, FontStyle stil)
    {
        var nesne = new GameObject(ad);
        nesne.transform.SetParent(ust.transform, false);
        nesne.transform.localPosition = new Vector3(x, y, 0);
        var yazi = nesne.AddComponent<TextMesh>();
        yazi.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        yazi.fontSize = 64;
        yazi.characterSize = boyut;
        yazi.anchor = hiza;
        yazi.alignment = hiza == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
        yazi.fontStyle = stil;
        yazi.color = renk;
        yazi.text = metin;
        var cizici = nesne.GetComponent<MeshRenderer>();
        cizici.sharedMaterial = yazi.font.material;
        cizici.sortingOrder = ust.sortingOrder + 1;
        return yazi;
    }

    // Inspector'daki alanları doldurur
    private static void Ata(Object bilesen, string alan, params Object[] degerler)
    {
        var nesne = new SerializedObject(bilesen);
        var ozellik = nesne.FindProperty(alan);
        if (ozellik.isArray)
        {
            ozellik.arraySize = degerler.Length;
            for (int i = 0; i < degerler.Length; i++)
                ozellik.GetArrayElementAtIndex(i).objectReferenceValue = degerler[i];
        }
        else
            ozellik.objectReferenceValue = degerler[0];
        nesne.ApplyModifiedPropertiesWithoutUndo();
    }
}
