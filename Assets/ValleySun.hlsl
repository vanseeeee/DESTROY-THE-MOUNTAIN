#ifndef DTM_VALLEY_SUN
#define DTM_VALLEY_SUN
// Zero is the original summer daylight, including older scenes.
float4 _DTMAtmosphere;
half3 ValleyAmbient(half3 light)
{
    half3 warm=lerp(light,light*half3(1,.79,.78),_DTMAtmosphere.x);
    return lerp(warm,light*half3(.20,.29,.49),_DTMAtmosphere.y);
}
// Thin mist in the valley floor. Leave nearby rock and tunnel walls clear.
half3 ValleyMist(half3 lit,float3 world)
{
    float3 ray=world-_WorldSpaceCameraPos;
    float low=1-smoothstep(8,132,world.y);
    float distanceFade=smoothstep(48,330,length(ray));
    float pool=.73+.21*sin(world.x*.025+world.z*.016-_Time.y*.09);
    float strength=.19+.12*_DTMAtmosphere.x;
    return lerp(lit,unity_FogColor.rgb,low*distanceFade*pool*strength);
}
// Low frequency coverage shared by the valley, trees and mountain slopes.
half SunBreaks(float3 p)
{
    float2 q = p.xz + p.y*_MainLightPosition.xz/max(.33,_MainLightPosition.y) - float2(1.7,.34)*_Time.y;
    float bank = sin(q.x*.026 + sin(q.y*.032)) + .66*cos(q.y*.053-q.x*.017);
    return 1-.18*smoothstep(.22,1.26,bank);
}
#endif
