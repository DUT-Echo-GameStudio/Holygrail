Shader "Holygrail/Paris1889"
{
    Properties
    {
        _Atlas("Surfaces", 2D) = "white" {}
        _Prints("Lithographs", 2D) = "white" {}
        _Books("Books", 2D) = "white" {}
        [HideInInspector] _ZWrite("ZWrite", Float) = 1
        [HideInInspector] _SrcBlend("Source", Float) = 1
        [HideInInspector] _DstBlend("Destination", Float) = 0
        [HideInInspector] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "ParisForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            ZWrite [_ZWrite]
            Blend [_SrcBlend] [_DstBlend]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Atlas); SAMPLER(sampler_Atlas);
            TEXTURE2D(_Prints); SAMPLER(sampler_Prints);
            TEXTURE2D(_Books); SAMPLER(sampler_Books);
            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half4 surface : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 color : COLOR;
                float2 uv : TEXCOORD2;
                half4 surface : TEXCOORD3;
                half4 fogLight : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normalOS);
                output.color = half4(pow(input.color.rgb, 2.2), input.color.a);
                output.uv = input.uv;
                output.surface = input.surface;
                output.fogLight = half4(ComputeFogFactor(output.positionCS.z), VertexLighting(output.world, output.normal));
                return output;
            }
            half4 Frag(Varyings v, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);
                InputData data = (InputData)0;
                data.positionWS = v.world;
                data.normalWS = NormalizeNormalPerPixel(v.normal) * IS_FRONT_VFACE(face, 1.0, -1.0);
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(v.world);
                data.shadowCoord = TransformWorldToShadowCoord(v.world);
                data.bakedGI = SampleSH(data.normalWS);
                data.vertexLighting = v.fogLight.yzw;
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(v.positionCS);
                data.shadowMask = 1;
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = v.color.rgb;
                surface.alpha = v.color.a;
                surface.metallic = v.surface.x;
                surface.smoothness = v.surface.y;
                surface.occlusion = 1;
                surface.normalTS = half3(0,0,1);
                int tile = (int)round(v.surface.z * 255);
                if (tile > 0 && tile < 12)
                {
                    float2 cell = float2(tile % 4, tile / 4);
                    float2 uv = (cell + (frac(v.uv) * 1016 + 4) / 1024) * 0.25;
                    half3 scan = SAMPLE_TEXTURE2D_GRAD(_Atlas, sampler_Atlas, uv, ddx(v.uv)*0.248, ddy(v.uv)*0.248).rgb;
                    surface.albedo = lerp(surface.albedo, scan, v.surface.w);
                }
                if (tile == 12) surface.albedo = SAMPLE_TEXTURE2D(_Prints,sampler_Prints,v.uv).rgb;
                if (tile == 13) surface.albedo = SAMPLE_TEXTURE2D(_Books,sampler_Books,v.uv).rgb;
                if (tile >= 14) surface.emission = v.color.rgb * (tile == 14 ? 6 : tile == 15 ? 11 : 0.65);
                half4 color = UniversalFragmentPBR(data,surface);
                color.rgb = MixFog(color.rgb,v.fogLight.x);
                return half4(color.rgb, surface.alpha);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
