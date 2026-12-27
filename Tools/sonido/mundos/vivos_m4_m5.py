"""Piezas vivas sintetizadas por código para los 10 usos de los mundos 4 (Ciudad Alta) y 5 (Barrio Viejo).

Cuidados estrictos:
- Voces sin palabras (plaza y postal releída): aliento y vocal abierta sin sílabas, acento ni coro comercial.
- Mundo 5 (fiesta y carnaval): sin instrumentos, ritmos ni timbres de géneros tradicionales o carnavales reales;
  los pasos nunca forman compás regular.
"""

from __future__ import annotations

import math
import os
import sys

_PADRE = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
if _PADRE not in sys.path:
    sys.path.insert(0, _PADRE)

import numpy as np

from nucleo import (
    FS,
    envolvente_ar,
    fundido_bordes,
    normalizar_sonoridad,
    pasa_bajos,
    pasa_banda,
    resonador_biquad,
    ruido_rosa,
)
from sintesis_base import (
    aplicar_eco_corto,
    burbuja_minnaert,
    modos_amortiguados,
    pisada_tierra_suelta,
    pulso_impacto,
    tren_friccion_stick_slip,
    voz_aliento_sin_palabras,
)


# ===========================================================================
# MUNDO 4 · CIUDAD ALTA
# ===========================================================================

# --- Clave Uso 1: quien-cuida-biblioteca (páginas, pluma sobre papel, eco) ---

def _biblioteca_paginas(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40100 + idx * 31)
    dur = [0.64, 0.90, 0.76, 1.02][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Giro limpio de hoja gruesa de archivo y asentamiento suave.
    pico_t = [0.22, 0.34, 0.28, 0.42][idx]
    env = np.exp(-0.5 * ((t - pico_t) / (dur * 0.17)) ** 2)
    hoja = pasa_banda(rng.standard_normal(n), 1350.0, 4800.0, orden=3) * env
    lomo = pasa_banda(ruido_rosa(n, rng), 180.0, 620.0, orden=2) * np.exp(-0.5 * ((t - (pico_t + 0.16)) / 0.06) ** 2)
    sig = aplicar_eco_corto(0.75 * hoja + 0.38 * lomo, [(55.0, 0.22), (128.0, 0.12)], 3200.0)
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 28.0), objetivo_rms_db=-20.4, usar_activo=True)


def _biblioteca_pluma(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40150 + idx * 37)
    dur = [0.58, 0.82, 0.68, 0.94][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    sig = np.zeros(n, dtype=np.float64)

    # 3..5 trazos breves e irregulares de plumilla sobre papel de hilo.
    trazos = [
        [(0.05, 0.16), (0.28, 0.19)],
        [(0.04, 0.14), (0.24, 0.20), (0.52, 0.18)],
        [(0.06, 0.18), (0.31, 0.13), (0.48, 0.12)],
        [(0.04, 0.13), (0.22, 0.18), (0.46, 0.15), (0.68, 0.17)],
    ][idx]
    grano = pasa_banda(rng.standard_normal(n), 2100.0, 6200.0, orden=3)
    papel = pasa_banda(ruido_rosa(n, rng), 750.0, 2100.0, orden=2)
    for t0, w in trazos:
        e = np.exp(-0.5 * ((t - (t0 + w * 0.5)) / (w * 0.32)) ** 2)
        mod = 0.65 + 0.35 * np.sin(2.0 * np.pi * (24.0 + 7.0 * idx) * t)
        sig += e * (0.78 * grano * mod + 0.24 * papel)
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 20.0), objetivo_rms_db=-20.5, usar_activo=True)


def _biblioteca_eco(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40200 + idx * 41)
    dur = [0.88, 1.18, 1.02, 1.32][idx]
    n = int(round(dur * FS))

    # Volumen cerrado con suavidad o paso contenido en la nave alta de la biblioteca, seguido de eco largo.
    exc = pulso_impacto(n, [(0.025, 1.0, 0.016)], rng, 0.28)
    f0 = [156.0, 138.0, 174.0, 148.0][idx]
    cuerpo = modos_amortiguados(n, exc, [(f0, 10.0, 1.15), (f0 * 2.05, 12.0, 0.65), (f0 * 3.4, 11.0, 0.32)])
    cuerpo = pasa_bajos(cuerpo, 2100.0, orden=2)
    sig = aplicar_eco_corto(
        cuerpo,
        [(78.0, 0.42), (168.0, 0.30), (284.0, 0.20), (425.0, 0.13), (590.0, 0.08)],
        corte_bajos_hz=1800.0,
    )
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 42.0), objetivo_rms_db=-20.2, usar_activo=True)


