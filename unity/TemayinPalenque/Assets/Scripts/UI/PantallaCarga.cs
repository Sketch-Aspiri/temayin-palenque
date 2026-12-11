using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pantalla de carga: ilustracion de Palenque al atardecer, datos de la cultura maya y del Tren Maya,
/// y una barra de progreso que es una via por la que avanza el tren. Carga la escena del juego en segundo plano.
/// </summary>
public class PantallaCarga : MonoBehaviour
{
    public const string ESCENA_JUEGO = "Palenque";
    const float TIEMPO_MINIMO = 4.5f, CAMBIO_DATO = 5.5f;

    static readonly (string tema, string texto)[] datos = {
        ("CULTURA MAYA", "Palenque se llamaba <b>Lakamha'</b>, «lugar de las grandes aguas», por los arroyos y cascadas que bajan de la sierra."),
        ("CULTURA MAYA", "<b>K'inich Janaab' Pakal</b> gobernó Palenque 68 años (615–683 d. C.); su tumba está dentro del Templo de las Inscripciones."),
        ("CULTURA MAYA", "En 1952 el arqueólogo <b>Alberto Ruz Lhuillier</b> descubrió la escalera secreta que lleva a la tumba de Pakal."),
        ("CULTURA MAYA", "Los mayas contaban en base 20 y usaron el <b>cero</b> siglos antes que muchas otras civilizaciones."),
        ("CULTURA MAYA", "El calendario <b>Tzolk'in</b> tiene 260 días y el <b>Haab'</b> 365; juntos forman la Rueda Calendárica de 52 años."),
        ("CULTURA MAYA", "La <b>ceiba</b> (yaxche') era el árbol sagrado que unía el inframundo, la tierra y el cielo."),
        ("CULTURA MAYA", "El <b>jade</b> era el material más preciado: representaba el agua, el maíz y la vida."),
        ("CULTURA MAYA", "El <b>Popol Vuh</b> narra la creación del mundo y la aventura de los héroes gemelos Hunahpú e Ixbalanqué."),
        ("CULTURA MAYA", "Los mayas consideraban los cenotes y cuevas como entradas a <b>Xibalbá</b>, el inframundo."),
        ("TREN MAYA", "El <b>Tren Maya</b> recorre cerca de 1,500 km por Chiapas, Tabasco, Campeche, Yucatán y Quintana Roo."),
        ("TREN MAYA", "La estación <b>Palenque</b>, en Chiapas, es el extremo poniente de la ruta del Tren Maya."),
        ("TREN MAYA", "El Tren Maya conecta zonas arqueológicas, pueblos mágicos y reservas de la selva del sureste."),
        ("CONSEJO", "Reúne todas las <b>monedas de oro</b> de la selva: algunas están en lo alto de los templos."),
        ("CONSEJO", "Sube al <b>Tren Maya</b> cuando abra sus puertas: te llevará a recorrer la selva y volverá al andén."),
        ("CONSEJO", "Si caes al río, nada con las teclas de movimiento y pulsa <b>Espacio</b> para salir del agua."),
        ("CONSEJO", "Pulsa <b>Esc</b> en cualquier momento para pausar, ver los controles o viajar rápido."),
    };

    static readonly string[] estados = { "Despertando a Temayin", "Plantando ceibas", "Llenando la cascada", "Puliendo los templos",
                                         "Llamando a las guacamayas", "Preparando el Tren Maya" };

    CanvasGroup grupo;
    RawImage fondo;
    Text tema, dato, estado, porcentaje;
    RectTransform relleno, tren, sol, via;
    CanvasGroup grupoDato;
    Image negro;
    Transform raiz;
    bool saliendo;
    int iDato;

    void Start()
    {
        Juego.AplicarAjustes();
        Time.timeScale = 1f; AudioListener.pause = false;
        Construir();
        SonidoUI.Musica(true);
        StartCoroutine(Cargar());
    }

