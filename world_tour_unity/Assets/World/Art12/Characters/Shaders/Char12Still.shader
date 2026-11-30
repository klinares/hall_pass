// Phase 12.1 r3 (CHAR12c): editor stills only (Char12Look). The body's vertex colours with a soft key light and a rim, so shapes and colours read in the
// orthographic proportion stills. Not used by any material in the game, so it is not in any build.
Shader "Hidden/WorldTour/Char12Still"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Still"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 c : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float4 c : COLOR; float3 wp : TEXCOORD1; };
            V vert(A i)
            {
                V o;
                o.wp = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(o.wp);
                o.n = TransformObjectToWorldNormal(i.n);
                o.c = i.c;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 l = normalize(float3(-0.45, 0.75, 0.55));
                float3 v = normalize(GetWorldSpaceViewDir(i.wp));
                float key = saturate(dot(n, l)) * 0.55 + 0.45;
                float rim = pow(1.0 - saturate(dot(n, v)), 3.0) * 0.25;
                float3 c = i.c.rgb * key + rim;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
