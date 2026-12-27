#ifndef PORTSEMBLANT_ZONAS
#define PORTSEMBLANT_ZONAS

#include "Pintura.hlsl"

// Zonas donde un signo rehecho devolvió el color. Las escribe ZonaDeColor.
#define PS_MAX_ZONAS 8
float  _PSZonas;
float4 _PSZona[PS_MAX_ZONAS];          // xyz origen, w alcance actual (m)
float4 _PSZonaEstado[PS_MAX_ZONAS];    // x humedad (1 recién pintado, 0 seco), y técnica (0..4), z avance
float4 _PSPaleta[PS_MAX_ZONAS * 4];    // cuatro pigmentos por zona, en lineal

// Banco de zonas ya secas fundidas fuera de las 8 plazas activas.
float  _PSZonasSecas;
float  _PSTieneTintaCorrida;
float4 _PSTintaCorridaRect;            // xy minXZ, zw maxXZ de zonas con tinta corrida
float  _PSTieneOtrasTecnicas;
float4 _PSMapaRect;                    // xy origen XZ, zw inverso del tamaño XZ
float4 _PSMapaTam;                     // x ancho, y alto, z desborde (>8 en una celda), w 1/lado
float4 _PSDatosTam;                    // x 5 campos, y 1/capacidad, z capacidad
TEXTURE2D(_PSMapaSeco);
TEXTURE2D(_PSDatosSecos);
SAMPLER(sampler_PSDatosSecos);

// Textura de pinceladas anchas al óleo: RG pendiente del relieve, B cresta, A tono casi plano por pincelada.
TEXTURE2D(_PSOleo);
SAMPLER(sampler_PSOleo);

struct Frente
{
    int zona;         // -1 ninguna; 0..7 activa; >= 8 seca fundida (índice = zona - 8)
    float dentro;     // metros recorridos desde el borde; negativo si aún no llega
    float humedad;
    int tecnica;      // 0 acuarela, 1 tinta corrida, 2 acrílico, 3 acrílico denso, 4 óleo
    float chorro;     // escurrido vertical, reutilizado en tinta corrida
    int zona2;        // segunda zona más cercana, para mezcla húmeda del óleo en bordes compartidos
    float dentro2;
};

float4 LeerDatoSeco(int idx, int campo)
{
    float2 uv = float2((float(campo) + 0.5) * 0.2, (float(idx) + 0.5) * _PSDatosTam.y);
    return SAMPLE_TEXTURE2D_LOD(_PSDatosSecos, sampler_PSDatosSecos, uv, 0);
}

int4 LeerCeldaSeca(int cx2, int cz)
{
    float2 uv = float2((float(cx2) + 0.5) * (_PSMapaTam.w * 0.5), (float(cz) + 0.5) * _PSMapaTam.w);
    return (int4)round(SAMPLE_TEXTURE2D_LOD(_PSMapaSeco, sampler_PSDatosSecos, uv, 0) * 255.0);
}

float3 ColorPaleta(int idZona, int pigmento)
{
    if (idZona < PS_MAX_ZONAS) return _PSPaleta[idZona * 4 + pigmento].rgb;
    return LeerDatoSeco(idZona - PS_MAX_ZONAS, 1 + pigmento).rgb;
}

// Proyección plana anclada al mundo para trazos de pincel plano (acrílico) sin costura en muros curvos.
float2 CoordenadasPincelPlano(float3 ws, float3 n)
{
    if (abs(n.y) > 0.65)
        return float2(ws.x * 0.86 + ws.z * 0.51, -ws.x * 0.51 + ws.z * 0.86);
    float2 tang = normalize(float2(-n.z, n.x) + float2(1e-5, 0.0));
    float h = dot(ws.xz, tang);
    return float2(ws.y * 0.96 + h * 0.28, h * 0.96 - ws.y * 0.28);
}

// Borde de pincel plano: franjas rectas escalonadas en dos pasadas cruzadas con cerdas en el remate.
float BordePincelPlano(float3 ws, float3 n, float3 origen, float cerda, bool denso)
{
    float2 uv = CoordenadasPincelPlano(ws, n);
    float ancho = denso ? 0.46 : 0.34;
    float semilla = origen.x * 0.37 + origen.z * 0.71;

    float u1 = uv.x / ancho;
    float i1 = floor(u1), s1 = smoothstep(0.88, 1.0, frac(u1));
    float p1 = lerp(Azar1(float3(i1, semilla, 3.1)), Azar1(float3(i1 + 1.0, semilla, 3.1)), s1) - 0.5;
    float paso1 = p1 * (denso ? 1.40 : 1.15);

    float u2 = (uv.x * 0.83 + uv.y * 0.56) / (ancho * 1.28);
    float i2 = floor(u2), s2 = smoothstep(0.88, 1.0, frac(u2));
    float p2 = lerp(Azar1(float3(i2, semilla + 5.7, 9.3)), Azar1(float3(i2 + 1.0, semilla + 5.7, 9.3)), s2) - 0.5;
    float paso2 = p2 * (denso ? 1.28 : 1.05);

    return max(paso1, paso2) + cerda * (denso ? 0.32 : 0.48);
}