    void Construir()
    {
        if (FindFirstObjectByType<EventSystem>() == null) { var ev = new GameObject("EventSystem"); ev.AddComponent<EventSystem>(); ev.AddComponent<StandaloneInputModule>(); }
        var lienzo = EstiloMaya.Nodo("Carga", transform);
        var cv = lienzo.gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 100;
        var cs = lienzo.gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        grupo = lienzo.gameObject.AddComponent<CanvasGroup>();
        Transform r = raiz = lienzo;

        iDato = Random.Range(0, datos.Length);
        fondo = EstiloMaya.Crudo(r, "Paisaje", EstiloMaya.Paisaje(Random.Range(0, 9999)), Color.white);
        EstiloMaya.Llenar(fondo.rectTransform);
        var ar = fondo.gameObject.AddComponent<AspectRatioFitter>(); ar.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; ar.aspectRatio = 16f / 9f;
        EstiloMaya.Llenar(EstiloMaya.Crudo(r, "Vineta", EstiloMaya.Vineta, new Color(1, 1, 1, 0.9f)).rectTransform);
        var abajo = EstiloMaya.Crudo(r, "Sombra", EstiloMaya.DegradadoAbajo, new Color(0.01f, 0.05f, 0.04f, 0.95f));
        EstiloMaya.Colocar(abajo.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0, 460)); abajo.rectTransform.anchorMin = new Vector2(0, 0); abajo.rectTransform.anchorMax = new Vector2(1, 0);

        // logotipo
        var logo = EstiloMaya.Colocar(EstiloMaya.Nodo("Logo", r), new Vector2(0, 1), new Vector2(0, 1), new Vector2(90, -70), new Vector2(760, 200));
        Logo(logo, 96, 24);

