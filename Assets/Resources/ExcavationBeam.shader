Shader "Mountain/Excavation Beam"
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
            struct V { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; half3 tint:COLOR; };
            V Vert(float3 position:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                V o;
                o.clip=TransformObjectToHClip(position);
                o.uv=uv;
                o.tint=color.rgb;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float d=abs(i.uv.y*2-1);
                float ripple=.87+.13*sin(i.uv.x*73-_Time.y*34);
                return half4(i.tint*1.8+2*(1-smoothstep(0,.19,d)),(1-d)*(1-d)*ripple);
            }
            ENDHLSL
        }
    }
}
