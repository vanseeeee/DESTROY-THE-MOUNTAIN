Shader "Mountain/Valley"
{
    Properties
    {
        [HideInInspector] _Jacket ("Jacket", Vector) = (0,0,0,0)
        [HideInInspector] _Helmet ("Helmet", Vector) = (0,0,0,0)
        _Metal ("Polished cutter", Float) = 0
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
            #include "Headlamp.hlsl"
            #include "ValleySun.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Metal;
                float _Wind;
                float4 _Jacket, _Helmet;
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
                    gust += .19*sin(dot(o.world.xz,float2(.46,.29)) - _Time.y*2.33);
                    float bend = _Wind * color.a * color.a * gust;
                    o.world.y -= bend*bend*1.6;
                    o.world.xz += bend * float2(.42+sin(phase), .3*sin(phase*1.7));
                }
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.tint = color.rgb;
                if (_Jacket.w>0)
                {
                    float mask=round(color.a*255);
                    if (mask==61) o.tint=_Jacket.rgb;
                    if (mask==62) o.tint=_Helmet.rgb;
                    if (mask==255) o.tint*=1.65;
                }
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
                half3 indirect = lerp(half3(.30,.28,.35),half3(.55,.64,.78),n.y*.5+.5);
                half3 direct = sun.color * saturate(dot(n,sun.direction)) * sun.shadowAttenuation*SunBreaks(i.world);
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                half grazing=pow(saturate(1-abs(dot(eye,n))),3);
                half leaf=saturate((i.tint.g-i.tint.r)*6);
                indirect+=leaf*grazing*half3(.16,.18,.08);
                if (_Wind>0) indirect+=half3(.42,.29,.12)*pow(saturate(dot(-eye,sun.direction)),4);
                indirect=ValleyAmbient(indirect);
                half3 albedo = i.tint * lerp(half3(1,1,1),half3(1.09,1.14,1.04),leaf);
                half3 lit=albedo * (indirect + direct + CrawlerLight(i.world,n) + Headlamp(i.world,n));
                if (_Metal>0)
                {
                    half shine=saturate(dot(n,normalize(sun.direction+eye)));
                    half sky=smoothstep(-.15,.42,reflect(-eye,n).y);
                    lit+=half3(.10,.15,.21)*(sky*.55+grazing);
                    lit+=sun.color*sun.shadowAttenuation*(.23*pow(shine,18)+.64*pow(shine,96));
                }
                return half4(MixFog(ValleyMist(lit,i.world),i.fog), 1);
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
