#ifndef PIROTECNIA_FLASH_INCLUDED
#define PIROTECNIA_FLASH_INCLUDED

// Destellos (los publica FlashLights): pos.w = 1/alcance², color ya lineal y con la intensidad.
float4 _FlashPos[4];
float4 _FlashColor[4];
// Faroles (los publica el mundo): pos.w = 1/alcance², color lineal con la intensidad.
float4 _LampPos[8];
float4 _LampColor[8];

float3 PointLight_(float4 lightPos, float4 lightColor, float3 posWS, float3 normalWS)
{
    float3 d = lightPos.xyz - posWS;
    float d2 = max(dot(d, d), 1e-4);
    // Envolvente suave: las caras que miran un poco para otro lado también reciben algo.
    float ndl = saturate((dot(normalWS, d * rsqrt(d2)) + 0.25) / 1.25);
    return lightColor.rgb * ndl / (1.0 + d2 * lightPos.w);
}

float3 FlashLighting(float3 posWS, float3 normalWS)
{
    float3 sum = 0;
    for (int i = 0; i < 4; i++) sum += PointLight_(_FlashPos[i], _FlashColor[i], posWS, normalWS);
    return sum;
}

float3 LampLighting(float3 posWS, float3 normalWS)
{
    float3 sum = 0;
    for (int i = 0; i < 8; i++) sum += PointLight_(_LampPos[i], _LampColor[i], posWS, normalWS);
    return sum;
}

// Para el humo, que no tiene normal.
float3 FlashGlow(float3 posWS)
{
    float3 sum = 0;
    for (int i = 0; i < 4; i++)
    {
        float3 d = _FlashPos[i].xyz - posWS;
        sum += _FlashColor[i].rgb / (1.0 + dot(d, d) * _FlashPos[i].w);
    }
    return sum;
}
#endif
