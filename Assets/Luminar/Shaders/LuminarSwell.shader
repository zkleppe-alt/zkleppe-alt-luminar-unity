// Luminar/Swell: the sea. The artist's painted water (as Luminar/Painted Water has it) on a round sheet that goes along with him, fine near by and coarse far off, raised by the same four long waves the ship rides
// (LuminarSail.Chop; the numbers here and there must agree). Green and sandy over the shoals, deep blue out at sea, foam along the shores and on the crests. LuminarSea says what time it is and how high they run.
Shader "Luminar/Swell"
{
    Properties
    {
        _MainTex ("Painting", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (0.80, 0.90, 1, 1)
        _Sky ("Sky on it", Color) = (0.72, 0.86, 0.95, 1)
        _Tile ("Metres to a tile", Float) = 13
    }
    HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_SeaFloor); SAMPLER(sampler_SeaFloor); float4 _SeaBox; float _SeaTime, _SeaAmp;   // _SeaBox: where the floor's picture lies: west, south, and one over how wide and how long
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float4 _MainTex_ST; float4 _Sky; float _Tile;
        CBUFFER_END
        float Floor(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_SeaFloor, sampler_SeaFloor, (xz - _SeaBox.xy) * _SeaBox.zw, 0).r; }
        float Damp(float2 xz, float h) { return lerp(0.06, clamp(-h / 9.0, 0.06, 1.0), smoothstep(1245.0, 1120.0, xz.y)); }
        void One(float2 p, float2 d, float len, float a, float start, float far, inout float3 s)
        {
            float k = 6.2831853 / len, om = sqrt(9.81 * k) * 0.82, q = dot(d, p) * k - om * _SeaTime + start; a *= 1.0 - smoothstep(len * 7.0, len * 15.0, far); s.x += a * sin(q); s.yz += d * (a * k * cos(q));
        }
        float3 Waves(float2 xz, float far)   // how high, and how it slopes east and north
        {
            float2 p = float2(xz.x, -xz.y); float3 s = 0; One(p, float2(0.30, -0.954), 74, 0.42, 0.0, far, s); One(p, float2(-0.31, -0.951), 43, 0.28, 1.7, far, s); One(p, float2(0.82, -0.572), 25, 0.19, 4.1, far, s); One(p, float2(-0.88, -0.475), 14, 0.11, 2.6, far, s); s.z = -s.z; return s;
        }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+1" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_LandHeights); SAMPLER(sampler_LandHeights); float4 _LandBox, _LandUp;   // _LandBox: one over how far the land goes east and north, and its corner; _LandUp: metres to the picture's red, and to its green, half a dot of it, and how high the land stands
            float Under(float3 p)   // how much water there is below here, in metres; 99 where nobody knows
            {
                float2 uv = (p.xz - _LandBox.zw) * _LandBox.xy; if (_LandBox.x <= 0.0 || any(uv < 0.0) || any(uv > 1.0)) return 99.0;
                float2 h = SAMPLE_TEXTURE2D_LOD(_LandHeights, sampler_LandHeights, uv * (1.0 - 2.0 * _LandUp.z) + _LandUp.z, 0).rg; return max(0.0, p.y - dot(h, _LandUp.xy) - _LandUp.w);
            }
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 up : TEXCOORD2; float fog : TEXCOORD3; };
            Varyings vert(Attributes i)
            {
                Varyings o; float3 w = TransformObjectToWorld(i.positionOS.xyz); float h = Floor(w.xz), far = distance(w.xz, _WorldSpaceCameraPos.xz), A = _SeaAmp * Damp(w.xz, h); float3 s = Waves(w.xz, far);
                w.y += s.x * A; o.positionWS = w; o.positionCS = TransformWorldToHClip(w); o.normalWS = normalize(float3(-s.y * A, 1, -s.z * A)); o.up = float2(s.x, A); o.fog = ComputeFogFactor(o.positionCS.z); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y; float2 at = i.positionWS.xz / _Tile; float d = 0.5 * t / _Tile; float2 run = float2(0.7, 0.4), q = float2(0.82 * at.x - 0.57 * at.y, 0.57 * at.x + 0.82 * at.y) * 0.61 + 0.37;
                float3 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, at + run * d).rgb, b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, q - run.yx * d * 0.7).rgb, plain = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, at, 9).rgb;
                float3 paint = max(a, b) * 0.5 + (a + b) * 0.25; float far = distance(i.positionWS, _WorldSpaceCameraPos), L = dot(paint, float3(0.3, 0.59, 0.11)) / max(dot(plain, float3(0.3, 0.59, 0.11)), 0.01); paint = lerp(paint, plain, smoothstep(45, 260, far) * 0.9);
                float dn = clamp(-Floor(i.positionWS.xz), 0.0, 40.0); float3 col = paint * _BaseColor.rgb; col = lerp(col, col * float3(0.62, 0.80, 0.94), smoothstep(8.0, 24.0, dn)); col = lerp(float3(0.34, 0.72, 0.66) * (0.75 + 0.25 * L), col, smoothstep(0.6, 6.5, dn)); col = lerp(float3(0.70, 0.74, 0.56), col, smoothstep(0.0, 1.3, dn)); col *= 0.92 + 0.14 * i.up.x * saturate(i.up.y * 2.0);
                float near = 1.0 - smoothstep(120.0, 420.0, far), lap = sin(dn * 3.6 - t * 1.05 + L * 2.0), shore = smoothstep(2.6, 0.2, dn) * smoothstep(0.35, 0.75, lap * 0.5 + 0.5) * smoothstep(0.85, 1.15, L); shore = max(shore, smoothstep(0.55, 0.05, dn + 0.22 * sin(t * 0.8 + L * 5.0))) * step(0.001, dn) * near;
                float crest = smoothstep(0.58, 0.95, i.up.x) * smoothstep(0.6, 1.5, i.up.y) * smoothstep(0.95, 1.25, L) * near; col = lerp(col, float3(0.92, 0.97, 0.98), saturate(max(shore, crest) * 0.85));
                float3 n = normalize(i.normalWS), v = GetWorldSpaceNormalizeViewDir(i.positionWS); Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); float slope = saturate(dot(n, sun.direction)) - saturate(sun.direction.y);
                float3 light = SampleSH(float3(0, 1, 0)) + sun.color * saturate(sun.direction.y * 0.75 + 0.2 + slope * 0.9) * lerp(0.55, 1, sun.shadowAttenuation); float fr = pow(1 - saturate(dot(v, n)), 4);
                col *= light; col = lerp(col, _Sky.rgb * saturate(light), fr * 0.5); float3 r = reflect(-v, normalize(n + float3(b.g - 0.5, 0, a.g - 0.5) * 0.25)); col += sun.color * smoothstep(0.35, 0.75, pow(saturate(dot(r, sun.direction)), 140.0)) * 0.45 * sun.shadowAttenuation * near;
                
                // clear over the shoals: the sand shows through, and is gone three metres down (beyond the land's own edge, the chart says how deep: the isles' beaches run down that far)
                float deep = Under(i.positionWS); if (deep > 50.0) deep = dn; float clear = exp(-deep * 0.55 / max(v.y, 0.3)) * smoothstep(3.4, 2.2, deep) * (1.0 - smoothstep(90.0, 260.0, far)) * step(0.0, v.y);
                float body = 1.0 - clear * 0.88; body = saturate(body + clear * (max(shore, crest) * 0.9 + smoothstep(1.03, 1.25, L) * 0.25 + fr * 0.6)); return half4(MixFog(col, i.fog), body);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
