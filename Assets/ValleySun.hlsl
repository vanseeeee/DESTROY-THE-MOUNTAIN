#ifndef DTM_VALLEY_SUN
#define DTM_VALLEY_SUN
// Zero is the original summer daylight, including older scenes.
float4 _DTMAtmosphere;
half3 ValleyAmbient(half3 light)
{
    half3 warm=lerp(light,light*half3(1,.79,.78),_DTMAtmosphere.x);
    return lerp(warm,light*half3(.20,.29,.49),_DTMAtmosphere.y);
}
// Low frequency coverage shared by the valley, trees and mountain slopes.
half SunBreaks(float3 p)
{
    float2 q = p.xz + p.y*_MainLightPosition.xz/max(.33,_MainLightPosition.y) - float2(1.7,.34)*_Time.y;
    float bank = sin(q.x*.026 + sin(q.y*.032)) + .66*cos(q.y*.053-q.x*.017);
    return 1-.18*smoothstep(.22,1.26,bank);
}
#endif
