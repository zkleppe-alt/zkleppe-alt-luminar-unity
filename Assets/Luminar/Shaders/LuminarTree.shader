// Luminar/Tree: the painted trees round Hearthvale (LuminarSceneBuilder.Grove). Close by, the whole tree; far off, a picture of that same tree, taken
// from eight sides, that turns to face you. Between the two there's a stretch of several metres where the one dissolves into the other, so nothing is seen
// to change. How far off that is goes by how big the tree stands on the screen, as Unity's own LOD groups reckon it (_LuminarLod is the LOD bias).
// Each point says in its second UV what it belongs to: x: 0 always there, 1 the tree (dissolves going away), 2 the picture (comes in going away); y: 1 on the picture.
Shader "Luminar/Tree"
{
    Properties
    {
        _BaseMap ("Paint", 2D) = "white" {}
        _Cutoff ("Cut", Range(0, 1)) = 0.45
        _Size ("Size, as the LOD group has it", Float) = 9
        _Centre ("Height of its middle", Float) = 4.5
        _Round ("Heart's height (below 0: a pine), how wide the leaves are, how bright the picture is beside the tree", Vector) = (4.6, 3.7, 0.8, 0)
        _Swap ("Dissolves from, to (share of the screen's height)", Vector) = (0.155, 0.12, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Round, _Swap;
            float _Cutoff, _Size, _Centre;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        float _LuminarLod, _LuminarTrees;   // set by LuminarSmoothness: the LOD bias, and the metres past which the land draws no trees

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 part : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Placed { float3 at; float3 normal; float seen; float3 facing; float2 cells; };

        // where a point stands, and how much of what it belongs to is to be seen
        Placed Place(Attributes i)
        {
            Placed o; float4x4 m = GetObjectToWorldMatrix(); float3 root = float3(m._m03, m._m13, m._m23), up = float3(m._m01, m._m11, m._m21); float scale = length(up); up /= scale;
            float3 eye = GetCameraPositionWS(); float d = max(0.1, distance(eye, root + up * (_Centre * scale)));
            float tall = _Size * scale * abs(UNITY_MATRIX_P._m11) / (2.0 * d) * (_LuminarLod > 0.0 ? _LuminarLod : 1.0), t = saturate((_Swap.x - tall) / max(1e-4, _Swap.x - _Swap.y));
            o.seen = i.part.x < 0.5 ? 1.0 : i.part.x < 1.5 ? 2.0 - 2.0 * t : 2.0 * t;   // the picture comes in behind the tree first, and only then does the tree go
            if (_LuminarTrees > 0.0) o.seen *= saturate((_LuminarTrees - distance(eye, root)) / (_LuminarTrees * 0.1));   // and at the very edge it goes into the haze a little at a time
            float2 flat = eye.xz - root.xz; flat = dot(flat, flat) > 1e-4 ? normalize(flat) : float2(0, 1); o.facing = float3(flat.x, 0, flat.y); o.cells = 0;
            if (i.part.y > 0.5)
            {
                o.at = root + float3(-flat.y, 0, flat.x) * (i.positionOS.x * scale) + up * (i.positionOS.y * scale); o.normal = o.facing;
                float2 mine = float2(dot(o.facing, float3(m._m00, m._m10, m._m20)), dot(o.facing, float3(m._m02, m._m12, m._m22)));   // which side of the tree is toward us
                float side = frac(atan2(mine.x, mine.y) / 6.2831853 + 1.0) * 8.0; o.cells = float2(fmod(floor(side), 8.0), smoothstep(0.25, 0.75, frac(side)));
            }
            else { o.at = mul(m, float4(i.positionOS.xyz, 1.0)).xyz; o.normal = mul((float3x3)m, i.normalOS); }
            return o;
        }
        half4 Cell(float2 uv, float n) { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2((fmod(n, 4.0) + uv.x) * 0.25, (n < 3.5 ? 0.5 : 0.0) + uv.y * 0.5)); }
        half4 Paint(float2 uv, float2 cells, float picture)
        {
            [branch] if (picture < 0.5) return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            half4 a = Cell(uv, cells.x), b = Cell(uv, fmod(cells.x + 1.0, 8.0)); return lerp(a, b, cells.y);
        }
        void Cut(half a, float seen, float4 pixel)
        {
            clip(a - _Cutoff);
            if (seen < 1.0) clip(seen - 0.004 - frac(52.9829189 * frac(dot(floor(pixel.xy), float2(0.06711056, 0.00583715)))));   // a fine even grain
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 uv : TEXCOORD2; nointerpolation float4 how : TEXCOORD3; nointerpolation float3 facing : TEXCOORD4; half fog : TEXCOORD5; };

            Varyings vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o; Placed p = Place(i); o.positionWS = p.at; o.positionCS = p.seen <= 0.0 ? float4(2, 2, 2, 1) : TransformWorldToHClip(p.at); o.normalWS = p.normal; o.facing = p.facing;
                o.uv = float4(i.uv, i.positionOS.xy); o.how = float4(p.cells, i.part.y, p.seen); o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 paint = Paint(i.uv.xy, i.how.xy, i.how.z); Cut(paint.a, i.how.w, i.positionCS);
                float3 n = i.normalWS;
                if (i.how.z > 0.5)
                {   // the picture is lit as the round tree it was taken from
                    float2 r = float2(i.uv.z, _Round.x < 0.0 ? 0.0 : i.uv.w - _Round.x) / _Round.y; r.y = max(r.y, -0.3); n = float3(-i.facing.z, 0, i.facing.x) * r.x + float3(0, r.y + 0.6, 0) + i.facing * (0.45 * sqrt(saturate(1.0 - dot(r, r)))); paint.rgb *= _Round.z;
                }
                n = normalize(n);
                half3 light = SampleSH(n); Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); light += sun.color * (saturate(dot(n, sun.direction)) * sun.distanceAttenuation * sun.shadowAttenuation);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalWS = n;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                        light += l.color * (saturate(dot(n, l.direction)) * l.distanceAttenuation * l.shadowAttenuation);
                    LIGHT_LOOP_END
                #endif
                return half4(MixFog(paint.rgb * light, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {   // (only the whole tree throws a shadow)
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            float3 _LightDirection;
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o; o.uv = i.uv; if (i.part.y > 0.5) { o.positionCS = float4(2, 2, 2, 1); return o; }
                float4x4 m = GetObjectToWorldMatrix(); float3 at = mul(m, float4(i.positionOS.xyz, 1.0)).xyz, n = normalize(mul((float3x3)m, i.normalOS));
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(at, n, _LightDirection));
                #if UNITY_REVERSED_Z
                    o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 frag(Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float4 how : TEXCOORD1; };
            Varyings vert(Attributes i) { UNITY_SETUP_INSTANCE_ID(i); Varyings o; Placed p = Place(i); o.positionCS = p.seen <= 0.0 ? float4(2, 2, 2, 1) : TransformWorldToHClip(p.at); o.uv = i.uv; o.how = float4(p.cells, i.part.y, p.seen); return o; }
            half4 frag(Varyings i) : SV_Target { Cut(Paint(i.uv, i.how.xy, i.how.z).a, i.how.w, i.positionCS); return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float4 how : TEXCOORD1; float3 normalWS : TEXCOORD2; };
            Varyings vert(Attributes i) { UNITY_SETUP_INSTANCE_ID(i); Varyings o; Placed p = Place(i); o.positionCS = p.seen <= 0.0 ? float4(2, 2, 2, 1) : TransformWorldToHClip(p.at); o.uv = i.uv; o.how = float4(p.cells, i.part.y, p.seen); o.normalWS = p.normal; return o; }
            half4 frag(Varyings i) : SV_Target { Cut(Paint(i.uv, i.how.xy, i.how.z).a, i.how.w, i.positionCS); return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
