using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Cinematica de presentacion de la historia («La princesa Nicte y los veinte sellos del Mayab»).
/// Se reproduce al pulsar COMENZAR: toma la camara y a Temayin, cambia la luz (atardecer, noche, olvido, amanecer),
/// muestra a Nicte, los buhos de Xibalba y el collar que se rompe en veinte cuentas, con subtitulos.
/// Todo depende solo del tiempo (Evaluar), por eso se puede saltar a cualquier segundo (Ir) en las pruebas.
/// </summary>
public class Cinematica : MonoBehaviour
{
    public TemayinControl jugador;
    public CamaraJugador camara;
    public Light sol;
    public Volume posproceso;
    public Material matSombra, matOjo, matJade, matParticula;
    public GameObject modeloNicte, modeloBuho;        // la princesa (inactiva en la escena; la prepara Construir)

    public const float DURACION = 76f;
    public bool Activa { get; private set; }
    public bool PuedeSaltar => Activa && !saliendo && t > 0.6f;

    float t;
    bool saliendo, forzarNegro;
    Action alTerminar;

    // ---------------- guion: subtitulos ----------------
    const string NARRADOR = "", AHPUCH = "AH PUCH", NICTE = "NICTÉ";
    static readonly (float ini, float fin, string quien, string texto)[] lineas = {
        (1.0f, 11.4f, NARRADOR, "Cada vez que alguien cuenta una leyenda, borda un huipil o cuida un cenote, la memoria del Mayab sigue viva."),
        (12.6f, 23.4f, NARRADOR, "Su guardiana es la princesa Nicté. En su voz lleva el nombre de todas las cosas: de los árboles, de los animales, del agua y de las ciudades antiguas."),
        (24.6f, 29.5f, NARRADOR, "Pero bajo la tierra, en Xibalbá, alguien escuchaba."),
        (30.4f, 35.8f, AHPUCH, "No necesito ejércitos para vencer al Mayab. Me basta con que olviden."),
        (36.6f, 40.9f, NARRADOR, "Esa noche, los búhos mensajeros de Ah Puch raptaron a la princesa."),
        (41.8f, 47.6f, NARRADOR, "Al caer, su collar de jade se rompió en veinte cuentas, una por cada día del calendario maya."),
        (48.6f, 57.4f, NARRADOR, "Sin su voz, las cosas empezaron a perder su nombre. La selva se volvió gris y los animales huyeron."),
        (59.0f, 63.2f, NARRADOR, "Pero un joven jaguar todavía podía escucharla."),
        (63.9f, 67.6f, NICTE, "Temayin… no vengas a pelear por mí."),
        (68.4f, 71.6f, NICTE, "Ven a recordar conmigo."),
    };
    static readonly float[] cortes = { 12f, 24f, 36f, 48f, 58f };

    // ---------------- iluminacion ----------------
    struct Ilum
    {
        public Color solColor, cielo, ecuador, suelo, niebla, tinteCielo;
        public float solInt, densidad, exposicion, saturacion;
        public Quaternion solRot;

        public static Ilum Lerp(Ilum a, Ilum b, float k) => new Ilum
        {
            solColor = Color.Lerp(a.solColor, b.solColor, k), cielo = Color.Lerp(a.cielo, b.cielo, k),
            ecuador = Color.Lerp(a.ecuador, b.ecuador, k), suelo = Color.Lerp(a.suelo, b.suelo, k),
            niebla = Color.Lerp(a.niebla, b.niebla, k), tinteCielo = Color.Lerp(a.tinteCielo, b.tinteCielo, k),
            solInt = Mathf.Lerp(a.solInt, b.solInt, k), densidad = Mathf.Lerp(a.densidad, b.densidad, k),
            exposicion = Mathf.Lerp(a.exposicion, b.exposicion, k), saturacion = Mathf.Lerp(a.saturacion, b.saturacion, k),
            solRot = Quaternion.Slerp(a.solRot, b.solRot, k),
        };
    }
    Ilum dia;
    (float t, Ilum il)[] claves;
    bool capturada;
    Material cieloOriginal, cieloCine;
    ColorAdjustments ajuste;

    // ---------------- utileria ----------------
    Transform utileria, nicte;
    Light luzNicte;
    readonly List<Transform> buhos = new();
    readonly List<(Transform a, Transform b)> alas = new();
    readonly List<Transform> cuentas = new();
    readonly List<TrailRenderer> estelas = new();
    ParticleSystem estrellas;
    Material matEstrellas;
    Renderer[] cuerpoTemayin;
    Moneda[] monedas = new Moneda[0];
    Vector3 cima;                     // donde esta Nicte, en lo alto del Templo de las Inscripciones
    const int MASCARA = ~((1 << 8) | (1 << 9));

