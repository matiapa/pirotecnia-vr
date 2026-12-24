Shader "Pirotecnia/NightSky"
{
    Properties
    {
        _Zenith ("Cenit", Color) = (0.004,0.008,0.022,1)
        _Horizon ("Horizonte", Color) = (0.022,0.026,0.05,1)
        _Glow ("Resplandor del pueblo", Color) = (0.07,0.04,0.018,1)
        _StarBright ("Estrellas", Range(0,3)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox" }
        Pass
        {
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Zenith, _Horizon, _Glow;
            float _StarBright;

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float Stars(float3 d, float scale, float density)
            {
                float3 p = d * scale;
                float3 cell = floor(p);
                float h = Hash(cell);
                if (h < 1 - density) return 0;
                float3 offset = float3(Hash(cell + 7), Hash(cell + 13), Hash(cell + 29)) * 0.5 + 0.25;
                float dist = length(p - cell - offset);
                return smoothstep(0.22, 0.04, dist) * (0.25 + 0.75 * Hash(cell + 41));
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 col = lerp(_Horizon.rgb, _Zenith.rgb, pow(up, 0.45));
                col += _Glow.rgb * pow(1 - up, 6);

                // Vía Láctea: una banda inclinada, tenue y con grumos.
                float3 axis = normalize(float3(0.55, 0.35, -0.75));
                float band = exp(-pow(dot(d, axis) * 4.2, 2));
                float cloud = Noise(d * 7) * 0.45 + Noise(d * 19) * 0.33 + Noise(d * 47) * 0.22;
                col += float3(0.006, 0.007, 0.011) * band * smoothstep(0.15, 0.95, cloud);

                float horizonFade = smoothstep(0.02, 0.25, d.y);
                float stars = Stars(d, 90, 0.035) + Stars(d, 190, 0.03 + band * 0.07) * 0.55;
                col += float3(0.85, 0.9, 1) * stars * horizonFade * _StarBright * 0.6;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
