Shader "Mountain/Hand Tools"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Varyings
            {
                float4 clip : SV_POSITION;
                half3 normal : TEXCOORD0;
                half4 paint : COLOR;
            };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                float3 view = TransformWorldToView(TransformObjectToWorld(position));
                // Reserve the near depth range while preserving perspective and self-occlusion.
                view *= .085 + _ProjectionParams.y/max(.001,-view.z);
                o.clip = mul(UNITY_MATRIX_P,float4(view,1));
                o.normal = TransformWorldToViewDir(TransformObjectToWorldNormal(normal));
                o.paint = color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n=normalize(i.normal);
                half diffuse=saturate(dot(n,half3(-.42,.78,.46)));
                half shine=pow(saturate(dot(n,half3(-.32,.56,.76))),15);
                half3 c=i.paint.rgb*(.62+.61*diffuse)+shine*i.paint.a*.55+.07*(1-abs(n.z));
                c+=i.paint.rgb*step(.9,i.paint.a)*.35;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(c);
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
