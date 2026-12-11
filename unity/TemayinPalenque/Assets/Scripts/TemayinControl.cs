using UnityEngine;

/// <summary>
/// Control de Temayin: caminar, correr, saltar, nadar y viajar en el tren.
/// Usa un CharacterController y un Animator con los estados Locomocion (mezcla Idle/Walk/Run), Salto y Nado,
/// mas una capa de Parpadeo que solo mueve los parpados.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class TemayinControl : MonoBehaviour
{
    public Animator anim;
    public Transform camara;
    public Tren tren;
    public float caminar = 3.6f, correr = 7.6f, nadar = 2.6f, nadarRapido = 3.9f, gravedad = 24f, salto = 8.4f;
    public LayerMask suelo = ~0;

    public bool Nadando { get; private set; }
    public bool EnSuelo { get; private set; }
    public bool EnTren { get; private set; }
    public string Estado { get; private set; } = "Idle";
    public float Rapidez => new Vector2(vel.x, vel.z).magnitude;
    public string Forzada { get; private set; }

    CharacterController cc;
    Vector3 vel;
    float vy, yaw, bufferSalto, coyote, aire, parpadeo = 1.5f, ondas;
    string estadoAnim = "";

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        yaw = transform.eulerAngles.y;
    }

    public void Forzar(string nombre) { Forzada = string.IsNullOrEmpty(nombre) ? null : nombre; estadoAnim = ""; }

    public void Teletransportar(Vector3 p, float nuevoYaw)
    {
        p.y = AlturaSuelo(p + Vector3.up * 2.5f, 60f);   // p.y: altura aproximada del lugar
        if (float.IsNegativeInfinity(p.y)) p.y = 2f;
        transform.position = p + Vector3.up * 0.05f;
        Physics.SyncTransforms();
        vel = Vector3.zero; vy = 0f; Nadando = false; yaw = nuevoYaw;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    float AlturaSuelo(Vector3 desde, float largo = 60f)
    {
        return Physics.Raycast(desde, Vector3.down, out var hit, largo, suelo, QueryTriggerInteraction.Ignore) ? hit.point.y : float.NegativeInfinity;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        Vector3 pos = transform.position;

        // --- el tren te lleva si vas dentro ---
        bool ibaDentro = tren != null && tren.DentroAntes(pos);
        if (tren != null && tren.Delta != Vector3.zero)
        {
            if (ibaDentro) { transform.position += tren.Delta; Physics.SyncTransforms(); }
            else tren.Empujar(this);
            pos = transform.position;
        }
        EnTren = tren != null && tren.Dentro(pos);

        // --- direccion deseada relativa a la camara ---
        Vector2 m = Entrada.Movimiento;
        Vector3 fwd = camara ? camara.forward : Vector3.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 der = new Vector3(fwd.z, 0f, -fwd.x);
        Vector3 dir = fwd * m.y + der * m.x;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        bool run = Entrada.Corriendo;
        float objetivo = Nadando ? (run ? nadarRapido : nadar) : (run ? correr : caminar);
        float k = 1f - Mathf.Exp(-(Nadando ? 4f : EnSuelo ? 14f : 5f) * dt);
        Vector3 h = Vector3.Lerp(new Vector3(vel.x, 0f, vel.z), dir * objetivo, k);
        vel.x = h.x; vel.z = h.z;

        if (Entrada.SaltoPulsado) bufferSalto = 0.15f; else bufferSalto -= dt;

        // --- agua ---
        float wl = Geo.WaterY(pos.x, pos.z);
        if (Nadando)
        {
            float fondo = AlturaSuelo(pos + Vector3.up * 0.5f);
            if (float.IsNegativeInfinity(wl) || wl - fondo < Geo.SWIM_D + 0.02f) Nadando = false;
            else
            {
                float meta = wl - Geo.SWIM_D + Mathf.Sin(Time.time * 2.4f) * 0.035f;
                vy = (meta - pos.y) * 6f;
                if (bufferSalto > 0f)
                {
                    Nadando = false; vy = salto * 0.85f; bufferSalto = 0f; aire = 0f;
                    Ambiente.Salpicar(new Vector3(pos.x, wl, pos.z), 0.3f);
                }
                ondas -= dt;
                if (ondas < 0f) { ondas = Rapidez > 0.5f ? 0.35f : 0.9f; Efectos.Onda(new Vector3(pos.x, wl, pos.z), Rapidez > 0.5f ? 1.1f : 0.8f); }
            }
        }
        if (!Nadando)
        {
            if (EnSuelo) { coyote = 0.12f; if (vy < 0f) vy = -2f; }
            else coyote -= dt;
            if (bufferSalto > 0f && coyote > 0f) { vy = salto; bufferSalto = 0f; coyote = 0f; EnSuelo = false; aire = 0f; }
            vy -= gravedad * dt;
        }

        var flags = cc.Move(new Vector3(vel.x, vy, vel.z) * dt);
        EnSuelo = !Nadando && cc.isGrounded;
        if ((flags & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;
        if (EnSuelo) aire = 0f; else aire += dt;

        // entrar al agua (cayendo o caminando)
        pos = transform.position;
        wl = Geo.WaterY(pos.x, pos.z);
        if (!Nadando && !float.IsNegativeInfinity(wl) && vy <= 0f && pos.y < wl - Geo.SWIM_D + 0.05f)
        {
            float fondo = AlturaSuelo(pos + Vector3.up * 0.5f);
            if (wl - fondo > Geo.SWIM_D + 0.02f)
            {
                if (aire > 0.15f) Ambiente.Salpicar(new Vector3(pos.x, wl, pos.z), Mathf.Clamp(-vy / 14f, 0.15f, 1f));
                Nadando = true; vy = 0f; EnSuelo = false;
            }
        }

        // limites del mundo a pie
        if (!EnTren && pos.x < 1000f && (Mathf.Abs(pos.x) > Geo.LIMITE || Mathf.Abs(pos.z) > Geo.LIMITE))
        {
            pos.x = Mathf.Clamp(pos.x, -Geo.LIMITE, Geo.LIMITE); pos.z = Mathf.Clamp(pos.z, -Geo.LIMITE, Geo.LIMITE);
            transform.position = pos; Physics.SyncTransforms();
        }

        // --- giro hacia donde camina ---
        if (Rapidez > 0.3f)
        {
            float ty = Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg;
            yaw = Mathf.LerpAngle(yaw, ty, 1f - Mathf.Exp(-(Nadando ? 6f : 14f) * dt));
        }
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Animar(dt);
    }

    void Animar(float dt)
    {
        if (anim == null) return;
        string st = Nadando ? "Swim" : (EnSuelo || aire < 0.12f) ? (Rapidez > 0.4f ? (Rapidez > caminar + 1.2f ? "Run" : "Walk") : "Idle") : "Jump";
        if (Forzada != null) st = Forzada;
        Estado = st;
        string estado = st == "Swim" ? "Nado" : st == "Jump" ? "Salto" : "Locomocion";
        float v = Forzada == null ? Rapidez : st == "Walk" ? caminar : st == "Run" ? correr : 0f;
        anim.SetFloat("Velocidad", v, 0.08f, dt);
        if (estado != estadoAnim)
        {
            if (estado == "Salto") anim.CrossFadeInFixedTime(estado, 0.1f, 0, Forzada == null ? 0.35f : 0f);
            else anim.CrossFadeInFixedTime(estado, 0.2f, 0);
            estadoAnim = estado;
        }
        anim.speed = st == "Swim" ? (Forzada != null ? 1f : Rapidez > 0.4f ? Mathf.Clamp(Rapidez / 2.6f, 0.8f, 1.4f) : 0.55f)
                   : st == "Jump" ? (Forzada != null ? 1f : 1.4f)
                   : st == "Walk" && Forzada == null ? Mathf.Clamp(Rapidez / 3.2f, 0.6f, 1.5f) : 1f;
        parpadeo -= dt;
        if (parpadeo <= 0f)
        {
            anim.Play("Parpadeo", 1, 0f);
            parpadeo = Random.value < 0.2f ? 0.35f : Random.Range(2f, 5f);
        }
    }
}
