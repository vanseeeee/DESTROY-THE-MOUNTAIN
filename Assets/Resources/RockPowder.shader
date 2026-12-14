Shader "Mountain/Rock Powder"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half opacity : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(position);
                o.uv = uv * 2 - 1;
                o.opacity = color.a;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.uv;
                float2 curl=sin(p.yx*6.3+_Time.y*1.4)+.43*sin(p*13.7-_Time.y);
                float2 q=p+.084*curl;
                float falloff=saturate(1-dot(q,q))*(1-smoothstep(.72,1,length(p)));
                float depth=sqrt(falloff);
                half3 tint=lerp(half3(.24,.17,.145),half3(.91,.725,.46),
                    saturate(.34+.39*depth+.29*q.y+.13*curl.x));
                return half4(tint,i.opacity * falloff * (.52+.48*depth));
            }
            ENDHLSL
        }
    }
}
