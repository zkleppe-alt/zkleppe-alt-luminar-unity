// Luminar/Sail Paint: the ship and the southern isles (Tools/sail/bake.py), coloured point by point as the phone's sailing game has them, with a painting over that: her planks, her sail, or, for the isles' ground
// (_Land 1), grass, rock and sand each from its own tile by what the ground is. Both sides are drawn. Shadows and depth come from URP's own Lit shader.
Shader "Luminar/Sail Paint"
{
    Properties
    {
        [MainTexture] _BaseMap ("Painting", 2D) = "white" {}
        _BaseColor ("Gain", Vector) = (1, 1, 1, 1)
        _Land ("Ground", Float) = 0
        _Glow ("Light through it", Float) = 0
        _GrassTex ("Grass", 2D) = "white" {}
        _RockTex ("Rock", 2D) = "white" {}
        _SandTex ("Sand", 2D) = "white" {}
        _Cull ("Cull", Float) = 0
        _Cut ("Built so far (the world's height)", Float) = 100000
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex); TEXTURE2D(_RockTex); SAMPLER(sampler_RockTex); TEXTURE2D(_SandTex); SAMPLER(sampler_SandTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float4 _GrassTex_ST; float4 _RockTex_ST; float4 _SandTex_ST; float _Land; float _Glow; float _Cull; float _Cut;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float4 color : TEXCOORD3; float fog : TEXCOORD4; };
            Varyings vert(Attributes i)
            {
                Varyings o; VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz); o.positionCS = p.positionCS; o.positionWS = p.positionWS; o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv; o.color = i.color; o.fog = ComputeFogFactor(p.positionCS.z); return o;
            }
            float3 ToLight(float3 c)   // the colours are as a picture has them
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
            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                clip(_Cut - i.positionWS.y);   // on the slip, only what's built is there (LuminarShip.Yard)
                float3 n = normalize(i.normalWS); if (!front && _Land < 0.5) n = -n; float3 c = i.color.rgb * _BaseColor.rgb;
                if (_Land > 0.5)
                {
                    float3 v = i.color.rgb, w = i.positionWS; float gr = saturate((v.g - max(v.r, v.b)) * 9.0), sd = saturate((v.r - v.b) * 3.0 - gr);
                    float3 a = ToPicture(SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, w.xz / 6.0).rgb) * 1.85;
                    float3 b = lerp(ToPicture(SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, w.xy / 8.0).rgb), ToPicture(SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, w.xz / 8.0).rgb), smoothstep(0.5, 0.8, n.y)) * 1.9;
                    float3 s = ToPicture(SAMPLE_TEXTURE2D(_SandTex, sampler_SandTex, w.xz / 5.0).rgb) * 1.28; float3 t = lerp(lerp(b, s, sd), a, gr); float l = dot(t, float3(0.333, 0.333, 0.333));
                    c *= lerp(float3(1, 1, 1), lerp(float3(l, l, l), t, 0.35), 0.75);
                }
                else c *= ToPicture(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb);
                c = ToLight(c); Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); float d = dot(n, sun.direction);
                float3 light = SampleSH(n) + sun.color * ((saturate(d) + _Glow * saturate(-d)) * sun.shadowAttenuation);
                return half4(MixFog(c * light, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack "Universal Render Pipeline/Lit"
}
