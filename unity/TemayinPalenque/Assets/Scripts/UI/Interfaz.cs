using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Interfaz del juego con tematica maya y del Tren Maya, construida por codigo al iniciar:
/// menu de titulo (con la camara girando alrededor de Temayin), HUD (monedas, Tren Maya, nombre del lugar)
/// y menu de pausa (continuar, viaje rapido, controles, opciones, menu principal, salir).
/// </summary>
public class Interfaz : MonoBehaviour
{
    public TemayinControl jugador;
    public CamaraJugador camara;
    public Tren tren;
    public Cinematica cinematica;
    public Capitulo1 capitulo;
    public Capitulo2 capitulo2;
    bool CapOcupado => enCapitulo && ((capitulo != null && capitulo.Activo && capitulo.Ocupado) || (capitulo2 != null && capitulo2.Activo && capitulo2.Ocupado));
    bool enCapitulo;
    RectTransform columnaCap;

    public static readonly Vector3 ESTACION = new Vector3(-53.5f, 1f, 21f);
    public static Vector3 CASCADA => new Vector3(Geo.PoolX - Geo.POOL_R - 3.5f, Geo.BaseH(Geo.PoolX - Geo.POOL_R - 3.5f, Geo.POOL_Z + 3f), Geo.POOL_Z + 3f);

    enum Modo { Titulo, Intro, Juego, Pausa }
    Modo modo = Modo.Titulo;

    RectTransform raiz;
    CanvasGroup gHud, gTitulo, gPausa, gPagina, gNav;
    readonly Dictionary<CanvasGroup, float> objetivo = new();
    Image negro;

    // HUD
    Text monedas, monedasTotal, mas, trenEstado, trenDetalle, bannerTitulo, bannerSub, aviso;
    RectTransform widgetMonedas, iconoMoneda, barraTren, rellenoTren, bannerGrecaA, bannerGrecaB, widgetTren;
    Image puntoTren;
    CanvasGroup gBanner, gMas, gAviso, gEsc, gTrenW;
    int monedasVistas = -1;
    bool completa;
    float tiempoJuego, tiempoMas, tiempoEsc;
    string zona = "", zonaCandidata = ""; float zonaDesde;
    readonly Dictionary<string, float> zonaMostrada = new();
    readonly Queue<(string, string, bool)> banners = new();
    bool bannerActivo;

    // menus y paginas
    List<BotonMaya> menuTitulo, menuPausa, menuViaje, menuOpciones, menuConfirmar;
    BotonMaya volverControles;
    int indiceControlesTitulo = 3;
    RectTransform pagina, pagResumen, pagViaje, pagControles, pagOpciones, pagConfirmar, panelPausa, columnaTitulo;
    Text pagTitulo, confirmarTexto, resumenNombres, resumenTexto, resumenDato;
    CanvasGroup gLogo;
    List<BotonMaya> menuEnFoco;
    BotonMaya origenPagina;
    Action alConfirmar;

    void Awake()
    {
        Moneda.Tomadas = 0;
        Juego.AplicarAjustes();
        Time.timeScale = 1f; AudioListener.pause = false;
        Construir();
    }

    void Start()
    {
        if (Juego.EnPrueba) { EmpezarJuego(false); return; }
        EntrarTitulo(true);
    }

    // =====================================================================
    // construccion
    // =====================================================================
    void Construir()
    {
        if (FindAnyObjectByType<EventSystem>() == null) { var ev = new GameObject("EventSystem"); ev.AddComponent<EventSystem>(); ev.AddComponent<StandaloneInputModule>(); }
        raiz = EstiloMaya.Nodo("Lienzo", transform);
        var cv = raiz.gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 10;
        var cs = raiz.gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        raiz.gameObject.AddComponent<GraphicRaycaster>();

        gHud = Grupo("HUD"); ConstruirHUD(gHud.transform);
        gTitulo = Grupo("Titulo"); ConstruirTitulo(gTitulo.transform);
        gPausa = Grupo("Pausa"); ConstruirPausa(gPausa.transform);
        gPagina = Grupo("Pagina"); ConstruirPaginas(gPagina.transform);
        gNav = Grupo("Ayuda de navegacion"); ConstruirNavegacion(gNav.transform);
        negro = EstiloMaya.Imagen(raiz, "Negro", null, Color.black); EstiloMaya.Llenar(negro.rectTransform);
        foreach (var g in new[] { gHud, gTitulo, gPausa, gPagina, gNav }) Mostrar(g, false, true);
    }

    CanvasGroup Grupo(string nombre)
    {
        var rt = EstiloMaya.Llenar(EstiloMaya.Nodo(nombre, raiz));
        return rt.gameObject.AddComponent<CanvasGroup>();
    }

    void Mostrar(CanvasGroup g, bool si, bool yaMismo = false)
    {
        objetivo[g] = si ? 1f : 0f;
        g.interactable = si; g.blocksRaycasts = si;
        if (yaMismo) g.alpha = si ? 1f : 0f;
    }

    BotonMaya Boton(Transform padre, string texto, float ancho, Action accion, float alto = 62f, int tam = 30)
    {
        var rt = EstiloMaya.Nodo("Boton " + texto, padre);
        rt.sizeDelta = new Vector2(ancho, alto);
        var b = rt.gameObject.AddComponent<BotonMaya>();
        var fondo = EstiloMaya.Crudo(rt, "Fondo", EstiloMaya.DegradadoLado, Color.clear); EstiloMaya.Llenar(fondo.rectTransform); fondo.raycastTarget = true;
        var filo = EstiloMaya.Crudo(rt, "Filo", EstiloMaya.DegradadoLado, Color.clear);
        filo.rectTransform.anchorMin = new Vector2(0, 0); filo.rectTransform.anchorMax = new Vector2(1, 0); filo.rectTransform.pivot = new Vector2(0.5f, 0);
        filo.rectTransform.offsetMin = Vector2.zero; filo.rectTransform.offsetMax = new Vector2(0, 2.5f);
        var cont = EstiloMaya.Llenar(EstiloMaya.Nodo("Contenido", rt));
        var rombo = EstiloMaya.Imagen(cont, "Rombo", EstiloMaya.Rombo, Color.clear);
        EstiloMaya.Colocar(rombo.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(24, 0), new Vector2(18, 18));
        var et = EstiloMaya.Letra(cont, "Etiqueta", texto, EstiloMaya.Titulo, tam, EstiloMaya.Piedra);
        EstiloMaya.Llenar(et.rectTransform); et.rectTransform.offsetMin = new Vector2(48, 0);
        b.targetGraphic = fondo; b.fondo = fondo; b.filo = filo; b.rombo = rombo; b.etiqueta = et; b.contenido = cont;
        b.alPulsar = accion;
        return b;
    }

    BotonMaya Opcion(Transform padre, string texto, float ancho, Func<string> valor, Action<int> cambiar)
    {
        var b = Boton(padre, texto, ancho, null, 60f, 24);
        b.etiqueta.font = EstiloMaya.Texto; b.etiqueta.fontSize = 28;
        var v = EstiloMaya.Letra(b.contenido, "Valor", "", EstiloMaya.Interfaz, 24, EstiloMaya.Piedra, TextAnchor.MiddleCenter);
        EstiloMaya.Colocar(v.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(260, 50));
        b.textoValor = v; b.valor = valor; b.cambiar = cambiar; b.Refrescar();
        return b;
    }

