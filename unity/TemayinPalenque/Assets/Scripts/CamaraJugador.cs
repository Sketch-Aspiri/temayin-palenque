using UnityEngine;

/// <summary>
/// Camara en tercera persona: orbita con el raton (arrastrando) o Q/E, zoom con la rueda,
/// no atraviesa paredes ni se mete bajo el agua; dentro del tren se vuelve vista desde arriba sin techo.
/// </summary>
[DefaultExecutionOrder(100)]
public class CamaraJugador : MonoBehaviour
{
    public TemayinControl jugador;
    public float yaw = 180f, pitch = 20f, dist = 7.5f;
    public LayerMask choque = ~0;
    public LayerMask choqueEnTren = ~0;
    Vector3 suave;
    bool primera = true;

    void LateUpdate()
    {
        if (jugador == null) return;
        float dt = Time.deltaTime;
        if (!Juego.Bloqueado)
        {
            float s = Juego.Sensibilidad, iy = Juego.InvertirY ? -1f : 1f;
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 3.2f * s;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.6f * s * iy, -8f, 75f);
            }
            if (Input.GetKey(KeyCode.Q)) yaw -= 100f * s * dt;
            if (Input.GetKey(KeyCode.E)) yaw += 100f * s * dt;
            dist = Mathf.Clamp(dist - Input.mouseScrollDelta.y * 0.8f, 3f, 18f);
        }

        bool tren = jugador.EnTren;
        float p = tren ? Mathf.Max(pitch, 50f) : pitch;
        float d = tren ? Mathf.Min(dist, 6.5f) : dist;
        Vector3 objetivo = jugador.transform.position + Vector3.up * (jugador.Nadando ? 1.0f : 1.5f);
        Quaternion rot = Quaternion.Euler(p, yaw, 0f);
        Vector3 dir = rot * Vector3.back;
        float dd = d;
        if (Physics.SphereCast(objetivo, 0.42f, dir, out var hit, d, tren ? choqueEnTren : choque, QueryTriggerInteraction.Ignore))
            dd = Mathf.Max(0.8f, hit.distance - 0.1f);
        Vector3 deseada = objetivo + dir * dd;
        float wl = Geo.WaterY(deseada.x, deseada.z);
        if (!float.IsNegativeInfinity(wl) && deseada.y < wl + 0.4f) deseada.y = wl + 0.4f;

        if (primera) { suave = deseada; primera = false; }
        float k = 1f - Mathf.Exp(-(dd < d - 0.2f ? 25f : 10f) * dt);
        suave = Vector3.Lerp(suave, deseada, k);
        if (jugador.tren != null && tren) suave += jugador.tren.Delta;    // acompana al tren (tambien al pasar por el tunel)
        transform.position = suave;
        transform.rotation = Quaternion.LookRotation(objetivo - suave, Vector3.up);
    }

    public void Colocar(float nuevoYaw, float nuevoPitch, float nuevaDist)
    {
        yaw = nuevoYaw; pitch = nuevoPitch; dist = nuevaDist; primera = true;
    }
}
