// Luminar/Painted Water: rivers, lakes and the sea, from one seamless painting (_MainTex: Art/Ground/water.jpg, the artist's when he has made one). Two layers of it drift over each other; a river's run
// with the current and pale along its banks. The sky lies on it where you look along it. Far off it settles to its plain colour, so it never shows its repeats. Lit and fogged as everything else is.
// Where it's shallow you see through it to the bed: how deep it is comes from the land's own heights (LuminarShallows tells it where they are; without them it's as thick as paint).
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
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+1" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_LandHeights); SAMPLER(sampler_LandHeights); float4 _LandBox, _LandUp;   // _LandBox: one over how far the land goes east and north, and its corner; _LandUp: metres to the picture's red, and to its green, half a dot of it, and how high the land stands
            float Under(float3 p)   // how much water there is below here, in metres; 99 where nobody knows
            {
                float2 uv = (p.xz - _LandBox.zw) * _LandBox.xy; if (_LandBox.x <= 0.0 || any(uv < 0.0) || any(uv > 1.0)) return 99.0;
                float2 h = SAMPLE_TEXTURE2D_LOD(_LandHeights, sampler_LandHeights, uv * (1.0 - 2.0 * _LandUp.z) + _LandUp.z, 0).rg; return max(0.0, p.y - dot(h, _LandUp.xy) - _LandUp.w);
            }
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
                float bank = _Flow > 0.5 ? smoothstep(0.88, 0.99, abs(i.uv.z * 2 - 1) + (dot(a, float3(0.3, 0.6, 0.1)) - 0.5) * 0.25) * (1 - smoothstep(60, 160, far)) : 0; paint = lerp(paint, float3(0.90, 0.97, 0.95), bank * 0.4);
                float3 n = float3(0, 1, 0), v = GetWorldSpaceNormalizeViewDir(i.positionWS); Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 light = SampleSH(n) + sun.color * saturate(sun.direction.y * 0.75 + 0.2) * lerp(0.55, 1, sun.shadowAttenuation); float fr = pow(1 - saturate(v.y), 4);
                float3 col = paint * _BaseColor.rgb * light; col = lerp(col, _Sky.rgb * saturate(light), fr * 0.55);
                
                // the painting's brightest strokes float on top; between them the bed shows, less the deeper it lies and the lower you look across it
                float deep = Under(i.positionWS), strokes = smoothstep(0.02, 0.22, dot(paint - plain, float3(0.3, 0.59, 0.11))), clear = exp(-deep * 0.45 / max(v.y, 0.3)); clear *= 1 - smoothstep(70, 200, far);
                float body = 1 - clear * 0.90; body = saturate(body + clear * (strokes * 0.30 + bank * 0.35 + fr * 0.6)); return half4(MixFog(col, i.fog), body);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
