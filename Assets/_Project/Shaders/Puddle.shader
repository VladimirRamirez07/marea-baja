Shader "Marea Baja/Puddle"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Noise", 2D) = "gray" {}
        _Amount ("Water left on a dry day", Range(0, 1)) = 0.32
    }
    SubShader
    {
        // Drawn after everything solid, so it can read the picture and reflect it.
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-200" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Offset -1, -1

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #define TOWN_MIRRORS
            #include "TownCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Amount;
            CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vertex(float4 position : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(position.xyz);
                output.position = TransformWorldToHClip(output.positionWS);
                return output;
            }

            // Follows the reflected ray over the picture until it goes behind something.
            half4 Reflected(float3 from, float3 ray, float jitter)
            {
                float length = 0.35;
                float3 at = from + ray * length * jitter;
                #if defined(SHADER_API_MOBILE)
                const int steps = 12;
                const float growth = 1.38;
                #else
                const int steps = 26;
                const float growth = 1.16;
                #endif
                [loop] for (int i = 0; i < steps; i++)
                {
                    at += ray * length;
                    length *= growth;
                    float4 clip = TransformWorldToHClip(at);
                    if (clip.w <= 0) break;
                    float2 uv = clip.xy / clip.w * 0.5 + 0.5;
                    #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1 - uv.y;
                    #endif
                    if (any(uv < 0) || any(uv > 1)) break;
                    float scene = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                    float behind = clip.w - scene;
                    if (behind > 0 && behind < length * 2.2 + 0.4)
                    {
                        float2 border = smoothstep(0, 0.12, uv) * smoothstep(0, 0.12, 1 - uv);
                        return half4(SampleSceneColor(uv), border.x * border.y);
                    }
                }
                return 0;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float ground = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * 0.052).r * 0.7 + SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * 0.21).g * 0.3;
                float level = lerp(_Amount + 0.24 * _TownNight, 0.64, _TownWet);
                half mask = smoothstep(1 - level, 1 - level + 0.05, ground);
                half damp = smoothstep(1 - level - 0.13, 1 - level + 0.02, ground);
                clip(damp - 0.01);

                // Rain rings and a little wind.
                float time = _Time.y;
                float2 ripple = (SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * 0.9 + time * 0.03).rg - 0.5) * 0.035;
                float2 cell = floor(p * 3), inside = frac(p * 3) - 0.5;
                float ring = frac(time * 1.3 + Hash21(cell));
                float2 center = inside - (float2(Hash21(cell + 3), Hash21(cell + 9)) - 0.5) * 0.5;
                float wave = sin((length(center) - ring * 0.45) * 60) * smoothstep(0.06, 0, abs(length(center) - ring * 0.45)) * (1 - ring);
                ripple += normalize(center + 1e-4) * wave * 0.22 * _TownWet;
                float3 normal = normalize(float3(ripple.x, 1, ripple.y));

                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 ray = reflect(-view, normal);
                ray.y = abs(ray.y);
                half fresnel = 0.06 + 0.94 * pow(1 - saturate(dot(normal, view)), 4);

                half3 sky = GlossyEnvironmentReflection(ray, 0.08, 1);
                half4 hit = mask > 0.05 && _TownNoPicture < 0.5 ? Reflected(input.positionWS, ray, InterleavedGradientNoise(input.position.xy, 0)) : 0;
                half3 mirror = lerp(sky, hit.rgb, hit.a);

                InputData data = TownInput(input.positionWS, normal, input.position);
                SurfaceData surface = (SurfaceData)0;
                surface.smoothness = lerp(0.62, 0.9, mask);
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                half3 shine = UniversalFragmentPBR(data, surface).rgb;

                half3 color = mirror * saturate(fresnel * 1.35 + 0.1) * mask + shine * lerp(0.35, 1, mask) * damp;
                half alpha = lerp(damp * 0.38, 0.55 + 0.4 * fresnel, mask);
                half fog = ComputeFogIntensity(data.fogCoord);
                return half4(color * fog, alpha * fog);
            }
            ENDHLSL
        }
    }
}
