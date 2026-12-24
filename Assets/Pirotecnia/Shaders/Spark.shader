Shader "Pirotecnia/Spark"
{
    // Chispas de ParticleSystem (billboard o estiradas), sin textura: núcleo casi blanco y halo del color
    // del vértice, como en Star.shader. En un quad estirado el círculo queda como una raya.
    // Mezcla aditiva sin HDR.
    Properties
    {
        _Core ("Núcleo blanco", Range(0,1)) = 0.6
        _Intensity ("Intensidad", Range(0,4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Blend One One, Zero One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Core;
                float _Intensity;
            CBUFFER_END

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
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv * 2.0 - 1.0;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r2 = dot(i.uv, i.uv);
                float halo = max(exp(-r2 * 4.5) - 0.0111, 0);
                float centre = smoothstep(0.34, 0.08, sqrt(r2));
                float3 color = i.color.rgb * i.color.a * _Intensity;
                float core = _Core * max(color.r, max(color.g, color.b));
                return half4(color * (halo * 0.9 + centre * 0.55) + core * centre, 1);
            }
            ENDHLSL
        }
    }
}
