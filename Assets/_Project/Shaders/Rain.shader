Shader "Marea Baja/Rain"
{
    Properties
    {
        _Color ("Color", Color) = (0.86, 0.90, 0.94, 0.4)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(world);
                output.color = input.color * _Color;
                output.color.rgb *= saturate(unity_AmbientSky.rgb * 1.3 + 0.25);
                // Drops right in front of the eyes would look like thick bars.
                output.color.a *= saturate((distance(world, _WorldSpaceCameraPos) - 1.5) / 2.5);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 color = input.color;
                color.a *= saturate(1 - abs(input.uv.y * 2 - 1));
                return color;
            }
            ENDHLSL
        }
    }
}
