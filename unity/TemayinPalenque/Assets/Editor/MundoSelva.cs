using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Materiales del mundo (se crean una vez por construccion).</summary>
public static class Mat
{
    public static Material[] piedra, hojas;
    public static Material musgo, escalon, estuco, techoPiedra, vano, glifo, glifo2, madera, madera2, corteza, raiz, liana,
        roca, camino, hojaPalma, troncoPalma, helecho, oro, blanco, negro, concreto, metal, vidrio, amarillo, verdeTren, piso,
        asiento, cristalOscuro, luz, agua, aguaArriba, cascada, onda, particula, niebla, flores0, flores1, flores2, flores3, grava, tierraTunel, guacamaya, alaAzul, alaAmarilla, mariposa0, mariposa1;

    public static void Crear()
    {
        var C = (System.Func<string, Color>)Texturas.C;
        piedra = new[] {
            Texturas.Lit("Piedra1", C("#d6cdb2"), "piedra", 0.1f),
            Texturas.Lit("Piedra2", C("#c2b898"), "piedra", 0.1f),
            Texturas.Lit("Piedra3", C("#cfc9b6"), "piedra_lisa", 0.1f) };
        musgo = Texturas.Lit("Musgo", C("#4f8236"), "ruido", 0.05f);
        escalon = Texturas.Lit("Escalon", C("#ddd5bd"), "piedra_lisa", 0.1f);
        estuco = Texturas.Lit("Estuco", C("#b6553f"), "ruido", 0.15f);
        techoPiedra = Texturas.Lit("TechoTemplo", C("#a2987b"), "piedra", 0.1f);
        vano = Texturas.Lit("Vano", C("#16130f"), null, 0f);
        glifo = Texturas.Lit("Glifos", Color.white, "glifos", 0.1f);
        glifo2 = Texturas.Lit("Glifos2", Color.white, "glifos2", 0.1f);
        madera = Texturas.Lit("Madera", C("#9a6638"), "madera", 0.2f);
        madera2 = Texturas.Lit("Madera2", C("#71492a"), "madera", 0.2f);
        corteza = Texturas.Lit("Corteza", C("#8d6a4a"), "corteza", 0.05f);
        raiz = Texturas.Lit("Raiz", C("#6c4b30"), "corteza", 0.05f);
        liana = Texturas.Lit("Liana", C("#355f2a"), "ruido", 0.05f);
        hojas = new[] {
            Texturas.Lit("Hojas0", C("#2f8a3c"), "hojas", 0.12f),
            Texturas.Lit("Hojas1", C("#287a38"), "hojas", 0.12f),
            Texturas.Lit("Hojas2", C("#3d9d45"), "hojas", 0.12f),
            Texturas.Lit("Hojas3", C("#1f6b34"), "hojas", 0.12f),
            Texturas.Lit("Hojas4", C("#52ad4e"), "hojas", 0.12f) };
        hojaPalma = Texturas.DosCaras(Texturas.Lit("HojaPalma", C("#4c9a39"), "hojas", 0.15f));
        troncoPalma = Texturas.Lit("TroncoPalma", C("#9b8460"), "corteza", 0.05f);
        helecho = Texturas.DosCaras(Texturas.Lit("Helecho", C("#3f9a3f"), "hojas", 0.15f));
        roca = Texturas.Lit("Roca", C("#958a76"), "t_roca", 0.12f);
        camino = Texturas.Lit("Camino", C("#c2b89c"), "piedra_lisa", 0.08f);
        grava = Texturas.Lit("Grava", C("#a49b8a"), "t_grava", 0.05f);
        oro = Texturas.Lit("Oro", C("#ffc93a"), null, 0.78f, 0.9f, 1f, 1f, C("#5a3a00"));
        blanco = Texturas.Lit("BlancoTren", C("#f1efe8"), null, 0.65f, 0.1f);
        negro = Texturas.Lit("Negro", C("#222427"), "ruido", 0.3f, 0.2f);
        concreto = Texturas.Lit("Concreto", C("#d8d4cb"), "concreto", 0.15f);
        metal = Texturas.Lit("Metal", C("#8d949a"), null, 0.6f, 0.85f);
        vidrio = Texturas.Transparente("Vidrio", new Color(0.55f, 0.75f, 0.8f, 0.32f), 0.95f, 0.2f);
        cristalOscuro = Texturas.Transparente("CristalTren", new Color(0.08f, 0.14f, 0.18f, 0.55f), 0.95f, 0.3f);
        amarillo = Texturas.Lit("Amarillo", C("#f2c230"), "ruido", 0.3f);
        verdeTren = Texturas.Lit("VerdeTren", C("#1d7a5c"), null, 0.55f, 0.1f);
        piso = Texturas.Lit("PisoTren", C("#5d6166"), "concreto", 0.25f);
        asiento = Texturas.Lit("Asiento", C("#2f6f8f"), "ruido", 0.25f);
        luz = Texturas.Lit("Luz", C("#fff4d6"), null, 0.5f, 0f, 1f, 1f, C("#fff1c9") * 2.2f);
        flores0 = Texturas.Lit("Flor0", C("#e8344a"), null, 0.3f);
        flores1 = Texturas.Lit("Flor1", C("#f7c531"), null, 0.3f);
        flores2 = Texturas.Lit("Flor2", C("#b45ad8"), null, 0.3f);
        flores3 = Texturas.Lit("Flor3", C("#ff8a3d"), null, 0.3f);
        tierraTunel = Texturas.Lit("Ladera", C("#3e7a39"), "t_pasto2", 0.05f);
        guacamaya = Texturas.Lit("Guacamaya", C("#e0262f"), null, 0.35f);
        alaAzul = Texturas.DosCaras(Texturas.Lit("AlaAzul", C("#2266d6"), null, 0.35f));
        alaAmarilla = Texturas.Lit("AlaAmarilla", C("#ffcf24"), null, 0.35f);
        mariposa0 = Texturas.DosCaras(Texturas.Lit("Mariposa0", C("#ff9d1c"), null, 0.3f, 0f, 1f, 1f, C("#3a1c00")));
        mariposa1 = Texturas.DosCaras(Texturas.Lit("Mariposa1", C("#36b6ff"), null, 0.3f, 0f, 1f, 1f, C("#002a40")));

        agua = Texturas.Shader_("Agua", "Temayin/Agua");
        agua.SetTexture("_Normal", Texturas.T("agua_n"));
        agua.SetVector("_Flujo", new Vector4(0f, 0.05f, 0f, 0f));
        aguaArriba = Texturas.Shader_("AguaArroyo", "Temayin/Agua");
        aguaArriba.SetTexture("_Normal", Texturas.T("agua_n"));
        aguaArriba.SetVector("_Flujo", new Vector4(0f, 0.25f, 0f, 0f));
        aguaArriba.SetFloat("_Profundidad", 1.2f);
        cascada = Texturas.Shader_("Cascada", "Temayin/Cascada");
        cascada.SetTexture("_Chorros", Texturas.T("chorros"));
        cascada.SetColor("_Color", new Color(0.78f, 0.95f, 0.97f, 0.82f));
        cascada.SetFloat("_Brillo", 1.4f);
        onda = Texturas.Shader_("Onda", "Temayin/Onda");
        particula = Particulas("Gotas", new Color(0.92f, 0.98f, 1f, 0.9f));
        niebla = Particulas("Bruma", new Color(1f, 1f, 1f, 0.22f));
        AssetDatabase.SaveAssets();
    }

