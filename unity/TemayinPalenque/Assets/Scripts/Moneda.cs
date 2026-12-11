using UnityEngine;

/// <summary>Moneda que gira, flota y se recoge al tocarla.</summary>
public class Moneda : MonoBehaviour
{
    public static int Total, Tomadas;
    float fase, t = -1f;
    Vector3 escala;

    void Awake() { Total++; fase = Random.value * 6f; escala = transform.localScale; }
    void OnDestroy() { Total--; }

    void Update()
    {
        if (t >= 0f)
        {
            t += Time.deltaTime;
            transform.localScale = escala * (1f + t * 6f);
            transform.position += Vector3.up * 3f * Time.deltaTime;
            if (t > 0.25f) gameObject.SetActive(false);
            return;
        }
        transform.localRotation = Quaternion.Euler(0f, Time.time * 170f + fase * 57f, 0f);
    }

    void OnTriggerEnter(Collider otro)
    {
        if (t >= 0f || otro.GetComponent<TemayinControl>() == null) return;
        t = 0f; Tomadas++;
        Ambiente.Moneda();
    }
}
