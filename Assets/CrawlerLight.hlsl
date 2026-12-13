#ifndef DTM_CRAWLER_LIGHT
#define DTM_CRAWLER_LIGHT
// One local driver. Both beams follow the chassis even while looking sideways.
float4 _DtmCrawlerForward;
half3 CrawlerLight(float3 world, half3 normal)
{
    if (_DtmCrawlerForward.w < .5) return 0;
    float3 offset = world - _WorldSpaceCameraPos;
    float3 axis = _DtmCrawlerForward.xyz;
    float ahead = dot(offset,axis);
    if (ahead <= 2 || ahead >= 31) return 0;
    float side = abs(dot(offset,float3(axis.z,0,-axis.x)));
    float2 beam = float2(side-1.26-.08*ahead, offset.y+1.16+.085*ahead);
    float radius = .6 + .51*(ahead-2);
    float spread = 1-smoothstep(.04,1,dot(beam,beam)/(radius*radius));
    float strength = smoothstep(2,3,ahead)*(1-smoothstep(8,31,ahead));
    return half3(1,.87,.61) * (1.65*spread*strength*(.45+.55*saturate(dot(normal,-axis))));
}
#endif