# --- Clave Uso 2: quien-canta-plaza (voces sin palabras, palma en la mano, tiza) ---

def _plaza_voz(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40300 + idx * 43)
    # Aliento y vocal abierta neutra al aire libre, sin sílabas ni coro publicitario.
    especs = [
        (0.96, 212.0, 198.0, [(640.0, 7.5, 1.0), (1180.0, 9.0, 0.62), (2420.0, 11.0, 0.24)], 0.38),
        (1.18, 286.0, 268.0, [(520.0, 7.0, 1.0), (980.0, 8.5, 0.58), (2350.0, 10.0, 0.22)], 0.42),
        (0.88, 176.0, 184.0, [(590.0, 7.2, 1.0), (1320.0, 9.2, 0.55), (2520.0, 11.0, 0.20)], 0.45),
        (1.12, 248.0, 232.0, [(470.0, 6.8, 1.0), (1050.0, 8.8, 0.60), (2280.0, 10.5, 0.22)], 0.40),
    ][idx]
    dur, f_ini, f_fin, formantes, aliento = especs
    sig = voz_aliento_sin_palabras(dur, f_ini, f_fin, formantes, aliento, rng, ataque_s=0.16, caida_s=0.38)
    # Aire muy lejano de plaza abierta (una reflexión sorda corta).
    sig = aplicar_eco_corto(sig, [(86.0, 0.14)], 2200.0)
    return normalizar_sonoridad(sig, objetivo_rms_db=-20.0, usar_activo=True)


def _plaza_palma(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40350 + idx * 47)
    dur = [0.46, 0.68, 0.56, 0.78][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)
    # Palma cálida en la mano (1 o 2 toques sueltos, nunca compás mecánico).
    toques = [
        [(0.016, 1.0)],
        [(0.014, 0.92), (0.29, 0.76)],
        [(0.018, 0.88), (0.19, 0.62)],
        [(0.015, 0.96), (0.43, 0.70)],
    ][idx]
    for t0, amp in toques:
        i0 = int(round(t0 * FS))
        lg = int(round(0.11 * FS))
        tt = np.arange(lg, dtype=np.float64) / FS
        # Micro-rebotes de la piel al juntarse las palmas + cavidad palmar (480..1350 Hz).
        micro = np.zeros(lg, dtype=np.float64)
        for m in range(4):
            mi = int(round(m * 0.0045 * FS))
            ml = int(round(0.006 * FS))
            micro[mi : mi + ml] += (0.85 ** m) * np.hanning(ml) * rng.standard_normal(ml)
        cavidad = modos_amortiguados(lg, micro, [(540.0, 4.5, 1.0), (1120.0, 5.2, 0.75), (2180.0, 4.0, 0.35)])
        palma = (cavidad * np.exp(-tt / 0.022)) + 0.18 * pasa_banda(micro, 1400.0, 3600.0, orden=2)
        fin = min(n, i0 + lg)
        sig[i0:fin] += amp * palma[: fin - i0]
    sig = aplicar_eco_corto(sig, [(64.0, 0.18), (138.0, 0.08)], 2800.0)
    return normalizar_sonoridad(fundido_bordes(sig, 1.5, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


def _plaza_tiza(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40400 + idx * 53)
    dur = [0.64, 0.92, 0.76, 1.06][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Tiza gruesa pintando letras en las losas de piedra de la plaza.
    trazos = [
        [(0.05, 0.46)],
        [(0.04, 0.34), (0.46, 0.36)],
        [(0.05, 0.28), (0.38, 0.30)],
        [(0.04, 0.26), (0.36, 0.24), (0.66, 0.30)],
    ][idx]
    env = np.zeros(n, dtype=np.float64)
    for t0, w in trazos:
        env += np.exp(-0.5 * ((t - (t0 + w * 0.5)) / (w * 0.34)) ** 2)
    piedra = pasa_banda(rng.standard_normal(n), 880.0, 3600.0, orden=3)
    grano = pasa_bajos(np.abs(rng.standard_normal(n)), 85.0, orden=2)
    grano /= max(float(np.mean(grano)), 1e-6)
    tiza = resonador_biquad(piedra, 1620.0 + idx * 140.0, 5.5) * 0.55 + 0.65 * piedra * grano
    sig = tiza * env
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 22.0), objetivo_rms_db=-20.2, usar_activo=True)


# --- Umbral M4: quien-usa-banco (madera que cede) ---

def _banco_asiento(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40500 + idx * 29)
    dur = [0.66, 0.92, 0.78][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Tablón de banco que cede lentamente bajo peso (stick-slip lento y grave).
    tasa = np.linspace(11.0 + idx * 3.0, 24.0 - idx * 2.0, n) + 2.5 * np.sin(2.0 * np.pi * 1.8 * t)
    imp = tren_friccion_stick_slip(n, tasa, rng, 0.0034)
    f0 = [148.0, 128.0, 166.0][idx]
    sig = pasa_bajos(
        modos_amortiguados(n, imp, [(f0, 13.0, 1.2), (f0 * 1.92, 15.0, 0.76), (f0 * 3.25, 14.0, 0.42)]),
        2100.0,
        orden=2,
    ) * envolvente_ar(n, 0.08, 0.24, 1.5)
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 24.0), objetivo_rms_db=-20.0, usar_activo=True)


