// Flat colors stored in the vertices, so hundreds of small painted things share one material.
Shader "Marea Baja/Paint"
{
    Properties
    {
        _Wind ("Wind", Range(0, 1)) = 0
        _Glow ("Sun that goes through", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    HLSLINCLUDE
    #include "TownCommon.hlsl"
    CBUFFER_START(UnityPerMaterial)
        half _Wind;
        half _Glow;
        float _Cull;
    CBUFFER_END
    struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 sway : TEXCOORD1; };
    struct Varyings { float4 position : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; };

    Varyings Vertex(Attributes input)
    {
        Varyings output;
        float3 p = TransformObjectToWorld(input.position.xyz);
        float gust = sin(_Time.y * 1.3 + p.x * 0.35 + p.z * 0.27) + 0.5 * sin(_Time.y * 3.1 + p.x * 1.7 + p.y);
        p += float3(0.7, 0.12 * sin(_Time.y * 4.3 + p.z * 3), 0.4) * gust * input.sway.x * _Wind * (0.25 + _TownWet * 0.5);
        output.positionWS = p;
        output.position = TransformWorldToHClip(p);
        output.normalWS = TransformObjectToWorldNormal(input.normal);
        output.color = input.color;
        return output;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                InputData data = TownInput(input.positionWS, normal, input.position);
                half wet = _TownWet * saturate(normal.y * 0.6 + 0.4);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = input.color.rgb * lerp(1, 0.78, wet);
                surface.smoothness = max(input.color.a, wet * 0.6);
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                half4 result = UniversalFragmentPBR(data, surface);
                Light sun = GetMainLight(data.shadowCoord);
                result.rgb += input.color.rgb * sun.color * sun.shadowAttenuation * 0.22 * _Glow * saturate(0.4 - dot(normal, sun.direction) * 0.6);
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
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;

            Varyings ShadowVertex(Attributes input)
            {
                Varyings output = Vertex(input);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 light = normalize(_LightPosition - output.positionWS);
                #else
                float3 light = _LightDirection;
                #endif
                output.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS, normalize(output.normalWS), light)));
                return output;
            }

            half4 ShadowFragment(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment DepthFragment
            half DepthFragment(Varyings input) : SV_Target { return input.position.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment NormalFragment
            half4 NormalFragment(Varyings input) : SV_Target { return half4(normalize(input.normalWS), 0); }
            ENDHLSL
        }
    }
}
