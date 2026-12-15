Shader "Mountain/Summer Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _DTMAtmosphere;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(position);
                o.direction = position;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.103,.0973));
                q += dot(q,q.yzx + 33.33);
                return frac((q.x + q.y)*q.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 t = frac(p);
                t = t*t*(3-2*t);
                return lerp(lerp(Hash(i), Hash(i+float2(1,0)), t.x),
                            lerp(Hash(i+float2(0,1)), Hash(i+1), t.x), t.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float dusk=_DTMAtmosphere.x, night=_DTMAtmosphere.y;
                float3 zenith=lerp(float3(.077,.363,.765),float3(.19,.178,.46),dusk);
                zenith=lerp(zenith,float3(.008,.015,.065),night);
                float3 sky=lerp(unity_FogColor.rgb,zenith,smoothstep(-.1,.78,d.y));
                float glow = saturate(dot(d,_MainLightPosition.xyz));
                float3 disc=lerp(float3(1,.82,.53),float3(.75,.87,1),night);
                sky+=disc*((.44-.32*night)*pow(glow,20)+(2-night)*smoothstep(.9985,.999,glow));
                sky+=dusk*float3(.53,.135,.026)*pow(glow,6);
                if (night>.01 && d.y>.035)
                {
                    float2 stars=d.xz/(1+d.y)*290;
                    float seed=Hash(floor(stars));
                    float starLight=1-smoothstep(.026,.22,length(frac(stars)-.5));
                    sky+=night*starLight*smoothstep(.981,1,seed)*smoothstep(.035,.29,d.y)*.86;
                }
                float haze=pow(1-saturate(d.y*2.9),4);
                sky=lerp(sky,unity_FogColor.rgb+float3(.12,.054,.013)*glow,haze*.72);
                float2 uv = d.xz * 2.4 / max(.09,d.y) + float2(_Time.y*.017,0);
                float wisps = Noise(uv*float2(.45,3.8) - _Time.y*.009);
                sky = lerp(sky,lerp(float3(.91,.95,1),float3(.11,.17,.27),night),.26*smoothstep(.55,.88,wisps)*smoothstep(.1,.6,d.y));
                uv+=.21*float2(Noise(uv*1.7),Noise(uv*1.8+7.3));
                float mass = Noise(uv);
                float field = mass*.64 + Noise(uv*2.3)*.26 + Noise(uv*5.2)*.10;
                float cloud = smoothstep(.54,.6,field) * smoothstep(.04,.31,d.y);
                float3 vapor = lerp(float3(.57,.708,.89), float3(1,.965,.865), smoothstep(.58,.71,field));
                float sunward = Noise(uv + .21*_MainLightPosition.xz);
                float silver = saturate((mass-sunward)*4) * (1-smoothstep(.58,.73,field));
                vapor += float3(1,.82,.59)*silver*.36;
                vapor=lerp(vapor,vapor*float3(1,.56,.47)+float3(.085,0,.065),dusk);
                vapor=lerp(vapor,vapor*float3(.067,.093,.173),night);
                return half4(lerp(sky,vapor,cloud),1);
            }
            ENDHLSL
        }
    }
}
