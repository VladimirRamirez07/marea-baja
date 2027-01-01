Shader "Marea Baja/Neon"
{
    Properties
    {
        // Red: letters. Green: glow of the letters. Blue: frame. Alpha: glow of the frame.
        [NoScaleOffset] _Sign ("Sign", 2D) = "black" {}
        [HDR] _Letters ("Letters", Color) = (1, 0.25, 0.55, 1)
        [HDR] _Frame ("Frame", Color) = (0.2, 0.85, 1, 1)
        _Flicker ("Flicker", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "TownCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Letters;
                half4 _Frame;
                half _Flicker;
            CBUFFER_END
            TEXTURE2D(_Sign); SAMPLER(sampler_Sign);

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vertex(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(position.xyz);
                output.position = TransformWorldToHClip(output.positionWS);
                output.uv = uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_Sign, sampler_Sign, input.uv);
                half beat = 1 - _Flicker * step(0.93, ValueNoise(float2(_Time.y * 9, 3))) * 0.8;
                half on = lerp(0.10, 1, _TownNight) * beat;
                half3 tube = mask.r * (_Letters.rgb * 2.6 + 0.9) + mask.b * (_Frame.rgb * 2.2 + 0.7);
                half3 glow = mask.g * _Letters.rgb * 0.55 + mask.a * _Frame.rgb * 0.4;
                half3 board = half3(0.018, 0.020, 0.026) + unity_AmbientSky.rgb * 0.05 + (mask.r + mask.b) * 0.12;
                half3 color = board + (tube + glow) * on;
                color = MixFog(color, InitializeInputDataFog(float4(input.positionWS, 1), 0));
                return half4(color, 1);
            }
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
            #include "TownCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Letters;
                half4 _Frame;
                half _Flicker;
            CBUFFER_END
            float4 Vertex(float4 position : POSITION) : SV_POSITION { return TransformObjectToHClip(position.xyz); }
            half Fragment(float4 position : SV_POSITION) : SV_Target { return position.z; }
            ENDHLSL
        }
    }
}
