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
                float falloff = saturate(1 - dot(i.uv,i.uv));
                return half4(.56,.405,.28,i.opacity * falloff * falloff);
            }
            ENDHLSL
        }
    }
}
