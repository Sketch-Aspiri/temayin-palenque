using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Capitulo 1, «La noche sin estrellas» (Palenque). Pasos: despertar con Xoknaay, hablar con Ix Kaab,
/// ganarse los cocuyos del alux, seguir el canto de tres buhos y cegarlos con luz, subir al Templo de las
/// Inscripciones, sembrar caoba y cedro, soplar el caracol, contestar las preguntas del sabio y despedirse
/// de Don Chuy. Todo se crea por codigo al empezar; Construir solo deja los modelos y materiales.
/// </summary>
public class Capitulo1 : MonoBehaviour
{
    public static Capitulo1 Yo;
    public const string PREF = "cap1_paso";
    public enum Paso { Despertar, Abuela, Alux, Busqueda, Cima, Siembra, Caracol, Preguntas, Chuy, Fin }

    // --- los pone Construir ---
    public TemayinControl jugador;
    public CamaraJugador camara;
    public Interfaz interfaz;
    public Volume posproceso;
    public Light sol;
    public Cap1UI ui;
    public GameObject mXok, mKaab, mAlux, mChuy, mBuho, mNicte;
    public Material matCocuyo, matJade, matTierra, matTronco, matHoja, matPiedra;

    void Awake() { Yo = this; }

    public Paso paso { get; private set; }
    public bool Activo { get; private set; }
    public bool Ocupado => enEscena || enPregunta || enTarjeta || enCodice || Time.frameCount <= libreEn + 1;

    // ---------------- lugares (x, z; la altura se busca en el suelo) ----------------
    static readonly Vector2 P_KAAB = new(-7f, 7f), P_ALUX = new(-24f, -4f), P_VIVERO = new(-15f, 17f), P_CHUY = new(-52f, 24.5f);
    static readonly Vector2[][] PERCHAS = {
        new[] { new Vector2(28, 32), new Vector2(18, 36), new Vector2(36, 31) },      // junto al Palacio
        new[] { new Vector2(-32, 5), new Vector2(-30, -14), new Vector2(-45, 8) },    // Templo de la Cruz
        new[] { new Vector2(32, -2), new Vector2(30, -18), new Vector2(45, 0) } };    // Templo del Sol
    static readonly Vector2[] COCUYOS = { new(-14, 22), new(16, 10), new(-20, -10), new(20, -4), new(0, 30) };
    static readonly Vector2[] BROTES = { new(-14, 13), new(-17.5f, 16.5f), new(-12.5f, 19) };
    static readonly Vector2 CIMA_XZ = new(0f, -18.2f);

    // ---------------- estado ----------------
    int vidas = 3, maxVidas = 3, cocuyos, plantados, cegados, preguntasBien, preguntasTotal, semillasPerdidas;
    bool frasco, caracol, jefe, jefeVisto, siembraVisto, primerSusto, primerRecarga;
    float salud, tiempo, libreEn = -10, invulnerable, tDestello;
    readonly List<string> fichas = new();
    bool iniciado, auto;
    float tPr;

    // ---------------- cosas del mundo ----------------
    Transform raiz, xok, kaab, alux, chuy;
    Muneco mxok, mkaab, malux, mchuy;
    Buho[] buhos;
    int[] perchaDe;
    Vector3 cima;
    Light luzFlash, luzFrasco;
    readonly List<(Transform t, Vector3 baseP)> clusters = new();
    readonly List<(Transform anillo, Transform tierra, bool plantado)> brotes = new();
    readonly List<(Transform t, Vector3 v, float vida)> chispas = new();
    readonly List<(Transform t, float x)> crecen = new();
    GameObject faunaObj;
    Moneda[] monedas = new Moneda[0];

    // ---------------- iluminacion ----------------
    struct L
    {
        public Color sol, cielo, ecuador, suelo, niebla, tinte;
        public float solInt, dens, exp, sat;
        public Quaternion rot;
        public static L Mezcla(L a, L b, float k) => new L
        {
            sol = Color.Lerp(a.sol, b.sol, k), cielo = Color.Lerp(a.cielo, b.cielo, k), ecuador = Color.Lerp(a.ecuador, b.ecuador, k),
            suelo = Color.Lerp(a.suelo, b.suelo, k), niebla = Color.Lerp(a.niebla, b.niebla, k), tinte = Color.Lerp(a.tinte, b.tinte, k),
            solInt = Mathf.Lerp(a.solInt, b.solInt, k), dens = Mathf.Lerp(a.dens, b.dens, k), exp = Mathf.Lerp(a.exp, b.exp, k),
            sat = Mathf.Lerp(a.sat, b.sat, k), rot = Quaternion.Slerp(a.rot, b.rot, k)
        };
    }
    L dia, noche, alba, actual, meta;
    Material cielo, cieloOriginal;
    ColorAdjustments ajuste;

