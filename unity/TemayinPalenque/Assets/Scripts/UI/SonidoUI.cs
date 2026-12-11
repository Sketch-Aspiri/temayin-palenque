using UnityEngine;

/// <summary>
/// Sonidos de la interfaz generados por codigo con timbre de marimba (instrumento tradicional del sureste):
/// mover, aceptar, volver, pausa, logro; y una musica suave pentatonica para los menus.
/// Suenan aunque el juego este en pausa (ignoreListenerPause).
/// </summary>
public class SonidoUI : MonoBehaviour
{
    static SonidoUI yo;
    const int SR = 44100;
    AudioSource fx, musica;
    AudioClip mover, aceptar, volver, pausa, logro, moneda;
    AudioClip[] notas;
    float siguiente, objetivoMusica;
    int paso;
    static readonly float[] escala = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 587.33f, 659.25f };   // pentatonica de do
    static readonly int[] frase = { 0, 2, 4, 5, 4, 2, 3, 1, 0, 4, 5, 7, 6, 4, 3, 2 };

    public static float VolumenMusica = 0.55f;

    static SonidoUI Yo
    {
        get
        {
            if (yo == null)
            {
                var go = new GameObject("SonidoUI");
                DontDestroyOnLoad(go);
                yo = go.AddComponent<SonidoUI>();
            }
            return yo;
        }
    }

    void Awake()
    {
        fx = gameObject.AddComponent<AudioSource>(); fx.ignoreListenerPause = true; fx.spatialBlend = 0f;
        musica = gameObject.AddComponent<AudioSource>(); musica.ignoreListenerPause = true; musica.spatialBlend = 0f; musica.volume = 0f;
        mover = Marimba(880f, 0.12f, 0.35f);
        aceptar = Acorde(new[] { 523.25f, 659.25f, 783.99f }, 0.06f, 0.55f);
        volver = Acorde(new[] { 659.25f, 523.25f }, 0.07f, 0.4f);
        pausa = Acorde(new[] { 392f, 523.25f }, 0.0f, 0.7f, 0.5f);
        logro = Acorde(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, 1.3f);
        moneda = Acorde(new[] { 1046.5f, 1318.5f }, 0.05f, 0.35f, 0.7f);
        notas = new AudioClip[escala.Length];
        for (int i = 0; i < escala.Length; i++) notas[i] = Marimba(escala[i] * 0.5f, 1.6f, 0.5f);
    }

    static float Golpe(float f, float t)
    {
        // marimba: fundamental + 4o armonico (afinado en las teclas) con caida rapida
        float e = Mathf.Exp(-t * 5.5f) * Mathf.Clamp01(t * 600f);
        return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 4f * t) * Mathf.Exp(-t * 18f)
              + 0.12f * Mathf.Sin(2f * Mathf.PI * f * 10f * t) * Mathf.Exp(-t * 40f)) * e;
    }

    static AudioClip Marimba(float f, float dur, float vol)
    {
        int n = (int)(dur * SR); var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Golpe(f, i / (float)SR) * vol;
        var c = AudioClip.Create("marimba", n, 1, SR, false); c.SetData(d, 0); return c;
    }

    static AudioClip Acorde(float[] fs, float separacion, float dur, float vol = 0.38f)
    {
        int n = (int)((dur + separacion * fs.Length) * SR); var d = new float[n];
        for (int k = 0; k < fs.Length; k++)
        {
            int ini = (int)(k * separacion * SR);
            for (int i = ini; i < n; i++) d[i] += Golpe(fs[k], (i - ini) / (float)SR) * vol;
        }
        var c = AudioClip.Create("acorde", n, 1, SR, false); c.SetData(d, 0); return c;
    }

    public static void Mover() => Yo.fx.PlayOneShot(Yo.mover, 0.5f);
    public static void Aceptar() => Yo.fx.PlayOneShot(Yo.aceptar, 0.6f);
    public static void Volver() => Yo.fx.PlayOneShot(Yo.volver, 0.55f);
    public static void Pausa() => Yo.fx.PlayOneShot(Yo.pausa, 0.6f);
    public static void Logro() => Yo.fx.PlayOneShot(Yo.logro, 0.7f);
    public static void Moneda() => Yo.fx.PlayOneShot(Yo.moneda, 0.35f);

    /// <summary>Enciende o apaga (con fundido) la musica de menu.</summary>
    public static void Musica(bool si) => Yo.objetivoMusica = si ? 1f : 0f;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        musica.volume = Mathf.MoveTowards(musica.volume, objetivoMusica * VolumenMusica * 0.6f, dt * 0.5f);
        if (musica.volume <= 0.001f) return;
        siguiente -= dt;
        if (siguiente <= 0f)
        {
            int n = frase[paso % frase.Length];
            musica.PlayOneShot(notas[n], 0.8f);
            if (paso % 4 == 0) musica.PlayOneShot(notas[(n + 5) % notas.Length], 0.35f);
            siguiente = (paso % 8 == 7) ? 1.3f : 0.65f;
            paso++;
        }
    }
}
