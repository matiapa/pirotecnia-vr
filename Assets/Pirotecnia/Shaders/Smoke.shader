Shader "Pirotecnia/Smoke"
{
    // _Billboard 1: una nube del cielo (un quad que mira a la cámara, tamaño _Size).
    // _Billboard 0: partículas ya armadas en el mundo, con color de vértice.
    Properties
    {
        _Tint ("Color", Color) = (0.55,0.55,0.6,1)
        _Alpha ("Opacidad", Range(0,1)) = 0.3
        _Size ("Tamaño", Float) = 8
        _Seed ("Semilla", Float) = 0
        _Squash ("Aplastado", Float) = 1
        [Toggle] _Billboard ("Mirar a la cámara", Float) = 1
        _Ambient ("Ambiente nocturno", Color) = (0.12,0.13,0.18,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Flash.hlsl"

            float4 _Tint, _Ambient;
            float _Alpha, _Size, _Seed, _Billboard, _Squash;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 light : TEXCOORD1;
                float2 alpha : TEXCOORD2; // opacidad y altura sobre el piso
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS;
                float fade = 1, height = 1;
                if (_Billboard > 0.5)
                {
                    float3 center = TransformObjectToWorld(float3(0, 0, 0));
                    float2 c = (v.uv - 0.5) * _Size;
                    posWS = center + UNITY_MATRIX_V[0].xyz * c.x + UNITY_MATRIX_V[1].xyz * c.y * _Squash;
                    // Una nube no puede taparle la cara a nadie ni cortarse contra el piso.
                    fade = saturate((distance(center, _WorldSpaceCameraPos) - _Size * 0.25) / (_Size * 0.5));
                    // Se mide por píxel: con cuatro vértices, recortarla acá dejaba un borde recto a ras del piso.
                    height = posWS.y / (_Size * _Squash * 0.3);
                }
                else posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = v.uv;
                // El humo dispersa la luz: toma el color del destello, pero lavado.
                float3 glow = FlashGlow(posWS);
                glow = lerp(glow, dot(glow, float3(0.3, 0.6, 0.1)).xxx, 0.35);
                // Las nubes del cielo y la bruma se tienen que ver contra la noche aun sin destellos.
                o.light = (_Ambient.rgb * (_Billboard > 0.5 ? 8.0 : 1.0) + glow * (_Billboard > 0.5 ? 0.6 : 0.35)) * _Tint.rgb * v.color.rgb;
                o.alpha = float2(_Alpha * v.color.a * fade, height);
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.uv * 2 - 1;
                float2 q = i.uv * 3.2 + _Seed;
                float n = Noise(q) * 0.65 + Noise(q * 2.3 + 17) * 0.35;
                float a = smoothstep(0.0, 0.9, 1 - length(p) - (n - 0.5) * 0.8);
                return half4(i.light, a * saturate(n * n * 2.2) * i.alpha.x * saturate(i.alpha.y));
            }
            ENDHLSL
        }
    }
}