    static Color Hx(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    void CapturarLuz()
    {
        if (posproceso != null) posproceso.profile.TryGet(out ajuste);
        var sky = RenderSettings.skybox;
        dia = new L
        {
            sol = sol ? sol.color : Color.white, solInt = sol ? sol.intensity : 1f, rot = sol ? sol.transform.rotation : Quaternion.identity,
            cielo = RenderSettings.ambientSkyColor, ecuador = RenderSettings.ambientEquatorColor, suelo = RenderSettings.ambientGroundColor,
            niebla = RenderSettings.fogColor, dens = RenderSettings.fogDensity,
            exp = sky && sky.HasProperty("_Exposure") ? sky.GetFloat("_Exposure") : 1f,
            tinte = sky && sky.HasProperty("_SkyTint") ? sky.GetColor("_SkyTint") : Color.gray,
            sat = ajuste != null ? ajuste.saturation.value : 0f
        };
        noche = new L { sol = Hx("#9aa6dd"), solInt = 0.9f, rot = Quaternion.Euler(48f, 152f, 0f), cielo = Hx("#5a64a0"), ecuador = Hx("#46567a"), suelo = Hx("#2a3a30"),
                        niebla = Hx("#26304a"), dens = 0.007f, exp = 0.5f, tinte = Hx("#4a5aa8"), sat = -35f };
        alba = new L { sol = Hx("#ffc890"), solInt = 1.4f, rot = Quaternion.Euler(16f, 118f, 0f), cielo = Hx("#b0aec0"), ecuador = Hx("#9a9a86"), suelo = Hx("#45503c"),
                       niebla = Hx("#dfc9b0"), dens = 0.0065f, exp = 1.0f, tinte = Hx("#eeb890"), sat = -30f };
        cieloOriginal = sky;
        if (sky != null) { cielo = new Material(sky); RenderSettings.skybox = cielo; }
    }

    void AplicarLuz(L l)
    {
        if (sol) { sol.color = l.sol; sol.intensity = l.solInt; sol.transform.rotation = l.rot; }
        RenderSettings.ambientSkyColor = l.cielo; RenderSettings.ambientEquatorColor = l.ecuador; RenderSettings.ambientGroundColor = l.suelo;
        RenderSettings.fogColor = l.niebla; RenderSettings.fogDensity = l.dens;
        if (cielo != null)
        {
            if (cielo.HasProperty("_Exposure")) cielo.SetFloat("_Exposure", l.exp);
            if (cielo.HasProperty("_SkyTint")) cielo.SetColor("_SkyTint", l.tinte);
        }
        if (ajuste != null) ajuste.saturation.value = l.sat;
    }

    void FijarLuz(L l) { meta = l; actual = l; AplicarLuz(l); }

    // ---------------- datos del codice ----------------
    public static readonly (string clave, string titulo, string texto)[] FICHAS = {
        ("palenque", "Palenque", "Palenque es Patrimonio Mundial. Sus habitantes antiguos la llamaron Lakamha', «lugar de las grandes aguas»."),
        ("baalam", "Báalam", "Palabra maya: báalam significa jaguar. Temayin es un joven báalam."),
        ("fauna", "Tucanes, saraguatos y jaguares", "El Parque Nacional de Palenque resguarda tucanes, saraguatos y jaguares, además de muchas aves y mamíferos del monte."),
        ("orquideas", "Orquídeas", "El Parque Nacional de Palenque resguarda 31 especies de orquídeas."),
        ("melipona", "Abeja melipona", "La abeja melipona no tiene aguijón. Las familias mayas la crían desde hace siglos por su miel."),
        ("alux", "Los aluxes", "Pequeños guardianes del monte en las historias de la península. Ayudan a quien pide permiso y deja todo como lo encontró."),
        ("cocuyo", "Cocuyos", "El cocuyo es un escarabajo que produce su propia luz. Se le mira, se le agradece y se le deja volver al monte."),
        ("buho", "Búhos mensajeros", "En el juego, los búhos de Ah Puch llevan mensajes desde Xibalbá, como en el Popol Vuh. Los búhos de verdad cuidan la milpa cazando roedores."),
        ("arboles", "Caoba y cedro", "Árboles del vivero forestal de Palenque. Quien toma algo del monte, siembra lo que usa."),
        ("caracol", "Caracol de viento", "Con el caracol, Temayin llama a los animales aliados de la selva."),
        ("tren", "Tren Maya", "Recorre 1,554 kilómetros y 34 estaciones por Chiapas, Tabasco, Campeche, Yucatán y Quintana Roo.") };

    int fichaSel;
    void Ficha(string clave)
    {
        if (!fichas.Contains(clave)) { fichas.Add(clave); var f = Array.Find(FICHAS, x => x.clave == clave); ui.Nota($"Nueva ficha en el Códice (J):  {f.titulo}", 4f); }
    }
    List<(string, string)> ListaFichas() => fichas.ConvertAll(c => { var f = Array.Find(FICHAS, x => x.clave == c); return (f.titulo, f.texto); });

    // =====================================================================
    // arranque
    // =====================================================================
    public static bool HayAvance => PlayerPrefs.HasKey(PREF) && PlayerPrefs.GetInt(PREF) < (int)Paso.Fin;
    public static void Borrar() => PlayerPrefs.DeleteKey(PREF);

    public void Empezar(Paso p, bool nuevo)
    {
        Yo = this; Activo = true; ui.Cabecera("CAPÍTULO 1  ·  LA NOCHE SIN ESTRELLAS");
        if (!iniciado) Preparar();
        Restaurar(p);
        if (nuevo)
            Tarjeta("CAPÍTULO 1", "LA NOCHE SIN ESTRELLAS", "Palenque, Chiapas\n\nLos búhos de Ah Puch se llevaron a la princesa Nicté.\nSolo un jaguar que sabe escuchar puede seguir su canto.", EscenaDespertar);
        else ui.Nota("Continúas desde donde Don Chuy guardó tu partida.", 4f);
    }

    public void Salir(bool exploracionLibre)
    {
        Activo = false;
        ui.Marcar(false, "", 0, 0, 0, false, 0f); ui.Aviso(null); ui.Canto(false);
        if (exploracionLibre)
        {
            FijarLuz(dia);
            foreach (var m in monedas) if (m) m.gameObject.SetActive(true);
            if (faunaObj) faunaObj.SetActive(true);
            foreach (var b in buhos) if (b) b.gameObject.SetActive(false);
        }
        if (luzFrasco) luzFrasco.enabled = false;
    }

    void Preparar()
    {
        iniciado = true;
        CapturarLuz();
        raiz = new GameObject("Capitulo 1 (mundo)").transform;
        monedas = FindObjectsByType<Moneda>(FindObjectsInactive.Include);
        var fa = FindAnyObjectByType<Fauna>(); faunaObj = fa ? fa.gameObject : null;

        Transform Crear(GameObject m, Vector2 xz, Vector3 mirar, out Muneco mu, float desde = 8f)
        {
            var go = Instantiate(m, raiz); go.SetActive(true);
            go.transform.position = Pos(xz.x, xz.y, 0f, desde);
            var d = mirar - go.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(d);
            mu = go.AddComponent<Muneco>(); mu.mira = jugador.transform;
            return go.transform;
        }
        var origen = new Vector3(0f, 0f, 12f);
        kaab = Crear(mKaab, P_KAAB, origen, out mkaab);
        alux = Crear(mAlux, P_ALUX, origen, out malux);
        chuy = Crear(mChuy, P_CHUY, new Vector3(-50f, 0f, 26f), out mchuy, 3.2f);
        var gx = Instantiate(mXok, raiz); gx.SetActive(true); xok = gx.transform; xok.position = jugador.transform.position + new Vector3(2f, 2.2f, 2f);
        mxok = gx.AddComponent<Muneco>(); mxok.mira = jugador.transform; mxok.aleteo = 55f; mxok.ritmo = 55f;

        cima = Alto(CIMA_XZ.x, CIMA_XZ.y);
        buhos = new Buho[3]; perchaDe = new int[3];
        for (int i = 0; i < 3; i++)
        {
            var go = Instantiate(mBuho, raiz); go.SetActive(true); go.name = "Buho " + (i + 1);
            var mu = go.AddComponent<Muneco>(); mu.aleteo = 3f; mu.ritmo = 2f;
            buhos[i] = go.AddComponent<Buho>(); buhos[i].muneco = mu; buhos[i].canta = true;
            foreach (var p in PERCHAS[i]) Percha(p);
        }
        foreach (var c in COCUYOS) Cocuyos(Pos(c.x, c.y, 1.2f));
        Cocuyos(cima + new Vector3(-4.5f, 1.2f, 1.2f)); Cocuyos(cima + new Vector3(4.5f, 1.2f, 1.2f));
        foreach (var b in BROTES)
        {
            var tierra = Prim(PrimitiveType.Sphere, raiz, matTierra, Pos(b.x, b.y, 0f), new Vector3(1.4f, 0.28f, 1.4f));
            var anillo = Prim(PrimitiveType.Cylinder, raiz, matJade, Pos(b.x, b.y, 0.05f), new Vector3(2.1f, 0.02f, 2.1f));
            brotes.Add((anillo.transform, tierra.transform, false));
        }
        luzFlash = new GameObject("Destello").AddComponent<Light>(); luzFlash.transform.SetParent(jugador.transform, false);
        luzFlash.transform.localPosition = new Vector3(0, 1.4f, 0.3f);
        luzFlash.type = LightType.Point; luzFlash.range = 18f; luzFlash.color = new Color(1f, 0.95f, 0.55f); luzFlash.intensity = 0f; luzFlash.shadows = LightShadows.None;
        luzFrasco = new GameObject("Frasco de cocuyos").AddComponent<Light>(); luzFrasco.transform.SetParent(jugador.transform, false);
        luzFrasco.transform.localPosition = new Vector3(0.5f, 1.2f, 0.4f);
        luzFrasco.type = LightType.Point; luzFrasco.range = 7f; luzFrasco.intensity = 1.5f; luzFrasco.color = new Color(0.8f, 1f, 0.5f); luzFrasco.shadows = LightShadows.None; luzFrasco.enabled = false;
    }

    // coloca todo segun el paso en que se empieza o se continua
    void Restaurar(Paso p)
    {
        paso = p; Guardar();
        tiempo = 0f; vidas = maxVidas = 3; cocuyos = 0; plantados = 0; cegados = 0; frasco = false; caracol = false; jefe = false; jefeVisto = false; siembraVisto = false;
        preguntasBien = preguntasTotal = semillasPerdidas = 0; primerSusto = primerRecarga = false;
        fichas.Clear(); Ficha0("palenque"); Array.Clear(cegadoFlag, 0, 3);
        foreach (var m in monedas) if (m) m.gameObject.SetActive(false);
        if (faunaObj) faunaObj.SetActive(p >= Paso.Caracol + 0 && p > Paso.Caracol);
        if (p >= Paso.Abuela) { Ficha0("baalam"); Ficha0("fauna"); Ficha0("orquideas"); Ficha0("melipona"); }
        if (p >= Paso.Busqueda) { frasco = true; cocuyos = 5; Ficha0("alux"); Ficha0("cocuyo"); Ficha0("buho"); }
        if (p >= Paso.Siembra) { caracol = true; Ficha0("caracol"); Ficha0("arboles"); }
        if (p >= Paso.Caracol) { plantados = 3; maxVidas = vidas = 6; }
        if (p >= Paso.Chuy) Ficha0("tren");
        luzFrasco.enabled = frasco;
        cegados = p >= Paso.Cima ? 3 : 0;
        salud = p switch { Paso.Despertar => 0.05f, Paso.Abuela => 0.08f, Paso.Alux => 0.12f, Paso.Busqueda => 0.15f, Paso.Cima => 0.45f, Paso.Siembra => 0.62f, Paso.Caracol => 0.9f, _ => 1f };
        FijarLuz(p <= Paso.Cima ? noche : p <= Paso.Siembra ? alba : dia);
        if (p == Paso.Caracol) { meta = alba; actual = alba; AplicarLuz(alba); }

        // buhos
        for (int i = 0; i < 3; i++)
        {
            var b = buhos[i]; b.gameObject.SetActive(p >= Paso.Busqueda && p <= Paso.Cima);
            perchaDe[i] = 0;
            if (p == Paso.Cima) { b.Posar(cima + new Vector3(i * 2f - 2f, 4f, 1f)); b.canta = false; }
            else { b.canta = true; var q = PERCHAS[i][0]; b.Posar(Pos(q.x, q.y, 2.35f)); }
        }
        rap = null;
        // brotes
        for (int i = 0; i < brotes.Count; i++)
        {
            bool visible = p == Paso.Siembra, hecho = p >= Paso.Caracol;
            brotes[i] = (brotes[i].anillo, brotes[i].tierra, hecho);
            brotes[i].anillo.gameObject.SetActive(visible); brotes[i].tierra.gameObject.SetActive(visible || hecho);
            if (hecho) Sembrar(i, true);
        }
        // personajes
        kaab.position = Pos((p >= Paso.Siembra ? P_VIVERO : P_KAAB).x, (p >= Paso.Siembra ? P_VIVERO : P_KAAB).y, 0f);
        kaab.rotation = Quaternion.LookRotation(new Vector3(1f, 0f, 0.2f));
        alux.gameObject.SetActive(p <= Paso.Alux);
        Teletransporte(p);
    }

    // los búhos nacen apagados: al empezar la búsqueda se encienden, cada uno en su primer pilar
    void ActivarBuhos()
    {
        for (int i = 0; i < 3; i++)
        {
            var b = buhos[i]; b.gameObject.SetActive(true); perchaDe[i] = 0; cegadoFlag[i] = false;
            b.canta = true; var q = PERCHAS[i][0]; b.Posar(Pos(q.x, q.y, 2.35f));
        }
    }

    void Ficha0(string clave) { if (!fichas.Contains(clave)) fichas.Add(clave); }

    void Teletransporte(Paso p)
    {
        if (p == Paso.Despertar) return;
        Vector3 d = p == Paso.Chuy ? Pos(-47f, 24f, 0f, 3.2f) : p == Paso.Siembra || p == Paso.Preguntas ? Pos(-9f, 14f, 0f) : new Vector3(0f, 0.1f, 12f);
        jugador.Teletransportar(d, p == Paso.Chuy ? -90f : 180f);
        camara.Colocar(jugador.transform.eulerAngles.y, 20f, 7.5f);
    }

    void Guardar() { PlayerPrefs.SetInt(PREF, (int)paso); PlayerPrefs.Save(); }
    void IrA(Paso p) { paso = p; Guardar(); }

    // =====================================================================
    // utilidades de mundo
    // =====================================================================
    static Vector3 Pos(float x, float z, float arriba = 0f, float desde = 8f)
    {
        float h0 = Geo.BaseH(x, z);
        if (Physics.Raycast(new Vector3(x, h0 + desde, z), Vector3.down, out var hit, desde + 12f, ~((1 << 8) | (1 << 9) | (1 << 2)), QueryTriggerInteraction.Ignore))
            return new Vector3(x, hit.point.y + arriba, z);
        return new Vector3(x, h0 + arriba, z);
    }

    static Vector3 Alto(float x, float z)
    {
        if (Physics.Raycast(new Vector3(x, 40f, z), Vector3.down, out var hit, 60f, ~((1 << 8) | (1 << 9) | (1 << 2)), QueryTriggerInteraction.Ignore)) return hit.point;
        return new Vector3(x, 9f, z);
    }

    GameObject Prim(PrimitiveType tipo, Transform padre, Material m, Vector3 pos, Vector3 escala)
    {
        var go = GameObject.CreatePrimitive(tipo);
        var c = go.GetComponent<Collider>(); c.enabled = false; Destroy(c);
        go.transform.SetParent(padre, false); go.transform.position = pos; go.transform.localScale = escala;
        var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    void Percha(Vector2 xz)
    {
        var s = Pos(xz.x, xz.y, 0f);
        Prim(PrimitiveType.Cylinder, raiz, matPiedra, s + Vector3.up * 1.15f, new Vector3(0.55f, 1.15f, 0.55f));
        Prim(PrimitiveType.Cylinder, raiz, matPiedra, s + Vector3.up * 2.3f, new Vector3(0.85f, 0.08f, 0.85f));
    }

    void Cocuyos(Vector3 centro)
    {
        var g = new GameObject("Cocuyos").transform; g.SetParent(raiz, false); g.position = centro;
        for (int i = 0; i < 5; i++)
        {
            var o = Prim(PrimitiveType.Sphere, g, matCocuyo, centro + new Vector3(Mathf.Sin(i * 2.1f), Mathf.Cos(i * 1.7f) * 0.4f, Mathf.Cos(i * 2.9f)) * 0.7f, Vector3.one * 0.14f);
            o.name = "cocuyo";
        }
        var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = centro;
        l.type = LightType.Point; l.range = 7f; l.intensity = 1.6f; l.color = new Color(0.75f, 1f, 0.45f); l.shadows = LightShadows.None;
        clusters.Add((g, centro));
    }

    void Sembrar(int i, bool yaCreceDeGolpe)
    {
        var b = brotes[i];
        var arbol = new GameObject(i % 2 == 0 ? "Caoba" : "Cedro").transform; arbol.SetParent(raiz, false);
        var p = b.tierra.position;
        arbol.position = p;
        Prim(PrimitiveType.Cylinder, arbol, matTronco, p + Vector3.up * 1.4f, new Vector3(0.28f, 1.4f, 0.28f));
        Prim(PrimitiveType.Sphere, arbol, matHoja, p + Vector3.up * 3.1f, new Vector3(2.2f, 1.9f, 2.2f));
        Prim(PrimitiveType.Sphere, arbol, matHoja, p + new Vector3(0.7f, 2.5f, 0.3f), new Vector3(1.4f, 1.2f, 1.4f));
        if (!yaCreceDeGolpe) { arbol.localScale = Vector3.one * 0.05f; crecen.Add((arbol, 0f)); }
        // la escala se aplica sobre el origen del arbol: el pivote queda en el suelo
    }

    // =====================================================================
    // dialogos y cinematicas
    // =====================================================================
    List<Toma> cola; int ti; float tToma; Action alFinEscena; bool enEscena, esCine;
    Vector3 camPos, camDestino; Quaternion camRot;
    Toma actual_;

    Toma T(string quien, string texto, Transform habla = null, Action entra = null) => new Toma { quien = quien, texto = texto, habla = habla, entra = entra };

    void Reproducir(List<Toma> tomas, bool cine, Action fin)
    {
        cola = tomas; ti = -1; alFinEscena = fin; enEscena = true; esCine = cine;
        Juego.Bloqueado = true; camara.enabled = false;
        camPos = camara.transform.position; camRot = camara.transform.rotation;
        Siguiente();
    }

    void Siguiente()
    {
        ti++;
        if (ti >= cola.Count) { TerminarEscena(false); return; }
        actual_ = cola[ti]; tToma = 0f;
        foreach (var m in new[] { mxok, mkaab, malux, mchuy }) if (m) m.hablando = false;
        if (actual_.habla) { var m = actual_.habla.GetComponent<Muneco>(); if (m) m.hablando = true; }
        ui.Dialogo(actual_, esCine);
        actual_.entra?.Invoke();
    }

    void TerminarEscena(bool saltada)
    {
        if (saltada) for (int k = ti + 1; k < cola.Count; k++) cola[k].entra?.Invoke();
        enEscena = false; ui.Dialogo(null, false);
        foreach (var m in new[] { mxok, mkaab, malux, mchuy }) if (m) m.hablando = false;
        libreEn = Time.frameCount;
        if (!enPregunta && !enTarjeta) { Juego.Bloqueado = false; }
        camara.enabled = true; camara.Colocar(camara.yaw, camara.pitch, camara.dist);
        var f = alFinEscena; alFinEscena = null; f?.Invoke();
    }

    bool Pulsado => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0);

    void UpdateEscena(float dt)
    {
        tToma += dt;
        if (Input.GetKeyDown(KeyCode.Escape)) { TerminarEscena(true); return; }
        float dur = Mathf.Max(3.8f, actual_.texto.Length * 0.065f);
        if ((tToma > 0.35f && Pulsado) || (esCine && tToma > dur) || (auto && tToma > 0.7f)) { Siguiente(); return; }
        // camara
        Vector3 pos = camPos; Vector3 mira = camPos + camRot * Vector3.forward;
        var a = actual_;
        if (a.camDesde.HasValue)
        {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tToma / dur));
            pos = Vector3.Lerp(a.camDesde.Value, a.camHasta ?? a.camDesde.Value, k);
            mira = a.miraA ?? (a.habla ? a.habla.position + Vector3.up : jugador.transform.position + Vector3.up);
        }
        else if (a.habla)
        {
            var h = a.habla.position; var j = jugador.transform.position;
            var haciaJ = j - h; haciaJ.y = 0f; haciaJ = haciaJ.sqrMagnitude > 0.01f ? haciaJ.normalized : Vector3.forward;
            var lado = Vector3.Cross(Vector3.up, haciaJ);
            bool vuela = a.habla == xok;
            pos = h + haciaJ * (vuela ? 2.6f : 4.0f) + lado * (vuela ? 0.9f : 1.9f) + Vector3.up * (vuela ? 0.5f : 1.55f);
            mira = h + Vector3.up * (vuela ? 0.1f : 1.1f);
        }
        camPos = Vector3.Lerp(camPos, pos, 1f - Mathf.Exp(-5f * dt));
        camRot = Quaternion.Slerp(camRot, Quaternion.LookRotation(mira - camPos, Vector3.up), 1f - Mathf.Exp(-6f * dt));
        camara.transform.SetPositionAndRotation(camPos, camRot);
    }

    // ---------------- tarjetas (pantallas de texto) ----------------
    bool enTarjeta; float tTarjeta; Action alCerrarTarjeta; bool tarjetaFinal;

    void Tarjeta(string sobre, string titulo, string cuerpo, Action fin, string ayuda = null, bool final = false)
    {
        enTarjeta = true; tTarjeta = 0f; alCerrarTarjeta = fin; tarjetaFinal = final;
        Juego.Bloqueado = true;
        ui.Tarjeta(sobre, titulo, cuerpo, ayuda ?? "ESPACIO / ENTER  continuar");
        SonidoUI.Logro();
    }

    void UpdateTarjeta(float dt)
    {
        tTarjeta += dt;
        if (tTarjeta < 0.5f) return;
        if (tarjetaFinal)
        {
            if (Input.GetKeyDown(KeyCode.M)) { Cerrar(); interfaz.IrAlMenu(); }
            else if (Input.GetKeyDown(KeyCode.L)) { alCerrarTarjeta = () => { Salir(true); interfaz.SeguirLibre(); }; Cerrar(); }
            else if (Pulsado) { Cerrar(); }
            return;
        }
        if (Pulsado || auto) Cerrar();
    }

    void Cerrar()
    {
        enTarjeta = false; ui.Tarjeta(null, null, null); libreEn = Time.frameCount;
        if (!enEscena && !enPregunta) Juego.Bloqueado = false;
        var f = alCerrarTarjeta; alCerrarTarjeta = null; f?.Invoke();
    }

    // ---------------- preguntas del sabio ----------------
    class Pr { public string q, explica; public string[] r; public int ok; }
    bool enPregunta; Pr prAct; int marcada, intentos; Action<bool> alResponder; string notaPr;

    void Preguntar(Pr p, Action<bool> fin)
    {
        prAct = p; marcada = 0; intentos = 0; tPr = 0f; alResponder = fin; enPregunta = true; notaPr = "Elige con ↑ ↓ y ENTER, con las teclas 1 2 3 o con el ratón. Si fallas, se explica y se repite sin castigo.";
        Juego.Bloqueado = true; ui.OpcionElegida = 0;
        ui.MostrarPregunta(p.q, p.r, marcada, notaPr);
    }

    void UpdatePregunta(float dt)
    {
        int elegir = 0; tPr += dt;
        if (auto && tPr > 0.8f) { Responder(prAct.ok); return; }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) marcada = (marcada + 2) % 3;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) marcada = (marcada + 1) % 3;
        if (Input.GetKeyDown(KeyCode.Alpha1)) elegir = 1; if (Input.GetKeyDown(KeyCode.Alpha2)) elegir = 2; if (Input.GetKeyDown(KeyCode.Alpha3)) elegir = 3;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)) elegir = marcada + 1;
        if (ui.OpcionElegida > 0) { elegir = ui.OpcionElegida; ui.OpcionElegida = 0; }
        if (elegir > 0) Responder(elegir - 1);
        else ui.MostrarPregunta(prAct.q, prAct.r, marcada, notaPr);
    }

    void Responder(int i)
    {
        marcada = i; intentos++;
        if (i == prAct.ok)
        {
            enPregunta = false; ui.MostrarPregunta(null, null, 0, null); libreEn = Time.frameCount;
            if (!enEscena && !enTarjeta) Juego.Bloqueado = false;
            SonidoUI.Aceptar(); preguntasTotal++; if (intentos == 1) preguntasBien++;
            var f = alResponder; alResponder = null; f?.Invoke(intentos == 1);
        }
        else
        {
            SonidoUI.Volver();
            notaPr = "No es esa, y no pasa nada. " + prAct.explica + " Inténtalo de nuevo.";
            ui.MostrarPregunta(prAct.q, prAct.r, marcada, notaPr);
        }
    }

    // ---------------- codice ----------------
    bool enCodice;
    void AbrirCodice()
    {
        enCodice = true; Juego.Bloqueado = true; Time.timeScale = 0f; fichaSel = 0;
        ui.MostrarCodice(ListaFichas(), fichaSel);
    }
    void CerrarCodice() { enCodice = false; Time.timeScale = 1f; ui.MostrarCodice(null, 0); libreEn = Time.frameCount; if (!enEscena && !enPregunta && !enTarjeta) Juego.Bloqueado = false; }
    void UpdateCodice()
    {
        int n = fichas.Count;
        if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Escape)) { CerrarCodice(); return; }
        if (n > 0 && (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))) fichaSel = (fichaSel + 1) % n;
        if (n > 0 && (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))) fichaSel = (fichaSel + n - 1) % n;
        ui.MostrarCodice(ListaFichas(), fichaSel);
    }

    // =====================================================================
    // guion de cada paso
    // =====================================================================
    void EscenaDespertar()
    {
        xok.position = jugador.transform.position + new Vector3(2.5f, 2.4f, 3.5f);
        Reproducir(new List<Toma> {
            T("XOKNÁAY", "¡Temayin! ¡Despierta! Soy Xoknáay, una abeja melipona. No tengo aguijón, pero sí muy buen oído.", xok),
            T("XOKNÁAY", "Los búhos de Ah Puch se llevaron a la princesa Nicté. Mira el cielo: la noche se quedó sin estrellas.", xok),
            T("XOKNÁAY", "Yo te guiaré. Mi regla es una sola: mira antes de tocar. Primero, vamos con la abuela Ix Kaab, en la Gran Plaza.", xok, () => Ficha("melipona")) },
            true, () => { IrA(Paso.Abuela); salud = 0.08f; });
    }

    void HablarAbuela()
    {
        Reproducir(new List<Toma> {
            T("IX KAAB", "Báalam… sí, eres tú. En maya, báalam quiere decir jaguar. Y un jaguar sabe escuchar.", kaab, () => { Ficha("baalam"); Ficha("fauna"); Ficha("orquideas"); }),
            T("IX KAAB", "Esta selva guarda tucanes, saraguatos, jaguares y hasta treinta y una especies de orquídeas. Hoy está en silencio, y eso me asusta.", kaab),
            T("IX KAAB", "Los búhos de Xibalbá cantan en la oscuridad. Esta noche los ojos no sirven: síguelos por su canto.", kaab),
            T("IX KAAB", "Y solo la luz de los cocuyos los ciega. Los aluxes saben dónde hay cocuyos. Busca al alux entre la plaza y el Templo de la Cruz.", kaab),
            T("XOKNÁAY", "Los aluxes ayudan a quien pide permiso y deja todo como lo encontró. ¡Vamos!", xok) },
            false, () => { IrA(Paso.Alux); salud = 0.12f; });
    }

    static readonly Pr ACERTIJO = new Pr
    {
        q = "Antes de tomar algo del monte, ¿qué se hace?",
        r = new[] { "Pedir permiso y dejar todo como estaba", "Tomar lo que se pueda, rápido", "Cortar una rama para llevarla de recuerdo" },
        ok = 0, explica = "El monte se cuida pidiendo permiso, tomando solo lo necesario y dejando todo como estaba."
    };

    void HablarAlux()
    {
        Reproducir(new List<Toma> {
            T("ALUX", "¿Quién camina por mi monte a esta hora? Ah, el jaguar que escucha. Te estaba esperando.", alux, () => Ficha("alux")),
            T("ALUX", "Te daré cocuyos si respondes bien mi acertijo.", alux) },
            false, () => Preguntar(ACERTIJO, _ => Reproducir(new List<Toma> {
                T("ALUX", "Bien dicho. Toma este frasco con cocuyos: con F sueltas su luz. Después los dejas ir, y vuelven al monte.", alux, () => { frasco = true; cocuyos = 5; luzFrasco.enabled = true; Ficha("cocuyo"); }),
                T("ALUX", "Hay más cocuyos en los claros del monte. Cuando se acaben, pasa junto a ellos y se recargan.", alux),
                T("XOKNÁAY", "Los búhos cantan entre el Palacio y los templos. ¡Escucha bien! Camina despacio: si corres, se asustan.", xok, () => Ficha("buho")) },
                false, () => { IrA(Paso.Busqueda); salud = 0.15f; ActivarBuhos(); Aviso("Sigue el canto de los búhos", 4f); })));
    }

    // ---------------- busqueda de los buhos ----------------
    void UpdateBusqueda(float dt)
    {
        var jp = jugador.transform.position;
        for (int i = 0; i < 3; i++)
        {
            var b = buhos[i];
            if (b.Cegado > 0f || b.Volando || !b.gameObject.activeSelf || cegadoFlag[i]) continue;
            float d = Vector3.Distance(b.transform.position, jp);
            if (d < 11f && jugador.Rapidez > 5.2f || d < 2.2f)
            {
                perchaDe[i] = (perchaDe[i] + 1) % 3;
                var q = PERCHAS[i][perchaDe[i]];
                b.Alerta(true);
                b.Volar(Pos(q.x, q.y, 2.35f), 1.5f, 4f, () => b.Alerta(false));
                if (!primerSusto) { primerSusto = true; ui.Nota("¡Se asustó! Camina despacio para acercarte a un búho.", 4.5f); }
            }
        }
    }

    readonly bool[] cegadoFlag = new bool[3];

    void Destello()
    {
        if (cocuyos <= 0) { ui.Nota("No te quedan cocuyos. Pasa junto a un claro brillante para recargar el frasco.", 3.5f); return; }
        cocuyos--; tDestello = 0.8f; SonidoUI.Aceptar();
        for (int i = 0; i < 14; i++)
        {
            var o = Prim(PrimitiveType.Sphere, raiz, matCocuyo, jugador.transform.position + Vector3.up * 1.4f, Vector3.one * 0.18f);
            var v = UnityEngine.Random.onUnitSphere; v.y = Mathf.Abs(v.y) * 0.6f;
            chispas.Add((o.transform, v * UnityEngine.Random.Range(7f, 13f), 0.7f));
        }
        var centro = jugador.transform.position + Vector3.up * 1.2f;
        if (paso == Paso.Busqueda)
        {
            for (int i = 0; i < 3; i++)
                if (!cegadoFlag[i] && buhos[i].Cegado <= 0f && Vector3.Distance(buhos[i].transform.position + Vector3.up * 0.6f, centro) < 9.5f) { StartCoroutine(Cegado(i)); }
        }
        else if (jefe && rap != null) GolpeJefe(centro);
    }

    IEnumerator Cegado(int i)
    {
        cegadoFlag[i] = true; cegados++; salud = Mathf.Min(0.45f, 0.15f + cegados * 0.1f);
        var b = buhos[i]; b.Cegar(1.4f); b.canta = false;
        ui.Nota($"¡Búho cegado!  {cegados} de 3", 3f);
        yield return new WaitForSeconds(1.3f);
        b.Volar(cima + new Vector3(i * 2f - 2f, 4f, 1f), 3.2f, 9f);
        if (cegados >= 3)
        {
            yield return new WaitForSeconds(2.2f);
            Reproducir(new List<Toma> {
                T("XOKNÁAY", "¡Los tres huyen hacia el Templo de las Inscripciones! Sube por la escalinata marcada: los vestigios no se escalan ni se rompen.", xok),
                T("XOKNÁAY", "Arriba te esperan. Cuando piquen contra ti, suelta la luz justo a tiempo.", xok) },
                false, () => { IrA(Paso.Cima); salud = 0.45f; foreach (var bu in buhos) { bu.gameObject.SetActive(true); bu.canta = false; } });
        }
    }

    // ---------------- jefe: los tres buhos en el templo ----------------
    class Rap { public Buho b; public int golpes, fase; public float t, ang; public bool fuera; public Vector3 desde, objetivo; }
    Rap[] rap; float tAtaque, recarga; Vector3 arena => cima + new Vector3(0f, 3.8f, 3.4f);

    void IniciarJefe()
    {
        jefeVisto = true;
        Reproducir(new List<Toma> {
            T("XOKNÁAY", "¡Ahí están! Cuando uno baje en picada, lo verás ponerse rojo. ¡Esquívalo o ciégalo con la luz!", xok),
            T("XOKNÁAY", "Cada búho necesita dos destellos. Y tranquilo: si te quedas sin semillas, te damos otra oportunidad.", xok, () => { ComenzarJefe(); }) },
            false, null);
    }

    void ComenzarJefe()
    {
        jefe = true; vidas = maxVidas; cocuyos = 5; recarga = 0f; tAtaque = 3f;
        rap = new Rap[3];
        for (int i = 0; i < 3; i++) { buhos[i].gameObject.SetActive(true); rap[i] = new Rap { b = buhos[i], ang = i * 2.094f }; buhos[i].canta = false; buhos[i].Posar(arena + Vector3.right * 6f); }
    }

    Vector3 Anillo(Rap r) => arena + new Vector3(Mathf.Cos(r.ang) * 6.0f, Mathf.Sin(r.ang * 2f) * 0.7f, Mathf.Sin(r.ang) * 4.2f);

    void UpdateJefe(float dt)
    {
        if (rap == null) return;
        var jp = jugador.transform.position; var pecho = jp + Vector3.up * 1.1f;
        bool arriba = jp.y > cima.y - 1.5f && Vector2.Distance(new Vector2(jp.x, jp.z), new Vector2(cima.x, cima.z)) < 9f;
        invulnerable = Mathf.Max(0f, invulnerable - dt);
        recarga += dt; if (recarga > 3.2f && cocuyos < 5) { cocuyos++; recarga = 0f; }
        bool ataca = false;
        for (int i = 0; i < rap.Length; i++)
        {
            var r = rap[i]; if (r.fuera) continue;
            var b = r.b; r.t += dt;
            if (b.Volando) continue;
            switch (r.fase)
            {
                case 0:
                    r.ang += dt * (i % 2 == 0 ? 0.75f : -0.75f);
                    Mover(b, Anillo(r), dt, 8f);
                    break;
                case 1: // avisa: se pone rojo sobre Temayin
                    ataca = true;
                    Mover(b, pecho + Vector3.up * 3.6f, dt, 5f);
                    if (r.t > 1.1f) { r.fase = 2; r.t = 0f; r.desde = b.transform.position; r.objetivo = pecho; }
                    break;
                case 2: // pica
                    ataca = true;
                    b.transform.position = Vector3.Lerp(r.desde, r.objetivo, Mathf.Clamp01(r.t / 0.8f));
                    Mirar(b, r.objetivo - r.desde);
                    if (invulnerable <= 0f && Vector3.Distance(b.transform.position + Vector3.up * 0.5f, pecho) < 1.5f) { Dano(b.transform.position); r.fase = 3; r.t = 0f; b.Alerta(false); }
                    else if (r.t > 0.8f) { r.fase = 3; r.t = 0f; b.Alerta(false); }
                    break;
                case 3: // vuelve al circulo
                    if (r.t == dt) r.desde = b.transform.position;
                    b.transform.position = Vector3.Lerp(r.desde, Anillo(r), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(r.t / 1.2f)));
                    if (r.t > 1.2f) r.fase = 0;
                    break;
                case 4: // cegado
                    if (b.Cegado <= 0f) { r.fase = 3; r.t = 0f; }
                    break;
            }
        }
        tAtaque -= dt;
        if (arriba && !ataca && tAtaque <= 0f)
        {
            var libres = new List<Rap>(); foreach (var r in rap) if (!r.fuera && r.fase == 0) libres.Add(r);
            if (libres.Count > 0) { var r = libres[UnityEngine.Random.Range(0, libres.Count)]; r.fase = 1; r.t = 0f; r.b.Alerta(true); }
            tAtaque = UnityEngine.Random.Range(2.2f, 3.2f);
        }
    }

    void Mover(Buho b, Vector3 a, float dt, float vel)
    {
        b.transform.position = Vector3.MoveTowards(b.transform.position, a, vel * dt * Mathf.Max(1f, Vector3.Distance(b.transform.position, a) * 0.6f));
        Mirar(b, a - b.transform.position);
    }

    static void Mirar(Buho b, Vector3 d)
    {
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f) b.transform.rotation = Quaternion.Slerp(b.transform.rotation, Quaternion.LookRotation(d), 0.2f);
    }

    void GolpeJefe(Vector3 centro)
    {
        foreach (var r in rap)
        {
            if (r.fuera || r.fase == 4 || Vector3.Distance(r.b.transform.position + Vector3.up * 0.6f, centro) > 9.5f) continue;
            r.golpes++; r.fase = 4; r.b.Cegar(1.3f);
            if (r.golpes >= 2) { r.fuera = true; var b = r.b; StartCoroutine(Huye(b)); }
        }
        int quedan = 0; foreach (var r in rap) if (!r.fuera) quedan++;
        ui.Nota(quedan > 0 ? $"¡Buen destello!  Quedan {quedan} búhos" : "¡Los tres búhos quedaron ciegos!", 2.5f);
        if (quedan == 0) StartCoroutine(Victoria());
    }

    IEnumerator Huye(Buho b)
    {
        yield return new WaitForSeconds(1.2f);
        b.Volar(arena + new Vector3(UnityEngine.Random.Range(-30f, 30f), 28f, -70f), 3.5f, 10f, () => b.gameObject.SetActive(false));
    }

    void Dano(Vector3 desde)
    {
        vidas--; semillasPerdidas++; invulnerable = 2f;
        SonidoUI.Volver();
        if (vidas > 0) ui.Nota($"¡Auch! Perdiste una semilla de ceiba. Te quedan {vidas}.", 3f);
        else
        {
            Tarjeta("RESPIRA, TEMAYIN", "Los búhos se alejan un instante", "Nadie te castiga: un jaguar vuelve a intentarlo.\nTus semillas se recuperan y el frasco se llena otra vez.", () =>
            {
                vidas = maxVidas; cocuyos = 5; invulnerable = 2f; tAtaque = 3f;
                foreach (var r in rap) if (!r.fuera) { r.fase = 0; r.b.Alerta(false); }
            }, "ESPACIO / ENTER  volver a intentar");
        }
    }

    IEnumerator Victoria()
    {
        yield return new WaitForSeconds(1.8f);
        jefe = false;
        FijarLuzSuave(alba);
        var vision = Instantiate(mNicte, raiz); vision.SetActive(false);
        var luzN = new GameObject("Luz de Nicte").AddComponent<Light>(); luzN.type = LightType.Point; luzN.range = 9f; luzN.intensity = 0f; luzN.color = new Color(0.7f, 1f, 0.85f);
        var jade = Prim(PrimitiveType.Sphere, raiz, matJade, cima + new Vector3(0f, 6f, 0.5f), Vector3.one * 0.5f); jade.SetActive(false);
        var pj = jugador.transform.position;
        Reproducir(new List<Toma> {
            T("XOKNÁAY", "¡Lo lograste, Temayin! Escucha: ya no hay canto. Solo el viento.", xok),
            new Toma { quien = "NICTÉ", texto = "Temayin… oí tu paso entre los árboles. No vengas a pelear por mí: ven a recordar conmigo.",
                camDesde = cima + new Vector3(2.6f, 2.2f, 4.5f), camHasta = cima + new Vector3(1.4f, 2.0f, 3.2f), miraA = cima + new Vector3(0f, 2.1f, -1f),
                entra = () => { vision.SetActive(true); vision.transform.position = cima + new Vector3(0f, 0.4f, -1f); vision.transform.rotation = Quaternion.LookRotation(pj - vision.transform.position); luzN.transform.position = cima + new Vector3(0f, 3f, 1f); luzN.intensity = 2.2f; } },
            new Toma { quien = "NICTÉ", texto = "Una cuenta de mi collar cayó del último búho. Guárdala: cada cuenta es un día que el Mayab recuerda.",
                camDesde = cima + new Vector3(-2.2f, 3.6f, 5.5f), camHasta = cima + new Vector3(-0.5f, 3.0f, 3.2f), miraA = cima + new Vector3(0f, 4.2f, 0f),
                entra = () => { jade.SetActive(true); } },
            T("XOKNÁAY", "Nicté se desvaneció como la bruma… pero te dejó dos regalos.", xok, () => { vision.SetActive(false); luzN.intensity = 0f; }) },
            true, () =>
            {
                Destroy(vision); Destroy(luzN.gameObject); Destroy(jade);
                Tarjeta("PRIMER SELLO", "IMIX", "La primera cuenta de jade del collar de Nicté.\nHay veinte, una por cada día del calendario maya.", () =>
                    Tarjeta("NUEVO OBJETO", "CARACOL DE VIENTO", "Llama a los animales aliados de la selva.\nPulsa C para soplarlo.", () =>
                    {
                        caracol = true; Ficha("caracol"); Ficha("arboles"); IrA(Paso.Siembra); salud = 0.6f; Aviso("Ve al vivero, al oeste de la plaza", 5f);
                        foreach (var b in brotes) { }
                        for (int i = 0; i < brotes.Count; i++) { brotes[i].anillo.gameObject.SetActive(true); brotes[i].tierra.gameObject.SetActive(true); }
                        kaab.position = Pos(P_VIVERO.x, P_VIVERO.y); kaab.rotation = Quaternion.LookRotation(new Vector3(1f, 0f, 0.2f));
                    }));
            });
    }

    void FijarLuzSuave(L l) { meta = l; }

    // ---------------- siembra ----------------
    void UpdateSiembra(float dt)
    {
        if (!siembraVisto && Vector3.Distance(jugador.transform.position, kaab.position) < 9f)
        {
            siembraVisto = true;
            Reproducir(new List<Toma> {
                T("IX KAAB", "Un bosque herido se cura sembrando. Aquí tienes tres brotes: dos de caoba y uno de cedro, del vivero forestal.", kaab, () => Ficha("arboles")),
                T("IX KAAB", "Lo que tomamos del monte, lo devolvemos. Cada árbol que siembres te dará una semilla de ceiba y hará que la selva recupere su color.", kaab) },
                false, null);
        }
    }

    bool CercaBrote(out int idx)
    {
        idx = -1; float mejor = 3.2f;
        for (int i = 0; i < brotes.Count; i++)
        {
            if (brotes[i].plantado) continue;
            float d = Vector3.Distance(jugador.transform.position, brotes[i].tierra.position);
            if (d < mejor) { mejor = d; idx = i; }
        }
        return idx >= 0;
    }

    void Plantar(int i)
    {
        brotes[i] = (brotes[i].anillo, brotes[i].tierra, true);
        brotes[i].anillo.gameObject.SetActive(false);
        Sembrar(i, false); plantados++; salud = Mathf.Min(0.9f, 0.6f + plantados * 0.1f);
        maxVidas = Mathf.Min(6, maxVidas + 1); vidas = Mathf.Min(maxVidas, vidas + 1); SonidoUI.Logro();
        ui.Nota($"¡Sembraste un {(i % 2 == 0 ? "árbol de caoba" : "cedro")}!  +1 semilla de ceiba  ({plantados}/3)", 3.5f);
        meta = L.Mezcla(alba, dia, plantados * 0.15f);
        if (plantados >= 3)
            Reproducir(new List<Toma> {
                T("IX KAAB", "Tres árboles nuevos. Esta tierra ya recuerda su nombre.", kaab),
                T("XOKNÁAY", "Ahora sopla el caracol de viento, Temayin. ¡Pulsa C! Que los animales sepan que la selva volvió a hablar.", xok) },
                false, () => { IrA(Paso.Caracol); salud = 0.9f; });
    }

    // ---------------- caracol ----------------
    static AudioClip sonidoCaracol;
    void SoplarCaracol()
    {
        if (!caracol) return;
        if (sonidoCaracol == null)
        {
            const int SR = 44100; var d = new float[SR * 2];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, f = 196f * (1f + 0.12f * Mathf.Min(t, 0.5f));
                float e = Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1.9f - t) * 4f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 3f * t)) * 0.3f * e;
            }
            sonidoCaracol = AudioClip.Create("caracol", d.Length, 1, SR, false); sonidoCaracol.SetData(d, 0);
        }
        AudioSource.PlayClipAtPoint(sonidoCaracol, jugador.transform.position + Vector3.up * 1.5f, 0.9f);
        if (paso != Paso.Caracol) { ui.Nota("Los animales de la selva te escuchan.", 3f); return; }
        IrA(Paso.Preguntas); salud = 1f; meta = dia;
        if (faunaObj) faunaObj.SetActive(true);
        Reproducir(new List<Toma> {
            T("XOKNÁAY", "¡Mira al cielo! Las guacamayas y las mariposas regresaron. El amanecer ya no es gris.", xok),
            T("XOKNÁAY", "Ix Kaab quiere hacerte tres preguntas antes de que parta el tren. Búscala en el vivero.", xok) },
            true, () => { });
    }

    // ---------------- preguntas de Ix Kaab ----------------
    static readonly Pr[] SABIO = {
        new Pr { q = "¿Qué título mundial tiene Palenque?", r = new[] { "Patrimonio Mundial", "Capital del henequén", "Ciudad amurallada" }, ok = 0, explica = "Palenque es Patrimonio Mundial." },
        new Pr { q = "¿Cuántas especies de orquídeas resguarda su Parque Nacional?", r = new[] { "13", "31", "310" }, ok = 1, explica = "El Parque Nacional de Palenque resguarda 31 especies de orquídeas." },
        new Pr { q = "En maya, ¿qué significa báalam?", r = new[] { "Jaguar", "Agua", "Camino" }, ok = 0, explica = "Báalam quiere decir jaguar." } };

    void PreguntasAbuela()
    {
        Reproducir(new List<Toma> {
            T("IX KAAB", "Antes de que te vayas: tres preguntas del sabio. Si fallas, no pasa nada; se explica y se repite.", kaab) },
            false, () => Siguientepr(0));
    }

    void Siguientepr(int i)
    {
        if (i >= SABIO.Length)
        {
            Reproducir(new List<Toma> {
                T("IX KAAB", "Un jaguar que escucha, aprende. Don Chuy te espera en la estación, con el tren. Que el camino sea bueno.", kaab) },
                false, () => { IrA(Paso.Chuy); salud = 1f; Aviso("Ve a la estación, al oeste", 4f); });
            return;
        }
        Preguntar(SABIO[i], _ => Siguientepr(i + 1));
    }

    // ---------------- Don Chuy y el final ----------------
    void HablarChuy()
    {
        Reproducir(new List<Toma> {
            T("DON CHUY", "¡Buenas noches, joven! Soy Don Chuy, el maquinista. Aquí guardo tu partida: tu avance ya quedó anotado.", chuy, () => Ficha("tren")),
            T("DON CHUY", "El Tren Maya recorre 1,554 kilómetros y 34 estaciones, por Chiapas, Tabasco, Campeche, Yucatán y Quintana Roo.", chuy),
            T("DON CHUY", "Mañana a primera hora salimos a Boca del Cerro, a los rápidos del río Usumacinta. Descansa, que viene lo bueno.", chuy) },
            false, EscenaFinal);
    }

    void EscenaFinal()
    {
        var pj = jugador.transform.position;
        Reproducir(new List<Toma> {
            new Toma { quien = "NICTÉ", texto = "Temayin… una cuenta ya brilla. Faltan diecinueve.",
                camDesde = pj + new Vector3(2.4f, 1.7f, 3.2f), camHasta = pj + new Vector3(1.3f, 1.5f, 1.9f), miraA = pj + new Vector3(0f, 1.2f, 0f) },
            new Toma { quien = "AH PUCH", texto = "Una cuenta no basta. El olvido camina más rápido que un jaguar.",
                camDesde = pj + new Vector3(-1.6f, 1.0f, 2.4f), camHasta = pj + new Vector3(-3.2f, 1.4f, 5.0f), miraA = pj + new Vector3(0f, 1.3f, 0f) },
            T("XOKNÁAY", "Entonces caminaremos más rápido todavía. ¡Al tren, Temayin!", xok) },
            true, () =>
            {
                IrA(Paso.Fin); PlayerPrefs.SetInt(PREF, (int)Paso.Fin); PlayerPrefs.Save();
                int min = (int)(tiempo / 60f), seg = (int)tiempo % 60;
                Tarjeta("CAPÍTULO 1 COMPLETADO", "LA NOCHE SIN ESTRELLAS",
                    $"Sello Imix  ·  1 de 20 cuentas de jade\nTiempo: {min:00}:{seg:00}     Semillas perdidas: {semillasPerdidas}\nPreguntas a la primera: {preguntasBien} de {preguntasTotal}     Fichas del Códice: {fichas.Count}\n\nPróxima estación: Boca del Cerro.  Capítulo 2: «El gigante del cañón».",
                    () => { Salir(true); interfaz.IrACapitulo2(); }, "ENTER  seguir al Capítulo 2      L  explorar Palenque      M  menú principal", true);
            });
    }

    // =====================================================================
    // cada cuadro
    // =====================================================================
    void Aviso(string s, float seg) { ui.Nota(s, seg); }

    string textoAviso; Action accionAviso;

    void Interactuable()
    {
        textoAviso = null; accionAviso = null;
        var jp = jugador.transform.position;
        float D(Transform t) => Vector2.Distance(new Vector2(jp.x, jp.z), new Vector2(t.position.x, t.position.z));
        switch (paso)
        {
            case Paso.Abuela: if (D(kaab) < 3.6f) { textoAviso = "[F]  Hablar con la abuela Ix Kaab"; accionAviso = HablarAbuela; } break;
            case Paso.Alux: if (D(alux) < 3.6f) { textoAviso = "[F]  Hablar con el alux"; accionAviso = HablarAlux; } break;
            case Paso.Siembra: if (CercaBrote(out int i)) { textoAviso = $"[F]  Sembrar {(i % 2 == 0 ? "caoba" : "cedro")}"; accionAviso = () => Plantar(i); } break;
            case Paso.Preguntas: if (D(kaab) < 3.6f) { textoAviso = "[F]  Hablar con Ix Kaab"; accionAviso = PreguntasAbuela; } break;
            case Paso.Chuy: if (D(chuy) < 3.6f) { textoAviso = "[F]  Hablar con Don Chuy"; accionAviso = HablarChuy; } break;
        }
        if (textoAviso == null && frasco && (paso == Paso.Busqueda || paso == Paso.Cima))
        { textoAviso = cocuyos > 0 ? "[F]  Soltar la luz de los cocuyos" : null; accionAviso = Destello; }
    }

    public void Actuar() { if (!Activo || Ocupado || Juego.Pausado) return; Interactuable(); if (accionAviso != null) accionAviso(); else if (frasco && (paso == Paso.Busqueda || paso == Paso.Cima)) Destello(); }

    string ObjetivoTexto()
    {
        switch (paso)
        {
            case Paso.Despertar: return "Escucha a Xoknáay.";
            case Paso.Abuela: return "Habla con la abuela Ix Kaab, en la Gran Plaza.";
            case Paso.Alux: return "Busca al alux entre la plaza y el Templo de la Cruz. Pide permiso.";
            case Paso.Busqueda: return $"Sigue el canto de los búhos y cégalos con luz (F).  Cegados: {cegados}/3";
            case Paso.Cima: return jefe ? "Esquiva sus picadas y cégalos con luz (F)." : "Sube al Templo de las Inscripciones por la escalinata.";
            case Paso.Siembra: return $"Planta caoba y cedro en el vivero (F).  Árboles: {plantados}/3";
            case Paso.Caracol: return "Sopla el caracol de viento (C).";
            case Paso.Preguntas: return "Habla con Ix Kaab: tiene tres preguntas del sabio.";
            case Paso.Chuy: return "Ve a la estación y habla con Don Chuy.";
            default: return "Capítulo completado.";
        }
    }

    Vector3? Meta()
    {
        switch (paso)
        {
            case Paso.Abuela: case Paso.Preguntas: return kaab.position;
            case Paso.Alux: return alux.position;
            case Paso.Cima: return cima;
            case Paso.Siembra:
                {
                    if (!siembraVisto) return kaab.position;
                    float mejor = 1e9f; Vector3? r = null;
                    foreach (var b in brotes) { if (b.plantado) continue; float d = Vector3.Distance(jugador.transform.position, b.tierra.position); if (d < mejor) { mejor = d; r = b.tierra.position; } }
                    return r ?? kaab.position;
                }
            case Paso.Chuy: return chuy.position;
        }
        return null;
    }

    void Update()
    {
        if (!Activo) return;
        float dt = Time.deltaTime;
        if (!Juego.Pausado) tiempo += dt;
        actual = L.Mezcla(actual, meta, 1f - Mathf.Exp(-0.8f * dt)); AplicarLuz(actual);
        // efectos
        for (int i = chispas.Count - 1; i >= 0; i--)
        {
            var c = chispas[i]; c.vida -= dt; c.t.position += c.v * dt; c.v *= 1f - dt * 3f; c.t.localScale = Vector3.one * 0.18f * Mathf.Clamp01(c.vida / 0.7f);
            if (c.vida <= 0f) { Destroy(c.t.gameObject); chispas.RemoveAt(i); } else chispas[i] = c;
        }
        for (int i = crecen.Count - 1; i >= 0; i--)
        {
            var c = crecen[i]; c.x += dt / 1.6f; float k = Mathf.SmoothStep(0.05f, 1f, c.x);
            c.t.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(c.x * Mathf.PI) + (k - 1f) * 0f) * k;
            if (c.x >= 1f) { c.t.localScale = Vector3.one; crecen.RemoveAt(i); } else crecen[i] = c;
        }
        tDestello = Mathf.Max(0f, tDestello - dt); luzFlash.intensity = 40f * tDestello / 0.8f;
        foreach (var (t, b) in clusters) t.position = b + new Vector3(0f, Mathf.Sin(Time.time * 1.3f + b.x) * 0.18f, 0f);
        foreach (var b in brotes) if (b.anillo.gameObject.activeSelf) b.anillo.Rotate(0f, 40f * dt, 0f);

        Companeros(dt);

        if (Juego.Pausado) { ui.Nota("", 0f); ui.Marcar(false, "", 0, 0, 0, false, 0f); ui.Aviso(null); ui.Canto(false); return; }
        if (enEscena) UpdateEscena(dt);
        else if (enPregunta) UpdatePregunta(dt);
        else if (enTarjeta) UpdateTarjeta(dt);
        else if (enCodice) UpdateCodice();
        bool libre = !Ocupado;

        ui.Marcar(libre, ObjetivoTexto(), vidas, maxVidas, cocuyos, frasco, salud);
        if (!libre) { ui.Aviso(null); ui.Canto(false); return; }

        if (Input.GetKeyDown(KeyCode.J)) { AbrirCodice(); return; }
        if (Input.GetKeyDown(KeyCode.C)) SoplarCaracol();
        if (Input.GetKeyDown(KeyCode.F)) Actuar();

        // recarga de cocuyos en los claros
        if (frasco && cocuyos < 5)
            foreach (var (t, b) in clusters)
                if (Vector3.Distance(jugador.transform.position, b) < 3f)
                {
                    cocuyos = 5; SonidoUI.Moneda();
                    if (!primerRecarga) { primerRecarga = true; ui.Nota("Los cocuyos recargaron tu frasco.", 3f); }
                }

        switch (paso)
        {
            case Paso.Busqueda: UpdateBusqueda(dt); break;
            case Paso.Cima:
                if (!jefeVisto && jugador.transform.position.y > cima.y - 1.2f && Vector2.Distance(new Vector2(jugador.transform.position.x, jugador.transform.position.z), new Vector2(cima.x, cima.z)) < 8f) IniciarJefe();
                else if (jefe) UpdateJefe(dt);
                else if (!jefeVisto) CirculoEspera(dt);
                break;
            case Paso.Siembra: UpdateSiembra(dt); break;
        }
        if (paso == Paso.Cima && jefe == false && jefeVisto == false) { /* esperan arriba */ }

        Interactuable();
        ui.Aviso(textoAviso);
        // brujula de canto
        Brujula();
    }

    void CirculoEspera(float dt)
    {
        for (int i = 0; i < 3; i++)
        {
            var b = buhos[i]; if (!b.gameObject.activeSelf || b.Volando) continue;
            float a = Time.time * 0.6f + i * 2.094f;
            b.transform.position = arena + new Vector3(Mathf.Cos(a) * 6.0f, Mathf.Sin(a * 2f) * 0.7f, Mathf.Sin(a) * 4.2f);
            Mirar(b, new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)));
        }
    }

    void Brujula()
    {
        if (paso != Paso.Busqueda || cegados >= 3) { ui.Canto(false); return; }
        float mejor = 1e9f; int k = -1;
        for (int i = 0; i < 3; i++)
        {
            if (cegadoFlag[i] || !buhos[i].gameObject.activeSelf) continue;
            float d = Vector3.Distance(buhos[i].transform.position, jugador.transform.position);
            if (d < mejor) { mejor = d; k = i; }
        }
        if (k < 0) { ui.Canto(false); return; }
        var cam = camara.transform;
        var f = cam.forward; f.y = 0f; f.Normalize();
        var h = buhos[k].transform.position - jugador.transform.position; h.y = 0f;
        float ang = Vector3.SignedAngle(f, h, Vector3.up);
        ui.Canto(true, ang, mejor, buhos[k].Canto);
    }

    void Companeros(float dt)
    {
        // Xoknaay flota junto a Temayin y se adelanta hacia el objetivo
        if (!enEscena || actual_ == null || actual_.habla != xok)
        {
            var jp = jugador.transform.position;
            var m = Meta(); Vector3 guia = Vector3.zero;
            if (m.HasValue && !enEscena) { var d = m.Value - jp; d.y = 0f; if (d.magnitude > 8f) guia = d.normalized * 2.2f; }
            var lado = camara.transform.right * 1.1f;
            var obj = jp + guia + lado + Vector3.up * (2.1f + Mathf.Sin(Time.time * 2.3f) * 0.18f);
            if (!enEscena || true) xok.position = Vector3.Lerp(xok.position, obj, 1f - Mathf.Exp(-3.5f * dt));
            var dir = obj - xok.position; dir.y = 0f;
            var mirar = (m.HasValue && !enEscena) ? m.Value - xok.position : jp - xok.position; mirar.y = 0f;
            if (mirar.sqrMagnitude > 0.05f) xok.rotation = Quaternion.Slerp(xok.rotation, Quaternion.LookRotation(mirar), 1f - Mathf.Exp(-5f * dt));
        }
        else
        {
            var d = jugador.transform.position - xok.position; d.y = 0f;
            if (d.sqrMagnitude > 0.05f) xok.rotation = Quaternion.Slerp(xok.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-5f * dt));
        }
        foreach (var t in new[] { kaab, alux, chuy })
        {
            if (!t.gameObject.activeSelf) continue;
            var d = jugador.transform.position - t.position; d.y = 0f;
            if (d.magnitude < 9f && d.sqrMagnitude > 0.05f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-3f * dt));
        }
    }

    // =====================================================================
    // pruebas automaticas (Guion)
    // =====================================================================
    public string Estado => $"{paso}|vidas={vidas}/{maxVidas}|cocuyos={cocuyos}|cegados={cegados}|plantados={plantados}|jefe={(jefe ? 1 : 0)}|escena={(enEscena ? 1 : 0)}|pregunta={(enPregunta ? 1 : 0)}|tarjeta={(enTarjeta ? 1 : 0)}|fichas={fichas.Count}|salud={salud:F2}" + Jefe();
    string Jefe()
    {
        if (rap == null) return "";
        var s = "|rap";
        foreach (var r in rap) s += $" [g{r.golpes} f{r.fase}{(r.fuera ? "X" : "")} d{Vector3.Distance(r.b.transform.position, jugador.transform.position):F1}]";
        return s;
    }

    public void Prueba(string[] a)
    {
        switch (a.Length > 1 ? a[1] : "")
        {
            case "iniciar": interfaz.EmpezarCapitulo(a.Length > 2 ? (Paso)Enum.Parse(typeof(Paso), a[2]) : Paso.Despertar, a.Length <= 2); break;
            case "sig": if (enEscena) Siguiente(); else if (enTarjeta) Cerrar(); break;
            case "auto": auto = a[2] == "1"; break;
            case "saltar": if (enEscena) TerminarEscena(true); break;
            case "f": Actuar(); break;
            case "c": SoplarCaracol(); break;
            case "j": if (enCodice) CerrarCodice(); else if (!Ocupado) AbrirCodice(); break;
            case "resp": ui.OpcionElegida = int.Parse(a[2]); break;
            case "dano": if (jefe) Dano(jugador.transform.position + Vector3.forward); break;
            case "cegar": // cega de golpe a los buhos cercanos (prueba)
                if (paso == Paso.Busqueda) for (int i = 0; i < 3; i++) if (!cegadoFlag[i]) StartCoroutine(Cegado(i)); break;
            case "ir":
                {
                    var m = Meta(); if (m.HasValue) { var p = m.Value; jugador.Teletransportar(p + new Vector3(2f, 0f, 2f), 0f); }
                    else if (paso == Paso.Busqueda) { var b = buhos[0].transform.position; jugador.Teletransportar(b + new Vector3(0, 0, 6f), 180f); }
                    break;
                }
            case "buho": // lleva a Temayin cerca del buho i
                { int i = int.Parse(a[2]); jugador.Teletransportar(buhos[i].transform.position + new Vector3(5f, -2f, 5f), 225f); break; }
            case "cima": jugador.Teletransportar(cima + new Vector3(0f, 0f, 3f), 180f); break;
            case "cam": camara.Colocar(float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture)); break;
        }
    }
}
