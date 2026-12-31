Shader "Ducks/Surface"
{
    Properties
    {
        [NoScaleOffset] _Waves ("Waves", 2D) = "gray" {}
        _Tint ("Water colour", Color) = (0.35, 0.85, 0.95, 0.35)
        _Shine ("Shine", Color) = (1, 1, 1, 0.55)
        _Speed ("Speed", Float) = 0.03
        _Size ("Width, depth, corner", Vector) = (7, 10, 1, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Waves); SAMPLER(sampler_Waves);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint, _Shine;
                float4 _Size;
                float _Speed;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 place : TEXCOORD0;
                float2 local : TEXCOORD1;
            };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(position);
                o.position = TransformWorldToHClip(world);
                o.place = world.xz;
                o.local = position.xz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                half2 wave = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, i.place * 0.11 + float2(t * 0.8, t * 0.6)).rg
                           + SAMPLE_TEXTURE2D(_Waves, sampler_Waves, i.place * float2(0.07, 0.10) - float2(t * 0.5, t)).gr - 1;
                half shine = smoothstep(0.05h, 0.95h, dot(wave, half2(-0.55h, 0.83h)));

                float2 q = abs(i.local) - _Size.xy * 0.5 + _Size.z;
                float wall = length(max(q, 0)) + min(max(q.x, q.y), 0) - _Size.z;
                half foam = smoothstep(-0.055, -0.03, wall + wave.x * 0.03);

                half light = max(shine * _Shine.a, foam * 0.75h);
                return half4(lerp(_Tint.rgb, _Shine.rgb, light), _Tint.a + (1 - _Tint.a) * light);
            }
            ENDHLSL
        }
    }
}
