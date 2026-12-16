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
            #pragma target 3.0
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CrawlerLight.hlsl"
            #include "Headlamp.hlsl"
            #include "ValleySun.hlsl"

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
                half4 rock : TEXCOORD3;
                half2 facet : TEXCOORD4;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR, float2 facet : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.rock = color;
                o.facet = facet;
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
                float3 toEye = _WorldSpaceCameraPos-p;
                float range = length(toEye);
                half3 beam = Headlamp(p,n);
                if (i.facet.x > .5)
                {
                    float lamp = .55*(1-smoothstep(1,11,range)) + .38*beam.g;
                    float3 view = toEye / max(.01,range);
                    half facing = saturate(dot(n,view));
                    half gem = i.facet.y;
                    half rim = pow(1-facing,3);
                    half glint = pow(saturate(dot(n,normalize(view+float3(-.32,.42,.13)))),32);
                    half exposure = saturate(i.facet.x-1);
                    half3 pigment = i.rock.rgb;
                    half3 reflected = lerp(half3(.78,.86,1),pigment,.38);
                    half3 facetColor = pigment * (.22+.19*gem+.2*n.y+lamp*(.17+.77*facing));
                    facetColor *= .22+1.15*exposure*exposure;
                    facetColor += reflected * lamp * exposure * (.12*rim+glint*(.95+.42*gem)+.24*gem*pow(exposure,6));
                    // A luminous core and a narrow rim stay visible without bloom or point lights.
                    half3 glow = pigment + half3(.018,.03,.052);
                    facetColor += glow * (.16+.14*gem) * exposure * (.5+exposure+rim);
                    facetColor += reflected * (.08+.13*gem) * pow(exposure,5);
                    half edge = 1-smoothstep(.003,.065,min(i.rock.a,1-i.rock.a));
                    facetColor += reflected * edge * exposure * (.24+.36*gem) * (1-smoothstep(5,16,range));
                    facetColor += pigment * CrawlerLight(p,n) * .55;
                    return half4(MixFog(facetColor,i.fog),1);
                }
                float2 uv = p.xz + p.y * float2(.51,-.82);
                float seams = Noise(uv*.041);
                float flecks = Noise(uv*.29);
                float fine = Noise((p.xy + p.z*float2(.7,.44))*2.4);
                float level = p.y + p.x*.17 + 32*seams + 3*flecks;
                float beds = smoothstep(-.4,.45,sin(level*.26 + 2*sin(level*.076)));
                half3 stone = lerp(half3(.245,.179,.157),half3(.36,.265,.196),beds*.52 + .48*seams);
                stone = lerp(stone,half3(.226,.249,.307),smoothstep(80,360,level)*.85);
                float fault = abs(Noise(float2(p.x*.23+p.z*.17,p.y*.076) + .17*flecks + .032*fine)-.5);
                float split = 1-smoothstep(.002,.016 + fwidth(fault),fault);
                stone *= (.78 + .29*flecks + .15*fine) * (1-.32*split*(1-smoothstep(12,65,range)));
                // Broken ledges follow the broad beds. Fade narrow edges before they shimmer.
                float ledge = sin(level*1.34 + 1.8*flecks + .24*fine);
                float relief = (1-smoothstep(.04,.31,fwidth(ledge))) * (1-smoothstep(35,145,range));
                float lip = smoothstep(.72,.98,ledge) - smoothstep(.72,.98,-ledge);
                stone *= 1 + .16*lip*relief;
                float terraces = Noise(float2(p.x*.095-p.z*.073,p.y*.46)+.34*flecks);
                float weather = smoothstep(.47,.68,terraces+.13*(fine-.5));
                stone *= lerp(half3(.81,.85,.94),half3(1.13,1.065,.97),weather);
                // Broad sediment bands remain legible across the valley. The runoff
                // pattern stretches vertically and fades out on flatter shelves.
                float cliff = 1-smoothstep(.42,.83,n.y);
                float course = sin((p.y+.13*p.x-.07*p.z+8*seams)*.224);
                float chalk = smoothstep(.62,.95,course)*smoothstep(.24,.56,seams);
                float runoff = Noise(p.xz*.074+p.y*float2(.004,-.003)+.09*seams);
                float wet = cliff*(1-smoothstep(.25,.55,runoff));
                stone = lerp(stone,half3(.093,.116,.169),wet*.73);
                stone = lerp(stone,half3(.54,.399,.28),chalk*(1-wet)*.47);
                float turf = smoothstep(.67,.89,n.y+.29*(flecks-.5)) * (1-smoothstep(40,147,level));
                half3 color = lerp(stone,lerp(half3(.046,.182,.098),half3(.274,.438,.104),seams),turf);
                float snow = smoothstep(294,376,p.y + 71*(seams-.5) + 32*(flecks-.5)) * smoothstep(.24,.62,n.y);
                color = lerp(color,half3(.77,.85,.94),snow);
                // Exposed rock keeps its world-space veins as the cavity widens.
                float band = abs(sin(1.45*p.y + .32*p.x - .43*p.z + 1.7*flecks + .24*fine));
                float vein = 1-smoothstep(.02,.075 + fwidth(band),band);
                half3 slate = lerp(half3(.09,.092,.115),half3(.295,.236,.195),flecks) * (.74+.46*fine);
                // Ochre sandstone, blue shale, then amethyst-bearing basement.
                float bedHeight = p.y + 6*seams + 3*flecks;
                half3 layer = lerp(half3(.81,.72,1.22), half3(.66,.98,1.23), smoothstep(31,35,bedHeight));
                layer = lerp(layer, half3(1.35,1.04,.71), smoothstep(106,111,bedHeight));
                slate *= layer;
                slate = lerp(slate,half3(.54,.42,.29),vein*.71);
                // Folded mineral beds continue through fresh cuts and across chunk seams.
                float fold=level*.48+flecks*2.7+seams*6.2;
                float striation=abs(sin(fold));
                float lineMask=(1-smoothstep(.03,.11+fwidth(fold),striation))
                    *(1-smoothstep(.12,.72,fwidth(fold)));
                slate=lerp(slate,half3(.41,.334,.231),lineMask*.45);
                color*=1+.09*lineMask*(1-snow);
                float2 chipUV = (p.xy+p.z*float2(.37,.71))*float2(5,8);
                if (range < 18)
                {
                    float grit = .57*Noise(chipUV) + .43*Noise(p.xz*6-p.y*float2(3.2,2.1));
                    float facets = Noise(chipUV*2.7 + fine);
                    float fade = 1-smoothstep(9,18,range);
                    float detail = (grit*.51+facets*.36-.435)*fade;
                    slate *= 1 + detail;
                    color *= 1 + detail*.75*(1-snow);
                }
                color = lerp(color,slate,smoothstep(.04,.9,i.rock.a));
                // Screen derivatives of a world-space height give continuous relief across chunk borders.
                float h = (.065*terraces + .017*fine - .026*split + .013*lip*relief)
                    *(1-smoothstep(12,65,range))*(1-snow*.85);
                float3 dx=ddx(p), dy=ddy(p);
                float3 tx=cross(dy,n), ty=cross(n,dx);
                float det=dot(dx,tx);
                float3 gradient=(ddx(h)*tx + ddy(h)*ty)*sign(det)/max(1e-7,abs(det));
                n=normalize(n-gradient*min(1.0,.48/max(.001,length(gradient))));
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half3 ambient = lerp(half3(.24,.22,.28),half3(.54,.63,.79),n.y*.5+.5);
                ambient=ValleyAmbient(ambient);
                half3 daylight = ambient + sun.color * saturate(dot(n,sun.direction)) * sun.shadowAttenuation*SunBreaks(p);
                // Fresh cuts receive less skylight, especially under overhangs.
                half cavity = smoothstep(.08,.95,i.rock.a) * (1-smoothstep(.18,.88,n.y));
                half3 lit = color * (lerp(daylight,ambient*.58,cavity) + CrawlerLight(p,n) + beam);
                float haze = smoothstep(85,410,range)*(1-smoothstep(42,255,p.y));
                lit = lerp(lit,ValleyAmbient(half3(.42,.56,.73)),haze*.16*(1-saturate(i.rock.a)));
                return half4(MixFog(ValleyMist(lit,i.world),i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
