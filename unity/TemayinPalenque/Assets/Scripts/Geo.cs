using UnityEngine;

/// <summary>
/// Forma del mundo de Palenque: alturas del terreno, rio, poza, meseta de la cascada y nivel del agua.
/// La usan el constructor del mundo (editor) y el juego (nado), asi siempre coinciden.
/// </summary>
public static class Geo
{
    public const float LIMITE = 76f;          // a pie no se sale de +-76
    public const float TRK_X = -58f;          // eje de las vias (norte-sur)
    public const float CLIFF_Z = -56f, PLAT_X = 40f, PLAT_H = 9.5f;
    public const float WL = -0.35f, WU = 8.2f; // agua del rio/poza y del arroyo de la meseta
    public const float SWIM_D = 0.7f;         // profundidad a la que se empieza a nadar
    public const float POOL_Z = -47f, POOL_R = 9f;
    public static readonly Vector2 PC = new Vector2(0f, -8f);

    public static float RiverX(float z) => 60f + Mathf.Sin(z * 0.06f) * 5f;
    public static float PoolX => RiverX(POOL_Z);
    public static float FallX => RiverX(CLIFF_Z);
    public static float FallZ => CLIFF_Z - 0.8f;

    public static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    public static float BaseH(float x, float z)
    {
        float h = 1.6f * Mathf.Sin(x * 0.05f + 1.3f) * Mathf.Cos(z * 0.045f) + 0.9f * Mathf.Sin(x * 0.11f + z * 0.09f) + 0.45f * Mathf.Sin(z * 0.19f - x * 0.15f);
        h += 0.25f * Mathf.Sin(x * 0.37f + 0.7f) * Mathf.Sin(z * 0.41f + 1.9f);          // relieve fino
        h *= Smooth(34f, 50f, Vector2.Distance(new Vector2(x, z), PC));
        float e = Mathf.Max(0f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - 70f);
        float edge = 30f * (1f - Mathf.Exp(-e * e * 0.004f)) + e * 0.25f;   // lomas del borde (como e*e*0.12 cerca, acotadas lejos)
        // explanada de la estacion, con lomas a los lados de la via cerca de los tuneles
        float st = 1f - Smooth(10f, 15f, Mathf.Abs(x + 52f));
        float gap = Smooth(2.4f, 5f, Mathf.Abs(x - TRK_X));
        h = Mathf.Lerp(h, 0f, st) + edge * Mathf.Lerp(1f, gap, st) + st * gap * 10f * Smooth(58f, 68f, Mathf.Abs(z));
        // meseta con acantilado
        bool onPlat = z < CLIFF_Z && x > PLAT_X;
        if (onPlat) h = PLAT_H + 0.35f * Mathf.Sin(x * 0.3f) * Mathf.Cos(z * 0.25f) + edge;
        float d = Mathf.Abs(x - RiverX(z));
        if (onPlat) return Mathf.Lerp(h, 7.5f, 1f - Smooth(3f, 4.5f, d));
        // rio y poza al pie de la cascada
        float carve = (1f - Smooth(3.5f, 9f, d)) * (1f - Smooth(64f, 74f, z));
        float dp = Vector2.Distance(new Vector2(x, z), new Vector2(PoolX, POOL_Z));
        carve = Mathf.Max(carve, 1f - Smooth(POOL_R - 3f, POOL_R + 2f, dp));
        return Mathf.Lerp(h, Mathf.Lerp(-3.2f, -2.6f, Smooth(POOL_R - 4f, POOL_R, dp)), carve);
    }

    /// <summary>Nivel del agua en (x,z), o -infinito si ahi no hay agua.</summary>
    public static float WaterY(float x, float z)
    {
        if (z < CLIFF_Z) return x > PLAT_X && Mathf.Abs(x - RiverX(z)) < 4f ? WU : float.NegativeInfinity;
        if (z > 74f) return float.NegativeInfinity;
        bool cauce = Mathf.Abs(x - RiverX(z)) < 10.5f;
        bool poza = Vector2.Distance(new Vector2(x, z), new Vector2(PoolX, POOL_Z)) < POOL_R + 3f;
        return cauce || poza ? WL : float.NegativeInfinity;
    }
}