void AcumularZona(int idZona, float4 z, int tec, float humedad, float3 ws, float3 n,
                  float deforma, float chorro, float4 a, float4 b, inout Frente f)
{
    if (z.w <= 0.0) return;
    float d;
    if (tec == 0)
    {
        // Acuarela del mundo 1: cálculo intacto al píxel.
        d = z.w - distance(ws, z.xyz) + deforma * saturate(z.w * 0.6);
        d += chorro * 0.9 * saturate((z.y - ws.y) * 0.8);
    }
    else if (tec == 1)
    {
        d = z.w - distance(ws, z.xyz) + deforma * 1.12 * saturate(z.w * 0.6);
        d += chorro * 1.45 * saturate((z.y - ws.y) * 0.85);
    }
    else if (tec == 2 || tec == 3)
    {
        float bp = BordePincelPlano(ws, n, z.xyz, b.g, tec == 3);
        d = z.w - distance(ws, z.xyz) + bp * saturate(z.w * 0.55);
    }
    else
    {
        // Óleo: borde de pinceladas anchas sin serrucho fino ni escurrido de agua.
        float deformaOleo = a.g * 1.55 + a.r * 0.90;
        d = z.w - distance(ws, z.xyz) + deformaOleo * saturate(z.w * 0.6);
    }

    if (d > f.dentro)
    {
        f.zona2 = f.zona; f.dentro2 = f.dentro;
        f.dentro = d; f.zona = idZona; f.humedad = humedad; f.tecnica = tec;
    }
    else if (d > f.dentro2)
    {
        f.zona2 = idZona; f.dentro2 = d;
    }
}

void ProbarIndiceSeco(int codigo, float3 ws, inout float cerca)
{
    if (codigo <= 0) return;
    float4 z = LeerDatoSeco(codigo - 1, 0);
    cerca = max(cerca, z.w - distance(ws, z.xyz));
}

void EvaluarIndiceSeco(int codigo, float3 ws, float3 n, float deforma, float chorro, float4 a, float4 b, inout Frente f)
{
    if (codigo <= 0) return;
    int idx = codigo - 1;
    float4 z = LeerDatoSeco(idx, 0);
    // Descarta rápido zonas cuya esfera está lejos antes de leer el campo de técnica.
    if (z.w - distance(ws, z.xyz) < -3.6) return;
    int tec = (int)round(LeerDatoSeco(idx, 1).a);
    AcumularZona(PS_MAX_ZONAS + idx, z, tec, 0.0, ws, n, deforma, chorro, a, b, f);
}

