Shader "Mountain/Hand Tools"
{
    Properties
    {
        _Jacket ("Jacket", Vector) = (.14,.36,.51,1)
        _Helmet ("Helmet", Vector) = (1,.57,.17,1)
    }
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
            CBUFFER_START(UnityPerMaterial)
                float4 _Jacket, _Helmet;
            CBUFFER_END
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
                float mask=round(color.a*255);
                if (mask==61) o.paint.rgb=_Jacket.rgb;
                if (mask==62) o.paint.rgb=_Helmet.rgb;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n=normalize(i.normal);
                half diffuse=saturate(dot(n,half3(-.42,.78,.46)));
                half shine=pow(saturate(dot(n,half3(-.32,.56,.76))),15);
                half3 c=i.paint.rgb*(.62+.61*diffuse)+shine*i.paint.a*.55+.07*(1-abs(n.z));
                half metal=smoothstep(.35,.6,i.paint.a);
                half band=pow(saturate(1-abs(n.y-.32)),9);
                c+=metal*(band*half3(.09,.125,.17)+pow(saturate(dot(n,half3(.72,.45,.52))),32)*half3(.38,.24,.1));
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
