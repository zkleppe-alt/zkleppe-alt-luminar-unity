// Luminar/Spirit: one of the Lumins as God lets the knight see them in the tombs: himself, his own face and armour, but made of light: pale, seen through a little, brightest at the edges, and fading
// out toward his feet. Lit by nothing, so no lamp near him burns him white.
Shader "Luminar/Spirit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Paint", 2D) = "white" {}
        _Tint ("The light he's made of", Color) = (0.62, 0.78, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Tint;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };
            Varyings vert(Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb; half grey = dot(paint, half3(0.3, 0.59, 0.11)); float3 n = normalize(i.normalWS), e = normalize(GetCameraPositionWS() - i.positionWS);
                half rim = pow(1.0 - saturate(dot(n, e)), 2.2), shade = 0.72 + 0.28 * saturate(n.y * 0.5 + 0.5), breath = 0.95 + 0.05 * sin(_Time.y * 1.7 + i.positionWS.y * 3.0);
                half3 c = lerp(half3(grey, grey, grey), paint, 0.45) * lerp(half3(1, 1, 1), _Tint.rgb, 0.55) * shade * 1.05 + _Tint.rgb * (0.10 + 0.55 * rim) * breath;
                return half4(saturate(c), saturate(0.74 + 0.30 * rim));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
