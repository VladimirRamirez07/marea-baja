Shader "Marea Baja/Town Sky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.25, 0.48, 0.78, 1)
        _HorizonColor ("Horizon", Color) = (0.80, 0.90, 0.94, 1)
        _GroundColor ("Ground", Color) = (0.45, 0.55, 0.58, 1)
        _DiscColor ("Sun or moon", Color) = (1, 0.95, 0.8, 1)
        _DiscDirection ("Direction of the disc", Vector) = (0, 1, 0, 0)
        _DiscSize ("Disc size", Range(0.001, 0.1)) = 0.03
        _Stars ("Stars", Range(0, 1)) = 0
        [NoScaleOffset] _Noise ("Cloud noise", 2D) = "black" {}
        _Clouds ("Clouds", Range(0, 1)) = 0.5
        _CloudColor ("Cloud light", Color) = (1, 1, 1, 1)
        _CloudShade ("Cloud shade", Color) = (0.6, 0.66, 0.74, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _DiscColor;
                float4 _DiscDirection;
                float _DiscSize;
                float _Stars;
                float _Clouds;
                half4 _CloudColor;
                half4 _CloudShade;
            CBUFFER_END
            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);

            struct Attributes
            {
                float4 position : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = TransformObjectToHClip(input.position.xyz);
                output.direction = input.position.xyz;
                return output;
            }

            float Hash(float3 cell)
            {
                return frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float height = direction.y;
                half3 color = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(height), 0.55));
                color = lerp(color, _GroundColor.rgb, saturate(-height * 12));

                float aligned = dot(direction, normalize(_DiscDirection.xyz));
                float edge = cos(_DiscSize);
                color += _DiscColor.rgb * pow(saturate(aligned), 60) * 0.22;
                color = lerp(color, _DiscColor.rgb, smoothstep(edge - 0.0002, edge + 0.0002, aligned));

                float3 grid = direction * 90;
                float star = Hash(floor(grid));
                float spot = smoothstep(0.32, 0.08, length(frac(grid) - 0.5));
                color += step(0.988, star) * spot * _Stars * saturate(height * 4);

                // Two moving layers seen in perspective, thicker towards the bottom.
                if (height > 0.01)
                {
                    float2 flat = direction.xz / (height + 0.12);
                    float drift = _Time.y * 0.0016;
                    float shape = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, flat * 0.055 + drift, 0).b * 0.62 + SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, flat * 0.19 - drift * 0.7, 0).r * 0.38;
                    float limit = 1 - _Clouds;
                    float cloud = smoothstep(limit, limit + 0.24, shape);
                    float thick = smoothstep(limit + 0.05, limit + 0.42, shape);
                    half3 puff = lerp(_CloudColor.rgb, _CloudShade.rgb, thick);
                    puff += _DiscColor.rgb * pow(saturate(aligned), 10) * 0.25 * (1 - thick);
                    color = lerp(color, puff, cloud * smoothstep(0.01, 0.16, height) * 0.92);
                }
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
