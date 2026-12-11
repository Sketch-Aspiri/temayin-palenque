using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Capitulo 2, «El gigante del canon» (Boca del Cerro y Tenosique). Llegas en tren, Remigio te presta el remo,
/// bajas los rapidos del Usumacinta, liberas a un tapir, buscas las mascaras de la Danza del Pocho en dos cuevas,
/// guias a Zipacna con el remo para que devuelva el cerro que tapa el rio, sacas la basura del agua y respondes
/// las preguntas del sabio. El mundo se arma por codigo lejos de Palenque (en el mismo escenario).
/// </summary>
public class Capitulo2 : MonoBehaviour
{
    public static Capitulo2 Yo;
    public const string PREF = "cap2_paso";
    public enum Paso { Llegada, Remigio, Remar, Tapir, Tenosique, Mascaras, Danza, Zipacna, Basura, Preguntas, Chuy, Fin }

    // --- los pone Cap2Mundo ---
    public TemayinControl jugador;
    public CamaraJugador camara;
    public Interfaz interfaz;
    public Cap1UI ui;
    public GameObject mXok, mKaab, mAlux, mChuy, mRemigio, mTapir, mZipacna;
    public Material matAgua, matAguaTurbia, matEspuma, matRoca, matRocaClara, matPasto, matTierra, matMadera, matPaja, matJade, matCocuyo,
                    matTrenBlanco, matTrenVerde, matPiedra, matMascara, matRojo, matNegro, matPlastico, matRed, matCuerda, matVidrio;

    public Paso paso { get; private set; }
    public bool Activo { get; private set; }
    public bool Ocupado => enEscena || enPregunta || enTarjeta || enCodice || Time.frameCount <= libreEn + 1;

    static readonly Vector3 O = new Vector3(5000f, 0f, 0f);
    static Vector3 W(float x, float z, float y = 0f) => O + new Vector3(x, y, z);

    // lugares (coordenadas locales x, z)
    static readonly Vector2 P_ANDEN = new(-8f, 2f), P_CHUY_BDC = new(-14f, 3.5f), P_REMIGIO = new(31f, 9f), P_ORILLA = new(88f, -222f),
        P_PLAZA = new(-12f, -330f), P_KAAB = new(-8f, -322f), P_ALUX = new(30f, -362f), P_CHUY_TEN = new(-62f, -325f),
        P_CUEVA_TIGRE = new(-70f, -405f), P_CUEVA_ZORRO = new(150f, -388f), P_ZIP = new(60f, -442f), P_CLARO = new(-20f, -482f),
        P_TAPIR = new(97f, -236f);
    // el rio: rapidos (0..L1) y remanso hasta mas alla de Tenosique
    static readonly Vector2[] R = {
        new(40, 8), new(46, -25), new(38, -60), new(58, -100), new(52, -140), new(74, -182), new(70, -226),
        new(62, -270), new(60, -330), new(60, -400), new(60, -470), new(60, -520) };
    const int NRAPIDOS = 6;       // R[0..6] son los rapidos y el estanque
    float[] cum; float L1, Ltotal;

    // estado
    int vidas = 6, maxVidas = 6, cuerdas, basura, preguntasBien, preguntasTotal, semillasPerdidas, mascaras;
    readonly bool[] mascaraTomada = new bool[3];
    bool remo, rioLibre, aluxHablado, tenosiqueVisto, zipVisto, preguntasListas;
    float salud, tiempo, libreEn = -10;
    readonly List<string> fichas = new();
    bool iniciado, auto;

    // mundo
    Transform raiz, xok, remigio, kaab, alux, chuy, tapir, zip, tren;
    Muneco mxok, mremigio, mkaab, malux, mchuy, mtapir, mzip;
    Transform canoa, remoGiro, cerro;
    readonly List<Renderer> aguaCalma = new();
    readonly List<(Transform t, float s, float d)> espumas = new();
    readonly List<(float s, float d, float r, Transform t)> rocas = new();
    readonly List<Transform> cuerdasObj = new();
    readonly List<(Transform t, bool tomada)> basuras = new();
    readonly List<Transform> mascarasObj = new();
    readonly List<Light> luces = new();
    readonly List<Transform> bailarines = new();
    readonly List<Transform> mascarasDanza = new();
    GameObject cerroOriginal;
    AudioSource aguaSonido;
    LayerMask camaraOriginal;

    static Color Hx(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    // ---------------- fichas del codice ----------------
    static readonly (string clave, string titulo, string texto)[] FICHAS = {
        ("canon", "Cañón del Usumacinta", "El Cañón del Usumacinta es un área protegida y forma parte de un corredor biológico: un camino de selva por donde la fauna puede moverse."),
        ("pomona", "Pomoná", "Cerca de Boca del Cerro está la zona arqueológica de Pomoná. Se mira con los ojos y se cuida con las manos: nada se saca de ahí."),
        ("tapir", "El tapir", "El tapir centroamericano, o danta, es el mamífero terrestre más grande de la región. Vive junto al agua, de noche, y es muy tímido."),
        ("remo", "Remo de cedro", "Un remo de cedro sirve para navegar ríos y lagunas. Quien toma un árbol del monte, siembra otro."),
        ("pocho", "Danza del Pochó", "La Danza del Pochó es una tradición de Tenosique, Tabasco. Los danzantes usan máscaras de madera y bailan al ritmo del tambor."),
        ("cuevas", "Cuevas del Tigre y del Zorro", "Cerca de Tenosique hay cuevas, como la del Tigre y la del Zorro, que forman parte de la identidad de la región. Se recorren sin tocar ni llevarse nada."),
        ("pejelagarto", "Pejelagarto", "El pejelagarto es un pez de aguas dulces de Tabasco, de aspecto muy antiguo. Es parte de la identidad y de la cocina local."),
        ("zipacna", "Zipacná", "Zipacná, el que carga montañas, viene del Popol Vuh. Aquí es una adaptación: un gigante que no sabe dónde dejar su cerro."),
        ("ha", "Ha' = agua", "Palabra maya: ha' significa agua. Sin agua limpia, ni la selva ni las personas pueden recordar."),
        ("basura", "Basura en el río", "Una botella o una red en el agua tarda muchísimo en desaparecer y daña a peces y aves. Sacarla es cuidar el río.") };

    void Ficha(string clave)
    {
        if (fichas.Contains(clave)) return;
        fichas.Add(clave);
        var f = Array.Find(FICHAS, x => x.clave == clave);
        ui.Nota($"Nueva ficha en el Códice (J):  {f.titulo}", 4f);
    }
    void Ficha0(string clave) { if (!fichas.Contains(clave)) fichas.Add(clave); }
    int fichaSel;
    List<(string, string)> ListaFichas()
    {
        var l = new List<(string, string)>();
        foreach (var c in fichas)
        {
            var f = Array.Find(FICHAS, x => x.clave == c);
            if (f.clave == null) { var g = Array.Find(Capitulo1.FICHAS, x => x.clave == c); l.Add((g.titulo, g.texto)); }
            else l.Add((f.titulo, f.texto));
        }
        return l;
    }

    // =====================================================================
    // arranque
    // =====================================================================
    void Awake() { Yo = this; }

    public static bool HayAvance => PlayerPrefs.HasKey(PREF) && PlayerPrefs.GetInt(PREF) < (int)Paso.Fin;
    public static void Borrar() => PlayerPrefs.DeleteKey(PREF);

    public void Empezar(Paso p, bool nuevo)
    {
        Yo = this; Activo = true; ui.Cabecera("CAPÍTULO 2  ·  EL GIGANTE DEL CAÑÓN");
        if (!iniciado) Preparar();
        camaraOriginal = camara.choque; camara.choque = camara.choque & ~(1 << 2);
        Restaurar(p);
        if (nuevo)
            Tarjeta("CAPÍTULO 2", "EL GIGANTE DEL CAÑÓN", "Boca del Cerro, Tenosique, Tabasco\n\nEl río Usumacinta lleva un gigante dormido\ny un animal atrapado que pide ayuda.", EscenaLlegada);
        else ui.Nota("Continúas desde donde Don Chuy guardó tu partida.", 4f);
    }

    public void Salir()
    {
        Activo = false;
        ui.Marcar(false, "", 0, 0, 0, false, 0f); ui.Aviso(null); ui.Canto(false); ui.Nota("", 0f);
        if (remando) TerminarRemo(false);
        camara.choque = camaraOriginal;
        if (aguaSonido) aguaSonido.volume = 0f;
    }

    void Preparar()
    {
        iniciado = true;
        cum = new float[R.Length];
        for (int i = 1; i < R.Length; i++) cum[i] = cum[i - 1] + Vector2.Distance(R[i], R[i - 1]);
        L1 = cum[NRAPIDOS]; Ltotal = cum[R.Length - 1];
        raiz = new GameObject("Capitulo 2 (mundo)").transform;
        ConstruirMundo();

        Transform Crear(GameObject m, Vector2 xz, Vector3 mirar, out Muneco mu, float escala = 1f)
        {
            var go = Instantiate(m, raiz); go.SetActive(true);
            go.transform.position = W(xz.x, xz.y); go.transform.localScale *= escala;
            var d = mirar - go.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(d);
            mu = go.AddComponent<Muneco>(); mu.mira = jugador.transform;
            return go.transform;
        }
        remigio = Crear(mRemigio, P_REMIGIO, W(40, 8), out mremigio);
        kaab = Crear(mKaab, P_KAAB, W(-8, -330), out mkaab);
        alux = Crear(mAlux, P_ALUX, W(-8, -350), out malux);
        chuy = Crear(mChuy, P_CHUY_BDC, W(-8, 3.5f), out mchuy);
        tapir = Crear(mTapir, P_TAPIR, W(88, -226), out mtapir, 1.25f);
        zip = Crear(mZipacna, P_ZIP, W(60, -380), out mzip, 4.4f);
        mzip.mira = jugador.transform;
        var gx = Instantiate(mXok, raiz); gx.SetActive(true); xok = gx.transform; xok.position = W(-4, 6, 2.4f);
        mxok = gx.AddComponent<Muneco>(); mxok.mira = jugador.transform; mxok.aleteo = 55f; mxok.ritmo = 55f;

        // el cerro que carga Zipacna
        cerro = new GameObject("Cerro de Zipacna").transform; cerro.SetParent(raiz, false);
        Prim(PrimitiveType.Sphere, cerro, matRoca, Vector3.zero, new Vector3(13f, 9f, 13f), false);
        Prim(PrimitiveType.Sphere, cerro, matPasto, new Vector3(0.5f, 2.6f, 0f), new Vector3(11f, 5.5f, 11f), false);
        for (int i = 0; i < 6; i++)
        {
            var a = i * 1.05f;
            Prim(PrimitiveType.Sphere, cerro, matPasto, new Vector3(Mathf.Cos(a) * 3.2f, 4.9f + (i % 2), Mathf.Sin(a) * 3.2f), Vector3.one * 2.2f, false);
        }

        // canoa y remo
        canoa = new GameObject("Canoa").transform; canoa.SetParent(raiz, false);
        var casco = Prim(PrimitiveType.Capsule, canoa, matMadera, new Vector3(0, 0.1f, 0), new Vector3(1.2f, 1.9f, 0.55f), false);
        casco.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Prim(PrimitiveType.Cube, canoa, matMadera, new Vector3(0, 0.22f, 0.2f), new Vector3(1.0f, 0.12f, 0.35f), false);
        Prim(PrimitiveType.Cube, canoa, matMadera, new Vector3(0, 0.22f, -0.9f), new Vector3(0.9f, 0.12f, 0.3f), false);
        remoGiro = new GameObject("Remo").transform; remoGiro.SetParent(canoa, false); remoGiro.localPosition = new Vector3(0.55f, 0.9f, 0f);
        var palo = Prim(PrimitiveType.Cylinder, remoGiro, matMadera, new Vector3(0, -0.2f, 0), new Vector3(0.07f, 1.35f, 0.07f), false);
        palo.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
        var pala = Prim(PrimitiveType.Cube, remoGiro, matMadera, new Vector3(0.45f, -1.35f, 0), new Vector3(0.28f, 0.8f, 0.05f), false);
        pala.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
        canoa.gameObject.SetActive(false);

        aguaSonido = new GameObject("Agua del rio").AddComponent<AudioSource>();
        aguaSonido.transform.SetParent(raiz, false);
        aguaSonido.clip = RuidoAgua(); aguaSonido.loop = true; aguaSonido.spatialBlend = 0f; aguaSonido.volume = 0f; aguaSonido.Play();
    }

    static AudioClip RuidoAgua()
    {
        const int SR = 22050; var d = new float[SR * 3];
        var rnd = new System.Random(3); float lp = 0f, lp2 = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float n = (float)rnd.NextDouble() * 2f - 1f; lp += (n - lp) * 0.12f; lp2 += (lp - lp2) * 0.35f;
            d[i] = lp2 * (0.8f + 0.2f * Mathf.Sin(i / (float)SR * 5.1f));
        }
        for (int i = 0; i < 2000; i++) { float k = i / 2000f; d[i] *= k; d[d.Length - 1 - i] *= k; }
        var c = AudioClip.Create("agua", d.Length, 1, SR, false); c.SetData(d, 0);
        return c;
    }

