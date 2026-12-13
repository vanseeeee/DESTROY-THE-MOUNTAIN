Shader "Mountain/Valley"
{
    Properties
    {
        _Wind ("Wind strength", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CrawlerLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Wind;
                float _Cull;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
                half3 tint : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                float phase = dot(o.world.xz, float2(.76,.48)) - _Time.y*2;
                if (_Wind > 0)
                {
                    float gust = .74 + .36*sin(dot(o.world.xz,float2(.21,-.13)) - _Time.y*1.17);
                    float bend = _Wind * color.a * color.a * gust;
                    o.world.xz += bend * float2(.42+sin(phase), .3*sin(phase*1.7));
                }
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.tint = color.rgb;
                return o;
            }

        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 indirect = lerp(half3(.24,.21,.23),half3(.48,.57,.72),n.y*.5+.5);
                half3 direct = sun.color * saturate(dot(n,sun.direction)) * sun.shadowAttenuation;
                return half4(MixFog(i.tint * (indirect + direct + CrawlerLight(i.world,n)), i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        // A depth prepass must see exactly the same blade positions as the color pass.
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            float Depth(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 Normals(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),1);
                #else
                    return half4(n,1);
                #endif
            }
            ENDHLSL
        }
    }
}
