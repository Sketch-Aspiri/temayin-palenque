using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Construye la escena Palenque completa por codigo y compila el ejecutable de Windows.
/// Uso: Unity -batchmode -executeMethod Construir.Todo
/// </summary>
public static class Construir
{
    public const string ESCENA = "Assets/Escenas/Palenque.unity";
    public const string CARGA = "Assets/Escenas/Carga.unity";
    public static string SalidaExe => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build/Temayin Palenque.exe"));
    const int CAPA_JUGADOR = 9;

    [MenuItem("Temayin/Construir escena")]
    public static void Escena()
    {
        Configurar.Todo();
        Texturas.Generar();
        Texturas.LimpiarMateriales();
        Mallas.Limpiar();
        Lote.LimpiarCache();
        Mat.Crear();

        var esc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var mundo = new GameObject("Mundo").transform;
        MundoSelva.Construir(mundo);
        MundoEstacion.Construir(mundo);
        var tren = MundoEstacion.Tren(mundo);

        Luz();
        var post = Post();
        var jugador = Jugador();
        var cam = Camara(jugador);
        jugador.camara = cam.transform;
        jugador.tren = tren;

        var monedas = new GameObject("Monedas").transform;
        Monedas(monedas, tren);
        Fauna_();
        var fx = Efectos_();
        var amb = new GameObject("Ambiente").AddComponent<Ambiente>();
        amb.cascada = MundoSelva.CascadaT; amb.rio = MundoSelva.RioT.ToArray();
        var hud = HUD(jugador, cam, tren);
        Cinematica_(hud, jugador, cam, post);
        var guion = new GameObject("Guion").AddComponent<Guion>();
        guion.jugador = jugador; guion.camara = cam; guion.tren = tren;

        Carpetas.Asegurar("Assets/Escenas");
        EditorSceneManager.SaveScene(esc, ESCENA);
        EscenaCarga();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(CARGA, true), new EditorBuildSettingsScene(ESCENA, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("ESCENA OK");
    }

    public static void Compilar()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SalidaExe));
        var op = new BuildPlayerOptions
        {
            scenes = new[] { CARGA, ESCENA },
            locationPathName = SalidaExe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var rep = BuildPipeline.BuildPlayer(op);
        Debug.Log($"BUILD {rep.summary.result} {rep.summary.totalSize / 1048576f:F1} MB errores={rep.summary.totalErrors} -> {SalidaExe}");
        if (rep.summary.result != BuildResult.Succeeded) EditorApplication.Exit(2);
    }

    public static void Todo() { Escena(); Compilar(); }

    // ---------------- luz, cielo y posproceso ----------------
    static void Luz()
    {
        var sol = new GameObject("Sol").AddComponent<Light>();
        sol.type = LightType.Directional;
        sol.color = Texturas.C("#fff1d8");
        sol.intensity = 2.1f;
        sol.shadows = LightShadows.Soft;
        sol.shadowStrength = 0.85f;
        sol.transform.rotation = Quaternion.Euler(44f, 152f, 0f);
        var ud = sol.gameObject.AddComponent<UniversalAdditionalLightData>();

        var cielo = new Material(Shader.Find("Skybox/Procedural")) { name = "Cielo" };
        cielo.SetFloat("_SunSize", 0.035f);
        cielo.SetFloat("_SunSizeConvergence", 6f);
        cielo.SetFloat("_AtmosphereThickness", 0.75f);
        cielo.SetColor("_SkyTint", Texturas.C("#7fb4e8"));
        cielo.SetColor("_GroundColor", Texturas.C("#5d6f55"));
        cielo.SetFloat("_Exposure", 1.25f);
        AssetDatabase.CreateAsset(cielo, $"{Texturas.CARP_MAT}/Cielo.mat");
        RenderSettings.skybox = cielo;
        RenderSettings.sun = sol;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Texturas.C("#a9cbe8") * 1.05f;
        RenderSettings.ambientEquatorColor = Texturas.C("#93ae8e");
        RenderSettings.ambientGroundColor = Texturas.C("#4d5b3c");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Texturas.C("#b9d3d6");
        RenderSettings.fogDensity = 0.0062f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

        var probe = new GameObject("Reflejos del cielo").AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.cullingMask = 0;
        probe.size = new Vector3(400, 200, 400);
        probe.resolution = 128;
        probe.transform.position = new Vector3(0, 20, 0);
        probe.importance = 0;
    }

    static Volume Post()
    {
        var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(perfil, "Assets/Generado/Posproceso.asset");
        var tm = perfil.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
        var bl = perfil.Add<Bloom>(true); bl.intensity.Override(0.45f); bl.threshold.Override(1.05f); bl.scatter.Override(0.65f);
        var ca = perfil.Add<ColorAdjustments>(true); ca.postExposure.Override(0.15f); ca.contrast.Override(10f); ca.saturation.Override(2f);
        var vi = perfil.Add<Vignette>(true); vi.intensity.Override(0.22f); vi.smoothness.Override(0.45f);
        var wb = perfil.Add<WhiteBalance>(true); wb.temperature.Override(6f);
        foreach (var c in perfil.components) AssetDatabase.AddObjectToAsset(c, perfil);
        EditorUtility.SetDirty(perfil);
        var v = new GameObject("Posproceso").AddComponent<Volume>();
        v.isGlobal = true; v.sharedProfile = perfil;
        return v;
    }

    // ---------------- Temayin y camara ----------------
    static TemayinControl Jugador()
    {
        var go = new GameObject("Temayin");
        go.layer = CAPA_JUGADOR;
        go.transform.position = new Vector3(0f, 0.1f, 12f);
        go.transform.rotation = Quaternion.Euler(0, 180, 0);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Configurar.FBX);
        var modelo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(modelo, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        modelo.name = "Modelo";
        modelo.transform.SetParent(go.transform, false);
        modelo.transform.localScale = Vector3.one * 1.55f;
        modelo.transform.localRotation = Quaternion.identity;
        foreach (var t in modelo.GetComponentsInChildren<Transform>()) t.gameObject.layer = CAPA_JUGADOR;
        var b = new Bounds(); bool hay = false;
        foreach (var r in modelo.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = ShadowCastingMode.On;
            if (r is SkinnedMeshRenderer sk) { sk.updateWhenOffscreen = true; }
            if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
        }
        Debug.Log($"TEMAYIN bounds centro={b.center} tam={b.size}");
        Materiales(modelo, MAT_T, "Assets/Generado/Temayin");
        // apoya los pies en el piso
        modelo.transform.localPosition = new Vector3(0f, go.transform.position.y - b.min.y, 0f);
        var anim = modelo.GetComponent<Animator>() ?? modelo.AddComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Configurar.CTRL);
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        float alto = Mathf.Clamp(b.size.y * 0.92f, 1.1f, 2.2f);
        var cc = go.AddComponent<CharacterController>();
        cc.height = alto; cc.radius = Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) * 0.3f, 0.32f, 0.5f);
        cc.center = new Vector3(0f, alto / 2f + 0.02f, 0f);
        cc.stepOffset = 0.65f; cc.slopeLimit = 52f; cc.skinWidth = 0.04f; cc.minMoveDistance = 0f;
        var tc = go.AddComponent<TemayinControl>();
        tc.anim = anim;
        tc.suelo = ~((1 << CAPA_JUGADOR) | (1 << 2));
        return tc;
    }

    // colores de Blender (lineales) y acabado de cada material de Temayin
    static readonly Dictionary<string, (Color c, float suave, float metal, string tex)> MAT_T = new()
    {
        ["Pelaje"] = (new Color(0.9f, 0.36f, 0.025f), 0.3f, 0f, null),
        ["Crema"] = (new Color(1f, 0.85f, 0.6f), 0.25f, 0f, null),
        ["Manchas"] = (new Color(0.085f, 0.026f, 0.008f), 0.25f, 0f, null),
        ["Capa"] = (new Color(1f, 1f, 1f), 0.25f, 0f, "temayin_capa"),
        ["Boca_interior"] = (new Color(0.3f, 0.03f, 0.05f), 0.4f, 0f, null),
        ["Brillo_ojo"] = (new Color(1f, 1f, 1f), 0.9f, 0f, null),
        ["Dientes"] = (new Color(0.98f, 0.97f, 0.93f), 0.6f, 0f, null),
        ["Glifo_frente"] = (new Color(0.075f, 0.025f, 0.008f), 0.3f, 0f, null),
        ["Iris"] = (new Color(0.3f, 0.11f, 0.025f), 0.85f, 0f, null),
        ["Iris_borde"] = (new Color(0.06f, 0.025f, 0.01f), 0.85f, 0f, null),
        ["Lengua"] = (new Color(0.95f, 0.4f, 0.45f), 0.5f, 0f, null),
        ["Lineas_oscuras"] = (new Color(0.1f, 0.04f, 0.015f), 0.2f, 0f, null),
        ["Nariz"] = (new Color(0.16f, 0.05f, 0.035f), 0.7f, 0f, null),
        ["Ojo_blanco"] = (new Color(0.97f, 0.96f, 0.94f), 0.85f, 0f, null),
        ["Oreja_interior"] = (new Color(1f, 0.8f, 0.62f), 0.2f, 0f, null),
        ["Oro"] = (new Color(1f, 0.72f, 0.22f), 0.72f, 0.95f, null),
        ["Oro_grabado"] = (new Color(0.8f, 0.5f, 0.1f), 0.55f, 0.9f, null),
        ["Parpado"] = (new Color(0.9f, 0.36f, 0.025f), 0.3f, 0f, null),
        ["Pupila"] = (new Color(0.01f, 0.008f, 0.006f), 0.9f, 0f, null),
    };

    internal static void Materiales(GameObject modelo, Dictionary<string, (Color c, float suave, float metal, string tex)> tabla, string CARP)
    {
        if (AssetDatabase.IsValidFolder(CARP)) AssetDatabase.DeleteAsset(CARP);
        Carpetas.Asegurar(CARP);
        var hechos = new Dictionary<string, Material>();
        foreach (var r in modelo.GetComponentsInChildren<Renderer>())
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                string n = ms[i] ? ms[i].name.Replace(" (Instance)", "") : "?";
                if (!hechos.TryGetValue(n, out var m))
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n };
                    if (tabla.TryGetValue(n, out var d))
                    {
                        m.SetColor("_BaseColor", d.c.gamma);
                        m.SetFloat("_Smoothness", d.suave); m.SetFloat("_Metallic", d.metal);
                        if (d.tex != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Temayin/Texturas/{d.tex}.png"));
                    }
                    else
                    {
                        Debug.LogWarning("MATERIAL sin tabla: " + n);
                        if (ms[i]) { m.SetColor("_BaseColor", ms[i].HasProperty("_BaseColor") ? ms[i].GetColor("_BaseColor") : Color.white); m.SetTexture("_BaseMap", ms[i].HasProperty("_BaseMap") ? ms[i].GetTexture("_BaseMap") : null); }
                    }
                    AssetDatabase.CreateAsset(m, $"{CARP}/{n}.mat");
                    hechos[n] = m;
                }
                ms[i] = m;
            }
            r.sharedMaterials = ms;
        }
        Debug.Log("MATERIALES " + modelo.name + ": " + string.Join(", ", hechos.Keys));
    }

    static CamaraJugador Camara(TemayinControl j)
    {
        var go = new GameObject("Camara");
        go.tag = "MainCamera";
        var c = go.AddComponent<Camera>();
        c.fieldOfView = 55f; c.nearClipPlane = 0.1f; c.farClipPlane = 700f;
        c.clearFlags = CameraClearFlags.Skybox;
        var ud = go.AddComponent<UniversalAdditionalCameraData>();
        ud.renderPostProcessing = true;
        ud.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        ud.antialiasingQuality = AntialiasingQuality.Medium;
        go.AddComponent<AudioListener>();
        var cj = go.AddComponent<CamaraJugador>();
        cj.jugador = j;
        cj.choque = ~((1 << CAPA_JUGADOR) | (1 << 2));
        cj.choqueEnTren = cj.choque & ~(1 << MundoEstacion.CAPA_TECHO);
        go.transform.position = j.transform.position + new Vector3(0, 3, 8);
        return cj;
    }

    // ---------------- monedas ----------------
    static Mesh mMoneda;
    static void Moneda_(Transform padre, Vector3 p)
    {
        var go = new GameObject("Moneda");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = p;
        var cara = new GameObject("Cara"); cara.transform.SetParent(go.transform, false);
        cara.transform.localRotation = Quaternion.Euler(90, 0, 0);
        cara.AddComponent<MeshFilter>().sharedMesh = mMoneda;
        var r = cara.AddComponent<MeshRenderer>(); r.sharedMaterial = Mat.oro; r.shadowCastingMode = ShadowCastingMode.On;
        var sc = go.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.65f;
        go.AddComponent<Moneda>();
    }

    static void Monedas(Transform padre, Tren tren)
    {
        mMoneda = Mallas.Guardar(Mallas.Cilindro(0.36f, 0.36f, 0.09f, 20), "moneda");
        var R = new System.Random(7);
        float rr(float a, float b) => a + (float)R.NextDouble() * (b - a);
        void Add(float x, float z, float alto, float? baseY = null)
        {
            float y = baseY ?? AlturaEn(x, z);
            Moneda_(padre, new Vector3(x, y + alto, z));
        }
        // plaza
        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Add(Mathf.Cos(a) * 7f, 6f + Mathf.Sin(a) * 4f, 1f); }
        var P = MundoSelva.PYRS;
        var g = P[0];
        for (int i = 1; i < g.N; i += 4) Add(g.x, g.z + g.half0 - (i + 0.5f) * g.Tread, 1f);
        Add(g.x, g.z + g.Bcz + g.Bhz + 1.2f, 1f);
        Add(g.x - g.HalfTop + 0.6f, g.z + g.HalfTop - 0.6f, 1f); Add(g.x + g.HalfTop - 0.6f, g.z + g.HalfTop - 0.6f, 1f);
        foreach (var s in new[] { P[1], P[2] })
        {
            foreach (int i in new[] { 2, s.N - 2 }) Add(s.x, s.z + s.half0 - (i + 0.5f) * s.Tread, 1f);
            Add(s.x - s.HalfTop * 0.7f, s.z + s.HalfTop * 0.7f, 1f);
        }
        float px = 28f, pz = 20f;
        Add(px, pz + MundoSelva.PAL_HZ + 1, 1f); Add(px - 5, pz + 3, 1f); Add(px + 5, pz + 3, 1f);
        Add(px - MundoSelva.PAL_HX + 2.5f, pz - MundoSelva.PAL_HZ + 2.5f, 1f);
        for (int i = 0, n = 0; n < 6 && i < 3000; i++)
        {
            float x = rr(-68, 68), z = rr(-68, 68);
            if (MundoSelva.Ocupado(x, z, 2) || MundoSelva.CercaRio(x, z, 8) || Vector2.Distance(new Vector2(x, z), Geo.PC) < 36) continue;
            if (Physics.CheckSphere(new Vector3(x, AlturaEn(x, z) + 1f, z), 1.5f)) continue;
            Add(x, z, 1f); n++;
        }
        // cascada, meseta, vado, puente y estacion
        Add(Geo.PoolX - 3, Geo.POOL_Z + 2, 0.55f, Geo.WL); Add(Geo.PoolX + 3, Geo.POOL_Z - 1, 0.55f, Geo.WL); Add(Geo.FallX, Geo.FallZ + 3.2f, 0.55f, Geo.WL);
        Add((MundoSelva.ST_X0 + MundoSelva.ST_X1) / 2, Geo.CLIFF_Z + 0.4f, 1f, Geo.PLAT_H);
        Add(48, -66, 1f); Add(56, -72, 1f); Add(70, -63, 1f);
        var ps = MundoSelva.PIEDRAS;
        Add(ps[2].x, ps[2].y, 1f, ps[2].w); Add(ps[4].x, ps[4].y, 1f, ps[4].w);
        Add(Geo.RiverX(MundoSelva.BR_Z), MundoSelva.BR_Z, 1f, MundoSelva.BrDeck(Geo.RiverX(MundoSelva.BR_Z)));
        Add(-53, 25, 1f, 1f); Add(-50, 3, 1f, 1f); Add(-49.2f, 40, 1f, 1.45f);
        // dentro del tren (viajan con el)
        for (int c = 0; c < tren.coches; c++) Moneda_(tren.transform, new Vector3(0f, tren.piso + 1f, c * (tren.largoCoche + tren.hueco) + 7f));
    }

    static float AlturaEn(float x, float z)
    {
        Physics.SyncTransforms();
        float best = float.NegativeInfinity;
        foreach (var h in Physics.RaycastAll(new Vector3(x, 60f, z), Vector3.down, 120f))
            if (!h.collider.isTrigger) best = Mathf.Max(best, h.point.y);
        return float.IsNegativeInfinity(best) ? Geo.BaseH(x, z) : best;
    }

    // ---------------- fauna ----------------
    static GameObject Cubo(string n, Transform padre, Vector3 tam, Vector3 pos, Material m)
    {
        var go = new GameObject(n); go.transform.SetParent(padre, false); go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = Mallas.Guardar(Mallas.Caja(tam, 1f), n);
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
        return go;
    }

    static void Fauna_()
    {
        var f = new GameObject("Fauna").AddComponent<Fauna>();
        var R = new System.Random(11);
        var aves = new List<Fauna.Ave>();
        for (int i = 0; i < 7; i++)
        {
            var b = new GameObject("Guacamaya").transform; b.SetParent(f.transform, false);
            Cubo("cuerpo", b, new Vector3(0.28f, 0.28f, 0.75f), Vector3.zero, Mat.guacamaya);
            Cubo("cabeza", b, new Vector3(0.24f, 0.24f, 0.24f), new Vector3(0, 0.08f, 0.45f), Mat.guacamaya);
            Cubo("pico", b, new Vector3(0.1f, 0.12f, 0.14f), new Vector3(0, 0.03f, 0.62f), Mat.alaAmarilla);
            Cubo("cola", b, new Vector3(0.16f, 0.04f, 0.9f), new Vector3(0, -0.02f, -0.75f), Mat.alaAzul);
            var ai = new GameObject("alaI").transform; ai.SetParent(b, false); ai.localPosition = new Vector3(-0.14f, 0.05f, 0);
            var ad = new GameObject("alaD").transform; ad.SetParent(b, false); ad.localPosition = new Vector3(0.14f, 0.05f, 0);
            Cubo("pluma", ai, new Vector3(0.9f, 0.03f, 0.45f), new Vector3(-0.45f, 0, 0), Mat.alaAzul);
            Cubo("franja", ai, new Vector3(0.5f, 0.035f, 0.2f), new Vector3(-0.3f, 0, 0.08f), Mat.alaAmarilla);
            Cubo("pluma", ad, new Vector3(0.9f, 0.03f, 0.45f), new Vector3(0.45f, 0, 0), Mat.alaAzul);
            Cubo("franja", ad, new Vector3(0.5f, 0.035f, 0.2f), new Vector3(0.3f, 0, 0.08f), Mat.alaAmarilla);
            aves.Add(new Fauna.Ave { t = b, alaI = ai, alaD = ad, centro = new Vector3((float)R.NextDouble() * 80 - 40, 0, (float)R.NextDouble() * 80 - 40),
                radio = 14f + (float)R.NextDouble() * 22f, alto = 20f + (float)R.NextDouble() * 10f, vel = ((float)R.NextDouble() * 0.2f + 0.18f) * (R.Next(2) == 0 ? -1 : 1),
                ang = (float)R.NextDouble() * 6.28f, fase = (float)R.NextDouble() * 6f });
        }
        var mars = new List<Fauna.Mariposa>();
        var ala = Mallas.Guardar(Mallas.Quad(0.18f, 0.14f), "ala_mariposa");
        for (int i = 0; i < 14; i++)
        {
            float x, z;
            do { x = (float)R.NextDouble() * 120 - 60; z = (float)R.NextDouble() * 120 - 60; } while (Mathf.Abs(x - Geo.RiverX(z)) < 10 || MundoSelva.CercaEstacion(x, z, 0));
            var m = new GameObject("Mariposa").transform; m.SetParent(f.transform, false);
            var mat = i % 2 == 0 ? Mat.mariposa0 : Mat.mariposa1;
            var ai = new GameObject("alaI").transform; ai.SetParent(m, false);
            var ad = new GameObject("alaD").transform; ad.SetParent(m, false);
            foreach (var (p, s) in new[] { (ai, -1f), (ad, 1f) })
            {
                var w = new GameObject("ala"); w.transform.SetParent(p, false);
                w.transform.localPosition = new Vector3(s * 0.09f, 0, 0); w.transform.localRotation = Quaternion.Euler(90, 0, 0);
                w.AddComponent<MeshFilter>().sharedMesh = ala;
                var r = w.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            }
            mars.Add(new Fauna.Mariposa { t = m, alaI = ai, alaD = ad, casa = new Vector3(x, Geo.BaseH(x, z) + 1.2f, z), a = 0.3f + (float)R.NextDouble() * 0.4f, b = 0.25f + (float)R.NextDouble() * 0.4f, fase = (float)R.NextDouble() * 10f });
        }
        f.aves = aves.ToArray(); f.mariposas = mars.ToArray();
    }

    // ---------------- efectos ----------------
    static Efectos Efectos_()
    {
        var go = new GameObject("Efectos");
        var ps = new GameObject("Gotas").AddComponent<ParticleSystem>();
        ps.transform.SetParent(go.transform, false);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.playOnAwake = true; main.duration = 1f; main.maxParticles = 600;
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 1.2f; main.startColor = new Color(0.9f, 0.97f, 1f, 0.9f);
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = gr;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat.particula;
        var fx = go.AddComponent<Efectos>();
        fx.gotas = ps;
        var plano = new Mesh();
        plano.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
        plano.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        plano.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        plano.RecalculateNormals(); plano.RecalculateBounds();
        Mallas.Guardar(plano, "onda");
        var ondas = new List<Transform>();
        for (int i = 0; i < 12; i++)
        {
            var o = new GameObject("Onda"); o.transform.SetParent(go.transform, false);
            o.AddComponent<MeshFilter>().sharedMesh = plano;
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = Mat.onda; r.shadowCastingMode = ShadowCastingMode.Off;
            ondas.Add(o.transform);
        }
        fx.ondas = ondas.ToArray();
        return fx;
    }

    // ---------------- interfaz ----------------
    static Interfaz HUD(TemayinControl j, CamaraJugador cam, Tren tren)
    {
        var ev = new GameObject("EventSystem"); ev.AddComponent<EventSystem>(); ev.AddComponent<StandaloneInputModule>();
        var ui = new GameObject("Interfaz").AddComponent<Interfaz>();
        ui.jugador = j; ui.camara = cam; ui.tren = tren;
        return ui;
    }

    /// <summary>Cinematica de la historia: referencias y materiales de la utileria (Nicte, buhos, collar).</summary>
    static void Cinematica_(Interfaz ui, TemayinControl j, CamaraJugador cam, Volume post)
    {
        var c = ui.gameObject.AddComponent<Cinematica>();
        c.jugador = j; c.camara = cam; c.posproceso = post;
        c.sol = RenderSettings.sun;
        c.matSombra = Texturas.Lit("CineSombra", Texturas.C("#120c18"), null, 0.05f);
        c.matOjo = Texturas.Unlit("CineOjo", new Color(3.2f, 1.9f, 0.35f));
        c.matJade = Texturas.Unlit("CineJade", new Color(0.55f, 2.6f, 1.55f));
        c.matParticula = Mat.particula;
        c.modeloNicte = Nicte(ui.transform);
        ui.cinematica = c;
        Cap1Mundo.Construir_(ui, j, cam, post, c);
    }

    // colores de la princesa (lineales, los mismos de scripts/06_princesa.py)
    const string FBX_NICTE = "Assets/Nicte/Nicte.fbx";
    static readonly Dictionary<string, (Color c, float suave, float metal, string tex)> MAT_N = new()
    {
        ["N_Piel"] = (new Color(0.5f, 0.23f, 0.11f), 0.25f, 0f, null),
        ["N_Pelo"] = (new Color(0.018f, 0.01f, 0.008f), 0.45f, 0f, null),
        ["N_Huipil"] = (new Color(0.88f, 0.84f, 0.72f), 0.15f, 0f, null),
        ["N_Jade"] = (new Color(0.03f, 0.4f, 0.24f), 0.7f, 0f, null),
        ["N_Rojo"] = (new Color(0.48f, 0.035f, 0.045f), 0.25f, 0f, null),
        ["N_Oro"] = (new Color(1f, 0.72f, 0.22f), 0.72f, 0.95f, null),
        ["N_Ojo_blanco"] = (new Color(0.97f, 0.96f, 0.94f), 0.85f, 0f, null),
        ["N_Iris"] = (new Color(0.11f, 0.04f, 0.012f), 0.85f, 0f, null),
        ["N_Pupila"] = (new Color(0.01f, 0.008f, 0.006f), 0.9f, 0f, null),
        ["N_Brillo"] = (new Color(1f, 1f, 1f), 0.9f, 0f, null),
        ["N_Labios"] = (new Color(0.42f, 0.07f, 0.07f), 0.55f, 0f, null),
        ["N_Rubor"] = (new Color(0.62f, 0.17f, 0.12f), 0.2f, 0f, null),
        ["N_Petalo"] = (new Color(0.98f, 0.95f, 0.86f), 0.4f, 0f, null),
        ["N_Polen"] = (new Color(0.98f, 0.62f, 0.03f), 0.4f, 0f, null),
        ["N_Huarache"] = (new Color(0.2f, 0.085f, 0.025f), 0.25f, 0f, null),
    };

    /// <summary>La princesa Nicte, inactiva: la cinematica la copia cuando la necesita.</summary>
    static GameObject Nicte(Transform padre)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_NICTE);
        if (prefab == null) throw new FileNotFoundException("Falta " + FBX_NICTE + " (scripts/06_princesa.py)");
        var modelo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(modelo, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        modelo.name = "Nicte (modelo)";
        modelo.transform.SetParent(padre, false);
        modelo.transform.localScale = Vector3.one * 1.45f;
        foreach (var r in modelo.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
        Materiales(modelo, MAT_N, "Assets/Generado/Nicte");
        modelo.SetActive(false);
        return modelo;
    }

    /// <summary>Escena de arranque: solo la pantalla de carga, que luego abre Palenque.</summary>
    static void EscenaCarga()
    {
        var esc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Camara").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0;
        new GameObject("PantallaCarga").AddComponent<PantallaCarga>();
        EditorSceneManager.SaveScene(esc, CARGA);
    }
}
