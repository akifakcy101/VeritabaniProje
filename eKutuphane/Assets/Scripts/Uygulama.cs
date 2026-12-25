using UnityEngine;
using UnityEngine.UIElements;

// Ana sınıf: masa ile bilgisayardaki program arasında geçiş yapar
[RequireComponent(typeof(UIDocument))]
public class Uygulama : MonoBehaviour
{
    [SerializeField] private MasaEkrani masa;

    private VisualElement masaAlani;
    private VisualElement programAlani;
    private Program program;

    private void OnEnable()
    {
        var kok = GetComponent<UIDocument>().rootVisualElement;
        kok.Clear();
        masaAlani = AlanEkle(kok);
        programAlani = AlanEkle(kok);

        Veritabani.AyarOku();
        program = new Program(programAlani, MasayiGoster);
        masa.Kur(masaAlani, program, ProgramiGoster);
        Veritabani.MesajGeldi += program.HareketEkle;
        Veritabani.IslemYapildi += masa.IstegiKontrolEt;
        MasayiGoster();
    }

    private void OnDisable()
    {
        Veritabani.MesajGeldi -= program.HareketEkle;
        Veritabani.IslemYapildi -= masa.IstegiKontrolEt;
        Oturum.CikisYap();
    }

    private static VisualElement AlanEkle(VisualElement kok)
    {
        var alan = new VisualElement();
        alan.style.flexGrow = 1;
        kok.Add(alan);
        return alan;
    }

    private void MasayiGoster()
    {
        Arayuz.Goster(programAlani, false);
        Arayuz.Goster(masaAlani, true);
        masa.Goruldu();
    }

    private void ProgramiGoster()
    {
        Arayuz.Goster(masaAlani, false);
        Arayuz.Goster(programAlani, true);
    }
}