    static Material Particulas(string nombre, Color c)
    {
        var m = Texturas.Shader_(nombre, "Universal Render Pipeline/Particles/Unlit");
        m.SetTexture("_BaseMap", Texturas.T("punto"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }
}

/// <summary>Terreno, agua, cascada, templos, palacio, ruinas, puente y selva.</summary>
public static class MundoSelva
{
    public const float TAM = 320f, Y0 = -6f, ALTO = 72f;
    static System.Random R;
    static float rr(float a, float b) => a + (float)R.NextDouble() * (b - a);
    static T Pick<T>(T[] a) => a[R.Next(a.Length)];
    static float H(float x, float z) => Geo.BaseH(x, z);
    static Vector3 Normal(float x, float z)
    {
        const float e = 0.6f;
        return new Vector3(H(x - e, z) - H(x + e, z), 2f * e, H(x, z - e) - H(x, z + e)).normalized;
    }

    // ---------- datos del trazado (iguales a la version web) ----------
    public class Piramide { public float x, z, half0, shrink, tierH, w; public int tiers; public bool big;
        public float HalfTop => half0 - (tiers - 1) * shrink; public float TopH => tiers * tierH; public float D => half0 - HalfTop;
        public int N => Mathf.Max(1, Mathf.RoundToInt(D / 0.5f)); public float Tread => D / N; public float Rise => TopH / N;
        public float Bhx => HalfTop * 0.62f; public float Bhz => HalfTop * 0.42f; public float Bcz => -HalfTop * 0.25f; public float Bh => big ? 3.2f : 2.4f; }
    public static readonly Piramide[] PYRS = {
        new Piramide { x = 0, z = -22, tiers = 9, half0 = 14, shrink = 1f, tierH = 1f, w = 2f, big = true },
        new Piramide { x = -40, z = -6, tiers = 5, half0 = 8, shrink = 1f, tierH = 1f, w = 1.5f },
        new Piramide { x = 40, z = -12, tiers = 4, half0 = 7, shrink = 1.2f, tierH = 1f, w = 1.5f } };
    public static readonly Vector3 PAL = new Vector3(28f, 20f, 0f); // x, z (y sin usar)
    public const float PAL_HX = 10f, PAL_HZ = 6f, PAL_H = 1.2f;
    public const float ST_X0 = 41f, ST_X1 = 44.5f, ST_Z1 = Geo.CLIFF_Z + 12f, ST_TREAD = 0.75f, ST_RISE = 0.6f;
    public static readonly List<Vector4> PIEDRAS = new();   // x, z, r, top
    public const float BR_Z = 34f, BR_W = 1.25f;
    public static float BrX0 => Geo.RiverX(BR_Z) - 9.5f;
    public static float BrX1 => Geo.RiverX(BR_Z) + 9.5f;
    public static float BrDeck(float x)
    {
        float t = (x - BrX0) / (BrX1 - BrX0);
        return Mathf.Lerp(H(BrX0 - 0.3f, BR_Z), H(BrX1 + 0.3f, BR_Z), t) + 0.12f + 1.3f * Mathf.Sin(Mathf.PI * t);
    }

    static bool CercaEstructura(float x, float z, float pad)
    {
        foreach (var s in PYRS) if (Vector2.Distance(new Vector2(x, z), new Vector2(s.x, s.z)) < s.half0 * 1.42f + pad) return true;
        return Vector2.Distance(new Vector2(x, z), new Vector2(PAL.x, 20f)) < 16f + pad;
    }
    public static bool CercaRio(float x, float z, float w) => (z > Geo.CLIFF_Z - 2f ? Mathf.Abs(z) < 74f : x > Geo.PLAT_X - 2f) && Mathf.Abs(x - Geo.RiverX(z)) < w;
    public static bool CercaEstacion(float x, float z, float pad) => x > -67f - pad && x < -37f + pad && (Mathf.Abs(z) < 64f || Mathf.Abs(x - Geo.TRK_X) < 8f + pad);
    public static bool CercaCascada(float x, float z, float pad) =>
        Vector2.Distance(new Vector2(x, z), new Vector2(Geo.PoolX, Geo.POOL_Z)) < Geo.POOL_R + 3f + pad ||
        (Mathf.Abs(z - Geo.CLIFF_Z) < 3f + pad && x > Geo.PLAT_X - 3f) ||
        (x > ST_X0 - 2f - pad && x < ST_X1 + 2f + pad && z > Geo.CLIFF_Z - 2f && z < ST_Z1 + 2f);
    static bool CercaPuente(float x, float z) => Mathf.Abs(z - BR_Z) < 3f && x > BrX0 - 3f && x < BrX1 + 3f;
    static bool Mojado(float x, float z) => Geo.WaterY(x, z) > H(x, z) - 0.05f;
    public static bool Ocupado(float x, float z, float pad) => CercaEstructura(x, z, pad) || CercaEstacion(x, z, pad) || CercaCascada(x, z, pad) || CercaPuente(x, z) || Mojado(x, z);
    static bool Mirador(float x, float z, float pad) => Mathf.Abs(x - 50f) < 3f + pad && Mathf.Abs(z + 62f) < 3f + pad;

    public static void Construir(Transform raiz)
    {
        R = new System.Random(20261209);
        PIEDRAS.Clear();
        for (int i = 0; i < 6; i++) PIEDRAS.Add(new Vector4(Geo.RiverX(2f) - 5f + i * 2f, 2f + (i % 2 == 1 ? 0.35f : -0.35f), 0.85f, 0.15f + (i % 3) * 0.08f));
        Terreno(raiz);
        Agua(raiz);
        foreach (var p in PYRS) Templo(raiz, p);
        Palacio(raiz);
        RuinasYCaminos(raiz);
        Selva(raiz);
    }

    // ======================= terreno =======================
    static TerrainLayer Capa(string tex, float teja, Color? tinte = null)
    {
        var l = new TerrainLayer { diffuseTexture = Texturas.T(tex), normalMapTexture = Texturas.T(tex + "_n"), tileSize = new Vector2(teja, teja), normalScale = 1f, smoothness = 0.05f };
        if (tinte.HasValue) l.diffuseRemapMax = tinte.Value;
        AssetDatabase.CreateAsset(l, $"{Texturas.CARP_MAT}/Capa_{tex}.terrainlayer");
        return l;
    }

    static void Terreno(Transform raiz)
    {
        const int RES = 513;
        var td = new TerrainData();
        AssetDatabase.CreateAsset(td, "Assets/Generado/Terreno.asset");   // primero el asset: asi se guardan los mapas de capas
        td.heightmapResolution = RES;
        td.size = new Vector3(TAM, ALTO, TAM);
        var h = new float[RES, RES];
        for (int j = 0; j < RES; j++)
            for (int i = 0; i < RES; i++)
            {
                float x = -TAM / 2 + i * TAM / (RES - 1), z = -TAM / 2 + j * TAM / (RES - 1);
                h[j, i] = Mathf.Clamp01((H(x, z) - Y0) / ALTO);
            }
        td.SetHeights(0, 0, h);

        td.terrainLayers = new[] {
            Capa("t_pasto", 7f), Capa("t_pasto2", 8f), Capa("t_arena", 5f), Capa("t_roca", 9f) };
        const int AR = 512;
        td.alphamapResolution = AR;
        var a = new float[AR, AR, 4];
        for (int j = 0; j < AR; j++)
            for (int i = 0; i < AR; i++)
            {
                float u = (i + 0.5f) / AR, v = (j + 0.5f) / AR;
                float x = -TAM / 2 + u * TAM, z = -TAM / 2 + v * TAM, y = H(x, z);
                var n = Normal(x, z);
                float[] w = new float[4];
                float selva = Mathf.SmoothStep(0.35f, 0.65f, Texturas.Fbm(u, v, 12, 4, 99));
                w[0] = 1f - selva; w[1] = selva;
                void Pintar(int k, float f) { f = Mathf.Clamp01(f); for (int q = 0; q < 4; q++) w[q] *= 1f - f; w[k] += f; }
                Pintar(0, 0.8f * (1f - Geo.Smooth(24f, 36f, Vector2.Distance(new Vector2(x, z), Geo.PC))));
                bool cauce = (z < 76f && Mathf.Abs(x - Geo.RiverX(z)) < 13f) || Vector2.Distance(new Vector2(x, z), new Vector2(Geo.PoolX, Geo.POOL_Z)) < Geo.POOL_R + 5f;
                if (cauce && z > Geo.CLIFF_Z) Pintar(2, Geo.Smooth(Geo.WL + 1.6f, Geo.WL + 0.5f, y));
                if (z < Geo.CLIFF_Z && x > Geo.PLAT_X && Mathf.Abs(x - Geo.RiverX(z)) < 6f) Pintar(2, 1f - Geo.Smooth(3.5f, 6f, Mathf.Abs(x - Geo.RiverX(z))));
                Pintar(3, Geo.Smooth(0.2f, 0.4f, 1f - n.y));
                Pintar(2, 0.9f * (1f - Geo.Smooth(2.6f, 3.6f, Mathf.Abs(x - Geo.TRK_X))) * (1f - Geo.Smooth(124f, 128f, Mathf.Abs(z))));
                if (x > -58f && x < -44f && z > -3f && z < 53f) Pintar(2, 0.6f);
                for (int k = 0; k < 4; k++) a[j, i, k] = w[k];
            }
        td.SetAlphamaps(0, 0, a);

        // pasto en matas (detalles)
        td.SetDetailResolution(512, 16);
        td.detailPrototypes = new[] {
            new DetailPrototype { prototypeTexture = Texturas.T("pasto_detalle"), renderMode = DetailRenderMode.Grass, usePrototypeMesh = false,
                healthyColor = Texturas.C("#7fcf5a"), dryColor = Texturas.C("#a8b84a"), minWidth = 0.7f, maxWidth = 1.2f, minHeight = 0.35f, maxHeight = 0.8f, noiseSpread = 0.4f } };
        var d = new int[512, 512];
        for (int j = 0; j < 512; j++)
            for (int i = 0; i < 512; i++)
            {
                float x = -TAM / 2 + (i + 0.5f) * TAM / 512, z = -TAM / 2 + (j + 0.5f) * TAM / 512;
                float ab = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                if (ab > 110f) continue;
                if (Mojado(x, z) || H(x, z) < Geo.WL + 0.35f || CercaEstacion(x, z, -2f) || Mathf.Abs(x - Geo.TRK_X) < 4f) continue;
                if (CercaEstructura(x, z, -4f)) continue;
                var n = Normal(x, z);
                if (n.y < 0.8f) continue;
                if (Mathf.Abs(x) < 1.6f && z > -8f && z < 15f) continue;           // calzada de la plaza
                float plaza = Vector2.Distance(new Vector2(x, z), Geo.PC);
                float dens = plaza < 30f ? 1.2f : 3.2f;
                dens *= 0.55f + Texturas.Fbm(x / TAM + 0.5f, z / TAM + 0.5f, 16, 3, 5);
                d[j, i] = Mathf.RoundToInt(dens * (float)R.NextDouble() * 1.6f);
            }
        td.SetDetailLayer(0, 0, 0, d);
        td.wavingGrassAmount = 0.25f; td.wavingGrassSpeed = 0.4f; td.wavingGrassStrength = 0.35f; td.wavingGrassTint = Texturas.C("#d8f0b0");
        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();

        var go = Terrain.CreateTerrainGameObject(td);
        go.name = "Terreno";
        go.transform.SetParent(raiz, false);
        go.transform.position = new Vector3(-TAM / 2, Y0, -TAM / 2);
        var t = go.GetComponent<Terrain>();
        var mt = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")) { name = "TerrenoURP" };
        AssetDatabase.CreateAsset(mt, $"{Texturas.CARP_MAT}/TerrenoURP.mat");
        t.materialTemplate = mt;
        t.heightmapPixelError = 4f;
        t.basemapDistance = 180f;
        t.detailObjectDistance = 75f;
        t.detailObjectDensity = 1f;
        t.drawInstanced = true;
        t.shadowCastingMode = ShadowCastingMode.TwoSided;
        go.isStatic = true;
    }

    // ======================= agua y cascada =======================
    static Mesh Franja(float z0, float z1, float media, float paso, System.Func<float, float> centro)
    {
        int nz = Mathf.CeilToInt((z1 - z0) / paso), nx = Mathf.CeilToInt(media * 2 / paso);
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int j = 0; j <= nz; j++)
        {
            float z = Mathf.Lerp(z0, z1, j / (float)nz), cx = centro(z);
            for (int i = 0; i <= nx; i++) v.Add(new Vector3(cx - media + i * media * 2 / nx, 0f, z));
        }
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int q = j * (nx + 1) + i;
                tri.AddRange(new[] { q, q + nx + 1, q + 1, q + 1, q + nx + 1, q + nx + 2 });
            }
        var m = new Mesh { indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    public static Transform CascadaT;
    public static readonly List<Transform> RioT = new();

    static GameObject Pieza(string nombre, Mesh m, Material mat, Transform padre, Vector3 pos, Quaternion rot, bool sombras = false)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localRotation = rot;
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = sombras ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    static void Agua(Transform raiz)
    {
        var g = new GameObject("Agua").transform; g.SetParent(raiz, false);
        var rio = Mallas.Guardar(Franja(Geo.CLIFF_Z - 0.2f, 76f, 12f, 1f, Geo.RiverX), "rio");
        Pieza("Rio y poza", rio, Mat.agua, g, new Vector3(0f, Geo.WL, 0f), Quaternion.identity).GetComponent<MeshRenderer>().receiveShadows = true;
        var arroyo = Mallas.Guardar(Franja(-84f, Geo.CLIFF_Z - 0.6f, 5f, 0.8f, Geo.RiverX), "arroyo");
        Pieza("Arroyo de la meseta", arroyo, Mat.aguaArriba, g, new Vector3(0f, Geo.WU, 0f), Quaternion.identity);

        // cascada: dos capas de chorros y el borde redondeado arriba
        float alto = Geo.WU - Geo.WL + 0.3f;
        var cara = Mallas.Guardar(Mallas.Quad(7.2f, alto), "cascada");
        var cara2 = Mallas.Guardar(Mallas.Quad(5.4f, alto - 0.2f), "cascada2");
        CascadaT = Pieza("Cascada", cara, Mat.cascada, g, new Vector3(Geo.FallX, (Geo.WU + Geo.WL) / 2f, Geo.CLIFF_Z + 0.75f), Quaternion.Euler(-4f, 180f, 0f)).transform;
        Pieza("Cascada (frente)", cara2, Mat.cascada, g, new Vector3(Geo.FallX + 0.3f, (Geo.WU + Geo.WL) / 2f - 0.1f, Geo.CLIFF_Z + 1.05f), Quaternion.Euler(-6f, 180f, 0f));
        // labio del acantilado
        var lote = new Lote(g);
        foreach (int i in new[] { -4, -3, 3, 4 }) lote.Bola(1, 0.25f, 40 + i, Mat.roca, new Vector3(Geo.FallX + i * 1.15f, Geo.WU - 0.2f, Geo.CLIFF_Z - 0.3f), Quaternion.Euler(0, i * 40, 0), new Vector3(0.9f, 0.5f, 0.8f));
        lote.Construir("Labio");

        // fuentes de sonido del rio
        RioT.Clear();
        foreach (float z in new[] { -30f, 0f, 30f, 60f })
        {
            var s = new GameObject("Sonido rio").transform; s.SetParent(g, false);
            s.position = new Vector3(Geo.RiverX(z), Geo.WL + 0.3f, z); RioT.Add(s);
        }

        // bruma al pie de la cascada
        var ps = new GameObject("Bruma").AddComponent<ParticleSystem>();
        ps.transform.SetParent(g, false);
        ps.transform.position = new Vector3(Geo.FallX, Geo.WL + 0.4f, Geo.CLIFF_Z + 2.2f);
        ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 4f); main.maxParticles = 220; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(1, 1, 1, 0.35f); main.gravityModifier = -0.02f;
        var em = ps.emission; em.rateOverTime = 40f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(7f, 1.5f, 0.2f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(0, 1) });
        col.color = gr;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.4f));
        var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = Mat.niebla; pr.sortingFudge = -2;
    }

    // ======================= templos =======================
    static void Templo(Transform raiz, Piramide s)
    {
        var g = new GameObject(s.big ? "Templo de las Inscripciones" : "Templo").transform;
        g.SetParent(raiz, false); g.localPosition = new Vector3(s.x, 0f, s.z);
        var L = new Lote(g);
        for (int k = 0; k < s.tiers; k++)
        {
            float half = s.half0 - k * s.shrink, hh = (k + 1) * s.tierH;
            var m = Mat.piedra[k % 3];
            float top = Mathf.Min(half, s.HalfTop), hgt = hh + 3f, cy = (hh - 3f) / 2f, sideW = half - s.w;
            L.Caja(new Vector3(sideW, hgt, half * 2), new Vector3(-(s.w + sideW / 2), cy, 0), m);
            L.Caja(new Vector3(sideW, hgt, half * 2), new Vector3(s.w + sideW / 2, cy, 0), m);
            float zc0 = -half, zc1 = top;
            L.Caja(new Vector3(s.w * 2, hgt, zc1 - zc0), new Vector3(0, cy, (zc0 + zc1) / 2), m);
            L.Caja(new Vector3(half * 2 + 0.14f, 0.16f, half * 2 + 0.14f), new Vector3(0, hh - 0.08f, 0), Mat.piedra[(k + 1) % 3], col: false);
            if (k < s.tiers - 1)
                for (int j = 0; j < 9; j++)
                {
                    int side = R.Next(4); float t = rr(-half + 1, half - 1), w = rr(1.2f, 3.2f), ring = rr(0.15f, 0.85f) * s.shrink;
                    bool horiz = side < 2; int sg = side % 2 == 1 ? 1 : -1;
                    if (sg > 0 && Mathf.Abs(t) < s.w + 0.3f) continue;
                    float px = horiz ? t : sg * (half - ring), pz = horiz ? sg * (half - ring) : t;
                    L.Caja(new Vector3(horiz ? w : 0.5f, 0.06f, horiz ? 0.5f : w), new Vector3(px, hh + 0.03f, pz), Mat.musgo, col: false);
                }
        }
        for (int i = 0; i < s.N; i++)
        {
            float hh = (i + 1) * s.Rise;
            L.Caja(new Vector3(s.w * 2, hh + 3, s.Tread), new Vector3(0, (hh - 3) / 2, s.half0 - (i + 0.5f) * s.Tread), Mat.escalon, teja: 1f);
        }
        for (int sx = -1; sx <= 1; sx += 2)
            for (int i = 0; i < s.N; i += 2)
            {
                float hh = (i + 1) * s.Rise;
                L.Caja(new Vector3(0.3f, 0.3f, s.Tread * 2), new Vector3(sx * (s.w + 0.15f), hh + 0.15f, s.half0 - (i + 1) * s.Tread), Mat.piedra[2]);
            }
        float bw = s.Bhx * 2, bd = s.Bhz * 2, y0 = s.TopH;
        L.Caja(new Vector3(bw, s.Bh, bd), new Vector3(0, y0 + s.Bh / 2, s.Bcz), Mat.piedra[2]);
        L.Caja(new Vector3(bw + 0.2f, 0.35f, bd + 0.2f), new Vector3(0, y0 + s.Bh - 0.5f, s.Bcz), Mat.estuco, col: false);
        L.Caja(new Vector3(bw + 0.9f, 0.45f, bd + 0.9f), new Vector3(0, y0 + s.Bh + 0.22f, s.Bcz), Mat.techoPiedra);
        float cw = bw * 0.8f, ch = s.Bh * 0.65f, ccy = y0 + s.Bh + 0.45f + ch / 2;
        for (int i = 0; i < 5; i++) L.Caja(new Vector3(cw / 9, ch, 0.5f), new Vector3(-cw / 2 + cw / 9 * (i * 2 + 0.5f), ccy, s.Bcz), Mat.piedra[0]);
        L.Caja(new Vector3(cw, 0.3f, 0.5f), new Vector3(0, ccy - ch / 2 + 0.15f, s.Bcz), Mat.piedra[0]);
        L.Caja(new Vector3(cw, 0.3f, 0.5f), new Vector3(0, ccy + ch / 2 - 0.15f, s.Bcz), Mat.piedra[0]);
        L.Caja(new Vector3(cw, 0.25f, 0.5f), new Vector3(0, ccy, s.Bcz), Mat.piedra[0]);
        int nd = s.big ? 3 : 1;
        for (int i = 0; i < nd; i++) L.Caja(new Vector3(1.2f, 2f, 0.12f), new Vector3((i - (nd - 1) / 2f) * 2.3f, y0 + 1f, s.Bcz + s.Bhz + 0.03f), Mat.vano, col: false);
        for (int i = 0; i < nd + 1; i++)
        {
            float x = (i - nd / 2f) * 2.3f;
            if (Mathf.Abs(x) < bw / 2 - 0.3f) L.Caja(new Vector3(0.55f, 1.35f, 0.06f), new Vector3(x, y0 + 1.25f, s.Bcz + s.Bhz + 0.04f), Mat.glifo, col: false, teja: 1.35f);
        }
        // braseros a los lados de la escalinata
        for (int sx = -1; sx <= 1; sx += 2)
        {
            L.Cil(0.35f, 0.45f, 0.7f, 10, Mat.piedra[1], new Vector3(sx * (s.w + 1.2f), 0.35f, s.half0 + 1.0f), Quaternion.identity);
            L.Colision(new Vector3(0.8f, 0.7f, 0.8f), new Vector3(sx * (s.w + 1.2f), 0.35f, s.half0 + 1.0f), Quaternion.identity);
        }
        L.Construir(g.name);
    }

    static void Palacio(Transform raiz)
    {
        var g = new GameObject("Palacio").transform; g.SetParent(raiz, false); g.localPosition = new Vector3(PAL.x, 0f, 20f);
        var L = new Lote(g);
        float hx = PAL_HX, hz = PAL_HZ, h = PAL_H;
        L.Caja(new Vector3(hx * 2, h + 3, hz * 2), new Vector3(0, (h - 3) / 2, 0), Mat.piedra[1]);
        for (int i = 0; i < 3; i++) { float hh = (2 - i) * 0.4f; L.Caja(new Vector3(5, hh + 3, 0.55f), new Vector3(0, (hh - 3) / 2, hz + 0.275f + i * 0.55f), Mat.escalon, teja: 1f); }
        L.Caja(new Vector3(hx * 2, 3, 0.8f), new Vector3(0, h + 1.5f, -hz + 0.45f), Mat.piedra[0]);
        L.Caja(new Vector3(4, 7, 4), new Vector3(-hx + 2.5f, h + 3.5f, -hz + 2.5f), Mat.piedra[2]);
        L.Caja(new Vector3(5, 0.5f, 5), new Vector3(-hx + 2.5f, h + 7.25f, -hz + 2.5f), Mat.techoPiedra);
        foreach (float yy in new[] { 2.6f, 5f }) for (int sx = -1; sx <= 1; sx += 2)
                L.Caja(new Vector3(0.9f, 1.2f, 0.1f), new Vector3(-hx + 2.5f + sx * 1f, h + yy, -hz + 4.52f), Mat.vano, col: false);
        L.Caja(new Vector3(hx * 2, 0.35f, 10.8f), new Vector3(0, h + 3.2f + 0.17f, 0.3f), Mat.techoPiedra);
        L.Caja(new Vector3(hx * 2 + 0.1f, 0.4f, 0.3f), new Vector3(0, h + 2.95f, hz - 0.2f), Mat.estuco, col: false);
        for (int i = 0; i < 6; i++) L.Caja(new Vector3(1.1f, 1.4f, 0.06f), new Vector3(-7.5f + i * 3, h + 1.6f, -hz + 0.87f), Mat.glifo2, col: false, teja: 1.4f);
        foreach (float lx in new[] { -8f, -5.5f, -3f, 3f, 5.5f, 8f })
        {
            L.Cil(0.5f, 0.45f, 3f, 10, Mat.piedra[0], new Vector3(lx, h + 1.5f, hz - 1f), Quaternion.identity);
            L.Colision(new Vector3(0.9f, 3f, 0.9f), new Vector3(lx, h + 1.5f, hz - 1f), Quaternion.identity);
        }
        L.Construir("Palacio");
    }

    // ======================= caminos, estelas, ruinas, escalinata, vado, puente =======================
    static void Losa(Lote L, float x, float z, float ry, float w = 1.15f, float d = 1.6f)
    {
        L.Caja(new Vector3(w, 0.16f, d), new Vector3(x, H(x, z) + 0.02f, z), Mat.camino, ry, col: false, teja: 1.5f);
    }

    static void RuinasYCaminos(Transform raiz)
    {
        var g = new GameObject("Ruinas y caminos").transform; g.SetParent(raiz, false);
        var L = new Lote(g);
        for (float z = 14f; z > -7.5f; z -= 1.35f) L.Caja(new Vector3(1.7f, 0.16f, 1.15f), new Vector3(rr(-0.12f, 0.12f), 0.02f, z), Mat.camino, rr(-5, 5), col: false, teja: 1.5f);
        Vector2[] pts = { new(-1.5f, 4), new(-14, 7), new(-28, 9.2f), new(-40, 10), new(-45.2f, 10.3f) };
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector2 a = pts[i], b = pts[i + 1]; int n = Mathf.CeilToInt(Vector2.Distance(a, b) / 1.35f);
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)n, x = Mathf.Lerp(a.x, b.x, t) + rr(-0.15f, 0.15f), z = Mathf.Lerp(a.y, b.y, t) + rr(-0.15f, 0.15f);
                Losa(L, x, z, Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg + 90f + rr(-6, 6));
            }
        }
        for (int k = 0; k < 40; k++)
        {
            float t = k / 39f, x = Mathf.Lerp(14f, ST_X0 + 1.5f, t) + Mathf.Sin(t * 5f) * 2f, z = Mathf.Lerp(-36f, ST_Z1 + 1.5f, t);
            Losa(L, x, z, Mathf.Atan2(ST_X0 - 14f, ST_Z1 + 36f) * Mathf.Rad2Deg + rr(-8, 8), 1.1f, 1.5f);
        }
        // escalinata a la meseta
        float sx = (ST_X0 + ST_X1) / 2f, sw = ST_X1 - ST_X0;
        int ns = Mathf.CeilToInt(Geo.PLAT_H / ST_RISE);
        for (int i = 0; i < ns; i++)
        {
            float hh = Mathf.Min(Geo.PLAT_H, (i + 1) * ST_RISE), zc = ST_Z1 - (i + 0.5f) * ST_TREAD;
            L.Caja(new Vector3(sw, hh + 4, ST_TREAD), new Vector3(sx, (hh - 4) / 2, zc), Mat.escalon, teja: 1f);
            for (int s = -1; s <= 1; s += 2) L.Caja(new Vector3(0.4f, hh + 4.5f, ST_TREAD), new Vector3(sx + s * (sw / 2 + 0.2f), (hh + 0.5f - 4) / 2, zc), Mat.piedra[1]);
        }
        // estelas con glifos alrededor de la plaza
        foreach (var e in new[] { new Vector3(-9, 0, 0.3f), new Vector3(9, 0, -0.3f), new Vector3(-20, -10, 0.9f), new Vector3(20, -10, -0.9f), new Vector3(14, 14, -0.5f), new Vector3(-24, 12, 0.6f) })
        {
            float y = H(e.x, e.y), ry = e.z * Mathf.Rad2Deg;
            L.Caja(new Vector3(1.2f, 3.2f, 0.5f), new Vector3(e.x, y + 1.6f, e.y), R.Next(2) == 0 ? Mat.glifo : Mat.glifo2, ry, teja: 1.6f);
            L.Caja(new Vector3(1.6f, 0.4f, 1f), new Vector3(e.x, y + 0.2f, e.y), Mat.piedra[1], ry);
            L.Caja(new Vector3(1.3f, 0.12f, 0.6f), new Vector3(e.x, y + 3.26f, e.y), Mat.musgo, ry, col: false);
        }
        // ruinas: muros caidos y tambores de columna
        for (int i = 0, n = 0; n < 18 && i < 900; i++)
        {
            float x = rr(-62, 62), z = rr(-62, 62), dp = Vector2.Distance(new Vector2(x, z), Geo.PC);
            if (dp < 26 || dp > 58 || Ocupado(x, z, 2) || CercaRio(x, z, 10)) continue;
            float y = H(x, z); n++;
            if (R.NextDouble() < 0.55)
            {
                float w = rr(2, 4), hh = rr(0.8f, 1.8f), ry = rr(0, 180);
                L.Caja(new Vector3(w, hh, 0.8f), new Vector3(x, y + hh / 2 - 0.1f, z), Pick(Mat.piedra), ry);
                L.Caja(new Vector3(w * 0.7f, 0.1f, 0.8f), new Vector3(x, y + hh, z), Mat.musgo, ry, col: false);
                for (int k = 0; k < 3; k++) L.Caja(new Vector3(rr(0.4f, 0.8f), rr(0.3f, 0.5f), rr(0.4f, 0.7f)), new Vector3(x + rr(-1.8f, 1.8f), y + 0.15f, z + rr(-1.2f, 1.2f)), Pick(Mat.piedra), rr(0, 180));
            }
            else
                for (int k = 0; k < 3; k++)
                {
                    var p = new Vector3(x + k * 1.05f * Mathf.Cos(i), y + 0.45f, z + k * 1.05f * Mathf.Sin(i));
                    var rot = Quaternion.Euler(0, -i * Mathf.Rad2Deg, 90f);
                    L.Cil(0.45f, 0.45f, 1f, 10, Pick(Mat.piedra), p, rot);
                    L.Colision(new Vector3(0.9f, 0.9f, 0.9f), p, Quaternion.Euler(0, -i * Mathf.Rad2Deg, 0));
                }
        }
        // piedras del vado
        foreach (var s in PIEDRAS)
        {
            float top = s.w, alto = 4f;
            L.Cil(s.z, s.z * 1.1f, alto, 9, Mat.roca, new Vector3(s.x, top - alto / 2, s.y), Quaternion.Euler(0, rr(0, 90), 0));
            L.Colision(new Vector3(s.z * 1.5f, alto, s.z * 1.5f), new Vector3(s.x, top - alto / 2, s.y), Quaternion.Euler(0, 45, 0));
        }
        // puente de madera en arco
        const int NB = 26;
        for (int i = 0; i < NB; i++)
        {
            float xa = Mathf.Lerp(BrX0, BrX1, i / (float)NB), xb = Mathf.Lerp(BrX0, BrX1, (i + 1) / (float)NB), ya = BrDeck(xa), yb = BrDeck(xb);
            float ang = Mathf.Atan2(yb - ya, xb - xa) * Mathf.Rad2Deg, len = Vector2.Distance(new Vector2(xa, ya), new Vector2(xb, yb));
            L.Caja(new Vector3(len + 0.04f, 0.16f, BR_W * 2 + 0.2f), new Vector3((xa + xb) / 2, (ya + yb) / 2 - 0.08f, BR_Z), i % 2 == 1 ? Mat.madera : Mat.madera2, 0, 0, ang, teja: 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                L.Caja(new Vector3(len + 0.02f, 0.1f, 0.1f), new Vector3((xa + xb) / 2, (ya + yb) / 2 + 0.95f, BR_Z + s * (BR_W + 0.05f)), Mat.madera2, 0, 0, ang, col: false);
                if (i % 3 == 0) L.Caja(new Vector3(0.14f, 1f, 0.14f), new Vector3(xa, ya + 0.45f, BR_Z + s * (BR_W + 0.05f)), Mat.madera2, col: false);
                if (i > 2 && i < NB - 3) L.Colision(new Vector3(len, 1.2f, 0.12f), new Vector3((xa + xb) / 2, (ya + yb) / 2 + 0.6f, BR_Z + s * (BR_W + 0.08f)), Quaternion.Euler(0, 0, ang));
            }
            if (i % 6 == 3) for (int s = -1; s <= 1; s += 2) L.Caja(new Vector3(0.3f, 4, 0.3f), new Vector3(xa, ya - 2.1f, BR_Z + s * (BR_W - 0.2f)), Mat.madera2);
        }
        // mirador en la meseta
        {
            float mx = 50, mz = -62, my = H(mx, mz);
            L.Caja(new Vector3(5, 0.3f, 4), new Vector3(mx, my + 0.15f, mz), Mat.piedra[2]);
            foreach (var dd in new[] { new Vector2(-2.3f, -1.8f), new Vector2(2.3f, -1.8f), new Vector2(-2.3f, 1.8f), new Vector2(2.3f, 1.8f) })
                L.Caja(new Vector3(0.25f, 3f, 0.25f), new Vector3(mx + dd.x, my + 1.5f, mz + dd.y), Mat.madera2);
            L.Caja(new Vector3(5.8f, 0.25f, 4.8f), new Vector3(mx, my + 3.1f, mz), Mat.madera, 0, 4f);
            L.Caja(new Vector3(5.2f, 0.18f, 4.2f), new Vector3(mx, my + 3.35f, mz), Mat.hojaPalma, col: false);
        }
        // rocas al pie del acantilado (lo esconden y le dan forma)
        for (float x = Geo.PLAT_X - 3f; x < 80f; x += rr(1.3f, 1.9f))
        {
            if (Mathf.Abs(x - Geo.FallX) < 4.2f || (x > ST_X0 - 0.9f && x < ST_X1 + 0.9f)) continue;
            float pie = Mathf.Min(H(x, Geo.CLIFF_Z + 1.2f), 1.5f);
            for (float y = pie - 0.6f; y < pie + 2.2f; y += rr(1.2f, 1.8f))
            {
                float s = rr(1.0f, 1.6f);
                L.Bola(1, 0.3f, R.Next(), Mat.roca, new Vector3(x + rr(-0.4f, 0.4f), y, Geo.CLIFF_Z - 0.95f + rr(-0.2f, 0.2f)), Quaternion.Euler(rr(0, 360), rr(0, 360), rr(0, 360)), new Vector3(s * 1.1f, s * 1.05f, s * 0.75f));
            }
        }
        for (int i = 0; i < 10; i++)
        {
            float a = rr(-2.2f, 0.9f), r = Geo.POOL_R + rr(0.5f, 2.5f);
            float x = Geo.PoolX + Mathf.Cos(a) * r, z = Geo.POOL_Z + Mathf.Sin(a) * r * 0.9f;
            float s = rr(0.8f, 1.8f);
            L.Bola(1, 0.3f, R.Next(), Mat.roca, new Vector3(x, H(x, z) + s * 0.2f, z), Quaternion.Euler(0, rr(0, 360), 0), new Vector3(s * 1.3f, s * 0.8f, s));
            L.Colision(new Vector3(s * 1.4f, s * 1f, s * 1.2f), new Vector3(x, H(x, z) + s * 0.1f, z), Quaternion.identity);
        }
        L.Construir("Ruinas");
    }

    // ======================= selva =======================
    class Trozos
    {
        readonly Dictionary<Vector2Int, Lote> lotes = new();
        readonly Transform padre; readonly string nombre;
        public Trozos(Transform p, string n) { padre = p; nombre = n; }
        public Lote En(float x, float z)
        {
            var k = new Vector2Int(Mathf.FloorToInt(x / 64f), Mathf.FloorToInt(z / 64f));
            if (!lotes.TryGetValue(k, out var l))
            {
                var g = new GameObject($"{nombre} {k.x},{k.y}").transform; g.SetParent(padre, false);
                lotes[k] = l = new Lote(g);
            }
            return l;
        }
        public void Construir() { foreach (var kv in lotes) kv.Value.Construir($"{nombre}_{kv.Key.x}_{kv.Key.y}"); }
    }

    static void Arbol(Lote L, float x, float z, float alto, float r, int copas, bool raices)
    {
        float gy = H(x, z);
        L.Cil(r * 1f, r * 0.55f, alto, 8, Mat.corteza, new Vector3(x, gy + alto / 2 - 0.3f, z), Quaternion.Euler(0, rr(0, 360), 0));
        L.Capsula(new Vector3(x, gy + 2.5f, z), r * 0.9f + 0.1f, 5f);
        if (raices)
            for (int k = 0; k < 4; k++)
            {
                float a = k * 90f + rr(-18, 18);
                var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                L.Caja(new Vector3(0.25f, 1.6f, 1.4f), new Vector3(x, gy + 0.5f, z) + d * (r * 0.9f + 0.35f), Mat.raiz, a, 0, 0, col: false, teja: 1f);
            }
        // ramas principales hacia las copas
        for (int k = 0; k < copas; k++)
        {
            float a = rr(0, Mathf.PI * 2), rd = k == 0 ? 0f : rr(2f, 4.2f), rs = rr(3.4f, 5.4f) * (alto / 15f);
            var c = new Vector3(x + Mathf.Cos(a) * rd, gy + alto + rr(-1.2f, 1.6f), z + Mathf.Sin(a) * rd);
            L.Bola(1, 0.22f, R.Next(), Pick(Mat.hojas), c, Quaternion.Euler(0, rr(0, 360), 0), new Vector3(rs, rs * rr(0.55f, 0.75f), rs));
            if (rd > 0f)
            {
                var b = new Vector3(x, gy + alto - 2.5f, z); var dir = c - b;
                L.Cil(0.25f, 0.15f, dir.magnitude, 6, Mat.corteza, (b + c) / 2, Quaternion.FromToRotation(Vector3.up, dir));
            }
        }
        for (int k = 0; k < 2; k++)
        {
            if (R.NextDouble() < 0.4) continue;
            float a = rr(0, Mathf.PI * 2), rd = rr(1.5f, 3.2f), len = rr(4, 9);
            L.Cil(0.05f, 0.05f, len, 4, Mat.liana, new Vector3(x + Mathf.Cos(a) * rd, gy + alto - 1.2f - len / 2, z + Mathf.Sin(a) * rd), Quaternion.Euler(rr(-5, 5), 0, rr(-5, 5)));
        }
    }

    static void Palma(Lote L, float x, float z)
    {
        float gy = H(x, z), alto = rr(6f, 9f), inc = rr(-12, 12), ry = rr(0, 360);
        Vector3 p = new Vector3(x, gy - 0.2f, z), arriba = Quaternion.Euler(inc * 0.5f, ry, inc) * Vector3.up;
        int seg = 6;
        for (int i = 0; i < seg; i++)
        {
            var d = Quaternion.Euler(inc * i / seg, ry, inc * i / seg) * Vector3.up;
            float l = alto / seg;
            L.Cil(0.26f - i * 0.02f, 0.24f - i * 0.02f, l + 0.05f, 7, Mat.troncoPalma, p + d * l / 2, Quaternion.FromToRotation(Vector3.up, d));
            p += d * l;
        }
        L.Capsula(new Vector3(x, gy + 2f, z), 0.35f, 4f);
        for (int k = 0; k < 9; k++)
        {
            float a = k * 40f + rr(-10, 10);
            var rot = Quaternion.Euler(0, a, 0) * Quaternion.Euler(rr(18, 38), 0, 0);
            L.Caja(new Vector3(0.9f, 0.04f, 3.6f), p + rot * new Vector3(0, 0, 1.6f) + Vector3.down * 0.3f, Mat.hojaPalma, (rot.eulerAngles.y), rot.eulerAngles.x, 0, col: false, teja: 3.6f);
        }
        L.Bola(1, 0.1f, 3, Mat.troncoPalma, p, Quaternion.identity, Vector3.one * 0.45f);
    }

    static void Selva(Transform raiz)
    {
        var g = new GameObject("Selva").transform; g.SetParent(raiz, false);
        var arboles = new Trozos(g, "Arboles");
        var lista = new List<Vector2>();
        bool Libre(float x, float z, float d) { foreach (var t in lista) if ((t - new Vector2(x, z)).sqrMagnitude < d * d) return false; return true; }
        // selva caminable
        for (int tries = 0, n = 0; n < 280 && tries < 9000; tries++)
        {
            float x = rr(-74, 74), z = rr(-74, 74);
            if (Vector2.Distance(new Vector2(x, z), Geo.PC) < 38 || Ocupado(x, z, 4) || CercaRio(x, z, 9.5f) || Mirador(x, z, 2) || !Libre(x, z, 3.6f)) continue;
            if (z < Geo.CLIFF_Z + 2f && z > Geo.CLIFF_Z - 3f) continue;
            lista.Add(new Vector2(x, z)); n++;
            Arbol(arboles.En(x, z), x, z, rr(11, 19), rr(0.7f, 1.1f), 4, true);
        }
        // selva lejana (fuera del area de juego, sobre las lomas)
        for (int tries = 0, n = 0; n < 420 && tries < 9000; tries++)
        {
            float x = rr(-150, 150), z = rr(-150, 150);
            float m = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            if (m < 79f || Mathf.Abs(x - Geo.TRK_X) < 9f || !Libre(x, z, 5f)) continue;
            lista.Add(new Vector2(x, z)); n++;
            Arbol(arboles.En(x, z), x, z, rr(12, 20), rr(0.8f, 1.2f), 3, false);
        }
        arboles.Construir();

        var bajo = new Trozos(g, "Sotobosque");
        // palmas en las orillas y en la meseta
        for (int i = 0, n = 0; n < 34 && i < 4000; i++)
        {
            float z = rr(-50, 68), side = R.NextDouble() < 0.5 ? -1 : 1, x = Geo.RiverX(z) + side * rr(9.5f, 13f);
            if (x > 74 || Ocupado(x, z, 1) || !Libre(x, z, 4f)) continue;
            lista.Add(new Vector2(x, z)); n++; Palma(bajo.En(x, z), x, z);
        }
        for (int i = 0, n = 0; n < 8 && i < 1000; i++)
        {
            float z = rr(-74, -60), x = rr(44, 74);
            if (Mathf.Abs(x - Geo.RiverX(z)) < 6 || Mirador(x, z, 2) || !Libre(x, z, 4f)) continue;
            lista.Add(new Vector2(x, z)); n++; Palma(bajo.En(x, z), x, z);
        }
        // arbustos, helechos, flores y rocas
        for (int i = 0, n = 0; n < 420 && i < 9000; i++)
        {
            float x = rr(-76, 76), z = rr(-76, 76);
            float dp = Vector2.Distance(new Vector2(x, z), Geo.PC);
            if (dp < 27 || Ocupado(x, z, 1) || CercaRio(x, z, 8f) || Mirador(x, z, 1) || !Libre(x, z, 1.4f)) continue;
            n++;
            var L = bajo.En(x, z); float y = H(x, z);
            int tipo = R.Next(10);
            if (tipo < 4)
            {
                float s = rr(0.9f, 1.8f);
                L.Bola(1, 0.25f, R.Next(), Pick(Mat.hojas), new Vector3(x, y + s * 0.35f, z), Quaternion.Euler(0, rr(0, 360), 0), new Vector3(s * 1.2f, s * 0.8f, s * 1.2f));
            }
            else if (tipo < 7)
            {
                int hojasN = 7; float ry = rr(0, 360), l = rr(0.9f, 1.5f);
                for (int k = 0; k < hojasN; k++)
                {
                    var rot = Quaternion.Euler(0, ry + k * 360f / hojasN, 0) * Quaternion.Euler(-rr(25, 45), 0, 0);
                    L.Caja(new Vector3(0.35f, 0.03f, l), new Vector3(x, y + 0.2f, z) + rot * new Vector3(0, 0, l / 2), Mat.helecho, rot.eulerAngles.y, rot.eulerAngles.x, 0, col: false, teja: l);
                }
            }
            else if (tipo < 9)
            {
                var fm = R.Next(4) switch { 0 => Mat.flores0, 1 => Mat.flores1, 2 => Mat.flores2, _ => Mat.flores3 };
                for (int k = 0; k < 5; k++)
                {
                    float fx = x + rr(-0.7f, 0.7f), fz = z + rr(-0.7f, 0.7f), fh = rr(0.35f, 0.7f);
                    L.Cil(0.02f, 0.02f, fh, 4, Mat.liana, new Vector3(fx, y + fh / 2, fz), Quaternion.identity);
                    L.Bola(0, 0.2f, R.Next(), fm, new Vector3(fx, y + fh, fz), Quaternion.Euler(0, rr(0, 360), 0), Vector3.one * rr(0.12f, 0.2f));
                }
                L.Bola(1, 0.25f, R.Next(), Mat.hojas[4], new Vector3(x, y + 0.15f, z), Quaternion.identity, new Vector3(0.9f, 0.4f, 0.9f));
            }
            else
            {
                float s = rr(0.5f, 1.4f);
                L.Bola(1, 0.3f, R.Next(), Mat.roca, new Vector3(x, y + s * 0.25f, z), Quaternion.Euler(rr(0, 30), rr(0, 360), 0), new Vector3(s * 1.3f, s * 0.8f, s));
                if (s > 0.9f) L.Colision(new Vector3(s * 1.6f, s * 1f, s * 1.3f), new Vector3(x, y + s * 0.2f, z), Quaternion.identity);
            }
        }
        // juncos en las orillas
        for (int i = 0, n = 0; n < 120 && i < 4000; i++)
        {
            float z = rr(-40, 70), x = Geo.RiverX(z) + (R.NextDouble() < 0.5 ? -1 : 1) * rr(5.5f, 9.5f), y = H(x, z);
            if (y < Geo.WL - 0.25f || y > Geo.WL + 0.8f || CercaPuente(x, z) || Ocupado(x, z, 0) && !Mojado(x, z)) continue;
            n++;
            var L = bajo.En(x, z);
            for (int k = 0; k < 4; k++)
            {
                float jh = rr(0.8f, 1.6f);
                L.Cil(0.03f, 0.01f, jh, 4, Mat.hojas[3], new Vector3(x + rr(-0.3f, 0.3f), y + jh / 2, z + rr(-0.3f, 0.3f)), Quaternion.Euler(rr(-10, 10), 0, rr(-10, 10)));
            }
        }
        bajo.Construir();
    }
}