    // ---------------- rio ----------------
    Vector2 RioPos(float s, out Vector2 tan)
    {
        s = Mathf.Clamp(s, 0f, Ltotal);
        int i = 1; while (i < R.Length - 1 && cum[i] < s) i++;
        float k = (s - cum[i - 1]) / Mathf.Max(0.001f, cum[i] - cum[i - 1]);
        tan = (R[i] - R[i - 1]).normalized;
        return Vector2.Lerp(R[i - 1], R[i], k);
    }
    Vector3 RioMundo(float s, float d, float y, out float yaw)
    {
        var p = RioPos(s, out var t); var n = new Vector2(-t.y, t.x);
        p += n * d; yaw = Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg;
        return W(p.x, p.y, y);
    }

    // ---------------- construccion del mundo ----------------
    GameObject Prim(PrimitiveType tipo, Transform padre, Material m, Vector3 local, Vector3 escala, bool colision = true, bool sombra = true)
    {
        var go = GameObject.CreatePrimitive(tipo);
        var c = go.GetComponent<Collider>();
        if (!colision) { c.enabled = false; Destroy(c); }
        go.transform.SetParent(padre, false); go.transform.localPosition = local; go.transform.localScale = escala;
        var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; if (!sombra) r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    GameObject Bloque(string n, Material m, Vector3 pos, Vector3 esc, float yaw = 0f, bool colision = true)
    {
        var g = Prim(PrimitiveType.Cube, raiz, m, pos, esc, colision);
        g.name = n; g.transform.rotation = Quaternion.Euler(0f, yaw, 0f); g.transform.position = pos;
        return g;
    }

    void Muro(Vector3 centro, Vector3 tam, float yaw = 0f)
    {
        var g = new GameObject("Muro"); g.layer = 2; g.transform.SetParent(raiz, false);
        g.transform.position = centro; g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        g.AddComponent<BoxCollider>().size = tam;
    }

    void Luz(Vector3 pos, Color c, float rango, float inten)
    {
        var l = new GameObject("Luz").AddComponent<Light>(); l.transform.SetParent(raiz, false); l.transform.position = pos;
        l.type = LightType.Point; l.range = rango; l.intensity = inten; l.color = c; l.shadows = LightShadows.None; luces.Add(l);
    }

    void ConstruirMundo()
    {
        var rnd = new System.Random(11);
        // suelo
        Bloque("Suelo", matPasto, W(30, -200, -1f), new Vector3(330, 2, 640));
        // rio: cada tramo es una tira de agua; encima del suelo
        for (int i = 1; i < R.Length; i++)
        {
            var a = R[i - 1]; var b = R[i]; var mid = (a + b) * 0.5f; var dir = (b - a);
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, ancho = i <= NRAPIDOS ? 19f : 21f, largo = dir.magnitude + 2f;
            var agua = Bloque("Agua " + i, i <= NRAPIDOS ? matAgua : matAguaTurbia, W(mid.x, mid.y, 0.06f), new Vector3(ancho, 0.1f, largo), yaw, false);
            if (i > NRAPIDOS) aguaCalma.Add(agua.GetComponent<Renderer>());
            bool puente = i == 8;   // tramo con el puente de Tenosique
            if (!puente)
            {
                Muro(W(mid.x, mid.y, 3f), new Vector3(ancho - 3f, 6f, largo - 0.5f), yaw);
            }
        }
        // puente de madera
        for (int k = 0; k < 7; k++) Bloque("Tabla", matMadera, W(60, -330 + k * 0 - 0.0f, 0.35f) + new Vector3(0, 0, (k - 3) * 0.0f), new Vector3(0.1f, 0.05f, 0.1f), 0f, false).SetActive(false);
        Bloque("Puente", matMadera, W(60, -335f, 0.45f), new Vector3(30f, 0.35f, 5f), 0f, true);
        Muro(W(60, -329f, 1.4f), new Vector3(30f, 2f, 0.4f)); Muro(W(60, -341f, 1.4f), new Vector3(30f, 2f, 0.4f));
        for (int k = -2; k <= 2; k++) { Bloque("Poste", matMadera, W(60 + k * 7f, -329f, 1.1f), new Vector3(0.25f, 1.2f, 0.25f), 0f, false); Bloque("Poste", matMadera, W(60 + k * 7f, -341f, 1.1f), new Vector3(0.25f, 1.2f, 0.25f), 0f, false); }
        // limites del mapa
        Muro(W(-132, -200, 4f), new Vector3(2, 8, 660)); Muro(W(192, -200, 4f), new Vector3(2, 8, 660));
        Muro(W(30, 102, 4f), new Vector3(330, 8, 2)); Muro(W(30, -502, 4f), new Vector3(330, 8, 2));

        // cañon: paredes de roca a los lados de los rapidos
        for (float s = 24f; s < L1 - 6f; s += 7f)
            foreach (int lado in new[] { -1, 1 })
            {
                var pos = RioMundo(s, lado * (13f + (float)rnd.NextDouble() * 3f), 0f, out float yaw);
                float alto = 9f + (float)rnd.NextDouble() * 12f;
                var g = Bloque("Pared", rnd.NextDouble() < 0.4 ? matRocaClara : matRoca, pos + Vector3.up * (alto * 0.5f),
                    new Vector3(8f + (float)rnd.NextDouble() * 5f, alto, 9f), yaw + (float)rnd.NextDouble() * 25f - 12f);
                if (rnd.NextDouble() < 0.5) Bloque("Cresta", matPasto, pos + Vector3.up * (alto + 0.4f), new Vector3(9f, 1.2f, 7f), yaw, false);
            }
        // selva decorativa: arboles simples fuera del rio
        for (int i = 0; i < 160; i++)
        {
            float x = -120 + (float)rnd.NextDouble() * 300f, z = -495 + (float)rnd.NextDouble() * 590f;
            if (EnCalleRio(x, z) || (Mathf.Abs(x + 12) < 45 && z < -290 && z > -380) || (x < 5 && x > -40 && z > -20 && z < 20)) continue;
            Arbol(W(x, z), 0.8f + (float)rnd.NextDouble() * 0.9f);
        }
        // rocas del rio y espuma
        for (float s = 26f; s < L1 - 14f; s += 11f)
        {
            float d = ((float)rnd.NextDouble() * 2f - 1f) * 5.2f, r = 1.3f + (float)rnd.NextDouble() * 0.9f;
            var pos = RioMundo(s, d, 0.2f, out float yaw);
            var t = Prim(PrimitiveType.Sphere, raiz, matRoca, pos, new Vector3(r * 2.2f, r * 1.4f, r * 2f), false).transform;
            Prim(PrimitiveType.Sphere, t, matEspuma, new Vector3(0, -0.2f, 0), new Vector3(1.6f, 0.35f, 1.6f), false, false);
            rocas.Add((s, d, r, t));
        }
        for (int i = 0; i < 70; i++) { var e = Prim(PrimitiveType.Sphere, raiz, matEspuma, Vector3.zero, new Vector3(1.4f, 0.14f, 0.7f), false, false).transform; espumas.Add((e, (float)rnd.NextDouble() * Ltotal, ((float)rnd.NextDouble() * 2f - 1f) * 8f)); }

        // estacion Boca del Cerro y tren
        Bloque("Anden", matPiedra, W(-20, -0.5f, 0.2f), new Vector3(44, 0.4f, 7f));
        Bloque("Techo", matTrenVerde, W(-20, -1f, 3.6f), new Vector3(30, 0.3f, 8f), 0f, false);
        foreach (float px in new[] { -32f, -20f, -8f }) Bloque("Columna", matPiedra, W(px, -3.2f, 1.8f), new Vector3(0.5f, 3.6f, 0.5f));
        Bloque("Riel", matNegro, W(-20, -9f, 0.05f), new Vector3(120, 0.12f, 0.2f), 0f, false);
        Bloque("Riel", matNegro, W(-20, -10.4f, 0.05f), new Vector3(120, 0.12f, 0.2f), 0f, false);
        Bloque("Letrero", matTrenVerde, W(-20, -2.8f, 2.4f), new Vector3(10, 1.2f, 0.2f), 0f, false);
        tren = ConstruirTren("Tren Maya (cap. 2)", W(-20, -9.7f, 0f));
        // embarcadero
        Bloque("Muelle", matMadera, W(33, 9, 0.35f), new Vector3(9, 0.3f, 4.5f));
        for (int k = 0; k < 4; k++) Bloque("Pilote", matMadera, W(29.5f + k * 2.3f, 6.9f, 0.4f), new Vector3(0.3f, 1.4f, 0.3f), 0f, false);
        // Tenosique: plaza, estacion, cuevas, claro, puente
        Bloque("Plaza", matPiedra, W(-12, -332, 0.05f), new Vector3(38, 0.1f, 30), 0f, false);
        var ped = Bloque("Pedestal", matPiedra, W(-12, -332, 0.7f), new Vector3(2.4f, 1.4f, 2.4f));
        Prim(PrimitiveType.Sphere, raiz, matMascara, W(-12, -332, 1.9f), new Vector3(1.2f, 1.5f, 0.6f), false);
        for (int k = -1; k <= 1; k += 2) { Bloque("Banca", matMadera, W(-12 + k * 9, -344, 0.4f), new Vector3(3.5f, 0.3f, 0.9f)); Arbol(W(-12 + k * 14, -322), 1.1f); }
        Bloque("Anden Tenosique", matPiedra, W(-62, -330, 0.2f), new Vector3(7f, 0.4f, 44f));
        Bloque("Techo Tenosique", matTrenVerde, W(-62, -330, 3.6f), new Vector3(8f, 0.3f, 30f), 0f, false);
        foreach (float pz in new[] { -342f, -330f, -318f }) Bloque("Columna", matPiedra, W(-64f, pz, 1.8f), new Vector3(0.5f, 3.6f, 0.5f));
        Bloque("Riel", matNegro, W(-70, -330, 0.05f), new Vector3(0.2f, 0.12f, 120f), 0f, false);
        Bloque("Riel", matNegro, W(-71.4f, -330, 0.05f), new Vector3(0.2f, 0.12f, 120f), 0f, false);
        Cueva(P_CUEVA_TIGRE, 90f, "Cueva del Tigre"); Cueva(P_CUEVA_ZORRO, -90f, "Cueva del Zorro");
        // claro del cerro
        var anillo = Prim(PrimitiveType.Cylinder, raiz, matJade, W(P_CLARO.x, P_CLARO.y, 0.1f), new Vector3(15f, 0.04f, 15f), false, false);
        anillo.name = "Claro del cerro";
        for (int k = 0; k < 6; k++)
        {
            float a = k * Mathf.PI / 3f;
            Prim(PrimitiveType.Cylinder, raiz, matMadera, W(P_CLARO.x + Mathf.Cos(a) * 8f, P_CLARO.y + Mathf.Sin(a) * 8f, 1.2f), new Vector3(0.3f, 1.2f, 0.3f), false);
            Prim(PrimitiveType.Sphere, raiz, matJade, W(P_CLARO.x + Mathf.Cos(a) * 8f, P_CLARO.y + Mathf.Sin(a) * 8f, 2.6f), Vector3.one * 0.5f, false, false);
        }
        // estacas que marcan el camino de Zipacna
        for (int k = 1; k <= 4; k++)
        {
            var q = Vector2.Lerp(P_ZIP, P_CLARO, k / 5f);
            Prim(PrimitiveType.Cylinder, raiz, matMadera, W(q.x, q.y, 1.0f), new Vector3(0.25f, 1.0f, 0.25f), false);
            Prim(PrimitiveType.Sphere, raiz, matCocuyo, W(q.x, q.y, 2.3f), Vector3.one * 0.35f, false, false);
        }
        // red atrapa al tapir
        for (int i = 0; i < 3; i++)
        {
            float a = -0.9f + i * 0.9f;
            var c = Prim(PrimitiveType.Cylinder, raiz, matCuerda, W(P_TAPIR.x - 0.3f + Mathf.Sin(a) * 1.6f, P_TAPIR.y + Mathf.Cos(a) * 1.4f, 0.6f), new Vector3(0.12f, 1.0f, 0.12f), false);
            c.transform.rotation = Quaternion.Euler(70f, a * 80f, 20f * (i - 1)); c.name = "Cuerda " + i;
            cuerdasObj.Add(c.transform);
        }
        var red = Prim(PrimitiveType.Sphere, raiz, matRed, W(P_TAPIR.x, P_TAPIR.y, 0.5f), new Vector3(3.4f, 1.1f, 3.4f), false); red.name = "Red";
        cuerdasObj.Add(red.transform);
        // basura (botellas, latas y redes)
        Vector2[] bs = { new(48, -296), new(74, -312), new(46, -352), new(74, -372), new(47, -398), new(73, -418), new(50, -452) };
        for (int i = 0; i < bs.Length; i++)
        {
            var t = new GameObject("Basura " + i).transform; t.SetParent(raiz, false); t.position = W(bs[i].x, bs[i].y, 0.35f);
            if (i % 3 == 0) Prim(PrimitiveType.Sphere, t, matRed, Vector3.zero, new Vector3(1.3f, 0.5f, 1.1f), false);
            else if (i % 3 == 1) { var b = Prim(PrimitiveType.Cylinder, t, matPlastico, Vector3.zero, new Vector3(0.22f, 0.45f, 0.22f), false); b.transform.localRotation = Quaternion.Euler(80f, 0f, 20f * i); }
            else Prim(PrimitiveType.Cylinder, t, matVidrio, Vector3.zero, new Vector3(0.35f, 0.25f, 0.35f), false);
            basuras.Add((t, false));
        }
        // mascaras (se activan segun el paso)
        for (int i = 0; i < 3; i++)
        {
            var t = new GameObject("Mascara " + i).transform; t.SetParent(raiz, false);
            Mascara(t, 1f);
            mascarasObj.Add(t);
        }
        mascarasObj[0].position = W(P_CUEVA_TIGRE.x - 6f, P_CUEVA_TIGRE.y, 1.5f);
        mascarasObj[1].position = W(P_CUEVA_ZORRO.x + 6f, P_CUEVA_ZORRO.y, 1.5f);
        mascarasObj[2].position = W(P_ALUX.x + 3f, P_ALUX.y + 2f, 1.3f);
        foreach (var m in mascarasObj) m.gameObject.SetActive(false);
        cerroOriginal = null;
    }

    bool EnCalleRio(float x, float z)
    {
        for (float s = 0f; s <= Ltotal; s += 5f)
        {
            var p = RioPos(s, out _);
            if (Mathf.Abs(p.x - x) < 24f && Mathf.Abs(p.y - z) < 24f) return true;
        }
        return false;
    }

    void Arbol(Vector3 p, float k)
    {
        Prim(PrimitiveType.Cylinder, raiz, matMadera, p + Vector3.up * 2.4f * k, new Vector3(0.7f * k, 2.4f * k, 0.7f * k), false);
        Prim(PrimitiveType.Sphere, raiz, matPasto, p + Vector3.up * 6f * k, new Vector3(5.2f * k, 4.2f * k, 5.2f * k), false);
        Prim(PrimitiveType.Sphere, raiz, matPasto, p + new Vector3(1.4f * k, 4.6f * k, 0.6f * k), new Vector3(3.2f * k, 2.8f * k, 3.2f * k), false);
    }

    void Mascara(Transform padre, float k)
    {
        Prim(PrimitiveType.Sphere, padre, matMascara, Vector3.zero, new Vector3(0.55f, 0.72f, 0.28f) * k, false);
        foreach (int s in new[] { -1, 1 })
        {
            Prim(PrimitiveType.Sphere, padre, matNegro, new Vector3(0.12f * s, 0.1f, -0.11f) * k, new Vector3(0.12f, 0.08f, 0.05f) * k, false);
            var cuerno = Prim(PrimitiveType.Cylinder, padre, matRojo, new Vector3(0.27f * s, 0.34f, 0f) * k, new Vector3(0.07f, 0.16f, 0.07f) * k, false);
            cuerno.transform.localRotation = Quaternion.Euler(0f, 0f, -30f * s);
            Prim(PrimitiveType.Sphere, padre, matRojo, new Vector3(0.17f * s, -0.08f, -0.12f) * k, Vector3.one * 0.1f * k, false);
        }
        Prim(PrimitiveType.Cube, padre, matNegro, new Vector3(0f, -0.2f, -0.12f) * k, new Vector3(0.22f, 0.05f, 0.04f) * k, false);
    }

    void Cueva(Vector2 c, float yaw, string nombre)
    {
        // entrada hacia el interior del mapa: yaw 90 mira a +x, -90 mira a -x (la entrada queda del lado de la plaza/rio)
        var g = new GameObject(nombre).transform; g.SetParent(raiz, false); g.position = W(c.x, c.y);
        float dir = yaw > 0 ? -1f : 1f;      // la cueva se abre hacia el rio
        float x0 = c.x;
        Bloque(nombre + " piso", matRocaClara, W(x0 - dir * 6f, c.y, 0.06f), new Vector3(16f, 0.2f, 12f), 0f, false);
        Bloque(nombre + " techo", matRoca, W(x0 - dir * 6f, c.y, 5.2f), new Vector3(18f, 3f, 14f));
        Bloque(nombre + " fondo", matRoca, W(x0 - dir * 14.5f, c.y, 3f), new Vector3(2f, 6.5f, 14f));
        Bloque(nombre + " pared A", matRoca, W(x0 - dir * 6f, c.y + 7f, 3f), new Vector3(18f, 6.5f, 2f));
        Bloque(nombre + " pared B", matRoca, W(x0 - dir * 6f, c.y - 7f, 3f), new Vector3(18f, 6.5f, 2f));
        for (int i = 0; i < 6; i++)
            Bloque("Roca", matRoca, W(x0 + dir * (1f + i * 0.4f), c.y - 6f + i * 2.4f, 1f + (i % 3)), new Vector3(2.6f, 2f + i % 3, 2.6f), i * 31f);
        Luz(W(x0 - dir * 6f, c.y, 3.4f), new Color(1f, 0.75f, 0.4f), 14f, 2.2f);
        Prim(PrimitiveType.Cube, raiz, matPiedra, W(x0 - dir * 11.5f, c.y, 0.6f), new Vector3(2.2f, 1.2f, 2.2f), false);
        // estalactitas
        for (int i = 0; i < 7; i++) Prim(PrimitiveType.Cylinder, raiz, matRocaClara, W(x0 - dir * (2f + i * 1.7f), c.y + (i % 2 == 0 ? 3f : -3f), 3.6f), new Vector3(0.45f, 0.9f, 0.45f), false);
    }

    Transform ConstruirTren(string n, Vector3 pos)
    {
        var t = new GameObject(n).transform; t.SetParent(raiz, false); t.position = pos;
        for (int k = 0; k < 3; k++)
        {
            float x = -10f + k * 10.6f;
            Prim(PrimitiveType.Cube, t, matTrenBlanco, new Vector3(x, 1.7f, 0), new Vector3(10f, 2.7f, 3f), false);
            Prim(PrimitiveType.Cube, t, matTrenVerde, new Vector3(x, 0.9f, -1.51f), new Vector3(10f, 0.55f, 0.06f), false);
            for (int w = 0; w < 5; w++) Prim(PrimitiveType.Cube, t, matNegro, new Vector3(x - 4f + w * 2f, 2.0f, -1.52f), new Vector3(1.3f, 0.8f, 0.05f), false);
        }
        Prim(PrimitiveType.Cube, t, matTrenBlanco, new Vector3(-16.5f, 1.5f, 0), new Vector3(3.5f, 2.2f, 2.8f), false);
        return t;
    }

    // ---------------- restaurar segun el paso ----------------
    void Restaurar(Paso p)
    {
        paso = p; Guardar(); tiempo = 0f;
        vidas = maxVidas = 6; cuerdas = 0; basura = 0; preguntasBien = preguntasTotal = semillasPerdidas = 0;
        remo = p >= Paso.Remar; rioLibre = p > Paso.Zipacna; aluxHablado = p > Paso.Mascaras; tenosiqueVisto = p > Paso.Tenosique; zipVisto = p > Paso.Zipacna - 0; preguntasListas = false;
        zipVisto = false; mascaras = p > Paso.Mascaras ? 3 : 0;
        for (int i = 0; i < 3; i++) mascaraTomada[i] = p > Paso.Mascaras;
        fichas.Clear();
        foreach (var f1 in Capitulo1.FICHAS) Ficha0(f1.clave);
        if (p >= Paso.Remigio) { Ficha0("canon"); Ficha0("pomona"); }
        if (p >= Paso.Remar) Ficha0("remo");
        if (p >= Paso.Tenosique) { Ficha0("tapir"); Ficha0("ha"); }
        if (p >= Paso.Mascaras) { Ficha0("pocho"); Ficha0("cuevas"); Ficha0("pejelagarto"); }
        if (p >= Paso.Zipacna) Ficha0("zipacna");
        if (p >= Paso.Basura) Ficha0("basura");
        salud = p switch { Paso.Llegada => 0.45f, Paso.Remigio => 0.47f, Paso.Remar => 0.5f, Paso.Tapir => 0.58f, Paso.Tenosique => 0.62f, Paso.Mascaras => 0.65f, Paso.Danza => 0.72f, Paso.Zipacna => 0.76f, Paso.Basura => 0.9f, _ => 1f };

        foreach (var m in mascarasObj) m.gameObject.SetActive(false);
        if (p == Paso.Mascaras) { mascarasObj[0].gameObject.SetActive(true); mascarasObj[1].gameObject.SetActive(true); }
        for (int i = 0; i < cuerdasObj.Count; i++) cuerdasObj[i].gameObject.SetActive(p <= Paso.Tapir);
        for (int i = 0; i < basuras.Count; i++) { basuras[i] = (basuras[i].t, p > Paso.Basura); basuras[i].t.gameObject.SetActive(p == Paso.Basura || p < Paso.Basura); basuras[i].t.localScale = Vector3.one; }
        if (p > Paso.Basura) foreach (var b in basuras) b.t.gameObject.SetActive(false);
        foreach (var r in aguaCalma) r.sharedMaterial = rioLibre ? matAgua : matAguaTurbia;
        // personajes
        chuy.position = p >= Paso.Chuy ? W(P_CHUY_TEN.x + 3f, P_CHUY_TEN.y) : W(P_CHUY_BDC.x, P_CHUY_BDC.y);
        chuy.rotation = Quaternion.LookRotation(p >= Paso.Chuy ? Vector3.right : new Vector3(1f, 0f, 0.1f));
        tren.position = p >= Paso.Chuy ? W(-70.7f, -300f) : W(-20, -9.7f);
        tren.rotation = p >= Paso.Chuy ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        if (p > Paso.Llegada && p < Paso.Chuy) tren.position = W(-20, -9.7f - 400f);
        remigio.position = W(P_REMIGIO.x, P_REMIGIO.y); remigio.rotation = Quaternion.LookRotation(W(40, 8) - remigio.position);
        kaab.gameObject.SetActive(p >= Paso.Tenosique);
        alux.gameObject.SetActive(p >= Paso.Mascaras && p <= Paso.Mascaras);
        canoa.gameObject.SetActive(p <= Paso.Remar);
        if (p <= Paso.Remar) { remando = false; s = 0f; d = 0f; PonerCanoa(); canoa.position = W(40, 8, 0.12f); }
        tapir.gameObject.SetActive(p <= Paso.Tapir);
        tapir.position = W(P_TAPIR.x, P_TAPIR.y); tapir.rotation = Quaternion.LookRotation(W(88, -226) - tapir.position);
        // Zipacna y el cerro
        cerro.gameObject.SetActive(true);
        zip.gameObject.SetActive(p >= Paso.Mascaras);
        if (p <= Paso.Zipacna) { zip.position = W(P_ZIP.x, P_ZIP.y); zip.rotation = Quaternion.LookRotation(W(0, -300) - zip.position); cerroColocado = false; }
        else { zip.position = W(P_CLARO.x + 10f, P_CLARO.y + 6f); zip.rotation = Quaternion.LookRotation(W(P_CLARO.x, P_CLARO.y) - zip.position); cerroColocado = true; cerro.position = W(P_CLARO.x, P_CLARO.y, 4f); cerro.localScale = Vector3.one * 1.4f; }
        siguiendo = false; zipLlego = false;
        alux.position = W(P_ALUX.x, P_ALUX.y);
        var j = Vector3.zero; float yaw = 0f;
        switch (p)
        {
            case Paso.Llegada: case Paso.Remigio: j = W(P_ANDEN.x, P_ANDEN.y); yaw = 90f; break;
            case Paso.Remar: j = W(30f, 5f); yaw = 90f; break;
            case Paso.Tapir: j = W(P_ORILLA.x - 6f, P_ORILLA.y + 3f); yaw = 180f; break;
            case Paso.Tenosique: case Paso.Mascaras: case Paso.Danza: case Paso.Basura: case Paso.Preguntas: j = W(P_PLAZA.x + 6f, P_PLAZA.y + 6f); yaw = 180f; break;
            case Paso.Zipacna: j = W(20f, -440f); yaw = 90f; break;
            case Paso.Chuy: j = W(P_CHUY_TEN.x + 12f, P_CHUY_TEN.y); yaw = -90f; break;
        }
        jugador.Teletransportar(j, yaw);
        camara.Colocar(yaw, 20f, 7.5f);
        xok.position = j + new Vector3(2f, 2.4f, 2f);
    }

    void Guardar() { PlayerPrefs.SetInt(PREF, (int)paso); PlayerPrefs.Save(); }
    void IrA(Paso p) { paso = p; Guardar(); }

    // =====================================================================
    // dialogos, tarjetas, preguntas y codice (mismo sistema que el capitulo 1)
    // =====================================================================
    List<Toma> cola; int ti; float tToma; Action alFinEscena; bool enEscena, esCine;
    Vector3 camPos; Quaternion camRot; Toma actual_;

    Toma T(string quien, string texto, Transform habla = null, Action entra = null) => new Toma { quien = quien, texto = texto, habla = habla, entra = entra };

    void Reproducir(List<Toma> tomas, bool cine, Action fin)
    {
        cola = tomas; ti = -1; alFinEscena = fin; enEscena = true; esCine = cine;
        Juego.Bloqueado = true; camara.enabled = false;
        camPos = camara.transform.position; camRot = camara.transform.rotation;
        Siguiente();
    }

    IEnumerable<Muneco> Munecos() { foreach (var m in new[] { mxok, mremigio, mkaab, malux, mchuy, mzip }) if (m) yield return m; }

    void Siguiente()
    {
        ti++;
        if (ti >= cola.Count) { TerminarEscena(false); return; }
        actual_ = cola[ti]; tToma = 0f;
        foreach (var m in Munecos()) m.hablando = false;
        if (actual_.habla) { var m = actual_.habla.GetComponent<Muneco>(); if (m) m.hablando = true; }
        ui.Dialogo(actual_, esCine);
        actual_.entra?.Invoke();
    }

    void TerminarEscena(bool saltada)
    {
        if (saltada) for (int k = ti + 1; k < cola.Count; k++) cola[k].entra?.Invoke();
        enEscena = false; ui.Dialogo(null, false);
        foreach (var m in Munecos()) m.hablando = false;
        libreEn = Time.frameCount;
        if (!enPregunta && !enTarjeta) Juego.Bloqueado = remando ? false : false;
        camara.enabled = true; camara.Colocar(camara.yaw, camara.pitch, camara.dist);
        var f = alFinEscena; alFinEscena = null; f?.Invoke();
    }

    bool Pulsado => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0);

