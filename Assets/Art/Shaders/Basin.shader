Shader "Ducks/Basin"
{
    Properties
    {
        [NoScaleOffset] _Tiles ("Tiles, two by two", 2D) = "white" {}
        [NoScaleOffset] _Caustics ("Light on the floor", 2D) = "black" {}
        [NoScaleOffset] _Waves ("Waves", 2D) = "gray" {}
        _Tint ("Water colour", Color) = (0.6, 0.95, 1, 1)
        _Deep ("Colour at the walls", Color) = (0.1, 0.55, 0.65, 1)
        _Glow ("Light colour", Color) = (0.7, 1, 0.95, 1)
        _Bend ("How much the waves bend the tiles", Float) = 0.06
        _Speed ("Speed", Float) = 0.03
        _Size ("Width, depth, corner", Vector) = (7, 10, 1, 0)
        _Offset ("Tile shift", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry-5" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Tiles); SAMPLER(sampler_Tiles);
            TEXTURE2D(_Caustics); SAMPLER(sampler_Caustics);
            TEXTURE2D(_Waves); SAMPLER(sampler_Waves);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint, _Deep, _Glow;
                float4 _Size, _Offset;
                float _Bend, _Speed;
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
                o.place = world.xz + _Offset.xy;
                o.local = position.xz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 wave = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, i.place * 0.17 + float2(t, -t * 0.7)).rg
                            + SAMPLE_TEXTURE2D(_Waves, sampler_Waves, i.place * 0.13 - float2(t * 0.8, t)).gr - 1;
                float2 p = i.place + wave * _Bend;
                half3 color = SAMPLE_TEXTURE2D(_Tiles, sampler_Tiles, p * 0.5).rgb * _Tint.rgb;

                half a = SAMPLE_TEXTURE2D(_Caustics, sampler_Caustics, p * 0.21 + float2(t, t * 0.4)).r;
                half b = SAMPLE_TEXTURE2D(_Caustics, sampler_Caustics, p.yx * 0.17 - float2(t * 0.6, t)).r;

                float2 q = abs(i.local + float2(-0.30, 0.22)) - _Size.xy * 0.5 + _Size.z;
                float wall = length(max(q, 0)) + min(max(q.x, q.y), 0) - _Size.z;
                half shade = smoothstep(-0.75, 0.15, wall);
                color = lerp(color, color * _Deep.rgb, shade);
                color += _Glow.rgb * (min(a, b) * 1.5h + (a + b) * 0.10h) * (1 - shade * 0.75h);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
