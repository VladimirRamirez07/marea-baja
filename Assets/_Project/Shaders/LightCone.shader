Shader "Marea Baja/Light Cone"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.72, 0.42, 1)
        _Strength ("Strength", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+50" }
        Blend One One
        ZWrite Off
        Cull Front
        ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "TownCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Strength;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 cameraOS : TEXCOORD1;
                float4 screen : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
            };

            Varyings Vertex(float4 position : POSITION)
            {
                Varyings output;
                output.positionOS = position.xyz;
                output.cameraOS = TransformWorldToObject(_WorldSpaceCameraPos);
                output.positionWS = TransformObjectToWorld(position.xyz);
                output.position = TransformWorldToHClip(output.positionWS);
                output.screen = ComputeScreenPos(output.position);
                return output;
            }

            // Adds the light found along the view ray inside a cone that points down from the origin.
            half4 Fragment(Varyings input) : SV_Target
            {
                float3 ray = input.positionOS - input.cameraOS;
                float far = length(ray);
                ray /= far;
                float scene = _TownNoPicture > 0.5 ? 1000 : LinearEyeDepth(SampleSceneDepth(input.screen.xy / input.screen.w), _ZBufferParams);
                float3 forward = -UNITY_MATRIX_V[2].xyz;
                float limit = scene / max(0.05, dot(normalize(input.positionWS - _WorldSpaceCameraPos), forward));
                far = min(far, limit);

                // The mesh is a cylinder of radius 1 and height 1: skip the empty part in front of it.
                float near = 0;
                float a = dot(ray.xz, ray.xz), b = dot(input.cameraOS.xz, ray.xz), c = dot(input.cameraOS.xz, input.cameraOS.xz) - 16;
                float root = b * b - a * c;
                if (c > 0 && root > 0) near = max(0, (-b - sqrt(root)) / max(a, 1e-4));
                float length = max(0, far - near);

                #if defined(SHADER_API_MOBILE)
                const int steps = 6;
                #else
                const int steps = 12;
                #endif
                float stride = length / steps;
                float jitter = InterleavedGradientNoise(input.position.xy, 0);
                float sum = 0;
                [unroll] for (int i = 0; i < steps; i++)
                {
                    float3 p = input.cameraOS + ray * (near + stride * (i + jitter));
                    float down = -p.y;
                    float radius = 0.16 + down * 0.82;
                    float edge = saturate(1 - dot(p.xz, p.xz) / (radius * radius));
                    sum += edge * edge * (down > 0 && down < 4 ? 1 : 0) / (0.35 + down * down * 0.55) * saturate((4 - down) * 0.6);
                }
                float glow = sum * stride * _Strength * 0.16 * _TownLamps * (1 + _TownWet * 0.8);
                return half4(_Color.rgb * glow, 0);
            }
            ENDHLSL
        }
    }
}
