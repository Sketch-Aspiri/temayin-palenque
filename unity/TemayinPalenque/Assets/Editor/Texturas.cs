using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Texturas generadas por codigo (sin descargar nada) y materiales URP del mundo.</summary>
public static class Texturas
{
    public const string CARP_TEX = "Assets/Generado/Texturas";
    public const string CARP_MAT = "Assets/Generado/Materiales";
    const int N = 512;

    // ---------- ruido periodico (las texturas se repiten sin costura) ----------
    static float Hash(int x, int y, int s)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + s * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }
    static float Valor(float x, float y, int per, int s)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int a = ((x0 % per) + per) % per, b = ((y0 % per) + per) % per, a1 = (a + 1) % per, b1 = (b + 1) % per;
        return Mathf.Lerp(Mathf.Lerp(Hash(a, b, s), Hash(a1, b, s), fx), Mathf.Lerp(Hash(a, b1, s), Hash(a1, b1, s), fx), fy);
    }
    /// <summary>Ruido fractal periodico en [0,1]; u,v en [0,1).</summary>
    public static float Fbm(float u, float v, int frec, int oct, int s)
    {
        float t = 0, amp = 0.5f, norm = 0;
        for (int o = 0; o < oct; o++)
        {
            int f = frec << o;
            t += Valor(u * f, v * f, f, s + o * 31) * amp; norm += amp; amp *= 0.5f;
        }
        return t / norm;
    }

    static readonly List<string> normales = new();
    static readonly List<string> conAlfa = new();
    static readonly Dictionary<string, Texture2D> cache = new();

    static string Guardar(string nombre, Color[] px, int w, int h, bool normal = false, bool alfa = false)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.SetPixels(px); t.Apply();
        string ruta = $"{CARP_TEX}/{nombre}.png";
        File.WriteAllBytes(ruta, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        if (normal) normales.Add(ruta);
        if (alfa) conAlfa.Add(ruta);
        return ruta;
    }

    static Color[] NormalDesde(float[] alt, int w, int h, float fuerza)
    {
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float l = alt[y * w + (x + w - 1) % w], r = alt[y * w + (x + 1) % w];
                float d = alt[((y + h - 1) % h) * w + x], u = alt[((y + 1) % h) * w + x];
                var n = new Vector3((l - r) * fuerza, (d - u) * fuerza, 1f).normalized;
                px[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        return px;
    }

    /// <summary>Genera una textura de color y su normal a partir de una funcion (u,v) -> (color, altura).</summary>
    static void Par(string nombre, System.Func<float, float, (Color c, float h)> f, float fuerzaNormal, int tam = N)
    {
        var col = new Color[tam * tam]; var alt = new float[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                var (c, hh) = f(x / (float)tam, y / (float)tam);
                c.a = nombre.StartsWith("t_") ? 0.06f : 1f; col[y * tam + x] = c; alt[y * tam + x] = hh;
            }
        Guardar(nombre, col, tam, tam);
        Guardar(nombre + "_n", NormalDesde(alt, tam, tam, fuerzaNormal), tam, tam, true);
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    // ---------- piezas de las texturas ----------
    static (Color, float) Bloques(float u, float v, int filas, int s, Color baseC, float musgo)
    {
        // sillares de piedra en hiladas desfasadas con junta oscura
        float fy = v * filas, fila = Mathf.Floor(fy);
        float cols = filas * 0.5f;
        float fx = u * cols + (fila % 2) * 0.5f + Hash((int)fila, 7, s) * 0.3f;
        float cx = Mathf.Floor(fx);
        float lx = fx - cx, ly = fy - fila;
        float borde = Mathf.Min(Mathf.Min(lx, 1 - lx) * 2.2f, Mathf.Min(ly, 1 - ly) * 4f);
        float junta = Mathf.SmoothStep(0f, 0.12f, borde);
        float n = Fbm(u, v, 8, 5, s);
        float tono = Hash((int)cx, (int)fila, s + 3) * 0.16f - 0.08f;
        Color c = baseC * (0.86f + tono + n * 0.28f);
        c = Color.Lerp(c * 0.55f, c, junta);
        float m = Mathf.SmoothStep(0.55f, 0.75f, Fbm(u, v, 4, 4, s + 11)) * musgo;
        c = Color.Lerp(c, Hex("#4f7a36") * (0.8f + n * 0.4f), m * junta);
        float h = junta * 0.7f + n * 0.35f + Fbm(u, v, 32, 3, s + 5) * 0.15f;
        return (c, h);
    }

    public static void Generar()
    {
        if (AssetDatabase.IsValidFolder(CARP_TEX)) AssetDatabase.DeleteAsset(CARP_TEX);
        Carpetas.Asegurar(CARP_TEX);
        normales.Clear(); conAlfa.Clear(); cache.Clear();

        Par("piedra", (u, v) => Bloques(u, v, 4, 1, Hex("#c9c0a4"), 0.8f), 3f);
        Par("piedra_lisa", (u, v) => { float n = Fbm(u, v, 6, 6, 2), p = Fbm(u, v, 48, 2, 9); var c = Hex("#cfc7ad") * (0.8f + n * 0.35f) * (0.94f + p * 0.1f); c = Color.Lerp(c, Hex("#5f8a3c"), Mathf.SmoothStep(0.62f, 0.8f, Fbm(u, v, 3, 4, 4)) * 0.6f); return (c, n * 0.6f + p * 0.4f); }, 2.5f);
        Par("ruido", (u, v) => { float n = Fbm(u, v, 8, 5, 3), p = Fbm(u, v, 64, 2, 8); return (Color.white * (0.86f + n * 0.18f + p * 0.06f), n * 0.5f + p * 0.5f); }, 1.2f);
        Par("concreto", (u, v) => { float n = Fbm(u, v, 16, 4, 21), p = Fbm(u, v, 128, 1, 22); float junta = Mathf.Min(Mathf.Abs(u * 2 % 1 - 0.5f), Mathf.Abs(v * 2 % 1 - 0.5f)) > 0.49f ? 0.8f : 1f; return (Color.white * (0.9f + n * 0.1f + p * 0.04f) * junta, n * 0.3f + p * 0.3f + junta); }, 1.5f);
        Par("madera", (u, v) =>
        {
            float tabla = Mathf.Floor(u * 4);
            float veta = Mathf.Sin((v * 9 + Fbm(u, v, 4, 4, 30 + (int)tabla) * 3f) * Mathf.PI * 2f) * 0.5f + 0.5f;
            float lx = u * 4 - tabla;
            float junta = Mathf.SmoothStep(0f, 0.06f, Mathf.Min(lx, 1 - lx));
            var c = Hex("#a8743f") * (0.8f + veta * 0.25f + Hash((int)tabla, 1, 5) * 0.15f);
            return (Color.Lerp(c * 0.45f, c, junta), junta * 0.7f + veta * 0.3f);
        }, 2.5f);
        Par("corteza", (u, v) =>
        {
            float n = Fbm(u * 1f, v * 0.25f, 16, 4, 40), g = Fbm(u, v, 8, 5, 41);
            float surco = Mathf.Abs(Mathf.Sin((u * 14 + g * 2.5f) * Mathf.PI));
            var c = Hex("#7a5638") * (0.6f + surco * 0.45f + n * 0.2f);
            c = Color.Lerp(c, Hex("#5e7d3a"), Mathf.SmoothStep(0.6f, 0.75f, Fbm(u, v, 4, 3, 42)) * 0.5f);
            return (c, surco * 0.8f + n * 0.3f);
        }, 4f);
        Par("hojas", (u, v) =>
        {
            float n = Fbm(u, v, 6, 5, 50), m = Fbm(u, v, 24, 3, 51);
            float hoja = Mathf.SmoothStep(0.35f, 0.6f, m);
            var c = Color.white * (0.7f + hoja * 0.35f + n * 0.15f);
            return (c, hoja * 0.7f + n * 0.3f);
        }, 3f);
        // capas del terreno
        Par("t_pasto", (u, v) => { float n = Fbm(u, v, 8, 5, 60), b = Fbm(u, v, 64, 2, 61); var c = Color.Lerp(Hex("#4d9c3d"), Hex("#6fb84a"), n) * (0.85f + b * 0.3f); return (c, b * 0.7f + n * 0.3f); }, 2f);
        Par("t_pasto2", (u, v) => { float n = Fbm(u, v, 8, 5, 62), b = Fbm(u, v, 64, 2, 63); var c = Color.Lerp(Hex("#2f7a35"), Hex("#4a9440"), n) * (0.85f + b * 0.3f); c = Color.Lerp(c, Hex("#6b5a3a"), Mathf.SmoothStep(0.62f, 0.75f, Fbm(u, v, 4, 4, 64)) * 0.5f); return (c, b * 0.7f + n * 0.3f); }, 2f);
        Par("t_plaza", (u, v) => { float n = Fbm(u, v, 8, 5, 65), b = Fbm(u, v, 64, 2, 66); var c = Color.Lerp(Hex("#7cc35a"), Hex("#8fcc66"), n) * (0.9f + b * 0.2f); return (c, b); }, 1.5f);
        Par("t_arena", (u, v) => { float n = Fbm(u, v, 8, 5, 67), b = Fbm(u, v, 128, 1, 68); var c = Color.Lerp(Hex("#c9b27a"), Hex("#ad9563"), n) * (0.92f + b * 0.16f); return (c, n * 0.5f + b * 0.5f); }, 1.5f);
        Par("t_roca", (u, v) => { float n = Fbm(u, v, 4, 6, 69), g = Fbm(u, v, 16, 4, 70); float capas = Mathf.Abs(Mathf.Sin((v * 6 + n * 2) * Mathf.PI)); var c = Color.Lerp(Hex("#7d705a"), Hex("#a29276"), g) * (0.75f + capas * 0.3f); return (c, capas * 0.6f + g * 0.4f); }, 4f);
        Par("t_grava", (u, v) =>
        {
            float best = 9f; int id = 0;
            for (int k = 0; k < 9; k++)
            {
                int cx = Mathf.FloorToInt(u * 24) + (k % 3) - 1, cy = Mathf.FloorToInt(v * 24) + (k / 3) - 1;
                float px = (cx + Hash((cx + 24) % 24, (cy + 24) % 24, 71)) / 24f, py = (cy + Hash((cx + 24) % 24, (cy + 24) % 24, 72)) / 24f;
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(px, py)) * 24f;
                if (d < best) { best = d; id = ((cx + 24) % 24) * 31 + (cy + 24) % 24; }
            }
            float piedra = Mathf.SmoothStep(0.75f, 0.35f, best);
            var c = Color.Lerp(Hex("#8f8676"), Hex("#b9ae99"), Hash(id, 3, 73)) * (0.6f + piedra * 0.45f);
            return (c, piedra);
        }, 3f);
        Par("t_lodo", (u, v) => { float n = Fbm(u, v, 8, 5, 74); var c = Color.Lerp(Hex("#4f6a4f"), Hex("#6a7f58"), n); return (c, n); }, 1f);

        // agua: suma de ondas como en la version web (normal periodica)
        {
            var alt = new float[256 * 256];
            float[,] W = { { 3, 1, 0.5f, 0.3f }, { 1, 4, 0.4f, 1.7f }, { 5, -2, 0.25f, 2.2f }, { -2, 7, 0.18f, 0.4f }, { 9, 3, 0.1f, 1.1f }, { -7, 11, 0.07f, 2.9f }, { 13, -9, 0.05f, 0.8f } };
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
                {
                    float h = 0; for (int k = 0; k < W.GetLength(0); k++) h += W[k, 2] * Mathf.Sin(2 * Mathf.PI * (W[k, 0] * x + W[k, 1] * y) / 256f + W[k, 3]);
                    alt[y * 256 + x] = h;
                }
            Guardar("agua_n", NormalDesde(alt, 256, 256, 3f), 256, 256, true);
        }
        // chorros de la cascada (alfa)
        {
            int w = 128, h = 256; var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(1, 1, 1, 0);
            var r = new System.Random(7);
            for (int i = 0; i < 90; i++)
            {
                int x0 = r.Next(w), y0 = r.Next(h), len = 30 + r.Next(130), lw = 1 + r.Next(4);
                float a = 0.35f + (float)r.NextDouble() * 0.6f;
                for (int dy = 0; dy < len; dy++)
                {
                    float t = dy / (float)len, k = Mathf.Sin(t * Mathf.PI) * a;
                    for (int dx = 0; dx < lw; dx++)
                    {
                        int idx = ((y0 + dy) % h) * w + (x0 + dx) % w;
                        px[idx].a = Mathf.Max(px[idx].a, k);
                    }
                }
            }
            Guardar("chorros", px, w, h, false, true);
        }
        // punto suave para particulas
        {
            int w = 64; var px = new Color[w * w];
            for (int y = 0; y < w; y++) for (int x = 0; x < w; x++) { float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32, 32)) / 31f; px[y * w + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 1.8f)); }
            Guardar("punto", px, w, w, false, true);
        }
        // mata de pasto para los detalles del terreno
        {
            int w = 128, h = 128; var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0.3f, 0.6f, 0.25f, 0);
            var r = new System.Random(3);
            for (int b = 0; b < 26; b++)
            {
                float x0 = 20 + (float)r.NextDouble() * 88, inc = ((float)r.NextDouble() - 0.5f) * 0.7f, alto = 60 + (float)r.NextDouble() * 64, ancho = 3 + (float)r.NextDouble() * 3;
                Color c = Color.Lerp(Hex("#3f8a35"), Hex("#8fd05a"), (float)r.NextDouble());
                for (int y = 0; y < alto && y < h; y++)
                {
                    float t = y / alto, cx = x0 + inc * y * t, aw = ancho * (1 - t);
                    for (int x = Mathf.FloorToInt(cx - aw); x <= Mathf.CeilToInt(cx + aw); x++)
                        if (x >= 0 && x < w) px[y * w + x] = new Color(c.r * (0.65f + 0.5f * t), c.g * (0.65f + 0.5f * t), c.b * (0.65f + 0.5f * t), 1);
                }
            }
            Guardar("pasto_detalle", px, w, h, false, true);
        }
        // tablero de glifos mayas (bloques con figuras)
        GuardarGlifos("glifos", Hex("#c9bf9c"), Hex("#7a6a48"), 7);
        GuardarGlifos("glifos2", Hex("#bdb08c"), Hex("#6a5a3c"), 11);

        AssetDatabase.Refresh();
        foreach (var ruta in Directory.GetFiles(CARP_TEX, "*.png"))
        {
            string p = ruta.Replace('\\', '/');
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = 8;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            if (normales.Contains(p)) ti.textureType = TextureImporterType.NormalMap;
            if (conAlfa.Contains(p)) { ti.alphaIsTransparency = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; }
            if (p.EndsWith("pasto_detalle.png") || p.EndsWith("punto.png")) ti.wrapMode = TextureWrapMode.Clamp;
            if (p.EndsWith("chorros.png")) ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }

    static void GuardarGlifos(string nombre, Color fondo, Color tinta, int semilla)
    {
        int w = 256; var px = new Color[w * w];
        var r = new System.Random(semilla);
        bool[,] g = new bool[16, 16];
        // 2x2 cartuchos de 8x8 celdas, cada uno con figura simetrica
        for (int cy = 0; cy < 2; cy++) for (int cx = 0; cx < 2; cx++)
                for (int y = 1; y < 7; y++) for (int x = 1; x < 4; x++)
                    {
                        bool on = r.NextDouble() < 0.5;
                        g[cx * 8 + x, cy * 8 + y] = on; g[cx * 8 + 7 - x, cy * 8 + y] = on;
                    }
        for (int y = 0; y < w; y++)
            for (int x = 0; x < w; x++)
            {
                int gx = x / 16, gy = y / 16;
                int lx = x % 128, ly = y % 128;
                bool marco = lx < 6 || lx > 121 || ly < 6 || ly > 121;
                float n = Fbm(x / (float)w, y / (float)w, 8, 4, semilla);
                Color c = fondo * (0.85f + n * 0.25f);
                if (g[gx, gy] || marco) c = Color.Lerp(c, tinta, 0.85f);
                px[y * w + x] = c;
            }
        Guardar(nombre, px, w, w);
    }

    public static Texture2D T(string nombre)
    {
        if (!cache.TryGetValue(nombre, out var t)) cache[nombre] = t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CARP_TEX}/{nombre}.png");
        return t;
    }

    // ---------- materiales ----------
    static readonly Dictionary<string, Material> mats = new();

    public static void LimpiarMateriales()
    {
        if (AssetDatabase.IsValidFolder(CARP_MAT)) AssetDatabase.DeleteAsset(CARP_MAT);
        Carpetas.Asegurar(CARP_MAT);
        mats.Clear();
    }

    /// <summary>Material URP/Lit. color en sRGB (como en las paletas web).</summary>
    public static Material Lit(string nombre, Color color, string tex = "ruido", float suave = 0.15f, float metal = 0f, float bump = 1f, float escalaUV = 1f, Color? emision = null)
    {
        if (mats.TryGetValue(nombre, out var m)) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
        m.SetColor("_BaseColor", color);
        if (tex != null)
        {
            m.SetTexture("_BaseMap", T(tex));
            var n = T(tex + "_n");
            if (n != null) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
            m.SetTextureScale("_BaseMap", Vector2.one * escalaUV);
        }
        m.SetFloat("_Smoothness", suave);
        m.SetFloat("_Metallic", metal);
        if (emision.HasValue)
        {
            m.SetColor("_EmissionColor", emision.Value); m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, $"{CARP_MAT}/{nombre}.mat");
        mats[nombre] = m;
        return m;
    }

    public static Material Transparente(string nombre, Color color, float suave = 0.9f, float metal = 0.1f)
    {
        if (mats.TryGetValue(nombre, out var m)) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", suave); m.SetFloat("_Metallic", metal);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetShaderPassEnabled("DepthOnly", false);
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(m, $"{CARP_MAT}/{nombre}.mat");
        mats[nombre] = m;
        return m;
    }

    /// <summary>Material sin iluminacion (pantallas, luces, interior oscuro de los tuneles).</summary>
    public static Material Unlit(string nombre, Color color, Texture tex = null, bool transparente = false)
    {
        if (mats.TryGetValue(nombre, out var m)) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = nombre };
        m.SetColor("_BaseColor", color);
        if (tex) m.SetTexture("_BaseMap", tex);
        if (transparente)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(m, $"{CARP_MAT}/{nombre}.mat");
        mats[nombre] = m;
        return m;
    }

    public static Material DosCaras(Material m)
    {
        m.SetFloat("_Cull", 0f); m.doubleSidedGI = true;
        return m;
    }

    public static Material Shader_(string nombre, string shader)
    {
        if (mats.TryGetValue(nombre, out var m)) return m;
        m = new Material(Shader.Find(shader)) { name = nombre };
        AssetDatabase.CreateAsset(m, $"{CARP_MAT}/{nombre}.mat");
        mats[nombre] = m;
        return m;
    }

    public static Color C(string hex) => Hex(hex);
}
