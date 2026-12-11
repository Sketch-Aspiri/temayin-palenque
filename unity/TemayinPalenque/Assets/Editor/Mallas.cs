using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Primitivas con UV en metros (las texturas no se estiran) y guardado de mallas como assets.</summary>
public static class Mallas
{
    public const string CARPETA = "Assets/Generado/Mallas";
    static int contador;

    public static void Limpiar()
    {
        if (AssetDatabase.IsValidFolder(CARPETA)) AssetDatabase.DeleteAsset(CARPETA);
        Carpetas.Asegurar(CARPETA);
        contador = 0;
    }

    public static Mesh Guardar(Mesh m, string nombre)
    {
        m.name = nombre;
        AssetDatabase.CreateAsset(m, $"{CARPETA}/{contador++:0000}_{nombre}.asset");
        return m;
    }

    /// <summary>Caja de tamano s centrada en el origen; UV = metros / teja.</summary>
    public static Mesh Caja(Vector3 s, float teja = 2f)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        Vector3 h = s * 0.5f;
        void Cara(Vector3 nor, Vector3 u, Vector3 w, float lu, float lw)
        {
            int b = v.Count;
            Vector3 c = Vector3.Scale(nor, h);
            Vector3 du = u * (lu * 0.5f), dw = w * (lw * 0.5f);
            v.Add(c - du - dw); v.Add(c + du - dw); v.Add(c + du + dw); v.Add(c - du + dw);
            for (int i = 0; i < 4; i++) n.Add(nor);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(lu / teja, 0)); uv.Add(new Vector2(lu / teja, lw / teja)); uv.Add(new Vector2(0, lw / teja));
            tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }
        Cara(Vector3.right, Vector3.forward, Vector3.up, s.z, s.y);
        Cara(Vector3.left, Vector3.back, Vector3.up, s.z, s.y);
        Cara(Vector3.up, Vector3.right, Vector3.forward, s.x, s.z);
        Cara(Vector3.down, Vector3.right, Vector3.back, s.x, s.z);
        Cara(Vector3.forward, Vector3.left, Vector3.up, s.x, s.y);
        Cara(Vector3.back, Vector3.right, Vector3.up, s.x, s.y);
        var m = new Mesh();
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    /// <summary>Cilindro/cono a lo largo de Y, centrado; r0 abajo, r1 arriba.</summary>
    public static Mesh Cilindro(float r0, float r1, float alto, int lados = 12, bool tapas = true, bool plano = false)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        float per = 2f * Mathf.PI * Mathf.Max(r0, r1);
        float pend = (r0 - r1) / alto;
        for (int i = 0; i < lados; i++)
        {
            float a0 = i * 2f * Mathf.PI / lados, a1 = (i + 1) * 2f * Mathf.PI / lados;
            Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            int b = v.Count;
            v.Add(d0 * r0 + Vector3.down * alto / 2); v.Add(d1 * r0 + Vector3.down * alto / 2); v.Add(d1 * r1 + Vector3.up * alto / 2); v.Add(d0 * r1 + Vector3.up * alto / 2);
            Vector3 nn0 = (d0 + Vector3.up * pend).normalized, nn1 = (d1 + Vector3.up * pend).normalized;
            if (plano) { var nm = ((nn0 + nn1) * 0.5f).normalized; nn0 = nm; nn1 = nm; }
            n.Add(nn0); n.Add(nn1); n.Add(nn1); n.Add(nn0);
            float u0 = per * i / lados / 2f, u1 = per * (i + 1) / lados / 2f;
            uv.Add(new Vector2(u0, 0)); uv.Add(new Vector2(u1, 0)); uv.Add(new Vector2(u1, alto / 2f)); uv.Add(new Vector2(u0, alto / 2f));
            tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }
        if (tapas)
        {
            foreach (int s in new[] { -1, 1 })
            {
                float r = s > 0 ? r1 : r0;
                if (r <= 0.0001f) continue;
                int c = v.Count;
                v.Add(Vector3.up * s * alto / 2); n.Add(Vector3.up * s); uv.Add(Vector2.zero);
                for (int i = 0; i <= lados; i++)
                {
                    float a = i * 2f * Mathf.PI / lados;
                    v.Add(new Vector3(Mathf.Cos(a) * r, s * alto / 2, Mathf.Sin(a) * r)); n.Add(Vector3.up * s);
                    uv.Add(new Vector2(Mathf.Cos(a) * r / 2, Mathf.Sin(a) * r / 2));
                }
                for (int i = 0; i < lados; i++)
                    if (s > 0) tri.AddRange(new[] { c, c + i + 2, c + i + 1 }); else tri.AddRange(new[] { c, c + i + 1, c + i + 2 });
            }
        }
        var m = new Mesh();
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    /// <summary>Esfera facetada (icosaedro subdividido) con ruido opcional: copas, arbustos, rocas.</summary>
    public static Mesh Bola(int sub, float ruido, int semilla, bool plano = true)
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        var p = new List<Vector3> {
            new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t),
            new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1) };
        var f = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        for (int i = 0; i < p.Count; i++) p[i] = p[i].normalized;
        for (int s = 0; s < sub; s++)
        {
            var cache = new Dictionary<long, int>(); var nf = new List<int>();
            int Mid(int a, int b)
            {
                long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (cache.TryGetValue(k, out int r)) return r;
                p.Add(((p[a] + p[b]) * 0.5f).normalized); cache[k] = p.Count - 1; return p.Count - 1;
            }
            for (int i = 0; i < f.Count; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            f = nf;
        }
        var rnd = new System.Random(semilla);
        for (int i = 0; i < p.Count; i++) p[i] *= 1f + ((float)rnd.NextDouble() * 2f - 1f) * ruido;
        var m = new Mesh();
        if (plano)
        {
            var v = new List<Vector3>(); var tri = new List<int>(); var uv = new List<Vector2>();
            for (int i = 0; i < f.Count; i++) { v.Add(p[f[i]]); tri.Add(i); uv.Add(new Vector2(p[f[i]].x + p[f[i]].z, p[f[i]].y)); }
            m.SetVertices(v); m.SetUVs(0, uv);
            m.SetTriangles(tri, 0); m.RecalculateNormals();
        }
        else
        {
            m.SetVertices(p);
            m.SetTriangles(f, 0);
            var uv = new List<Vector2>(); foreach (var q in p) uv.Add(new Vector2(q.x + q.z, q.y)); m.SetUVs(0, uv);
            m.RecalculateNormals();
        }
        m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    /// <summary>Poligono convexo en el plano (z,y) extruido a lo ancho en x (nariz del tren).</summary>
    public static Mesh Extruir(Vector2[] perfil, float ancho)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        float hx = ancho / 2f;
        int N = perfil.Length;
        foreach (int s in new[] { -1, 1 })
        {
            int b = v.Count;
            for (int i = 0; i < N; i++) { v.Add(new Vector3(s * hx, perfil[i].y, perfil[i].x)); n.Add(Vector3.right * s); uv.Add(perfil[i] / 2f); }
            for (int i = 1; i < N - 1; i++) if (s > 0) tri.AddRange(new[] { b, b + i, b + i + 1 }); else tri.AddRange(new[] { b, b + i + 1, b + i });
        }
        for (int i = 0; i < N; i++)
        {
            Vector2 a = perfil[i], c = perfil[(i + 1) % N];
            Vector2 e = c - a; Vector3 nor = new Vector3(0, -e.x, e.y).normalized;
            int b = v.Count;
            v.Add(new Vector3(-hx, a.y, a.x)); v.Add(new Vector3(hx, a.y, a.x)); v.Add(new Vector3(hx, c.y, c.x)); v.Add(new Vector3(-hx, c.y, c.x));
            for (int k = 0; k < 4; k++) n.Add(nor);
            float l = e.magnitude;
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(ancho / 2, 0)); uv.Add(new Vector2(ancho / 2, l / 2)); uv.Add(new Vector2(0, l / 2));
            tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        var m = new Mesh();
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        // orientar caras hacia afuera segun el centroide
        Vector3 cen = Vector3.zero; foreach (var q in v) cen += q; cen /= v.Count;
        var t2 = m.triangles; var nn = m.normals;
        for (int i = 0; i < t2.Length; i += 3)
        {
            Vector3 fc = (v[t2[i]] + v[t2[i + 1]] + v[t2[i + 2]]) / 3f;
            Vector3 fn = Vector3.Cross(v[t2[i + 1]] - v[t2[i]], v[t2[i + 2]] - v[t2[i]]);
            if (Vector3.Dot(fn, fc - cen) < 0) (t2[i + 1], t2[i + 2]) = (t2[i + 2], t2[i + 1]);
        }
        m.triangles = t2;
        m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    /// <summary>Cuadricula horizontal (agua) de tamano sx por sz con celdas de 'celda' metros.</summary>
    public static Mesh Cuadricula(float sx, float sz, float celda)
    {
        int nx = Mathf.CeilToInt(sx / celda), nz = Mathf.CeilToInt(sz / celda);
        var v = new Vector3[(nx + 1) * (nz + 1)]; var uv = new Vector2[v.Length]; var tri = new int[nx * nz * 6];
        for (int j = 0, k = 0; j <= nz; j++) for (int i = 0; i <= nx; i++, k++) { v[k] = new Vector3(-sx / 2 + i * sx / nx, 0, -sz / 2 + j * sz / nz); uv[k] = new Vector2(v[k].x, v[k].z); }
        for (int j = 0, t = 0; j < nz; j++) for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i;
                tri[t++] = a; tri[t++] = a + nx + 1; tri[t++] = a + 1; tri[t++] = a + 1; tri[t++] = a + nx + 1; tri[t++] = a + nx + 2;
            }
        var m = new Mesh { indexFormat = IndexFormat.UInt32 };
        m.vertices = v; m.uv = uv; m.triangles = tri; m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    public static Mesh Quad(float w, float h)
    {
        var m = new Mesh();
        m.vertices = new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(-w / 2, h / 2, 0) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }
}

