Shader "Mountain/Cascade"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ValleySun.hlsl"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 flow : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(float3 position : POSITION, float4 color : COLOR)
            {
                Varyings o;
                o.world=TransformObjectToWorld(position);
                o.clip=TransformWorldToHClip(o.world);
                o.flow=color.rgb;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }

            float Ripple(float2 p)
            {
                float2 i=floor(p);
                float2 f=frac(p);
                f=f*f*(3-2*f);
                float4 v=frac(dot(i,float2(.1031,.317)) + float4(0,.1031,.317,.4201));
                v=frac(v*(v+19.19)*(v+3.31));
                return lerp(lerp(v.x,v.y,f.x),lerp(v.z,v.w,f.x),f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float time=_Time.y;
                float3 p=i.world;
                float3 eye=normalize(_WorldSpaceCameraPos-p);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p));
                float depth=i.flow.x;
                half3 water;
                if (i.flow.y>.5)
                {
                    float u=i.flow.z;
                    float speed=time*2.7;
                    float streaks=Ripple(float2(u*15,p.y*.19+speed))+
                        .45*Ripple(float2(u*17,p.y*.91+speed*3.7));
                    float white=saturate(.12+.55*streaks+.25*smoothstep(.28,.92,depth));
                    white=saturate(white+.48*(1-smoothstep(0,.085,depth)));
                    water=lerp(half3(.107,.479,.637),half3(.90,.99,1),white);
                }
                else
                {
                    float2 uv=p.xz;
                    float w=Ripple(uv*float2(.92,1.3)+time*float2(.42,.15))
                        +.3*Ripple(uv*3+time*float2(-.37,.52));
                    float d=length((uv-float2(54,-480))*float2(1,.56));
                    float fresnel=pow(1-saturate(eye.y),4);
                    water=lerp(half3(.11,.65,.56),half3(.032,.30,.38),depth);
                    water=water*(.67+.55*w)+half3(.18,.27,.39)*fresnel;
                    float wave=sin(d*5-time*4+w*2);
                    float rings=smoothstep(.83,1,wave)*(1-smoothstep(1,7,d));
                    float foam=1-smoothstep(1,2.3,d+.55*w);
                    foam+=.67*(1-smoothstep(.02,.18,depth))+.22*smoothstep(.82,.93,w)+.36*rings;
                    water=lerp(water,half3(.80,.976,.97),saturate(foam));
                    float3 normal=normalize(float3(.14*(w-.61),1,.09*sin(uv.y*4+time)));
                    water+=sun.color*sun.shadowAttenuation*.47*pow(saturate(dot(normal,normalize(eye+sun.direction))),96);
                }
                half3 ambient=ValleyAmbient(half3(.70,.77,.84));
                water*=ambient+sun.color*(.18*sun.shadowAttenuation*SunBreaks(p));
                return half4(MixFog(water,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 DepthVert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            float DepthFrag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