def _banco_respaldo(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40530 + idx * 31)
    dur = [0.54, 0.74, 0.64][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    tasa = np.linspace(26.0, 10.0 + idx * 2.0, n)
    imp = tren_friccion_stick_slip(n, tasa, rng, 0.0026)
    f0 = [215.0, 192.0, 242.0][idx]
    sig = modos_amortiguados(n, imp, [(f0, 16.0, 1.0), (f0 * 1.76, 18.0, 0.68), (f0 * 2.95, 14.0, 0.36)])
    sig = pasa_bajos(sig, 2600.0, orden=2) * envolvente_ar(n, 0.05, 0.20, 1.4)
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


def _banco_roce(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40560 + idx * 37)
    dur = [0.58, 0.78, 0.66][idx]
    n = int(round(dur * FS))
    exc = pulso_impacto(n, [(0.04, 0.8, 0.015)], rng, 0.35)
    madera = modos_amortiguados(n, exc, [(165.0 + idx * 18.0, 10.0, 0.9), (380.0, 11.0, 0.5)])
    roce = pasa_banda(ruido_rosa(n, rng), 320.0, 1450.0, orden=3) * envolvente_ar(n, 0.08, 0.26, 1.5)
    sig = 0.55 * madera + 0.55 * roce
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 24.0), objetivo_rms_db=-20.2, usar_activo=True)


# --- Desarrollo M4: quien-mantiene-grua (metal que se enfría, cable) ---

def _grua_enfriamiento(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40600 + idx * 29)
    dur = [0.60, 0.84, 0.70][idx]
    n = int(round(dur * FS))
    golpes = [
        [(0.016, 1.0, 0.0022), (0.29, 0.54, 0.0020)],
        [(0.014, 0.92, 0.0022), (0.18, 0.65, 0.0020), (0.48, 0.44, 0.0022)],
        [(0.018, 1.0, 0.0025), (0.36, 0.62, 0.0020)],
    ][idx]
    exc = pulso_impacto(n, golpes, rng, 0.25)
    # Pings metálicos inarmónicos de vigas de hierro contrayéndose al caer la tarde.
    f0 = [580.0, 645.0, 520.0][idx]
    sig = modos_amortiguados(
        n,
        exc,
        [(f0, 38.0, 1.0), (f0 * 2.34, 34.0, 0.72), (f0 * 4.18, 28.0, 0.46), (f0 * 6.52, 22.0, 0.24)],
    )
    return normalizar_sonoridad(fundido_bordes(sig, 1.5, 28.0), objetivo_rms_db=-20.0, usar_activo=True)


def _grua_cable(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40630 + idx * 31)
    dur = [0.80, 1.08, 0.92][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Vibración tensa de cable de acero al viento en la terraza alta.
    f0 = [152.0, 174.0, 136.0][idx]
    env = envolvente_ar(n, 0.14, 0.42, 1.8)
    cuerda = (
        0.90 * np.sin(2.0 * np.pi * f0 * t)
        + 0.52 * np.sin(2.0 * np.pi * (f0 * 2.02) * t) * np.exp(-t / 0.55)
        + 0.32 * np.sin(2.0 * np.pi * (f0 * 3.07) * t) * np.exp(-t / 0.35)
        + 0.18 * np.sin(2.0 * np.pi * (f0 * 4.18) * t) * np.exp(-t / 0.22)
    ) * env
    viento = pasa_banda(ruido_rosa(n, rng), 320.0, 1400.0, orden=2) * env * 0.24
    sig = cuerda + viento
    return normalizar_sonoridad(fundido_bordes(sig, 8.0, 34.0), objetivo_rms_db=-20.0, usar_activo=True)


def _grua_polea(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40660 + idx * 37)
    dur = [0.56, 0.76, 0.64][idx]
    n = int(round(dur * FS))
    exc = pulso_impacto(n, [(0.02, 0.95, 0.006), (0.16, 0.60, 0.005), (0.31, 0.42, 0.006)], rng, 0.30)
    f0 = [395.0, 440.0, 355.0][idx]
    sig = modos_amortiguados(n, exc, [(f0, 20.0, 1.0), (f0 * 1.91, 22.0, 0.68), (f0 * 3.22, 18.0, 0.40), (165.0, 8.0, 0.55)])
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 24.0), objetivo_rms_db=-20.0, usar_activo=True)


