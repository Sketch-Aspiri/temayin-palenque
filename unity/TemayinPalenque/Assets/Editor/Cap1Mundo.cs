using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Capitulo 1: modelos, materiales y conexiones del capitulo en la escena. Se llama desde Construir.Escena.</summary>
public static class Cap1Mundo
{
    const string CARP = "Assets/Cap1/Modelos/";
    static readonly Color IRIS = new Color(0.05f, 0.02f, 0.008f);

    internal static Dictionary<string, (Color c, float suave, float metal, string tex)> Tabla(string p, params (string n, Color c, float s, float m)[] f)
    {
        var d = new Dictionary<string, (Color, float, float, string)>();
        foreach (var x in f) d[x.n] = (x.c, x.s, x.m, null);
        d[p + "_Blanco"] = (new Color(0.97f, 0.96f, 0.94f), 0.85f, 0f, null);
        d[p + "_Iris"] = (IRIS, 0.85f, 0f, null);
        d[p + "_Brillo"] = (Color.white, 0.9f, 0f, null);
        return d;
    }
    internal static Color C(float r, float g, float b) => new Color(r, g, b);
    // aspereza de Blender -> suavidad de Unity
    internal static float S(float rough) => 1f - rough;
    static readonly Color PIEL = new Color(0.46f, 0.21f, 0.10f);

    static GameObject Modelo(string archivo, string nombre, Transform padre, Dictionary<string, (Color c, float suave, float metal, string tex)> tabla, float escala)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CARP + archivo + ".fbx");
        if (prefab == null) throw new FileNotFoundException("Falta " + CARP + archivo + ".fbx (scripts/07_capitulo1.py)");
        var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        m.name = nombre; m.transform.SetParent(padre, false); m.transform.localScale = Vector3.one * escala;
        foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
        Construir.Materiales(m, tabla, "Assets/Generado/" + archivo);
        m.SetActive(false);
        return m;
    }

    public static Capitulo1 Construir_(Interfaz ui, TemayinControl j, CamaraJugador cam, UnityEngine.Rendering.Volume post, Cinematica cine)
    {
        var raiz = new GameObject("Capitulo 1").transform; raiz.SetParent(ui.transform, false);

        var xok = Tabla("A", ("A_Miel", C(0.95f, 0.50f, 0.02f), S(0.5f), 0f), ("A_Cafe", C(0.05f, 0.025f, 0.01f), S(0.6f), 0f), ("A_Ala", C(0.75f, 0.90f, 1f), S(0.15f), 0f));
        var kaab = Tabla("K", ("K_Piel", PIEL, S(0.65f), 0f), ("K_Cana", C(0.62f, 0.62f, 0.65f), S(0.5f), 0f), ("K_Huipil", C(0.85f, 0.80f, 0.68f), S(0.8f), 0f),
            ("K_Rebozo", C(0.55f, 0.20f, 0.03f), S(0.8f), 0f), ("K_Verde", C(0.03f, 0.30f, 0.17f), S(0.6f), 0f), ("K_Rojo", C(0.45f, 0.03f, 0.05f), S(0.7f), 0f),
            ("K_Labio", C(0.32f, 0.07f, 0.06f), S(0.4f), 0f), ("K_Huarache", C(0.2f, 0.085f, 0.025f), S(0.7f), 0f), ("K_Oro", C(1f, 0.72f, 0.22f), S(0.25f), 1f),
            ("K_Rubor", C(0.55f, 0.15f, 0.11f), S(0.7f), 0f));
        var alux = Tabla("L", ("L_Piel", C(0.36f, 0.19f, 0.10f), S(0.7f), 0f), ("L_Manta", C(0.62f, 0.54f, 0.36f), S(0.85f), 0f), ("L_Verde", C(0.05f, 0.28f, 0.07f), S(0.7f), 0f),
            ("L_Palma", C(0.70f, 0.50f, 0.17f), S(0.8f), 0f), ("L_Cafe", C(0.05f, 0.025f, 0.012f), S(0.6f), 0f));
        var chuy = Tabla("C", ("C_Piel", C(0.42f, 0.19f, 0.09f), S(0.65f), 0f), ("C_Uniforme", C(0.012f, 0.115f, 0.085f), S(0.7f), 0f), ("C_Pantalon", C(0.025f, 0.028f, 0.035f), S(0.75f), 0f),
            ("C_Camisa", C(0.85f, 0.80f, 0.66f), S(0.7f), 0f), ("C_Oro", C(1f, 0.72f, 0.22f), S(0.25f), 1f), ("C_Pelo", C(0.03f, 0.02f, 0.016f), S(0.5f), 0f),
            ("C_Labio", C(0.30f, 0.07f, 0.06f), S(0.4f), 0f), ("C_Corbata", C(0.45f, 0.03f, 0.05f), S(0.6f), 0f));
        var buho = Tabla("B", ("B_Pluma", C(0.035f, 0.022f, 0.065f), S(0.8f), 0f), ("B_Pecho", C(0.115f, 0.085f, 0.16f), S(0.85f), 0f), ("B_Ojo", C(1f, 0.55f, 0.05f), S(0.2f), 0f),
            ("B_Pupila", C(0.01f, 0.006f, 0.004f), S(0.1f), 0f), ("B_Pico", C(0.55f, 0.28f, 0.03f), S(0.4f), 0f));

        var c = ui.gameObject.AddComponent<Capitulo1>();
        c.mXok = Modelo("Xoknaay", "Xoknaay (modelo)", raiz, xok, 1.6f);
        c.mKaab = Modelo("IxKaab", "Ix Kaab (modelo)", raiz, kaab, 1.45f);
        c.mAlux = Modelo("Alux", "Alux (modelo)", raiz, alux, 1.5f);
        c.mChuy = Modelo("DonChuy", "Don Chuy (modelo)", raiz, chuy, 1.45f);
        c.mBuho = Modelo("Buho", "Buho (modelo)", raiz, buho, 1.6f);
        c.mNicte = cine.modeloNicte; cine.modeloBuho = c.mBuho;
        c.jugador = j; c.camara = cam; c.interfaz = ui; c.posproceso = post; c.sol = RenderSettings.sun;
        c.matCocuyo = Texturas.Unlit("Cap1Cocuyo", new Color(1.6f, 3.2f, 0.7f));
        c.matJade = Texturas.Unlit("Cap1Jade", new Color(0.55f, 2.6f, 1.55f));
        c.matTierra = Texturas.Lit("Cap1Tierra", Texturas.C("#4a2f1c"), null, 0.1f);
        c.matTronco = Texturas.Lit("Cap1Tronco", Texturas.C("#6b4426"), null, 0.1f);
        c.matHoja = Texturas.Lit("Cap1Hoja", Texturas.C("#2f7a35"), null, 0.2f);
        c.matPiedra = Texturas.Lit("Cap1Piedra", Texturas.C("#8a8470"), null, 0.1f);
        c.ui = ui.gameObject.AddComponent<Cap1UI>();
        ui.capitulo = c;
        Cap2Mundo.Construir_(ui, j, cam, c);
        return c;
    }
}
