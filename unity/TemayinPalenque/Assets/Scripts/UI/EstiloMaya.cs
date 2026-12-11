using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Estilo visual de la interfaz: paleta (jade, oro, azul maya, rojo cinabrio, piedra), fuentes del sistema
/// y todas las imagenes de la UI generadas por codigo (paneles de esquinas escalonadas, greca, iconos, fondos).
/// </summary>
public static class EstiloMaya
{
    // ---------------- paleta ----------------
    public static readonly Color JadeOscuro = C(0x0B2620, 0.92f);
    public static readonly Color JadeNoche = C(0x061712, 1f);
    public static readonly Color Jade = C(0x1F6B52);
    public static readonly Color JadeClaro = C(0x7FE0B8);
    public static readonly Color Oro = C(0xE3B04B);
    public static readonly Color OroClaro = C(0xF8DC92);
    public static readonly Color AzulMaya = C(0x5DB3C9);
    public static readonly Color Cinabrio = C(0xC2512F);
    public static readonly Color Piedra = C(0xF1E6CC);
    public static readonly Color PiedraTenue = C(0xF1E6CC, 0.62f);

    public static Color C(int rgb, float a = 1f) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
    public static Color A(Color c, float a) { c.a = a; return c; }

    // ---------------- fuentes ----------------
    static Font titulo, texto, textoNegrita;
    public static Font Titulo => titulo ??= Fuente("Copperplate Gothic Bold", "Palatino Linotype", "Georgia");
    public static Font Texto => texto ??= Fuente("Palatino Linotype", "Georgia", "Segoe UI");
    public static Font Interfaz => textoNegrita ??= Fuente("Segoe UI Semibold", "Segoe UI", "Arial");