# --- Relectura M4: quien-anota-caja (lápiz, etiqueta) ---

def _caja_lapiz(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40700 + idx * 29)
    dur = [0.58, 0.80, 0.68][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    trazos = [
        [(0.04, 0.19), (0.29, 0.22)],
        [(0.03, 0.16), (0.24, 0.18), (0.48, 0.24)],
        [(0.05, 0.24), (0.36, 0.22)],
    ][idx]
    grafito = pasa_banda(rng.standard_normal(n), 1350.0, 4400.0, orden=3)
    sig = np.zeros(n, dtype=np.float64)
    for t0, w in trazos:
        e = np.exp(-0.5 * ((t - (t0 + w * 0.5)) / (w * 0.34)) ** 2)
        sig += e * grafito * (0.70 + 0.30 * np.sin(2.0 * np.pi * (19.0 + idx * 5.0) * t))
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 20.0), objetivo_rms_db=-20.4, usar_activo=True)


def _caja_etiqueta(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40730 + idx * 31)
    dur = [0.50, 0.68, 0.58][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Despegue breve de etiqueta engomada + doblez seco de marbete de cartulina.
    despegue = pasa_banda(rng.standard_normal(n), 950.0, 3900.0, orden=3) * envolvente_ar(n, 0.04, 0.22, 1.6)
    ch = pulso_impacto(n, [(dur * 0.45, 0.88, 0.005)], rng, 0.48)
    cartulina = modos_amortiguados(n, ch, [(720.0, 8.0, 0.8), (1560.0, 9.0, 0.55)])
    sig = 0.65 * despegue + 0.55 * cartulina
    return normalizar_sonoridad(fundido_bordes(sig, 3.0, 20.0), objetivo_rms_db=-20.2, usar_activo=True)


def _caja_madera(idx: int) -> np.ndarray:
    rng = np.random.default_rng(40760 + idx * 37)
    dur = [0.46, 0.62, 0.52][idx]
    n = int(round(dur * FS))
    exc = pulso_impacto(n, [(0.015, 0.95, 0.010), (0.20, 0.52, 0.009)], rng, 0.28)
    f0 = [196.0, 178.0, 218.0][idx]
    sig = pasa_bajos(
        modos_amortiguados(n, exc, [(f0, 12.0, 1.05), (f0 * 2.08, 14.0, 0.68), (f0 * 3.55, 12.0, 0.34)]),
        2400.0,
        orden=2,
    )
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 20.0), objetivo_rms_db=-20.0, usar_activo=True)


# ===========================================================================
# MUNDO 5 · BARRIO VIEJO
# (Sin instrumentos, ritmos ni timbres de géneros o carnavales reales;
#  los pasos jamás forman compás regular.)
# ===========================================================================

# --- Clave Uso 1: quienes-habitan (patio, agua, puerta, mesa — 4 familias x 3) ---

def _habitan_patio(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50100 + idx * 29)
    dur = [0.76, 1.02, 0.88][idx]
    n = int(round(dur * FS))
    # Patio nocturno íntimo: ligero arrastre de silla de madera + aire quieto entre muros.
    tasa = np.linspace(14.0, 24.0 + idx * 4.0, n)
    imp = tren_friccion_stick_slip(n, tasa, rng, 0.0028)
    silla = modos_amortiguados(n, imp, [(185.0 + idx * 20.0, 12.0, 0.85), (420.0, 10.0, 0.45)]) * envolvente_ar(n, 0.08, 0.26, 1.5)
    patio = pasa_banda(ruido_rosa(n, rng), 180.0, 960.0, orden=3) * envolvente_ar(n, 0.14, 0.34, 1.6)
    sig = aplicar_eco_corto(0.62 * silla + 0.46 * patio, [(44.0, 0.24), (96.0, 0.12)], 2200.0)
    return normalizar_sonoridad(fundido_bordes(sig, 6.0, 28.0), objetivo_rms_db=-20.4, usar_activo=True)