// El borde depende solo de la posición en el mundo: todas las superficies y pasadas ven la misma mancha.
Frente BuscarFrente(float3 ws, float3 n, float3 dx, float3 dy)
{
    Frente f;
    f.zona = -1; f.dentro = -100.0; f.humedad = 0.0; f.tecnica = 0; f.chorro = 0.0;
    f.zona2 = -1; f.dentro2 = -100.0;

    int total = (int)_PSZonas;
    int totalSecas = (int)_PSZonasSecas;
    if (total <= 0 && totalSecas <= 0) return f;

    float cerca = -100.0;
    for (int i = 0; i < total; i++) cerca = max(cerca, _PSZona[i].w - distance(ws, _PSZona[i].xyz));

    bool enMapaSeco = false;
    bool desbordeSeco = _PSMapaTam.z >= 0.5;
    int4 c0 = int4(0, 0, 0, 0), c1 = int4(0, 0, 0, 0);
    float4 zSeca0 = 0;
    if (totalSecas > 0)
    {
        float2 uvMapa = (ws.xz - _PSMapaRect.xy) * _PSMapaRect.zw;
        enMapaSeco = uvMapa.x >= 0.0 && uvMapa.x < 1.0 && uvMapa.y >= 0.0 && uvMapa.y < 1.0;
        if (enMapaSeco)
        {
            if (!desbordeSeco)
            {
                int ix = clamp((int)floor(uvMapa.x * _PSMapaTam.x), 0, (int)_PSMapaTam.x - 1);
                int iz = clamp((int)floor(uvMapa.y * _PSMapaTam.y), 0, (int)_PSMapaTam.y - 1);
                c0 = LeerCeldaSeca(ix * 2, iz);
                if (c0.x > 0)
                {
                    zSeca0 = LeerDatoSeco(c0.x - 1, 0);
                    cerca = max(cerca, zSeca0.w - distance(ws, zSeca0.xyz));
                    if (c0.y > 0)
                    {
                        ProbarIndiceSeco(c0.y, ws, cerca);
                        ProbarIndiceSeco(c0.z, ws, cerca);
                        ProbarIndiceSeco(c0.w, ws, cerca);
                        if (c0.w > 0)
                        {
                            c1 = LeerCeldaSeca(ix * 2 + 1, iz);
                            ProbarIndiceSeco(c1.x, ws, cerca);
                            ProbarIndiceSeco(c1.y, ws, cerca);
                            ProbarIndiceSeco(c1.z, ws, cerca);
                            ProbarIndiceSeco(c1.w, ws, cerca);
                        }
                    }
                }
            }
            else
            {
                for (int s = 0; s < totalSecas; s++)
                {
                    float4 zs = LeerDatoSeco(s, 0);
                    cerca = max(cerca, zs.w - distance(ws, zs.xyz));
                }
            }
        }
    }

    float umbralCerca = _PSTieneOtrasTecnicas > 0.5 ? -3.6 : -3.0;
    if (cerca < umbralCerca) return f;

    float3 w = PesosTriplanares(n);
    float4 a = Triplanar(ws, w, 0.12, dx, dy) - 0.5;
    float4 b = Triplanar(ws, w, 0.55, dx, dy) - 0.5;
    float deforma = a.r * 3.0 + b.r * 0.8 + b.a * 0.3;

    // En lo vertical el agua escurre: hilos que bajan antes que el resto.
    float2 hilo = float2((ws.x + ws.z) * 0.42, ws.y * 0.015);
    float2 hx = float2((dx.x + dx.z) * 0.42, dx.y * 0.015), hy = float2((dy.x + dy.z) * 0.42, dy.y * 0.015);
    float chorro = smoothstep(0.55, 0.78, SAMPLE_TEXTURE2D_GRAD(_PSPigmento, sampler_PSPigmento, hilo, hx, hy).a) * (1.0 - abs(n.y));
    f.chorro = chorro;

    for (int k = 0; k < total; k++)
        AcumularZona(k, _PSZona[k], (int)round(_PSZonaEstado[k].y), _PSZonaEstado[k].x, ws, n, deforma, chorro, a, b, f);

    if (enMapaSeco)
    {
        if (!desbordeSeco)
        {
            if (c0.x > 0)
            {
                if (zSeca0.w - distance(ws, zSeca0.xyz) >= umbralCerca)
                {
                    int idx0 = c0.x - 1;
                    int tec0 = _PSTieneOtrasTecnicas > 0.5 ? (int)round(LeerDatoSeco(idx0, 1).a) : 0;
                    AcumularZona(PS_MAX_ZONAS + idx0, zSeca0, tec0, 0.0, ws, n, deforma, chorro, a, b, f);
                }
                if (c0.y > 0)
                {
                    EvaluarIndiceSeco(c0.y, ws, n, deforma, chorro, a, b, f);
                    EvaluarIndiceSeco(c0.z, ws, n, deforma, chorro, a, b, f);
                    EvaluarIndiceSeco(c0.w, ws, n, deforma, chorro, a, b, f);
                    if (c0.w > 0)
                    {
                        EvaluarIndiceSeco(c1.x, ws, n, deforma, chorro, a, b, f);
                        EvaluarIndiceSeco(c1.y, ws, n, deforma, chorro, a, b, f);
                        EvaluarIndiceSeco(c1.z, ws, n, deforma, chorro, a, b, f);
                        EvaluarIndiceSeco(c1.w, ws, n, deforma, chorro, a, b, f);
                    }
                }
            }
        }
        else
        {
            for (int s = 0; s < totalSecas; s++)
                EvaluarIndiceSeco(s + 1, ws, n, deforma, chorro, a, b, f);
        }
    }
    return f;
}

float Cobertura(Frente f)
{
    if (f.zona < 0) return 0.0;
    if (f.tecnica == 0) return smoothstep(0.0, 0.05, f.dentro);
    if (f.tecnica == 1) return smoothstep(0.0, 0.065, f.dentro);
    if (f.tecnica == 2 || f.tecnica == 3) return smoothstep(0.0, 0.016, f.dentro);
    return smoothstep(0.0, 0.032, f.dentro);
}

// Versión para recortar geometría en cualquier pasada.
float CoberturaEn(float3 ws, float3 n) { return Cobertura(BuscarFrente(ws, normalize(n), ddx(ws), ddy(ws))); }

