// Phase 11A (GFX): the sky for the day cycle. The same three-stop gradient as WorldTour/SkyGradient (so a venue's look can be
// copied straight in), plus a sun disc and glow, a moon, soft drifting clouds and, at night, twinkling stars. Unlit, no
// textures, one draw. DayCycle sets every property; materials are runtime copies, never the asset.
Shader "WorldTour/SkyCycle"
{
    Properties
    {
        _Top ("Top", Color) = (0.36, 0.55, 0.95, 1)
        _Mid ("Upper sky", Color) = (0.62, 0.78, 1.0, 1)
        _Horizon ("Horizon", Color) = (1.0, 0.88, 0.82, 1)
        _Bottom ("Below", Color) = (0.92, 0.82, 0.8, 1)
        _SunColor ("Sun glow", Color) = (1.0, 0.8, 0.55, 1)
        _SunDir ("Sun direction (towards the sun)", Vector) = (-0.5, 0.6, -0.6, 0)
        _MoonDir ("Moon direction", Vector) = (0.4, 0.5, 0.6, 0)
        _CloudColor ("Clouds", Color) = (1, 0.97, 0.95, 1)
        _Cloudiness ("Cloud cover", Range(0, 1)) = 0.45
        _Night ("Night (stars, moon)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Top, _Mid, _Horizon, _Bottom, _SunColor, _CloudColor;
                float4 _SunDir, _MoonDir;
                float _Cloudiness, _Night;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float up = saturate(h);
                half3 c = lerp(_Horizon.rgb, _Mid.rgb, saturate(up * 4.0));
                c = lerp(c, _Top.rgb, saturate((up - 0.15) * 1.6));

                // stars: one candidate per cell of a direction grid, only above the horizon, twinkling slowly
                if (_Night > 0.01)
                {
                    float3 q = d * 140.0;
                    float3 cell = floor(q);
                    float sh = Hash3(cell);
                    float3 centre = cell + 0.5;
                    float dist = length(q - centre);
                    float star = step(0.975, sh) * saturate(1.0 - dist * 2.0);
                    star *= 0.6 + 0.4 * sin(_Time.y * (1.5 + sh * 3.0) + sh * 40.0);
                    c += star * _Night * saturate(h * 6.0) * (1.4 + 1.6 * frac(sh * 97.0));   // some stars bright enough to bloom
                }

                // sun: a wide glow and a small bright disc
                float s = saturate(dot(d, normalize(_SunDir.xyz)));
                c += _SunColor.rgb * (pow(s, 6.0) * 0.28 + pow(s, 60.0) * 0.5 + smoothstep(0.9985, 0.9993, s) * 2.0 * (1 - _Night));

                // moon: a pale disc with a soft halo
                float m = saturate(dot(d, normalize(_MoonDir.xyz)));
                c += _Night * (half3(1.0, 0.98, 0.9) * smoothstep(0.9975, 0.9982, m) * 2.4 + half3(0.35, 0.45, 0.8) * (pow(m, 30.0) * 0.5 + pow(m, 6.0) * 0.12));

                // clouds: two octaves of value noise on a flat layer overhead, drifting
                if (h > 0.0)
                {
                    float2 uv = d.xz / (h + 0.12) * 1.4 + float2(_Time.y * 0.012, _Time.y * 0.004);
                    float n = Noise(uv) * 0.65 + Noise(uv * 2.7 + 3.1) * 0.35;
                    float cover = smoothstep(1.0 - _Cloudiness, 1.15 - _Cloudiness * 0.6, n) * saturate(h * 4.0);
                    half3 cloud = _CloudColor.rgb * (0.85 + 0.15 * n) + _SunColor.rgb * pow(s, 4.0) * 0.25;
                    c = lerp(c, cloud, cover * 0.85);
                }

                c = lerp(c, _Bottom.rgb, saturate(-h * 5.0));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
