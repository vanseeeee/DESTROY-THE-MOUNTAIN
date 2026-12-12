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
                half4 rock : TEXCOORD3;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.rock = color;
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            // World-space grain and fractures stay aligned across every chunk and new cut.
            float Grain(float2 cell)
            {
                float3 q = frac(cell.xyx * float3(.1031,.103,.0973));
                q += dot(q,q.yzx + 33.33);
                return frac((q.x + q.y)*q.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 t = frac(p);
                t = t*t*(3-2*t);
                return lerp(lerp(Grain(i), Grain(i+float2(1,0)), t.x),
                            lerp(Grain(i+float2(0,1)), Grain(i+1), t.x), t.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.world;
                half3 n = normalize(i.normal);
                float2 uv = p.xz + p.y * float2(.51,-.82);
                float seams = Noise(uv*.041);
                float flecks = Noise(uv*.29);
                float fine = Noise((p.xy + p.z*float2(.7,.44))*2.4);
                float level = p.y + p.x*.17 + 32*seams + 3*flecks;
                float beds = smoothstep(-.4,.45,sin(level*.26 + 2*sin(level*.076)));
                half3 stone = lerp(half3(.215,.169,.153),half3(.31,.235,.19),beds*.52 + .48*seams);
                stone = lerp(stone,half3(.205,.215,.255),smoothstep(80,360,level)*.85);
                float fault = abs(Noise(float2(p.x*.23+p.z*.17,p.y*.076) + .17*flecks + .032*fine)-.5);
                float split = 1-smoothstep(.002,.016 + fwidth(fault),fault);
                stone *= (.78 + .29*flecks + .15*fine) * (1-.32*split*(1-smoothstep(12,65,distance(_WorldSpaceCameraPos,p))));
                float turf = smoothstep(.67,.89,n.y+.29*(flecks-.5)) * (1-smoothstep(40,147,level));
                half3 color = lerp(stone,lerp(half3(.095,.185,.05),half3(.27,.365,.086),seams),turf);
                float snow = smoothstep(328,405,p.y + 71*(seams-.5) + 32*(flecks-.5)) * smoothstep(.24,.62,n.y);
                color = lerp(color,half3(.77,.85,.94),snow);
                // Exposed rock keeps its world-space veins as the cavity widens.
                float band = abs(sin(1.45*p.y + .32*p.x - .43*p.z + 1.7*flecks + .24*fine));
                float vein = 1-smoothstep(.02,.075 + fwidth(band),band);
                half3 slate = lerp(half3(.09,.092,.115),half3(.295,.236,.195),flecks) * (.74+.46*fine);
                slate = lerp(slate,half3(.54,.42,.29),vein*.71);
                half3 mineral = i.rock.rgb;
                half ore = 1-smoothstep(.33,.86,min(mineral.r,min(mineral.g,mineral.b)));
                float3 toEye = _WorldSpaceCameraPos-p;
                float range = length(toEye);
                float lamp = 1-smoothstep(1,11,range);
                float2 chipUV = (p.xy+p.z*float2(.37,.71))*float2(5,8);
                float chips = 0;
                if (range < 18)
                {
                    float grit = Noise(chipUV);
                    float facets = Noise(chipUV*2.7 + fine);
                    float fade = 1-smoothstep(9,18,range);
                    chips = smoothstep(.47,.57,grit*.65+facets*.35)*fade;
                    slate *= 1 + (grit*.51+facets*.36-.435)*fade;
                    ore = smoothstep(.29,.79,ore+(grit-.5)*.49);
                }
                slate = lerp(slate,mineral,ore*saturate(.18+.64*chips+.33*vein));
                color = lerp(color,slate,smoothstep(.04,.9,i.rock.a));
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half3 ambient = lerp(half3(.19,.16,.18),half3(.49,.57,.72),n.y*.5+.5);
                half3 lit = color * (ambient + sun.color * saturate(dot(n,sun.direction)) * sun.shadowAttenuation);
                half incidence = saturate(dot(n,toEye/max(.01,range)));
                lit += color * half3(.88,.81,.70) * lamp * (.22+.78*incidence) * i.rock.a;
                lit += mineral * ore * chips * lamp * .17 * i.rock.a;
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