// Consulta sin derivadas de pantalla para la pasada de tinta (mundo 2: acuarela con tinta corrida).
float2 CoberturaTintaCorrida(float3 ws, float3 n)
{
    if (_PSTieneTintaCorrida < 0.5) return 0.0;
    // Corte rectangular XZ: fuera de las zonas de tinta corrida no se lee ninguna textura.
    if (ws.x < _PSTintaCorridaRect.x || ws.x > _PSTintaCorridaRect.z ||
        ws.z < _PSTintaCorridaRect.y || ws.z > _PSTintaCorridaRect.w) return 0.0;

    int total = (int)_PSZonas;
    int totalSecas = (int)_PSZonasSecas;
    float mejor = -100.0;
    float hum = 0.0;

    float cerca = -100.0;
    for (int i = 0; i < total; i++)
    {
        if ((int)round(_PSZonaEstado[i].y) == 1)
            cerca = max(cerca, _PSZona[i].w - distance(ws, _PSZona[i].xyz));
    }

    bool enMapa = false;
    bool desborde = _PSMapaTam.z >= 0.5;
    int4 c0 = int4(0, 0, 0, 0), c1 = int4(0, 0, 0, 0);
    if (totalSecas > 0)
    {
        float2 uvMapa = (ws.xz - _PSMapaRect.xy) * _PSMapaRect.zw;
        enMapa = uvMapa.x >= 0.0 && uvMapa.x < 1.0 && uvMapa.y >= 0.0 && uvMapa.y < 1.0;
        if (enMapa)
        {
            if (!desborde)
            {
                int ix = clamp((int)floor(uvMapa.x * _PSMapaTam.x), 0, (int)_PSMapaTam.x - 1);
                int iz = clamp((int)floor(uvMapa.y * _PSMapaTam.y), 0, (int)_PSMapaTam.y - 1);
                c0 = LeerCeldaSeca(ix * 2, iz);
                if (c0.w > 0) c1 = LeerCeldaSeca(ix * 2 + 1, iz);
                int indices[8] = { c0.x, c0.y, c0.z, c0.w, c1.x, c1.y, c1.z, c1.w };
                for (int s = 0; s < 8; s++)
                {
                    int cod = indices[s];
                    if (cod <= 0) break;
                    int idx = cod - 1;
                    float4 zs = LeerDatoSeco(idx, 0);
                    float d0 = zs.w - distance(ws, zs.xyz);
                    if (d0 >= -3.6 && (int)round(LeerDatoSeco(idx, 1).a) == 1) cerca = max(cerca, d0);
                }
            }
            else
            {
                for (int s = 0; s < totalSecas; s++)
                {
                    float4 zs = LeerDatoSeco(s, 0);
                    float d0 = zs.w - distance(ws, zs.xyz);
                    if (d0 >= -3.6 && (int)round(LeerDatoSeco(s, 1).a) == 1) cerca = max(cerca, d0);
                }
            }
        }
    }
    if (cerca < -3.6) return 0.0;

    // Una sola lectura isotrópica en el plano dominante para la pasada de tinta (sin triplanar ni aniso).
    float2 uvDom = abs(n.y) > 0.65 ? ws.xz : (abs(n.x) > abs(n.z) ? ws.zy : ws.xy);
    float aR = SAMPLE_TEXTURE2D_LOD(_PSPigmento, sampler_PSPigmento, uvDom * 0.12, 2.0).r - 0.5;
    float deforma = aR * 3.0;
    float chorro = smoothstep(0.55, 0.78, SAMPLE_TEXTURE2D_LOD(_PSPigmento, sampler_PSPigmento, float2((ws.x + ws.z) * 0.42, ws.y * 0.015), 1.0).a) * (1.0 - abs(n.y));

    for (int k = 0; k < total; k++)
    {
        if ((int)round(_PSZonaEstado[k].y) != 1) continue;
        float4 z = _PSZona[k];
        if (z.w <= 0.0) continue;
        float d = z.w - distance(ws, z.xyz) + deforma * 1.12 * saturate(z.w * 0.6) + chorro * 1.45 * saturate((z.y - ws.y) * 0.85);
        if (d > mejor) { mejor = d; hum = _PSZonaEstado[k].x; }
    }

    if (enMapa)
    {
        int indices[8] = { c0.x, c0.y, c0.z, c0.w, c1.x, c1.y, c1.z, c1.w };
        int lim = desborde ? totalSecas : 8;
        for (int s = 0; s < lim; s++)
        {
            int cod = desborde ? (s + 1) : indices[s];
            if (cod <= 0) break;
            int idx = cod - 1;
            if ((int)round(LeerDatoSeco(idx, 1).a) != 1) continue;
            float4 z = LeerDatoSeco(idx, 0);
            float d = z.w - distance(ws, z.xyz) + deforma * 1.12 * saturate(z.w * 0.6) + chorro * 1.45 * saturate((z.y - ws.y) * 0.85);
            if (d > mejor) { mejor = d; hum = 0.0; }
        }
    }
    return float2(smoothstep(-0.08, 0.08, mejor), hum);
}

