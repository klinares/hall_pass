// Phase 11A builder RIFF: a soft rim light for riff (the black shepherd), drawn as his second material over the same skinned mesh.
// Additive and unlit: where his surface turns away from the camera it adds a little cool light, so his outline reads on dark places (club, theater) and at night.
// It also adds his glow strip (_GlowMap, one texel per paint, the same UVs as his palette): a faint lift on the coat so he never goes fully black, a warm glow in
// the eyes and a bright catch-light. It never darkens, writes no depth and casts no shadow; fog fades it out with the distance.
Shader "WorldTour/RiffRim"
{
    Properties
    {
        [HDR] _RimColor ("Rim color", Color) = (0.36, 0.38, 0.48, 1)
        _RimPower ("Rim power", Range(1, 8)) = 2.6
        [NoScaleOffset] _GlowMap ("Glow (per paint)", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "RiffRim"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _RimColor;
                half _RimPower;
            CBUFFER_END
            TEXTURE2D(_GlowMap); SAMPLER(sampler_GlowMap);
            float4 _WT_HeroRim, _WT_HeroFill;   // LIGHT36 (LookRig): a of the rim = on, a of the fill = how much brighter her dog's edge is; zero otherwise
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; half fog : TEXCOORD2; float2 uv : TEXCOORD3; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetCameraPositionWS() - p;
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.uv = v.uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half rim = 1.0h - saturate(dot(SafeNormalize(i.normalWS), SafeNormalize(i.viewWS)));
                half3 c = _RimColor.rgb * pow(max(rim, 1e-4h), _RimPower) + SAMPLE_TEXTURE2D(_GlowMap, sampler_GlowMap, i.uv).rgb;
                // LIGHT36: black on black (night, dark floors): a wider, brighter edge in the place's rim colour
                c += _WT_HeroRim.rgb * (_WT_HeroRim.a * _WT_HeroFill.a * rim * rim);
                return half4(min(MixFogColor(c, half3(0, 0, 0), i.fog), 4.0h), 1);   // BUILD37: never a huge value into the bloom
            }
            ENDHLSL
        }
    }
    FallBack Off
}
