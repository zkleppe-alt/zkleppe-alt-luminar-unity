// Luminar/Surf Water: the surf's sea. Its colour comes from the palette (_MainTex: across, how much foam; up, deep water to
// sunlit lip), or from _BaseColor for the far sea. The sky lies on it where you look along it, the sun breaks up on it in
// sparks, and its foam is lace. The same light as wetten() in Web/surf/index.html. If a machine can't run it, LuminarSurf
// keeps the plain materials.
Shader "Luminar/Surf Water"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _MainTex ("Palette", 2D) = "white" {}
        _Net ("Foam's lace", 2D) = "black" {}
        _Rip ("Ripples", 2D) = "gray" {}
        _Far ("The far sea", Float) = 0
        _Flow ("Run", Float) = 0
        _Glit ("Glitter", Float) = 1
        _SunDir ("Sun", Vector) = (0, 1, 0, 0)
        _SunCol ("Sun's colour", Color) = (1, 1, 1, 1)
        _Hor ("Horizon", Color) = (0.8, 0.9, 1, 1)
        _Zen ("Overhead", Color) = (0.2, 0.5, 0.8, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Net); SAMPLER(sampler_Net); TEXTURE2D(_Rip); SAMPLER(sampler_Rip);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _MainTex_ST; float4 _Net_ST; float4 _Rip_ST; float4 _SunDir; float4 _SunCol; float4 _Hor; float4 _Zen; float _Far; float _Flow; float _Glit;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; };

            Varyings vert(Attributes i)
            {
                Varyings o; VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS; o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv; o.fog = ComputeFogFactor(p.positionCS.z); return o;
            }
            float Rip(float2 q) { return SAMPLE_TEXTURE2D(_Rip, sampler_Rip, q).r; }
            float Net(float2 q) { return SAMPLE_TEXTURE2D(_Net, sampler_Net, q).r; }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), v = GetWorldSpaceNormalizeViewDir(i.positionWS); if (dot(n, v) < 0) n = -n;
                float2 uv = float2(i.positionWS.x, i.positionWS.z - _Flow) * 0.05, q = float2(0.86 * uv.x - 0.51 * uv.y, 0.51 * uv.x + 0.86 * uv.y) * 4.3; float t = _Time.y;
                float r1 = Rip(q + float2(t * 0.011, t * 0.017)), r2 = Rip(q * 1.7 - float2(t * 0.013, 0)); float3 nr = normalize(n + float3(r1 - 0.8, r1 - r2, r2 - 0.8) * 0.75);
                float3 rw = reflect(-v, normalize(lerp(n, nr, 0.35))), rs = reflect(-v, nr);
                float foam = (1 - _Far) * smoothstep(0.36, 0.95, i.uv.x), shade = i.uv.y;
                float3 water = lerp(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(i.uv.x * 0.25, shade)).rgb, 1, _Far) * _BaseColor.rgb;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); float lamp = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                float3 light = SampleSH(n) + sun.color * lamp;
                float3 body = water * light * (0.80 + 0.25 * r1);
                float ln = Net(uv * 3.3) * 0.62 + Net(uv * 8.3 + 0.37) * 0.5, edge = 1.02 - foam * 1.12, lacy = smoothstep(edge, edge + 0.26, ln), deep = saturate(ln * 0.55 + (Rip(uv * 1.9 + 0.2) * 0.5 + Rip(uv * 5.1) * 0.5 - 0.66) * 2.3);
                float fr = pow(1 - saturate(dot(n, v)), 3);
                body = lerp(body, lerp(_Hor.rgb, _Zen.rgb, saturate(rw.y * 1.3)), fr * 0.62 * (1 - foam));
                float sp = saturate(dot(rs, normalize(_SunDir.xyz))); body += _SunCol.rgb * _Glit * (pow(sp, 90) * 0.9 + pow(sp, 14) * 0.10) * (1 - lacy);
                float3 white = lerp(lerp(float3(0.60, 0.74, 0.80), _Zen.rgb, 0.18), lerp(float3(0.96, 0.99, 1), _SunCol.rgb, 0.22), 0.4 + 0.6 * deep) * (0.70 + 0.22 * saturate(n.y) + 0.14 * lamp);
                float3 col = lerp(body, white, lacy * smoothstep(0.02, 0.3, foam));
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack "Universal Render Pipeline/Lit"
}