    float DistCam(Transform t) => t == zip ? 21f : t == xok ? 2.6f : t == tapir ? 5.5f : 4.0f;

    void UpdateEscena(float dt)
    {
        tToma += dt;
        if (Input.GetKeyDown(KeyCode.Escape)) { TerminarEscena(true); return; }
        float dur = Mathf.Max(3.8f, actual_.texto.Length * 0.065f);
        if ((tToma > 0.35f && Pulsado) || (esCine && tToma > dur) || (auto && tToma > 0.7f)) { Siguiente(); return; }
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
            bool vuela = a.habla == xok; bool gigante = a.habla == zip;
            pos = h + haciaJ * DistCam(a.habla) + lado * (vuela ? 0.9f : gigante ? 7f : 1.9f) + Vector3.up * (vuela ? 0.5f : gigante ? 5f : 1.55f);
            mira = h + Vector3.up * (vuela ? 0.1f : gigante ? 6.5f : 1.1f);
        }
        camPos = Vector3.Lerp(camPos, pos, 1f - Mathf.Exp(-5f * dt));
        camRot = Quaternion.Slerp(camRot, Quaternion.LookRotation(mira - camPos, Vector3.up), 1f - Mathf.Exp(-6f * dt));
        camara.transform.SetPositionAndRotation(camPos, camRot);
    }

    bool enTarjeta, tarjetaFinal; float tTarjeta; Action alCerrarTarjeta;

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
        if (tarjetaFinal) { if (Input.GetKeyDown(KeyCode.M)) { Cerrar(); interfaz.IrAlMenu(); } else if (Pulsado) Cerrar(); return; }
        if (Pulsado || auto) Cerrar();
    }

    void Cerrar()
    {
        enTarjeta = false; ui.Tarjeta(null, null, null); libreEn = Time.frameCount;
        if (!enEscena && !enPregunta) Juego.Bloqueado = false;
        var f = alCerrarTarjeta; alCerrarTarjeta = null; f?.Invoke();
    }

    class Pr { public string q, explica; public string[] r; public int ok; }
    bool enPregunta; Pr prAct; int marcada, intentos; Action<bool> alResponder; string notaPr; float tPr;

    void Preguntar(Pr p, Action<bool> fin)
    {
        prAct = p; marcada = 0; intentos = 0; tPr = 0f; alResponder = fin; enPregunta = true;
        notaPr = "Elige con ↑ ↓ y ENTER, con las teclas 1 2 3 o con el ratón. Si fallas, se explica y se repite sin castigo.";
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

    bool enCodice;
    void AbrirCodice() { enCodice = true; Juego.Bloqueado = true; Time.timeScale = 0f; fichaSel = 0; ui.MostrarCodice(ListaFichas(), fichaSel); }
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
    void EscenaLlegada()
    {
        chuy.position = W(P_CHUY_BDC.x, P_CHUY_BDC.y);
        Reproducir(new List<Toma> {
            T("DON CHUY", "¡Boca del Cerro, joven! Aquí empieza el Cañón del Usumacinta. Desde esta estación el tren nos trajo por Tabasco.", chuy, () => { Ficha("canon"); }),
            T("DON CHUY", "Es un área protegida y forma parte de un corredor biológico: la fauna camina por aquí de una selva a otra. Cerca está la zona arqueológica de Pomoná.", chuy, () => Ficha("pomona")),
            T("XOKNÁAY", "Algo no está bien en el río. Se oye un animal pidiendo ayuda más abajo. ¡Vamos con Remigio, el lanchero, en el muelle!", xok),
            T("DON CHUY", "Yo sigo mi vía. Cuando vuelvas a una estación, aquí estaré para guardar tu partida.", chuy, () => StartCoroutine(SalidaTren())) },
            false, () => { IrA(Paso.Remigio); salud = 0.47f; Aviso("Ve al muelle, al este de la estación", 5f); });
    }

    IEnumerator SalidaTren()
    {
        var a = tren.position; var b = W(-20, -9.7f - 400f);
        for (float t = 0f; t < 7f; t += Time.deltaTime) { tren.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t / 7f)); yield return null; }
        tren.position = b;
    }

    void HablarRemigio()
    {
        Reproducir(new List<Toma> {
            T("REMIGIO", "¡Buenas, joven báalam! Soy Remigio, lanchero del Usumacinta. Llegas justo: hay un animal atrapado en el estanque, río abajo.", remigio),
            T("REMIGIO", "Los rápidos son bravos, pero este cayuco aguanta. Con A y D te mueves hacia los lados, con W remas más fuerte y con S frenas.", remigio),
            T("REMIGIO", "Esquiva las rocas. Si chocas, no pasa nada: pierdes una semilla y sigues. Aquí tienes un remo.", remigio, () => { remo = true; Ficha("remo"); ui.Nota("Recibiste un remo de cedro (prestado)", 3.5f); }),
            T("XOKNÁAY", "Mira antes de tocar: las rocas se ven por la espuma blanca. ¡Al agua!", xok) },
            false, () => { IrA(Paso.Remar); salud = 0.5f; Aviso("Sube al cayuco, en el muelle, y pulsa F", 5f); });
    }

    // ---------------- remar ----------------
    bool remando, piloto; float s, d, dVel, vel, invulnerable, golpeAnim, remoFase; Vector3 posAntes;

    void PonerCanoa()
    {
        var p = RioMundo(s, d, 0.12f, out float yaw);
        canoa.position = p; canoa.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    void EmpezarRemo()
    {
        remando = true; s = 0f; d = 0f; dVel = 0f; vel = 0f; invulnerable = 0f; vidas = maxVidas;
        jugador.GetComponent<CharacterController>().enabled = false; jugador.enabled = false;
        jugador.Forzar("Idle");
        PonerCanoa();
        jugador.transform.position = canoa.position + Vector3.up * 0.35f; jugador.transform.rotation = canoa.rotation;
        camara.Colocar(canoa.eulerAngles.y, 24f, 10f);
        ui.Nota("¡A remar!  A / D para esquivar, W más rápido, S frena.", 5f);
    }

    void TerminarRemo(bool llego)
    {
        remando = false;
        jugador.enabled = true; jugador.GetComponent<CharacterController>().enabled = true;
        jugador.Forzar(null);
        if (llego) jugador.Teletransportar(W(P_ORILLA.x - 5f, P_ORILLA.y + 2f), 180f);
        if (aguaSonido) aguaSonido.volume = 0f;
    }

    void UpdateRemo(float dt)
    {
        var mov = Entrada.Movimiento;
        if (piloto)
        {
            float objetivo = 0f;
            foreach (var r in rocas) if (r.s > s && r.s - s < 14f && Mathf.Abs(r.d - d) < r.r + 2.4f) objetivo = r.d > 0 ? -5f : 5f;
            mov = new Vector2(Mathf.Clamp((objetivo - d) * 0.5f, -1f, 1f), 0f);
            if (objetivo == 0f) mov.x = Mathf.Clamp(-d * 0.3f, -1f, 1f);
            mov.x = -mov.x;
        }
        float meta = 6.5f + (mov.y > 0.1f ? 3.5f : mov.y < -0.1f ? -3.2f : 0f);
        vel = Mathf.MoveTowards(vel, meta, 9f * dt);
        dVel = Mathf.MoveTowards(dVel, -mov.x * 7.5f, 24f * dt);     // izquierda del rio = +d
        d = Mathf.Clamp(d + dVel * dt, -7.2f, 7.2f);
        s += vel * dt; invulnerable = Mathf.Max(0f, invulnerable - dt);
        if (invulnerable <= 0f)
            foreach (var r in rocas)
                if (Mathf.Abs(r.s - s) < r.r + 1.5f && Mathf.Abs(r.d - d) < r.r + 1.1f) { GolpeRoca(r); break; }
        PonerCanoa();
        // balanceo y remo
        var rot = canoa.rotation * Quaternion.Euler(Mathf.Sin(Time.time * 3.1f) * 2.5f, 0f, -dVel * 1.6f + Mathf.Sin(Time.time * 2.3f) * 2f);
        canoa.rotation = rot; canoa.position += Vector3.up * Mathf.Sin(Time.time * 5f) * 0.06f;
        remoFase += dt * (3f + vel * 0.5f);
        remoGiro.localRotation = Quaternion.Euler(Mathf.Sin(remoFase) * 38f, 0f, 0f);
        jugador.transform.position = canoa.position + Vector3.up * 0.4f; jugador.transform.rotation = Quaternion.Euler(0f, canoa.eulerAngles.y, 0f);
        float yawRio = canoa.eulerAngles.y;
        camara.yaw = Mathf.LerpAngle(camara.yaw, yawRio, 1f - Mathf.Exp(-2.5f * dt));
        aguaSonido.volume = Mathf.Lerp(aguaSonido.volume, 0.55f, dt * 2f);
        if (s >= L1 - 4f)
        {
            TerminarRemo(true);
            Reproducir(new List<Toma> {
                T("XOKNÁAY", "¡Lo lograste! Y mira: ahí, entre las cuerdas y la red, está el tapir.", xok),
                T("XOKNÁAY", "Está asustado. Acércate despacio y suelta las cuerdas una por una. No lo toques a él: solo a lo que lo ata.", xok) },
                false, () => { IrA(Paso.Tapir); salud = 0.58f; });
        }
    }

    void GolpeRoca((float s, float d, float r, Transform t) r)
    {
        invulnerable = 1.6f; vidas--; semillasPerdidas++; vel = 1.5f; dVel = r.d > d ? -4f : 4f;
        SonidoUI.Volver();
        if (vidas > 0) ui.Nota($"¡Una roca! Perdiste una semilla de ceiba. Te quedan {vidas}.", 3f);
        else
        {
            vidas = maxVidas; s = Mathf.Max(0f, s - 18f); d = 0f;
            ui.Nota("Respira y vuelve a intentarlo: tus semillas se recuperaron.", 4f);
        }
    }

    // ---------------- tapir ----------------
    void SoltarCuerda(int i)
    {
        cuerdas++; cuerdasObj[i].gameObject.SetActive(false); SonidoUI.Moneda();
        ui.Nota($"Soltaste una cuerda  ({cuerdas}/3)", 2.5f);
        if (cuerdas >= 3)
        {
            cuerdasObj[3].gameObject.SetActive(false);
            Reproducir(new List<Toma> {
                new Toma { quien = "XOKNÁAY", texto = "¡Libre! El tapir te mira un momento y se mete al monte. Es el mamífero terrestre más grande de la región y casi nadie lo ve.", habla = xok, entra = () => { Ficha("tapir"); StartCoroutine(TapirSeVa()); } },
                T("XOKNÁAY", "Su casa es este corredor de selva y agua. Cuidar el río es cuidarlo a él. Sigamos a Tenosique: Ix Kaab nos espera en la plaza.", xok) },
                false, () => { IrA(Paso.Tenosique); salud = 0.62f; Aviso("Camina río abajo, hasta la plaza de Tenosique", 6f); });
        }
    }

    IEnumerator TapirSeVa()
    {
        var a = tapir.position; var b = a + new Vector3(30f, 0f, -26f); tapir.rotation = Quaternion.LookRotation(b - a);
        for (float t = 0f; t < 6f; t += Time.deltaTime)
        {
            tapir.position = Vector3.Lerp(a, b, t / 6f) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 5f)) * 0.12f; yield return null;
        }
        tapir.gameObject.SetActive(false);
    }

    // ---------------- Tenosique ----------------
    void EscenaTenosique()
    {
        tenosiqueVisto = true;
        Reproducir(new List<Toma> {
            T("IX KAAB", "Báalam, llegaste a Tenosique, a orillas del Usumacinta. Aquí se baila la Danza del Pochó, pero las máscaras se perdieron.", kaab, () => Ficha("pocho")),
            T("IX KAAB", "Hay dos cuevas cerca: la del Tigre y la del Zorro. Y un alux sabe del tercer rostro. Entra sin romper nada y sin llevarte más que las máscaras.", kaab, () => Ficha("cuevas")),
            T("IX KAAB", "Hoy a la pregunta de siempre responde con una palabra maya: ha' es agua. Todo lo que hagas aquí es por ella.", kaab, () => Ficha("ha")),
            T("XOKNÁAY", "Cueva del Tigre al oeste, Cueva del Zorro al este, pasando el puente. ¡Yo te alumbro!", xok) },
            false, () => { IrA(Paso.Mascaras); salud = 0.65f; mascarasObj[0].gameObject.SetActive(true); mascarasObj[1].gameObject.SetActive(true); alux.gameObject.SetActive(true); Ficha("pejelagarto"); });
    }

    static readonly Pr ACERTIJO = new Pr
    {
        q = "Baja corriendo y nunca se cansa; me bebes, me cuidas y sin mí no hay vida. ¿Qué soy?",
        r = new[] { "El fuego", "El agua", "El viento" }, ok = 1, explica = "Es el agua: ha' en maya."
    };

    void HablarAlux()
    {
        Reproducir(new List<Toma> {
            T("ALUX", "Shhh. Estoy cuidando mi rinconcito del río. ¿Vienes a pedir permiso o a llevarte algo?", alux),
            T("ALUX", "Si respondes a mi acertijo te daré el tercer rostro de la danza, el del pejelagarto.", alux, () => Ficha("pejelagarto")) },
            false, () => Preguntar(ACERTIJO, _ => Reproducir(new List<Toma> {
                T("ALUX", "Eso es. Toma la máscara, y cuando termine la danza déjala donde la hallaste: yo cuido el resto.", alux, () => { mascarasObj[2].gameObject.SetActive(true); aluxHablado = true; }) },
                false, () => { })));
    }

    void RecogerMascara(int i)
    {
        mascaraTomada[i] = true; mascaras++; mascarasObj[i].gameObject.SetActive(false); SonidoUI.Logro();
        ui.Nota($"Máscara del Pochó  ({mascaras}/3)", 3f);
        if (mascaras >= 3) StartCoroutine(IrADanza());
    }

    IEnumerator IrADanza()
    {
        yield return new WaitForSeconds(1.2f);
        Reproducir(new List<Toma> {
            T("XOKNÁAY", "¡Las tres máscaras! Vuelve a la plaza: hoy se baila en Tenosique.", xok) },
            false, () => { IrA(Paso.Danza); salud = 0.72f; Aviso("Lleva las máscaras al pedestal de la plaza", 5f); });
    }

    void EscenaDanza()
    {
        var centro = W(-12, -332);
        bailarines.Clear(); mascarasDanza.Clear();
        for (int i = 0; i < 3; i++)
        {
            var go = Instantiate(mRemigio, raiz); go.SetActive(true); go.transform.localScale *= 1.0f;
            var mu = go.AddComponent<Muneco>(); mu.hablando = true; mu.mira = null;
            go.transform.position = centro + new Vector3(Mathf.Cos(i * 2.094f) * 5f, 0f, Mathf.Sin(i * 2.094f) * 5f);
            bailarines.Add(go.transform);
            var m = new GameObject("Mascara de danza").transform; m.SetParent(raiz, false); Mascara(m, 0.9f); mascarasDanza.Add(m);
        }
        bailando = true; tBaile = 0f;
        var pj = jugador.transform.position;
        Reproducir(new List<Toma> {
            new Toma { quien = "IX KAAB", texto = "Los danzantes se ponen las máscaras: el tigre, el zorro y el pejelagarto. ¡Escucha el tambor!", habla = kaab, camDesde = centro + new Vector3(8f, 3f, 8f), camHasta = centro + new Vector3(6f, 2.6f, 6f), miraA = centro + Vector3.up * 1.5f },
            new Toma { quien = "IX KAAB", texto = "El Pochó se baila para que no se olvide lo que somos. Hoy los tres rostros regresaron y la plaza vuelve a tener música.", habla = kaab, camDesde = centro + new Vector3(-8f, 2.4f, 7f), camHasta = centro + new Vector3(-5f, 2.4f, 5f), miraA = centro + Vector3.up * 1.4f },
            T("XOKNÁAY", "Pero algo huele a barro: el río dejó de correr. ¡Un gigante tapó el agua con un cerro!", xok),
            T("IX KAAB", "Es Zipacná, el que carga montañas. No es malo: se perdió y olvidó dónde va su cerro. Guíalo con el remo, sin golpearlo.", kaab, () => Ficha("zipacna")) },
            true, () =>
            {
                bailando = false;
                foreach (var b in bailarines) Destroy(b.gameObject);
                foreach (var m in mascarasDanza) Destroy(m.gameObject);
                Tarjeta("TRADICIÓN", "LA DANZA DEL POCHÓ", "Las máscaras volvieron a sus danzantes.\nUna tradición viva de Tenosique, Tabasco.", () =>
                {
                    IrA(Paso.Zipacna); salud = 0.76f; Aviso("Sigue el río hasta Zipacná, al sur de la plaza", 6f);
                });
            });
    }

    bool bailando; float tBaile;
    void UpdateBaile(float dt)
    {
        tBaile += dt;
        var c = W(-12, -332);
        for (int i = 0; i < bailarines.Count; i++)
        {
            float a = tBaile * 0.8f + i * 2.094f;
            var p = c + new Vector3(Mathf.Cos(a) * 5f, Mathf.Abs(Mathf.Sin(tBaile * 6f + i)) * 0.25f, Mathf.Sin(a) * 5f);
            bailarines[i].position = p;
            bailarines[i].rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)));
            var cab = mascarasDanza[i];
            cab.position = p + Vector3.up * 1.75f + bailarines[i].forward * 0.28f;
            cab.rotation = bailarines[i].rotation * Quaternion.Euler(0f, 180f, 0f);
        }
    }

    // ---------------- Zipacna ----------------
    bool siguiendo, zipLlego, cerroColocado; float tAviso;

    void IniciarZipacna()
    {
        zipVisto = true;
        Reproducir(new List<Toma> {
            T("ZIPACNÁ", "¿Quién anda ahí, pequeño? Cargo este cerro desde hace tantas lunas que olvidé dónde se queda.", zip),
            T("ZIPACNÁ", "Sin querer taparon el río. Pero si me dices por dónde, lo dejo donde estaba.", zip),
            T("XOKNÁAY", "No se le golpea. Camina frente a él y golpea el agua con el remo (F) para que te oiga. ¡Llévalo al claro del cerro!", xok) },
            false, () => { siguiendo = false; ui.Nota("Golpea el agua con el remo (F) para que Zipacná te siga", 5f); });
    }

    void UpdateZipacna(float dt)
    {
        if (!zipVisto)
        {
            if (Vector3.Distance(jugador.transform.position, zip.position) < 36f) IniciarZipacna();
            return;
        }
        var jp = jugador.transform.position; var dz = jp - zip.position; dz.y = 0f; float dist = dz.magnitude;
        if (siguiendo && dist > 46f) { siguiendo = false; ui.Nota("Zipacná no te oye de tan lejos. Acércate y vuelve a golpear el agua (F).", 4f); }
        if (siguiendo && !zipLlego)
        {
            if (dist > 12f) zip.position += dz.normalized * 3.6f * dt;
            zip.rotation = Quaternion.Slerp(zip.rotation, Quaternion.LookRotation(dz), 1f - Mathf.Exp(-2f * dt));
            zip.position = new Vector3(zip.position.x, Mathf.Abs(Mathf.Sin(Time.time * 2.4f)) * 0.25f, zip.position.z);
            var c = W(P_CLARO.x, P_CLARO.y);
            if (Vector3.Distance(new Vector3(zip.position.x, 0, zip.position.z), new Vector3(c.x, 0, c.z)) < 15.5f) { zipLlego = true; StartCoroutine(DejarCerro()); }
        }
        mzip.mira = jugador.transform;
    }

    void GolpearAgua()
    {
        AudioSource.PlayClipAtPoint(PingAgua(), jugador.transform.position, 0.9f);
        var p = jugador.transform.position;
        for (int i = 0; i < 10; i++)
        {
            var o = Prim(PrimitiveType.Sphere, raiz, matEspuma, p + Vector3.up * 0.3f, Vector3.one * 0.25f, false, false);
            chispas.Add((o.transform, new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(3f, 6f), UnityEngine.Random.Range(-3f, 3f)), 0.8f));
        }
        if (paso == Paso.Zipacna && zipVisto && !zipLlego && Vector3.Distance(p, zip.position) < 46f)
        {
            siguiendo = true; ui.Nota("Zipacná te oyó. ¡Llévalo al claro del cerro!", 3f);
        }
    }
    readonly List<(Transform t, Vector3 v, float vida)> chispas = new();
    static AudioClip ping;
    static AudioClip PingAgua()
    {
        if (ping != null) return ping;
        const int SR = 22050; var dd = new float[SR / 2];
        for (int i = 0; i < dd.Length; i++) { float t = i / (float)SR; dd[i] = Mathf.Sin(2f * Mathf.PI * (540f - 280f * t) * t) * Mathf.Exp(-t * 9f) * 0.6f; }
        ping = AudioClip.Create("ping", dd.Length, 1, SR, false); ping.SetData(dd, 0);
        return ping;
    }

    IEnumerator DejarCerro()
    {
        siguiendo = false;
        Reproducir(new List<Toma> {
            T("ZIPACNÁ", "¡Aquí es! Aquí dormía mi cerro, junto al claro. Gracias, pequeño que escucha.", zip),
            T("ZIPACNÁ", "Lo dejo con cuidado, sin romper ni una raíz.", zip, () => StartCoroutine(Posar())) },
            true, null);
        yield break;
    }

    IEnumerator Posar()
    {
        var a = cerro.position; var b = W(P_CLARO.x, P_CLARO.y, 4f);
        var sa = cerro.localScale; var sb = Vector3.one * 1.4f; cerroColocado = true;
        for (float t = 0f; t < 4f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 4f);
            cerro.position = Vector3.Lerp(a, b, k); cerro.localScale = Vector3.Lerp(sa, sb, k); yield return null;
        }
        rioLibre = true; foreach (var r in aguaCalma) r.sharedMaterial = matAgua;
        salud = 0.85f; SonidoUI.Logro();
        yield return new WaitForSeconds(0.5f);
        while (enEscena) yield return null;
        Reproducir(new List<Toma> {
            T("XOKNÁAY", "¡Escucha! El Usumacinta volvió a correr. Pero el agua trae basura vieja: redes y botellas por las orillas.", xok),
            T("IX KAAB", "Sacarla es cuidar el río. Recógela con cuidado, que no se quede ni una.", kaab, () => Ficha("basura")) },
            false, () => { IrA(Paso.Basura); salud = 0.85f; jugador.Teletransportar(W(P_PLAZA.x + 10f, P_PLAZA.y + 4f), 180f); camara.Colocar(180f, 20f, 7.5f); Aviso("Recoge las redes y la basura del río (F)", 6f); });
    }

    // ---------------- basura ----------------
    void Recoger(int i)
    {
        basuras[i] = (basuras[i].t, true); basura++; SonidoUI.Moneda();
        StartCoroutine(Encoger(basuras[i].t));
        ui.Nota($"Sacaste basura del río  ({basura}/{basuras.Count})", 3f); salud = Mathf.Min(1f, 0.85f + basura * 0.02f);
        if (basura >= basuras.Count)
            Reproducir(new List<Toma> {
                T("XOKNÁAY", "El agua se ve limpia. ¿Escuchas? Hasta los peces pejelagarto regresaron a la orilla.", xok),
                T("IX KAAB", "Ven, báalam: antes de que te vayas, tres preguntas del sabio.", kaab) },
                false, () => { IrA(Paso.Preguntas); salud = 1f; });
    }
    IEnumerator Encoger(Transform t)
    {
        for (float k = 0f; k < 0.5f; k += Time.deltaTime) { t.localScale = Vector3.one * (1f - k / 0.5f); t.position += Vector3.up * Time.deltaTime * 3f; yield return null; }
        t.gameObject.SetActive(false);
    }

    // ---------------- preguntas ----------------
    static readonly Pr[] SABIO = {
        new Pr { q = "¿Qué es el Cañón del Usumacinta?", r = new[] { "Un área protegida y parte de un corredor biológico", "Un parque de diversiones", "Una ciudad en construcción" }, ok = 0, explica = "El Cañón del Usumacinta es un área protegida y forma parte de un corredor biológico." },
        new Pr { q = "¿Qué zona arqueológica queda cerca de Boca del Cerro?", r = new[] { "Tulum", "Pomoná", "Chichén Itzá" }, ok = 1, explica = "Cerca de Boca del Cerro está la zona arqueológica de Pomoná." },
        new Pr { q = "En maya, ¿qué significa ha'?", r = new[] { "Agua", "Fuego", "Montaña" }, ok = 0, explica = "Ha' quiere decir agua." } };

    void PreguntasAbuela()
    {
        Reproducir(new List<Toma> { T("IX KAAB", "Si fallas, no pasa nada: se explica y se repite.", kaab) }, false, () => Siguientepr(0));
    }

    void Siguientepr(int i)
    {
        if (i >= SABIO.Length)
        {
            Reproducir(new List<Toma> { T("IX KAAB", "Ya sabes escuchar el agua. Toma tu premio, y que el camino sea bueno.", kaab) }, false, () =>
                Tarjeta("SEGUNDO SELLO", "IK", "La segunda cuenta de jade del collar de Nicté.\nIk' es el viento, la respiración de la tierra.", () =>
                    Tarjeta("NUEVO OBJETO", "REMO DE CEDRO", "Con él navegas ríos y lagunas.\nAhora es tuyo para siempre.", () =>
                    { remo = true; Ficha0("remo"); IrA(Paso.Chuy); salud = 1f; chuy.position = W(P_CHUY_TEN.x + 3f, P_CHUY_TEN.y); chuy.rotation = Quaternion.LookRotation(Vector3.right); StartCoroutine(LlegaTren()); Aviso("Ve a la estación de Tenosique, al oeste: Don Chuy te espera", 6f); })));
            return;
        }
        Preguntar(SABIO[i], _ => Siguientepr(i + 1));
    }

    // ---------------- Don Chuy y el final ----------------
    IEnumerator LlegaTren()
    {
        tren.rotation = Quaternion.Euler(0f, 90f, 0f);
        tren.position = W(-70.7f, -330f - 200f);
        var a = tren.position; var c = W(-70.7f, -300f);
        for (float t = 0f; t < 5f; t += Time.deltaTime) { tren.position = Vector3.Lerp(a, c, Mathf.SmoothStep(0f, 1f, t / 5f)); yield return null; }
    }

    void HablarChuy()
    {
        Reproducir(new List<Toma> {
            T("DON CHUY", "¡Tenosique! Qué bueno verte, joven. Ya anoté tu avance: aquí quedó guardada tu partida.", chuy),
            T("DON CHUY", "Los trenes del Tren Maya son de tres tipos: Xiinbal, Janal y P'atal. Mañana a primera hora saldremos a El Triunfo, a ver el Santuario de las Garzas.", chuy, () => Ficha("tren")),
            T("DON CHUY", "Fíjate: seguimos el camino del río. Toma asiento y descansa.", chuy) },
            false, EscenaFinal);
    }

    void EscenaFinal()
    {
        var pj = jugador.transform.position;
        Reproducir(new List<Toma> {
            new Toma { quien = "NICTÉ", texto = "Temayin… el agua me lo contó. Dos cuentas ya brillan. Faltan dieciocho.",
                camDesde = pj + new Vector3(2.4f, 1.7f, 3.2f), camHasta = pj + new Vector3(1.3f, 1.5f, 1.9f), miraA = pj + new Vector3(0f, 1.2f, 0f) },
            new Toma { quien = "AH PUCH", texto = "El agua se olvida más rápido que un nombre. Siguiente estación, pequeño: ahí la tierra temblará y ya nada recordará su camino.",
                camDesde = pj + new Vector3(-1.6f, 1.0f, 2.4f), camHasta = pj + new Vector3(-3.2f, 1.4f, 5.0f), miraA = pj + new Vector3(0f, 1.3f, 0f) },
            T("XOKNÁAY", "Entonces escucharemos más fuerte. ¡Al tren, Temayin!", xok) },
            true, () =>
            {
                IrA(Paso.Fin); PlayerPrefs.SetInt("cap2_hecho", 1); PlayerPrefs.Save();
                int min = (int)(tiempo / 60f), seg = (int)tiempo % 60;
                Tarjeta("CAPÍTULO 2 COMPLETADO", "EL GIGANTE DEL CAÑÓN",
                    $"Sello Ik  ·  2 de 20 cuentas de jade\nTiempo: {min:00}:{seg:00}     Semillas perdidas: {semillasPerdidas}\nPreguntas a la primera: {preguntasBien} de {preguntasTotal}     Fichas del Códice: {fichas.Count}\n\nPróxima estación: El Triunfo.  Capítulo 3: «Cuando tiembla la memoria».",
                    () => { Salir(); interfaz.SeguirLibre(); }, "ENTER  seguir explorando Tenosique      M  menú principal", true);
            });
    }

    // =====================================================================
    // cada cuadro
    // =====================================================================
    void Aviso(string t, float seg) { ui.Nota(t, seg); }
    string textoAviso; Action accionAviso;

    void Interactuable()
    {
        textoAviso = null; accionAviso = null;
        var jp = jugador.transform.position;
        float D(Transform t) => Vector2.Distance(new Vector2(jp.x, jp.z), new Vector2(t.position.x, t.position.z));
        switch (paso)
        {
            case Paso.Llegada: break;
            case Paso.Remigio: if (D(remigio) < 4.2f) { textoAviso = "[F]  Hablar con Remigio"; accionAviso = HablarRemigio; } break;
            case Paso.Remar:
                if (!remando && Vector2.Distance(new Vector2(jp.x, jp.z), new Vector2(canoa.position.x, canoa.position.z)) < 7f) { textoAviso = "[F]  Subir al cayuco y remar"; accionAviso = EmpezarRemo; }
                break;
            case Paso.Tapir:
                for (int i = 0; i < 3; i++) if (cuerdasObj[i].gameObject.activeSelf && D(cuerdasObj[i]) < 3.6f) { int k = i; textoAviso = "[F]  Soltar la cuerda"; accionAviso = () => SoltarCuerda(k); break; }
                break;
            case Paso.Tenosique: if (D(kaab) < 4f) { textoAviso = "[F]  Hablar con Ix Kaab"; accionAviso = EscenaTenosique; } break;
            case Paso.Mascaras:
                for (int i = 0; i < 3; i++) if (mascarasObj[i].gameObject.activeSelf && !mascaraTomada[i] && D(mascarasObj[i]) < 3.2f) { int k = i; textoAviso = "[F]  Tomar la máscara"; accionAviso = () => RecogerMascara(k); break; }
                if (textoAviso == null && !aluxHablado && D(alux) < 3.6f) { textoAviso = "[F]  Hablar con el alux"; accionAviso = HablarAlux; }
                break;
            case Paso.Danza: if (Vector2.Distance(new Vector2(jp.x, jp.z), new Vector2(W(-12, -332).x, -332f)) < 6f) { textoAviso = "[F]  Colocar las máscaras en el pedestal"; accionAviso = EscenaDanza; } break;
            case Paso.Zipacna: if (zipVisto && !zipLlego) { textoAviso = siguiendo ? "[F]  Golpear el agua con el remo" : "[F]  Golpear el agua con el remo (llama a Zipacná)"; accionAviso = GolpearAgua; } break;
            case Paso.Basura:
                for (int i = 0; i < basuras.Count; i++) if (!basuras[i].tomada && D(basuras[i].t) < 3.4f) { int k = i; textoAviso = "[F]  Sacar la basura del río"; accionAviso = () => Recoger(k); break; }
                break;
            case Paso.Preguntas: if (D(kaab) < 4f) { textoAviso = "[F]  Hablar con Ix Kaab"; accionAviso = PreguntasAbuela; } break;
            case Paso.Chuy: if (D(chuy) < 3.8f) { textoAviso = "[F]  Hablar con Don Chuy"; accionAviso = HablarChuy; } break;
        }
    }

    public void Actuar() { if (!Activo || Ocupado || Juego.Pausado || remando) return; Interactuable(); accionAviso?.Invoke(); }

    string ObjetivoTexto()
    {
        switch (paso)
        {
            case Paso.Llegada: return "Escucha a Don Chuy.";
            case Paso.Remigio: return "Habla con Remigio, el lanchero, en el muelle.";
            case Paso.Remar: return remando ? "Esquiva las rocas con A / D." : "Sube al cayuco y baja los rápidos del Usumacinta (F).";
            case Paso.Tapir: return $"Suelta las cuerdas del tapir (F).  {cuerdas}/3";
            case Paso.Tenosique: return "Camina río abajo hasta la plaza de Tenosique y habla con Ix Kaab.";
            case Paso.Mascaras: return $"Reúne las máscaras del Pochó: cuevas del Tigre y del Zorro y el alux.  {mascaras}/3";
            case Paso.Danza: return "Pon las máscaras en el pedestal de la plaza (F).";
            case Paso.Zipacna: return zipVisto ? "Guía a Zipacná con el remo (F) hasta el claro del cerro." : "Sigue el río hasta el gigante que tapa el agua.";
            case Paso.Basura: return $"Saca las redes y la basura del río (F).  {basura}/{basuras.Count}";
            case Paso.Preguntas: return "Habla con Ix Kaab: tiene tres preguntas del sabio.";
            case Paso.Chuy: return "Ve a la estación de Tenosique y habla con Don Chuy.";
            default: return "Capítulo completado.";
        }
    }

    Vector3? Meta()
    {
        switch (paso)
        {
            case Paso.Remigio: return remigio.position;
            case Paso.Remar: return canoa.position;
            case Paso.Tapir: foreach (var c in cuerdasObj) if (c.gameObject.activeSelf) return c.position; return tapir.position;
            case Paso.Tenosique: case Paso.Preguntas: return kaab.position;
            case Paso.Mascaras:
                for (int i = 0; i < 3; i++) if (mascarasObj[i].gameObject.activeSelf && !mascaraTomada[i]) return mascarasObj[i].position;
                return alux.position;
            case Paso.Danza: return W(-12, -332);
            case Paso.Zipacna: return zipVisto ? W(P_CLARO.x, P_CLARO.y) : zip.position;
            case Paso.Basura: foreach (var b in basuras) if (!b.tomada) return b.t.position; return null;
            case Paso.Chuy: return chuy.position;
        }
        return null;
    }

    void Update()
    {
        if (!Activo) return;
        float dt = Time.deltaTime;
        if (!Juego.Pausado) tiempo += dt;
        // espuma del rio
        float vel2 = rioLibre ? 5.5f : 0.4f;
        for (int i = 0; i < espumas.Count; i++)
        {
            var e = espumas[i];
            float v = e.s < L1 ? 6f : vel2;
            e.s += v * dt; if (e.s > Ltotal) e.s -= Ltotal;
            espumas[i] = e;
            var p = RioMundo(e.s, e.d, 0.14f, out float yaw);
            e.t.position = p; e.t.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
        for (int i = chispas.Count - 1; i >= 0; i--)
        {
            var c = chispas[i]; c.vida -= dt; c.v += Vector3.down * 12f * dt; c.t.position += c.v * dt; c.t.localScale = Vector3.one * 0.25f * Mathf.Clamp01(c.vida / 0.8f);
            if (c.vida <= 0f) { Destroy(c.t.gameObject); chispas.RemoveAt(i); } else chispas[i] = c;
        }
        foreach (var m in mascarasObj) if (m.gameObject.activeSelf) { m.Rotate(0f, 80f * dt, 0f, Space.World); m.position += Vector3.up * Mathf.Sin(Time.time * 2f) * 0.003f; }
        if (cerro && !cerroColocado && paso <= Paso.Zipacna) cerro.position = zip.position + zip.rotation * new Vector3(0f, 9f, 3.5f);
        Companeros(dt);
        if (bailando) UpdateBaile(dt);
        if (aguaSonido && !remando) aguaSonido.volume = Mathf.Lerp(aguaSonido.volume, DistRio() < 22f ? 0.18f : 0f, dt * 2f);

        if (Juego.Pausado) { ui.Nota("", 0f); ui.Marcar(false, "", 0, 0, 0, false, 0f); ui.Aviso(null); return; }
        if (enEscena) UpdateEscena(dt);
        else if (enPregunta) UpdatePregunta(dt);
        else if (enTarjeta) UpdateTarjeta(dt);
        else if (enCodice) UpdateCodice();
        bool libre = !Ocupado;
        ui.Marcar(libre, ObjetivoTexto(), vidas, maxVidas, 0, false, salud);
        if (!libre) { ui.Aviso(null); return; }

        if (remando) { UpdateRemo(dt); ui.Aviso(null); if (Input.GetKeyDown(KeyCode.J)) AbrirCodice(); return; }
        if (Input.GetKeyDown(KeyCode.J)) { AbrirCodice(); return; }
        if (Input.GetKeyDown(KeyCode.F)) Actuar();

        switch (paso)
        {
            case Paso.Zipacna: UpdateZipacna(dt); break;
            case Paso.Mascaras:
                // fichas al entrar en cada cueva
                if (Vector2.Distance(new Vector2(jugador.transform.position.x, jugador.transform.position.z), new Vector2(W(P_CUEVA_TIGRE.x, P_CUEVA_TIGRE.y).x, P_CUEVA_TIGRE.y)) < 10f) Ficha("cuevas");
                break;
        }
        Interactuable();
        ui.Aviso(textoAviso);
    }

    float DistRio()
    {
        var p = jugador.transform.position; float mejor = 1e9f;
        for (float q = 0f; q <= Ltotal; q += 8f) { var r = RioPos(q, out _); mejor = Mathf.Min(mejor, Vector2.Distance(new Vector2(p.x - O.x, p.z), r)); }
        return mejor;
    }

    void Companeros(float dt)
    {
        if (!enEscena || actual_ == null || actual_.habla != xok)
        {
            var jp = jugador.transform.position;
            var m = Meta(); Vector3 guia = Vector3.zero;
            if (m.HasValue && !enEscena && !remando) { var dd = m.Value - jp; dd.y = 0f; if (dd.magnitude > 8f) guia = dd.normalized * 2.2f; }
            var lado = camara.transform.right * 1.1f;
            var obj = jp + guia + lado + Vector3.up * (2.1f + Mathf.Sin(Time.time * 2.3f) * 0.18f);
            xok.position = Vector3.Lerp(xok.position, obj, 1f - Mathf.Exp(-3.5f * dt));
            var mirar = (m.HasValue && !enEscena && !remando) ? m.Value - xok.position : jp - xok.position; mirar.y = 0f;
            if (mirar.sqrMagnitude > 0.05f) xok.rotation = Quaternion.Slerp(xok.rotation, Quaternion.LookRotation(mirar), 1f - Mathf.Exp(-5f * dt));
        }
        else
        {
            var dd = jugador.transform.position - xok.position; dd.y = 0f;
            if (dd.sqrMagnitude > 0.05f) xok.rotation = Quaternion.Slerp(xok.rotation, Quaternion.LookRotation(dd), 1f - Mathf.Exp(-5f * dt));
        }
        foreach (var t in new[] { remigio, kaab, alux, chuy })
        {
            if (!t.gameObject.activeSelf) continue;
            var dd = jugador.transform.position - t.position; dd.y = 0f;
            if (dd.magnitude < 9f && dd.sqrMagnitude > 0.05f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(dd), 1f - Mathf.Exp(-3f * dt));
        }
        if (tapir.gameObject.activeSelf && paso == Paso.Tapir)
        {
            var dd = jugador.transform.position - tapir.position; dd.y = 0f;
            if (dd.magnitude < 12f && dd.sqrMagnitude > 0.05f) tapir.rotation = Quaternion.Slerp(tapir.rotation, Quaternion.LookRotation(dd), 1f - Mathf.Exp(-1.5f * dt));
        }
    }

    // =====================================================================
    // pruebas automaticas (Guion)
    // =====================================================================
    public string Estado => $"{paso}|vidas={vidas}/{maxVidas}|s={s:F0}|d={d:F1}|remando={(remando ? 1 : 0)}|cuerdas={cuerdas}|mascaras={mascaras}|basura={basura}|zip={(zipVisto ? 1 : 0)}{(siguiendo ? "S" : "")}{(zipLlego ? "L" : "")}|escena={(enEscena ? 1 : 0)}|pregunta={(enPregunta ? 1 : 0)}|tarjeta={(enTarjeta ? 1 : 0)}|fichas={fichas.Count}|salud={salud:F2}";

    public void Prueba(string[] a)
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        switch (a.Length > 1 ? a[1] : "")
        {
            case "iniciar": interfaz.EmpezarCapitulo2(a.Length > 2 ? (Paso)Enum.Parse(typeof(Paso), a[2]) : Paso.Llegada, a.Length <= 2); break;
            case "auto": auto = a[2] == "1"; break;
            case "piloto": piloto = a[2] == "1"; break;
            case "sig": if (enEscena) Siguiente(); else if (enTarjeta) Cerrar(); break;
            case "saltar": if (enEscena) TerminarEscena(true); break;
            case "f": Actuar(); break;
            case "j": if (enCodice) CerrarCodice(); else if (!Ocupado) AbrirCodice(); break;
            case "resp": ui.OpcionElegida = int.Parse(a[2]); break;
            case "ir": { var m = Meta(); if (m.HasValue) jugador.Teletransportar(m.Value + new Vector3(2f, 0f, 2f), 0f); break; }
            case "tp": jugador.Teletransportar(W(float.Parse(a[2], ci), float.Parse(a[3], ci)), a.Length > 4 ? float.Parse(a[4], ci) : 0f); break;
            case "salto": s = float.Parse(a[2], ci); break;
            case "cam": camara.Colocar(float.Parse(a[2], ci), float.Parse(a[3], ci), float.Parse(a[4], ci)); break;
            case "golpe": GolpearAgua(); break;
            case "ver":
                {
                    var t = a[2] switch { "remigio" => remigio, "tapir" => tapir, "zip" => zip, "kaab" => kaab, "alux" => alux, "chuy" => chuy, _ => remigio };
                    t.gameObject.SetActive(true);
                    var f = camara.transform.forward; f.y = 0f; f.Normalize();
                    float dd = float.Parse(a[3], ci);
                    var lat = a.Length > 4 ? float.Parse(a[4], ci) : 0f; t.position = jugador.transform.position + f * dd + camara.transform.right * lat; t.rotation = Quaternion.LookRotation(camara.transform.position - t.position);
                    break;
                }
            case "zippos": zip.position = W(float.Parse(a[2], ci), float.Parse(a[3], ci)); break;
            case "zip": zip.position = jugador.transform.position + new Vector3(12f, 0f, 0f); break;
        }
    }
}
