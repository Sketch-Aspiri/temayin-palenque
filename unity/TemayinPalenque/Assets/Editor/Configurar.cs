using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Paso 1 del constructor: render URP, ajustes del jugador, importacion de Temayin.fbx
/// y el controlador de animaciones (Locomocion / Salto / Nado + capa de Parpadeo).
/// </summary>
public static class Configurar
{
    public const string FBX = "Assets/Temayin/Temayin.fbx";
    public const string CTRL = "Assets/Generado/Temayin.controller";
    public const string MASCARA = "Assets/Generado/Parpados.mask";
    public const string URP = "Assets/Generado/URP.asset";
    public const string RENDERER = "Assets/Generado/URP_Renderer.asset";

    public static void Todo()
    {
        Carpetas.Asegurar("Assets/Generado");
        Ajustes();
        Render();
        ImportarModelo();
        Controlador();
        AssetDatabase.SaveAssets();
        Debug.Log("CONFIGURAR OK");
    }

    static void Ajustes()
    {
        PlayerSettings.companyName = "Zona Oriente";
        PlayerSettings.productName = "Temayin Palenque";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SplashScreen.show = false;      // el juego tiene su propia pantalla de carga
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        // capa 8: techo del tren (la camara lo ignora cuando vas dentro)
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var capas = tm.FindProperty("layers");
        capas.GetArrayElementAtIndex(8).stringValue = "TechoTren";
        capas.GetArrayElementAtIndex(9).stringValue = "Jugador";
        tm.ApplyModifiedProperties();
    }

    static void Render()
    {
        var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RENDERER);
        if (rd == null)
        {
            rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rd, RENDERER);
        }
        rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        EditorUtility.SetDirty(rd);

        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(URP);
        if (asset == null)
        {
            asset = UniversalRenderPipelineAsset.Create(rd);
            AssetDatabase.CreateAsset(asset, URP);
        }
        asset.supportsCameraDepthTexture = true;
        asset.supportsCameraOpaqueTexture = false;
        asset.supportsHDR = true;
        asset.msaaSampleCount = 1;
        asset.shadowDistance = 85f;
        asset.shadowCascadeCount = 2;
        asset.renderScale = 1f;
        var so = new SerializedObject(asset);
        var ps = so.FindProperty("m_SoftShadowsSupported"); if (ps != null) ps.boolValue = true;
        var mr = so.FindProperty("m_MainLightShadowmapResolution"); if (mr != null) mr.intValue = 2048;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);

        GraphicsSettings.defaultRenderPipeline = asset;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
            QualitySettings.vSyncCount = 1;
            QualitySettings.shadowDistance = 85f;
        }
        QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true);
        AssetDatabase.SaveAssets();
    }

    static readonly string[] Bucles = { "Idle", "Walk", "Run", "Swim" };
    static readonly string[] Clips = { "Idle", "Walk", "Run", "Jump", "Swim", "Blink" };

    static void ImportarModelo()
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(FBX);
        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importAnimation = true;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.importBlendShapes = false;
        mi.importCameras = false; mi.importLights = false;
        mi.animationCompression = ModelImporterAnimationCompression.Optimal;
        mi.resampleCurves = true;
        mi.SaveAndReimport();

        var tomas = mi.defaultClipAnimations;
        var nuevos = new List<ModelImporterClipAnimation>();
        foreach (var t in tomas)
        {
            string nombre = Clips.FirstOrDefault(c => t.takeName == c || t.takeName.EndsWith("|" + c) || t.name == c) ?? t.name;
            t.name = nombre;
            t.loopTime = Bucles.Contains(nombre);
            t.loopPose = false;
            t.lockRootRotation = t.lockRootHeightY = t.lockRootPositionXZ = false;
            nuevos.Add(t);
            Debug.Log($"CLIP {t.takeName} -> {nombre} [{t.firstFrame}-{t.lastFrame}] bucle={t.loopTime}");
        }
        mi.clipAnimations = nuevos.ToArray();
        mi.SaveAndReimport();
    }

    public static AnimationClip Clip(string nombre) =>
        AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<AnimationClip>().FirstOrDefault(c => c.name == nombre && !c.name.StartsWith("__preview"));

    static void Controlador()
    {
        AssetDatabase.DeleteAsset(CTRL);
        AssetDatabase.DeleteAsset(MASCARA);

        // mascara de los parpados: solo esos huesos los mueve la capa de parpadeo
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
        var rutas = new List<string>();
        void Recorrer(Transform t, string ruta)
        {
            rutas.Add(ruta);
            foreach (Transform h in t) Recorrer(h, ruta.Length == 0 ? h.name : ruta + "/" + h.name);
        }
        Recorrer(modelo.transform, "");
        var mask = new AvatarMask();
        mask.transformCount = rutas.Count;
        int activos = 0;
        for (int i = 0; i < rutas.Count; i++)
        {
            mask.SetTransformPath(i, rutas[i]);
            string hoja = rutas[i].Contains("/") ? rutas[i].Substring(rutas[i].LastIndexOf('/') + 1) : rutas[i];
            bool lid = hoja.ToLower().StartsWith("lid");
            mask.SetTransformActive(i, lid);
            if (lid) activos++;
        }
        AssetDatabase.CreateAsset(mask, MASCARA);
        Debug.Log($"MASCARA parpados: {activos} huesos de {rutas.Count}");

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(CTRL);
        ctrl.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
        var sm = ctrl.layers[0].stateMachine;

        var loc = sm.AddState("Locomocion");
        var arbol = new BlendTree { name = "Locomocion", blendType = BlendTreeType.Simple1D, blendParameter = "Velocidad", useAutomaticThresholds = false };
        AssetDatabase.AddObjectToAsset(arbol, ctrl);
        arbol.AddChild(Clip("Idle"), 0f);
        arbol.AddChild(Clip("Walk"), 3.6f);
        arbol.AddChild(Clip("Run"), 7.6f);
        loc.motion = arbol;
        sm.defaultState = loc;
        sm.AddState("Salto").motion = Clip("Jump");
        sm.AddState("Nado").motion = Clip("Swim");

        ctrl.AddLayer("Parpadeo");
        var capas = ctrl.layers;
        capas[1].defaultWeight = 1f;
        capas[1].blendingMode = AnimatorLayerBlendingMode.Override;
        capas[1].avatarMask = mask;
        var sm2 = capas[1].stateMachine;
        var abierto = sm2.AddState("Abierto");
        var parp = sm2.AddState("Parpadeo");
        parp.motion = Clip("Blink");
        sm2.defaultState = abierto;
        var tr = parp.AddTransition(abierto);
        tr.hasExitTime = true; tr.exitTime = 1f; tr.duration = 0f;
        ctrl.layers = capas;
        EditorUtility.SetDirty(ctrl);
        foreach (var n in Clips) if (Clip(n) == null) Debug.LogError("FALTA CLIP " + n);
    }
}
