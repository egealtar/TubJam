Shader "Ducks/Toy"
{
    Properties
    {
        [NoScaleOffset] _Faces ("Drawn faces", 2D) = "black" {}
        [NoScaleOffset] _Light ("Light ball", 2D) = "white" {}
        [NoScaleOffset] _Gloss ("Gloss ball", 2D) = "black" {}
        _Deep ("Colour in the shade", Range(0, 1.5)) = 0.8
        _Glow ("Light through the vinyl", Range(0, 1)) = 0.5
        _Shine ("Window shine", Range(0, 2)) = 0.9
        _Sheen ("Soft sheen", Range(0, 1)) = 0.2
        _Rim ("Rim light", Color) = (0.7, 0.9, 1, 0.4)
        _Bounce ("Light from the water", Color) = (0.2, 0.8, 0.9, 0.3)
        _Asleep ("Light on a sleeping duck", Color) = (0.88, 0.89, 0.92, 1)
        _Deeper ("Water over a sleeping duck, alpha is how much", Color) = (0.1, 0.7, 0.85, 0.5)
        _Sink ("How deep it sleeps", Float) = 0.08
        _Bob ("Bob: height, sway, speed", Vector) = (0.02, 0.05, 2, 0)
        _Foam ("Foam where it meets the water", Color) = (1, 1, 1, 0.8)
        _State ("Face, awake, flash, floating", Vector) = (0, 1, 0, 0)
        _Phase ("Phase", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Faces); SAMPLER(sampler_Faces);
            TEXTURE2D(_Light); SAMPLER(sampler_Light);
            TEXTURE2D(_Gloss); SAMPLER(sampler_Gloss);

            CBUFFER_START(UnityPerMaterial)
                half4 _Rim, _Bounce, _Asleep, _Deeper, _Foam;
                float4 _Bob;
                half _Deep, _Glow, _Shine, _Sheen, _Sink;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _State)
                UNITY_DEFINE_INSTANCED_PROP(float, _Phase)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Input
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 state : TEXCOORD2;
                float2 height : TEXCOORD3;
            };

            Varyings Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float4 state = UNITY_ACCESS_INSTANCED_PROP(Props, _State);
                float time = _Time.y * _Bob.z + UNITY_ACCESS_INSTANCED_PROP(Props, _Phase);
                float3 p = v.position;
                float2 sway = float2(sin(time * 0.83), cos(time * 0.61)) * _Bob.y * state.w;
                p += float3(sway.x * p.y, sin(time) * _Bob.x * state.w - sway.x * p.x - sway.y * p.z - (1 - state.y) * _Sink, sway.y * p.y);

                Varyings o;
                float3 world = TransformObjectToWorld(p);
                o.position = TransformWorldToHClip(world);
                o.normal = TransformWorldToViewDir(TransformObjectToWorldNormal(v.normal));
                o.color = half4(v.color.rgb * v.color.rgb * (v.color.rgb * 0.305h + 0.682h) + v.color.rgb * 0.0125h, v.color.a);
                float drawn = step(1.5, v.uv.x);
                float2 cell = float2(fmod(state.x, 4), 1 - floor(state.x / 4));
                o.uv = drawn * (float2(v.uv.x - 2, v.uv.y) + cell) * float2(0.25, 0.5);
                o.state = state;
                o.height = float2(world.y, lerp(v.uv.x, 1, drawn));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float2 ball = n.xy * 0.49 + 0.5;
                half4 face = SAMPLE_TEXTURE2D(_Faces, sampler_Faces, i.uv);
                half3 light = SAMPLE_TEXTURE2D(_Light, sampler_Light, ball).rgb * 1.1h;
                half4 gloss = SAMPLE_TEXTURE2D(_Gloss, sampler_Gloss, ball);

                half open = lerp(0.45h, 1.0h, i.color.a);
                light *= open;
                half3 paint = lerp(i.color.rgb, face.rgb, face.a);
                half3 color = pow(max(paint, 0.002h), 1 + _Deep * saturate(1 - light.g)) * lerp(light, max(light, 1), paint * _Glow);

                half asleep = 1 - i.state.y;
                color *= lerp(1, _Asleep.rgb, asleep);

                half edge = 1 - saturate(n.z);
                color += _Rim.rgb * (_Rim.a * edge * edge * edge * open * saturate(n.y * 0.6h + 0.7h) * (1 - asleep * 0.5h));
                color += (gloss.rgb * _Shine * i.height.y + gloss.a * _Sheen) * open * (1 - asleep * 0.55h);

                color += _Bounce.rgb * (_Bounce.a * i.state.w * saturate(-n.y) * saturate(1 - i.height.x * 3.2));

                color = lerp(color, _Deeper.rgb, asleep * _Deeper.a * i.state.w * saturate(1 - i.height.x * 2.4));

                half wet = i.state.w * _Foam.a * saturate(1 - abs(i.height.x - 0.012) * 32);
                color = lerp(color, _Foam.rgb, wet);
                return half4(lerp(color, 1, i.state.z), 1);
            }
            ENDHLSL
        }
    }
}