    static Font Fuente(params string[] nombres)
    {
        try
        {
            var instaladas = new HashSet<string>(Font.GetOSInstalledFontNames());
            foreach (var n in nombres) if (instaladas.Contains(n)) return Font.CreateDynamicFontFromOSFont(n, 32);
        }
        catch { }
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    /// <summary>Separa las letras para titulos ("TEMAYIN" -> "T E M A Y I N" con espacio fino).</summary>
    public static string Espaciar(string s, string sep = " ")
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < s.Length; i++) { sb.Append(s[i]); if (i < s.Length - 1 && s[i] != ' ') sb.Append(sep); }
        return sb.ToString();
    }

    // ---------------- sprites generados ----------------
    static readonly Dictionary<string, Sprite> cache = new();
    static readonly Dictionary<string, Texture2D> texs = new();

    static Texture2D Nueva(int w, int h, bool repetir = false)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    static Sprite Spr(Texture2D t, float borde = 0f, float ppu = 100f)
    {
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect,
            new Vector4(borde, borde, borde, borde));
    }

    static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

    /// <summary>Distancia (negativa dentro) a un rectangulo de esquinas escalonadas, como un basamento maya.</summary>
    static float DistEscalonado(float x, float y, float w, float h, float paso, int pasos)
    {
        // distancia al rectangulo
        float dx = Mathf.Max(-x, x - w), dy = Mathf.Max(-y, y - h);
        float d = Mathf.Max(dx, dy);
        // recorte escalonado en las cuatro esquinas
        float cx = Mathf.Min(x, w - x), cy = Mathf.Min(y, h - y);
        for (int k = 0; k < pasos; k++)
        {
            float lx = paso * (pasos - k), ly = paso * (k + 1);
            float dd = Mathf.Min(lx - cx, ly - cy);
            if (dd > 0f) d = Mathf.Max(d, dd);
        }
        return d;
    }

    /// <summary>Panel oscuro de jade con esquinas escalonadas y doble filo de oro (9 cortes).</summary>
    public static Sprite Panel => cache.TryGetValue("panel", out var s) ? s : cache["panel"] = HacerPanel(JadeOscuro, Oro, true);
    /// <summary>Panel sin relleno (solo filo), para marcar seleccion.</summary>
    public static Sprite Marco => cache.TryGetValue("marco", out var s) ? s : cache["marco"] = HacerPanel(new Color(0, 0, 0, 0), OroClaro, false);
    /// <summary>Panel liso blanco con esquinas escalonadas (para teñir).</summary>
    public static Sprite Liso => cache.TryGetValue("liso", out var s) ? s : cache["liso"] = HacerPanel(Color.white, Color.white, false, true);

    static Sprite HacerPanel(Color relleno, Color filo, bool dobleFilo, bool soloRelleno = false)
    {
        const int N = 64; const float paso = 4f; const int pasos = 2;
        var t = Nueva(N, N);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = DistEscalonado(x + 0.5f, y + 0.5f, N, N, paso, pasos);
                float dentro = Clamp01(0.5f - d);
                Color c = relleno; c.a *= dentro;
                if (!soloRelleno)
                {
                    float f1 = Clamp01(1f - Mathf.Abs(d + 1.5f) / 1.1f);           // filo exterior
                    float f2 = dobleFilo ? Clamp01(1f - Mathf.Abs(d + 5f) / 0.7f) * 0.55f : 0f;   // filo interior fino
                    float f = Mathf.Max(f1, f2) * dentro;
                    c = Color.Lerp(c, filo, f); c.a = Mathf.Max(c.a, f * filo.a);
                    if (dobleFilo) { float brillo = Clamp01(1f - y / (float)N) * 0.06f; c.r += brillo; c.g += brillo; c.b += brillo; }
                }
                px[y * N + x] = c;
            }
        t.SetPixels(px); t.Apply();
        return Spr(t, 14f);
    }

    /// <summary>Banda de greca escalonada (xicalcoliuhqui), para repetir en horizontal con RawImage.</summary>
    public static Texture2D Greca => texs.TryGetValue("greca", out var t) ? t : texs["greca"] = HacerGreca();

    static Texture2D HacerGreca()
    {
        string[] m = {
            "################",
            "................",
            ".#######......#.",
            ".#.....#.....##.",
            ".#.###.#....###.",
            ".#.#.#.#...####.",
            ".#.#...#..#####.",
            ".#.############.",
            "................",
            "################" };
        const int S = 4;
        int w = 16 * S, h = m.Length * S;
        var t = Nueva(w, h, true);
        t.wrapModeV = TextureWrapMode.Clamp;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char ch = m[m.Length - 1 - y / S][x / S];
                px[y * w + x] = ch == '#' ? Color.white : new Color(1, 1, 1, 0);
            }
        t.SetPixels(px); t.Apply();
        return t;
    }

    /// <summary>Moneda de oro con glifo central.</summary>
    public static Sprite Moneda => cache.TryGetValue("moneda", out var s) ? s : cache["moneda"] = HacerMoneda();

    static Sprite HacerMoneda()
    {
        const int N = 128; var t = Nueva(N, N); var px = new Color[N * N];
        Color oro = Oro, os = C(0x8A5A16), claro = OroClaro;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Clamp01((0.98f - r) * N * 0.5f);
                Color c = Color.Lerp(oro, claro, Clamp01((v + u * 0.3f) * 0.6f + 0.3f));
                if (r > 0.78f && r < 0.86f) c = os;
                // glifo kin: rombo con cuatro petalos
                float rombo = Mathf.Abs(u) + Mathf.Abs(v);
                if (rombo < 0.42f && rombo > 0.30f) c = os;
                if (r < 0.12f) c = os;
                float pet = Mathf.Min(Mathf.Abs(u), Mathf.Abs(v));
                if (pet < 0.05f && r > 0.46f && r < 0.68f) c = os;
                c.a = a; px[y * N + x] = c;
            }
        t.SetPixels(px); t.Apply(); return Spr(t);
    }

    /// <summary>Glifo del sol (K'in) que gira en la pantalla de carga.</summary>
    public static Sprite Sol => cache.TryGetValue("sol", out var s) ? s : cache["sol"] = HacerSol();

    static Sprite HacerSol()
    {
        const int N = 128; var t = Nueva(N, N); var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v), ang = Mathf.Atan2(v, u);
                float anillo = Clamp01(1f - Mathf.Abs(r - 0.52f) * N * 0.09f);
                float rayos = r > 0.62f && r < 0.62f + 0.32f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 6f) ? 1f : 0f;
                float pet = Mathf.Abs(u) + Mathf.Abs(v) < 0.34f && Mathf.Abs(u) + Mathf.Abs(v) > 0.22f ? 1f : 0f;
                float a = Mathf.Max(anillo, Mathf.Max(rayos, pet));
                if (r < 0.08f) a = 1f;
                px[y * N + x] = new Color(1, 1, 1, a * Clamp01((0.99f - r) * 40f));
            }
        t.SetPixels(px); t.Apply(); return Spr(t);
    }

    /// <summary>Silueta lateral del Tren Maya (blanca, para teñir).</summary>
    public static Sprite TrenIcono => cache.TryGetValue("tren", out var s) ? s : cache["tren"] = HacerTren();

    static Sprite HacerTren()
    {
        const int W = 192, H = 64; var t = Nueva(W, H); var px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                // carroceria: rectangulo con nariz redondeada a la derecha
                bool cuerpo = fy > 10 && fy < 54 && fx > 4 && fx < 150;
                float nx = fx - 150, ny = fy - 10;
                bool nariz = nx >= 0 && ny > 0 && ny < 44 && (nx * nx) / (38f * 38f) + ((ny - 0) * (ny - 0)) / (44f * 44f) < 1f;
                float a = (cuerpo || nariz) ? 1f : 0f;
                // ventanas
                bool ventana = fy > 30 && fy < 46 && ((fx > 14 && fx < 146 && ((int)(fx - 14) % 22) < 16) || (nx > 4 && nx < 26 && fy < 46 - nx * 0.25f));
                // franja
                bool franja = fy > 18 && fy < 23 && fx > 4;
                // ruedas
                bool rueda = false;
                foreach (float rc in new[] { 26f, 52f, 112f, 138f }) { float dx = fx - rc, dy = fy - 8; if (dx * dx + dy * dy < 49) rueda = true; }
                if (ventana || franja) a = 0f;
                if (rueda) a = 1f;
                if (fy < 2 && fx > 0) a = 1f;   // via
                px[y * W + x] = new Color(1, 1, 1, a);
            }
        t.SetPixels(px); t.Apply(); return Spr(t);
    }

    /// <summary>Rombo para marcar la opcion elegida.</summary>
    public static Sprite Rombo => cache.TryGetValue("rombo", out var s) ? s : cache["rombo"] = HacerRombo();

    static Sprite HacerRombo()
    {
        const int N = 32; var t = Nueva(N, N); var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = Mathf.Abs((x + 0.5f) - N / 2f), v = Mathf.Abs((y + 0.5f) - N / 2f);
                float d = u + v;
                px[y * N + x] = new Color(1, 1, 1, Clamp01(N / 2f - 1f - d) * (d < 6f ? 0.35f : 1f));
            }
        t.SetPixels(px); t.Apply(); return Spr(t);
    }

    /// <summary>Viñeta radial (negro en los bordes).</summary>
    public static Texture2D Vineta => texs.TryGetValue("vineta", out var t) ? t : texs["vineta"] = HacerVineta();

    static Texture2D HacerVineta()
    {
        const int N = 256; var t = Nueva(N, N); var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(u * u * 0.8f + v * v);
                px[y * N + x] = new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, Clamp01((r - 0.45f) / 0.85f)));
            }
        t.SetPixels(px); t.Apply(); return t;
    }

    /// <summary>Degradado horizontal: opaco a la izquierda, transparente a la derecha.</summary>
    public static Texture2D DegradadoLado => texs.TryGetValue("lado", out var t) ? t : texs["lado"] = HacerDegradado(true);
    /// <summary>Degradado vertical: opaco abajo, transparente arriba.</summary>
    public static Texture2D DegradadoAbajo => texs.TryGetValue("abajo", out var t) ? t : texs["abajo"] = HacerDegradado(false);

    static Texture2D HacerDegradado(bool horizontal)
    {
        const int N = 256; var t = horizontal ? Nueva(N, 1) : Nueva(1, N); var px = new Color[N];
        for (int i = 0; i < N; i++) { float k = 1f - i / (N - 1f); px[i] = new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, k)); }
        t.SetPixels(px); t.Apply(); return t;
    }

    /// <summary>Tramo de via (rieles y durmientes) para repetir en horizontal: es la barra de carga.</summary>
    public static Texture2D Via => texs.TryGetValue("via", out var t) ? t : texs["via"] = HacerVia();

    static Texture2D HacerVia()
    {
        const int W = 32, H = 16; var t = Nueva(W, H, true); t.wrapModeV = TextureWrapMode.Clamp; var px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                bool riel = (y >= 11 && y <= 12) || (y >= 3 && y <= 4);
                bool durmiente = x >= 4 && x < 12 && y >= 1 && y <= 14;
                px[y * W + x] = riel ? Color.white : durmiente ? new Color(1, 1, 1, 0.45f) : new Color(1, 1, 1, 0);
            }
        t.SetPixels(px); t.Apply(); return t;
    }

    /// <summary>Ilustracion del fondo de la pantalla de carga: atardecer, Templo de las Inscripciones y selva.</summary>
    public static Texture2D Paisaje(int semilla)
    {
        const int W = 1280, H = 720;
        var t = Nueva(W, H); var px = new Color[W * H];
        var R = new System.Random(semilla);
        Color cielo0 = C(0x0C2B2E), cielo1 = C(0x2E6A63), cielo2 = C(0xE59A4E), cielo3 = C(0xF6D58A);
        // perfil de la selva (alturas por columna)
        float[] selva1 = new float[W], selva2 = new float[W];
        float f1 = (float)R.NextDouble() * 10f, f2 = (float)R.NextDouble() * 10f;
        for (int x = 0; x < W; x++)
        {
            float u = x / (float)W;
            selva1[x] = 0.30f + 0.05f * Mathf.Sin(u * 9f + f1) + 0.03f * Mathf.Sin(u * 31f + f2) + 0.018f * Mathf.Abs(Mathf.Sin(u * 97f + f1));
            selva2[x] = 0.17f + 0.04f * Mathf.Sin(u * 13f + f2) + 0.025f * Mathf.Abs(Mathf.Sin(u * 61f + f1)) + 0.015f * Mathf.Abs(Mathf.Sin(u * 151f));
        }
        float solX = 0.62f, solY = 0.47f;
        for (int y = 0; y < H; y++)
        {
            float v = y / (float)H;
            Color cielo = v > 0.62f ? Color.Lerp(cielo1, cielo0, (v - 0.62f) / 0.38f)
                        : v > 0.38f ? Color.Lerp(cielo2, cielo1, (v - 0.38f) / 0.24f)
                        : Color.Lerp(cielo3, cielo2, Clamp01((v - 0.2f) / 0.18f));
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W;
                Color c = cielo;
                // sol
                float dxs = (u - solX) * W / H, dys = v - solY, rs = Mathf.Sqrt(dxs * dxs + dys * dys);
                c = Color.Lerp(c, C(0xFFE9B0), Clamp01((0.075f - rs) * 300f));
                c += C(0xFFB760) * (0.35f * Mathf.Exp(-rs * 7f)); c.a = 1f;
                // templo (piramide escalonada de 9 cuerpos con templo arriba)
                float px0 = 0.62f, baseY = 0.26f, ancho = 0.25f, alto = 0.27f;
                float du = Mathf.Abs(u - px0) * W / H;
                float tv = (v - baseY) / alto;
                bool templo = false;
                if (tv >= 0f && tv < 1f)
                {
                    int cuerpo = Mathf.Min(8, (int)(tv * 9f));
                    float mitad = ancho * (1f - cuerpo * 0.075f);
                    if (du < mitad) templo = true;
                    if (du < 0.035f && tv < 0.9f) templo = true; // escalinata (se pinta mas clara abajo)
                }
                float tt = (v - baseY - alto) / 0.07f;
                if (tt >= 0f && tt < 1f && du < 0.075f && !(tt < 0.55f && Mathf.Abs(((du / 0.075f) * 5f) % 2f - 1f) < 0.35f && du < 0.06f)) templo = true;
                if (tt >= 1f && tt < 1.5f && du < 0.045f && ((int)(du * 400f)) % 3 != 0) templo = true; // cresteria
                if (templo)
                {
                    float luz = 0.10f + 0.05f * Mathf.Sin(tv * 9f * Mathf.PI);
                    c = Color.Lerp(C(0x152522), C(0x3B4A3E), luz);
                    if (du < 0.035f && tv >= 0f && tv < 0.9f) c = Color.Lerp(c, C(0x55604F), 0.35f);
                }
                // selva lejana y cercana
                if (v < selva1[x]) c = Color.Lerp(C(0x163A30), C(0x0E2A22), Clamp01((selva1[x] - v) * 4f));
                if (v < selva2[x]) c = Color.Lerp(C(0x0A1F18), C(0x04100C), Clamp01((selva2[x] - v) * 5f));
                // bruma sobre la selva
                float bruma = Mathf.Exp(-Mathf.Abs(v - 0.27f) * 30f) * 0.22f;
                c = Color.Lerp(c, C(0xE7B77A), bruma);
                c.a = 1f;
                px[y * W + x] = c;
            }
        }
        // ceibas y palmas cercanas a los lados (siluetas)
        void Palma(float cx, float cy, float alto, float inclina)
        {
            int n = 220;
            Vector2 punta = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float x0 = cx + inclina * k * k * alto, y0 = cy + k * alto;
                Disco(px, W, H, x0, y0, 7f - k * 3f, C(0x030C09));
                punta = new Vector2(x0, y0);
            }
            for (int h = 0; h < 9; h++)
            {
                float ang = h / 9f * Mathf.PI * 2f + 0.3f;
                for (int i = 0; i < 70; i++)
                {
                    float k = i / 70f;
                    float x0 = punta.x + Mathf.Cos(ang) * k * 120f, y0 = punta.y + Mathf.Sin(ang) * k * 60f - k * k * 70f;
                    Disco(px, W, H, x0, y0, 5f * (1f - k) + 1.2f, C(0x030C09));
                }
            }
        }
        Palma(90, 0, 520, 0.35f); Palma(210, 0, 380, -0.2f); Palma(1180, 0, 470, -0.3f);
        t.SetPixels(px); t.Apply();
        return t;
    }

    static void Disco(Color[] px, int W, int H, float cx, float cy, float r, Color c)
    {
        int x0 = Mathf.Max(0, (int)(cx - r - 1)), x1 = Mathf.Min(W - 1, (int)(cx + r + 1));
        int y0 = Mathf.Max(0, (int)(cy - r - 1)), y1 = Mathf.Min(H - 1, (int)(cy + r + 1));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                float a = Clamp01(r - d + 0.5f);
                if (a > 0f) px[y * W + x] = Color.Lerp(px[y * W + x], c, a);
            }
    }

    // ---------------- constructores de UI ----------------
    public static RectTransform Nodo(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    public static RectTransform Llenar(RectTransform rt, float margen = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(margen, margen); rt.offsetMax = new Vector2(-margen, -margen);
        return rt;
    }

    public static RectTransform Colocar(RectTransform rt, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = rt.anchorMax = ancla; rt.pivot = pivote; rt.anchoredPosition = pos; rt.sizeDelta = tam;
        return rt;
    }

    public static Image Imagen(Transform padre, string nombre, Sprite s, Color c, bool cortes = true)
    {
        var im = Nodo(nombre, padre).gameObject.AddComponent<Image>();
        im.sprite = s; im.color = c; im.raycastTarget = false;
        if (s != null && cortes && s.border != Vector4.zero) { im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1.4f; }
        return im;
    }

    public static RawImage Crudo(Transform padre, string nombre, Texture t, Color c)
    {
        var im = Nodo(nombre, padre).gameObject.AddComponent<RawImage>();
        im.texture = t; im.color = c; im.raycastTarget = false;
        return im;
    }

    public static Text Letra(Transform padre, string nombre, string s, Font f, int tam, Color c, TextAnchor ancla = TextAnchor.MiddleLeft, bool sombra = true)
    {
        var t = Nodo(nombre, padre).gameObject.AddComponent<Text>();
        t.font = f; t.text = s; t.fontSize = tam; t.color = c; t.alignment = ancla; t.supportRichText = true; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        if (sombra) { var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.75f); sh.effectDistance = new Vector2(1.5f, -2f); }
        return t;
    }

    /// <summary>Banda de greca repetida a lo ancho.</summary>
    public static RawImage BandaGreca(Transform padre, string nombre, Color c, float alto = 20f, float repeticionesPorAlto = 1f)
    {
        var r = Crudo(padre, nombre, Greca, c);
        r.gameObject.AddComponent<RepetirAncho>().alto = alto / repeticionesPorAlto;
        return r;
    }
}

/// <summary>Ajusta el uvRect de un RawImage para que la textura se repita a lo ancho conservando su proporcion.</summary>
[ExecuteAlways]
public class RepetirAncho : MonoBehaviour
{
    public float alto = 20f;
    public float desplazar;          // desplazamiento animado (unidades por segundo, en repeticiones)
    RawImage im; RectTransform rt; float ofs;

    void LateUpdate()
    {
        if (im == null) { im = GetComponent<RawImage>(); rt = (RectTransform)transform; }
        if (im.texture == null) return;
        float prop = im.texture.width / (float)im.texture.height;
        float rep = rt.rect.width / Mathf.Max(1f, alto * prop);
        ofs += desplazar * Time.unscaledDeltaTime;
        im.uvRect = new Rect(ofs, 0f, rep, 1f);
    }
}
