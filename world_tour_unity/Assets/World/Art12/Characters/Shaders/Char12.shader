// Phase 12.0 (CHAR12): the one shader every new-look character uses (the Star, the crew, Riff).
// The mesh carries everything per vertex, so one material serves every look:
//   color      albedo in sRGB (palette colour, skin, hair, coat)
//   uv0.xy     cloth coordinates in model units (around, along): detail tiling and patterns
//   uv1        x detail tile (0 weave, 1 knit, 2 strands, 3 fur; 12.1 r5: 4 a glittering weave), y detail strength, z smoothness, w pattern (0 plain, 1 stripes, 2 dots, 3 stars, 4 checks; 12.1: 5 glitter)
//   uv2        x detail scale (repeats per model unit), y rim, z skin softness (wrap), w glow (eye catch-lights stay bright)
// The detail normal is applied with a tangent frame from screen derivatives, so the mesh needs no tangents.
Shader "WorldTour/Char12"
{
    Properties
    {
        _DetailAtlas ("Detail normals 2x2 (weave, knit, strands, fur)", 2D) = "bump" {}
        _RimColor ("Rim colour", Color) = (0.32, 0.34, 0.46, 1)
        _PatternScale ("Pattern cells per model unit", Float) = 7
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _DetailAtlas_ST;
            float4 _RimColor;
            float _PatternScale;
        CBUFFER_END
        TEXTURE2D(_DetailAtlas); SAMPLER(sampler_DetailAtlas);
        float _WT_Lite;     // stage 18: 1 in the Lite graphics level (GfxQuality sets it), 0 otherwise
        // LIGHT36 (LookRig sets them in Standard, zero otherwise): her position; rim colour (a = on); fill share per channel; (inner, outer metres, others' share)
        float4 _WT_HeroPos, _WT_HeroRim, _WT_HeroFill, _WT_HeroRange;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                float2 cloth : TEXCOORD3;
                float4 mat : TEXCOORD4;
                float4 extra : TEXCOORD5;
                half fogFactor : TEXCOORD6;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.cloth = v.uv0.xy;
                o.mat = v.uv1;
                o.extra = v.uv2;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // w: the width of one pixel in pattern units (taken once, outside any branch)
            float AaStep(float edge, float x, float w)
            {
                return saturate((x - edge) / w + 0.5);
            }

            // 0..1 how much of the pattern's mark colour shows here
            float PatternMask(float pat, float2 q, float w)
            {
                float m = 0;
                if (pat > 0.5 && pat < 1.5)        // stripes across the garment
                {
                    m = 1 - AaStep(0.2, abs(frac(q.y) - 0.5), w);
                }
                else if (pat > 1.5 && pat < 2.5)   // dots, every other row shifted
                {
                    float2 g = q; g.x += 0.5 * floor(g.y);
                    float d = length(frac(g) - 0.5);
                    m = 1 - AaStep(0.2, d, w);
                }
                else if (pat > 2.5 && pat < 3.5)   // little five-point stars
                {
                    float2 g = q * 0.8; g.x += 0.5 * floor(g.y);
                    float2 c = frac(g) - 0.5;
                    float a = atan2(c.x, c.y);
                    float r = length(c);
                    float k = abs(frac(a * 5.0 / 6.2831853 + 0.5) - 0.5) * 2.0;   // 0 at a point, 1 between points
                    float edge = lerp(0.27, 0.115, k);
                    m = 1 - AaStep(0, r - edge, w * 0.8);
                }
                else if (pat > 3.5 && pat < 4.5)   // checks (gingham: the crossings are darkest)
                {
                    float sx = 1 - AaStep(0.25, abs(frac(q.x) - 0.5), w);
                    float sy = 1 - AaStep(0.25, abs(frac(q.y) - 0.5), w);
                    m = saturate(sx * 0.55 + sy * 0.55);
                }
                return m;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = SafeNormalize(i.normalWS);
                float2 uvd = i.cloth * i.extra.x;

                // detail normal from the 2x2 atlas, gradients of the unwrapped coordinate (no seams at the tile edge)
                float tileRaw = round(i.mat.x);
                float glit = step(3.5, tileRaw);          // 12.1 r5: tile 4 = a weave that glitters (the pattern channel stays the look's pattern)
                float tile = tileRaw - 4.0 * glit;
                // stage 18: the Lite level (_WT_Lite = 1) skips the detail normal altogether (one texture read and the tangent maths less per pixel)
                if (_WT_Lite < 0.5 && i.mat.y > 0.001)
                {
                    float2 cell = float2(fmod(tile, 2.0), floor(tile * 0.5)) * 0.5;
                    float2 suv = cell + 0.008 + frac(uvd) * 0.484;
                    float2 gx = ddx(uvd) * 0.484, gy = ddy(uvd) * 0.484;
                    half4 ns = SAMPLE_TEXTURE2D_GRAD(_DetailAtlas, sampler_DetailAtlas, suv, gx, gy);
                    half3 nts = UnpackNormalScale(ns, i.mat.y);
                    float3 dp1 = ddx(i.positionWS), dp2 = ddy(i.positionWS);
                    float2 du1 = ddx(uvd), du2 = ddy(uvd);
                    float3 dp2perp = cross(dp2, N), dp1perp = cross(N, dp1);
                    float3 T = dp2perp * du1.x + dp1perp * du2.x;
                    float3 B = dp2perp * du1.y + dp1perp * du2.y;
                    float inv = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-20));
                    N = normalize(T * inv * nts.x + B * inv * nts.y + N * nts.z);
                }

                // albedo: sRGB vertex colour, the pattern mixed in sRGB like the old fabric tiles, then to linear
                half3 baseC = i.color.rgb;
                float pat = round(i.mat.w);
                half luma = dot(baseC, half3(0.299, 0.587, 0.114));
                half3 markC = luma > 0.55 ? baseC * 0.45 : lerp(baseC, half3(1, 1, 1), 0.7);
                float2 q = i.cloth * _PatternScale;
                float pw = max(max(fwidth(q.x), fwidth(q.y)), 1e-4);
                float pm = PatternMask(pat, q, pw);
                half3 alb = lerp(baseC, markC, pm);
                // 12.1: glitter (sparkly clogs, sequins, glitter boots): a few cells per pattern unit catch the light, twinkling as the view moves
                float spark = 0;
                if (pat > 4.5 || glit > 0.5)
                {
                    float2 gq = q * 3.0;
                    float2 gc = floor(gq);
                    float hsh = frac(sin(dot(gc, float2(12.9898, 78.233))) * 43758.5453);
                    float2 gp = frac(gq) - 0.5;
                    float3 vd = GetWorldSpaceNormalizeViewDir(i.positionWS);
                    float tw = 0.5 + 0.5 * sin(dot(vd, float3(31.0, 17.0, 23.0)) * (1.0 + hsh * 3.0) + hsh * 40.0);
                    spark = step(0.55, hsh) * saturate(1.0 - length(gp) * 3.2) * tw;
                    alb = lerp(alb, lerp(baseC, half3(1, 1, 1), 0.75), saturate(spark * 1.4));
                }
                #if !defined(UNITY_COLORSPACE_GAMMA)
                alb = SRGBToLinear(alb);
                #endif

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = N;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = i.fogFactor;
                d.bakedGI = SampleSH(N);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = alb;
                s.alpha = 1;
                s.smoothness = i.mat.z;
                s.metallic = 0;
                s.occlusion = 1;
                s.normalTS = half3(0, 0, 1);
                half4 c = UniversalFragmentPBR(d, s);

                // skin softness: light wraps a little past the terminator (warm, like light through skin)
                Light ml = GetMainLight();
                float ndl = dot(N, ml.direction);
                float wrap = saturate((ndl + 0.45) / 1.45) - saturate(ndl);
                c.rgb += alb * half3(1.0, 0.62, 0.5) * ml.color * (wrap * i.extra.z * 0.55);
                // rim: a soft cool edge so dark fur and hair keep their outline in shade and at night
                float fres = pow(1 - saturate(dot(N, d.viewDirectionWS)), 3.0);
                c.rgb += _RimColor.rgb * fres * i.extra.y;
                // LIGHT36: she, and the people near her, stand out: an edge light in the place's colour (tinted part way by the sun) and a little of
                // their own colour on the unlit side, so skin and clothes keep their swatch hue. A uniform branch: no keyword, no variant.
                UNITY_BRANCH if (_WT_HeroRim.a > 0.5)
                {
                    float heroNear = lerp(1.0 - smoothstep(_WT_HeroRange.x, _WT_HeroRange.y, distance(i.positionWS.xz, _WT_HeroPos.xz)), 1.0, _WT_HeroRange.z);
                    half sunMax = max(max(ml.color.r, ml.color.g), max(ml.color.b, 0.001));
                    half3 sunHue = lerp(half3(1, 1, 1), ml.color / sunMax, 0.35);
                    float heroOwn = 0.12 + 0.88 * saturate(dot(alb, float3(2.5, 5.0, 1.0)));   // BUILD37: a black coat stays black (the added edge light made her blue-grey)
                    c.rgb += _WT_HeroRim.rgb * sunHue * (fres * saturate(N.y * 0.5 + 0.75) * heroNear * heroOwn);
                    c.rgb += alb * _WT_HeroFill.rgb * ((1.0 - saturate(ndl)) * heroNear);
                }
                // glow: catch-lights in the eyes stay bright whatever the light
                c.rgb = lerp(c.rgb, alb * 1.15, saturate(i.extra.w));
                c.rgb += alb * spark * 0.6;
                c.rgb = MixFog(c.rgb, d.fogCoord);
                return half4(min(c.rgb, 8.0), 1);   // BUILD37: never a huge value into the bloom
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 vert(Attributes v) : SV_POSITION
            {
                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(wp, n, _LightDirection));
                return ApplyShadowClamping(cs);
            }
            half4 frag() : SV_Target { return 0; }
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
            struct Attributes { float4 positionOS : POSITION; };
            float4 vert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
