using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>Estacion Palenque del Tren Maya: anden, edificio, marquesina, vias, tuneles y el tren abordable.</summary>
public static class MundoEstacion
{
    const float PX0 = Geo.TRK_X + 1.75f, PX1 = -46f, PZ0 = 0f, PZ1 = 50f, PH = 1f;
    const float BX0 = -46f, BX1 = -39f, BZ0 = 14f, BZ1 = 36f, BH = 5.2f;
    public static readonly float[] BANCAS = { 6f, 12f, 40f, 46f };
    public const int CAPA_TECHO = 8;

    public static Font Fuente => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    public static Text Letrero(Transform padre, string nombre, Vector3 pos, Quaternion rot, Vector2 tam, string texto, int tamLetra, Color fondo, TextAnchor ancla = TextAnchor.MiddleCenter)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = tam * 100f; rt.localScale = Vector3.one * 0.01f;
        rt.localPosition = pos; rt.localRotation = rot;
        var bg = new GameObject("Fondo", typeof(RectTransform)); bg.transform.SetParent(go.transform, false);
        var im = bg.AddComponent<Image>(); im.color = fondo;
        Estirar((RectTransform)bg.transform, 0f);
        var tx = new GameObject("Texto", typeof(RectTransform)); tx.transform.SetParent(go.transform, false);
        var t = tx.AddComponent<Text>(); t.font = Fuente; t.fontSize = tamLetra; t.alignment = ancla; t.color = Color.white; t.supportRichText = true; t.text = texto;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        Estirar((RectTransform)tx.transform, Mathf.Min(18f, tam.y * 100f * 0.08f));
        return t;
    }

    public static void Estirar(RectTransform r, float margen)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(margen, margen); r.offsetMax = new Vector2(-margen, -margen);
    }

    public static readonly List<Text> Tableros = new();

    public static void Construir(Transform raiz)
    {
        Tableros.Clear();
        var g = new GameObject("Estacion Palenque").transform; g.SetParent(raiz, false);
        var L = new Lote(g);
        // anden y escalon perimetral
        L.Caja(new Vector3(PX1 - PX0, PH + 1f, PZ1 - PZ0), new Vector3((PX0 + PX1) / 2, (PH - 1f) / 2, (PZ0 + PZ1) / 2), Mat.concreto, teja: 2f);
        L.Caja(new Vector3(PX1 + 1f - PX0, 1.5f, PZ1 - PZ0 + 2f), new Vector3((PX0 + PX1 + 1f) / 2, -0.25f, (PZ0 + PZ1) / 2), Mat.piedra[2]);
        L.Caja(new Vector3(0.45f, 0.02f, PZ1 - PZ0), new Vector3(PX0 + 0.45f, PH + 0.01f, (PZ0 + PZ1) / 2), Mat.amarillo, col: false);
        L.Caja(new Vector3(0.12f, 0.2f, PZ1 - PZ0), new Vector3(PX0 + 0.06f, PH - 0.1f, (PZ0 + PZ1) / 2), Mat.amarillo, col: false);
        // rampas en las puntas del anden
        foreach (float s in new[] { -1f, 1f })
        {
            float zc = s < 0 ? PZ0 - 2.4f : PZ1 + 2.4f;
            float ang = Mathf.Atan2(PH, 5f) * Mathf.Rad2Deg;
            L.Caja(new Vector3(3.5f, 0.3f, 5.1f), new Vector3(-48.5f, PH / 2 - 0.12f, zc), Mat.concreto, 0f, s < 0 ? -ang : ang, 0f);
        }
        // edificio de la estacion
        L.Caja(new Vector3(BX1 - BX0, BH, BZ1 - BZ0), new Vector3((BX0 + BX1) / 2, BH / 2, (BZ0 + BZ1) / 2), Mat.piedra[2]);
        L.Caja(new Vector3(BX1 - BX0 + 1.6f, 0.45f, BZ1 - BZ0 + 1.6f), new Vector3((BX0 + BX1) / 2, BH + 0.22f, (BZ0 + BZ1) / 2), Mat.madera2);
        L.Caja(new Vector3(BX1 - BX0 + 0.3f, 0.5f, BZ1 - BZ0 + 0.3f), new Vector3((BX0 + BX1) / 2, BH - 0.6f, (BZ0 + BZ1) / 2), Mat.estuco, col: false);
        for (int i = 0; i < 6; i++)
        {
            float z = BZ0 + 2f + i * 3.6f;
            L.Caja(new Vector3(0.08f, 2.6f, 2.6f), new Vector3(BX0 - 0.03f, PH + 1.6f, z + 0.9f), Mat.vidrio, col: false);
            L.Caja(new Vector3(0.14f, 2.8f, 0.14f), new Vector3(BX0 - 0.05f, PH + 1.6f, z - 0.45f), Mat.madera2, col: false);
        }
        L.Caja(new Vector3(0.1f, 0.8f, 18f), new Vector3(BX0 - 0.06f, BH - 1.3f, (BZ0 + BZ1) / 2), Mat.glifo, col: false, teja: 0.8f);
        // marquesina
        for (float z = 3f; z <= 47f; z += 6f)
        {
            L.Cil(0.16f, 0.16f, 6.75f, 10, Mat.madera2, new Vector3(-51.2f, PH + 3.375f, z), Quaternion.identity);
            L.Colision(new Vector3(0.34f, 6.75f, 0.34f), new Vector3(-51.2f, PH + 3.375f, z), Quaternion.identity);
            L.Caja(new Vector3(9.8f, 0.25f, 0.25f), new Vector3(-51.1f, 7.55f, z), Mat.madera2, col: false);
            L.Caja(new Vector3(0.18f, 0.08f, 0.18f), new Vector3(-53.8f, 7.38f, z), Mat.luz, col: false);
            L.Caja(new Vector3(0.18f, 0.08f, 0.18f), new Vector3(-48.6f, 7.38f, z), Mat.luz, col: false);
        }
        L.Caja(new Vector3(10.4f, 0.3f, 48f), new Vector3(-51.1f, 7.8f, 25f), Mat.madera, 0f, 0f, 3f, teja: 2f);
        L.Caja(new Vector3(10.8f, 0.12f, 48.4f), new Vector3(-51.1f, 8.0f, 25f), Mat.verdeTren, 0f, 0f, 3f, col: false);
        // bancas
        foreach (float z in BANCAS)
        {
            L.Caja(new Vector3(0.64f, 0.1f, 2.4f), new Vector3(-49.2f, PH + 0.45f, z), Mat.madera, teja: 1f);
            L.Caja(new Vector3(0.1f, 0.5f, 2.4f), new Vector3(-48.9f, PH + 0.75f, z), Mat.madera, col: false, teja: 1f);
            foreach (float dz in new[] { -1f, 1f }) L.Caja(new Vector3(0.5f, 0.45f, 0.08f), new Vector3(-49.2f, PH + 0.22f, z + dz), Mat.metal, col: false);
            L.Colision(new Vector3(0.64f, 0.5f, 2.4f), new Vector3(-49.2f, PH + 0.25f, z), Quaternion.identity);
        }
        // macetas con plantas y botes
        foreach (float z in new[] { 1.5f, 18f, 32f, 48.5f })
        {
            L.Cil(0.45f, 0.35f, 0.7f, 10, Mat.estuco, new Vector3(-47f, PH + 0.35f, z), Quaternion.identity);
            L.Colision(new Vector3(0.8f, 0.7f, 0.8f), new Vector3(-47f, PH + 0.35f, z), Quaternion.identity);
            L.Bola(1, 0.25f, (int)z, Mat.hojas[2], new Vector3(-47f, PH + 1.1f, z), Quaternion.identity, new Vector3(0.7f, 0.8f, 0.7f));
        }
        // balasto, durmientes y rieles
        L.Caja(new Vector3(4.2f, 0.5f, 250f), new Vector3(Geo.TRK_X, 0f, 0f), Mat.grava, teja: 2f);
        var dur = new Lote(g, false);
        for (float z = -124.5f; z < 125f; z += 0.65f) dur.Caja(new Vector3(2.6f, 0.12f, 0.24f), new Vector3(Geo.TRK_X, 0.3f, z), Mat.madera2, col: false, teja: 1f);
        foreach (float s in new[] { -0.72f, 0.72f })
        {
            dur.Caja(new Vector3(0.08f, 0.14f, 250f), new Vector3(Geo.TRK_X + s, 0.43f, 0f), Mat.metal, col: false);
            dur.Caja(new Vector3(0.16f, 0.04f, 250f), new Vector3(Geo.TRK_X + s, 0.37f, 0f), Mat.negro, col: false);
        }
        dur.Construir("Via", false);
        // reja en el lado opuesto de la via
        for (float z = -60f; z <= 60f; z += 2.5f)
        {
            L.Caja(new Vector3(0.1f, 1.2f, 0.1f), new Vector3(Geo.TRK_X - 3.2f, 0.6f, z), Mat.metal, col: false);
            if (z < 60f) L.Caja(new Vector3(0.05f, 0.05f, 2.5f), new Vector3(Geo.TRK_X - 3.2f, 1.1f, z + 1.25f), Mat.metal, col: false);
        }
        L.Colision(new Vector3(0.2f, 2f, 120f), new Vector3(Geo.TRK_X - 3.2f, 1f, 0f), Quaternion.identity);
        // tuneles
        foreach (int s in new[] { -1, 1 })
        {
            float z0 = s * 66f, z1 = s * 124f, zm = (z0 + z1) / 2, lz = Mathf.Abs(z1 - z0);
            L.Caja(new Vector3(0.8f, 6.6f, lz), new Vector3(Geo.TRK_X - 2.9f, 3.1f, zm), Mat.piedra[1]);
            L.Caja(new Vector3(0.8f, 6.6f, lz), new Vector3(Geo.TRK_X + 2.9f, 3.1f, zm), Mat.piedra[1]);
            L.Caja(new Vector3(6.6f, 0.6f, lz), new Vector3(Geo.TRK_X, 6.4f, zm), Mat.piedra[1]);
            L.Caja(new Vector3(14f, 4.2f, lz + 2f), new Vector3(Geo.TRK_X, 8.7f, zm + s), Mat.tierraTunel, col: false, teja: 6f);
            for (int k = 0; k < 2; k++) L.Caja(new Vector3(5f, 9f, lz), new Vector3(Geo.TRK_X + (k == 0 ? -5.8f : 5.8f), 4.5f, zm + s), Mat.tierraTunel, col: false, teja: 6f);
            // portal de piedra con friso de glifos
            float pz = z0 - s * 0.4f;
            L.Caja(new Vector3(4f, 9.5f, 1.2f), new Vector3(Geo.TRK_X - 4.6f, 4.25f, pz), Mat.piedra[0]);
            L.Caja(new Vector3(4f, 9.5f, 1.2f), new Vector3(Geo.TRK_X + 4.6f, 4.25f, pz), Mat.piedra[0]);
            L.Caja(new Vector3(13.2f, 3f, 1.2f), new Vector3(Geo.TRK_X, 8.2f, pz), Mat.piedra[0]);
            L.Caja(new Vector3(9f, 1.1f, 0.1f), new Vector3(Geo.TRK_X, 8.1f, pz - s * 0.65f), Mat.glifo2, col: false, teja: 1.1f);
            L.Caja(new Vector3(14f, 0.5f, 1.8f), new Vector3(Geo.TRK_X, 9.85f, pz), Mat.techoPiedra);
            L.Caja(new Vector3(5.2f, 7f, 0.2f), new Vector3(Geo.TRK_X, 3.3f, z1), Mat.negro, col: false);
            for (float z = z0 + s * 8f; Mathf.Abs(z) < Mathf.Abs(z1); z += s * 9f)
                foreach (float x in new[] { -2.45f, 2.45f }) L.Caja(new Vector3(0.1f, 0.15f, 0.9f), new Vector3(Geo.TRK_X + x, 4.6f, z), Mat.luz, col: false);
        }
        L.Construir("Estacion");

        // letreros
        var c1 = new Color(0.06f, 0.24f, 0.18f, 0.95f);
        Letrero(g, "Letrero Palenque", new Vector3(BX0 - 0.15f, BH - 0.55f, (BZ0 + BZ1) / 2), Quaternion.Euler(0, -90, 0), new Vector2(9f, 1.1f),
            "<b>TREN MAYA · ESTACIÓN PALENQUE</b>", 70, c1);
        foreach (float z in new[] { 9f, 33f })
        {
            for (int k = 0; k < 2; k++)
            {
                var t = Letrero(g, "Tablero", new Vector3(-51.2f, 6.1f, z + (k == 0 ? -0.06f : 0.06f)), Quaternion.Euler(0, k == 0 ? 180 : 0, 0), new Vector2(3.4f, 1.4f),
                    "Tren Maya", 34, new Color(0.02f, 0.03f, 0.05f, 0.95f));
                Tableros.Add(t);
            }
        }
        Letrero(g, "Letrero via", new Vector3(PX0 + 0.2f, 2.6f, -0.6f), Quaternion.Euler(0, 180, 0), new Vector2(2.2f, 0.6f), "<b>Andén 1</b> · Dirección Escárcega", 32, c1);
        Letrero(g, "Letrero sendero", new Vector3(-44.5f, 2.2f, 10.3f), Quaternion.Euler(0, 90, 0), new Vector2(2.4f, 0.6f), "← Templos · Cascada", 34, new Color(0.35f, 0.22f, 0.1f, 0.95f));
    }

    // ======================= tren =======================
    public static Tren Tren(Transform raiz)
    {
        var root = new GameObject("Tren Maya");
        root.transform.SetParent(raiz, false);
        var tr = root.AddComponent<Tren>();
        var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None;
        float L = tr.largoCoche, gap = tr.hueco, w = tr.ancho, inn = tr.interior, fl = tr.piso, roof = tr.techo;
        int nc = tr.coches;
        float largo = nc * L + (nc - 1) * gap;
        var cuerpo = new Lote(root.transform);
        var techoG = new GameObject("Techo"); techoG.transform.SetParent(root.transform, false); techoG.layer = CAPA_TECHO;
        var techo = new Lote(techoG.transform);
        float[] filas = { 1.1f, 4.9f, 6.3f, 7.7f, 9.1f, 12.9f };
        int[] mira = { 1, 1, -1, 1, -1, -1 };
        float yLo = 1.9f, yHi = 2.95f, yTop = 3.45f;

        void Pared(float x, float za, float zb, bool ventanas)
        {
            float lz = zb - za, zm = (za + zb) / 2, sx = Mathf.Sign(x);
            if (lz <= 0.01f) return;
            cuerpo.Caja(new Vector3(w - inn, yLo - fl, lz), new Vector3(x, (fl + yLo) / 2, zm), Mat.blanco, col: false, teja: 4f);
            cuerpo.Caja(new Vector3(w - inn, yTop - yHi, lz), new Vector3(x, (yHi + yTop) / 2, zm), Mat.blanco, col: false, teja: 4f);
            if (ventanas) cuerpo.Caja(new Vector3((w - inn) * 0.6f, yHi - yLo, lz), new Vector3(x, (yLo + yHi) / 2, zm), Mat.cristalOscuro, col: false);
            else cuerpo.Caja(new Vector3(w - inn, yHi - yLo, lz), new Vector3(x, (yLo + yHi) / 2, zm), Mat.blanco, col: false, teja: 4f);
            cuerpo.Caja(new Vector3(0.03f, 0.22f, lz), new Vector3(x + sx * ((w - inn) / 2 + 0.01f), 1.55f, zm), Mat.verdeTren, col: false);
            cuerpo.Caja(new Vector3(0.03f, 0.06f, lz), new Vector3(x + sx * ((w - inn) / 2 + 0.01f), 1.75f, zm), Mat.oro, col: false);
            cuerpo.Colision(new Vector3(w - inn, yTop - fl + 0.2f, lz), new Vector3(x, (fl + yTop) / 2 + 0.1f, zm), Quaternion.identity);
        }

        var hojas = new List<Transform>(); var bases = new List<float>(); var dirs = new List<float>(); var cierres = new List<Collider>();
        var pantallas = new List<Text>();
        var hojaMalla = Mallas.Guardar(Mallas.Caja(new Vector3(0.06f, yTop - fl - 0.4f, tr.medioPuerta), 2f), "hoja_puerta");
        var hojaVidrio = Mallas.Guardar(Mallas.Caja(new Vector3(0.07f, 0.9f, tr.medioPuerta * 0.6f), 2f), "hoja_vidrio");
        float xPared = (w + inn) / 2;

        for (int c = 0; c < nc; c++)
        {
            float zc = c * (L + gap);
            // chasis, piso y bogies
            cuerpo.Caja(new Vector3(w * 2, 0.55f, L), new Vector3(0, fl - 0.275f, zc + L / 2), Mat.piso, teja: 2f);
            cuerpo.Caja(new Vector3(w * 2 + 0.04f, 0.35f, L), new Vector3(0, fl - 0.65f, zc + L / 2), Mat.negro, col: false);
            foreach (float bz in new[] { zc + 2.6f, zc + L - 2.6f })
            {
                cuerpo.Caja(new Vector3(2.2f, 0.4f, 2.6f), new Vector3(0, 0.55f, bz), Mat.negro, col: false);
                foreach (float dz in new[] { -0.8f, 0.8f }) foreach (float dx in new[] { -0.72f, 0.72f })
                        cuerpo.Cil(0.42f, 0.42f, 0.14f, 14, Mat.metal, new Vector3(dx, 0.48f, bz + dz), Quaternion.Euler(0, 0, 90));
            }
            // pared oeste (ventanas corridas)
            Pared(-xPared, zc, zc + L, true);
            // pared este con dos puertas
            float prev = zc;
            foreach (float d in tr.puertasZ)
            {
                float a = zc + d - tr.medioPuerta, b = zc + d + tr.medioPuerta;
                Pared(xPared, prev, a, true);
                prev = b;
                cuerpo.Caja(new Vector3(w - inn, yTop - (yTop - 0.45f), b - a), new Vector3(xPared, yTop - 0.225f, zc + d), Mat.blanco, col: false);
                cuerpo.Colision(new Vector3(w - inn, 0.5f, b - a), new Vector3(xPared, yTop - 0.15f, zc + d), Quaternion.identity);
                // hojas de la puerta (se deslizan por fuera)
                for (int k = 0; k < 2; k++)
                {
                    float dir = k == 0 ? -1f : 1f, bz = zc + d + dir * tr.medioPuerta / 2;
                    var hoja = new GameObject("Puerta");
                    hoja.transform.SetParent(root.transform, false);
                    hoja.transform.localPosition = new Vector3(w + 0.05f, fl + (yTop - fl - 0.4f) / 2 + 0.02f, bz);
                    hoja.AddComponent<MeshFilter>().sharedMesh = hojaMalla;
                    hoja.AddComponent<MeshRenderer>().sharedMaterial = Mat.verdeTren;
                    var vid = new GameObject("Vidrio"); vid.transform.SetParent(hoja.transform, false); vid.transform.localPosition = new Vector3(0.01f, 0.45f, 0);
                    vid.AddComponent<MeshFilter>().sharedMesh = hojaVidrio; vid.AddComponent<MeshRenderer>().sharedMaterial = Mat.cristalOscuro;
                    hojas.Add(hoja.transform); bases.Add(bz); dirs.Add(dir);
                }
                var cierre = new GameObject("Cierre puerta");
                cierre.transform.SetParent(root.transform, false);
                var bc = cierre.AddComponent<BoxCollider>(); bc.center = new Vector3(xPared, (fl + yTop) / 2, zc + d); bc.size = new Vector3(w - inn, yTop - fl, b - a);
                bc.enabled = false;
                cierres.Add(bc);
                // franja amarilla en el piso junto a la puerta
                cuerpo.Caja(new Vector3(0.3f, 0.01f, b - a), new Vector3(inn - 0.15f, fl + 0.005f, zc + d), Mat.amarillo, col: false);
            }
            Pared(xPared, prev, zc + L, true);
            // testeros (pasillo entre coches excepto en las puntas)
            foreach (int e in new[] { 0, 1 })
            {
                float ze = e == 0 ? zc + 0.1f : zc + L - 0.1f;
                bool abierto = (e == 0 && c > 0) || (e == 1 && c < nc - 1);
                if (abierto)
                {
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        cuerpo.Caja(new Vector3(inn - 0.8f, yTop - fl, 0.2f), new Vector3(sx * (0.8f + (inn - 0.8f) / 2), (fl + yTop) / 2, ze), Mat.blanco, teja: 4f);
                    }
                    cuerpo.Caja(new Vector3(1.6f, yTop - 2.9f, 0.2f), new Vector3(0, (2.9f + yTop) / 2, ze), Mat.blanco, teja: 4f);
                }
                else cuerpo.Caja(new Vector3(inn * 2, yTop - fl, 0.2f), new Vector3(0, (fl + yTop) / 2, ze), Mat.blanco, teja: 4f);
            }
            // fuelle entre coches
            if (c < nc - 1)
            {
                float zg = zc + L + gap / 2;
                cuerpo.Caja(new Vector3(1.6f, 0.55f, gap + 0.4f), new Vector3(0, fl - 0.275f, zg), Mat.piso);
                foreach (float sx in new[] { -1f, 1f }) cuerpo.Caja(new Vector3(0.12f, 2f, gap + 0.4f), new Vector3(sx * 0.9f, fl + 1f, zg), Mat.negro);
                techo.Caja(new Vector3(1.9f, 0.15f, gap + 0.4f), new Vector3(0, 2.98f, zg), Mat.negro);
            }
            // asientos
            for (int i = 0; i < filas.Length; i++)
                foreach (float sx in new[] { -1f, 1f })
                {
                    float z = zc + filas[i], x = sx * 1.0f;
                    cuerpo.Caja(new Vector3(0.9f, 0.18f, 0.56f), new Vector3(x, fl + 0.38f, z), Mat.asiento, teja: 1f);
                    cuerpo.Caja(new Vector3(0.9f, 0.3f, 0.5f), new Vector3(x, fl + 0.15f, z), Mat.negro, col: false);
                    cuerpo.Caja(new Vector3(0.9f, 0.85f, 0.12f), new Vector3(x, fl + 0.88f, z - mira[i] * 0.3f), Mat.asiento, teja: 1f);
                    cuerpo.Caja(new Vector3(0.9f, 0.1f, 0.14f), new Vector3(x, fl + 1.35f, z - mira[i] * 0.3f), Mat.verdeTren, col: false);
                }
            // tubos para sostenerse
            foreach (float d in tr.puertasZ) foreach (float dz in new[] { -1.2f, 1.2f })
                    cuerpo.Cil(0.03f, 0.03f, yTop - fl, 6, Mat.metal, new Vector3(0.45f, (fl + yTop) / 2, zc + d + dz), Quaternion.identity);
            // techo (se oculta cuando viajas dentro)
            techo.Caja(new Vector3(w * 2, 0.2f, L), new Vector3(0, yTop + 0.1f, zc + L / 2), Mat.blanco, teja: 4f);
            techo.Caja(new Vector3(w * 1.6f, 0.18f, L - 0.6f), new Vector3(0, yTop + 0.29f, zc + L / 2), Mat.blanco, teja: 4f);
            techo.Caja(new Vector3(1.6f, 0.2f, 2.4f), new Vector3(0, yTop + 0.47f, zc + L / 2), Mat.metal);
            techo.Caja(new Vector3(0.3f, 0.04f, L - 1.5f), new Vector3(0, yTop - 0.02f, zc + L / 2), Mat.luz, col: false);
            // pantalla interior
            var p = Letrero(root.transform, "Pantalla", new Vector3(0, 2.75f, zc + 7f), Quaternion.identity, new Vector2(1.5f, 0.5f), "Tren Maya", 15, new Color(0.02f, 0.03f, 0.05f, 0.95f));
            pantallas.Add(p);
            var p2 = Letrero(root.transform, "Pantalla", new Vector3(0, 2.75f, zc + 7.03f), Quaternion.Euler(0, 180, 0), new Vector2(1.5f, 0.5f), "Tren Maya", 15, new Color(0.02f, 0.03f, 0.05f, 0.95f));
            pantallas.Add(p2);
        }
        // narices aerodinamicas en las dos puntas
        Vector2[] perfil = { new(0f, 0.35f), new(0f, yTop + 0.2f), new(-1.1f, yTop), new(-2.6f, 2.4f), new(-3.4f, 1.3f), new(-3.5f, 0.6f), new(-3.2f, 0.35f) };
        var nariz = Mallas.Guardar(Mallas.Extruir(perfil, w * 2), "nariz");
        foreach (int e in new[] { 0, 1 })
        {
            float z0 = e == 0 ? 0f : largo;
            var rot = e == 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
            cuerpo.Agregar(nariz, Mat.blanco, new Vector3(0, 0, z0), rot);
            var dir = e == 0 ? -1f : 1f;
            // parabrisas, franja y faros
            cuerpo.Caja(new Vector3(w * 1.7f, 0.9f, 0.06f), new Vector3(0, 2.95f, z0 + dir * 1.75f), Mat.cristalOscuro, 0f, dir * 47f, 0f, col: false);
            cuerpo.Caja(new Vector3(w * 2 + 0.03f, 0.22f, 2.6f), new Vector3(0, 1.55f, z0 + dir * 1.4f), Mat.verdeTren, col: false);
            foreach (float sx in new[] { -0.95f, 0.95f }) cuerpo.Caja(new Vector3(0.35f, 0.14f, 0.08f), new Vector3(sx, 1.05f, z0 + dir * 3.38f), Mat.luz, col: false);
            cuerpo.Colision(new Vector3(w * 2, yTop - 0.35f, 3.3f), new Vector3(0, (0.35f + yTop) / 2, z0 + dir * 1.65f), Quaternion.identity);
        }
        cuerpo.Construir("Tren");
        var techos = techo.Construir("TechoTren");
        foreach (var t in techos) t.layer = CAPA_TECHO;
        foreach (Transform t in techoG.transform) t.gameObject.layer = CAPA_TECHO;

        tr.hojas = hojas.ToArray(); tr.hojaBaseZ = bases.ToArray(); tr.hojaDir = dirs.ToArray();
        tr.cierres = cierres.ToArray();
        var rs = new List<Renderer>(); foreach (var t in techos) rs.Add(t.GetComponent<Renderer>());
        tr.techos = rs.ToArray();
        tr.tableros = Tableros.ToArray();
        tr.pantallas = pantallas.ToArray();
        root.transform.localPosition = new Vector3(Geo.TRK_X, 0f, tr.paradaZ);
        return tr;
    }
}
