Shader "Temayin/Agua"
{
    // Agua estilizada: color segun la profundidad, espuma en la orilla, olas suaves,
    // reflejo del cielo con Fresnel y brillo del sol. Necesita la textura de profundidad de URP.
    Properties
    {
        _Somero ("Color somero", Color) = (0.30, 0.86, 0.80, 1)
        _Hondo ("Color hondo", Color) = (0.02, 0.36, 0.50, 1)
        _Espuma ("Color espuma", Color) = (1, 1, 1, 1)
        [Normal] _Normal ("Normal", 2D) = "bump" {}
        _Escala ("Escala de ondas", Float) = 0.12
        _Fuerza ("Fuerza de ondas", Float) = 0.55
        _Profundidad ("Profundidad del color", Float) = 2.6
        _BordeEspuma ("Ancho de la espuma", Float) = 0.4
        _Olas ("Altura de olas", Float) = 0.035
        _Flujo ("Flujo (x,z)", Vector) = (0, 0.06, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_Normal); SAMPLER(sampler_Normal);
            CBUFFER_START(UnityPerMaterial)
                half4 _Somero, _Hondo, _Espuma;
                float4 _Normal_ST, _Flujo;
                float _Escala, _Fuerza, _Profundidad, _BordeEspuma, _Olas;
            CBUFFER_END

            struct Atributos { float4 pos : POSITION; };
            struct Varyings { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 sp : TEXCOORD1; float niebla : TEXCOORD2; };

            Varyings vert(Atributos i)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(i.pos.xyz);
                float t = _Time.y;
                ws.y += (sin(ws.x * 0.7 + t * 1.3) + sin(ws.z * 0.9 + t * 1.1)) * _Olas;
                o.ws = ws;
                o.cs = TransformWorldToHClip(ws);
                o.sp = ComputeScreenPos(o.cs);
                o.niebla = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 f = _Flujo.xy * t;
                float2 uv1 = i.ws.xz * _Escala + float2(t * 0.02, t * 0.035) + f;
                float2 uv2 = i.ws.xz * _Escala * 1.73 - float2(t * 0.03, -t * 0.017) + f * 1.3;
                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_Normal, sampler_Normal, uv1));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_Normal, sampler_Normal, uv2));
                half2 d = (n1.xy + n2.xy) * _Fuerza;
                half3 N = normalize(half3(d.x, 1.0h, d.y));

                float2 suv = i.sp.xy / i.sp.w;
                float zEscena = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float zAgua = LinearEyeDepth(i.cs.z, _ZBufferParams);
                float prof = max(0.0, zEscena - zAgua);

                float3 V = GetWorldSpaceNormalizeViewDir(i.ws);
                half fres = pow(1.0h - saturate(dot(N, V)), 4.0h) * 0.85h + 0.04h;

                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half sombra = lerp(0.55h, 1.0h, L.shadowAttenuation);
                half3 col = lerp(_Somero.rgb, _Hondo.rgb, saturate(prof / _Profundidad));
                half difusa = saturate(dot(N, L.direction)) * 0.5h + 0.5h;
                col *= difusa * L.color * sombra * 0.8h + SampleSH(N) * 0.45h;

                half3 R = reflect(-V, N);
                half3 cielo = GlossyEnvironmentReflection(R, 0.04h, 1.0h);
                col = lerp(col, cielo, fres);
                half3 Hm = normalize(L.direction + V);
                col += pow(saturate(dot(N, Hm)), 260.0h) * 3.0h * L.color * L.shadowAttenuation;

                // espuma en la orilla y alrededor de lo que toca el agua
                half ruido = SAMPLE_TEXTURE2D(_Normal, sampler_Normal, i.ws.xz * 0.55 + t * 0.04).r;
                half esp = saturate((1.0h - saturate(prof / _BordeEspuma)) * 1.5h - ruido * 0.7h);
                col = lerp(col, _Espuma.rgb * (0.75h + 0.25h * difusa), esp * 0.9h);

                half alfa = saturate(lerp(0.5h, 0.93h, saturate(prof / _Profundidad)) + fres * 0.3h + esp);
                alfa *= saturate(prof * 6.0);              // sin linea dura donde toca la orilla
                col = MixFog(col, i.niebla);
                return half4(col, alfa);
            }
            ENDHLSL
        }
    }
}
