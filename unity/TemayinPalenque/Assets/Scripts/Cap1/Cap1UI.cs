using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Una linea de dialogo o plano de cinematica.</summary>
public class Toma
{
    public string quien = "", texto = "";
    public Transform habla;          // personaje que habla (gesticula y recibe la camara)
    public Vector3? camDesde, camHasta, miraA;
    public Action entra;             // lo que ocurre al empezar la toma
}

/// <summary>Pantallas del capitulo 1: marcador, objetivo, dialogos, tarjetas, preguntas, codice y final.</summary>
public class Cap1UI : MonoBehaviour
{
    RectTransform raiz;
    CanvasGroup gHud, gAviso, gCanto, gDialogo, gTarjeta, gPregunta, gCodice, gFranjas, gNota;
    Text objetivo, cocuyosT, saludT, avisoT, cantoT, quien, texto, ayudaDialogo, tarjetaSobre, tarjetaTitulo, tarjetaTexto, tarjetaAyuda,
         preguntaT, preguntaNota, codiceLista, codiceTitulo, codiceTexto, notaT;
    readonly List<Image> semillas = new();
    RectTransform saludBarra, flecha, franjaArriba, franjaAbajo;
    readonly List<(RectTransform rt, Image fondo, Text letra)> opciones = new();
    float notaHasta;
    Text titCap;
    public void Cabecera(string s) { if (titCap) titCap.text = s; }

    public int OpcionElegida { get; set; }

    void Awake()
    {
        raiz = EstiloMaya.Nodo("Capitulo 1", transform);
        var cv = raiz.gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 8;
        var cs = raiz.gameObject.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        raiz.gameObject.AddComponent<GraphicRaycaster>();
        Marcador(); Dialogo(); Tarjeta(); Pregunta(); Codice();
        foreach (var g in new[] { gHud, gAviso, gCanto, gDialogo, gTarjeta, gPregunta, gCodice, gFranjas, gNota }) Ver(g, false);
    }

    CanvasGroup Grupo(string n)
    {
        var rt = EstiloMaya.Llenar(EstiloMaya.Nodo(n, raiz));
        return rt.gameObject.AddComponent<CanvasGroup>();
    }

    static void Ver(CanvasGroup g, bool si)
    {
        g.alpha = si ? 1f : 0f; g.blocksRaycasts = si; g.interactable = si;
    }

    static RectTransform Caja(Transform padre, string n, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam, bool panel = true)
    {
        var rt = EstiloMaya.Colocar(EstiloMaya.Nodo(n, padre), ancla, pivote, pos, tam);
        if (panel) EstiloMaya.Llenar(EstiloMaya.Imagen(rt, "Panel", EstiloMaya.Panel, Color.white).rectTransform);
        return rt;
    }

