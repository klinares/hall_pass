// 12X gremlins (GREMART): the body of an ornament thief. A round body that reads as TV static: a blocky speckle that changes about twelve times a second,
// tinted by _Tint (one of six colours), with a slow scan band, soft light from the sun's side, a little glow of its own so it reads at dusk, and a bright rim.
// URP, one pass, no keywords except fog, no textures, no new post effect. Works on WebGL2.
Shader "WorldTour/Gremlin12Static"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.2, 0.8, 0.8, 1)
        _Seed ("Seed", Float) = 0
        _Cells ("Static cells per metre", Float) = 44
        _Rate ("Static changes per second", Float) = 12
        _Glow ("Own light", Range(0, 1)) = 0.35
        _Flash ("Hit flash", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Static"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Seed, _Cells, _Rate;
                half _Glow, _Flash;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posOS : TEXCOORD0; float3 posWS : TEXCOORD1; half3 nWS : TEXCOORD2; half fog : TEXCOORD3; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.posOS = v.positionOS.xyz;
                o.posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.nWS = (half3)TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            float hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float t = floor(_Time.y * _Rate + _Seed * 7.31);
                float3 off = float3(t * 1.37, t * 2.11, t * 0.73) + _Seed * 13.1;
                float3 cell = floor(i.posOS * _Cells);
                half n = hash13(cell + off);
                half n2 = hash13(cell * 1.7 + off + 11.0);
                half n3 = hash13(cell + off + 23.0);
                half cb = hash13(floor(i.posOS * (_Cells * 0.3)) + off * 0.5);
                // ART-E item 26: far away a pixel covers a whole cell or more and the speckle shimmers. Fade it to its mean as the cells shrink toward a pixel (calm 0 near, 1 when a cell is under half a pixel); near stays as it was.
                float cellsPerPixel = max(length(ddx(i.posOS)), length(ddy(i.posOS))) * _Cells;
                half calm = (half)saturate((cellsPerPixel - 0.4) * 1.7);
                n = lerp(n, (half)0.5, calm); n2 = lerp(n2, (half)0.5, calm); n3 = lerp(n3, (half)0.5, calm); cb = lerp(cb, (half)0.5, calm);
                half3 gray = half3(n, n, n) * 0.72 + cb * 0.28;
                half3 noise = lerp(gray, half3(n, n2, n3), 0.2);
                half3 base = _Tint.rgb;
                half3 col = base * (0.5 + 0.85 * noise);
                col = lerp(col, half3(1, 1, 1), step(0.955, n) * 0.85);
                col *= lerp(1, 0.3, step(n2, 0.04));
                half band = sin(i.posWS.y * 24 - _Time.y * 4 + _Seed) * 0.5 + 0.5;
                col *= 0.9 + 0.2 * band;
                half3 N = normalize(i.nWS);
                half ndl = dot(N, (half3)_MainLightPosition.xyz) * 0.5 + 0.5;
                half lum = saturate(dot(_MainLightColor.rgb, half3(0.3, 0.59, 0.11)));
                col *= lerp(0.62, 1.0, ndl) * lerp(0.78, 1.0, lum);
                col += base * _Glow * 0.45 * (0.5 + noise.x);
                half3 V = normalize((half3)GetWorldSpaceViewDir(i.posWS));
                half rim = pow(1 - saturate(dot(N, V)), 2.5);
                col += base * rim * 0.3 + half3(1, 1, 1) * rim * 0.1;
                col = lerp(col, half3(1, 1, 1), _Flash * 0.65);
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
