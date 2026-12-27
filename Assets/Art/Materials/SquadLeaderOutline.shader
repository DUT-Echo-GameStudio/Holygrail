Shader "Holygrail/Squad Leader Outline"
{
    Properties
    {
        [HDR] _OutlineColor("Outline Color", Color) = (2, 1.1, 0.16, 1)
        _OutlineWidth("Outline Width (m)", Float) = 0.022
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "RenderType" = "Transparent" }
        Pass
        {
            Cull Front
            ZTest LEqual
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            float4 Vert(float3 position : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float3 expanded = TransformObjectToWorld(position) + TransformObjectToWorldNormal(normal) * _OutlineWidth;
                return TransformWorldToHClip(expanded);
            }

            half4 Frag() : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