    List<BotonMaya> Lista(Transform padre, Vector2 inicio, float paso, IEnumerable<BotonMaya> botones)
    {
        var l = new List<BotonMaya>(botones);
        for (int i = 0; i < l.Count; i++)
        {
            var rt = (RectTransform)l[i].transform;
            rt.SetParent(padre, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = inicio + new Vector2(0, -i * paso);
        }
        for (int i = 0; i < l.Count; i++)
        {
            var n = l[i].navigation; n.mode = Navigation.Mode.Explicit;
            n.selectOnUp = l[(i - 1 + l.Count) % l.Count]; n.selectOnDown = l[(i + 1) % l.Count];
            l[i].navigation = n;
        }
        return l;
    }

    static Text Encabezado(Transform padre, string texto, Vector2 pos, float ancho, int tam = 46)
    {
        var t = EstiloMaya.Letra(padre, "Encabezado", EstiloMaya.Espaciar(texto), EstiloMaya.Titulo, tam, EstiloMaya.Oro, TextAnchor.MiddleLeft);
        EstiloMaya.Colocar(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(ancho, tam * 1.4f));
        var g = EstiloMaya.BandaGreca(padre, "Greca", EstiloMaya.A(EstiloMaya.Oro, 0.75f), 16f);
        EstiloMaya.Colocar(g.rectTransform, new Vector2(0, 1), new Vector2(0, 1), pos + new Vector2(0, -tam * 1.45f), new Vector2(ancho, 16f));
        return t;
    }

    RectTransform Tecla(Transform padre, string texto, Vector2 pos, float alto = 40f, int tam = 18)
    {
        var rt = EstiloMaya.Nodo("Tecla " + texto, padre);
        float ancho = Mathf.Max(alto, texto.Length * tam * 0.62f + 22f);
        EstiloMaya.Colocar(rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), pos, new Vector2(ancho, alto));
        EstiloMaya.Llenar(EstiloMaya.Imagen(rt, "Fondo", EstiloMaya.Liso, EstiloMaya.A(EstiloMaya.Piedra, 0.12f)).rectTransform);
        var m = EstiloMaya.Imagen(rt, "Filo", EstiloMaya.Marco, EstiloMaya.A(EstiloMaya.Piedra, 0.7f)); EstiloMaya.Llenar(m.rectTransform); m.pixelsPerUnitMultiplier = 2.2f;
        var t = EstiloMaya.Letra(rt, "Texto", texto, EstiloMaya.Interfaz, tam, EstiloMaya.Piedra, TextAnchor.MiddleCenter, false);
        EstiloMaya.Llenar(t.rectTransform);
        return rt;
    }

