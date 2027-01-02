Shader "Marea Baja/Window"
{
    Properties
    {
        _GlassTint ("Glass", Color) = (0.05, 0.08, 0.10, 1)
        _RoomLight ("Room light", Range(0, 6)) = 2.2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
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
            #define TOWN_MIRRORS
            #include "TownCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlassTint;
                half _RoomLight;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float4 room : TEXCOORD1; // width, height, seed, always lit
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                nointerpolation float4 room : TEXCOORD4;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
                output.tangentWS = float4(TransformObjectToWorldDir(input.tangent.xyz), input.tangent.w);
                output.uv = input.uv;
                output.room = input.room;
                return output;
            }

            // Looks into a box behind the glass, as if there was a furnished room.
            half3 Room(float2 uv, float2 size, float3 ray, float seed, half store)
            {
                float2 roomSize = max(size * 1.5, float2(2.4, 2.5));
                const float depth = 2.6;
                float3 from = float3((uv - 0.5) * size, 0);
                from.y += roomSize.y * 0.5 - size.y * 0.5 - 0.5 * (roomSize.y - size.y) * 0.4;
                from.y -= roomSize.y * 0.5 - size.y * 0.5;
                float3 halfSize = float3(roomSize * 0.5, depth);
                float3 inverse = 1 / (abs(ray) + 1e-4);
                float tx = (halfSize.x - from.x * sign(ray.x)) * inverse.x;
                float ty = (halfSize.y - from.y * sign(ray.y)) * inverse.y;
                float tz = depth * inverse.z;
                float t = min(tx, min(ty, tz));
                float3 hit = from + ray * t;

                half3 wall = lerp(half3(0.95, 0.74, 0.48), half3(0.80, 0.86, 0.74), frac(seed * 7.3));
                wall = lerp(wall, half3(0.92, 0.60, 0.48), step(0.75, frac(seed * 3.9)));
                half3 color = wall;
                float back = -hit.z / depth;
                if (store > 0.5) color = half3(0.80, 0.86, 0.84);
                if (t == ty) color = ray.y > 0 ? wall * 1.15 : half3(0.42, 0.28, 0.18);
                else if (t == tx && store < 0.5) color = wall * 0.8;
                else if (store > 0.5)
                {
                    // Shelves full of colored packages
                    float2 cell = float2((t == tx ? hit.z : hit.x) / 0.17 + seed * 40, hit.y / 0.36 + 9);
                    float2 at = frac(cell);
                    float pick = frac(sin(dot(floor(cell), float2(12.9898, 78.233))) * 43758.5);
                    half3 product = saturate(0.50 + 0.34 * cos(6.283 * (pick + float3(0, 0.33, 0.67)))) * (0.6 + 0.5 * frac(pick * 31));
                    color = at.y < 0.1 ? half3(0.50, 0.52, 0.52) : at.x > 0.1 && at.x < 0.92 && at.y < 0.5 + 0.38 * frac(pick * 7.1) ? product : half3(0.14, 0.16, 0.17);
                }
                else
                {
                    // A picture, a shelf and furniture on the back wall.
                    float2 q = hit.xy / roomSize;
                    float2 picture = abs(q - float2(frac(seed * 13.1) * 0.4 - 0.2, 0.12));
                    if (picture.x < 0.12 && picture.y < 0.09) color = lerp(half3(0.25, 0.38, 0.42), half3(0.62, 0.30, 0.22), frac(seed * 5.7)) * (picture.x < 0.105 && picture.y < 0.075 ? 1 : 0.35);
                    float furniture = lerp(-0.28, -0.12, step(0.5, frac((q.x + seed) * 2.3)));
                    if (q.y < furniture) color = half3(0.30, 0.19, 0.12) * (0.7 + 0.5 * frac(seed * 9.1));
                }
                // The lamp hangs in the middle, so corners are darker.
                float3 lamp = float3(0, roomSize.y * 0.32, -depth * 0.5);
                float distance = length(hit - lamp);
                if (store > 0.5) return color * (0.95 - 0.3 * back);
                return color * (1.5 / (0.6 + distance * distance)) * (1 - 0.25 * back);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 tangent = normalize(input.tangentWS.xyz);
                float3 bitangent = cross(normal, tangent) * input.tangentWS.w;
                float3 view = -GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 ray = float3(dot(view, tangent), dot(view, bitangent), dot(view, normal));
                float seed = input.room.z;

                half lit = saturate(step(frac(seed * 17.7), 0.55) + input.room.w);
                half3 room = Room(input.uv, input.room.xy, ray, seed, input.room.w) * lerp(half3(1, 0.86, 0.66), half3(0.92, 1, 0.98), input.room.w);

                // Curtains on both sides, some of them almost closed.
                float open = lerp(0.16, 0.42, frac(seed * 2.9)) * (1 - input.room.w);
                float side = min(input.uv.x, 1 - input.uv.x);
                half fold = 0.75 + 0.25 * sin(input.uv.x * input.room.x * 46);
                half3 curtain = lerp(half3(0.90, 0.80, 0.62), half3(0.62, 0.24, 0.20), step(0.7, frac(seed * 4.3))) * fold;
                room = lerp(room, curtain * 0.42, smoothstep(0, 0.02, open - side));

                half3 inside = room * lerp(0.05 + 0.22 * input.room.w, _RoomLight * lit + 0.012, _TownNight);

                InputData data = TownInput(input.positionWS, normal, input.position);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = _GlassTint.rgb;
                surface.smoothness = 0.93;
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = inside;
                half4 result = UniversalFragmentPBR(data, surface);
                result.rgb = MixFog(result.rgb, data.fogCoord);
                return half4(result.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #define TOWN_MIRRORS
            #include "TownCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _GlassTint;
                half _RoomLight;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.normal = TransformObjectToWorldNormal(input.normal);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target { return half4(normalize(input.normal), 0); }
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
            #define TOWN_MIRRORS
            #include "TownCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _GlassTint;
                half _RoomLight;
            CBUFFER_END
            float4 Vertex(float4 position : POSITION) : SV_POSITION { return TransformObjectToHClip(position.xyz); }
            half Fragment(float4 position : SV_POSITION) : SV_Target { return position.z; }
            ENDHLSL
        }
    }
}
