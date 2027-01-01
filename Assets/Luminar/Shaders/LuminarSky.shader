// Luminar/Sky: the open sky over the realm. Its horizon is always the colour of the haze (LuminarSmoothness passes it on each frame as _LuminarHaze), so
// the far hills melt into the sky and nothing is seen to be cut off. Blue overhead, a warm glow about the sun.
Shader "Luminar/Sky"
{
    Properties
    {
        _Top ("Overhead", Color) = (0.36, 0.56, 0.84, 1)
        _Middle ("Half way up", Color) = (0.56, 0.72, 0.91, 1)
        _Horizon ("Horizon, when nothing says what the haze is", Color) = (0.74, 0.83, 0.93, 1)
        _Glow ("Round the sun", Color) = (1, 0.9, 0.72, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Middle, _Horizon, _Glow;
            CBUFFER_END
            float4 _LuminarCloud;   // at sea (LuminarWeather): how much cloud, how dark a blow it is, how thick the mist, and how far the blue has gone from the sky
            float h9(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); } float n9(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(h9(i), h9(i + float2(1, 0)), f.x), lerp(h9(i + float2(0, 1)), h9(i + float2(1, 1)), f.x), f.y); }
            float Fbm(float2 p) { float s = 0.0, a = 0.5; for (int i = 0; i < 4; i++) { s += a * n9(p); p = p * 2.03 + float2(17.1, 9.2); a *= 0.5; } return s / 0.9375; }
            float4 _LuminarHaze, _LuminarSun;   // the haze's colour (w: 1 when it's been set); which way the sun is
            struct Varyings { float4 positionCS : SV_POSITION; float3 way : TEXCOORD0; };
            Varyings vert(float4 positionOS : POSITION) { Varyings o; o.positionCS = TransformObjectToHClip(positionOS.xyz); o.way = positionOS.xyz; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                float3 w = normalize(i.way); half up = saturate(w.y); half3 haze = lerp(_Horizon.rgb, _LuminarHaze.rgb, _LuminarHaze.w);
                half3 c = lerp(_Middle.rgb, _Top.rgb, smoothstep(0.12, 0.75, up)); c = lerp(haze, c, 1.0 - exp(-9.0 * max(0.0, up - 0.015)));
                float s = saturate(dot(w, _LuminarSun.xyz)); c = lerp(c, _Glow.rgb, (0.35 * pow(s, 12.0) + 0.5 * pow(s, 400.0)) * saturate(up * 5.0) * _LuminarSun.w);
                if (_LuminarCloud.w > 0.001)
                {
                    float y = max(w.y, 0.0); half3 grey = lerp(haze, half3(0.345, 0.408, 0.471) * (1.0 - 0.25 * _LuminarCloud.y), smoothstep(0.0, 0.6, y)); c = lerp(c, grey, saturate(_LuminarCloud.w * 1.1)); float2 p = w.xz / (y + 0.13) * 0.85 + _Time.y * float2(0.004, 0.002); float n = Fbm(p + float2(3.7, 11.3)), q = Fbm(p + _LuminarSun.xz * 0.28 + float2(3.7, 11.3));
                    float k = smoothstep(0.87 - _LuminarCloud.x, 1.2 - _LuminarCloud.x, n) * smoothstep(0.015, 0.13, w.y), l = saturate(0.66 + (n - q) * 3.2 - saturate((n - (1.0 - _LuminarCloud.x)) * 2.6) * 0.4); half3 dark = lerp(grey, haze, 0.35) * (0.86 - 0.26 * _LuminarCloud.y), lit = lerp(haze, half3(1, 1, 1), 0.45 * (1.0 - _LuminarCloud.y)) * (1.0 - 0.35 * _LuminarCloud.y);
                    c = lerp(c, lerp(dark, lit, l), k * 0.9 * (1.0 - _LuminarCloud.z * 0.7) * saturate(_LuminarCloud.w * 3.0)); c = lerp(c, haze, max(_LuminarCloud.z * 0.8 * smoothstep(0.7, 0.0, y), smoothstep(0.05, -0.02, w.y)));
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
