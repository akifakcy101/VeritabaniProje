using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// Veritabanındaki tabloların kayıtlarını ve yapısını gösterir, değişiklik yapmaz
public class TablolarEkrani
{
    private readonly DropdownField secim;
    private readonly MultiColumnListView tablo;
    private readonly Label mesaj;
    private readonly Button veriler, yapi;
    private bool yapiGoster;

    public TablolarEkrani(VisualElement ekran)
    {
        secim = ekran.Q<DropdownField>("tablo-secimi");
        tablo = ekran.Q<MultiColumnListView>("tablo");
        mesaj = ekran.Q<Label>("mesaj");
        veriler = ekran.Q<Button>("veriler");
        yapi = ekran.Q<Button>("yapi");
        Arayuz.TabloAyarla(tablo);

        try
        {
            secim.choices = VeritabaniTablolari();
        }
        catch (Exception hata)
        {
            Arayuz.MesajYaz(mesaj, Veritabani.HataMetni(hata), false);
            return;
        }

        secim.index = Math.Max(0, secim.choices.IndexOf("kitap"));
        secim.RegisterValueChangedCallback(e => Goster(yapiGoster));
        veriler.clicked += () => Goster(false);
        yapi.clicked += () => Goster(true);
        Goster(false);
    }

    private static List<string> VeritabaniTablolari()
    {
        string adlar = Veritabani.IlkSatir(
            "SELECT string_agg(table_name, ',' ORDER BY table_name) FROM information_schema.tables " +
            "WHERE table_schema = 'public' AND table_type = 'BASE TABLE'")[0];
        return new List<string>(adlar.Split(','));
    }

    private void Goster(bool yapisi)
    {
        yapiGoster = yapisi;
        veriler.EnableInClassList("ana-dugme", !yapisi);
        yapi.EnableInClassList("ana-dugme", yapisi);
        string ad = secim.value;
        try
        {
            int adet = Arayuz.SorguGoster(tablo, yapisi ? YapiSorgusu(ad) : "SELECT * FROM " + ad + " ORDER BY 1 LIMIT 500");
            Arayuz.MesajYaz(mesaj, adet + (yapisi ? " sütun" : " kayıt"), true);
        }
        catch (Exception hata)
        {
            Arayuz.MesajYaz(mesaj, Veritabani.HataMetni(hata), false);
        }
    }

    // Sütun adı, tipi ve anahtarları PostgreSQL'in kendi kayıtlarından okunur
    private static string YapiSorgusu(string ad)
    {
        return "SELECT a.attname::text AS \"Sütun\", format_type(a.atttypid, a.atttypmod) AS \"Tip\", " +
               "CASE WHEN a.attnotnull THEN 'hayır' ELSE 'evet' END AS \"Boş olabilir\", " +
               "COALESCE((SELECT string_agg(CASE c.contype WHEN 'p' THEN 'PK' WHEN 'u' THEN 'UNIQUE' " +
               "ELSE 'FK: ' || c.confrelid::regclass::text END, ', ' ORDER BY c.contype DESC) FROM pg_constraint c " +
               "WHERE c.conrelid = a.attrelid AND a.attnum = ANY (c.conkey) AND c.contype IN ('p', 'u', 'f')), '') AS \"Anahtar\", " +
               "COALESCE(pg_get_expr(d.adbin, d.adrelid), '') AS \"Varsayılan\" " +
               "FROM pg_attribute a LEFT JOIN pg_attrdef d ON d.adrelid = a.attrelid AND d.adnum = a.attnum " +
               "WHERE a.attrelid = '" + ad + "'::regclass AND a.attnum > 0 AND NOT a.attisdropped ORDER BY a.attnum";
    }
}
