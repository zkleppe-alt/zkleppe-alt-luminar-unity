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
            float4 _LuminarHaze, _LuminarSun;   // the haze's colour (w: 1 when it's been set); which way the sun is
            struct Varyings { float4 positionCS : SV_POSITION; float3 way : TEXCOORD0; };
            Varyings vert(float4 positionOS : POSITION) { Varyings o; o.positionCS = TransformObjectToHClip(positionOS.xyz); o.way = positionOS.xyz; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                float3 w = normalize(i.way); half up = saturate(w.y); half3 haze = lerp(_Horizon.rgb, _LuminarHaze.rgb, _LuminarHaze.w);
                half3 c = lerp(_Middle.rgb, _Top.rgb, smoothstep(0.12, 0.75, up)); c = lerp(haze, c, 1.0 - exp(-9.0 * max(0.0, up - 0.015)));
                float s = saturate(dot(w, _LuminarSun.xyz)); c = lerp(c, _Glow.rgb, (0.35 * pow(s, 12.0) + 0.5 * pow(s, 400.0)) * saturate(up * 5.0) * _LuminarSun.w);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
