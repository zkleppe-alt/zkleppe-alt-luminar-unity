// Luminar/Night: the sky over the threshing floor where the Lumins teach (LuminarSpar): deep blue, a band of far stars, and the first light low in the east.
// It's here among the Resources so that a built game has it.
Shader "Luminar/Night"
{
    Properties { _Tint ("The light low down", Color) = (1, 0.78, 0.5, 1) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+400" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 way : TEXCOORD0; };
            Varyings vert(float4 positionOS : POSITION) { Varyings o; o.positionCS = TransformObjectToHClip(positionOS.xyz); o.way = positionOS.xyz; return o; }
            float h31(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
            float n31(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(lerp(h31(i), h31(i + float3(1,0,0)), f.x), lerp(h31(i + float3(0,1,0)), h31(i + float3(1,1,0)), f.x), f.y), lerp(lerp(h31(i + float3(0,0,1)), h31(i + float3(1,0,1)), f.x), lerp(h31(i + float3(0,1,1)), h31(i + float3(1,1,1)), f.x), f.y), f.z); }
            half Stars(float3 w, float cells, float few) { float3 p = w * cells, i = floor(p), f = frac(p) - 0.5; float h = h31(i); float3 off = (float3(h31(i + 7.1), h31(i + 13.7), h31(i + 29.3)) - 0.5) * 0.6; float d = length(f - off); return step(few, h) * smoothstep(0.13, 0.0, d) * (0.5 + 0.5 * sin(_Time.y * (1.0 + 2.0 * h31(i + 3.3)) + h * 60.0)) ; }
            half4 frag(Varyings i) : SV_Target
            {
                float3 w = normalize(i.way); float up = saturate(w.y); half3 c = lerp(half3(0.10, 0.13, 0.24), half3(0.018, 0.028, 0.075), smoothstep(0.0, 0.6, up));
                float3 axis = normalize(float3(0.55, 0.62, -0.56)); float band = exp(-pow(dot(w, axis) * 3.4, 2.0)) * (0.35 + 0.9 * n31(w * 5.0) * n31(w * 13.0 + 4.0)); c += half3(0.16, 0.17, 0.25) * band * smoothstep(0.02, 0.3, up);
                half s = Stars(w, 46.0, 0.86) + 0.55 * Stars(w, 90.0, 0.80 - 0.25 * band) + 1.5 * Stars(w, 21.0, 0.95); c += half3(1.0, 0.96, 0.88) * s * smoothstep(0.03, 0.22, up);
                float east = saturate(dot(normalize(float3(w.x, 0.0001, w.z)), float3(0, 0, 1)) * 0.5 + 0.5); c += _Tint.rgb * 0.62 * pow(east, 3.0) * exp(-7.0 * up); return half4(c, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