/// <summary>
/// Junta muchas piezas en una malla por material (pocas llamadas de dibujo) y crea los colisionadores de caja.
/// </summary>
public class Lote
{
    readonly Dictionary<Material, List<CombineInstance>> piezas = new();
    readonly Transform padre;
    readonly GameObject colisiones;
    static readonly Dictionary<string, Mesh> cache = new();

    public Lote(Transform padre, bool conColisiones = true)
    {
        this.padre = padre;
        if (conColisiones)
        {
            colisiones = new GameObject("Colisiones");
            colisiones.transform.SetParent(padre, false);
        }
    }

    public static void LimpiarCache() => cache.Clear();

    public void Agregar(Mesh m, Material mat, Vector3 pos, Quaternion rot, Vector3? escala = null)
    {
        if (!piezas.TryGetValue(mat, out var l)) piezas[mat] = l = new List<CombineInstance>();
        l.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(pos, rot, escala ?? Vector3.one) });
    }

    public void Caja(Vector3 tam, Vector3 pos, Material mat, float ry = 0f, float rx = 0f, float rz = 0f, bool col = true, float teja = 2f)
    {
        string k = $"{tam.x:F3}_{tam.y:F3}_{tam.z:F3}_{teja:F2}";
        if (!cache.TryGetValue(k, out var m)) cache[k] = m = Mallas.Caja(tam, teja);
        var rot = Quaternion.Euler(rx, ry, rz);
        Agregar(m, mat, pos, rot);
        if (col && colisiones != null) Colision(tam, pos, rot);
    }

    public void Colision(Vector3 tam, Vector3 pos, Quaternion rot)
    {
        if (colisiones == null) return;
        if (rot == Quaternion.identity)
        {
            var bc = colisiones.AddComponent<BoxCollider>(); bc.center = pos; bc.size = tam;
        }
        else
        {
            var go = new GameObject("c"); go.transform.SetParent(colisiones.transform, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            var bc = go.AddComponent<BoxCollider>(); bc.size = tam;
        }
    }

    public void Capsula(Vector3 centro, float radio, float alto)
    {
        if (colisiones == null) return;
        var c = colisiones.AddComponent<CapsuleCollider>();
        c.center = centro; c.radius = radio; c.height = Mathf.Max(alto, radio * 2f);
    }

    public void Cil(float r0, float r1, float alto, int lados, Material mat, Vector3 pos, Quaternion rot, Vector3? esc = null, bool plano = false)
    {
        string k = $"cil_{r0:F3}_{r1:F3}_{alto:F3}_{lados}_{plano}";
        if (!cache.TryGetValue(k, out var m)) cache[k] = m = Mallas.Cilindro(r0, r1, alto, lados, true, plano);
        Agregar(m, mat, pos, rot, esc);
    }

    public void Bola(int sub, float ruido, int semilla, Material mat, Vector3 pos, Quaternion rot, Vector3 esc)
    {
        string k = $"bola_{sub}_{ruido:F2}_{semilla % 6}";
        if (!cache.TryGetValue(k, out var m)) cache[k] = m = Mallas.Bola(sub, ruido, semilla % 6);
        Agregar(m, mat, pos, rot, esc);
    }

    public bool Vacio => piezas.Count == 0;

    public List<GameObject> Construir(string nombre, bool sombras = true, int capa = 0)
    {
        var res = new List<GameObject>();
        foreach (var kv in piezas)
        {
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.CombineMeshes(kv.Value.ToArray(), true, true);
            m.RecalculateBounds();
            Mallas.Guardar(m, nombre + "_" + kv.Key.name);
            var go = new GameObject(nombre + " · " + kv.Key.name);
            go.transform.SetParent(padre, false);
            go.layer = capa;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key;
            r.shadowCastingMode = sombras && kv.Key.renderQueue < 2500 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            res.Add(go);
        }
        piezas.Clear();
        if (colisiones != null) colisiones.layer = capa;
        return res;
    }
}

public static class Carpetas
{
    public static void Asegurar(string ruta)
    {
        string[] partes = ruta.Split('/');
        string acc = partes[0];
        for (int i = 1; i < partes.Length; i++)
        {
            string sig = acc + "/" + partes[i];
            if (!AssetDatabase.IsValidFolder(sig)) AssetDatabase.CreateFolder(acc, partes[i]);
            acc = sig;
        }
    }
}