    // ---------------- interfaz ----------------
    CanvasGroup grupo, gSub, gTitulo;
    RectTransform barraArriba, barraAbajo;
    Text subQuien, subTexto, ayuda;
    Image negro;
    int lineaActual = -2;

    void Awake()
    {
        ConstruirInterfaz();
        grupo.alpha = 0f;
    }

    // =====================================================================
    // control
    // =====================================================================
    public void Iniciar(Action fin)
    {
        alTerminar = fin;
        if (!capturada) Capturar();
        if (utileria == null) ConstruirUtileria();
        utileria.gameObject.SetActive(true);
        cieloOriginal = RenderSettings.skybox;
        if (cieloOriginal != null) { cieloCine = new Material(cieloOriginal); RenderSettings.skybox = cieloCine; }

        Juego.Bloqueado = true;
        jugador.enabled = false;
        camara.enabled = false;
        cuerpoTemayin = jugador.GetComponentsInChildren<Renderer>();
        monedas = FindObjectsByType<Moneda>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var m in monedas) m.gameObject.SetActive(false);
        Activa = true; saliendo = false; forzarNegro = false; tAnterior = -1f; estadoAnim = "";
        grupo.alpha = 1f; lineaActual = -2;
        SonidoUI.Musica(true);
        Ir(0f);
    }

    /// <summary>Salta a un segundo de la cinematica (pruebas automaticas).</summary>
    public void Ir(float segundo)
    {
        if (!Activa) return;
        t = Mathf.Clamp(segundo, 0f, DURACION - 0.01f);
        foreach (var e in estelas) e.Clear();
        Evaluar();
    }

    public void Saltar()
    {
        if (!PuedeSaltar) return;
        StartCoroutine(SaltarC());
    }

    IEnumerator SaltarC()
    {
        saliendo = true;
        SonidoUI.Volver();
        float a0 = negro.color.a;
        for (float x = 0f; x < 0.45f; x += Time.unscaledDeltaTime) { negro.color = new Color(0, 0, 0, Mathf.Lerp(a0, 1f, x / 0.45f)); yield return null; }
        forzarNegro = true;
        Terminar();
    }

    void Update()
    {
        if (!Activa || saliendo) return;
        t += Time.deltaTime;
        if (t >= DURACION) { forzarNegro = true; Terminar(); return; }
        Evaluar();
    }

    void Terminar()
    {
        Activa = false; saliendo = false;
        Aplicar(dia);
        if (cieloOriginal != null) RenderSettings.skybox = cieloOriginal;
        if (cieloCine != null) Destroy(cieloCine);
        utileria.gameObject.SetActive(false);
        foreach (var r in cuerpoTemayin) if (r) r.enabled = true;
        foreach (var m in monedas) if (m) m.gameObject.SetActive(true);

        jugador.enabled = true;
        jugador.Forzar(null);
        jugador.Teletransportar(new Vector3(0f, 0.1f, 12f), 180f);
        camara.enabled = true;
        camara.Colocar(180f, 20f, 7.5f);

        gSub.alpha = 0f; gTitulo.alpha = 0f;
        barraArriba.sizeDelta = barraAbajo.sizeDelta = new Vector2(0, 0);
        ayuda.color = Color.clear;
        negro.color = Color.black;
        var fin = alTerminar; alTerminar = null;
        fin?.Invoke();
        StartCoroutine(Aclarar());
    }

    IEnumerator Aclarar()
    {
        yield return null;
        for (float x = 0f; x < 0.9f; x += Time.unscaledDeltaTime) { negro.color = new Color(0, 0, 0, 1f - Mathf.SmoothStep(0, 1, x / 0.9f)); yield return null; }
        negro.color = Color.clear; grupo.alpha = 0f; forzarNegro = false;
    }

    // =====================================================================
    // cada cuadro: todo se calcula a partir de t
    // =====================================================================
    float tAnterior = -1f;

    void Evaluar()
    {
        EvaluarLuz();
        EvaluarUtileria();
        EvaluarTemayin(out Vector3 pt);
        EvaluarCamara(pt);
        EvaluarInterfaz();
        EvaluarSonido();
        tAnterior = t;
    }

    static float S(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

    // ---------------- luz ----------------
    void Capturar()
    {
        capturada = true;
        if (posproceso != null) posproceso.profile.TryGet(out ajuste);
        var sky = RenderSettings.skybox;
        dia = new Ilum
        {
            solColor = sol ? sol.color : Color.white, solInt = sol ? sol.intensity : 1f, solRot = sol ? sol.transform.rotation : Quaternion.identity,
            cielo = RenderSettings.ambientSkyColor, ecuador = RenderSettings.ambientEquatorColor, suelo = RenderSettings.ambientGroundColor,
            niebla = RenderSettings.fogColor, densidad = RenderSettings.fogDensity,
            exposicion = sky && sky.HasProperty("_Exposure") ? sky.GetFloat("_Exposure") : 1f,
            tinteCielo = sky && sky.HasProperty("_SkyTint") ? sky.GetColor("_SkyTint") : Color.gray,
            saturacion = ajuste != null ? ajuste.saturation.value : 0f,
        };
        Ilum Hex(string sc, float si, Vector3 rot, string ci, string ec, string su, string ni, float de, float ex, string ti, float sa) => new Ilum
        {
            solColor = Col(sc), solInt = si, solRot = Quaternion.Euler(rot), cielo = Col(ci), ecuador = Col(ec), suelo = Col(su),
            niebla = Col(ni), densidad = de, exposicion = ex, tinteCielo = Col(ti), saturacion = sa,
        };
        var atardecer = Hex("#ffae6a", 1.7f, new Vector3(13f, 205f, 0f), "#c99a8a", "#a08a6a", "#4a4232", "#e2a77c", 0.0058f, 1.1f, "#e89a6a", dia.saturacion + 4f);
        var noche = Hex("#8088c8", 0.5f, new Vector3(42f, 152f, 0f), "#2c3262", "#202a3c", "#10141a", "#1a1e36", 0.009f, 0.32f, "#3a3a84", -25f);
        var gris = Hex("#d4d4d0", 1.05f, new Vector3(44f, 152f, 0f), "#9aa2a6", "#8c918c", "#4a4c48", "#9ea2a2", 0.012f, 0.75f, "#a4aab0", -88f);
        var alba = Hex("#ffd2a0", 1.6f, new Vector3(14f, 118f, 0f), "#b8b4c8", "#a6a48c", "#4d5040", "#e8cdb0", 0.0068f, 1.05f, "#f0b890", -60f);
        claves = new[] { (0f, atardecer), (19f, atardecer), (31f, noche), (46f, noche), (49.5f, gris), (57.5f, gris), (60f, alba), (65f, alba), (72.5f, dia) };
    }

    static Color Col(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

    void EvaluarLuz()
    {
        var il = claves[claves.Length - 1].il;
        for (int i = 0; i < claves.Length - 1; i++)
            if (t < claves[i + 1].t) { il = Ilum.Lerp(claves[i].il, claves[i + 1].il, S(claves[i].t, claves[i + 1].t, t)); break; }
        Aplicar(il);
    }

    void Aplicar(Ilum il)
    {
        if (sol) { sol.color = il.solColor; sol.intensity = il.solInt; sol.transform.rotation = il.solRot; }
        RenderSettings.ambientSkyColor = il.cielo; RenderSettings.ambientEquatorColor = il.ecuador; RenderSettings.ambientGroundColor = il.suelo;
        RenderSettings.fogColor = il.niebla; RenderSettings.fogDensity = il.densidad;
        var sky = RenderSettings.skybox;
        if (sky && sky == cieloCine)
        {
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", il.exposicion);
            if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", il.tinteCielo);
        }
        if (ajuste != null) ajuste.saturation.value = il.saturacion;
    }

    // ---------------- utileria: Nicte, buhos, collar, estrellas ----------------
    GameObject Pieza(PrimitiveType tipo, Transform padre, Material m, Vector3 pos, Vector3 escala, Vector3 rot = default)
    {
        var go = GameObject.CreatePrimitive(tipo);
        var c = go.GetComponent<Collider>(); c.enabled = false; Destroy(c);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos; go.transform.localScale = escala; go.transform.localRotation = Quaternion.Euler(rot);
        var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    void ConstruirUtileria()
    {
        utileria = new GameObject("Cinematica (utileria)").transform;
        cima = new Vector3(0f, 9f, -18.2f);
        if (Physics.Raycast(new Vector3(0f, 40f, -18.2f), Vector3.down, out var h, 60f, MASCARA, QueryTriggerInteraction.Ignore)) cima = h.point;

        // Nicte: el modelo de la princesa; su collar son las veinte cuentas de abajo
        nicte = new GameObject("Nicte").transform; nicte.SetParent(utileria, false);
        PrepararNicte(Instantiate(modeloNicte, nicte));
        var ln = new GameObject("Luz de Nicte").AddComponent<Light>(); ln.transform.SetParent(nicte, false); ln.transform.localPosition = new Vector3(0, 1.5f, 1.3f);
        ln.type = LightType.Point; ln.color = Color.Lerp(Color.white, EstiloMaya.JadeClaro, 0.6f); ln.range = 9f; ln.intensity = 0f; ln.shadows = LightShadows.None;
        luzNicte = ln;
        for (int i = 0; i < 20; i++)
        {
            var c = Pieza(PrimitiveType.Sphere, utileria, matJade, Vector3.zero, Vector3.one * 0.075f).transform;
            c.name = "Cuenta " + (i + 1);
            var tr = c.gameObject.AddComponent<TrailRenderer>();
            tr.sharedMaterial = matJade; tr.time = 0.5f; tr.minVertexDistance = 0.2f; tr.shadowCastingMode = ShadowCastingMode.Off;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, 0.12f), new Keyframe(1, 0f)); tr.emitting = false;
            cuentas.Add(c); estelas.Add(tr);
        }

        // buhos mensajeros de Xibalba: sombras con ojos de fuego
        for (int i = 0; i < 6; i++)
        {
            if (modeloBuho != null)
            {
                var go = Instantiate(modeloBuho, utileria); go.SetActive(true); go.name = "Buho " + (i + 1);
                var mu = go.AddComponent<Muneco>(); mu.aleteo = 45f; mu.ritmo = 13f;
                alas.Add((go.transform, go.transform)); buhos.Add(go.transform);
                go.GetComponentInChildren<Light>()?.gameObject.SetActive(false);
                continue;
            }
            var b = new GameObject("Buho " + (i + 1)).transform; b.SetParent(utileria, false);
            Pieza(PrimitiveType.Sphere, b, matSombra, Vector3.zero, new Vector3(0.7f, 0.85f, 0.6f));
            Pieza(PrimitiveType.Sphere, b, matSombra, new Vector3(0, 0.55f, 0.05f), Vector3.one * 0.55f);
            foreach (int s in new[] { -1, 1 })
            {
                Pieza(PrimitiveType.Cube, b, matSombra, new Vector3(s * 0.17f, 0.86f, 0.05f), new Vector3(0.1f, 0.22f, 0.08f), new Vector3(0, 0, -s * 15f));
                Pieza(PrimitiveType.Sphere, b, matOjo, new Vector3(s * 0.12f, 0.6f, 0.29f), Vector3.one * 0.14f);
            }
            Transform Ala(int s)
            {
                var p = new GameObject(s < 0 ? "Ala izq" : "Ala der").transform; p.SetParent(b, false); p.localPosition = new Vector3(s * 0.3f, 0.15f, 0);
                Pieza(PrimitiveType.Cube, p, matSombra, new Vector3(s * 0.48f, 0, 0), new Vector3(0.95f, 0.05f, 0.45f));
                return p;
            }
            alas.Add((Ala(-1), Ala(1)));
            buhos.Add(b);
        }

        // cielo estrellado (las estrellas se apagan cuando llega Ah Puch)
        var est = new GameObject("Estrellas"); est.transform.SetParent(utileria, false); est.transform.position = new Vector3(0, 0, -10);
        estrellas = est.AddComponent<ParticleSystem>();
        estrellas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = estrellas.main; m.loop = false; m.playOnAwake = false; m.startLifetime = 9999f; m.startSpeed = 0f; m.maxParticles = 500;
        m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.5f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.duration = 1f;
        var em = estrellas.emission; em.enabled = false;
        var sh = estrellas.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 115f; sh.radiusThickness = 0f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        matEstrellas = new Material(matParticula);
        var pr = est.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = matEstrellas; pr.shadowCastingMode = ShadowCastingMode.Off;
        estrellas.Emit(420);
        estrellas.Pause();
    }

    // ---------------- la princesa ----------------
    // huesos del modelo y su giro en reposo respecto al cuerpo
    readonly Dictionary<string, (Transform hueso, Quaternion reposo)> huesos = new();
    float ladoL = 1f;

    void PrepararNicte(GameObject modelo)
    {
        modelo.SetActive(true);
        var inv = Quaternion.Inverse(nicte.rotation);
        foreach (var h in modelo.GetComponentsInChildren<Transform>()) huesos[h.name] = (h, inv * h.rotation);
        if (huesos.TryGetValue("arm.L", out var b)) ladoL = Mathf.Sign(nicte.InverseTransformPoint(b.hueso.position).x);
    }

    void Girar_(string nombre, Quaternion giro)
    {
        if (huesos.TryGetValue(nombre, out var b)) b.hueso.rotation = nicte.rotation * giro * b.reposo;
    }

    /// <summary>Respira, mira, parpadea y, cuando se la llevan, levanta los brazos. Depende solo de t.</summary>
    void AnimarNicte(float susto)
    {
        var tronco = Quaternion.Euler(Mathf.Sin(t * 1.7f) * 1.2f, 0f, 0f);
        var cabeza = tronco * Quaternion.Euler(Mathf.Sin(t * 0.9f) * 2.5f - susto * 8f, Mathf.Sin(t * 0.5f) * 7f * (1f - susto), Mathf.Sin(t * 0.7f) * 3f);
        Girar_("spine", tronco);
        Girar_("head", cabeza);
        float brazo = Mathf.Lerp(Mathf.Sin(t * 1.7f) * 3f, 95f + Mathf.Sin(t * 9f) * 14f, susto);
        Girar_("arm.L", tronco * Quaternion.Euler(0f, 0f, ladoL * brazo));
        Girar_("arm.R", tronco * Quaternion.Euler(0f, 0f, -ladoL * brazo));
        Girar_("braid", tronco * Quaternion.Euler(Mathf.Sin(t * 1.3f) * 3f + susto * 28f, 0f, Mathf.Sin(t * 5f) * 8f * susto));
        var parpado = susto < 0.5f && t % 3.7f < 0.15f ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity;
        Girar_("lid.L", cabeza * parpado);
        Girar_("lid.R", cabeza * parpado);
    }

    Vector3 CentroBuhos(float x, out float radio)
    {
        if (x < 36f) { radio = 9f; return cima + new Vector3(0, 9f, 0); }
        if (x < 41f) { float k = S(36f, 41f, x); radio = Mathf.Lerp(9f, 1.8f, k); return cima + new Vector3(0, Mathf.Lerp(9f, 2.5f, k), 0); }
        float k2 = S(41f, 47.5f, x); radio = Mathf.Lerp(1.8f, 3.2f, k2);
        return cima + Vector3.Lerp(new Vector3(0, 2.5f, 0), new Vector3(-22f, 40f, -70f), k2 * k2);
    }

    Vector3 PosBuho(int i, float x)
    {
        var c = CentroBuhos(x, out float r);
        float ang = i * Mathf.PI / 3f + x * (x < 36f ? 0.7f : 1.3f);
        return c + new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(x * 2.1f + i) * 0.5f, Mathf.Sin(ang) * r);
    }

    Vector3 PosNicte(float x) => x < 41f ? cima : CentroBuhos(x, out _) + new Vector3(0, -1.9f, 0);

    Vector3 Collar(int i, Vector3 baseNicte)
    {
        float a = i / 20f * Mathf.PI * 2f;
        return baseNicte + new Vector3(Mathf.Cos(a) * 0.18f, 0.87f - Mathf.Max(0f, Mathf.Sin(a)) * 0.09f, Mathf.Sin(a) * 0.17f);
    }

    void EvaluarUtileria()
    {
        // Nicte
        bool verNicte = t >= 12f && t < 48f;
        nicte.gameObject.SetActive(verNicte);
        if (verNicte)
        {
            float ap = S(12.2f, 14.2f, t);
            nicte.position = PosNicte(t);
            nicte.localScale = Vector3.one * Mathf.Lerp(0.01f, 1f, ap);
            nicte.rotation = Quaternion.Euler(0, Mathf.Sin(t * 0.6f) * 8f, 0);
            luzNicte.intensity = ap * (t < 41f ? 1.6f : Mathf.Lerp(1.6f, 3f, S(41f, 43f, t))) * (1f + Mathf.Sin(t * 3f) * 0.08f);
            AnimarNicte(S(40.4f, 41.6f, t));
        }

        // collar: sigue a Nicte y se rompe en el segundo 41.5
        const float ROMPE = 41.5f;
        bool verCuentas = t >= 13f && t < 48f;
        Vector3 origen = PosNicte(ROMPE);
        for (int i = 0; i < 20; i++)
        {
            var c = cuentas[i];
            c.gameObject.SetActive(verCuentas);
            if (!verCuentas) continue;
            if (t < ROMPE)
            {
                c.position = Collar(i, nicte.position);
                c.localScale = Vector3.one * 0.045f * nicte.localScale.x;
                estelas[i].emitting = false;
            }
            else
            {
                float u = Mathf.Clamp01((t - ROMPE) / 6f), a = i / 20f * Mathf.PI * 2f + 0.3f;
                var dir = new Vector3(Mathf.Cos(a), 0.18f + 0.12f * Mathf.Sin(i * 1.7f), Mathf.Sin(a)).normalized;
                float lejos = 140f * (1f - Mathf.Pow(1f - u, 2.4f));
                c.position = Collar(i, origen) + dir * lejos + Vector3.up * Mathf.Sin(u * Mathf.PI) * 14f;
                c.localScale = Vector3.one * Mathf.Lerp(0.18f, 0.55f, u);
                estelas[i].emitting = t > ROMPE + 0.05f;
            }
        }

        // buhos
        bool verBuhos = t >= 29.5f && t < 48f;
        for (int i = 0; i < buhos.Count; i++)
        {
            var b = buhos[i];
            b.gameObject.SetActive(verBuhos);
            if (!verBuhos) continue;
            var p = PosBuho(i, t); var sig = PosBuho(i, t + 0.06f);
            b.position = p;
            var dir = sig - p; if (dir.sqrMagnitude > 1e-5f) b.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(-8f, 0, 0);
            b.localScale = Vector3.one * (modeloBuho != null ? 1.5f : 1.6f) * S(29.5f, 31.5f, t);
            if (modeloBuho == null)
            {
                float aleteo = Mathf.Sin(t * 13f + i) * 38f;
                alas[i].a.localRotation = Quaternion.Euler(0, 0, -aleteo);
                alas[i].b.localRotation = Quaternion.Euler(0, 0, aleteo);
            }
        }

        // estrellas: aparecen al anochecer y se apagan cuando habla Ah Puch
        float brillo = S(13f, 21f, t) * (1f - S(26f, 31f, t));
        estrellas.GetComponent<ParticleSystemRenderer>().enabled = brillo > 0.01f;
        if (matEstrellas.HasProperty("_BaseColor")) matEstrellas.SetColor("_BaseColor", new Color(1f, 0.97f, 0.88f, brillo));
    }

    // ---------------- Temayin ----------------
    string estadoAnim = "";

    void EvaluarTemayin(out Vector3 pt)
    {
        bool ver = t >= 58f;
        foreach (var r in cuerpoTemayin) if (r) r.enabled = ver;
        float z, salto = 0f, vel = 0f; string estado = "Locomocion";
        if (t < 62.2f) { float k = S(58f, 62.2f, t); z = Mathf.Lerp(19f, 13f, k); vel = t > 58f ? 1.9f * Mathf.Sin(k * Mathf.PI) + 0.4f : 0f; }
        else if (t < 69.2f) z = 13f;
        else if (t < 70.1f) { float u = (t - 69.2f) / 0.9f; z = Mathf.Lerp(13f, 12.3f, u); salto = Mathf.Sin(u * Mathf.PI) * 1.0f; estado = "Salto"; }
        else if (t < 73.3f) { z = 12.3f - 6f * (t - 70.1f); vel = 7.6f; }
        else z = 12.3f - 6f * 3.2f;
        float y = Physics.Raycast(new Vector3(0f, 40f, z), Vector3.down, out var h, 80f, MASCARA, QueryTriggerInteraction.Ignore) ? h.point.y : 0.1f;
        pt = new Vector3(0f, y, z);
        jugador.transform.SetPositionAndRotation(pt + Vector3.up * (0.05f + salto), Quaternion.Euler(0, 180f, 0));

        var anim = jugador.anim;
        if (anim == null) return;
        anim.speed = 1f;
        anim.SetFloat("Velocidad", vel, 0.12f, Time.deltaTime);
        if (estado != estadoAnim)
        {
            anim.CrossFadeInFixedTime(estado == "Salto" ? "Salto" : "Locomocion", estado == "Salto" ? 0.08f : 0.2f, 0);
            estadoAnim = estado;
        }
    }

    // ---------------- camara ----------------
    void Plano(Vector3 p0, Vector3 m0, Vector3 p1, Vector3 m1, float a, float b)
    {
        float k = S(a, b, t);
        var pos = Vector3.Lerp(p0, p1, k); var mira = Vector3.Lerp(m0, m1, k);
        camara.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira - pos, Vector3.up));
    }

    void EvaluarCamara(Vector3 pt)
    {
        var n = cima;
        if (t < 12f) Plano(new Vector3(70f, 34f, 46f), new Vector3(0f, 6f, -22f), new Vector3(24f, 17f, 8f), new Vector3(0f, 8f, -22f), 0f, 12f);
        else if (t < 24f) Plano(new Vector3(5f, n.y - 1f, -5f), n + Vector3.up * 1.2f, new Vector3(1.4f, n.y + 1.1f, -13.5f), n + Vector3.up * 1.2f, 12f, 24f);
        else if (t < 36f) Plano(new Vector3(0f, 3.2f, 16f), new Vector3(0f, 13f, -22f), new Vector3(0f, 4.5f, 4f), new Vector3(0f, 14f, -22f), 24f, 36f);
        else if (t < 41f) Plano(new Vector3(8f, n.y + 3f, -7f), n + Vector3.up * 1.5f, new Vector3(6f, n.y + 2.5f, -9f), n + Vector3.up * 2.5f, 36f, 41f);
        else if (t < 48f) Plano(new Vector3(0f, n.y + 3f, 20f), n + Vector3.up * 4f, new Vector3(0f, n.y + 6f, 26f), n + new Vector3(-4f, 13f, -12f), 41f, 48f);
        else if (t < 58f)
        {
            float z0 = 46f, z1 = 14f, z = Mathf.Lerp(z0, z1, S(48f, 58f, t));
            float yA = Mathf.Max(Geo.WaterY(Geo.RiverX(z), z), 0f);
            var pos = new Vector3(Geo.RiverX(z) - 5f, yA + 4.5f, z);
            var mira = new Vector3(Geo.RiverX(z - 22f), yA + 1.5f, z - 22f);
            camara.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira - pos, Vector3.up));
        }
        else if (t < 62.2f) Plano(pt + new Vector3(3.2f, 1.5f, -3.8f), pt + Vector3.up, pt + new Vector3(2.4f, 1.4f, -3.4f), pt + Vector3.up, 58f, 62.2f);
        else if (t < 68f) Plano(pt + new Vector3(0.5f, 1.45f, -3.6f), pt + Vector3.up * 1.15f, pt + new Vector3(0.25f, 1.3f, -2.2f), pt + Vector3.up * 1.15f, 62.2f, 68f);
        else
        {
            var suelo = Physics.Raycast(new Vector3(2.2f, 40f, 18.5f), Vector3.down, out var h, 80f, MASCARA, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
            Plano(new Vector3(2.2f, suelo + 2.6f, 18.5f), pt + Vector3.up, new Vector3(1.6f, suelo + 3.2f, 19.5f), new Vector3(0f, 9f, -20f), 68f, 71.5f);
        }
    }

    // ---------------- interfaz ----------------
    void ConstruirInterfaz()
    {
        var raiz = EstiloMaya.Nodo("Cinematica", transform);
        var cv = raiz.gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 20;
        var cs = raiz.gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        grupo = raiz.gameObject.AddComponent<CanvasGroup>(); grupo.interactable = false; grupo.blocksRaycasts = false;

        RectTransform Barra(string nombre, float y)
        {
            var im = EstiloMaya.Imagen(raiz, nombre, null, Color.black);
            var rt = im.rectTransform; rt.anchorMin = new Vector2(0, y); rt.anchorMax = new Vector2(1, y); rt.pivot = new Vector2(0.5f, y);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
            return rt;
        }
        barraArriba = Barra("Franja arriba", 1f); barraAbajo = Barra("Franja abajo", 0f);

        // subtitulos
        var caja = EstiloMaya.Colocar(EstiloMaya.Nodo("Subtitulos", raiz), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(1380, 128));
        gSub = caja.gameObject.AddComponent<CanvasGroup>(); gSub.alpha = 0f;
        var fondo = EstiloMaya.Imagen(caja, "Panel", EstiloMaya.Panel, new Color(1, 1, 1, 0.92f)); EstiloMaya.Llenar(fondo.rectTransform);
        subQuien = EstiloMaya.Letra(caja, "Quien", "", EstiloMaya.Titulo, 22, EstiloMaya.Oro, TextAnchor.MiddleCenter);
        EstiloMaya.Colocar(subQuien.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(500, 34));
        subTexto = EstiloMaya.Letra(caja, "Texto", "", EstiloMaya.Texto, 33, EstiloMaya.Piedra, TextAnchor.MiddleCenter);
        EstiloMaya.Llenar(subTexto.rectTransform, 22f); subTexto.lineSpacing = 1.05f;

        // titulo final
        var tit = EstiloMaya.Llenar(EstiloMaya.Nodo("Titulo", raiz));
        gTitulo = tit.gameObject.AddComponent<CanvasGroup>(); gTitulo.alpha = 0f;
        var nombre = EstiloMaya.Letra(tit, "Nombre", EstiloMaya.Espaciar("TEMAYIN"), EstiloMaya.Titulo, 128, EstiloMaya.Oro, TextAnchor.MiddleCenter);
        EstiloMaya.Colocar(nombre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1600, 170));
        var o = nombre.gameObject.AddComponent<Outline>(); o.effectColor = EstiloMaya.C(0x3A2408, 0.9f); o.effectDistance = new Vector2(3, -3);
        var greca = EstiloMaya.BandaGreca(tit, "Greca", EstiloMaya.A(EstiloMaya.Oro, 0.85f), 18f);
        EstiloMaya.Colocar(greca.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -38), new Vector2(760, 18));
        var sub = EstiloMaya.Letra(tit, "Subtitulo", "La princesa Nicté y los veinte sellos del Mayab", EstiloMaya.Texto, 40, EstiloMaya.Piedra, TextAnchor.MiddleCenter);
        EstiloMaya.Colocar(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -92), new Vector2(1400, 60));

        ayuda = EstiloMaya.Letra(raiz, "Saltar", "ESC  ·  ENTER   SALTAR", EstiloMaya.Interfaz, 18, Color.clear, TextAnchor.MiddleRight, false);
        EstiloMaya.Colocar(ayuda.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-60, -48), new Vector2(500, 30));

        negro = EstiloMaya.Imagen(raiz, "Negro", null, Color.black); EstiloMaya.Llenar(negro.rectTransform);
    }

    void EvaluarInterfaz()
    {
        float franjas = 128f * S(0f, 1.2f, t);
        barraArriba.sizeDelta = barraAbajo.sizeDelta = new Vector2(0, franjas);
        ayuda.color = EstiloMaya.A(EstiloMaya.PiedraTenue, 0.55f * S(0.6f, 1.6f, t) * (1f - S(71.5f, 72.5f, t)));

        // subtitulo activo, con entrada y salida suaves
        int idx = -1;
        for (int i = 0; i < lineas.Length; i++) if (t >= lineas[i].ini - 0.3f && t < lineas[i].fin + 0.3f) { idx = i; break; }
        if (idx != lineaActual)
        {
            lineaActual = idx;
            if (idx >= 0)
            {
                var l = lineas[idx];
                subQuien.text = l.quien.Length > 0 ? EstiloMaya.Espaciar(l.quien) : "";
                subQuien.color = l.quien == AHPUCH ? EstiloMaya.Cinabrio : l.quien == NICTE ? EstiloMaya.JadeClaro : EstiloMaya.Oro;
                subTexto.text = l.quien == NARRADOR ? l.texto : "«" + l.texto + "»";
                subTexto.fontStyle = l.quien == NARRADOR ? FontStyle.Normal : FontStyle.Italic;
                subTexto.color = l.quien == AHPUCH ? EstiloMaya.C(0xF2B8A4) : l.quien == NICTE ? EstiloMaya.C(0xCFF5E4) : EstiloMaya.Piedra;
            }
        }
        if (idx >= 0)
        {
            var l = lineas[idx];
            gSub.alpha = Mathf.Min(Mathf.Clamp01((t - (l.ini - 0.3f)) / 0.5f), Mathf.Clamp01((l.fin + 0.3f - t) / 0.5f));
        }
        else gSub.alpha = 0f;

        gTitulo.alpha = S(72.2f, 73.4f, t);

        // fundidos: al empezar, en cada corte y al final
        float a = 1f - S(0f, 1.4f, t);
        foreach (var c in cortes) a = Mathf.Max(a, 1f - Mathf.Abs(t - c) / 0.35f);
        a = Mathf.Max(a, S(74.6f, 75.9f, t));
        if (forzarNegro) a = 1f;
        negro.color = new Color(0, 0, 0, Mathf.Clamp01(a));
    }

    // ---------------- sonido ----------------
    bool Cruza(float momento) => tAnterior < momento && t >= momento;

    void EvaluarSonido()
    {
        if (tAnterior < 0f || Mathf.Abs(t - tAnterior) > 0.5f)    // inicio o salto en el tiempo
        {
            SonidoUI.Musica(t < 24f || t >= 58f);
            return;
        }
        if (Cruza(24f)) SonidoUI.Musica(false);
        if (Cruza(41.5f)) SonidoUI.Pausa();
        if (Cruza(58f)) SonidoUI.Musica(true);
        if (Cruza(72.2f)) SonidoUI.Logro();
    }
}
