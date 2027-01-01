Shader "Marea Baja/Glow"
{
    Properties { [HDR] _Color ("Color", Color) = (1, 0.78, 0.5, 1) _Power ("Power", Float) = 5 _Always ("Light without the street lamps", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "TownCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _Power;
            half _Always;
        CBUFFER_END
        float4 Vertex(float4 position : POSITION) : SV_POSITION { return TransformObjectToHClip(position.xyz); }
        ENDHLSL
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment() : SV_Target { return half4(_Color.rgb * (0.35 + unity_AmbientSky.rgb * 0.5 + _Power * max(_TownLamps * (_Always > 0 ? 0 : 1), _Always)), 1); }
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
            half Fragment(float4 position : SV_POSITION) : SV_Target { return position.z; }
            ENDHLSL
        }
    }
}
