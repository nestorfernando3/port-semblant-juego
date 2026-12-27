#ifndef PORTSEMBLANT_TINTA
#define PORTSEMBLANT_TINTA

float Azar(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float Ruido(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(
        lerp(lerp(Azar(i), Azar(i + float3(1,0,0)), f.x), lerp(Azar(i + float3(0,1,0)), Azar(i + float3(1,1,0)), f.x), f.y),
        lerp(lerp(Azar(i + float3(0,0,1)), Azar(i + float3(1,0,1)), f.x), lerp(Azar(i + float3(0,1,1)), Azar(i + float3(1,1,1)), f.x), f.y),
        f.z);
}

float Mancha(float3 p)
{
    float v = 0.0, a = 0.5;
    for (int o = 0; o < 4; o++) { v += a * Ruido(p); p = p * 2.03 + 11.7; a *= 0.5; }
    return v / 0.9375;
}

#endif
