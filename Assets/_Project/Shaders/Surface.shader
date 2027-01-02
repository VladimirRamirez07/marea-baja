Shader "Marea Baja/Surface"
{
    Properties
    {
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _Albedo ("Color", 2D) = "white" {}
        [NoScaleOffset][Normal] _Bump ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _Rough ("Roughness", 2D) = "gray" {}
        [NoScaleOffset] _Metal ("Metallic", 2D) = "black" {}
        [NoScaleOffset] _Opacity ("Opacity", 2D) = "white" {}
        _Scale ("Repeats per meter", Float) = 0.5
        _BumpScale ("Normal strength", Range(0, 2)) = 1
        _Gloss ("Smoothness", Range(0, 2)) = 1
        _Grime ("Dirt", Range(0, 1)) = 0.5
        _Wear ("How much paint has fallen off", Range(0, 1)) = 1
        _Dye ("How much the tint changes bare bricks", Range(0, 1)) = 0.3
        _Joints ("Meters between slabs", Float) = 0
        _Porous ("How much it drinks water", Range(0, 1)) = 1
        [Toggle(_MODEL_UV)] _ModelUV ("Use the UVs of the model", Float) = 0
        [Toggle(_CUTOUT)] _Cutout ("Cutout", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    HLSLINCLUDE
    #include "TownCommon.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        float _Scale;
        half _BumpScale;
        half _Gloss;
        half _Grime;
        half _Porous;
        half _Wear;
        half _Dye;
        float _Joints;
        float _ModelUV;
        float _Cutout;
        float _Cull;
    CBUFFER_END

    TEXTURE2D(_Albedo); TEXTURE2D(_Bump); TEXTURE2D(_Rough); TEXTURE2D(_Metal); TEXTURE2D(_Opacity);
    SAMPLER(sampler_Albedo); SAMPLER(sampler_Opacity);

    struct Attributes
    {
        float4 position : POSITION;
        float3 normal : NORMAL;
        float4 tangent : TANGENT;
        float2 uv : TEXCOORD0;
    };

    struct Varyings
    {
        float4 position : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        float3 normalWS : TEXCOORD1;
        float4 tangentWS : TEXCOORD2;
        float2 uv : TEXCOORD3;
    };

    Varyings Vertex(Attributes input)
    {
        Varyings output;
        output.positionWS = TransformObjectToWorld(input.position.xyz);
        output.position = TransformWorldToHClip(output.positionWS);
        output.normalWS = TransformObjectToWorldNormal(input.normal);
        output.tangentWS = float4(TransformObjectToWorldDir(input.tangent.xyz), input.tangent.w * GetOddNegativeScale());
        output.uv = input.uv;
        return output;
    }

    void Clip(Varyings input)
    {
        #if defined(_CUTOUT)
        clip(SAMPLE_TEXTURE2D(_Opacity, sampler_Opacity, input.uv).r - 0.4);
        #endif
    }

    /// Texture coordinates and directions. Plain boxes use the world, so every wall has the same brick size.
    void Frame(Varyings input, out float2 uv, out float2 dx, out float2 dy, out float3 tangent, out float3 bitangent, out float3 normal)
    {
        normal = normalize(input.normalWS);
        #if defined(_MODEL_UV)
        uv = input.uv;
        dx = ddx(uv);
        dy = ddy(uv);
        tangent = normalize(input.tangentWS.xyz);
        bitangent = cross(normal, tangent) * input.tangentWS.w;
        #else
        float3 p = input.positionWS * _Scale, px = ddx(p), py = ddy(p), a = abs(normal);
        if (a.y > a.x && a.y > a.z)
        {
            // Roof sheets run down the slope.
            if (a.x > a.z + 0.05) { uv = p.zx; dx = px.zx; dy = py.zx; tangent = float3(0, 0, 1); bitangent = float3(1, 0, 0); }
            else { uv = p.xz; dx = px.xz; dy = py.xz; tangent = float3(1, 0, 0); bitangent = float3(0, 0, 1); }
        }
        else if (a.x > a.z) { uv = p.zy; dx = px.zy; dy = py.zy; tangent = float3(0, 0, 1); bitangent = float3(0, 1, 0); }
        else { uv = p.xy; dx = px.xy; dy = py.xy; tangent = float3(1, 0, 0); bitangent = float3(0, 1, 0); }
        #endif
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
            #pragma shader_feature_local _MODEL_UV
            #pragma shader_feature_local_fragment _CUTOUT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            half4 Fragment(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                Clip(input);
                float2 uv, dx, dy;
                float3 tangent, bitangent, normal;
                Frame(input, uv, dx, dy, tangent, bitangent, normal);
                if (!front) normal = -normal;

                half3 color = SAMPLE_TEXTURE2D_GRAD(_Albedo, sampler_Albedo, uv, dx, dy).rgb;
                half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_Bump, sampler_Albedo, uv, dx, dy), _BumpScale);
                #if defined(SHADER_API_MOBILE)
                // A phone guesses them: dark stone is usually more polished.
                half rough = 0.62 + 0.3 * color.g;
                half metal = 0;
                #else
                half rough = SAMPLE_TEXTURE2D_GRAD(_Rough, sampler_Albedo, uv, dx, dy).r;
                half metal = SAMPLE_TEXTURE2D_GRAD(_Metal, sampler_Albedo, uv, dx, dy).r;
                #endif
                half smooth = saturate((1 - rough) * _Gloss);

                // Paint only covers pale areas: bare brick and earth keep their own color.
                half high = max(color.r, max(color.g, color.b));
                half saturation = (high - min(color.r, min(color.g, color.b))) / max(high, 0.01);
                half chip = saturate(saturation * 3 - 0.75);
                float3 p = input.positionWS;
                if (_Wear < 1)
                {
                    // The paint is still on most of the wall and falls off in a few areas.
                    float area = Fbm(float2(p.x + p.z + 31, p.y * 1.3) * 0.55);
                    half sound = (1 - smoothstep(1 - _Wear - 0.06, 1 - _Wear + 0.06, area)) * smoothstep(0.05, 0.3, saturation);
                    half3 paint = SAMPLE_TEXTURE2D_LOD(_Albedo, sampler_Albedo, uv, 11).rgb;
                    half tone = dot(paint, half3(0.3, 0.6, 0.1)) * 1.12;
                    color = lerp(color, tone.xxx, sound);
                    bump.xy *= 1 - 0.8 * sound;
                    chip *= 1 - sound;
                }
                color *= lerp(_BaseColor.rgb, lerp(half3(1, 1, 1), _BaseColor.rgb, _Dye), chip);

                half up = saturate(normal.y * 2 - 1);
                #if !defined(_MODEL_UV)
                if (_Joints > 0)
                {
                    float2 slab = (up > 0.5 ? p.xz : float2(p.x + p.z, p.y)) / _Joints;
                    float2 edge2 = abs(frac(slab) - 0.5) * _Joints;
                    float gap = _Joints * 0.5 - max(edge2.x, edge2.y);
                    float soft = max(0.012, fwidth(gap));
                    half joint = smoothstep(0.012 + soft, 0.012, gap);
                    color *= (1 - 0.6 * joint) * (0.88 + 0.24 * Hash21(floor(slab)));
                }
                float wide = Fbm(up > 0.5 ? p.xz * 0.33 : float2(p.x + p.z, p.y * 0.6) * 0.45);
                half dirt = smoothstep(0.38, 0.78, wide);
                // Rain streaks on walls and splashes close to the ground.
                #if !defined(SHADER_API_MOBILE)
                half streak = ValueNoise(float2((p.x + p.z) * 3.1, p.y * 0.25)) * (1 - up);
                dirt = max(dirt * 0.7, streak * streak * 0.75);
                #endif
                dirt = max(dirt, (1 - up) * saturate(1 - (p.y + wide * 0.7 - 0.2) * 1.4) * 0.8);
                color *= lerp(half3(1, 1, 1), half3(0.50, 0.45, 0.40), dirt * _Grime);
                smooth *= 1 - 0.35 * dirt * _Grime;
                #endif

                half wet = _TownWet * _Porous * (0.35 + 0.65 * up);
                color *= 1 - 0.45 * wet;
                smooth = lerp(smooth, 0.78, wet * 0.85);
                bump.xy *= 1 - 0.5 * wet * up;

                normal = normalize(tangent * bump.x + bitangent * bump.y + normal * bump.z);
                InputData data = TownInput(p, normal, input.position);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = color;
                surface.metallic = metal;
                surface.smoothness = smooth;
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                half4 result = UniversalFragmentPBR(data, surface);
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
            #pragma shader_feature_local_fragment _CUTOUT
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

            half4 ShadowFragment(Varyings input) : SV_Target
            {
                Clip(input);
                return 0;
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
            #pragma fragment DepthFragment
            #pragma shader_feature_local_fragment _CUTOUT
            half DepthFragment(Varyings input) : SV_Target
            {
                Clip(input);
                return input.position.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment NormalFragment
            #pragma shader_feature_local_fragment _CUTOUT
            half4 NormalFragment(Varyings input) : SV_Target
            {
                Clip(input);
                return half4(normalize(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
