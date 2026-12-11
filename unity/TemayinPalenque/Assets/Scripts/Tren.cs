using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tren Maya: espera en el anden con las puertas abiertas, cierra, sale hacia el tunel norte,
/// reaparece por el tunel sur y vuelve a detenerse. Si vas dentro te lleva (lo hace TemayinControl con Delta).
/// </summary>
[DefaultExecutionOrder(-50)]
public class Tren : MonoBehaviour
{
    public int coches = 3;
    public float largoCoche = 14f, hueco = 0.8f, ancho = 1.75f, interior = 1.55f, piso = 1f, techo = 3.65f;
    public float paradaZ = 4f, espera = 16f, vmax = 14f;
    public float[] puertasZ = { 3f, 11f };
    public float medioPuerta = 0.8f;
    public Transform[] hojas;          // hojas de puerta (2 por puerta)
    public float[] hojaBaseZ;
    public float[] hojaDir;
    public Collider[] cierres;         // colisionadores que tapan las puertas cuando estan cerradas
    public Renderer[] techos;          // se ocultan cuando viajas dentro (vista desde arriba)
    public Text[] tableros;            // tableros de salidas del anden
    public Text[] pantallas;           // pantallas interiores

    public string EstadoActual { get; private set; } = "anden";
    public float Puertas { get; private set; } = 1f;
    public Vector3 Delta { get; private set; }
    /// <summary>Segundos que faltan para que el tren cierre puertas (solo en el anden).</summary>
    public float Restante => EstadoActual == "anden" ? Mathf.Max(0f, espera - t) : 0f;
    /// <summary>Avance del recorrido: 0 al salir del anden, 0.5 en el tunel, 1 al volver.</summary>
    public float Avance => EstadoActual == "saliendo" ? 0.5f * Mathf.Clamp01((paradaZ - z) / (paradaZ + 116f))
                         : EstadoActual == "llegando" ? 0.5f + 0.5f * Mathf.Clamp01(1f - (z - paradaZ) / (188f - 116f - paradaZ)) : 0f;
    public float Largo => coches * largoCoche + (coches - 1) * hueco;

    float t, v, z;
    TemayinControl jugador;

    void Start()
    {
        jugador = FindFirstObjectByType<TemayinControl>();
        z = paradaZ;
        transform.position = anterior = new Vector3(Geo.TRK_X, 0f, z);
    }

    public void Reiniciar()
    {
        z = paradaZ; v = 0f; t = 0f; Puertas = 1f; EstadoActual = "anden";
        transform.position = anterior = new Vector3(Geo.TRK_X, 0f, z);
    }

    Vector3 anterior;

    public bool Dentro(Vector3 p) => DentroDe(p, transform.position);

    /// <summary>Si p estaba dentro del tren en su posicion del cuadro anterior (antes de moverse o de cruzar el tunel).</summary>
    public bool DentroAntes(Vector3 p) => DentroDe(p, anterior);

    bool DentroDe(Vector3 p, Vector3 t)
    {
        float lx = p.x - t.x, lz = p.z - t.z;
        return Mathf.Abs(lx) < interior + 0.05f && lz > 0f && lz < Largo && p.y > piso - 0.3f && p.y < techo;
    }

    bool PuertaOcupada()
    {
        if (jugador == null) return false;
        Vector3 p = jugador.transform.position;
        float lx = p.x - transform.position.x;
        if (lx < interior - 0.5f || lx > ancho + 0.5f || p.y > 4f) return false;
        for (int c = 0; c < coches; c++)
            foreach (float d in puertasZ)
                if (Mathf.Abs(p.z - (transform.position.z + c * (largoCoche + hueco) + d)) < medioPuerta + 0.45f) return true;
        return false;
    }

