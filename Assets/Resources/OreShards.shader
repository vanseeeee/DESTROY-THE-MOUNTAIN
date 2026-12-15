Shader "Mountain/Ore Shards"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "../ValleySun.hlsl"
            struct Varyings
            {
                float4 clip : SV_POSITION;
                half3 normal : TEXCOORD0;
                half3 tint : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(position);
                o.normal = TransformWorldToViewDir(TransformObjectToWorldNormal(normal));
                o.tint = color.rgb;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half light = saturate(dot(n, half3(-.31,.45,.83)));
                half rim=pow(saturate(1-abs(n.z)),4);
                half3 diffuse=ValleyAmbient(i.tint*(.36+.63*light));
                half3 fleck=i.tint*(.12+.32*rim)+half3(1,.87,.69)*.42*pow(light,24);
                return half4(diffuse+fleck,1);
            }
            ENDHLSL
        }
    }
}