    // ---------------- HUD ----------------
    void ConstruirHUD(Transform h)
    {
        // monedas (arriba a la izquierda)
        widgetMonedas = EstiloMaya.Colocar(EstiloMaya.Nodo("Monedas", h), new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -40), new Vector2(330, 104));
        EstiloMaya.Llenar(EstiloMaya.Imagen(widgetMonedas, "Panel", EstiloMaya.Panel, Color.white).rectTransform);
        var ic = EstiloMaya.Imagen(widgetMonedas, "Icono", EstiloMaya.Moneda, Color.white);
        iconoMoneda = EstiloMaya.Colocar(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(62, 0), new Vector2(68, 68));
        var et = EstiloMaya.Letra(widgetMonedas, "Etiqueta", "MONEDAS DE ORO", EstiloMaya.Interfaz, 15, EstiloMaya.PiedraTenue);
        EstiloMaya.Colocar(et.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(112, -16), new Vector2(220, 22));
        monedas = EstiloMaya.Letra(widgetMonedas, "Cuenta", "0", EstiloMaya.Titulo, 46, EstiloMaya.OroClaro, TextAnchor.LowerLeft);
        EstiloMaya.Colocar(monedas.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 10), new Vector2(110, 60));
        monedas.horizontalOverflow = HorizontalWrapMode.Overflow;
        monedasTotal = EstiloMaya.Letra(widgetMonedas, "Total", "/ 0", EstiloMaya.Titulo, 26, EstiloMaya.PiedraTenue, TextAnchor.LowerLeft);
        EstiloMaya.Colocar(monedasTotal.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(200, 16), new Vector2(120, 40));
        mas = EstiloMaya.Letra(widgetMonedas, "Mas", "+1", EstiloMaya.Titulo, 30, EstiloMaya.OroClaro, TextAnchor.MiddleLeft);
        EstiloMaya.Colocar(mas.rectTransform, new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(120, 40));
        gMas = mas.gameObject.AddComponent<CanvasGroup>(); gMas.alpha = 0f;

        // Tren Maya (arriba a la derecha)
        widgetTren = EstiloMaya.Colocar(EstiloMaya.Nodo("TrenMaya", h), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-44, -40), new Vector2(430, 128));
        gTrenW = widgetTren.gameObject.AddComponent<CanvasGroup>();
        EstiloMaya.Llenar(EstiloMaya.Imagen(widgetTren, "Panel", EstiloMaya.Panel, Color.white).rectTransform);
        var ti = EstiloMaya.Imagen(widgetTren, "Icono", EstiloMaya.TrenIcono, EstiloMaya.JadeClaro);
        EstiloMaya.Colocar(ti.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(66, 22));
        var tt = EstiloMaya.Letra(widgetTren, "Titulo", "TREN MAYA  <color=#F1E6CC9E><size=15>·  ANDÉN 1</size></color>", EstiloMaya.Titulo, 20, EstiloMaya.Oro);
        EstiloMaya.Colocar(tt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(102, -14), new Vector2(310, 30));
        puntoTren = EstiloMaya.Imagen(widgetTren, "Punto", EstiloMaya.Rombo, EstiloMaya.JadeClaro);
        EstiloMaya.Colocar(puntoTren.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(34, -62), new Vector2(16, 16));
        trenEstado = EstiloMaya.Letra(widgetTren, "Estado", "", EstiloMaya.Texto, 27, EstiloMaya.Piedra);
        EstiloMaya.Colocar(trenEstado.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -44), new Vector2(360, 36));
        trenDetalle = EstiloMaya.Letra(widgetTren, "Detalle", "", EstiloMaya.Interfaz, 18, EstiloMaya.PiedraTenue);
        EstiloMaya.Colocar(trenDetalle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -78), new Vector2(360, 26));
        barraTren = EstiloMaya.Nodo("Barra", widgetTren);
        barraTren.anchorMin = new Vector2(0, 0); barraTren.anchorMax = new Vector2(1, 0); barraTren.pivot = new Vector2(0, 0);
        barraTren.offsetMin = new Vector2(24, 16); barraTren.offsetMax = new Vector2(-24, 20);
        EstiloMaya.Llenar(EstiloMaya.Imagen(barraTren, "Fondo", null, EstiloMaya.A(EstiloMaya.Piedra, 0.15f)).rectTransform);
        rellenoTren = EstiloMaya.Imagen(barraTren, "Relleno", null, EstiloMaya.JadeClaro).rectTransform;
        rellenoTren.anchorMin = Vector2.zero; rellenoTren.anchorMax = new Vector2(1, 1); rellenoTren.pivot = new Vector2(0, 0.5f); rellenoTren.offsetMin = rellenoTren.offsetMax = Vector2.zero;

        // anuncio del lugar (arriba al centro)
        var b = EstiloMaya.Colocar(EstiloMaya.Nodo("Lugar", h), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1100, 170));
        gBanner = b.gameObject.AddComponent<CanvasGroup>(); gBanner.alpha = 0f;
        var sombra = EstiloMaya.Crudo(b, "Sombra", EstiloMaya.Vineta, new Color(1, 1, 1, 0.0f)); EstiloMaya.Llenar(sombra.rectTransform);
        bannerGrecaA = EstiloMaya.BandaGreca(b, "GrecaA", EstiloMaya.A(EstiloMaya.Oro, 0.85f), 14f).rectTransform;
        EstiloMaya.Colocar(bannerGrecaA, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(560, 14));
        bannerTitulo = EstiloMaya.Letra(b, "Titulo", "", EstiloMaya.Titulo, 52, EstiloMaya.OroClaro, TextAnchor.MiddleCenter);
        EstiloMaya.Colocar(bannerTitulo.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1100, 70));
        var o = bannerTitulo.gameObject.AddComponent<Outline>(); o.effectColor = EstiloMaya.C(0x1A1004, 0.8f); o.effectDistance = new Vector2(2, -2);
        bannerSub = EstiloMaya.Letra(b, "Sub", "", EstiloMaya.Texto, 28, EstiloMaya.Piedra, TextAnchor.MiddleCenter);
        bannerSub.fontStyle = FontStyle.Italic;
        EstiloMaya.Colocar(bannerSub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(1100, 40));
        bannerGrecaB = EstiloMaya.BandaGreca(b, "GrecaB", EstiloMaya.A(EstiloMaya.Oro, 0.85f), 14f).rectTransform;
        EstiloMaya.Colocar(bannerGrecaB, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -146), new Vector2(560, 14));

        // aviso contextual (abajo al centro) y recordatorio de Esc (abajo a la derecha)
        var av = EstiloMaya.Colocar(EstiloMaya.Nodo("Aviso", h), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(520, 60));
        gAviso = av.gameObject.AddComponent<CanvasGroup>(); gAviso.alpha = 0f;
        EstiloMaya.Llenar(EstiloMaya.Imagen(av, "Panel", EstiloMaya.Panel, Color.white).rectTransform);
        Tecla(av, "ESPACIO", new Vector2(22, 0));
        aviso = EstiloMaya.Letra(av, "Texto", "Salir del agua", EstiloMaya.Texto, 25, EstiloMaya.Piedra);
        EstiloMaya.Colocar(aviso.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(360, 44));

        var esc = EstiloMaya.Colocar(EstiloMaya.Nodo("Esc", h), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-44, 40), new Vector2(330, 44));
        gEsc = esc.gameObject.AddComponent<CanvasGroup>(); gEsc.alpha = 0f;
        Tecla(esc, "ESC", new Vector2(0, 0));
        var et2 = EstiloMaya.Letra(esc, "Texto", "Pausa, controles y viaje rápido", EstiloMaya.Texto, 21, EstiloMaya.Piedra);
        EstiloMaya.Colocar(et2.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(70, 0), new Vector2(300, 40));
    }

    // ---------------- titulo ----------------
    void ConstruirTitulo(Transform t)
    {
        var lado = EstiloMaya.Crudo(t, "Sombra", EstiloMaya.DegradadoLado, new Color(0.01f, 0.05f, 0.04f, 0.92f));
        lado.rectTransform.anchorMin = new Vector2(0, 0); lado.rectTransform.anchorMax = new Vector2(0, 1); lado.rectTransform.pivot = new Vector2(0, 0.5f);
        lado.rectTransform.offsetMin = Vector2.zero; lado.rectTransform.offsetMax = new Vector2(1150, 0);
        EstiloMaya.Llenar(EstiloMaya.Crudo(t, "Vineta", EstiloMaya.Vineta, new Color(1, 1, 1, 0.7f)).rectTransform);
        var logo = EstiloMaya.Colocar(EstiloMaya.Nodo("Logo", t), new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -110), new Vector2(900, 330));
        PantallaCarga.Logo(logo, 132, 28);
        gLogo = logo.gameObject.AddComponent<CanvasGroup>();
        columnaTitulo = EstiloMaya.Colocar(EstiloMaya.Nodo("Menu", t), new Vector2(0, 1), new Vector2(0, 1), new Vector2(96, -470), new Vector2(520, 460));
        bool hay = Capitulo1.HayAvance || Capitulo2.HayAvance;
        bool cap2 = PlayerPrefs.GetInt(Capitulo1.PREF, -1) >= (int)Capitulo1.Paso.Fin || PlayerPrefs.HasKey(Capitulo2.PREF);
        var botones = new List<BotonMaya>();
        botones.Add(Boton(columnaTitulo, "CAPÍTULO 1", 470, () => { Capitulo1.Borrar(); IniciarIntro(true, Capitulo1.Paso.Despertar, true); }));
        if (cap2) botones.Add(Boton(columnaTitulo, "CAPÍTULO 2", 470, () => { Capitulo2.Borrar(); IniciarCapitulo2(Capitulo2.Paso.Llegada, true); }));
        if (hay) botones.Add(Boton(columnaTitulo, "CONTINUAR", 470, () => IniciarCapituloGuardado()));
        botones.Add(Boton(columnaTitulo, "RECORRIDO LIBRE", 470, () => IniciarIntro(true)));
        botones.Add(Boton(columnaTitulo, "CONTROLES", 470, null));
        botones.Add(Boton(columnaTitulo, "OPCIONES", 470, null));
        botones.Add(Boton(columnaTitulo, "SALIR", 470, null));
        menuTitulo = Lista(columnaTitulo, Vector2.zero, 66f, botones.ToArray());
        int ic = botones.Count - 3;
        menuTitulo[ic].alPulsar = () => AbrirPagina(pagControles, "CONTROLES", menuTitulo[ic]);
        menuTitulo[ic + 1].alPulsar = () => AbrirPagina(pagOpciones, "OPCIONES", menuTitulo[ic + 1]);
        menuTitulo[ic + 2].alPulsar = () => Confirmar("¿Salir del juego?", "Temayin te esperará en la selva.", Salir, menuTitulo[ic + 2]);
        indiceControlesTitulo = ic;
        var pie = EstiloMaya.Letra(t, "Version", "Temayin Palenque  ·  v" + Application.version, EstiloMaya.Interfaz, 16, EstiloMaya.A(EstiloMaya.Piedra, 0.45f));
        EstiloMaya.Colocar(pie.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 40), new Vector2(500, 30));
    }

    // ---------------- pausa ----------------
    void ConstruirPausa(Transform p)
    {
        EstiloMaya.Llenar(EstiloMaya.Imagen(p, "Velo", null, new Color(0.01f, 0.06f, 0.045f, 0.62f)).rectTransform);
        EstiloMaya.Llenar(EstiloMaya.Crudo(p, "Vineta", EstiloMaya.Vineta, Color.white).rectTransform);
        var ga = EstiloMaya.BandaGreca(p, "GrecaArriba", EstiloMaya.A(EstiloMaya.Oro, 0.5f), 22f);
        ga.rectTransform.anchorMin = new Vector2(0, 1); ga.rectTransform.anchorMax = new Vector2(1, 1); ga.rectTransform.pivot = new Vector2(0.5f, 1);
        ga.rectTransform.offsetMin = new Vector2(0, -60); ga.rectTransform.offsetMax = new Vector2(0, -38);
        var gb = EstiloMaya.BandaGreca(p, "GrecaAbajo", EstiloMaya.A(EstiloMaya.Oro, 0.5f), 22f);
        gb.rectTransform.anchorMin = new Vector2(0, 0); gb.rectTransform.anchorMax = new Vector2(1, 0); gb.rectTransform.pivot = new Vector2(0.5f, 0);
        gb.rectTransform.offsetMin = new Vector2(0, 38); gb.rectTransform.offsetMax = new Vector2(0, 60);
        ga.GetComponent<RepetirAncho>().desplazar = 0.15f; gb.GetComponent<RepetirAncho>().desplazar = -0.15f;

        panelPausa = EstiloMaya.Nodo("Columna", p);
        panelPausa.anchorMin = new Vector2(0, 0); panelPausa.anchorMax = new Vector2(0, 1); panelPausa.pivot = new Vector2(0, 0.5f);
        panelPausa.offsetMin = new Vector2(90, 120); panelPausa.offsetMax = new Vector2(620, -120);
        EstiloMaya.Llenar(EstiloMaya.Imagen(panelPausa, "Panel", EstiloMaya.Panel, Color.white).rectTransform);
        Encabezado(panelPausa, "PAUSA", new Vector2(44, -36), 440, 54);
        var sol = EstiloMaya.Imagen(panelPausa, "Sol", EstiloMaya.Sol, EstiloMaya.A(EstiloMaya.Oro, 0.8f));
        EstiloMaya.Colocar(sol.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-70, -72), new Vector2(64, 64));
        sol.gameObject.AddComponent<Girar>().velocidad = -20f;
        menuPausa = Lista(panelPausa, new Vector2(26, -180), 68f, new[] {
            Boton(panelPausa, "CONTINUAR", 480, Continuar),
            Boton(panelPausa, "VIAJE RÁPIDO", 480, null),
            Boton(panelPausa, "CONTROLES", 480, null),
            Boton(panelPausa, "OPCIONES", 480, null),
            Boton(panelPausa, "MENÚ PRINCIPAL", 480, null),
            Boton(panelPausa, "SALIR DEL JUEGO", 480, null) });
        menuPausa[1].alPulsar = () => AbrirPagina(pagViaje, "VIAJE RÁPIDO", menuPausa[1]);
        menuPausa[2].alPulsar = () => AbrirPagina(pagControles, "CONTROLES", menuPausa[2]);
        menuPausa[3].alPulsar = () => AbrirPagina(pagOpciones, "OPCIONES", menuPausa[3]);
        menuPausa[4].alPulsar = () => Confirmar("¿Volver al menú principal?", enCapitulo ? "Tu avance del capítulo queda guardado; CONTINUAR te devuelve a la última escena." : "Las monedas reunidas en esta partida se perderán.", IrAlMenu, menuPausa[4]);
        menuPausa[5].alPulsar = () => Confirmar("¿Salir del juego?", "Las monedas reunidas en esta partida se perderán.", Salir, menuPausa[5]);
        var pie = EstiloMaya.Letra(panelPausa, "Pie", "TEMAYIN  ·  SELVA DE PALENQUE", EstiloMaya.Titulo, 15, EstiloMaya.A(EstiloMaya.Piedra, 0.45f), TextAnchor.MiddleCenter);
        pie.rectTransform.anchorMin = new Vector2(0, 0); pie.rectTransform.anchorMax = new Vector2(1, 0); pie.rectTransform.pivot = new Vector2(0.5f, 0);
        pie.rectTransform.offsetMin = new Vector2(0, 26); pie.rectTransform.offsetMax = new Vector2(0, 56);
    }

    // ---------------- paginas (derecha) ----------------
    void ConstruirPaginas(Transform g)
    {
        pagina = EstiloMaya.Nodo("Panel", g);
        pagina.anchorMin = new Vector2(0, 0); pagina.anchorMax = new Vector2(1, 1);
        pagina.offsetMin = new Vector2(680, 120); pagina.offsetMax = new Vector2(-90, -120);
        EstiloMaya.Llenar(EstiloMaya.Imagen(pagina, "Panel", EstiloMaya.Panel, Color.white).rectTransform);
        pagTitulo = Encabezado(pagina, "", new Vector2(50, -36), 700, 40);

        RectTransform Hoja(string n) { var r = EstiloMaya.Llenar(EstiloMaya.Nodo(n, pagina)); r.offsetMax = new Vector2(0, -130); return r; }

        // resumen de la partida (pausa)
        pagResumen = Hoja("Resumen");
        resumenNombres = EstiloMaya.Letra(pagResumen, "Nombres", "Monedas de oro\nTiempo en la selva\nLugar\nTren Maya", EstiloMaya.Texto, 30, EstiloMaya.Oro, TextAnchor.UpperLeft);
        EstiloMaya.Colocar(resumenNombres.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -10), new Vector2(300, 260));
        resumenNombres.lineSpacing = 1.35f;
        resumenTexto = EstiloMaya.Letra(pagResumen, "Datos", "", EstiloMaya.Texto, 30, EstiloMaya.Piedra, TextAnchor.UpperLeft);
        EstiloMaya.Colocar(resumenTexto.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(370, -10), new Vector2(700, 260));
        resumenTexto.lineSpacing = 1.35f;
        var cod = EstiloMaya.Nodo("Codice", pagResumen);
        cod.anchorMin = new Vector2(0, 0); cod.anchorMax = new Vector2(1, 0); cod.pivot = new Vector2(0.5f, 0);
        cod.offsetMin = new Vector2(46, 40); cod.offsetMax = new Vector2(-46, 230);
        EstiloMaya.Llenar(EstiloMaya.Imagen(cod, "Fondo", EstiloMaya.Liso, EstiloMaya.A(EstiloMaya.Jade, 0.35f)).rectTransform);
        var ct = EstiloMaya.Letra(cod, "Tema", "CÓDICE DE LA SELVA", EstiloMaya.Titulo, 19, EstiloMaya.Oro);
        EstiloMaya.Colocar(ct.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -18), new Vector2(600, 30));
        resumenDato = EstiloMaya.Letra(cod, "Dato", "", EstiloMaya.Texto, 26, EstiloMaya.Piedra, TextAnchor.UpperLeft);
        resumenDato.rectTransform.anchorMin = Vector2.zero; resumenDato.rectTransform.anchorMax = Vector2.one;
        resumenDato.rectTransform.offsetMin = new Vector2(30, 14); resumenDato.rectTransform.offsetMax = new Vector2(-30, -56);

        // viaje rapido
        pagViaje = Hoja("Viaje");
        var nota = EstiloMaya.Letra(pagViaje, "Nota", "Elige un destino: Temayin llegará en un instante.", EstiloMaya.Texto, 24, EstiloMaya.PiedraTenue);
        EstiloMaya.Colocar(nota.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, 0), new Vector2(900, 36));
        menuViaje = Lista(pagViaje, new Vector2(40, -56), 68f, new[] {
            Boton(pagViaje, "GRAN PLAZA", 700, () => Viajar(new Vector3(0f, 0f, 12f), 180f, 20f)),
            Boton(pagViaje, "EL PALACIO", 700, () => Viajar(new Vector3(28f, 0f, 30f), 180f, 20f)),
            Boton(pagViaje, "ESTACIÓN PALENQUE  ·  TREN MAYA", 700, () => Viajar(ESTACION, -90f, 22f)),
            Boton(pagViaje, "CASCADA DE LAKAMHA'", 700, () => Viajar(CASCADA, 90f, 15f)),
            Boton(pagViaje, "VOLVER", 700, Volver) });

        // controles
        pagControles = Hoja("Controles");
        var filas = new (string[] teclas, string que)[] {
            (new[] { "W", "A", "S", "D" }, "Moverse  (también con las flechas)"),
            (new[] { "SHIFT" }, "Correr  (y nadar más rápido)"),
            (new[] { "ESPACIO" }, "Saltar  ·  salir del agua"),
            (new[] { "CLIC + ARRASTRAR" }, "Girar la cámara"),
            (new[] { "Q", "E" }, "Girar la cámara con el teclado"),
            (new[] { "RUEDA" }, "Acercar o alejar la cámara"),
            (new[] { "F" }, "Hablar, sembrar, soltar luz de cocuyos  (Capítulo 1)"),
            (new[] { "C" }, "Soplar el caracol de viento"),
            (new[] { "J" }, "Códice de la selva"),
            (new[] { "ESC" }, "Pausa, opciones y viaje rápido") };
        for (int i = 0; i < filas.Length; i++)
        {
            var fila = EstiloMaya.Colocar(EstiloMaya.Nodo("Fila", pagControles), new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -4 - i * 52), new Vector2(1000, 46));
            float x = 0f;
            foreach (var k in filas[i].teclas) { var tk = Tecla(fila, k, new Vector2(x, 0), 46, 19); x += tk.sizeDelta.x + 8f; }
            var d = EstiloMaya.Letra(fila, "Que", filas[i].que, EstiloMaya.Texto, 27, EstiloMaya.Piedra);
            EstiloMaya.Colocar(d.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(300, 0), new Vector2(700, 46));
        }
        var vc = Boton(pagControles, "VOLVER", 700, Volver);
        volverControles = Lista(pagControles, new Vector2(40, -4 - filas.Length * 52 - 8), 68f, new[] { vc })[0];

        // opciones
        pagOpciones = Hoja("Opciones");
        string Pct(float v) => Mathf.RoundToInt(v * 100f) + " %";
        float Paso(float v, int d, float p, float a, float b) => Mathf.Clamp(Mathf.Round((v + d * p) / p) * p, a, b);
        menuOpciones = Lista(pagOpciones, new Vector2(40, -6), 64f, new[] {
            Opcion(pagOpciones, "Volumen general", 900, () => Pct(Juego.Volumen), d => Juego.Volumen = Paso(Juego.Volumen, d, 0.1f, 0f, 1f)),
            Opcion(pagOpciones, "Música de los menús", 900, () => Pct(Juego.Musica), d => Juego.Musica = Paso(Juego.Musica, d, 0.1f, 0f, 1f)),
            Opcion(pagOpciones, "Sensibilidad de la cámara", 900, () => Juego.Sensibilidad.ToString("0.0") + " ×", d => Juego.Sensibilidad = Paso(Juego.Sensibilidad, d, 0.1f, 0.3f, 2.5f)),
            Opcion(pagOpciones, "Invertir eje vertical", 900, () => Juego.InvertirY ? "Sí" : "No", d => Juego.InvertirY = !Juego.InvertirY),
            Opcion(pagOpciones, "Pantalla completa", 900, () => Screen.fullScreenMode != FullScreenMode.Windowed ? "Sí" : "No",
                d => { bool c = Screen.fullScreenMode == FullScreenMode.Windowed; if (c) Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow); else Screen.SetResolution(1600, 900, FullScreenMode.Windowed); }),
            Opcion(pagOpciones, "Panel del Tren Maya", 900, () => Juego.MostrarTren ? "Visible" : "Oculto", d => Juego.MostrarTren = !Juego.MostrarTren),
            Boton(pagOpciones, "VOLVER", 900, () => { PlayerPrefs.Save(); Volver(); }) });
        // el valor de pantalla completa cambia un cuadro despues: refrescar todas las filas a menudo
        pagOpciones.gameObject.AddComponent<RefrescarOpciones>().filas = menuOpciones.ToArray();

        // confirmar
        pagConfirmar = Hoja("Confirmar");
        confirmarTexto = EstiloMaya.Letra(pagConfirmar, "Texto", "", EstiloMaya.Texto, 30, EstiloMaya.Piedra, TextAnchor.UpperLeft);
        EstiloMaya.Colocar(confirmarTexto.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -6), new Vector2(900, 90));
        menuConfirmar = Lista(pagConfirmar, new Vector2(40, -110), 68f, new[] {
            Boton(pagConfirmar, "SÍ", 420, () => alConfirmar?.Invoke()),
            Boton(pagConfirmar, "NO", 420, Volver) });

        foreach (var h in new[] { pagResumen, pagViaje, pagControles, pagOpciones, pagConfirmar }) h.gameObject.SetActive(false);
    }

    void ConstruirNavegacion(Transform n)
    {
        var fila = EstiloMaya.Colocar(EstiloMaya.Nodo("Fila", n), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-90, 72), new Vector2(620, 44));
        float x = 0f;
        void Par(string tecla, string que)
        {
            var t = Tecla(fila, tecla, new Vector2(x, 0), 38, 16); x += t.sizeDelta.x + 10f;
            var q = EstiloMaya.Letra(fila, "Que", que, EstiloMaya.Texto, 21, EstiloMaya.PiedraTenue);
            q.horizontalOverflow = HorizontalWrapMode.Overflow;
            EstiloMaya.Colocar(q.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(q.preferredWidth + 4f, 38)); x += q.preferredWidth + 34f;
        }
        Par("↑ ↓", "Elegir"); Par("← →", "Ajustar"); Par("ENTER", "Aceptar"); Par("ESC", "Volver");
        fila.sizeDelta = new Vector2(x, 44);
    }

    // =====================================================================
    // flujo: titulo, juego, pausa
    // =====================================================================
    void EntrarTitulo(bool primeraVez)
    {
        modo = Modo.Titulo; Juego.Bloqueado = true; Juego.Pausado = false;
        Time.timeScale = 1f; AudioListener.pause = false;
        Mostrar(gTitulo, true); Mostrar(gHud, false); Mostrar(gPausa, false); Mostrar(gNav, true);
        CerrarPagina();
        camara.pitch = 12f; camara.dist = 11f;
        SonidoUI.Musica(true);
        Enfocar(menuTitulo, menuTitulo[0]);
        StartCoroutine(Fundir(1f, 0f, primeraVez ? 1.4f : 0.6f));
    }

    /// <summary>Al pulsar COMENZAR: cinematica de la historia y despues el juego.</summary>
    void IniciarIntro(bool conTransicion) => IniciarIntro(conTransicion, null, false);

    Capitulo1.Paso? alTerminarCap; bool capNuevo;

    void IniciarIntro(bool conTransicion, Capitulo1.Paso? cap, bool nuevo)
    {
        alTerminarCap = cap; capNuevo = nuevo;
        if (cinematica == null) { TerminaIntro(); return; }
        modo = Modo.Intro; Juego.Bloqueado = true;
        Mostrar(gTitulo, false); Mostrar(gNav, false); Mostrar(gHud, false);
        CerrarPagina();
        EventSystem.current?.SetSelectedGameObject(null);
        StartCoroutine(IntroC(conTransicion));
    }

    IEnumerator IntroC(bool conTransicion)
    {
        if (conTransicion) yield return Fundir(0f, 1f, 0.6f);
        negro.color = Color.clear;
        cinematica.Iniciar(TerminaIntro);
    }

    void TerminaIntro()
    {
        enCapitulo = alTerminarCap.HasValue;
        EmpezarJuego(true);
        if (enCapitulo) { PrepararHudCapitulo(); capitulo.Empezar(alTerminarCap.Value, capNuevo); }
    }

    void IniciarCapituloGuardado()
    {
        modo = Modo.Intro; Juego.Bloqueado = true;
        Mostrar(gTitulo, false); Mostrar(gNav, false); Mostrar(gHud, false);
        CerrarPagina();
        EventSystem.current?.SetSelectedGameObject(null);
        if (Capitulo2.HayAvance) { StartCoroutine(Cap2C((Capitulo2.Paso)PlayerPrefs.GetInt(Capitulo2.PREF), false)); return; }
        alTerminarCap = (Capitulo1.Paso)Mathf.Min(PlayerPrefs.GetInt(Capitulo1.PREF), (int)Capitulo1.Paso.Chuy); capNuevo = false;
        StartCoroutine(ContinuarC());
    }

    IEnumerator ContinuarC()
    {
        yield return Fundir(0f, 1f, 0.6f);
        TerminaIntro();
        yield return Fundir(1f, 0f, 0.8f);
    }

    /// <summary>Desde el menu o el final del capitulo 1: viaja en tren a Boca del Cerro.</summary>
    public void IrACapitulo2() => IniciarCapitulo2(Capitulo2.Paso.Llegada, true);

    void IniciarCapitulo2(Capitulo2.Paso p, bool nuevo)
    {
        modo = Modo.Intro; Juego.Bloqueado = true;
        Mostrar(gTitulo, false); Mostrar(gNav, false); Mostrar(gHud, false);
        CerrarPagina();
        EventSystem.current?.SetSelectedGameObject(null);
        StartCoroutine(Cap2C(p, nuevo));
    }

    IEnumerator Cap2C(Capitulo2.Paso p, bool nuevo)
    {
        yield return Fundir(0f, 1f, 0.8f);
        if (modo != Modo.Juego) { enCapitulo = true; EmpezarJuego(true); }
        enCapitulo = true; PrepararHudCapitulo();
        capitulo2.Empezar(p, nuevo);
        yield return Fundir(1f, 0f, 1.0f);
    }

    /// <summary>Prueba automatica: arranca el capitulo 2 sin pasar por el titulo.</summary>
    public void EmpezarCapitulo2(Capitulo2.Paso p, bool nuevo)
    {
        enCapitulo = true; EmpezarJuego(false); PrepararHudCapitulo(); capitulo2.Empezar(p, nuevo);
    }

    void PrepararHudCapitulo()
    {
        widgetMonedas.gameObject.SetActive(!enCapitulo); widgetTren.gameObject.SetActive(!enCapitulo);
    }

    /// <summary>Al terminar el capitulo: sigue la exploracion libre con monedas y tren.</summary>
    public void SeguirLibre() { enCapitulo = false; PrepararHudCapitulo(); }

    /// <summary>Prueba automatica: arranca el capitulo sin pasar por el titulo.</summary>
    public void EmpezarCapitulo(Capitulo1.Paso p, bool nuevo)
    {
        enCapitulo = true; EmpezarJuego(false); PrepararHudCapitulo(); capitulo.Empezar(p, nuevo);
    }

    void EmpezarJuego(bool conTransicion)
    {
        modo = Modo.Juego; Juego.Bloqueado = false; Juego.Pausado = false;
        Mostrar(gTitulo, false); Mostrar(gPausa, false); Mostrar(gNav, false); Mostrar(gHud, true);
        CerrarPagina();
        EventSystem.current?.SetSelectedGameObject(null);
        SonidoUI.Musica(false);
        camara.pitch = 20f; camara.dist = 7.5f;
        if (!conTransicion) { negro.color = Color.clear; return; }
        tiempoEsc = 0f;
        zona = ""; zonaCandidata = ""; zonaMostrada.Clear();
        if (!enCapitulo) Anunciar("SELVA DE PALENQUE", "Chiapas, México  ·  Busca las monedas de oro", false);
        zona = Zona(); zonaMostrada[zona] = Time.unscaledTime;
    }

    void Pausar()
    {
        modo = Modo.Pausa; Juego.Bloqueado = true; Juego.Pausado = true;
        Time.timeScale = 0f; AudioListener.pause = true;
        Mostrar(gPausa, true); Mostrar(gNav, true); Mostrar(gHud, false);
        SonidoUI.Pausa(); SonidoUI.Musica(true);
        ActualizarResumen();
        MostrarPagina(pagResumen, "RESUMEN DEL VIAJE");
        Enfocar(menuPausa, menuPausa[0]);
    }

    void Continuar()
    {
        modo = Modo.Juego; Juego.Bloqueado = false; Juego.Pausado = false;
        Time.timeScale = 1f; AudioListener.pause = false;
        Mostrar(gPausa, false); Mostrar(gNav, false); Mostrar(gHud, true);
        CerrarPagina();
        SonidoUI.Musica(false);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    void Viajar(Vector3 destino, float yaw, float pitch) => StartCoroutine(ViajarC(destino, yaw, pitch));

    IEnumerator ViajarC(Vector3 destino, float yaw, float pitch)
    {
        Mostrar(gPausa, false); Mostrar(gNav, false); Mostrar(gPagina, false);
        EventSystem.current?.SetSelectedGameObject(null);
        yield return Fundir(0f, 1f, 0.35f);
        Continuar();
        jugador.Teletransportar(destino, yaw);
        camara.Colocar(yaw, pitch, 7.5f);
        zonaCandidata = ""; zona = Zona(); zonaMostrada.Remove(zona);
        yield return null;
        var (t, s) = NombreZona(zona); Anunciar(t, s, false); zonaMostrada[zona] = Time.unscaledTime;
        yield return Fundir(1f, 0f, 0.6f);
    }

    public void IrAlMenu() => StartCoroutine(IrAlMenuC());

    IEnumerator IrAlMenuC()
    {
        Mostrar(gPagina, false); Mostrar(gNav, false);
        yield return Fundir(0f, 1f, 0.5f);
        Time.timeScale = 1f; AudioListener.pause = false; Juego.Pausado = false;
        SceneManager.LoadScene(0);   // vuelve a pasar por la pantalla de carga
    }

    void Salir() => StartCoroutine(SalirC());

    IEnumerator SalirC()
    {
        Mostrar(gPagina, false); Mostrar(gNav, false);
        yield return Fundir(0f, 1f, 0.5f);
        PlayerPrefs.Save();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    IEnumerator Fundir(float de, float a, float dur)
    {
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime) { negro.color = new Color(0, 0, 0, Mathf.Lerp(de, a, Mathf.SmoothStep(0, 1, t / dur))); yield return null; }
        negro.color = new Color(0, 0, 0, a);
    }

    // ---------------- paginas ----------------
    void MostrarPagina(RectTransform hoja, string titulo)
    {
        foreach (var h in new[] { pagResumen, pagViaje, pagControles, pagOpciones, pagConfirmar }) h.gameObject.SetActive(h == hoja);
        pagTitulo.text = EstiloMaya.Espaciar(titulo);
        Mostrar(gPagina, true);
        if (gPagina.alpha > 0.5f) gPagina.alpha = 0.5f;   // pequeño destello al cambiar
    }

    void AbrirPagina(RectTransform hoja, string titulo, BotonMaya origen)
    {
        origenPagina = origen;
        MostrarPagina(hoja, titulo);
        if (hoja == pagViaje) Enfocar(menuViaje, menuViaje[0]);
        else if (hoja == pagControles) Enfocar(new List<BotonMaya> { volverControles }, volverControles);
        else if (hoja == pagOpciones) Enfocar(menuOpciones, menuOpciones[0]);
    }

    void Confirmar(string pregunta, string detalle, Action si, BotonMaya origen)
    {
        alConfirmar = si;
        confirmarTexto.text = $"{pregunta}\n<size=24><color=#F1E6CC9E>{detalle}</color></size>";
        AbrirPagina(pagConfirmar, "CONFIRMAR", origen);
        Enfocar(menuConfirmar, menuConfirmar[1]);
    }

    void CerrarPagina()
    {
        Mostrar(gPagina, false);
        origenPagina = null;
    }

    bool HayPaginaAbierta => origenPagina != null;

    void Volver()
    {
        SonidoUI.Volver();
        var o = origenPagina;
        if (modo == Modo.Pausa) { MostrarPagina(pagResumen, "RESUMEN DEL VIAJE"); origenPagina = null; Enfocar(menuPausa, o ?? menuPausa[0]); }
        else { CerrarPagina(); Enfocar(menuTitulo, o ?? menuTitulo[0]); }
    }

    void Enfocar(List<BotonMaya> menu, BotonMaya b)
    {
        menuEnFoco = menu;
        BotonMaya.SilenciarSiguiente = true;
        EventSystem.current?.SetSelectedGameObject(null);
        EventSystem.current?.SetSelectedGameObject(b.gameObject);
        BotonMaya.SilenciarSiguiente = false;
    }

    void ActualizarResumen()
    {
        int min = (int)(tiempoJuego / 60f), seg = (int)tiempoJuego % 60;
        var (zt, _) = NombreZona(Zona());
        string trenTxt = tren ? tren.Resumen(out string dd) + "  ·  " + dd : "—";
        resumenTexto.text =
            $"<b>{Moneda.Tomadas}</b> de {Moneda.Total}{(completa ? "   <color=#7FE0B8>¡completa!</color>" : "")}\n" +
            $"{min:00}:{seg:00}\n{Titular(zt)}\n{trenTxt}";
        var d = PantallaCarga.Dato(UnityEngine.Random.Range(0, 1000));
        resumenDato.text = d;
    }

    static string Titular(string s)
    {
        var p = s.ToLowerInvariant().Split(' ');
        for (int i = 0; i < p.Length; i++)
            if (p[i].Length > 0 && (i == 0 || (p[i] != "de" && p[i] != "del" && p[i] != "la" && p[i] != "las" && p[i] != "el")))
                p[i] = char.ToUpperInvariant(p[i][0]) + p[i].Substring(1);
        return string.Join(" ", p);
    }

    // =====================================================================
    // lugares
    // =====================================================================
    string Zona()
    {
        if (jugador == null) return "selva";
        var p = jugador.transform.position;
        if (jugador.EnTren) return "tren";
        if (p.x < -46f) return "estacion";
        if (p.z < -38f && p.x > 32f) return "cascada";
        if (new Vector2(p.x - 0f, p.z + 22f).magnitude < 19f) return "inscripciones";
        if (new Vector2(p.x + 40f, p.z + 6f).magnitude < 12f) return "cruz";
        if (new Vector2(p.x - 40f, p.z + 12f).magnitude < 11f) return "sol";
        if (Mathf.Abs(p.x - 28f) < 14f && Mathf.Abs(p.z - 20f) < 10f) return "palacio";
        if (p.x > Geo.RiverX(p.z) - 9f) return "rio";
        if (new Vector2(p.x, p.z - 6f).magnitude < 13f) return "plaza";
        return "selva";
    }

    static (string, string) NombreZona(string z) => z switch
    {
        "tren" => ("A BORDO DEL TREN MAYA", "Recorriendo la selva de Chiapas"),
        "estacion" => ("ESTACIÓN PALENQUE", "Tren Maya  ·  Andén 1"),
        "cascada" => ("CASCADA DE LAKAMHA'", "«Lugar de las grandes aguas»"),
        "inscripciones" => ("TEMPLO DE LAS INSCRIPCIONES", "Morada eterna de K'inich Janaab' Pakal"),
        "cruz" => ("TEMPLO DE LA CRUZ", "Grupo de las Cruces"),
        "sol" => ("TEMPLO DEL SOL", "Grupo de las Cruces"),
        "palacio" => ("EL PALACIO", "Corazón de la antigua Lakamha'"),
        "rio" => ("RÍO OTOLUM", "Las aguas que cruzan la ciudad"),
        "plaza" => ("GRAN PLAZA", "Centro ceremonial de Palenque"),
        _ => ("SELVA DE PALENQUE", "Chiapas, México"),
    };

    void Anunciar(string titulo, string sub, bool logro)
    {
        banners.Enqueue((titulo, sub, logro));
        if (!bannerActivo) StartCoroutine(Banner());
    }

    IEnumerator Banner()
    {
        bannerActivo = true;
        while (banners.Count > 0)
        {
            var (t, s, logro) = banners.Dequeue();
            bannerTitulo.text = EstiloMaya.Espaciar(t);
            bannerTitulo.color = logro ? EstiloMaya.JadeClaro : EstiloMaya.OroClaro;
            bannerSub.text = s;
            if (logro) SonidoUI.Logro();
            float dur = logro ? 5f : 3.6f;
            for (float x = 0f; x < dur; x += Time.unscaledDeltaTime)
            {
                if (modo == Modo.Pausa) { gBanner.alpha = 0f; yield return null; x -= Time.unscaledDeltaTime; continue; }
                float entrada = Mathf.Clamp01(x / 0.7f), salida = Mathf.Clamp01((dur - x) / 0.9f);
                gBanner.alpha = Mathf.Min(entrada, salida);
                float ancho = Mathf.Lerp(80f, 620f, Mathf.SmoothStep(0, 1, Mathf.Clamp01(x / 0.9f)));
                bannerGrecaA.sizeDelta = bannerGrecaB.sizeDelta = new Vector2(ancho, 14f);
                bannerTitulo.rectTransform.anchoredPosition = new Vector2(0, -30 + (1f - Mathf.SmoothStep(0, 1, entrada)) * 14f);
                yield return null;
            }
            gBanner.alpha = 0f;
            yield return new WaitForSecondsRealtime(0.3f);
        }
        bannerActivo = false;
    }

    // =====================================================================
    // cada cuadro
    // =====================================================================
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        foreach (var kv in objetivo) kv.Key.alpha = Mathf.MoveTowards(kv.Key.alpha, kv.Value, dt * 4f);
        // en el titulo, el logotipo deja su lugar al panel de la pagina abierta
        gLogo.alpha = Mathf.MoveTowards(gLogo.alpha, modo == Modo.Titulo && HayPaginaAbierta ? 0f : 1f, dt * 5f);

        switch (modo)
        {
            case Modo.Titulo:
                camara.yaw += dt * 7f;
                if (Input.GetKeyDown(KeyCode.Escape) && HayPaginaAbierta) Volver();
                break;
            case Modo.Intro:
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                    || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) cinematica.Saltar();
                break;
            case Modo.Juego:
                if (Juego.EnPrueba) break;
                if (CapOcupado) { tiempoJuego += Time.deltaTime; break; }
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) { Pausar(); break; }
                tiempoJuego += Time.deltaTime;
                break;
            case Modo.Pausa:
                if (Input.GetKeyDown(KeyCode.Escape)) { if (HayPaginaAbierta) Volver(); else { SonidoUI.Volver(); Continuar(); } }
                break;
        }

        // si se pierde la seleccion (clic en el vacio), volver a elegir la ultima opcion
        if (modo != Modo.Juego && modo != Modo.Intro && menuEnFoco != null && EventSystem.current != null)
        {
            var sel = EventSystem.current.currentSelectedGameObject;
            if (sel == null || !sel.activeInHierarchy)
            {
                if (Input.GetAxisRaw("Vertical") != 0f || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Tab))
                    Enfocar(menuEnFoco, menuEnFoco[0]);
            }
        }

        ActualizarHUD(dt);
    }

    void ActualizarHUD(float dt)
    {
        // monedas
        if (Moneda.Tomadas != monedasVistas)
        {
            if (monedasVistas >= 0 && Moneda.Tomadas > monedasVistas) { tiempoMas = 1f; iconoMoneda.localScale = Vector3.one * 1.35f; }
            monedasVistas = Moneda.Tomadas;
            monedas.text = Moneda.Tomadas.ToString();
            if (!completa && Moneda.Total > 0 && Moneda.Tomadas >= Moneda.Total && modo == Modo.Juego)
            {
                completa = true;
                Anunciar("¡SELVA COMPLETA!", $"Reuniste las {Moneda.Total} monedas de oro de Palenque", true);
            }
        }
        monedas.rectTransform.sizeDelta = new Vector2(monedas.preferredWidth + 4f, 60f);
        monedasTotal.rectTransform.anchoredPosition = new Vector2(110f + monedas.preferredWidth + 10f, 16f);
        monedasTotal.text = "/ " + Moneda.Total;
        iconoMoneda.localScale = Vector3.Lerp(iconoMoneda.localScale, Vector3.one, 1f - Mathf.Exp(-dt * 8f));
        iconoMoneda.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.unscaledTime * 1.3f) * 25f, 0);
        tiempoMas = Mathf.Max(0f, tiempoMas - dt * 1.2f);
        gMas.alpha = tiempoMas; mas.rectTransform.anchoredPosition = new Vector2(14, (1f - tiempoMas) * 28f);

        // Tren Maya
        gTrenW.alpha = Mathf.MoveTowards(gTrenW.alpha, Juego.MostrarTren ? 1f : 0f, dt * 4f);
        if (tren)
        {
            string s = tren.Resumen(out string d);
            trenEstado.text = s; trenDetalle.text = d;
            Color col = tren.EstadoActual == "anden" ? EstiloMaya.JadeClaro : tren.EstadoActual == "cerrando" ? EstiloMaya.Cinabrio : EstiloMaya.AzulMaya;
            float parpadeo = tren.EstadoActual == "cerrando" ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f) : 1f;
            puntoTren.color = EstiloMaya.A(col, parpadeo);
            puntoTren.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 40f);
            float f = tren.EstadoActual == "anden" ? Mathf.Clamp01(tren.Restante / tren.espera) : tren.EstadoActual == "cerrando" ? 1f - tren.Puertas : tren.Avance;
            rellenoTren.anchorMax = new Vector2(Mathf.Lerp(rellenoTren.anchorMax.x, f, 1f - Mathf.Exp(-dt * 10f)), 1f);
            rellenoTren.GetComponent<Image>().color = col;
        }

        if (modo != Modo.Juego) { gAviso.alpha = 0f; return; }

        // aviso de nado y recordatorio de Esc
        gAviso.alpha = Mathf.MoveTowards(gAviso.alpha, jugador.Nadando ? 1f : 0f, dt * 3f);
        tiempoEsc += dt;
        gEsc.alpha = tiempoEsc < 1f ? tiempoEsc : tiempoEsc < 12f ? 1f : Mathf.Max(0f, 1f - (tiempoEsc - 12f));

        // nombre del lugar al entrar
        string z = Zona();
        if (z != zonaCandidata) { zonaCandidata = z; zonaDesde = Time.unscaledTime; }
        if (z != zona && Time.unscaledTime - zonaDesde > 0.8f)
        {
            zona = z;
            if (!zonaMostrada.TryGetValue(z, out float cuando) || Time.unscaledTime - cuando > 45f)
            {
                zonaMostrada[z] = Time.unscaledTime;
                var (t, s) = NombreZona(z);
                if (banners.Count < 2 && !CapOcupado && jugador.transform.position.x < 1000f) Anunciar(t, s, false);
            }
        }
    }

    void OnApplicationFocus(bool foco)
    {
        if (!foco && modo == Modo.Juego && !Juego.EnPrueba && !CapOcupado) Pausar();
    }

    void OnDestroy()
    {
        Juego.Bloqueado = false; Juego.Pausado = false;
    }

    // ---------------- pruebas automaticas (Guion) ----------------
    /// <summary>Abre una pantalla para fotografiarla: titulo, juego, pausa, controles, opciones, viaje, lugar.</summary>
    public void Abrir(string que)
    {
        switch (que)
        {
            case "titulo": EntrarTitulo(false); negro.color = Color.clear; StopAllCoroutines(); bannerActivo = false; break;
            case "juego": EmpezarJuego(false); Time.timeScale = 1f; AudioListener.pause = false; break;
            case "continuar": Continuar(); break;
            case "titulo_controles": AbrirPagina(pagControles, "CONTROLES", menuTitulo[indiceControlesTitulo]); break;
            case "pausa": Pausar(); break;
            case "controles": if (modo != Modo.Pausa) Pausar(); AbrirPagina(pagControles, "CONTROLES", menuPausa[2]); break;
            case "opciones": if (modo != Modo.Pausa) Pausar(); AbrirPagina(pagOpciones, "OPCIONES", menuPausa[3]); break;
            case "viaje": if (modo != Modo.Pausa) Pausar(); AbrirPagina(pagViaje, "VIAJE RÁPIDO", menuPausa[1]); break;
            case "intro": IniciarIntro(false); break;
            case "lugar": { var (t, s) = NombreZona(Zona()); Anunciar(t, s, false); break; }
        }
        foreach (var kv in objetivo) kv.Key.alpha = kv.Value;
    }
}

/// <summary>Gira un elemento de la interfaz (aunque el juego este en pausa).</summary>
public class Girar : MonoBehaviour
{
    public float velocidad = 30f;
    void Update() => transform.Rotate(0f, 0f, velocidad * Time.unscaledDeltaTime);
}

/// <summary>Mantiene al dia los valores mostrados en las filas de opciones.</summary>
public class RefrescarOpciones : MonoBehaviour
{
    public BotonMaya[] filas;
    float t;
    void Update()
    {
        t -= Time.unscaledDeltaTime;
        if (t > 0f) return;
        t = 0.25f;
        foreach (var f in filas) f.Refrescar();
    }
}