        // dato curioso
        var caja = EstiloMaya.Colocar(EstiloMaya.Nodo("Dato", r), new Vector2(0, 0), new Vector2(0, 0), new Vector2(90, 150), new Vector2(900, 170));
        grupoDato = caja.gameObject.AddComponent<CanvasGroup>();
        EstiloMaya.Llenar(EstiloMaya.Imagen(caja, "Panel", EstiloMaya.Panel, Color.white).rectTransform);
        var rb = EstiloMaya.Imagen(caja, "Rombo", EstiloMaya.Rombo, EstiloMaya.Oro);
        EstiloMaya.Colocar(rb.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(38, -36), new Vector2(18, 18));
        tema = EstiloMaya.Letra(caja, "Tema", "", EstiloMaya.Titulo, 20, EstiloMaya.Oro);
        EstiloMaya.Colocar(tema.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(58, -36), new Vector2(800, 30));
        dato = EstiloMaya.Letra(caja, "Texto", "", EstiloMaya.Texto, 27, EstiloMaya.Piedra, TextAnchor.UpperLeft);
        EstiloMaya.Colocar(dato.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -60), new Vector2(830, 100));
        dato.lineSpacing = 1.1f;
        MostrarDato();

        // via (barra de progreso) con el tren
        via = EstiloMaya.Nodo("Via", r);
        via.anchorMin = new Vector2(0, 0); via.anchorMax = new Vector2(1, 0); via.pivot = new Vector2(0, 0.5f);
        via.offsetMin = new Vector2(90, 70); via.offsetMax = new Vector2(-90, 94);
        var vacia = EstiloMaya.Crudo(via, "Vacia", EstiloMaya.Via, EstiloMaya.A(EstiloMaya.Piedra, 0.28f)); EstiloMaya.Llenar(vacia.rectTransform);
        vacia.gameObject.AddComponent<RepetirAncho>().alto = 24f;
        relleno = EstiloMaya.Nodo("Recorrido", via); relleno.anchorMin = new Vector2(0, 0); relleno.anchorMax = new Vector2(0, 1); relleno.pivot = new Vector2(0, 0.5f); relleno.offsetMin = relleno.offsetMax = Vector2.zero;
        var llena = EstiloMaya.Crudo(relleno, "Oro", EstiloMaya.Via, EstiloMaya.Oro); EstiloMaya.Llenar(llena.rectTransform);
        llena.gameObject.AddComponent<RepetirAncho>().alto = 24f;
        var ti = EstiloMaya.Imagen(via, "Tren", EstiloMaya.TrenIcono, EstiloMaya.Piedra);
        tren = ti.rectTransform; EstiloMaya.Colocar(tren, new Vector2(0, 0.5f), new Vector2(1f, 0f), new Vector2(0, 2), new Vector2(120, 40));
        var org = EstiloMaya.Letra(via, "Origen", "ESTACIÓN PALENQUE", EstiloMaya.Titulo, 15, EstiloMaya.PiedraTenue);
        EstiloMaya.Colocar(org.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, -6), new Vector2(400, 24));

        estado = EstiloMaya.Letra(r, "Estado", "", EstiloMaya.Texto, 24, EstiloMaya.Piedra, TextAnchor.MiddleRight);
        EstiloMaya.Colocar(estado.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-170, 112), new Vector2(800, 36));
        porcentaje = EstiloMaya.Letra(r, "Porcentaje", "0%", EstiloMaya.Titulo, 30, EstiloMaya.Oro, TextAnchor.MiddleRight);
        EstiloMaya.Colocar(porcentaje.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-90, 112), new Vector2(120, 36));
        var s = EstiloMaya.Imagen(r, "Sol", EstiloMaya.Sol, EstiloMaya.A(EstiloMaya.Oro, 0.9f));
        sol = EstiloMaya.Colocar(s.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-110, -110), new Vector2(84, 84));

        negro = EstiloMaya.Imagen(r, "Negro", null, Color.black); EstiloMaya.Llenar(negro.rectTransform);
    }

    /// <summary>Logotipo del juego: TEMAYIN con greca y subtitulo. Lo usa tambien el menu de titulo.</summary>
    public static void Logo(RectTransform padre, int tamTitulo, int tamSub)
    {
        var t = EstiloMaya.Letra(padre, "Titulo", EstiloMaya.Espaciar("TEMAYIN"), EstiloMaya.Titulo, tamTitulo, EstiloMaya.Oro, TextAnchor.UpperLeft);
        EstiloMaya.Colocar(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1000, tamTitulo * 1.25f));
        var o = t.gameObject.AddComponent<Outline>(); o.effectColor = EstiloMaya.C(0x3A2408, 0.9f); o.effectDistance = new Vector2(2, -2);
        float y = -tamTitulo * 1.18f;
        var g = EstiloMaya.BandaGreca(padre, "Greca", EstiloMaya.A(EstiloMaya.Oro, 0.85f), tamSub * 0.75f);
        EstiloMaya.Colocar(g.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, y), new Vector2(tamTitulo * 6.2f, tamSub * 0.75f));
        var sub = EstiloMaya.Letra(padre, "Subtitulo", EstiloMaya.Espaciar("AVENTURA EN LA SELVA DE PALENQUE"), EstiloMaya.Titulo, tamSub, EstiloMaya.Piedra, TextAnchor.UpperLeft);
        EstiloMaya.Colocar(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, y - tamSub * 1.25f), new Vector2(1000, tamSub * 1.5f));
        var tm = EstiloMaya.Letra(padre, "TrenMaya", "<color=#7FE0B8>●</color>  TREN MAYA  ·  CHIAPAS", EstiloMaya.Interfaz, Mathf.RoundToInt(tamSub * 0.8f), EstiloMaya.PiedraTenue, TextAnchor.UpperLeft);
        EstiloMaya.Colocar(tm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, y - tamSub * 2.7f), new Vector2(1000, tamSub * 1.3f));
    }

    /// <summary>Un dato (cultura maya / Tren Maya / consejo) con su tema, para el menu de pausa.</summary>
    public static string Dato(int i)
    {
        var d = datos[i % datos.Length];
        return d.texto;
    }

    void MostrarDato()
    {
        var d = datos[iDato % datos.Length];
        tema.text = d.tema == "CONSEJO" ? "CONSEJO DE VIAJE" : "¿SABÍAS QUE…?   <color=#F1E6CC9E><size=16>" + d.tema + "</size></color>";
        dato.text = d.texto;
    }

    IEnumerator Cargar()
    {
        bool prueba = Juego.EnPrueba;
        while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
        float t0 = Time.unscaledTime, mostrado = 0f, siguienteDato = CAMBIO_DATO;
        var op = SceneManager.LoadSceneAsync(ESCENA_JUEGO);
        op.allowSceneActivation = false;
        bool foto = false;
        while (true)
        {
            float t = Time.unscaledTime - t0;
            float real = Mathf.Clamp01(op.progress / 0.9f);
            float meta = Mathf.Min(real, prueba ? 1f : t / TIEMPO_MINIMO);
            mostrado = Mathf.MoveTowards(mostrado, meta, Time.unscaledDeltaTime * 0.6f);
            Pintar(t, mostrado);
            if (t > siguienteDato) { siguienteDato = t + CAMBIO_DATO; StartCoroutine(CambiarDato()); }
            if (prueba && !foto && t > 2f && Juego.Arg("-salida") != null)
            {
                foto = true;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Juego.Arg("-salida"), "ui_carga.png"));
            }
            if (mostrado >= 1f && real >= 1f && (!prueba || foto)) break;
            yield return null;
        }
        // lista: espera una tecla
        estado.text = "";
        porcentaje.text = "";
        var listo = EstiloMaya.Letra(raiz, "Listo", "PULSA CUALQUIER TECLA PARA CONTINUAR", EstiloMaya.Titulo, 26, EstiloMaya.OroClaro, TextAnchor.MiddleCenter);
        EstiloMaya.Colocar(listo.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 112), new Vector2(1000, 40));
        listo.transform.SetSiblingIndex(listo.transform.parent.childCount - 2);
        if (!prueba)
        {
            SonidoUI.Logro();
            while (!Input.anyKeyDown)
            {
                float t = Time.unscaledTime - t0;
                listo.color = EstiloMaya.A(EstiloMaya.OroClaro, 0.55f + 0.45f * Mathf.Sin(t * 3.5f));
                Pintar(t, 1f);
                if (t > siguienteDato) { siguienteDato = t + CAMBIO_DATO; StartCoroutine(CambiarDato()); }
                yield return null;
            }
            SonidoUI.Aceptar();
        }
        // fundido a negro y activar la escena; esta pantalla sigue viva hasta que el juego ya dibuja
        saliendo = true;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime / 0.45f) { negro.color = new Color(0, 0, 0, a); yield return null; }
        negro.color = Color.black;
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        yield return null; yield return null; yield return null;
        for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / 0.9f) { grupo.alpha = a; yield return null; }
        Destroy(gameObject);
    }

    void Pintar(float t, float p)
    {
        float w = via.rect.width;
        relleno.sizeDelta = new Vector2(w * p, 0f);
        tren.anchoredPosition = new Vector2(Mathf.Max(120f, w * p) , 4f + Mathf.Abs(Mathf.Sin(t * 18f)) * 1.2f);
        porcentaje.text = Mathf.RoundToInt(p * 100f) + "%";
        estado.text = estados[Mathf.Min(estados.Length - 1, (int)(p * estados.Length))] + new string('.', 1 + (int)(t * 2.5f) % 3);
        sol.localRotation = Quaternion.Euler(0, 0, -t * 40f);
        float z = 1.02f + 0.06f * Mathf.Clamp01(t / 20f);
        fondo.rectTransform.localScale = new Vector3(z, z, 1f);
        if (!saliendo) negro.color = new Color(0, 0, 0, Mathf.Clamp01(1f - t / 0.6f));
    }

    IEnumerator CambiarDato()
    {
        for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / 0.35f) { grupoDato.alpha = a; yield return null; }
        iDato++; MostrarDato();
        for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime / 0.35f) { grupoDato.alpha = a; yield return null; }
        grupoDato.alpha = 1f;
    }
}