    static Text Linea(Transform padre, string n, Vector2 pos, Vector2 tam, Font f, int cuerpo, Color c, TextAnchor ancla = TextAnchor.UpperLeft)
    {
        var t = EstiloMaya.Letra(padre, n, "", f, cuerpo, c, ancla);
        EstiloMaya.Colocar(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), pos, tam);
        return t;
    }

    void Marcador()
    {
        gHud = Grupo("Marcador");
        var p = Caja(gHud.transform, "Objetivo", new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -40), new Vector2(560, 214));
        var tit = Linea(p, "Capitulo", new Vector2(26, -14), new Vector2(520, 28), EstiloMaya.Titulo, 19, EstiloMaya.Oro);
        titCap = tit; tit.text = "CAPÍTULO 1  ·  LA NOCHE SIN ESTRELLAS";
        objetivo = Linea(p, "Objetivo", new Vector2(26, -46), new Vector2(510, 70), EstiloMaya.Texto, 26, EstiloMaya.Piedra);
        var s = Linea(p, "Semillas", new Vector2(26, -126), new Vector2(120, 30), EstiloMaya.Interfaz, 17, EstiloMaya.PiedraTenue, TextAnchor.MiddleLeft);
        s.text = "SEMILLAS";
        for (int i = 0; i < 6; i++)
        {
            var im = EstiloMaya.Imagen(p, "Semilla", EstiloMaya.Rombo, EstiloMaya.JadeClaro);
            EstiloMaya.Colocar(im.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(148 + i * 32, -141), new Vector2(24, 24));
            semillas.Add(im);
        }
        cocuyosT = Linea(p, "Cocuyos", new Vector2(356, -126), new Vector2(200, 30), EstiloMaya.Interfaz, 19, EstiloMaya.OroClaro, TextAnchor.MiddleLeft);
        saludT = Linea(p, "Salud", new Vector2(26, -164), new Vector2(240, 28), EstiloMaya.Interfaz, 17, EstiloMaya.PiedraTenue, TextAnchor.MiddleLeft);
        var barra = EstiloMaya.Colocar(EstiloMaya.Nodo("Barra", p), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(270, -178), new Vector2(260, 8));
        EstiloMaya.Llenar(EstiloMaya.Imagen(barra, "Fondo", null, EstiloMaya.A(EstiloMaya.Piedra, 0.15f)).rectTransform);
        saludBarra = EstiloMaya.Imagen(barra, "Relleno", null, EstiloMaya.JadeClaro).rectTransform;
        saludBarra.anchorMin = Vector2.zero; saludBarra.anchorMax = new Vector2(0.1f, 1); saludBarra.offsetMin = saludBarra.offsetMax = Vector2.zero;

        gNota = Grupo("Nota");
        var nota = Caja(gNota.transform, "Nota", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(900, 64));
        notaT = EstiloMaya.Letra(nota, "Texto", "", EstiloMaya.Texto, 27, EstiloMaya.OroClaro, TextAnchor.MiddleCenter);
        EstiloMaya.Llenar(notaT.rectTransform);

        gAviso = Grupo("Aviso");
        var av = Caja(gAviso.transform, "Aviso", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(560, 60));
        avisoT = EstiloMaya.Letra(av, "Texto", "", EstiloMaya.Texto, 27, EstiloMaya.Piedra, TextAnchor.MiddleCenter);
        EstiloMaya.Llenar(avisoT.rectTransform);

        gCanto = Grupo("Canto");
        var c = Caja(gCanto.transform, "Canto", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(440, 84));
        var im2 = EstiloMaya.Imagen(c, "Flecha", EstiloMaya.Rombo, EstiloMaya.OroClaro);
        flecha = EstiloMaya.Colocar(im2.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(58, 0), new Vector2(22, 56));
        cantoT = EstiloMaya.Letra(c, "Texto", "", EstiloMaya.Texto, 26, EstiloMaya.Piedra);
        EstiloMaya.Colocar(cantoT.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, 0), new Vector2(320, 70));
    }

    void Dialogo()
    {
        gFranjas = Grupo("Franjas");
        RectTransform Franja(float y)
        {
            var rt = EstiloMaya.Imagen(gFranjas.transform, "Franja", null, Color.black).rectTransform;
            rt.anchorMin = new Vector2(0, y); rt.anchorMax = new Vector2(1, y); rt.pivot = new Vector2(0.5f, y);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(0, 90);
            return rt;
        }
        franjaArriba = Franja(1f); franjaAbajo = Franja(0f);
        gDialogo = Grupo("Dialogo");
        var d = Caja(gDialogo.transform, "Caja", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(1380, 176));
        quien = Linea(d, "Quien", new Vector2(40, -14), new Vector2(900, 34), EstiloMaya.Titulo, 23, EstiloMaya.Oro);
        texto = Linea(d, "Texto", new Vector2(40, -52), new Vector2(1300, 100), EstiloMaya.Texto, 31, EstiloMaya.Piedra);
        ayudaDialogo = Linea(d, "Ayuda", new Vector2(740, -146), new Vector2(610, 24), EstiloMaya.Interfaz, 15, EstiloMaya.PiedraTenue, TextAnchor.MiddleRight);
        ayudaDialogo.text = "ESPACIO / CLIC  seguir      ESC  saltar la escena";
    }

    void Tarjeta()
    {
        gTarjeta = Grupo("Tarjeta");
        EstiloMaya.Llenar(EstiloMaya.Imagen(gTarjeta.transform, "Velo", null, new Color(0.01f, 0.05f, 0.04f, 0.82f)).rectTransform);
        var c = Caja(gTarjeta.transform, "Caja", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 600));
        Text Centro(string n, float y, float alto, Font f, int cuerpo, Color col)
        {
            var t = EstiloMaya.Letra(c, n, "", f, cuerpo, col, TextAnchor.MiddleCenter);
            EstiloMaya.Colocar(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1080, alto));
            return t;
        }
        tarjetaSobre = Centro("Sobre", -40, 40, EstiloMaya.Titulo, 24, EstiloMaya.JadeClaro);
        tarjetaTitulo = Centro("Titulo", -92, 90, EstiloMaya.Titulo, 54, EstiloMaya.OroClaro);
        var g = EstiloMaya.BandaGreca(c, "Greca", EstiloMaya.A(EstiloMaya.Oro, 0.85f), 16f);
        EstiloMaya.Colocar(g.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(620, 16));
        tarjetaTexto = Centro("Texto", -230, 280, EstiloMaya.Texto, 31, EstiloMaya.Piedra);
        tarjetaAyuda = Centro("Ayuda", -540, 34, EstiloMaya.Interfaz, 19, EstiloMaya.PiedraTenue);
    }

    void Pregunta()
    {
        gPregunta = Grupo("Pregunta");
        EstiloMaya.Llenar(EstiloMaya.Imagen(gPregunta.transform, "Velo", null, new Color(0.01f, 0.05f, 0.04f, 0.6f)).rectTransform);
        var c = Caja(gPregunta.transform, "Caja", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 620));
        var s = Linea(c, "Sobre", new Vector2(60, -34), new Vector2(980, 34), EstiloMaya.Titulo, 22, EstiloMaya.JadeClaro);
        s.text = "PREGUNTA DEL SABIO";
        preguntaT = Linea(c, "Pregunta", new Vector2(60, -84), new Vector2(980, 110), EstiloMaya.Texto, 34, EstiloMaya.Piedra);
        for (int i = 0; i < 3; i++)
        {
            int n = i;
            var rt = EstiloMaya.Colocar(EstiloMaya.Nodo("Opcion", c), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -214 - i * 96), new Vector2(980, 80));
            var fondo = EstiloMaya.Imagen(rt, "Fondo", EstiloMaya.Liso, EstiloMaya.A(EstiloMaya.Jade, 0.35f));
            EstiloMaya.Llenar(fondo.rectTransform); fondo.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = fondo; b.transition = Selectable.Transition.None;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => OpcionElegida = n + 1);
            var l = EstiloMaya.Letra(rt, "Texto", "", EstiloMaya.Texto, 29, EstiloMaya.Piedra);
            EstiloMaya.Llenar(l.rectTransform); l.rectTransform.offsetMin = new Vector2(30, 0);
            opciones.Add((rt, fondo, l));
        }
        preguntaNota = Linea(c, "Nota", new Vector2(60, -510), new Vector2(980, 90), EstiloMaya.Texto, 25, EstiloMaya.OroClaro);
    }

    void Codice()
    {
        gCodice = Grupo("Codice");
        EstiloMaya.Llenar(EstiloMaya.Imagen(gCodice.transform, "Velo", null, new Color(0.01f, 0.05f, 0.04f, 0.86f)).rectTransform);
        var c = Caja(gCodice.transform, "Caja", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 800));
        var s = Linea(c, "Sobre", new Vector2(60, -40), new Vector2(900, 50), EstiloMaya.Titulo, 38, EstiloMaya.Oro);
        s.text = "CÓDICE DE TEMAYIN";
        codiceLista = Linea(c, "Lista", new Vector2(60, -130), new Vector2(420, 600), EstiloMaya.Texto, 28, EstiloMaya.Piedra);
        codiceLista.lineSpacing = 1.2f;
        codiceTitulo = Linea(c, "Titulo", new Vector2(540, -130), new Vector2(900, 60), EstiloMaya.Titulo, 34, EstiloMaya.OroClaro);
        codiceTexto = Linea(c, "Texto", new Vector2(540, -210), new Vector2(900, 480), EstiloMaya.Texto, 32, EstiloMaya.Piedra);
        var ay = Linea(c, "Ayuda", new Vector2(60, -748), new Vector2(1380, 30), EstiloMaya.Interfaz, 18, EstiloMaya.PiedraTenue, TextAnchor.MiddleRight);
        ay.text = "↑ ↓  pasar fichas      J / ESC  cerrar";
    }

    // ---------------- lo que usa el capitulo ----------------
    public void Marcar(bool visible, string obj, int vidas, int maxVidas, int cocuyos, bool frasco, float salud)
    {
        Ver(gHud, visible);
        objetivo.text = obj;
        for (int i = 0; i < semillas.Count; i++)
        {
            semillas[i].enabled = i < maxVidas;
            semillas[i].color = i < vidas ? EstiloMaya.JadeClaro : EstiloMaya.A(EstiloMaya.Piedra, 0.18f);
        }
        cocuyosT.text = frasco ? $"COCUYOS  {cocuyos}/5" : "";
        saludT.text = $"SALUD DEL MAYAB  {Mathf.RoundToInt(salud * 100)} %";
        saludBarra.anchorMax = new Vector2(Mathf.Clamp01(salud), 1);
    }

    public void Aviso(string s) { Ver(gAviso, s != null); if (s != null) avisoT.text = s; }

    public void Nota(string s, float segundos = 3.5f) { notaT.text = s; notaHasta = Time.time + segundos; }

    public void Canto(bool visible, float angulo = 0f, float metros = 0f, float pulso = 0f)
    {
        Ver(gCanto, visible);
        if (!visible) return;
        flecha.localRotation = Quaternion.Euler(0, 0, -angulo);
        flecha.localScale = Vector3.one * (1f + pulso * 0.45f);
        cantoT.text = $"Canto de búho\n<size=20><color=#F1E6CC9E>a {Mathf.RoundToInt(metros)} m</color></size>";
    }

    public void Dialogo(Toma t, bool cine)
    {
        Ver(gDialogo, t != null);
        Ver(gFranjas, t != null && cine);
        if (t == null) return;
        quien.text = EstiloMaya.Espaciar(t.quien);
        quien.color = t.quien == "AH PUCH" ? EstiloMaya.Cinabrio : t.quien == "NICTÉ" ? EstiloMaya.JadeClaro : EstiloMaya.Oro;
        texto.text = t.texto;
    }

    public void Tarjeta(string sobre, string titulo, string cuerpo, string ayuda = "ESPACIO / ENTER  continuar")
    {
        Ver(gTarjeta, sobre != null);
        if (sobre == null) return;
        tarjetaSobre.text = sobre; tarjetaTitulo.text = titulo; tarjetaTexto.text = cuerpo; tarjetaAyuda.text = ayuda;
    }

    public void MostrarPregunta(string pregunta, string[] resp, int marcada, string nota)
    {
        Ver(gPregunta, pregunta != null);
        if (pregunta == null) return;
        preguntaT.text = pregunta; preguntaNota.text = nota;
        for (int i = 0; i < opciones.Count; i++)
        {
            opciones[i].letra.text = $"{i + 1}.   {resp[i]}";
            opciones[i].fondo.color = i == marcada ? EstiloMaya.A(EstiloMaya.Oro, 0.55f) : EstiloMaya.A(EstiloMaya.Jade, 0.35f);
        }
    }

    public void MostrarCodice(List<(string titulo, string texto)> fichas, int sel)
    {
        Ver(gCodice, fichas != null);
        if (fichas == null) return;
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < fichas.Count; i++) sb.AppendLine(i == sel ? $"<color=#F8DC92>◆ {fichas[i].titulo}</color>" : $"    {fichas[i].titulo}");
        codiceLista.text = fichas.Count == 0 ? "Aún no hay fichas." : sb.ToString();
        codiceTitulo.text = fichas.Count == 0 ? "" : fichas[sel].titulo;
        codiceTexto.text = fichas.Count == 0 ? "" : fichas[sel].texto;
    }

    void Update()
    {
        Ver(gNota, Time.time < notaHasta && gTarjeta.alpha < 0.5f && gDialogo.alpha < 0.5f);
        gNota.blocksRaycasts = false;
    }
}
