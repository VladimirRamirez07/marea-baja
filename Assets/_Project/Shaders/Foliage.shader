Shader "Marea Baja/Foliage"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (0.28, 0.5, 0.2, 1)
        _TipColor ("Tips", Color) = (0.5, 0.66, 0.28, 1)
        _Wind ("Wind", Range(0, 1)) = 0.35
    }

    HLSLINCLUDE
    #include "TownCommon.hlsl"
    CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        half4 _TipColor;
        half _Wind;
    CBUFFER_END
    struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 sway : TEXCOORD1; };
    struct Varyings { float4 position : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 shade : TEXCOORD2; };
    Varyings Vertex(Attributes input)
    {
        Varyings output;
        float3 p = TransformObjectToWorld(input.position.xyz);
        float gust = sin(_Time.y * 1.3 + p.x * 0.35 + p.z * 0.27) + 0.5 * sin(_Time.y * 3.1 + p.x * 1.7 + p.y);
        p += float3(0.7, 0.12 * sin(_Time.y * 4.3 + p.z * 3), 0.4) * gust * input.sway.x * _Wind * (0.25 + _TownWet * 0.5);
        output.positionWS = p;
        output.position = TransformWorldToHClip(p);
        output.normalWS = TransformObjectToWorldNormal(input.normal);
        output.shade = float3(input.uv, input.sway.y);
        return output;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            half4 Fragment(Varyings input) : SV_Target
            {
                half3 color = lerp(_BaseColor.rgb, _TipColor.rgb, input.shade.y * input.shade.y) * lerp(0.65, 1.2, input.shade.z);
                float3 normal = normalize(input.normalWS);
                InputData data = TownInput(input.positionWS, normal, input.position);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = color;
                surface.smoothness = 0.25 + 0.4 * _TownWet;
                surface.occlusion = lerp(0.5, 1, input.shade.y);
                surface.alpha = 1;
                half4 result = UniversalFragmentPBR(data, surface);
                // Sun that goes through the leaves.
                Light sun = GetMainLight(data.shadowCoord);
                result.rgb += color * sun.color * sun.shadowAttenuation * 0.22 * saturate(0.4 - dot(normal, sun.direction) * 0.6);
                result.rgb = MixFog(result.rgb, data.fogCoord);
                return half4(result.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target { return half4(normalize(input.normalWS), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half Fragment(Varyings input) : SV_Target { return input.position.z; }
            ENDHLSL
        }
    }
}