// Mundo 1 — Acuarela: el valor de la grisalla se vuelve densidad de pigmento, así la sombra es color profundo y no gris sucio.
float3 Acuarela(Frente f, float3 pigmento, float valor, float propio, float mancha, float amplio, float fibra)
{
    float borde = exp(-max(f.dentro, 0.0) / 0.07);                              // pigmento empujado hacia la orilla
    float segunda = f.dentro - 0.8 - mancha * 1.6;                              // segunda capa, que llega más tarde
    float capa = smoothstep(0.0, 0.05, segunda);
    float bordeCapa = capa * exp(-max(segunda, 0.0) / 0.06);
    float flor = 1.0 - smoothstep(0.0, 0.022, abs(amplio + mancha * 0.35 - 0.10)); // florecimiento: el agua vuelve y deja una orilla

    float densidad = 0.16 + 1.25 * saturate(1.0 - valor);
    densidad *= 0.70 + 0.45 * capa;
    densidad += borde * 0.80 + bordeCapa * 0.42 + flor * 0.20;
    densidad += f.humedad * 0.35 * exp(-max(f.dentro, 0.0) / 1.2);              // mojado se ve más oscuro
    densidad *= max(0.25, 1.0 + mancha * 1.7 + amplio * 1.9 - fibra * 1.3);                // el pigmento se asienta en los poros
    float3 papel = SRGBToLinear(_PSPapel.rgb);
    float negro = lerp(0.14, 1.0, smoothstep(0.04, 0.40, propio));              // el hierro y la tinta siguen oscuros
    return papel * pow(max(pigmento, 0.012), max(densidad, 0.05)) * negro;
}

// Mundo 2 — Acuarela con tinta corrida: el agua disuelve la tinta de bordes y sombras y la arrastra en velos y escurridos.
float3 AcuarelaTintaCorrida(Frente f, float3 pigmento, float valor, float propio, float charco,
                            float4 pincel, float amplio, float fibra, float3 n)
{
    float mancha = pincel.r;
    float borde = exp(-max(f.dentro, 0.0) / 0.09);
    float segunda = f.dentro - 0.75 - mancha * 1.65;
    float capa = smoothstep(0.0, 0.06, segunda);
    float bordeCapa = capa * exp(-max(segunda, 0.0) / 0.08);
    float flor = 1.0 - smoothstep(0.0, 0.030, abs(amplio + mancha * 0.38 - 0.08));

    float densidad = 0.16 + 1.25 * saturate(1.0 - valor);
    densidad *= 0.70 + 0.46 * capa;
    densidad += borde * 0.92 + bordeCapa * 0.52 + flor * 0.28;
    densidad += f.humedad * 0.42 * exp(-max(f.dentro, 0.0) / 1.35);
    densidad *= max(0.25, 1.0 + mancha * 1.75 + amplio * 2.0 - fibra * 1.35);

    float3 papel = SRGBToLinear(_PSPapel.rgb);
    float negro = lerp(0.14, 1.0, smoothstep(0.04, 0.40, propio));
    float3 base = papel * pow(max(pigmento, 0.012), max(densidad, 0.05)) * negro;

    // Sangrado de tinta en superficie: sale de los charcos de sombra, las zonas oscuras y el frente húmedo.
    float pluma = smoothstep(-0.20, 0.32, mancha * 0.85 + amplio * 0.95 + pincel.a * 0.55);
    float fuenteOscura = saturate(charco * 1.55 + (1.0 - smoothstep(0.16, 0.56, valor)) * 0.50 + borde * 0.65 + bordeCapa * 0.55);
    float sangradoSuperficie = fuenteOscura * pluma * lerp(0.38, 0.58, f.humedad);
    // Hilos verticales de tinta diluida bajando por muros y sacos.
    float chorroTinta = f.chorro * (1.0 - abs(n.y)) * saturate(0.34 + charco * 1.3 + borde * 0.95 + (1.0 - valor) * 0.55) * 0.52;
    float veloTinta = saturate(sangradoSuperficie + chorroTinta);

    float3 tintaDiluida = SRGBToLinear(_PSTinta.rgb * float3(0.86, 0.94, 1.22) + float3(0.02, 0.025, 0.05));
    return lerp(base, base * lerp(float3(1, 1, 1), tintaDiluida * 2.2 + 0.14, 0.82), veloTinta);
}

