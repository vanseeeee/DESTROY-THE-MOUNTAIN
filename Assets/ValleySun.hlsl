#ifndef DTM_VALLEY_SUN
#define DTM_VALLEY_SUN
// Low frequency coverage shared by the valley, trees and mountain slopes.
half SunBreaks(float3 p)
{
    float2 q = p.xz + p.y*float2(-.63,.90) - float2(1.7,.34)*_Time.y;
    float bank = sin(q.x*.026 + sin(q.y*.032)) + .66*cos(q.y*.053-q.x*.017);
    return 1-.27*smoothstep(.22,1.26,bank);
}
#endif
