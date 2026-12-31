// Luminar/Laid: a painted strip lying on the ground (a lane, its grass edge, the river's bank) or on the water (the foam along it, which runs with the stream and laps in and out).
// Drawn after what's solid and never written to the depth, so the strips lie over one another without a flicker: which goes over which is the material's queue. Each is reckoned a little nearer
// the eye than it lies, more so the farther off, since the land itself is drawn in coarser steps there.
Shader "Luminar/Laid"
{
    Properties
    {
        [MainTexture] _BaseMap ("Paint", 2D) = "white" {}
        _Run ("Runs along (lengths a second)", Float) = 0
        _Lap ("Laps in and out (of its width)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float _Run, _Lap;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; };
            Varyings vert(Attributes i)
            {
                Varyings o; float3 at = TransformObjectToWorld(i.positionOS.xyz), eye = GetCameraPositionWS() - at; float d = max(length(eye), 0.01);
                o.positionWS = at; o.positionCS = TransformWorldToHClip(at); float4 near = TransformWorldToHClip(at + eye / d * min(0.03 + 0.005 * d, d * 0.3)); o.positionCS.z = near.z / near.w * o.positionCS.w;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv; o.uv.x += frac(_Run * _Time.y); o.uv.y += _Lap * sin(_Time.y * 0.9 + (at.x + at.z) * 0.35); o.fog = ComputeFogFactor(o.positionCS.z); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); clip(paint.a - 0.02); float3 n = normalize(i.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); half3 light = SampleSH(n) + sun.color * (saturate(dot(n, sun.direction)) * sun.shadowAttenuation);
                return half4(MixFog(paint.rgb * light, i.fog), paint.a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
