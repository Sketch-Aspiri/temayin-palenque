using System;
using UnityEngine;

/// <summary>Buho mensajero: posado canta (sonido 3D), vuela en arco de un sitio a otro y puede quedar cegado.</summary>
public class Buho : MonoBehaviour
{
    public Muneco muneco;
    public bool canta;
    public float Canto { get; private set; }        // 1 justo al cantar, baja a 0
    public bool Volando => dur > 0f;
    public float Cegado { get; private set; }       // segundos que le quedan encandilado

    Vector3 de, a;
    float t, dur, alto, proximoCanto = 1f;
    Action alLlegar;
    AudioSource voz;
    Light ojos;
    static AudioClip ulular, chillido;

    void Awake()
    {
        if (ulular == null)
        {
            ulular = Clip("ulular", 0.95f, x =>
            {
                float e1 = Pulso(x, 0.02f, 0.28f), e2 = Pulso(x, 0.42f, 0.5f);
                return Mathf.Sin(2f * Mathf.PI * (390f - 25f * x) * x) * (e1 + e2) * 0.7f;
            });
            chillido = Clip("chillido", 0.7f, x => Mathf.Sin(2f * Mathf.PI * (1500f - 900f * x) * x + 4f * Mathf.Sin(190f * x)) * Pulso(x, 0f, 0.68f) * 0.5f);
        }
        voz = gameObject.AddComponent<AudioSource>();
        voz.spatialBlend = 1f; voz.rolloffMode = AudioRolloffMode.Linear; voz.minDistance = 6f; voz.maxDistance = 90f; voz.dopplerLevel = 0f;
        ojos = new GameObject("Brillo de ojos").AddComponent<Light>();
        ojos.transform.SetParent(transform, false);
        ojos.transform.localPosition = new Vector3(0f, 0.8f, 0.45f);
        ojos.type = LightType.Point; ojos.range = 4f; ojos.intensity = 1.6f; ojos.color = new Color(1f, 0.6f, 0.2f);
    }

    static float Pulso(float x, float ini, float largo) => x < ini || x > ini + largo ? 0f : Mathf.Sin(Mathf.PI * (x - ini) / largo);

    static AudioClip Clip(string nombre, float dur, Func<float, float> f)
    {
        const int SR = 44100;
        var d = new float[(int)(dur * SR)];
        for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)SR);
        var c = AudioClip.Create(nombre, d.Length, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    public void Posar(Vector3 p) { dur = 0f; Cegado = 0f; alLlegar = null; transform.position = p; Alerta(false); }

    public void Volar(Vector3 destino, float segundos, float arco = 2f, Action llegar = null)
    {
        de = transform.position; a = destino; t = 0f; dur = Mathf.Max(0.05f, segundos); alto = arco; alLlegar = llegar;
    }

    public void Alerta(bool si)
    {
        ojos.color = si ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.6f, 0.2f);
        ojos.intensity = si ? 5f : 1.6f;
        if (si) voz.PlayOneShot(chillido, 0.8f);
    }

    public void Cegar(float segundos) { Cegado = segundos; Alerta(false); voz.PlayOneShot(chillido, 0.5f); }

    void Update()
    {
        float dt = Time.deltaTime;
        Canto = Mathf.Max(0f, Canto - dt * 0.9f);
        Cegado = Mathf.Max(0f, Cegado - dt);
        if (dur > 0f)
        {
            t += dt / dur;
            float k = Mathf.Clamp01(t);
            var p = Vector3.Lerp(de, a, Mathf.SmoothStep(0f, 1f, k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * alto;
            var d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-12f * dt));
            transform.position = p;
            if (t >= 1f) { dur = 0f; var f = alLlegar; alLlegar = null; f?.Invoke(); }
        }
        else if (Cegado > 0f) transform.Rotate(0f, 520f * dt, 0f);
        if (muneco) { muneco.aleteo = Volando || Cegado > 0f ? 70f : 3f; muneco.ritmo = Volando || Cegado > 0f ? 15f : 2f; }
        if (canta && !Volando && Cegado <= 0f)
        {
            proximoCanto -= dt;
            if (proximoCanto <= 0f) { proximoCanto = 2.6f; Canto = 1f; voz.PlayOneShot(ulular, 1f); }
        }
    }
}
