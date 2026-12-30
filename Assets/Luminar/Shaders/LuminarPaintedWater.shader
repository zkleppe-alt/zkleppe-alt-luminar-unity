// Luminar/Painted Water: rivers, lakes and the sea, from one seamless painting (_MainTex: Art/Ground/water.jpg, the artist's when he has made one). Two layers of it drift over each other; a river's run
// with the current and pale along its banks. The sky lies on it where you look along it. Far off it settles to its plain colour, so it never shows its repeats. Lit and fogged as everything else is.
Shader "Luminar/Painted Water"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _MainTex ("Painting", 2D) = "white" {}
        _Tile ("Metres to a tile", Float) = 9
        _Drift ("Drift (metres a second)", Float) = 0.22
        _Flow ("Runs like a river", Float) = 0
        _Sky ("Sky on it", Color) = (0.72, 0.86, 0.95, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _MainTex_ST; float4 _Sky; float _Tile; float _Drift; float _Flow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float4 uv : TEXCOORD1; float fog : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o; VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS; o.uv = float4(i.uv, i.uv2); o.fog = ComputeFogFactor(p.positionCS.z); return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y; float2 at = _Flow > 0.5 ? i.uv.xy : i.positionWS.xz, run = _Flow > 0.5 ? float2(0, -1) : float2(0.7, 0.4); at /= _Tile; float d = _Drift * t / _Tile;
                float2 q = float2(0.82 * at.x - 0.57 * at.y, 0.57 * at.x + 0.82 * at.y) * 0.61 + 0.37;
                float3 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, at + run * d * (_Flow > 0.5 ? 3.0 : 1.0)).rgb, b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, q - run.yx * d * 0.7).rgb, plain = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, at, 9).rgb;
                float3 paint = max(a, b) * 0.5 + (a + b) * 0.25; float far = distance(i.positionWS, _WorldSpaceCameraPos); paint = lerp(paint, plain, smoothstep(45, 190, far) * 0.92);
                float bank = _Flow > 0.5 ? smoothstep(0.80, 0.97, abs(i.uv.z * 2 - 1) + (dot(a, float3(0.3, 0.6, 0.1)) - 0.5) * 0.25) * (1 - smoothstep(60, 160, far)) : 0; paint = lerp(paint, float3(0.90, 0.97, 0.95), bank * 0.6);
                float3 n = float3(0, 1, 0), v = GetWorldSpaceNormalizeViewDir(i.positionWS); Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 light = SampleSH(n) + sun.color * saturate(sun.direction.y * 0.75 + 0.2) * lerp(0.55, 1, sun.shadowAttenuation); float fr = pow(1 - saturate(v.y), 4);
                float3 col = paint * _BaseColor.rgb * light; col = lerp(col, _Sky.rgb * saturate(light), fr * 0.55);
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack "Universal Render Pipeline/Lit"
}
