Shader "Marea Baja/Water"
{
    Properties
    {
        [NoScaleOffset] _Noise ("Noise", 2D) = "gray" {}
        _Shallow ("Shallow", Color) = (0.20, 0.62, 0.60, 1)
        _Foam ("Foam", Range(0, 1)) = 1
        _Deep ("Deep", Color) = (0.02, 0.17, 0.26, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-210" }
        Blend One OneMinusSrcAlpha
        ZWrite Off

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
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow;
                half4 _Deep;
                half _Foam;
            CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct Varyings { float4 position : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vertex(float4 position : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(position.xyz);
                output.position = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float Swell(float2 p)
            {
                float t = _Time.y;
                float broad = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * 0.018 + float2(0.006, -0.011) * t, 0).b;
                float mid = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * 0.055 + float2(-0.012, -0.016) * t, 0).r;
                float fine = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * 0.17 + float2(0.02, -0.03) * t, 1).g;
                return broad * 1.5 + mid * 0.7 + fine * 0.16;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float away = distance(input.positionWS, _WorldSpaceCameraPos);
                const float e = 0.35;
                float h = Swell(p);
                float2 slope = float2(h - Swell(p + float2(e, 0)), h - Swell(p + float2(0, e))) / e;
                float3 normal = normalize(float3(slope.x * 0.38, 1, slope.y * 0.38) * float3(saturate(35 / away) * 0.9 + 0.1, 1, saturate(35 / away) * 0.9 + 0.1));

                float scene = _TownNoPicture > 0.5 ? input.position.w + 3 : LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.position)), _ZBufferParams);
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float depth = max(0, scene - input.position.w) * lerp(1, view.y, 0.7);

                half deep = 1 - exp(-depth * 0.75);
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, saturate(deep * 0.75 + saturate(away / 90) * 0.35));
                half fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(normal, view)), 5);
                float3 ray = reflect(-view, normal);
                ray.y = abs(ray.y);
                half3 mirror = GlossyEnvironmentReflection(ray, 0.12, 1);

                // Foam that breathes on the shore and on the posts of the pier.
                float edge = depth + (SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * 0.11 + _Time.y * 0.012).r - 0.5) * 0.5 + sin(_Time.y * 0.8 + p.x * 0.12) * 0.12;
                half foam = smoothstep(0.34, 0.12, edge) * step(0.5, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * 0.45 + slope * 0.1).g + smoothstep(0.2, 0.0, edge) * 0.5);
                foam = max(foam, smoothstep(1.78, 2.15, h) * smoothstep(0.55, 0.8, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p * 0.6).g) * 0.35 * saturate(1 - away / 70));

                foam *= _Foam;
                InputData data = TownInput(input.positionWS, normal, input.position);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(body, half3(0.85, 0.90, 0.90), foam);
                surface.smoothness = lerp(0.9, 0.3, foam);
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                half3 lit = UniversalFragmentPBR(data, surface).rgb;
                half3 color = lerp(lit, mirror, fresnel * (1 - foam));
                half alpha = saturate(max(deep * 0.9 + 0.12, foam) + fresnel) * saturate(depth * 14);
                color = MixFog(color, data.fogCoord);
                return half4(color * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
