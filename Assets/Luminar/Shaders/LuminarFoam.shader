// Luminar/Foam: the wake behind a ship, a strip of broken white that thins out as it's left behind. u runs across it, v along it; the colour's alpha is how much of it is left.
Shader "Luminar/Foam"
{
    Properties { _BaseColor ("Colour", Color) = (0.93, 0.98, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; float left : TEXCOORD2; float fog : TEXCOORD3; };
            Varyings vert(Attributes i)
            {
                Varyings o; float3 at = TransformObjectToWorld(i.positionOS.xyz), eye = GetCameraPositionWS() - at; float d = max(length(eye), 0.01); o.positionWS = at; o.positionCS = TransformWorldToHClip(at); float4 near = TransformWorldToHClip(at + eye / d * min(0.15 + 0.01 * d, d * 0.3)); o.positionCS.z = near.z / near.w * o.positionCS.w;
                o.uv = i.uv; o.left = i.color.a; o.fog = ComputeFogFactor(o.positionCS.z); return o;
            }
            float H(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + float2(1, 1)), f.x), f.y); }
            half4 frag(Varyings i) : SV_Target
            {
                float2 w = i.positionWS.xz; float n = N(w * 1.7) * 0.6 + N(w * 4.3 + 7) * 0.4, across = abs(i.uv.x * 2 - 1), rim = smoothstep(0.45, 0.82, across) * smoothstep(1.0, 0.86, across), mid = (1 - across) * smoothstep(0.35, 1, i.left); float a = smoothstep(0.62 - 0.5 * i.left, 0.95 - 0.35 * i.left, n + 0.25 * rim + 0.2 * mid) * saturate(i.left * 1.3) * smoothstep(1.0, 0.8, across);
                clip(a - 0.01); Light sun = GetMainLight(); float3 light = SampleSH(float3(0, 1, 0)) + sun.color * saturate(sun.direction.y * 0.75 + 0.25); return half4(MixFog(_BaseColor.rgb * saturate(light), i.fog), a * 0.85);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
