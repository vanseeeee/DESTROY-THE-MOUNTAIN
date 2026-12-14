#ifndef DTM_HEADLAMP
#define DTM_HEADLAMP
float _DtmHeadlamp;

// The lens is just above the eyes. Use the current view so pitch and yaw
// follow the camera without a second set of shadow maps or per-chunk lights.
half3 Headlamp(float3 world, half3 normal)
{
    if (_DtmHeadlamp < .5) return 0;
    float3 ray = TransformWorldToView(world) - float3(0,.085,0);
    float depth = -ray.z;
    if (depth <= 0 || depth >= 28) return 0;
    ray.y += .035 * depth;
    float spread = .14 + depth * .62;
    float r2 = dot(ray.xy,ray.xy) / (spread*spread);
    float cone = (1-smoothstep(.04,1,r2)) * (.56 + .44/(1+9*r2));
    float reach = (1-smoothstep(12,28,depth)) / (1+.005*depth*depth);
    half facing = saturate(dot(normal,GetWorldSpaceNormalizeViewDir(world)));
    return half3(1,.89,.73) * (1.84 * cone * reach * (.26+.74*facing));
}
#endif
