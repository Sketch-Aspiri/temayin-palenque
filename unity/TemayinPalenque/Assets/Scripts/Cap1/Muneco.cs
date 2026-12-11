using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Anima por codigo a los personajes por piezas (huesos head, spine, arm.L/R, wing.L/R):
/// respiran, miran a quien tienen enfrente, gesticulan al hablar y baten las alas.
/// </summary>
public class Muneco : MonoBehaviour
{
    public Transform mira;          // a quien mira con la cabeza (puede ser null)
    public bool hablando;
    public float aleteo = 38f;      // amplitud de las alas en grados
    public float ritmo = 14f;       // aleteos (radianes por segundo)
    readonly Dictionary<string, (Transform hueso, Quaternion reposo)> huesos = new();
    float ladoBrazo = 1f, ladoAla = 1f, fase;
    bool listo;

    void Preparar()
    {
        listo = true;
        fase = Random.value * 6f;
        var inv = Quaternion.Inverse(transform.rotation);
        foreach (var h in GetComponentsInChildren<Transform>()) huesos[h.name] = (h, inv * h.rotation);
        if (huesos.TryGetValue("arm.L", out var b)) ladoBrazo = Mathf.Sign(transform.InverseTransformPoint(b.hueso.position).x);
        if (huesos.TryGetValue("wing.L", out var w)) ladoAla = Mathf.Sign(transform.InverseTransformPoint(w.hueso.position).x);
    }

    void Girar(string nombre, Quaternion giro)
    {
        if (huesos.TryGetValue(nombre, out var b)) b.hueso.rotation = transform.rotation * giro * b.reposo;
    }

    void LateUpdate()
    {
        if (!listo) Preparar();
        float t = Time.time + fase;
        float yaw = 0f;
        if (mira != null)
        {
            var d = transform.InverseTransformPoint(mira.position);
            if (d.z > -0.3f) yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -45f, 45f);
        }
        var tronco = Quaternion.Euler(Mathf.Sin(t * 1.8f) * 1.4f, 0f, 0f);
        float asiente = hablando ? Mathf.Sin(t * 7f) * 5f : Mathf.Sin(t * 0.9f) * 2f;
        Girar("spine", tronco);
        Girar("head", tronco * Quaternion.Euler(asiente, yaw, Mathf.Sin(t * 0.7f) * 3f));
        float brazo = Mathf.Sin(t * 1.8f) * 3f;
        Girar("arm.L", tronco * Quaternion.Euler(0f, 0f, ladoBrazo * brazo));
        float gesto = hablando ? 38f + Mathf.Sin(t * 5f) * 18f : -brazo;
        Girar("arm.R", tronco * Quaternion.Euler(hablando ? -25f : 0f, 0f, -ladoBrazo * gesto));
        float ala = Mathf.Sin(t * ritmo) * aleteo;
        Girar("wing.L", Quaternion.Euler(0f, 0f, ladoAla * ala));
        Girar("wing.R", Quaternion.Euler(0f, 0f, -ladoAla * ala));
    }
}
