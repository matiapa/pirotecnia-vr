Shader "Pirotecnia/Star"
{
    // Un estallido entero en un draw. La malla la arma StarMesh; el movimiento es la misma fórmula
    // cerrada que Ballistics: vt = accel/k, p = vt·t + (v0 − vt)(1 − e^(−kt))/k. Mezcla aditiva sin HDR.
    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            // El alfa del destino no se toca: las capturas y el humo cuentan con él.
            Blend One One, Zero One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _T, _Speed, _Drag, _Life, _Trail, _Size, _Split, _StrobeHz, _Crackle, _ColorChange, _EmitDur, _EmitEnd, _Carrier;
            float _Jitter, _TrailWidth, _TrailBright, _SparkLife, _SparkSpread, _SparkInherit, _SparkSize, _SparkBright;
            float _CrossArms, _SplitRate, _Branch, _SplitSpeed, _SpinRadius, _SpinRate, _FlashSize, _HeadBright, _Seed;
            float3 _Accel, _Wind, _Inherited;
            float4 _ColorA, _ColorB, _FlashTint;

            #define KIND_HEAD 0
            #define KIND_TRAIL 1
            #define KIND_SPARK 2
            #define KIND_CRACKLE 3
            #define KIND_FLASH 4

            struct Attributes
            {
                float3 dir : POSITION;
                float4 rand : TEXCOORD0;
                float4 part : TEXCOORD1;   // u, x, y, tipo
                float4 extra : TEXCOORD2;  // azar de chispa, hija o número
                float2 flags : TEXCOORD3;  // usa colorB, apertura
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 color : TEXCOORD1;
                float3 coreKind : TEXCOORD2; // núcleo, tipo, medio segmento de la cápsula
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct Star
            {
                float3 dirWS;
                float3 origin;
                float speed, life, child, phase;
            };

            float Hash(float n) { return frac(sin(n * 12.9898 + _Seed * 78.233) * 43758.5453); }
            float3 Hash3(float n) { return float3(Hash(n), Hash(n + 19.19), Hash(n + 47.77)); }

            float3 Ballistic(float3 v0, float k, float3 accel, float t)
            {
                if (k < 0.01) return v0 * t + accel * (0.5 * t * t);
                float3 vt = accel / k;
                return vt * t + (v0 - vt) * ((1.0 - exp(-k * t)) / k);
            }

            // Las cuatro hijas se abren en cruz, perpendiculares a la dirección de la estrella.
            float3 SplitOffset(Star s, float t)
            {
                if (_Split <= 0 || t <= _Split) return 0;
                float3 n = normalize(s.dirWS + float3(1e-4, 0, 0));
                float3 a = normalize(cross(n, float3(0.31, 0.9, 0.29)));
                float3 b = cross(n, a);
                float roll = s.phase * 1.5708;
                float3 a2 = a * cos(roll) + b * sin(roll);
                float3 b2 = b * cos(roll) - a * sin(roll);
                float3 side = s.child < 0.5 ? a2 : s.child < 1.5 ? -a2 : s.child < 2.5 ? b2 : -b2;
                return side * (_SplitSpeed * (1.0 - exp(-_SplitRate * (t - _Split))) / _SplitRate);
            }

            float3 StarPos(Star s, float t)
            {
                t = max(t, 0);
                float3 v0 = s.dirWS * s.speed + _Inherited;
                float3 p = s.origin + Ballistic(v0, _Drag, _Accel, t);
                p += SplitOffset(s, t);
                if (_SpinRadius > 0)
                {
                    float angle = _SpinRate * t + s.phase * 6.2832;
                    // El giro se cierra hacia el final: la espiral termina en punta y no en un aro.
                    float r = _SpinRadius * saturate(t * 2.5) * (1.0 - 0.85 * smoothstep(0.45, 1.0, t / max(_Life, 0.1)));
                    p += float3(cos(angle), 0.35 * sin(angle), sin(angle)) * r;
                }
                return p;
            }

            // Color de una estrella según su edad: cambia de A a B y se enfría antes de apagarse.
            float3 StarColor(float tn, float useB)
            {
                float3 c = lerp(_ColorA.rgb, _ColorB.rgb, max(useB, smoothstep(_ColorChange - 0.07, _ColorChange + 0.07, tn)));
                return c * lerp(float3(1, 1, 1), float3(0.85, 0.5, 0.35), smoothstep(0.72, 1.0, tn));
            }

            float Fade(float t, float life) { return saturate((life - t) / (0.22 * life)); }

            // Ancho mínimo en pantalla: por debajo de ~1,2 px se ensancha y se baja el brillo, para que no titile.
            float MinRadius(float3 p, float radius, inout float bright)
            {
                float w = abs(TransformWorldToHClip(p).w);
                float pixel = 2.0 * w / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                float lowest = 0.7 * pixel;
                if (radius >= lowest) return radius;
                bright *= radius / lowest;
                return lowest;
            }

            // De cerca, lo pensado para verse a decenas de metros tapaba la pantalla entera: por debajo de `from` metros
            // conserva el tamaño en pantalla que tiene a esa distancia. Más lejos no cambia nada.
            float Near(float3 p, float from)
            {
                return clamp(distance(p, _WorldSpaceCameraPos) / from, 0.04, 1.0);
            }

            float3 Billboard(float3 p, float2 corner, float radius)
            {
                return p + (UNITY_MATRIX_V[0].xyz * corner.x + UNITY_MATRIX_V[1].xyz * corner.y) * radius;
            }

            float3 SideOf(float3 tangent, float3 p)
            {
                float3 side = cross(tangent, _WorldSpaceCameraPos - p);
                float len = length(side);
                return len > 1e-5 ? side / len : UNITY_MATRIX_V[0].xyz;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.uv = v.part.yz;
                o.color = 0;
                o.coreKind = float3(0, v.part.w, 0);
                o.positionCS = float4(0, 0, 0, 1);

                int kind = (int)(v.part.w + 0.5);
                float r1 = frac(v.rand.x + _Seed), r2 = frac(v.rand.y + _Seed * 1.7);
                float r3 = frac(v.rand.z + _Seed * 2.3), r4 = frac(v.rand.w + _Seed * 3.1);

                Star s;
                s.origin = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                s.dirWS = mul((float3x3)UNITY_MATRIX_M, v.dir);
                s.speed = _Speed * (1.0 + (r1 - 0.5) * _Jitter);
                s.life = _Carrier > 0.5 ? _Life : _Life * (0.74 + 0.26 * r2);
                s.child = v.extra.w;
                // Los brazos de un giratorio salen repartidos parejo (lo arma StarMesh).
                s.phase = r3;
                float t = _T;
                if (t <= 0) return o;

                float headEnd = min(s.life, _Carrier > 0.5 ? _EmitEnd : s.life);
                // Antes de abrirse, las hijas van juntas: no suman cuatro veces.
                float together = (_Split > 0 && t < _Split) ? 0.3 : 1.0;
                float strobe = 1.0;
                if (_StrobeHz > 0 && t > 0.35) strobe = step(frac(t * _StrobeHz * (0.92 + 0.16 * r1) + r4), 0.34);

                float3 p = 0;
                float bright = 1;

                if (kind == KIND_HEAD)
                {
                    if (t >= headEnd) return o;
                    p = StarPos(s, t);
                    float tn = t / s.life;
                    bright = Fade(t, headEnd) * together * strobe * _HeadBright;
                    // Las crepitantes ya titilan cuando pasan al dorado.
                    if (_Crackle > 0 && tn > _ColorChange) bright *= 0.35 + 0.9 * step(0.5, Hash(floor(t * 16.0) + r3 * 53.0));
                    float radius = _Size * (0.85 + 0.3 * r4);
                    if (_StrobeHz > 0) radius *= 1.35;
                    if (_Carrier > 0.5) radius *= 1.45;
                    radius = MinRadius(p, radius * Near(p, 30.0), bright);
                    o.color = StarColor(tn, v.flags.x) * bright;
                    o.coreKind.x = (0.25 + 0.6 * saturate(1.0 - t / 0.45) + (_StrobeHz > 0 ? 0.35 : 0)) * bright;
                    p = Billboard(p, v.part.yz, radius);
                }
                else if (kind == KIND_TRAIL)
                {
                    float u = v.part.x;
                    float ts = max(t - u * _Trail, 0);
                    float cut = min(ts, headEnd);
                    p = StarPos(s, cut);
                    float3 tangent = StarPos(s, cut + 0.02) - StarPos(s, cut - 0.02);
                    float width = _Size * _TrailWidth * (1.0 - 0.7 * u);
                    bright = (1.0 - u) * _TrailBright * together * (_StrobeHz > 0 ? 0 : 1);
                    bright *= ts < headEnd ? Fade(ts, headEnd) : 0;
                    bright *= saturate((headEnd + _Trail - t) / max(_Trail, 1e-3));
                    if (_CrossArms > 0.5 && t > _Split)
                    {
                        // Crossettes chicas: la estela es el brazo, del centro actual a la hija. Así se lee la cruz.
                        ts = min(t, headEnd);
                        float3 arm = SplitOffset(s, ts);
                        p = StarPos(s, ts) - arm * u;
                        tangent = arm;
                        width = _Size * _TrailWidth * (1.0 - 0.35 * u);
                        bright = t < headEnd ? Fade(t, headEnd) * lerp(1.0, 0.6, u) : 0;
                    }
                    if (_Branch > 0.5)
                    {
                        // De cerca las ramas se hacían tubos macizos: más finas y tenues. Desde 60 m, igual que siempre.
                        float near = 1.0 - smoothstep(25.0, 60.0, distance(p, _WorldSpaceCameraPos));
                        width *= 1.0 - 0.5 * near;
                        bright *= 1.0 - 0.3 * near;
                    }
                    // De cerca, trazo fino de núcleo claro y no una barra: hasta unos pocos píxeles de ancho.
                    float far = smoothstep(40.0, 60.0, distance(p, _WorldSpaceCameraPos));
                    width = lerp(min(width, distance(p, _WorldSpaceCameraPos) * 0.0042), width, far);
                    width = MinRadius(p, width, bright);
                    // En las ramas (palmera) la estela queda dorada: el otro color es sólo la punta.
                    o.color = StarColor(_Branch > 0.5 ? 0.0 : ts / s.life, v.flags.x) * bright;
                    o.coreKind.x = lerp((1.0 - u) * 0.6, saturate(1.0 - u * 4.0) * saturate(1.0 - t / 0.5) * 0.5, far) * bright;
                    p += SideOf(tangent, p) * (v.part.y * width);
                    // Las filas de las puntas se estiran un ancho: ahí el fragment redondea y apaga, sin corte recto.
                    if (u <= 0.0 || u >= 1.0) p += normalize(tangent + float3(0, 1e-5, 0)) * (u <= 0.0 ? width : -width);
                    o.uv = float2(v.part.y, u);
                }
                else if (kind == KIND_SPARK)
                {
                    float life = s.life;
                    float te = v.part.x * min(_EmitDur, life);
                    // Ramas: chispas parejas en distancia y no en tiempo, o se amontonan en la punta.
                    if (_Branch > 0.5) te = -log(1.0 - v.part.x * (1.0 - exp(-_Drag * life))) / _Drag;
                    float age = t - te;
                    float3 r = v.extra.xyz;
                    float lifeSpark = _SparkLife * (0.35 + 0.65 * frac(v.extra.w + _Seed));
                    if (age < 0 || age > lifeSpark || te > _EmitEnd) return o;

                    float3 born = StarPos(s, te);
                    float3 starVel = (StarPos(s, te + 0.02) - born) / 0.02;
                    float3 jitter = frac(r + _Seed * float3(1.3, 2.9, 4.1)) * 2.0 - 1.0;
                    float3 vel = jitter * _SparkSpread + starVel * _SparkInherit;
                    float3 fall = float3(0, -2.4, 0) + _Wind * 3.0;
                    float3 pNow = born + Ballistic(vel, 3.0, fall, age);
                    // De cerca (menos de 40 m) son brasas; de 60 en adelante, lo de siempre.
                    float far = smoothstep(40.0, 60.0, distance(pNow, _WorldSpaceCameraPos));
                    float3 pPrev = born + Ballistic(vel, 3.0, fall, max(age - lerp(0.022, 0.07, far), 0));
                    float k = age / lifeSpark;
                    // Las chispas titilan: es lo que da el aspecto de fuego y no de línea.
                    float flicker = 0.45 + 0.9 * step(0.45, Hash(floor(t * 22.0) + v.extra.x * 91.0));
                    bright = _SparkBright * (1.0 - k) * flicker * lerp(2.6, 1.0, far);
                    // De cerca el tamaño va en ángulo (unos pocos píxeles), se achican hasta casi nada y son desparejas.
                    float ember = min(_Size * _SparkSize, distance(pNow, _WorldSpaceCameraPos) * 0.0022)
                        * (1.0 - 0.7 * k) * (0.6 + 0.6 * frac(v.extra.w * 7.31));
                    float radius = lerp(ember, _Size * _SparkSize * (1.0 - 0.5 * k), far);
                    // La rama se afina hacia el origen.
                    if (_Branch > 0.5) radius *= 0.35 + 0.9 * v.part.x;
                    radius = MinRadius(pNow, radius, bright);
                    float3 along = pNow - pPrev;
                    float len = length(along);
                    float3 axis = len > 1e-4 ? along / len : UNITY_MATRIX_V[1].xyz;
                    float3 side = SideOf(axis, pNow);
                    // El quad es algo más grande que la chispa: el brillo llega a 0 antes del borde.
                    float quad = radius * 1.25;
                    float3 end = v.part.z > 0 ? pNow + axis * quad : pPrev - axis * quad;
                    p = end + side * (v.part.y * quad);
                    float stretch = 0.5 * length(pNow - pPrev) / max(quad, 1e-5);
                    o.uv = float2(v.part.y, v.part.z * (1.0 + stretch));
                    o.coreKind.z = stretch;
                    float tn = _Branch > 0.5 ? 0.0 : saturate(te / life);
                    float3 hot = _Carrier > 0.5 ? _ColorB.rgb : StarColor(tn, v.flags.x);
                    float3 usual = hot * lerp(float3(1, 1, 1), float3(0.8, 0.45, 0.25), k * k);
                    // Brasa: nace casi blanca, toma el color y se apaga en rojo oscuro.
                    float3 glowing = lerp(float3(1.0, 0.93, 0.68), hot, saturate(k * 3.5));
                    glowing = lerp(glowing, float3(0.6, 0.09, 0.02), smoothstep(0.5, 1.0, k));
                    o.color = lerp(glowing, usual, far) * bright;
                    o.coreKind.x = lerp(saturate(1.0 - k * 2.5) * 0.7, saturate(1.0 - k * 5.0) * 0.35, far) * bright;
                }
                else if (kind == KIND_CRACKLE)
                {
                    float index = v.extra.w;
                    bool loose = index < 0;
                    float3 r = frac(v.extra.xyz + _Seed * float3(3.7, 1.9, 5.3));
                    float when, size;
                    if (loose)
                    {
                        // Portadores: una nube de chasquidos alrededor de donde terminó el cometa.
                        if (r4 > _Crackle || _EmitEnd < _Life) return o;
                        when = _Life - 0.15 + v.part.x * 0.9;
                        float3 centre = StarPos(s, _Life - 0.1 + v.part.x * 0.15);
                        float3 dir = normalize(r * 2.0 - 1.0 + 1e-3);
                        p = centre + dir * (1.5 + 8.0 * r1) * saturate(0.4 + (t - _Life));
                        size = _Size * 1.3;
                    }
                    else
                    {
                        float count = 3.0 + floor(r2 * 3.99);
                        if (index >= count || r4 > _Crackle) return o;
                        when = s.life - 0.55 + v.part.x * 1.15;
                        p = StarPos(s, s.life) + (r * 2.0 - 1.0) * 2.4;
                        size = _Size * 2.0;
                    }
                    float age = t - when;
                    if (age < 0 || age > 0.15) return o;
                    bright = 1.0 - age / 0.15;
                    size = MinRadius(p, size * Near(p, 30.0), bright);
                    o.color = lerp(_ColorB.rgb, float3(1, 0.85, 0.6), 0.35) * bright;
                    o.coreKind.x = bright;
                    p = Billboard(p, v.part.yz, size);
                }
                else
                {
                    if (t > 0.45) return o;
                    bright = exp(-t * 11.0) * saturate((0.45 - t) / 0.2);
                    o.color = lerp(_FlashTint.rgb, float3(1, 1, 1), 0.35) * bright;
                    o.coreKind.x = saturate(1.0 - t / 0.1) * 0.8;
                    p = Billboard(s.origin, v.part.yz, _FlashSize * Near(s.origin, 45.0) * saturate(0.35 + t * 6.0));
                }

                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int kind = (int)(i.coreKind.y + 0.5);
                float core = i.coreKind.x;
                float3 col;
                if (kind == KIND_TRAIL)
                {
                    float x = i.uv.x * i.uv.x;
                    // Distancia a cada punta medida en medios anchos, a partir de las derivadas de pantalla.
                    float perHalfWidth = fwidth(i.uv.x) / max(fwidth(i.uv.y), 1e-5);
                    float tip = saturate(1.0 - min(i.uv.y, 1.0 - i.uv.y) * perHalfWidth * 0.5);
                    float fall = saturate(1.0 - x - tip * tip);
                    col = i.color * (fall * fall) + core * saturate(1.0 - (x + tip * tip) * 6.0);
                }
                else if (kind == KIND_SPARK)
                {
                    // Redonda: distancia al segmento de la cápsula, en radios.
                    float past = max(abs(i.uv.y) - i.coreKind.z, 0.0);
                    float glow = saturate(1.0 - (i.uv.x * i.uv.x + past * past) * 1.2);
                    glow *= glow;
                    col = i.color * (glow * 1.15) + core * glow * glow;
                }
                else
                {
                    float r2 = dot(i.uv, i.uv);
                    if (kind == KIND_FLASH)
                    {
                        float g = max(exp(-r2 * 4.0) - 0.018, 0);
                        col = i.color * g + core * max(exp(-r2 * 22.0) - 0.002, 0);
                    }
                    else
                    {
                        // Núcleo casi blanco y halo de color dentro del mismo quad: ese es el resplandor.
                        float halo = max(exp(-r2 * 4.5) - 0.0111, 0);
                        float centre = smoothstep(0.34, 0.08, sqrt(r2));
                        col = i.color * (halo * 0.9 + centre * 0.55) + core * centre;
                        if (kind == KIND_CRACKLE)
                        {
                            float2 a = abs(i.uv);
                            float cross_ = saturate(1.0 - a.x * 9.0) * (1.0 - a.y) + saturate(1.0 - a.y * 9.0) * (1.0 - a.x);
                            col += i.color * saturate(cross_);
                        }
                    }
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
