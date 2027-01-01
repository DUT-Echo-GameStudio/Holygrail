Shader "Rondine/Atelier"
{
    Properties
    {
        _MainTex ("Baked color", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _BaseColor ("Combat tint", Color) = (1,1,1,1)
        [HideInInspector] _Surface ("Surface", Float) = 0
        [HideInInspector] _SrcBlend ("Source blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination blend", Float) = 0
        [HideInInspector] _ZWrite ("Depth write", Float) = 1
        _LightAmount ("Soft modeling", Range(0,1)) = 0.3
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color;
            half4 _BaseColor;
            half _LightAmount;
            struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; centroid float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv,_MainTex);
                o.normal = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal));
                return o;
            }
            half4 frag(Varyings i, float facing : VFACE) : SV_Target
            {
                half3 n = normalize(i.normal) * (facing >= 0 ? 1.0h : -1.0h);
                half3 base = tex2D(_MainTex, i.uv).rgb * _Color.rgb;
                half d = dot(n,normalize(half3(-0.43,0.7,0.56)));
                half key = smoothstep(-0.30h,0.78h,d);
                half rim = pow(1.0h - saturate(abs(n.z)),3.5h);
                half3 value = lerp(half3(0.31,0.28,0.43),half3(1.37,1.31,1.31),key) + rim*0.28h;
                half3 light = lerp(half3(1,1,1),value,_LightAmount);
                #ifdef UNITY_COLORSPACE_GAMMA
                    light = sqrt(light);
                #endif
                return half4(base*light,1) * _BaseColor;
            }
            ENDCG
        }
    }
    Fallback Off
}