def _habitan_agua(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50130 + idx * 31)
    dur = [0.72, 0.98, 0.84][idx]
    n = int(round(dur * FS))
    sig = 0.44 * pasa_banda(ruido_rosa(n, rng), 210.0, 1250.0, orden=3) * envolvente_ar(n, 0.09, 0.30, 1.6)
    # Jarra vertiendo agua tibia en vaso o pila doméstica.
    for _ in range(16 + idx * 5):
        t0 = float(rng.uniform(0.04, dur * 0.78))
        b = float(rng.uniform(0.22, 0.60)) * burbuja_minnaert(
            float(np.exp(rng.uniform(math.log(440.0), math.log(1950.0)))),
            float(rng.uniform(0.012, 0.032)),
            3.1,
            0.13,
        )
        i0 = int(round(t0 * FS))
        fin = min(n, i0 + len(b))
        sig[i0:fin] += b[: fin - i0]
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 26.0), objetivo_rms_db=-20.2, usar_activo=True)


def _habitan_puerta(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50160 + idx * 37)
    dur = [0.68, 0.92, 0.78][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Hoja de puerta doméstica que se abre suavemente (picaporte breve + bisagra tibia de madera).
    clic = pulso_impacto(n, [(0.02, 0.85, 0.004)], rng, 0.25)
    picaporte = modos_amortiguados(n, clic, [(780.0, 18.0, 0.72), (1680.0, 16.0, 0.45), (210.0, 9.0, 0.65)])
    tasa = np.linspace(16.0, 29.0 - idx * 3.0, n)
    imp = tren_friccion_stick_slip(n, tasa, rng, 0.0026)
    bisagra = modos_amortiguados(n, imp, [(240.0 + idx * 24.0, 18.0, 0.85), (520.0 + idx * 35.0, 16.0, 0.52)])
    env_b = np.where(t > 0.08, envolvente_ar(n, 0.14, 0.28, 1.5), 0.0)
    sig = picaporte + 0.72 * bisagra * env_b
    return normalizar_sonoridad(fundido_bordes(sig, 3.0, 26.0), objetivo_rms_db=-20.0, usar_activo=True)


def _habitan_mesa(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50190 + idx * 41)
    dur = [0.54, 0.74, 0.64][idx]
    n = int(round(dur * FS))
    # Vaso/cuenco y mano apoyándose sobre mesa de madera en la sala interior.
    exc_m = pulso_impacto(n, [(0.018, 0.92, 0.012), (0.28, 0.56, 0.010)], rng, 0.24)
    tablero = modos_amortiguados(n, exc_m, [(154.0 + idx * 14.0, 11.0, 1.15), (345.0, 13.0, 0.68), (740.0, 12.0, 0.34)])
    exc_v = pulso_impacto(n, [(0.16, 0.68, 0.003)], rng, 0.18)
    cuenco = modos_amortiguados(n, exc_v, [(1080.0 + idx * 110.0, 24.0, 0.62), (2140.0, 20.0, 0.34)])
    sig = pasa_bajos(tablero + cuenco, 3200.0, orden=2)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 24.0), objetivo_rms_db=-20.0, usar_activo=True)


# --- Clave Uso 2: fiesta-calle (pasos irregulares, cintas, papel) ---

# Tiempos internos deliberadamente no isócronos (sin pulso ni múltiplos regulares).
PASOS_IRREGULARES_FIESTA = [
    [(0.03, 0.92), (0.21, 0.66), (0.64, 0.84)],
    [(0.02, 0.85), (0.43, 0.96), (0.61, 0.62), (0.98, 0.78)],
    [(0.04, 0.90), (0.19, 0.58), (0.53, 0.88)],
    [(0.03, 0.82), (0.37, 0.94), (0.54, 0.64), (0.95, 0.86)],
]


def _fiesta_pasos(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50300 + idx * 43)
    dur = [0.92, 1.24, 0.84, 1.22][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)
    for t0, amp in PASOS_IRREGULARES_FIESTA[idx]:
        sig += pisada_tierra_suelta(n, t0, amp, rng, con_piedra=0.32)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 24.0), objetivo_rms_db=-20.0, usar_activo=True)


