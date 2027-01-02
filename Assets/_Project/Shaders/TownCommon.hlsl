#ifndef MAREA_TOWN_COMMON
#define MAREA_TOWN_COMMON

// On a phone only water, puddles and glass reflect the sky. Everything else uses its average color.
#if defined(SHADER_API_MOBILE) && !defined(TOWN_MIRRORS)
#define _ENVIRONMENTREFLECTIONS_OFF
#endif

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Set by DayLight and RainView.
float _TownWet;    // 0 dry, 1 pouring
float _TownNight;  // 0 day, 1 night
float _TownNoPicture; // 1 on a phone that does not copy the depth nor the picture
float _TownLamps;  // 1 when the street lamps are on

float Hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float ValueNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + 1), f.x), f.y);
}

float Fbm(float2 p)
{
    #if defined(SHADER_API_MOBILE)
    return 0.5 + (ValueNoise(p) - 0.5) * 0.85;
    #else
    return ValueNoise(p) * 0.55 + ValueNoise(p * 2.13 + 7.1) * 0.29 + ValueNoise(p * 4.37 + 3.7) * 0.16;
    #endif
}

InputData TownInput(float3 positionWS, float3 normalWS, float4 positionCS)
{
    InputData data = (InputData)0;
    data.positionWS = positionWS;
    data.positionCS = positionCS;
    data.normalWS = normalWS;
    data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(positionWS);
    data.shadowCoord = TransformWorldToShadowCoord(positionWS);
    data.fogCoord = InitializeInputDataFog(float4(positionWS, 1), 0);
    data.bakedGI = SampleSH(normalWS);
    data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    data.shadowMask = half4(1, 1, 1, 1);
    return data;
}

#endif
