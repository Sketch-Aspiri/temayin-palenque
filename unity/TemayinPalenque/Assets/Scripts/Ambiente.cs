using UnityEngine;

/// <summary>
/// Sonido generado por codigo (sin archivos): rumor de la cascada y del rio en 3D, pajaros,
/// moneda, chapuzon, campana de puertas y bocina del tren.
/// </summary>
public class Ambiente : MonoBehaviour
{
    static Ambiente yo;
    public Transform cascada;
    public Transform[] rio;
    AudioClip ruido, moneda, chapuzon, campana, bocina;
    AudioClip[] pajaros;
    AudioSource dosD;
    float siguientePajaro = 3f;
    const int SR = 44100;

    void Awake()
    {
        yo = this;
        ruido = Clip("ruido", 3f, (t, i) => 0f, true);
        moneda = Clip("moneda", 0.25f, (t, i) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * (t < 0.07f ? 880f : 1320f) * t)) * 0.25f * Mathf.Exp(-t * 14f));
        chapuzon = Clip("chapuzon", 0.6f, (t, i) => (Random.value * 2f - 1f) * Mathf.Exp(-t * 7f) * (1f - Mathf.Exp(-t * 200f)) * 0.8f);
        campana = Clip("campana", 1.3f, (t, i) => { float f = t < 0.4f ? 784f : t < 0.8f ? 659f : 523f; float u = t % 0.4f; return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-u * 5f) * 0.4f; });
        bocina = Clip("bocina", 1.2f, (t, i) => { float e = Mathf.Clamp01(t * 20f) * Mathf.Clamp01((1.15f - t) * 6f); float a = Saw(311f * t) + Saw(392f * t); return a * 0.18f * e; });
        pajaros = new AudioClip[4];
        for (int k = 0; k < pajaros.Length; k++)
        {
            float b = Random.Range(1900f, 2700f), n = Random.Range(2, 5);
            pajaros[k] = Clip("pajaro" + k, 0.12f * n, (t, i) => { float u = t % 0.12f; float f = b * (1f + 0.35f * u / 0.12f); return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Sin(Mathf.PI * u / 0.12f) * 0.3f; });
        }
        dosD = gameObject.AddComponent<AudioSource>();
        dosD.spatialBlend = 0f;
        if (cascada) Lazo(cascada.gameObject, 1f, 900f, 6f, 70f);
        foreach (var r in rio) if (r) Lazo(r.gameObject, 0.45f, 1600f, 4f, 30f);
    }

    static float Saw(float x) => 2f * (x - Mathf.Floor(x + 0.5f));

    AudioClip Clip(string nombre, float dur, System.Func<float, int, float> f, bool ruidoMarron = false)
    {
        int n = (int)(dur * SR);
        var d = new float[n];
        float ult = 0f;
        for (int i = 0; i < n; i++)
        {
            if (ruidoMarron) { float w = Random.value * 2f - 1f; ult = (ult + 0.02f * w) / 1.02f; d[i] = ult * 3.5f; }
            else d[i] = f(i / (float)SR, i);
        }
        if (ruidoMarron) for (int i = 0; i < 2000; i++) { float a = i / 2000f; d[i] = d[i] * a + d[n - 2000 + i] * (1f - a); }   // lazo sin chasquido
        var c = AudioClip.Create(nombre, n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    void Lazo(GameObject go, float vol, float corte, float min, float max)
    {
        var s = go.AddComponent<AudioSource>();
        s.clip = ruido; s.loop = true; s.volume = vol; s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = min; s.maxDistance = max; s.dopplerLevel = 0f;
        s.time = Random.Range(0f, 2.5f);
        var lp = go.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = corte;
        s.Play();
    }

    void Update()
    {
        siguientePajaro -= Time.deltaTime;
        if (siguientePajaro < 0f) { siguientePajaro = Random.Range(3f, 8f); dosD.PlayOneShot(pajaros[Random.Range(0, pajaros.Length)], 0.12f); }
    }

    static void En(Vector3 p, AudioClip c, float vol, float max)
    {
        if (yo == null || c == null) return;
        var go = new GameObject("sfx"); go.transform.position = p;
        var s = go.AddComponent<AudioSource>();
        s.clip = c; s.volume = vol; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 3f; s.maxDistance = max;
        s.Play(); Destroy(go, c.length + 0.1f);
    }

    public static void Moneda() { if (yo) yo.dosD.PlayOneShot(yo.moneda, 0.5f); }
    public static void Salpicar(Vector3 p, float fuerza) { if (yo) En(p, yo.chapuzon, 0.4f + fuerza * 0.6f, 40f); Efectos.Chapuzon(p, fuerza); }
    public static void Campana(Vector3 p, float cerca) { if (yo) En(p + new Vector3(0, 3, 22), yo.campana, 0.7f, 120f); }
    public static void Bocina(Vector3 p, float cerca) { if (yo) En(p + new Vector3(0, 3, 0), yo.bocina, 0.9f, 200f); }
}
