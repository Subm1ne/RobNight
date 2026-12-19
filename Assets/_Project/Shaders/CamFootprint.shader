// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026.
// Additive, vertex-coloured overlay that draws where a security camera is looking on the floor and walls.
Shader "RobNight/CamFootprint"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END
            struct A { float4 pos : POSITION; half4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; half4 col : COLOR; };
            V vert (A a) { V v; v.pos = TransformObjectToHClip(a.pos.xyz); v.col = a.col * _Color; return v; }
            half4 frag (V v) : SV_Target { return v.col; }
            ENDHLSL
        }
    }
}