    /// <summary>Saca al jugador de la via si el tren pasa por donde esta parado.</summary>
    public void Empujar(TemayinControl c)
    {
        Vector3 p = c.transform.position;
        float lx = p.x - transform.position.x, lz = p.z - transform.position.z;
        if (Mathf.Abs(lx) < ancho + 0.45f && lz > -3.8f && lz < Largo + 3.8f && p.y < 4.6f)
        {
            p.x = transform.position.x + (lx >= 0f ? ancho + 0.55f : -ancho - 0.55f);
            p.y = Mathf.Max(p.y, lx >= 0f ? piso + 0.05f : 0.4f);
            c.transform.position = p;
            Physics.SyncTransforms();
        }
    }

    public void MostrarTecho(bool si)
    {
        foreach (var r in techos) if (r) r.enabled = si;
    }

    void Update()
    {
        float dt = Time.deltaTime, z0 = z;
        anterior = transform.position;
        t += dt;
        float cerca = jugador ? Mathf.Clamp01(1f - Vector3.Distance(jugador.transform.position, transform.position + Vector3.forward * Largo / 2f) / 90f) : 0f;
        switch (EstadoActual)
        {
            case "anden":
                Puertas = Mathf.Min(1f, Puertas + dt * 1.3f);
                if (t > espera && !PuertaOcupada()) { EstadoActual = "cerrando"; t = 0f; Ambiente.Campana(transform.position, cerca); }
                break;
            case "cerrando":
                if (PuertaOcupada() && Puertas > 0f) { EstadoActual = "anden"; t = espera - 3f; break; }
                Puertas = Mathf.Max(0f, Puertas - dt * 0.9f);
                if (Puertas <= 0f && t > 1.8f) { EstadoActual = "saliendo"; t = 0f; Ambiente.Bocina(transform.position, cerca); }
                break;
            case "saliendo":
                v = Mathf.Min(vmax, v + 1.8f * dt); z -= v * dt;
                if (z < -116f) { z += 188f; EstadoActual = "llegando"; }
                break;
            case "llegando":
                float d = z - paradaZ;
                v = Mathf.Min(vmax, Mathf.Sqrt(2f * 1.44f * Mathf.Max(d, 0f)));
                z -= Mathf.Max(v, 0.5f) * dt;
                if (z <= paradaZ) { z = paradaZ; v = 0f; EstadoActual = "anden"; t = 0f; Ambiente.Bocina(transform.position, cerca * 0.6f); }
                break;
        }
        transform.position = new Vector3(Geo.TRK_X, 0f, z);
        Delta = new Vector3(0f, 0f, z - z0);
        for (int i = 0; i < hojas.Length; i++)
        {
            var lp = hojas[i].localPosition;
            lp.z = hojaBaseZ[i] + hojaDir[i] * medioPuerta * 0.95f * Puertas;
            hojas[i].localPosition = lp;
        }
        foreach (var c in cierres) c.enabled = Puertas < 0.9f;
        if (jugador) MostrarTecho(!jugador.EnTren);
        ActualizarTableros();
    }

    float siguienteTablero;
    public string Resumen(out string detalle)
    {
        switch (EstadoActual)
        {
            case "anden": detalle = $"Sale en {Mathf.Max(0, Mathf.CeilToInt(espera - t))} s"; return "En andén";
            case "cerrando": detalle = "Aléjate de las puertas"; return "Cerrando puertas";
            case "saliendo": detalle = "Regresa en breve"; return "Rumbo a la selva";
            default: detalle = $"Faltan {Mathf.Max(0, Mathf.RoundToInt(z - paradaZ))} m"; return "Llegando";
        }
    }

    void ActualizarTableros()
    {
        if (Time.time < siguienteTablero) return;
        siguienteTablero = Time.time + 0.5f;
        string s = Resumen(out string d);
        foreach (var tx in tableros) if (tx) tx.text = $"<color=#ffcf4a><b>Tren Maya · Andén 1</b></color>\n<color=#8ff0c8>{s}</color>\n{d}";
        string p = EstadoActual == "anden" ? "Estación: <b>Palenque</b>" : EstadoActual == "llegando" ? "Próxima: <b>Palenque</b>" : "Recorriendo la selva";
        foreach (var tx in pantallas) if (tx) tx.text = $"<color=#ffcf4a>{p}</color>\n<color=#8ff0c8>Tren Maya · bienvenido</color>";
    }
}
