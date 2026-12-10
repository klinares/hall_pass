// Phase 11A (GFX): the pond. Opaque (no sorting, no depth or opaque texture needed), no textures: two slow wave normals made
// from sines, a deep-to-shallow tint, the sky at grazing angles (fresnel), a soft sun glint and the main light's shadow.
// One pass plus a depth pass; cost is a few ALU per pixel on a single flat mesh.
Shader "WorldTour/PondWater"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.16, 0.42, 0.62, 1)
        _Shallow ("Shallow", Color) = (0.42, 0.74, 0.86, 1)
        _SkyTint ("Sky reflection", Color) = (0.72, 0.84, 1.0, 1)
        _Glint ("Sun glint", Range(0, 4)) = 1.4
        _WaveScale ("Wave scale (1/m)", Float) = 1.3
        _WaveSpeed ("Wave speed", Float) = 0.45
        _WaveStrength ("Wave strength", Range(0, 1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Deep, _Shallow, _SkyTint;
            float _Glint;
            float _WaveScale, _WaveSpeed, _WaveStrength;
        CBUFFER_END
        float4 _WT_SkyReflect;      // set by the day cycle (alpha 0 elsewhere: use _SkyTint)
        float4 _WT_MoonDir;
        float _WT_Night;
        float _WT_Lite;             // stage 18: 1 in the Lite graphics level (GfxQuality): flat tinted water, no waves, glint or reflection
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fogFactor : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // the slope of a few crossing sine waves, as a normal
            half3 WaveNormal(float2 p, float t)
            {
                float2 g = 0;
                float2 d1 = float2(0.8, 0.6), d2 = float2(-0.5, 0.86), d3 = float2(0.2, -0.98);
                g += d1 * cos(dot(p, d1) * 1.0 + t * 1.0);
                g += d2 * cos(dot(p, d2) * 1.7 + t * 1.3) * 0.6;
                g += d3 * cos(dot(p, d3) * 3.1 + t * 1.9) * 0.3;
                g += float2(0.7, -0.7) * cos(dot(p, float2(0.7, -0.7)) * 5.3 - t * 2.4) * 0.15;
                return normalize(half3(-g.x * _WaveStrength, 1, -g.y * _WaveStrength));
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (_WT_Lite > 0.5)
                {
                    half3 flatBody = lerp(_Shallow.rgb, _Deep.rgb, 0.4);
                    Light FL = GetMainLight();
                    half3 flatC = flatBody * (SampleSH(half3(0, 1, 0)) + FL.color * saturate(FL.direction.y) * 0.4);
                    return half4(MixFog(flatC, i.fogFactor), 1);
                }
                float t = _Time.y * _WaveSpeed;
                half3 n = WaveNormal(i.positionWS.xz * _WaveScale, t * 2.0);
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = lerp(0.55, 1.0, L.shadowAttenuation);
                half ndv = saturate(dot(n, v));
                half fres = pow(1 - ndv, 4) * 0.85 + 0.05;
                half3 ambient = SampleSH(half3(0, 1, 0));
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, saturate(ndv * 1.2));
                half3 lit = body * (ambient + L.color * saturate(L.direction.y) * shadow * 0.55);
                half3 skyCol = _WT_SkyReflect.a > 0.5 ? _WT_SkyReflect.rgb * 1.1 : _SkyTint.rgb * (ambient * 0.6 + L.color * 0.25);
                half3 sky = skyCol;
                half3 c = lerp(lit, sky, fres);
                half3 h = normalize(L.direction + v);
                half spec = pow(saturate(dot(n, h)), 180) * _Glint * shadow;
                c += L.color * spec * (1 - _WT_Night * 0.7);
                // the moon in the water: a soft shimmering path, only at night
                half3 r = reflect(-v, n);
                half moon = saturate(dot(r, normalize(_WT_MoonDir.xyz)));
                c += _WT_Night * half3(1.0, 0.95, 0.8) * (pow(moon, 400) * 1.6 + pow(moon, 40) * 0.12);
                c = MixFog(c, i.fogFactor);
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 frag() : SV_Target { return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
