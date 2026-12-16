Shader "Mountain/Hot Flecks"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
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
                half4 tint : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(position);
                o.uv = uv * 2 - 1;
                o.tint = color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.uv;
                p.x*=1.24+.32*p.y;
                float falloff=saturate(1-dot(p,p))*(.84-.35*p.y);
                float core=falloff*falloff*falloff;
                half3 ember=lerp(i.tint.rgb,half3(1,.972,.86),saturate(core*.88));
                return half4(ember*(2+3*core),i.tint.a*falloff);
            }
            ENDHLSL
        }
    }
}