def _fiesta_cintas(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50350 + idx * 47)
    dur = [0.72, 1.02, 0.84, 1.14][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Cintas de tela cruzando el aire nocturno: barridos aperiódicos sin compás.
    rosa = ruido_rosa(n, rng)
    flujo = pasa_banda(rosa, 680.0, 3400.0, orden=3)
    brillo = pasa_banda(rng.standard_normal(n), 2100.0, 4800.0, orden=3) * 0.36
    # Modulación de aleteo irregular (dos frecuencias inconmensurables).
    aleteo = 0.52 + 0.30 * np.sin(2.0 * np.pi * (4.3 + 0.6 * idx) * t) + 0.18 * np.sin(2.0 * np.pi * 7.17 * t + 1.3)
    sig = (flujo + brillo) * aleteo * envolvente_ar(n, 0.10, 0.32, 1.6)
    return normalizar_sonoridad(fundido_bordes(sig, 8.0, 28.0), objetivo_rms_db=-20.0, usar_activo=True)


def _fiesta_papel(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50400 + idx * 53)
    dur = [0.64, 0.90, 0.76, 1.02][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Guirnaldas y banderines de papel agitándose al paso de la gente (agudo seco y aéreo).
    papel = pasa_banda(rng.standard_normal(n), 1700.0, 5800.0, orden=3)
    grano = pasa_bajos(np.abs(rng.standard_normal(n)), 65.0, orden=2)
    grano /= max(float(np.mean(grano)), 1e-6)
    ond = 0.50 + 0.32 * np.sin(2.0 * np.pi * (3.1 + 0.5 * idx) * t) + 0.18 * np.sin(2.0 * np.pi * 5.83 * t + 0.9)
    sig = papel * grano * ond * envolvente_ar(n, 0.08, 0.28, 1.5)
    return normalizar_sonoridad(fundido_bordes(sig, 6.0, 24.0), objetivo_rms_db=-20.2, usar_activo=True)


# --- Umbral M5: vecina-fachada (cal, brocha seca) ---

def _fachada_cal(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50500 + idx * 29)
    dur = [0.58, 0.80, 0.68][idx]
    n = int(round(dur * FS))
    # Cal seca raspada y pequeños granos cayendo de la fachada.
    arena = pasa_banda(rng.standard_normal(n), 1350.0, 4900.0, orden=3) * envolvente_ar(n, 0.06, 0.24, 1.5)
    sig = 0.62 * arena
    for _ in range(18 + idx * 6):
        t0 = float(rng.uniform(0.05, dur * 0.82))
        i0 = int(round(t0 * FS))
        lg = max(10, int(round(rng.uniform(0.003, 0.008) * FS)))
        gr = pasa_banda(np.hanning(lg) * rng.standard_normal(lg), 2200.0, 5800.0, orden=2)
        fin = min(n, i0 + lg)
        sig[i0:fin] += float(rng.uniform(0.25, 0.72)) * gr[: fin - i0]
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 20.0), objetivo_rms_db=-20.4, usar_activo=True)


def _fachada_brocha(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50530 + idx * 31)
    dur = [0.64, 0.88, 0.76][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Pasada áspera de brocha seca sobre pared de cal.
    cerda = pasa_banda(rng.standard_normal(n), 720.0, 3200.0, orden=3)
    env = envolvente_ar(n, 0.08, 0.24, 1.4) * (0.48 + 0.52 * np.sin(np.pi * t / dur * (2.0 + 0.4 * idx)) ** 2)
    sig = cerda * env
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 22.0), objetivo_rms_db=-20.2, usar_activo=True)


def _fachada_muro(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50560 + idx * 37)
    dur = [0.46, 0.64, 0.54][idx]
    n = int(round(dur * FS))
    # Toque sobre tabique delgado y puntal de madera tras la fachada copiada.
    exc = pulso_impacto(n, [(0.015, 0.95, 0.011), (0.21, 0.62, 0.010)], rng, 0.28)
    f0 = [168.0, 152.0, 188.0][idx]
    sig = pasa_bajos(
        modos_amortiguados(n, exc, [(f0, 9.0, 1.15), (f0 * 2.12, 11.0, 0.65), (f0 * 3.65, 10.0, 0.30)]),
        2000.0,
        orden=2,
    )
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


# --- Desarrollo M5: comparsa-improvisa (pies y tela, sin pulso regular ni tambores) ---

PASOS_IRREGULARES_CARNAVAL = [
    [(0.02, 0.90), (0.17, 0.64), (0.56, 0.88), (0.81, 0.70)],
    [(0.04, 0.86), (0.42, 0.96), (0.59, 0.62)],
    [(0.03, 0.88), (0.26, 0.72), (0.71, 0.94), (0.89, 0.60)],
]


