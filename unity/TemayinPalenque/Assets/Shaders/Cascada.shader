Shader "Temayin/Cascada"
{
    // Cortina de agua: dos capas de chorros que bajan a distinta velocidad, bordes difuminados y espuma abajo.
    Properties
    {
        _Color ("Color base", Color) = (0.62, 0.93, 0.95, 0.65)
        _Chorros ("Chorros (alfa)", 2D) = "white" {}
        _Vel ("Velocidad capa 1 y 2", Vector) = (1.1, 1.7, 0, 0)
        _Brillo ("Brillo de los chorros", Float) = 1.15
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Chorros); SAMPLER(sampler_Chorros);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Chorros_ST, _Vel;
                float _Brillo;
            CBUFFER_END

            struct Atributos { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float niebla : TEXCOORD1; };

            Varyings vert(Atributos i)
            {
                Varyings o;
                o.cs = TransformObjectToHClip(i.pos.xyz);
                o.uv = i.uv;
                o.niebla = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                half a1 = SAMPLE_TEXTURE2D(_Chorros, sampler_Chorros, float2(i.uv.x * 1.0, i.uv.y * 3.0 + t * _Vel.x)).a;
                half a2 = SAMPLE_TEXTURE2D(_Chorros, sampler_Chorros, float2(i.uv.x * 1.6 + 0.37, i.uv.y * 2.2 + t * _Vel.y)).a;
                half bordes = smoothstep(0.0h, 0.12h, i.uv.x) * smoothstep(1.0h, 0.88h, i.uv.x);
                half abajo = smoothstep(0.25h, 0.0h, i.uv.y);                 // espuma blanca abajo
                half chorro = saturate(a1 + a2 * 0.8h);
                half3 luz = GetMainLight().color * 0.7h + SampleSH(half3(0, 1, 0)) * 0.6h;
                half3 col = lerp(_Color.rgb, half3(1, 1, 1), saturate(chorro * _Brillo + abajo)) * luz;
                half alfa = saturate(_Color.a + chorro * 0.5h + abajo * 0.4h) * bordes;
                col = MixFog(col, i.niebla);
                return half4(col, alfa);
            }
            ENDHLSL
        }
    }
}
