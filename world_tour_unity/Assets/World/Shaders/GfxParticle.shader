// Phase 11A (GFX): particles without textures. _Shape 0 = a soft glowing dot (fireflies, additive), 1 = a leaf or petal
// (a pointed ellipse), 2 = a confetti chip (a small rectangle). The color comes from the particle (vertex color).
// Blend modes are material properties: one shader, no keywords.
Shader "WorldTour/GfxParticle"
{
    Properties
    {
        _Shape ("Shape (0 dot, 1 leaf, 2 chip)", Float) = 0
        _Boost ("Brightness", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "GfxParticle"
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
            half4 frag(Varyings i) : SV_Target
            {
                half a;
                float2 p = i.uv;
                if (_Shape < 0.5)
                {
                    half r = saturate(1 - length(p));
                    a = r * r * (0.6 + 0.4 * r * r * 4);   // bright core, soft halo
                }
                else if (_Shape < 1.5)
                {
                    // a leaf: a lens shape along y, a soft vein down the middle
                    half w = (1 - p.y * p.y) * 0.55;
                    a = saturate((w - abs(p.x)) * 12);
                    a *= 1 - 0.25 * saturate(1 - abs(p.x) * 30);
                }
                else
                {
                    half2 q = abs(p) - half2(0.9, 0.55);
                    a = saturate(-max(q.x, q.y) * 14);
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