def _carnaval_pies(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50600 + idx * 29)
    dur = [1.06, 0.86, 1.14][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)
    for t0, amp in PASOS_IRREGULARES_CARNAVAL[idx]:
        sig += pisada_tierra_suelta(n, t0, amp, rng, con_piedra=0.28)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 24.0), objetivo_rms_db=-20.0, usar_activo=True)


def _carnaval_tela(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50630 + idx * 31)
    dur = [0.68, 0.92, 0.80][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Giro libre de tela y banda suelta en el aire nocturno (sin pulso métrico).
    tela = pasa_banda(ruido_rosa(n, rng), 360.0, 2250.0, orden=3)
    ond = 0.48 + 0.34 * np.sin(2.0 * np.pi * (2.9 + 0.5 * idx) * t) + 0.18 * np.sin(2.0 * np.pi * 6.31 * t + 1.1)
    sig = tela * ond * envolvente_ar(n, 0.09, 0.30, 1.5)
    return normalizar_sonoridad(fundido_bordes(sig, 6.0, 26.0), objetivo_rms_db=-20.2, usar_activo=True)


def _carnaval_roce(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50660 + idx * 37)
    dur = [0.54, 0.74, 0.64][idx]
    n = int(round(dur * FS))
    # Ajuste de máscara de papel maché y roce de ropa al improvisar.
    carton = pasa_banda(rng.standard_normal(n), 920.0, 3300.0, orden=3) * envolvente_ar(n, 0.06, 0.22, 1.5)
    exc = pulso_impacto(n, [(0.05, 0.65, 0.008), (0.28, 0.55, 0.007)], rng, 0.40)
    toque = modos_amortiguados(n, exc, [(340.0, 8.0, 0.75), (810.0, 9.0, 0.45)])
    sig = 0.62 * carton + 0.48 * toque
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 20.0), objetivo_rms_db=-20.2, usar_activo=True)


# --- Relectura M5: vendedora-barrio (papel y voz sin palabras) ---

def _postal_papel(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50700 + idx * 29)
    dur = [0.58, 0.78, 0.66][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    cartulina = pasa_banda(rng.standard_normal(n), 1250.0, 4400.0, orden=3)
    env = envolvente_ar(n, 0.05, 0.22, 1.4) * (0.50 + 0.50 * np.sin(np.pi * t / dur * (1.8 + 0.4 * idx)) ** 2)
    apoyo = pasa_banda(ruido_rosa(n, rng), 300.0, 980.0, orden=2) * 0.30 * env
    sig = cartulina * env + apoyo
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 22.0), objetivo_rms_db=-20.2, usar_activo=True)


def _postal_voz(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50730 + idx * 31)
    # Aliento íntimo y vocal suave sin palabras en la noche (una sola voz cercana, sin vibrato ni sílabas).
    especs = [
        (0.92, 224.0, 208.0, [(510.0, 7.2, 1.0), (1040.0, 8.8, 0.56), (2220.0, 10.5, 0.18)], 0.50),
        (1.08, 198.0, 186.0, [(460.0, 6.8, 1.0), (960.0, 8.4, 0.54), (2140.0, 10.0, 0.18)], 0.54),
        (0.84, 242.0, 226.0, [(560.0, 7.5, 1.0), (1160.0, 9.0, 0.52), (2310.0, 10.5, 0.16)], 0.48),
    ][idx]
    dur, f_ini, f_fin, formantes, aliento = especs
    sig = voz_aliento_sin_palabras(dur, f_ini, f_fin, formantes, aliento, rng, ataque_s=0.18, caida_s=0.38)
    return normalizar_sonoridad(sig, objetivo_rms_db=-20.4, usar_activo=True)


def _postal_mesa(idx: int) -> np.ndarray:
    rng = np.random.default_rng(50760 + idx * 37)
    dur = [0.52, 0.70, 0.60][idx]
    n = int(round(dur * FS))
    exc = pulso_impacto(n, [(0.02, 0.82, 0.011), (0.24, 0.46, 0.009)], rng, 0.30)
    mesa = modos_amortiguados(n, exc, [(172.0 + idx * 16.0, 11.0, 1.0), (390.0, 12.0, 0.58)])
    roce = pasa_banda(ruido_rosa(n, rng), 520.0, 2200.0, orden=3) * envolvente_ar(n, 0.06, 0.24, 1.5)
    sig = 0.58 * mesa + 0.52 * roce
    return normalizar_sonoridad(fundido_bordes(sig, 3.0, 22.0), objetivo_rms_db=-20.2, usar_activo=True)


