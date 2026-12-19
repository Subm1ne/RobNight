// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026.
// Marks the screen pixels where a revealed guard is directly visible (stencil = 1, no colour), so the
// see-through-walls pass only paints the parts that are really behind walls, not his own layered clothes.
Shader "Hidden/RobNight/XRayMark"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Name "Mark"
            ColorMask 0 ZWrite Off ZTest LEqual Cull Back
            Stencil { Ref 1 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 pos : POSITION; };
            float4 vert(A i) : SV_POSITION { return TransformObjectToHClip(i.pos.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
