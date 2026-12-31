Shader "Ducks/Ripple"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 0.5)
        _Rings ("Inner radius, spread, speed, thickness", Vector) = (0.62, 0.3, 0.45, 0.05)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-8" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Rings;
            CBUFFER_END

            struct Input
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 uv : TEXCOORD0;
            };

            Varyings Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float3 world = TransformObjectToWorld(v.position);
                float3 middle = TransformObjectToWorld(float3(0, 0, 0));
                o.position = TransformWorldToHClip(world);
                o.uv = float3(v.uv * 2 - 1, frac(middle.x * 0.37 + middle.z * 0.61));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv.xy);
                float grow = frac(_Time.y * _Rings.z + i.uv.z);
                half still = smoothstep(_Rings.w * 1.6, 0, abs(r - _Rings.x));
                half moving = smoothstep(_Rings.w, 0, abs(r - _Rings.x - grow * _Rings.y)) * (1 - grow) * 0.8h;
                return half4(_Color.rgb, _Color.a * saturate(still + moving));
            }
            ENDHLSL
        }
    }
}
