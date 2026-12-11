using UnityEngine;

/// <summary>Chapuzones (particulas) y ondas en el agua alrededor de Temayin.</summary>
public class Efectos : MonoBehaviour
{
    static Efectos yo;
    public ParticleSystem gotas;
    public Transform[] ondas;
    float[] edad, escala;
    int sig;

    void Awake()
    {
        yo = this;
        edad = new float[ondas.Length]; escala = new float[ondas.Length];
        for (int i = 0; i < ondas.Length; i++) { edad[i] = 9f; ondas[i].gameObject.SetActive(false); }
    }

    public static void Chapuzon(Vector3 p, float fuerza)
    {
        if (yo == null) return;
        var ep = new ParticleSystem.EmitParams { position = p };
        int n = Mathf.RoundToInt(25 + 50 * fuerza);
        for (int i = 0; i < n; i++)
        {
            Vector2 a = Random.insideUnitCircle.normalized * Random.Range(1f, 3.5f) * (0.6f + fuerza);
            ep.velocity = new Vector3(a.x, Random.Range(2.5f, 6f) * (0.5f + fuerza), a.y);
            ep.startLifetime = Random.Range(0.5f, 1f);
            ep.startSize = Random.Range(0.08f, 0.2f);
            yo.gotas.Emit(ep, 1);
        }
        Onda(p, 1.6f);
    }

    public static void Onda(Vector3 p, float s)
    {
        if (yo == null || yo.ondas.Length == 0) return;
        int i = yo.sig++ % yo.ondas.Length;
        yo.edad[i] = 0f; yo.escala[i] = s;
        yo.ondas[i].position = p + Vector3.up * 0.03f;
        yo.ondas[i].gameObject.SetActive(true);
    }

    void Update()
    {
        for (int i = 0; i < ondas.Length; i++)
        {
            if (edad[i] > 1.4f) { if (ondas[i].gameObject.activeSelf) ondas[i].gameObject.SetActive(false); continue; }
            edad[i] += Time.deltaTime;
            float k = escala[i] * (0.4f + edad[i] * 1.6f);
            ondas[i].localScale = new Vector3(k, 1f, k);
            var r = ondas[i].GetComponent<Renderer>();
            r.material.SetFloat("_Alfa", Mathf.Max(0f, 0.6f - edad[i] * 0.45f));
        }
    }
}
