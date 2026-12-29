// Luminar/Painted: the artist's suits (LuminarSuit). The same look as the phone's (Web/forge/wraps.js): the paint gives the colours, the light is real.
// The second picture says r: the small relief (rivets, edges, scales), g: how much of it is metal. Metal takes bands of sky and ground and a hard glint
// that slide as he turns; cloth and fur only turn into shadow; and a thin brown line of ink runs round the edge. Its colours are worked out as the phone
// does (as they stand on a screen), then dimmed or warmed by the scene: the sun and its shadows, the sky, the lanterns.
Shader "Luminar/Painted"
{
    Properties
    {
        _Paint ("Paint", 2D) = "white" {}
        _Form ("Form", 2D) = "black" {}
        _Relief ("Relief", Float) = 1
        _Bare ("Colours from the points (his hands)", Float) = 0
        _Steel ("Steel hands", Float) = 0
        _Ink ("Ink line", Float) = 0.0028
        _Real ("Painted from life: plain light, no bands", Float) = 0
        _Sway ("Plume's sway", Vector) = (0, 0, 0, 0)
        _Flash ("Flash", Color) = (0, 0, 0, 0)
        [HideInInspector] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Sway;
            half4 _Flash;
            float _Relief, _Bare, _Steel, _Ink, _Real, _Cull;
        CBUFFER_END
        TEXTURE2D(_Paint); SAMPLER(sampler_Paint);
        TEXTURE2D(_Form); SAMPLER(sampler_Form);
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 sway : TEXCOORD1; half4 color : COLOR; };
        float3 Placed(Attributes i) { return TransformObjectToWorld(i.positionOS.xyz) + _Sway.xyz * (i.sway.x * i.sway.x); }
        half3 Seen(half3 c)      // a colour as it stands on a screen
        {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return LinearToSRGB(c);
            #endif
        }
        half3 Lit(half3 c)       // and back to light
        {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return SRGBToLinear(max(c, 0));
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 uv : TEXCOORD2; float3 positionVS : TEXCOORD3; half fog : TEXCOORD4; half4 color : COLOR; };

            Varyings vert(Attributes i)
            {
                Varyings o; o.positionWS = Placed(i); o.positionCS = TransformWorldToHClip(o.positionWS); o.positionVS = TransformWorldToView(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = float3(i.uv, i.sway.x); o.color = i.color; o.fog = ComputeFogFactor(o.positionCS.z); return o;
            }

            // the relief leans the light on it, as it lies on the screen
            float3 Bend(float3 n, float2 uv, float3 p)
            {
                float2 dx = ddx(uv), dy = ddy(uv); float h = SAMPLE_TEXTURE2D(_Form, sampler_Form, uv).r, hx = (SAMPLE_TEXTURE2D(_Form, sampler_Form, uv + dx).r - h) * 0.010 * _Relief, hy = (SAMPLE_TEXTURE2D(_Form, sampler_Form, uv + dy).r - h) * 0.010 * _Relief;
                float3 sx = ddx(p), sy = ddy(p), r1 = cross(sy, n), r2 = cross(n, sx); float dt = dot(sx, r1); return normalize(abs(dt) * n - (dt < 0 ? -1 : 1) * (hx * r1 + hy * r2) + n * 1e-12);
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(TransformWorldToViewDir(i.normalWS)), v = normalize(-i.positionVS), L = normalize(float3(0.55, 0.75, 0.60)); if (dot(n, v) < 0) n = -n;
                half3 c; float m; bool ins = false;
                if (_Bare > 0.5) { c = i.color.rgb; m = max(_Steel, 1 - smoothstep(0.05, 0.14, max(c.r, c.b) - min(c.r, c.b))); }
                else { c = Seen(SAMPLE_TEXTURE2D(_Paint, sampler_Paint, i.uv.xy).rgb); n = Bend(n, i.uv.xy, i.positionVS); ins = !front; m = ins ? 0 : SAMPLE_TEXTURE2D(_Form, sampler_Form, i.uv.xy).g; }
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); float shade = sun.shadowAttenuation;
                float lit = smoothstep(-0.25, 0.45, dot(n, L)) * lerp(0.35, 1, shade);
                float3 soft = lerp(c * float3(0.70, 0.71, 0.83), c * float3(1.08, 1.06, 1.02), lit);
                float3 r = reflect(-v, n); float h = r.y * 0.9 + 0.22 * r.x; float3 met = c * lerp(float3(0.64, 0.65, 0.76), float3(1.02, 1.01, 1.00), smoothstep(-0.50, 0.18, h));
                met = lerp(met, c * 1.14 + 0.02, smoothstep(0.30, 0.62, h) * (0.35 + 0.65 * lit)); met *= lerp(0.80, 1.06, lit); met = lerp(met, met * float3(0.76, 0.76, 0.86), smoothstep(-0.12, -0.24, h) * (1 - smoothstep(-0.46, -0.60, h)) * 0.7);
                float s = max(0, dot(r, L)); float3 wh = min(1, c * 1.5 + 0.22); met = lerp(met, wh, smoothstep(0.86, 0.97, s) * 0.55 * lerp(0.4, 1, shade)); met += c * float3(0.55, 0.65, 0.85) * smoothstep(0.80, 0.97, max(0, dot(r, normalize(float3(-0.8, 0.25, 0.25))))) * 0.30;
                float3 o = lerp(soft, met, m); float f = 1 - max(0, dot(n, v)); o = lerp(o, float3(1, 0.95, 0.85), smoothstep(0.66, 0.98, f) * smoothstep(0, 0.6, n.y * 0.6 + n.x * 0.5) * 0.18 * shade);
                if (_Real > 0.5) { float3 q = c * lerp(float3(0.60, 0.61, 0.68), float3(1.10, 1.08, 1.04), smoothstep(-0.80, 0.90, dot(n, L)) * lerp(0.45, 1, shade)); o = lerp(q, q * lerp(0.80, 1.14, smoothstep(-0.7, 0.8, h)) + (c * 0.7 + 0.12) * pow(s, 22) * 0.55 * shade, m); }   // Sir Joshua and the cult
                if (ins && i.uv.z < 0.01) o = float3(0.105, 0.085, 0.085) + o * 0.10;
                half3 col = Lit(o); float3 nw = normalize(i.normalWS) * (front ? 1 : -1);
                half3 k = SampleSH(normalize(nw + float3(0, 0.6, 0))) + sun.color * (0.40 * lerp(0.45, 1, shade)) + 0.03;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0; inputData.positionWS = i.positionWS; inputData.normalWS = nw; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1)); k += l.color * (l.distanceAttenuation * l.shadowAttenuation * saturate(dot(nw, l.direction) * 0.6 + 0.4) * 0.8);
                    LIGHT_LOOP_END
                #endif
                k = min(k, 1.35); col = col * k; col = lerp(col, _Flash.rgb, _Flash.a);
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Ink"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            struct Varyings { float4 positionCS : SV_POSITION; half fog : TEXCOORD0; half3 k : TEXCOORD1; };
            Varyings vert(Attributes i)
            {
                Varyings o; float3 p = TransformWorldToView(Placed(i)), n = normalize(TransformWorldToViewDir(TransformObjectToWorldNormal(i.normalOS))); p += n * (_Ink * clamp(-p.z / 4, 0.6, 1.6)); p.z -= 0.006;
                o.positionCS = _Ink > 0 ? TransformWViewToHClip(p) : float4(2, 2, 2, 1); o.fog = ComputeFogFactor(o.positionCS.z); o.k = min(1, SampleSH(float3(0, 1, 0)) + _MainLightColor.rgb * 0.40 + 0.05); return o;
            }
            half4 frag(Varyings i) : SV_Target { return half4(MixFog(Lit(half3(0.20, 0.165, 0.18)) * i.k, i.fog), 1); }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
