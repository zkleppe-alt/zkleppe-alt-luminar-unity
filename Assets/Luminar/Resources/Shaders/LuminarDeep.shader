// Luminar/Deep: everything under the sea (Tools/sail/reef.py, LuminarDive), painted as the phone's diving has it (Web/sail/deep.js, wet()): the light from above, the sun's net thrown over it all, the reds going with depth, and the
// water closing in. It may sway (weed), or wag its tail (fish). It uses none of the world's own lights or haze: LuminarDive tells it the hour. Both sides are always drawn, for the whole place is turned over in z.
Shader "Luminar/Deep"
{
    Properties
    {
        [MainTexture] _BaseMap ("Painting", 2D) = "white" {}
        _RockTex ("Rock", 2D) = "white" {}
        _SandTex ("Sand", 2D) = "white" {}
        _Col ("Colour", Vector) = (1, 1, 1, 1)
        _Glow ("Its own light", Vector) = (0, 0, 0, 0)
        _Spec ("Shine (colour, and how tight)", Vector) = (0, 0, 0, 0)
        _Kind ("0 still, 1 sways, 2 wags, 3 ground", Float) = 0
        _Two ("Seen from both sides", Float) = 0
        _Gain ("The points' colours, times this", Float) = 1
        _Src ("Src", Float) = 1
        _Dst ("Dst", Float) = 0
        _ZW ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Deep"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            Blend [_Src] [_Dst]
            ZWrite [_ZW]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_RockTex); SAMPLER(sampler_RockTex); TEXTURE2D(_SandTex); SAMPLER(sampler_SandTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _RockTex_ST; float4 _SandTex_ST; float4 _Col; float4 _Glow; float4 _Spec; float _Kind; float _Two; float _Gain; float _Src; float _Dst; float _ZW;
            CBUFFER_END
            float4 _DeepAt, _DeepSun, _DeepSunDir, _DeepNet, _DeepSky, _DeepEarth, _DeepLamp, _DeepLampC, _DeepPearl, _DeepPearlC, _DeepCave, _DeepFog; float _DeepTime;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 sway : TEXCOORD1; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float4 color : TEXCOORD3; float depth : TEXCOORD4; };
            Varyings vert(Attributes i)
            {
                Varyings o; float3 v = i.positionOS.xyz; float t = _DeepTime;
                if (_Kind > 0.5 && _Kind < 1.5) { float s = i.sway.y * min(1.0, i.sway.y); v.x += s * (0.16 * sin(t * 0.9 + i.sway.x + i.positionOS.x * 0.35) + 0.05 * sin(t * 2.1 + i.sway.x * 3.0)); v.z += s * 0.13 * sin(t * 0.75 + i.sway.x * 1.7 + i.positionOS.z * 0.3); }
                else if (_Kind > 1.5 && _Kind < 2.5) { float3 at = TransformObjectToWorld(float3(0, 0, 0)) - _DeepAt.xyz; float ph = t * 9.0 + at.x * 3.0 - at.z * 2.0; float b = max(0.0, 0.45 - i.positionOS.z); v.x += sin(ph - i.positionOS.z * 4.0) * 0.11 * pow(b, 1.6); }
                float3 w = TransformObjectToWorld(v); o.positionCS = TransformWorldToHClip(w); o.p = (w - _DeepAt.xyz) * float3(1, 1, -1); o.n = TransformObjectToWorldNormal(i.normalOS) * float3(1, 1, -1); o.uv = i.uv; o.color = float4(i.color.rgb * _Gain, 1); o.depth = o.positionCS.w; return o;
            }
            float3 ToLight(float3 c)   // the colours, and all the sums, are as a picture has them
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return pow(max(c, 0.0), 2.2);
                #endif
            }
            float3 ToPicture(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return pow(max(c, 0.0), 1.0 / 2.2);
                #endif
            }
            float Net(float2 p, float t)
            {
                float2 q = fmod(p * 1.1, 6.2831); q += 6.2831 * step(q, float2(0, 0)); q -= 250.0; float2 i = q; float c = 1.0;
                for (int n = 0; n < 3; n++) { float a = t * (1.0 - (3.2 / (n + 1.0))); i = q + float2(cos(a - i.x) + sin(a + i.y), sin(a - i.y) + cos(a + i.x)); c += 1.0 / max(1e-4, length(float2(q.x / (sin(i.x + a) / 0.006), q.y / (cos(i.y + a) / 0.006)))); }
                c /= 3.0; c = 1.17 - pow(c, 1.4); return clamp(pow(abs(c), 8.0), 0.0, 1.6);
            }
            float3 Shine(float3 n, float3 l, float3 v, float3 light) { float3 h = normalize(l + v); float nl = saturate(dot(n, l)); return _Spec.rgb * light * (nl * 0.25 * (_Spec.w * 0.5 + 1.0) * pow(max(saturate(dot(n, h)), 1e-4), _Spec.w)); }
            float3 Lamp(float4 at, float3 p, out float3 l) { l = at.xyz - p; float d = length(l); l /= max(d, 1e-3); return pow(saturate(1.0 - d / max(at.w, 0.1)), 1.5).xxx; }
            half4 frag(Varyings i) : SV_Target
            {
                float3 eye = (_WorldSpaceCameraPos - _DeepAt.xyz) * float3(1, 1, -1), v = normalize(eye - i.p), n = normalize(i.n); float up = n.y; if (_Two > 0.5 && dot(n, v) < 0.0) n = -n;
                float3 c = i.color.rgb * _Col.rgb * ToPicture(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb);
                if (_Kind > 2.5)
                {
                    float ro = smoothstep(0.86, 0.70, up); ro = max(ro, smoothstep(0.12, 0.05, i.color.r - i.color.b)); float3 tB = lerp(ToPicture(SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, i.p.xy / 7.0).rgb), ToPicture(SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, i.p.xz / 7.0).rgb), smoothstep(0.4, 0.8, up)) * 1.9, tC = ToPicture(SAMPLE_TEXTURE2D(_SandTex, sampler_SandTex, i.p.xz / 5.0).rgb) * 1.28, tt = lerp(tC, tB, ro);
                    c *= lerp(float3(1, 1, 1), lerp(dot(tt, float3(0.333, 0.333, 0.333)).xxx, tt, 0.3), 0.7);
                }
                float3 l1, l2, a1 = Lamp(_DeepLamp, i.p, l1) * _DeepLampC.rgb, a2 = Lamp(_DeepPearl, i.p, l2) * _DeepPearlC.rgb;
                // (the phone's soft light comes from the side, not from above, and it's what gives the sand and the coral their shape: kept)
                float3 light = lerp(_DeepEarth.rgb, _DeepSky.rgb, 0.5 * dot(n, float3(0.504, 0.001, 0.863)) + 0.5) + _DeepSun.rgb * saturate(dot(n, _DeepSunDir.xyz)) + a1 * saturate(dot(n, l1)) + a2 * saturate(dot(n, l2));
                float3 o = c * light + _Glow.rgb; if (_Spec.w > 0.5) o += Shine(n, _DeepSunDir.xyz, v, _DeepSun.rgb) + Shine(n, l1, v, a1) + Shine(n, l2, v, a2);
                if (_ZW > 0.5 && _Glow.w < 0.5)   // (not for glassy things, nor for the man)
                {
                    float dp = saturate(-i.p.y / 30.0), cv = _DeepCave.w > 0.0 ? smoothstep(_DeepCave.w - 1.6, _DeepCave.w + 0.6, length(i.p - _DeepCave.xyz)) : 1.0, cn = Net(i.p.xz + _DeepAt.xz * float2(1, -1) + i.p.y * 0.35, _DeepTime * 0.55);
                    o *= lerp(1.0, 0.36, 1.0 - cv); o *= 1.0 + _DeepNet.rgb * (cn * _DeepNet.w * cv * (1.0 - 0.55 * dp) * (0.25 + 0.75 * saturate(up)) * 1.15); o *= lerp(float3(1.05, 1.02, 1.0), float3(0.62, 0.90, 1.02), dp);
                }
                float f = _DeepFog.w * i.depth; o = lerp(_DeepFog.rgb, o, exp(-f * f)); return half4(ToLight(o), _Col.w);
            }
            ENDHLSL
        }
    }
}
