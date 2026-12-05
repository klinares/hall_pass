// 12X gremlins (GREMART): particles drawn by shape, no textures. _Shape 0 = a quarter note, 1 = an eighth note (with a flag), 2 = a confetti chip,
// 3 = a four-point spark, 4 = a soft ground blob (the gremlin's shadow). The colour comes from the particle (vertex color). One shader, no keywords but fog.
Shader "WorldTour/Gremlin12Fx"
{
    Properties
    {
        _Shape ("Shape (0 note, 1 eighth, 2 chip, 3 spark, 4 blob)", Float) = 0
        _Boost ("Brightness", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "Gremlin12Fx"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Shape, _Boost;
                float _SrcBlend, _DstBlend;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv * 2 - 1;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            float Ell(float2 p, float2 c, float2 r, float rot)
            {
                p -= c;
                float cs = cos(rot), sn = sin(rot);
                p = float2(cs * p.x + sn * p.y, -sn * p.x + cs * p.y);
                return length(p / r);
            }
            half4 frag(Varyings i) : SV_Target
            {
                half a;
                float2 p = i.uv;
                if (_Shape < 1.5)
                {
                    half head = 1 - smoothstep(0.85, 1.0, Ell(p, float2(-0.26, -0.55), float2(0.38, 0.27), 0.45));
                    half stem = smoothstep(0.0, 0.05, 0.075 - abs(p.x - 0.1)) * smoothstep(0.0, 0.05, p.y + 0.55) * smoothstep(0.0, 0.05, 0.85 - p.y);
                    half flag = 0;
                    if (_Shape > 0.5)
                    {
                        float fx = p.x - 0.1;
                        float fy = p.y - (0.78 - 0.7 * saturate(fx * 2.0) * saturate(fx * 2.0));
                        flag = smoothstep(0, 0.05, fx + 0.02) * smoothstep(0, 0.05, 0.5 - fx) * smoothstep(0, 0.05, 0.14 - abs(fy));
                    }
                    a = saturate(head + stem + flag);
                }
                else if (_Shape < 2.5)
                {
                    half2 q = abs(p) - half2(0.9, 0.55);
                    a = saturate(-max(q.x, q.y) * 14);
                }
                else if (_Shape < 3.5)
                {
                    half s = sqrt(abs(p.x)) + sqrt(abs(p.y));
                    half glow = saturate(1 - length(p));
                    a = saturate((1 - smoothstep(0.55, 1.0, s)) + glow * glow * 0.6);
                }
                else
                {
                    half r = saturate(1 - length(p));
                    a = r * r;
                }
                a *= i.color.a;
                half3 c = i.color.rgb * _Boost;
                if (_DstBlend == 1) c *= a;
                else c = MixFog(c, i.fog);
                return half4(c, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