def bancos_mundos_4_y_5() -> dict[int, dict[str, list[tuple[str, int, np.ndarray]]]]:
    """Devuelve {orden_mundo: {idPersona: [(nombre_clip, familia, muestras), ...]}}."""
    return {
        4: {
            "quien-cuida-biblioteca": (
                [(f"vivo_biblioteca_paginas_{i + 1:02d}", 0, _biblioteca_paginas(i)) for i in range(4)]
                + [(f"vivo_biblioteca_pluma_{i + 1:02d}", 1, _biblioteca_pluma(i)) for i in range(4)]
                + [(f"vivo_biblioteca_eco_{i + 1:02d}", 2, _biblioteca_eco(i)) for i in range(4)]
            ),
            "quien-canta-plaza": (
                [(f"vivo_plaza_voz_{i + 1:02d}", 0, _plaza_voz(i)) for i in range(4)]
                + [(f"vivo_plaza_palma_{i + 1:02d}", 1, _plaza_palma(i)) for i in range(4)]
                + [(f"vivo_plaza_tiza_{i + 1:02d}", 2, _plaza_tiza(i)) for i in range(4)]
            ),
            "quien-usa-banco": (
                [(f"vivo_banco_asiento_{i + 1:02d}", 0, _banco_asiento(i)) for i in range(3)]
                + [(f"vivo_banco_respaldo_{i + 1:02d}", 1, _banco_respaldo(i)) for i in range(3)]
                + [(f"vivo_banco_roce_{i + 1:02d}", 2, _banco_roce(i)) for i in range(3)]
            ),
            "quien-mantiene-grua": (
                [(f"vivo_grua_enfriamiento_{i + 1:02d}", 0, _grua_enfriamiento(i)) for i in range(3)]
                + [(f"vivo_grua_cable_{i + 1:02d}", 1, _grua_cable(i)) for i in range(3)]
                + [(f"vivo_grua_polea_{i + 1:02d}", 2, _grua_polea(i)) for i in range(3)]
            ),
            "quien-anota-caja": (
                [(f"vivo_caja_lapiz_{i + 1:02d}", 0, _caja_lapiz(i)) for i in range(3)]
                + [(f"vivo_caja_etiqueta_{i + 1:02d}", 1, _caja_etiqueta(i)) for i in range(3)]
                + [(f"vivo_caja_madera_{i + 1:02d}", 2, _caja_madera(i)) for i in range(3)]
            ),
        },
        5: {
            "quienes-habitan": (
                [(f"vivo_habitan_patio_{i + 1:02d}", 0, _habitan_patio(i)) for i in range(3)]
                + [(f"vivo_habitan_agua_{i + 1:02d}", 1, _habitan_agua(i)) for i in range(3)]
                + [(f"vivo_habitan_puerta_{i + 1:02d}", 2, _habitan_puerta(i)) for i in range(3)]
                + [(f"vivo_habitan_mesa_{i + 1:02d}", 3, _habitan_mesa(i)) for i in range(3)]
            ),
            "fiesta-calle": (
                [(f"vivo_fiesta_pasos_{i + 1:02d}", 0, _fiesta_pasos(i)) for i in range(4)]
                + [(f"vivo_fiesta_cintas_{i + 1:02d}", 1, _fiesta_cintas(i)) for i in range(4)]
                + [(f"vivo_fiesta_papel_{i + 1:02d}", 2, _fiesta_papel(i)) for i in range(4)]
            ),
            "vecina-fachada": (
                [(f"vivo_fachada_cal_{i + 1:02d}", 0, _fachada_cal(i)) for i in range(3)]
                + [(f"vivo_fachada_brocha_{i + 1:02d}", 1, _fachada_brocha(i)) for i in range(3)]
                + [(f"vivo_fachada_muro_{i + 1:02d}", 2, _fachada_muro(i)) for i in range(3)]
            ),
            "comparsa-improvisa": (
                [(f"vivo_carnaval_pies_{i + 1:02d}", 0, _carnaval_pies(i)) for i in range(3)]
                + [(f"vivo_carnaval_tela_{i + 1:02d}", 1, _carnaval_tela(i)) for i in range(3)]
                + [(f"vivo_carnaval_roce_{i + 1:02d}", 2, _carnaval_roce(i)) for i in range(3)]
            ),
            "vendedora-barrio": (
                [(f"vivo_postal_papel_{i + 1:02d}", 0, _postal_papel(i)) for i in range(3)]
                + [(f"vivo_postal_voz_{i + 1:02d}", 1, _postal_voz(i)) for i in range(3)]
                + [(f"vivo_postal_mesa_{i + 1:02d}", 2, _postal_mesa(i)) for i in range(3)]
            ),
        },
    }
