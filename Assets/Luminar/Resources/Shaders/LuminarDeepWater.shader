// Luminar/Deep Water: the water itself, from underneath (LuminarDive; the phone's deep.js, water()). _Kind 0: the blue all round; 1: the roof of it, with the sun coming through; 2: shafts of light; 3: specks adrift; 4: bubbles.
Shader "Luminar/Deep Water"
{
    Properties
    {
        _Kind ("What", Float) = 0
        _Much ("How much", Float) = 1
        _Src ("Src", Float) = 1
        _Dst ("Dst", Float) = 0
        _ZW ("ZWrite", Float) = 0
        _ZT ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            Blend [_Src] [_Dst]
            ZWrite [_ZW]
            ZTest [_ZT]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind; float _Much; float _Src; float _Dst; float _ZW; float _ZT;
            CBUFFER_END
            float4 _DeepAt, _DeepNet, _DeepFog, _DeepUp, _DeepLow, _DeepSunDir; float _DeepTime;
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 more : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; float2 uv : TEXCOORD1; float2 more : TEXCOORD2; };
            Varyings vert(Attributes i)
            {
                Varyings o; o.uv = i.uv; o.more = i.more; float t = _DeepTime; float3 eye = _WorldSpaceCameraPos;
                if (_Kind < 0.5) { float3 w = eye + i.positionOS.xyz * 40.0; o.p = i.positionOS.xyz; o.positionCS = TransformWorldToHClip(w); return o; }
                if (_Kind < 2.5) { float3 w = TransformObjectToWorld(i.positionOS.xyz); o.p = w; o.positionCS = TransformWorldToHClip(w); o.more.y = o.positionCS.w; return o; }
                float3 c; if (_Kind < 3.5) { float3 q = i.positionOS.xyz + float3(sin(t * 0.2 + i.positionOS.y) * 0.6, -t * 0.10, cos(t * 0.17 + i.positionOS.x) * 0.6), b = float3(30, 20, 30), e = eye - _DeepAt.xyz; q = (q - e + b * 0.5) / b; q = (q - floor(q)) * b - b * 0.5 + e; c = q + _DeepAt.xyz; } else c = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(c); float z = o.positionCS.w; o.more.y = z; o.p = c; float2 corner = i.uv - 0.5;
                if (_Kind < 3.5) { float px = min(5.0, 14.0 / max(0.6, z)) * (_ScreenParams.y / 800.0); o.positionCS.xy += corner * px * 2.0 / _ScreenParams.xy * z; }
                else { float3 v = TransformWorldToView(c); v.xy += corner * 0.13; o.positionCS = TransformWViewToHClip(v); }
                return o;
            }
            float3 ToLight(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return pow(max(c, 0.0), 2.2);
                #endif
            }
            float Net(float2 p, float t)
            {
                float2 q = fmod(p * 1.1, 6.2831); q += 6.2831 * step(q, float2(0, 0)); q -= 250.0; float2 i = q; float c = 1.0;
                for (int n = 0; n < 3; n++) { float a = t * (1.0 - (3.2 / (n + 1.0))); i = q + float2(cos(a - i.x) + sin(a + i.y), sin(a - i.y) + cos(a + i.x)); c += 1.0 / max(1e-4, length(float2(q.x / (sin(i.x + a) / 0.006), q.y / (cos(i.y + a) / 0.006)))); }
                c /= 3.0; c = 1.17 - pow(c, 1.4); return clamp(pow(abs(c), 8.0), 0.0, 1.6);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float t = _DeepTime; float3 fog = _DeepFog.rgb, sun = _DeepNet.rgb;
                if (_Kind < 0.5) { float y = normalize(i.p).y; return half4(ToLight(y > 0.0 ? lerp(fog, _DeepUp.rgb, smoothstep(0.05, 1.0, y) * 0.75) : lerp(fog, _DeepLow.rgb, smoothstep(0.0, 0.8, -y) * 0.7)), 1); }
                if (_Kind < 1.5)
                {
                    float3 v = i.p - _WorldSpaceCameraPos; float l = length(v); v /= max(l, 1e-3); float2 q = i.p.xz * float2(1, -1); float a = Net(q * 0.55, t * 0.5), b = Net(q * 0.23 + 7.0, t * 0.35), day = _DeepUp.w; float2 n = float2(a - b, b - a * 0.5) * 0.16;
                    float win = smoothstep(0.60, 0.74, v.y + n.x * 0.6); float3 c = lerp(lerp(fog, _DeepUp.rgb, 0.35), float3(0.80, 0.96, 1.0) * (0.35 + 0.65 * day), win); c += sun * (a * 0.38 + b * 0.25) * day * (0.5 + 0.5 * win); c += sun * pow(max(dot(normalize(v * float3(1, 1, -1) + float3(n.x, 0, n.y) * 0.8), _DeepSunDir.xyz), 0.0001), 60.0) * 1.1 * day;
                    float f = l * 0.020; return half4(ToLight(lerp(fog, c, exp(-f * f))), 1);
                }
                if (_Kind < 2.5) { float p = i.more.x, a = sin(i.uv.x * 3.1416); a *= a * (0.55 + 0.45 * sin(i.uv.x * 17.0 + p + t * 0.4)); float f = pow(max(i.uv.y, 0.0001), 0.8) * (0.5 + 0.5 * sin(t * 0.33 + p * 5.0)), k = a * f * 0.16 * _Much * smoothstep(2.0, 9.0, i.more.y); return half4(ToLight(sun * float3(0.75, 0.95, 1.0)) * k, 1); }
                float r = length(i.uv - 0.5); if (_Kind < 3.5) { float a = smoothstep(14.0, 4.0, i.more.y) * smoothstep(0.5, 1.5, i.more.y); return half4(ToLight(float3(0.9, 1, 1)), smoothstep(0.5, 0.1, r) * a * 0.42 * _Much); }
                r *= 2.0; float2 h = (i.uv - 0.5) * 2.0; float a = max(0.9 * smoothstep(0.14, 0.05, abs(r - 0.74)), max(r < 0.74 ? 0.2 : 0.0, smoothstep(0.22, 0.12, length(h - float2(-0.28, 0.31))))); float g = _DeepFog.w * i.more.y; return half4(ToLight(lerp(fog, float3(0.94, 0.99, 1.0), exp(-g * g))), a);
            }
            ENDHLSL
        }
    }
}
