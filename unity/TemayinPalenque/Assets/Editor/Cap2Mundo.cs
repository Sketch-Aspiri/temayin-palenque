using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Capitulo 2: modelos nuevos (Remigio, tapir, Zipacna), materiales y conexiones. Lo llama Cap1Mundo.</summary>
public static class Cap2Mundo
{
    const string CARP = "Assets/Cap2/Modelos/";
    static Color C(float r, float g, float b) => new Color(r, g, b);
    static float S(float rough) => 1f - rough;

    static GameObject Modelo(string archivo, string nombre, Transform padre, Dictionary<string, (Color c, float suave, float metal, string tex)> tabla, float escala)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CARP + archivo + ".fbx");
        if (prefab == null) throw new FileNotFoundException("Falta " + CARP + archivo + ".fbx (scripts/08_capitulo2.py)");
        var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        m.name = nombre; m.transform.SetParent(padre, false); m.transform.localScale = Vector3.one * escala;
        foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
        Construir.Materiales(m, tabla, "Assets/Generado/" + archivo);
        m.SetActive(false);
        return m;
    }

    public static void Construir_(Interfaz ui, TemayinControl j, CamaraJugador cam, Capitulo1 c1)
    {
        var raiz = new GameObject("Capitulo 2").transform; raiz.SetParent(ui.transform, false);
        var rem = Cap1Mundo.Tabla("R", ("R_Piel", C(0.38f, 0.17f, 0.08f), S(0.65f), 0f), ("R_Camisa", C(0.72f, 0.68f, 0.56f), S(0.8f), 0f), ("R_Chaleco", C(0.85f, 0.27f, 0.03f), S(0.6f), 0f),
            ("R_Pantalon", C(0.09f, 0.17f, 0.30f), S(0.75f), 0f), ("R_Paja", C(0.72f, 0.55f, 0.24f), S(0.85f), 0f), ("R_Banda", C(0.04f, 0.25f, 0.12f), S(0.6f), 0f),
            ("R_Pelo", C(0.03f, 0.02f, 0.016f), S(0.5f), 0f), ("R_Labio", C(0.30f, 0.07f, 0.06f), S(0.4f), 0f), ("R_Sandalia", C(0.25f, 0.12f, 0.04f), S(0.7f), 0f));
        var tap = Cap1Mundo.Tabla("T", ("T_Cuerpo", C(0.045f, 0.034f, 0.03f), S(0.8f), 0f), ("T_Cara", C(0.22f, 0.15f, 0.10f), S(0.75f), 0f), ("T_Oreja", C(0.80f, 0.74f, 0.62f), S(0.8f), 0f));
        var zip = Cap1Mundo.Tabla("Z", ("Z_Piel", C(0.30f, 0.17f, 0.09f), S(0.75f), 0f), ("Z_Roca", C(0.20f, 0.17f, 0.14f), S(0.9f), 0f), ("Z_Tela", C(0.45f, 0.07f, 0.04f), S(0.8f), 0f),
            ("Z_Jade", C(0.03f, 0.40f, 0.24f), S(0.5f), 0f), ("Z_Pelo", C(0.03f, 0.02f, 0.016f), S(0.5f), 0f), ("Z_Labio", C(0.22f, 0.05f, 0.04f), S(0.5f), 0f));

        var c = ui.gameObject.AddComponent<Capitulo2>();
        c.mXok = c1.mXok; c.mKaab = c1.mKaab; c.mAlux = c1.mAlux; c.mChuy = c1.mChuy;
        c.mRemigio = Modelo("Remigio", "Remigio (modelo)", raiz, rem, 1.5f);
        c.mTapir = Modelo("Tapir", "Tapir (modelo)", raiz, tap, 1.0f);
        c.mZipacna = Modelo("Zipacna", "Zipacna (modelo)", raiz, zip, 1.0f);
        c.jugador = j; c.camara = cam; c.interfaz = ui; c.ui = c1.ui;

        c.matAgua = Texturas.Lit("Cap2Agua", Texturas.C("#2c8aa6"), null, 0.9f);
        c.matAguaTurbia = Texturas.Lit("Cap2AguaTurbia", Texturas.C("#6b5a3a"), null, 0.35f);
        c.matEspuma = Texturas.Lit("Cap2Espuma", Texturas.C("#e8f2f4"), null, 0.6f);
        c.matRoca = Texturas.Lit("Cap2Roca", Texturas.C("#5d574d"), null, 0.1f);
        c.matRocaClara = Texturas.Lit("Cap2RocaClara", Texturas.C("#9a9078"), null, 0.1f);
        c.matPasto = Texturas.Lit("Cap2Pasto", Texturas.C("#3d7a38"), null, 0.1f);
        c.matTierra = Texturas.Lit("Cap2Tierra", Texturas.C("#6a4a2a"), null, 0.1f);
        c.matMadera = Texturas.Lit("Cap2Madera", Texturas.C("#7a4a24"), null, 0.15f);
        c.matPaja = Texturas.Lit("Cap2Paja", Texturas.C("#b99440"), null, 0.1f);
        c.matJade = Texturas.Unlit("Cap2Jade", new Color(0.55f, 2.6f, 1.55f));
        c.matCocuyo = Texturas.Unlit("Cap2Brillo", new Color(2.8f, 2.1f, 0.6f));
        c.matTrenBlanco = Texturas.Lit("Cap2TrenBlanco", Texturas.C("#e9e6dc"), null, 0.4f);
        c.matTrenVerde = Texturas.Lit("Cap2TrenVerde", Texturas.C("#1b6a4a"), null, 0.3f);
        c.matPiedra = Texturas.Lit("Cap2Piedra", Texturas.C("#8a8470"), null, 0.1f);
        c.matMascara = Texturas.Lit("Cap2Mascara", Texturas.C("#c79a52"), null, 0.3f);
        c.matRojo = Texturas.Lit("Cap2Rojo", Texturas.C("#a02a1c"), null, 0.3f);
        c.matNegro = Texturas.Lit("Cap2Negro", Texturas.C("#1a1612"), null, 0.2f);
        c.matPlastico = Texturas.Lit("Cap2Plastico", Texturas.C("#3a9ad6"), null, 0.6f);
        c.matRed = Texturas.Lit("Cap2Red", Texturas.C("#8a9a5a"), null, 0.1f);
        c.matCuerda = Texturas.Lit("Cap2Cuerda", Texturas.C("#c4a76a"), null, 0.1f);
        c.matVidrio = Texturas.Lit("Cap2Vidrio", Texturas.C("#5fb08a"), null, 0.85f);
        ui.capitulo2 = c;
    }
}
