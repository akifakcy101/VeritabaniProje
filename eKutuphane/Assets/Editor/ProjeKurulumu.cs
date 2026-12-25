using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

// Üst menüdeki "e-Kütüphane > Sahneyi Hazırla" arayüz ayarını ve ana sahneyi oluşturur
public static class ProjeKurulumu
{
    private const string PanelYolu = "Assets/Resources/Arayuz/PanelAyarlari.asset";
    private const string SahneYolu = "Assets/Scenes/Ana.unity";

    [MenuItem("e-Kütüphane/Sahneyi Hazırla")]
    private static void SahneyiHazirla()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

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

        var sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var kameraNesnesi = new GameObject("Kamera");
        kameraNesnesi.tag = "MainCamera";
        kameraNesnesi.transform.position = new Vector3(0, 0, -10);
        var kamera = kameraNesnesi.AddComponent<Camera>();
        kamera.orthographic = true;
        kamera.clearFlags = CameraClearFlags.SolidColor;
        kamera.backgroundColor = new Color(0.12f, 0.14f, 0.17f);
        kameraNesnesi.AddComponent<AudioListener>();

        // Yeni sahne açılınca panel bellekten atılıyor, bu yüzden yeniden yükleniyor
        panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelYolu);
        var uygulama = new GameObject("Uygulama");
        uygulama.AddComponent<UIDocument>().panelSettings = panel;
        uygulama.AddComponent<Uygulama>();

        EditorSceneManager.SaveScene(sahne, SahneYolu);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SahneYolu, true) };
        Debug.Log("Ana sahne hazır, Play'e basabilirsiniz.");
    }
}
