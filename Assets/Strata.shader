Shader "Mountain/Strata"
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
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.world;
                half3 n = normalize(i.normal);
                float ripple = sin(p.x*.44 + sin(p.z*.6)) + .4*sin(p.z*1.3 + p.x*.32);
                float bed = p.y + .09*p.x + .48*ripple + .14*sin(2.4*p.y + p.z);
                float folds = sin(bed*1.35 + .7*sin(bed*2.7)) + .44*sin(1.7*p.x + p.z + 4*bed);
                half layer = smoothstep(-.6,.7,folds);
                half3 stone = lerp(half3(.24,.176,.162),half3(.315,.237,.20),layer);
                stone += half3(.15,.128,.10)*smoothstep(12,28,bed);
                stone *= .94 + .09*sin(.47*p.x + .31*p.z + .7*ripple);
                half turf = smoothstep(.77,.92,n.y + .07*ripple) * (1-smoothstep(6,14,bed));
                half3 color = lerp(stone,half3(.18,.37,.075) * (1+.16*ripple),turf);
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half3 ambient = lerp(half3(.19,.16,.18),half3(.49,.57,.72),n.y*.5+.5);
                half3 lit = color * (ambient + sun.color * saturate(dot(n,sun.direction)) * sun.shadowAttenuation);
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
