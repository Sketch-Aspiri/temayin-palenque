using UnityEngine;

/// <summary>
/// Entrada del jugador. Normalmente lee teclado y raton; las pruebas automaticas (Guion) pueden forzarla.
/// </summary>
public static class Entrada
{
    public static bool Forzado;
    public static Vector2 Mov;
    public static bool Correr;
    static int saltoFrame = -1;

    public static void ForzarSalto() => saltoFrame = Time.frameCount;

    public static Vector2 Movimiento
    {
        get
        {
            if (Forzado) return Mov;
            if (Juego.Bloqueado) return Vector2.zero;
            var v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }
    }

    public static bool Corriendo => Forzado ? Correr : !Juego.Bloqueado && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

    public static bool SaltoPulsado => saltoFrame == Time.frameCount || (!Forzado && !Juego.Bloqueado && Input.GetKeyDown(KeyCode.Space));
}
