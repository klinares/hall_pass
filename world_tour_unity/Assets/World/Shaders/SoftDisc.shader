// Phase 11A (GFX): a soft round disc on a flat quad, no texture. Blended (black, alpha) it is the contact shadow under the
// Star, Riff and the people; additive (warm) it is the pool of light under a street lamp at night. Blend modes are material
// properties, so both looks are one shader with no keywords.
Shader "WorldTour/SoftDisc"
{
    Properties
    {
        _Color ("Color (alpha = strength)", Color) = (0, 0, 0, 0.45)
        _Falloff ("Falloff", Range(0.5, 6)) = 1.6
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 10
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        _Lift ("Lift toward the camera (m)", Float) = 0.1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "SoftDisc"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            ZTest [_ZTest]
            Offset -1, -1
            Cull Off
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Falloff;
                float _SrcBlend, _DstBlend;
                float _ZTest, _Lift;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                // drawn a little toward the camera, so a disc lying on the ground never loses the depth test to the ground itself
                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                wp += normalize(_WorldSpaceCameraPos - wp) * _Lift;
                o.positionCS = TransformWorldToHClip(wp);
                o.uv = v.uv * 2 - 1;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half r = saturate(1 - dot(i.uv, i.uv));
                // a wide soft plateau (smoothstep of 1 - d^2); _Falloff > 1 only sharpens the pool of light a little
                half a = r * r * (3 - 2 * r);
                if (_Falloff > 1.65) a *= r;
                a *= _Color.a;
                if (_SrcBlend == 2) return half4(lerp(half3(1, 1, 1), _Color.rgb, a), 1);   // multiply (DstColor Zero): the contact shadow
                return half4(_Color.rgb * (_DstBlend == 1 ? a : 1), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
