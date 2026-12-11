using UnityEngine;

/// <summary>Estado global del juego (menu, pausa) y ajustes guardados del jugador.</summary>
public static class Juego
{
    /// <summary>Menu de titulo o pausa abiertos: el jugador y la camara no responden al teclado ni al raton.</summary>
    public static bool Bloqueado
    {
        // un cuadro de margen al cerrar el menu, para que la tecla de "Continuar" no haga saltar a Temayin
        get => bloqueado || Time.frameCount <= desbloqueo;
        set { if (bloqueado && !value) desbloqueo = Time.frameCount + 1; bloqueado = value; }
    }
    static bool bloqueado;
    static int desbloqueo;
    public static bool Pausado;

    public static float Volumen { get => PlayerPrefs.GetFloat("volumen", 0.8f); set { PlayerPrefs.SetFloat("volumen", value); AudioListener.volume = value; } }
    public static float Musica { get => PlayerPrefs.GetFloat("musica", 0.6f); set { PlayerPrefs.SetFloat("musica", value); SonidoUI.VolumenMusica = value; } }
    public static float Sensibilidad { get => PlayerPrefs.GetFloat("sensibilidad", 1f); set => PlayerPrefs.SetFloat("sensibilidad", value); }
    public static bool InvertirY { get => PlayerPrefs.GetInt("invertirY", 0) == 1; set => PlayerPrefs.SetInt("invertirY", value ? 1 : 0); }
    public static bool MostrarTren { get => PlayerPrefs.GetInt("hudTren", 1) == 1; set => PlayerPrefs.SetInt("hudTren", value ? 1 : 0); }

    public static void AplicarAjustes()
    {
        AudioListener.volume = Volumen;
        SonidoUI.VolumenMusica = Musica;
    }

    /// <summary>Argumento de linea de ordenes (p. ej. -guion archivo.txt).</summary>
    public static string Arg(string nombre)
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == nombre) return a[i + 1];
        return null;
    }

    public static bool EnPrueba => Arg("-guion") != null;
}