// Mundos 3 y 4 — Acrílico y acrílico denso: capas opacas y mates, borde de pincel plano y segunda mano visible.
float3 Acrilico(Frente f, float3 ws, float3 n, float3 pigmento, float3 vecino, float valor, float propio,
                float media, float plena, float4 pincel, float4 amplio, float fibra, bool denso, bool esAcento)
{
    float2 uv = CoordenadasPincelPlano(ws, n);
    // Segunda mano cruzada en pasadas escalonadas a pulso (evita aspecto de baldosa regular).
    float2 uv2 = float2(uv.x * 0.83 - uv.y * 0.56, uv.x * 0.56 + uv.y * 0.83);
    uv2.x += amplio.g * 0.18 + pincel.g * 0.07;
    float ancho2 = denso ? 0.72 : 0.52;
    float largo2 = denso ? 2.15 : 1.70;
    float colId = floor(uv2.x / ancho2);
    float despY = Azar1(float3(colId, denso ? 11.7 : 3.9, 5.1)) * 2.7;
    float2 cel = float2(uv2.x / ancho2, uv2.y / largo2 + despY);
    float2 id = floor(cel), fr = frac(cel);

    float azarTrazo = Azar1(float3(id, denso ? 17.3 : 7.1));
    float azarTrazoV = Azar1(float3(id + float2(1.0, 0.0), denso ? 17.3 : 7.1));
    float cubreCel = step(denso ? 0.26 : 0.38, azarTrazo);
    float cubreVec = step(denso ? 0.26 : 0.38, azarTrazoV);

    // Borde recto a los lados del pincel plano, remate arrastrado por cerdas en la punta.
    float costado = smoothstep(0.0, 0.08, fr.x) * smoothstep(0.0, 0.08, 1.0 - fr.x);
    float punta = smoothstep(0.0, 0.16, fr.y + pincel.g * 0.26) * smoothstep(0.0, 0.20, 1.0 - fr.y + pincel.g * 0.30);
    float parcheMano2 = lerp(cubreVec, cubreCel, smoothstep(0.0, 0.07, fr.x)) * punta;
    // Escalón recto de pintura donde la segunda mano monta sobre la primera.
    float cambioCostado = abs(cubreCel - cubreVec) * (1.0 - smoothstep(0.0, 0.075, min(fr.x, 1.0 - fr.x))) * punta;
    float cambioPunta = cubreCel * (1.0 - smoothstep(0.0, 0.09, min(fr.y, 1.0 - fr.y))) * costado;

    float pasoFrente2 = (azarTrazo - 0.5) * (denso ? 0.78 : 0.60) + pincel.g * 0.24;
    float distMano2 = f.dentro - (denso ? 0.68 : 0.85) - pasoFrente2;
    float frenteMano2 = smoothstep(0.0, 0.022, distMano2);
    float bordeFrente2 = frenteMano2 * exp(-max(distMano2, 0.0) / (denso ? 0.060 : 0.045));

    float mano2 = saturate(frenteMano2 * max(parcheMano2, smoothstep(0.26, 0.33, amplio.g + pincel.g * 0.35 + (denso ? 0.18 : 0.04))));
    float labio = saturate(frenteMano2 * (cambioCostado * 0.85 + cambioPunta * 0.45) + bordeFrente2 * 1.15);
    float bordeExt = exp(-max(f.dentro, 0.0) / (denso ? 0.050 : 0.036));

    // Respuesta opaca y mate a las bandas de luz (sin brillo especular ni papel transparente).
    float3 tintaSombra = SRGBToLinear(_PSTinta.rgb * float3(0.95, 1.0, 1.18));
    float3 pigMate = lerp(pigmento, min(pigmento * 1.06 + 0.024, 1.0), denso ? 0.10 : 0.26);
    float3 pigSombra = lerp(pigmento * (denso ? 0.28 : 0.36) + tintaSombra * 0.15, pigmento * 0.72, media);
    float3 colorOpaco = lerp(pigSombra, pigMate, lerp(0.56 * media, 1.0, plena));

    float negro = lerp(denso ? 0.22 : 0.18, 1.0, smoothstep(0.04, 0.36, propio));
    colorOpaco *= negro;

    // Surco plano de cerdas y diente mate ligero (mucho menos poro de papel que la acuarela).
    float cerda = pincel.g * (denso ? 0.34 : 0.22) + amplio.g * (denso ? 0.16 : 0.10);
    float diente = fibra * (denso ? 0.04 : 0.10);
    float3 baseGris = ValorAColor(valor);

    float op1 = saturate((denso ? 0.88 : 0.65) + pincel.g * (denso ? 0.10 : 0.18));
    float3 capa1 = lerp(baseGris, colorOpaco * (0.94 + cerda * 0.65 + diente), op1);

    // La segunda mano satura, cierra los huecos de la primera y desplaza ligeramente el valor.
    float3 pigMano2 = esAcento ? pigmento : lerp(pigmento, vecino, denso ? 0.18 : 0.11);
    float3 pig2Mate = lerp(pigMano2, pigMano2 * pigMano2 * 0.34 + pigMano2 * 0.84, denso ? 0.42 : 0.34);
    float3 pig2Sombra = lerp(pigMano2 * 0.24 + tintaSombra * 0.14, pigMano2 * 0.64, media);
    float3 colorMano2 = lerp(pig2Sombra, pig2Mate, lerp(0.52 * media, 1.0, plena)) * negro;
    colorMano2 *= 1.0 + cerda * 0.90 + diente * 0.5;

    float op2 = saturate((denso ? 0.99 : 0.91) + pincel.g * 0.05);
    float3 final = lerp(capa1, colorMano2, mano2 * op2);

    // Escalón mate de pintura en el borde del pincel plano (más marcado y grueso en el acrílico denso).
    final *= 1.0 - labio * (denso ? 0.24 : 0.13) - bordeExt * (denso ? 0.20 : 0.11);
    if (denso)
        final += labio * 0.05 * plena * (0.35 + pigMate * 0.65) * costado;
    final *= 1.0 - f.humedad * 0.05 * exp(-max(f.dentro, 0.0) / 0.8);
    return final;
}

