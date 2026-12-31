Shader "Ducks/Ice"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Red frost, green cracks, blue light", 2D) = "black" {}
        [NoScaleOffset] _Gloss ("Gloss ball", 2D) = "black" {}
        _Color ("Clear ice", Color) = (0.55, 0.88, 1, 0.34)
        _Frost ("Frost", Color) = (0.93, 0.99, 1, 0.9)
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

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Gloss); SAMPLER(sampler_Gloss);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Frost;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _Matches)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Input
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
            };

            Varyings Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.position = TransformObjectToHClip(v.position);
                o.normal = TransformWorldToViewDir(TransformObjectToWorldNormal(v.normal));
                o.uv = float3(v.uv, UNITY_ACCESS_INSTANCED_PROP(Props, _Matches));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 ice = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy).rgb;
                half4 gloss = SAMPLE_TEXTURE2D(_Gloss, sampler_Gloss, n.xy * 0.49 + 0.5);

                half crack = smoothstep(0.1h, 0.4h, ice.g - saturate((i.uv.z - 1) * 0.5h));
                half white = saturate(ice.r * _Frost.a + ice.b * 0.55h + crack);
                half4 color = lerp(_Color, half4(_Frost.rgb, 1), white);
                color.rgb += gloss.a * 0.12h;
                return half4(color.rgb * color.a + gloss.rgb * 0.7h, color.a);
            }
            ENDHLSL
        }
    }
}
