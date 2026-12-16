Shader "Mountain/Summer Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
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
                if (d.y<.035) return half4(sky,1);

                // Trace a shallow cloud bank from its shaded base to the sunlit crown.
                // Keep the layer above the summit even when climbing in a skiff.
                float2 slope=d.xz/max(.09,d.y);
                float2 drift=float2(.012,.0024)*_Time.y;
                float2 uv=(_WorldSpaceCameraPos.xz+slope*max(80,760-_WorldSpaceCameraPos.y))*.0031-drift;
                float veil=Noise(uv*float2(.45,3.8)-drift*.7);
                sky=lerp(sky,lerp(float3(.91,.95,1),float3(.11,.17,.27),night),
                    .19*smoothstep(.55,.88,veil)*smoothstep(.1,.6,d.y));
                float3 baseTone=lerp(float3(.51,.66,.85),float3(.44,.33,.51),dusk);
                float3 sunTone=lerp(float3(1,.976,.91),float3(1,.66,.44),dusk);
                float3 vapor=0;
                float transmission=1;
                float horizon=smoothstep(.035,.25,d.y);
                [unroll] for(int layer=0;layer<5;layer++)
                {
                    float h=layer*.25;
                    float2 p=uv+slope*(.32*h);
                    float broad=Noise(p);
                    float field=.68*broad+.23*Noise(p*2.35+h*.28)+.09*Noise(p*5.7-h*.41);
                    float threshold=.518+.24*(h-.43)*(h-.43);
                    float opacity=.74*smoothstep(threshold,threshold+.11,field);
                    float lightSide=broad-Noise(p+.16*_MainLightPosition.xz);
                    float light=saturate(.16+.88*h+lightSide*2.65);
                    float rim=saturate(1-abs(field-threshold)*10)*glow*glow;
                    float3 tint=lerp(baseTone,sunTone,light)+.22*sunTone*rim;
                    vapor+=transmission*opacity*tint;
                    transmission*=1-opacity;
                }
                vapor*=lerp(float3(1,1,1),float3(.067,.093,.173),night);
                return half4(lerp(sky,vapor+transmission*sky,horizon),1);
            }
            ENDHLSL
        }
    }
}
