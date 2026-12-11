using UnityEngine;

/// <summary>Guacamayas que vuelan en circulos sobre la selva y mariposas que revolotean cerca del suelo.</summary>
public class Fauna : MonoBehaviour
{
    [System.Serializable]
    public class Ave { public Transform t, alaI, alaD; public Vector3 centro; public float radio, alto, vel, ang, fase; }
    [System.Serializable]
    public class Mariposa { public Transform t, alaI, alaD; public Vector3 casa; public float a, b, fase; }
    public Ave[] aves;
    public Mariposa[] mariposas;

    void Update()
    {
        float tt = Time.time, dt = Time.deltaTime;
        foreach (var b in aves)
        {
            b.ang += b.vel * dt;
            var p = b.centro + new Vector3(Mathf.Cos(b.ang) * b.radio, b.alto + Mathf.Sin(tt * 0.7f + b.fase) * 1.5f, Mathf.Sin(b.ang) * b.radio);
            var v = new Vector3(-Mathf.Sin(b.ang), 0f, Mathf.Cos(b.ang)) * Mathf.Sign(b.vel);
            b.t.position = p;
            b.t.rotation = Quaternion.LookRotation(v) * Quaternion.Euler(0f, 0f, -Mathf.Sign(b.vel) * 20f);
            float f = Mathf.Sin(tt * 9f + b.fase) * 38f;
            b.alaI.localRotation = Quaternion.Euler(0f, 0f, f);
            b.alaD.localRotation = Quaternion.Euler(0f, 0f, -f);
        }
        foreach (var m in mariposas)
        {
            float u = tt + m.fase;
            m.t.position = m.casa + new Vector3(Mathf.Sin(u * m.a) * 2f + Mathf.Sin(u * 1.7f) * 0.4f, Mathf.Sin(u * 2.3f) * 0.35f, Mathf.Cos(u * m.b) * 2f);
            m.t.rotation = Quaternion.Euler(0f, u * m.a * Mathf.Rad2Deg + 90f, 0f);
            float f = Mathf.Sin(u * 22f) * 60f;
            m.alaI.localRotation = Quaternion.Euler(0f, 0f, f);
            m.alaD.localRotation = Quaternion.Euler(0f, 0f, -f);
        }
    }
}