// Mundo 5 — Óleo sobre Grisalla_Empaste: pinceladas anchas y contadas (18 a 58 cm), color casi plano dentro,
// relieve en bordes y pocas cerdas paralelas (horneado en _PSOleo, sin curvas de nivel), dirección según la forma.
float3 Oleo(Frente f, float3 ws, float3 n, float3 dx, float3 dy, float3 dndx, float3 dndy,
            float azar, float3 luzDir, float luzSombra,
            float3 pigmento, float3 vecino, float3 tercero, float3 pigmentoZ2,
            float valor, float propio, float media, float plena, bool esAcento)
{
    // 1 baldosa de _PSOleo = 2,4 m en el mundo (3 a 8 pinceladas anchas y alargadas por cara de caja).
    const float escOleo = 1.0 / 2.4;

    // Curvatura de la superficie en 1/m (independiente de la distancia): separa planos de volúmenes redondos.
    float curv = (length(dndx) + length(dndy)) / max(length(dx) + length(dy), 1e-4);
    bool esRedondo = curv > 0.75 && abs(n.y) < 0.90;

    float3 T, B;
    float2 uvOleo, duvdx, duvdy;

    if (esRedondo)
    {
        // Envolvente en volúmenes redondos (esferas, cápsulas): las pinceladas abrazan el contorno sin costura.
        float3 rel = ws - OrigenObjeto();
        float radioObj = max(length(rel), 0.22);
        float nRep = max(1.0, round(TWO_PI * radioObj * escOleo));
        float phi = atan2(rel.x, rel.z);
        float sinTh = clamp(rel.y / radioObj, -0.995, 0.995);
        float theta = asin(sinTh);

        // V (dirección del trazo) rodea la forma en azimut; U avanza por latitud.
        uvOleo = float2(theta * radioObj * escOleo + azar * 1.7, (phi / TWO_PI + 0.5) * nRep + azar * 2.3);

        // Derivadas analíticas continuas: evitan cualquier costura de mipmap en el corte -pi/+pi.
        float invR2 = 1.0 / max(dot(rel.xz, rel.xz), 1e-3);
        float dPhiDx = (rel.z * dx.x - rel.x * dx.z) * invR2;
        float dPhiDy = (rel.z * dy.x - rel.x * dy.z) * invR2;
        float invCos = 1.0 / max(sqrt(max(1.0 - sinTh * sinTh, 0.03)), 0.17);
        float dThDx = (dx.y / radioObj) * invCos;
        float dThDy = (dy.y / radioObj) * invCos;
        duvdx = float2(dThDx * radioObj * escOleo, (dPhiDx / TWO_PI) * nRep);
        duvdy = float2(dThDy * radioObj * escOleo, (dPhiDy / TWO_PI) * nRep);

        B = normalize(cross(float3(0, 1, 0), n) + float3(1e-5, 0, 0));
        T = normalize(cross(B, n));
    }
    else if (abs(n.y) >= 0.70)
    {
        // Horizontal en suelos y tejados: barrido largo y sereno como el mar de «cuerpo y noche».
        B = normalize(float3(0.95, 0, 0.31) - n * dot(float3(0.95, 0, 0.31), n));
        T = normalize(cross(n, B));
        float3 pObj = ws + azar * float3(1.73, 0.89, 2.31);
        uvOleo = float2(dot(pObj, T), dot(pObj, B)) * escOleo;
        duvdx = float2(dot(dx, T), dot(dx, B)) * escOleo;
        duvdy = float2(dot(dy, T), dot(dy, B)) * escOleo;
    }
    else
    {
        // Vertical en muros, puertas, postigos y pilares.
        B = normalize(float3(0, 1, 0) - n * n.y);
        T = normalize(cross(B, n));
        float3 pObj = ws + azar * float3(1.73, 0.89, 2.31);
        uvOleo = float2(dot(pObj, T), dot(pObj, B)) * escOleo;
        duvdx = float2(dot(dx, T), dot(dx, B)) * escOleo;
        duvdy = float2(dot(dy, T), dot(dy, B)) * escOleo;
    }

    // Una sola lectura filtrada con mipmap trilineal: sin ruido por píxel ni parpadeo al mover la cámara.
    float4 trazo = SAMPLE_TEXTURE2D_GRAD(_PSOleo, sampler_PSOleo, uvOleo, duvdx, duvdy);
    float2 pend = (trazo.rg - 0.5) * 2.0;
    float crestaTrazo = trazo.b;
    float idTrazo = trazo.a;

    // Relieve limpio y mantecoso en los bordes de cada pincelada y en sus pocas cerdas largas.
    float3 nPasta = normalize(n - (T * pend.x * 0.58 + B * pend.y * 0.58));

    // Variación de color de pincelada a pincelada (casi plana dentro de cada trazo).
    // Los colores vecinos se mezclan solo en el borde húmedo, nunca por ruido en el interior.
    float3 mezclado = pigmento;
    float zonaBorde = exp(-max(f.dentro, 0.0) / 0.58);
    float mezclaVecinoBorde = zonaBorde * smoothstep(0.32, 0.72, idTrazo) * (esAcento ? 0.14 : 0.42);
    mezclado = lerp(mezclado, vecino, mezclaVecinoBorde);

    // Mezcla húmedo sobre húmedo en el borde compartido entre dos zonas de óleo.
    if (f.zona2 >= 0 && f.dentro2 > -0.70)
    {
        float cruce = smoothstep(-0.62, 0.30, f.dentro2 - f.dentro + (idTrazo - 0.5) * 0.65) * 0.58;
        mezclado = lerp(mezclado, pigmentoZ2, cruce);
    }

    // Desplazamiento tonal y cálido/frío limpio por pincelada entera (como los ocres de la montaña).
    float pasoValor = (idTrazo - 0.5) * 0.19;
    float3 matizTrazo = lerp(mezclado * float3(0.95, 0.96, 1.04), mezclado * float3(1.05, 1.01, 0.94), idTrazo);

    // Claroscuro nocturno de Barrio Viejo.
    float3 tintaNoche = SRGBToLinear(_PSTinta.rgb * float3(0.84, 0.94, 1.36));
    float3 pigSombra = lerp(matizTrazo * 0.26 + tintaNoche * 0.11, matizTrazo * 0.68, media);
    float3 colorOleo = lerp(pigSombra, matizTrazo * 1.04, lerp(0.54 * media, 1.0, plena));
    colorOleo *= saturate(1.0 + pasoValor);

    float negro = lerp(0.20, 1.0, smoothstep(0.04, 0.36, propio));
    colorOleo *= negro;

    // Luz direccional sobre los bordes en relieve y las cerdas (interior liso, sin ruido).
    float ndlBase = saturate(dot(n, luzDir));
    float ndlPasta = saturate(dot(nPasta, luzDir));
    float3 luzRelleno = normalize(float3(-luzDir.x, 0.68, -luzDir.z));
    float relieveSombra = (saturate(dot(nPasta, luzRelleno)) - saturate(dot(n, luzRelleno))) * 0.36;
    float relieveLuz = (ndlPasta - ndlBase) * (0.48 + 0.66 * luzSombra) + relieveSombra;
    colorOleo *= saturate(1.0 + relieveLuz * 0.96);

    // Brillo nocturno discreto concentrado únicamente en las crestas de la pincelada.
    float crestaBorde = exp(-max(f.dentro, 0.0) / 0.18);
    float cresta = smoothstep(0.30, 0.88, crestaTrazo + crestaBorde * 0.26);
    float3 vista = normalize(_WorldSpaceCameraPos - ws);
    float3 mitad = normalize(luzDir + vista);
    float satinado = pow(saturate(dot(nPasta, mitad)), lerp(22.0, 38.0, f.humedad))
                   * lerp(0.15, 0.27, f.humedad)
                   * (0.35 + 0.65 * luzSombra)
                   * cresta;
    float3 brilloAceite = lerp(matizTrazo, SRGBToLinear(_PSPapel.rgb), 0.42) * satinado;

    // En la orilla externa la pasta húmeda se posa sobre la grisalla de empaste por pinceladas enteras.
    float3 baseEmpaste = ValorAColor(valor);
    float arrastreGrisalla = exp(-max(f.dentro, 0.0) / 0.20) * smoothstep(0.28, 0.76, 1.0 - idTrazo) * 0.34;
    float opacidad = saturate(0.97 - arrastreGrisalla);
    return lerp(baseEmpaste, colorOleo + brilloAceite, opacidad);
}

#endif
