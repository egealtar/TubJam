Shader "Ducks/Ice"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Whole, cracked and nearly broken ice, side by side", 2D) = "black" {}
        _Matches ("Matches until it breaks", Float) = 3
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-3" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define COLUMNS 4

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _Matches)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Input
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.position = TransformObjectToHClip(v.position);
                float column = clamp(3 - UNITY_ACCESS_INSTANCED_PROP(Props, _Matches), 0, 2);
                o.uv = float2((v.uv.x + column) / COLUMNS, v.uv.y);
                return o;
            }

            // The colors are already multiplied by alpha.
            half4 Frag(Varyings i) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            }
            ENDHLSL
        }
    }
}
