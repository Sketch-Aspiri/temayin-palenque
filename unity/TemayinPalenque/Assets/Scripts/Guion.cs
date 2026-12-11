using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Pruebas automaticas: con "-guion archivo.txt" el juego ejecuta las ordenes del archivo
/// (mover, saltar, teletransportar, esperar, fotos, registro) y escribe el resultado en "-salida carpeta".
/// Sin ese argumento no hace nada.
/// </summary>
public class Guion : MonoBehaviour
{
    public TemayinControl jugador;
    public CamaraJugador camara;
    public Tren tren;
    string salida;
    readonly StringBuilder log = new StringBuilder();
    static readonly CultureInfo CI = CultureInfo.InvariantCulture;

    void Start()
    {
        string archivo = Arg("-guion");
        if (archivo == null) { enabled = false; return; }
        salida = Arg("-salida") ?? Path.GetDirectoryName(archivo);
        Directory.CreateDirectory(salida);
        StartCoroutine(Correr(File.ReadAllLines(archivo)));
    }

    static string Arg(string nombre)
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == nombre) return a[i + 1];
        return null;
    }

    static float F(string s) => float.Parse(s, CI);

    void Registrar(string etiqueta)
    {
        var p = jugador.transform.position;
        log.AppendLine(string.Format(CI,
            "{{\"tag\":\"{0}\",\"x\":{1:F2},\"y\":{2:F2},\"z\":{3:F2},\"anim\":\"{4}\",\"nado\":{5},\"suelo\":{6},\"tren\":{7},\"estadoTren\":\"{8}\",\"trenZ\":{9:F1},\"puertas\":{10:F2},\"monedas\":{11},\"fps\":{12:F0} }}",
            etiqueta, p.x, p.y, p.z, jugador.Estado, jugador.Nadando ? "true" : "false", jugador.EnSuelo ? "true" : "false",
            jugador.EnTren ? "true" : "false", tren ? tren.EstadoActual : "-", tren ? tren.transform.position.z : 0f, tren ? tren.Puertas : 0f,
            Moneda.Tomadas, 1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)));
        File.WriteAllText(Path.Combine(salida, "resultado.jsonl"), log.ToString());
    }

    IEnumerator Correr(string[] lineas)
    {
        yield return new WaitForSeconds(1.0f);
        Entrada.Forzado = true;
        foreach (var raw in lineas)
        {
            var l = raw.Trim();
            if (l.Length == 0 || l.StartsWith("#")) continue;
            var a = l.Split(' ');
            switch (a[0])
            {
                case "espera": yield return new WaitForSecondsRealtime(F(a[1])); break;
                case "tp": jugador.Teletransportar(new Vector3(F(a[1]), F(a[2]), F(a[3])), a.Length > 4 ? F(a[4]) : 0f); yield return null; break;
                case "cam": camara.Colocar(F(a[1]), F(a[2]), F(a[3])); break;
                case "mover":
                    Entrada.Mov = new Vector2(F(a[1]), F(a[2]));
                    yield return new WaitForSeconds(F(a[3]));
                    Entrada.Mov = Vector2.zero; break;
                case "correr": Entrada.Correr = a[1] == "1"; break;
                case "salta": Entrada.ForzarSalto(); yield return null; break;
                case "forzar": jugador.Forzar(a[1] == "-" ? null : a[1]); break;
                case "tren_anden":
                    if (tren) { tren.SendMessage("Reiniciar", SendMessageOptions.DontRequireReceiver); }
                    break;
                case "esperar_tren":
                    {
                        float lim = Time.time + F(a[2]);
                        while (tren && tren.EstadoActual != a[1] && Time.time < lim) yield return null;
                        break;
                    }
                case "foto":
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(salida, a[1] + ".png"));
                    yield return null; yield return null;
                    break;
                case "ui":
                    {
                        var ui = FindAnyObjectByType<Interfaz>();
                        if (ui) ui.Abrir(a[1]);
                        yield return null;
                        break;
                    }
                case "intro":       // intro <segundo> | intro saltar
                    {
                        var c = FindAnyObjectByType<Cinematica>();
                        if (c) { if (a[1] == "saltar") c.Saltar(); else c.Ir(F(a[1])); }
                        yield return null; yield return null;
                        break;
                    }
                case "cap": { var c = FindAnyObjectByType<Capitulo1>(); if (c) c.Prueba(a); yield return null; break; }
                case "cap2": { var c = FindAnyObjectByType<Capitulo2>(); if (c) c.Prueba(a); yield return null; break; }
                case "cap2estado": { var c = FindAnyObjectByType<Capitulo2>(); if (c) { var ln = c.Estado; log.AppendLine("{\"cap\":\"" + a[1] + "\",\"estado\":\"" + ln + "\"}"); File.WriteAllText(Path.Combine(salida, "resultado.jsonl"), log.ToString()); } break; }
                case "capestado": { var c = FindAnyObjectByType<Capitulo1>(); if (c) { var ln = c.Estado; log.AppendLine("{\"cap\":\"" + a[1] + "\",\"estado\":\"" + ln + "\"}"); File.WriteAllText(Path.Combine(salida, "resultado.jsonl"), log.ToString()); } break; }
                case "log": Registrar(a[1]); break;
                case "salir":
                    Registrar("fin");
                    yield return new WaitForSecondsRealtime(0.5f);
                    Application.Quit(); yield break;
            }
        }
    }
}
