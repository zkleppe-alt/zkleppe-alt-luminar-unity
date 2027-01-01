// Luminar/Breaker: the swell standing up on the Outer Bank and at Elim Point, three waves at a time: they rise, peel from the peak both ways, and go down in white water. Web/sail/game.js's, in Unity's words; LuminarSail.Rise has
// the same shape, and the ship rides up over it. _SeaTime is LuminarSea's.
Shader "Luminar/Breaker"
{
    Properties
    {
        _Way ("Which way they roll (the phone's x and z)", Vector) = (0, -1, 0, 0)
        _Size ("How high, half as wide, how far they run, seconds to a wave", Vector) = (7, 95, 40, 21)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+5" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float _SeaTime;
            CBUFFER_START(UnityPerMaterial)
                float4 _Way; float4 _Size;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 a : TEXCOORD0; float3 q : TEXCOORD1; };
            Varyings vert(Attributes i)
            {
                float H = _Size.x, W = _Size.y, R = _Size.z, p = frac(_SeaTime / _Size.w + i.uv.x), up = smoothstep(0.02, 0.42, p) * (1.0 - smoothstep(0.80, 0.98, p)); float x = i.positionOS.x, z = i.positionOS.z, run = lerp(-R * 2.2, R * 1.6, p);
                float tap = pow(max(0.0, 1.0 - x * x), 0.7), br = smoothstep(0.38, 0.42, p), pe = (p - 0.40) * 2.6, gone = br * smoothstep(0.0, 0.10, pe - abs(x - 0.08)), h = H * up * tap * lerp(1.0, 0.42, gone * smoothstep(0.42, 0.75, p)), s = z * 3.0 + 0.25, pr = exp(-s * s * (s > 0.0 ? 1.35 : 0.75));
                float3 v = float3(x * W, h * pr - 0.12, run + z * R * 0.62 + h * pr * pr * 0.30); float near9 = (abs(x - 0.08) - pe) * 14.0; Varyings o; o.a = float4(pr * tap * up, gone * pr * 1.15 + br * pr * pr * exp(-near9 * near9), up * tap, s);
                // from the break's own way round to the phone's, and so to ours (its z is minus ours)
                float3 w = TransformObjectToWorld(float3(0, 0, 0)) + float3(v.x * _Way.y + v.z * _Way.x, v.y, v.x * _Way.x - v.z * _Way.y); o.positionCS = TransformWorldToHClip(w); o.q = float3(x * W, run + z * R, ComputeFogFactor(o.positionCS.z)); return o;
            }
            float hash9(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float n9(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(hash9(i), hash9(i + float2(1, 0)), f.x), lerp(hash9(i + float2(0, 1)), hash9(i + float2(1, 1)), f.x), f.y); }
            float3 ToLight(float3 c)   // the colours are as a picture has them
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return pow(max(c, 0.0), 2.2);
                #endif
            }
            half4 frag(Varyings i) : SV_Target
            {
                float hh = i.a.x, fo = i.a.y, ed = i.a.z, sf = i.a.w, t = _SeaTime; float2 q = i.q.xy; float a = smoothstep(0.015, 0.13, hh) * min(1.0, ed * 3.0); clip(max(a - 0.01, fo - 0.02));
                float rp = n9(float2(q.x * 0.55, q.y * 1.6 - t * 1.5)) * 0.6 + n9(float2(q.x * 1.4 + 3.0, q.y * 3.4 - t * 2.2)) * 0.4, fr = smoothstep(-0.15, 0.55, sf) * (1.0 - smoothstep(0.8, 1.7, sf));
                float3 c = lerp(float3(0.05, 0.27, 0.46), float3(0.10, 0.42, 0.56), smoothstep(0.1, 0.9, hh)); c = lerp(c, lerp(float3(0.03, 0.24, 0.40), float3(0.22, 0.70, 0.70), smoothstep(0.30, 0.95, hh)), fr); c *= 0.80 + 0.42 * rp; c += float3(0.75, 0.95, 1.0) * smoothstep(0.72, 0.86, rp) * 0.16;
                float f = 0.0; if (fo > 0.02) { float2 r = float2(q.x, q.y - t * 1.2); float m2 = n9(r * float2(0.9, 2.2)) * 0.45 + n9(r * float2(2.3, 4.6) + 7.0) * 0.33 + n9(r * 6.5) * 0.22; f = smoothstep(0.50, 0.92, fo * 0.80 + m2 * 0.62 - 0.10); float lace = smoothstep(0.30, 0.70, m2 + fo * 0.22); c = lerp(c, lerp(float3(0.52, 0.76, 0.82), float3(0.97, 0.99, 1.0), lace), f * (0.55 + 0.45 * lace)); }
                Light sun = GetMainLight(); float3 light = SampleSH(float3(0, 1, 0)) + sun.color * saturate(sun.direction.y * 0.75 + 0.2) * 0.8; a = max(a, f * min(1.0, ed * 2.0)); clip(a - 0.03); return half4(MixFog(ToLight(c) * light, i.q.z), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
