"""Primitivas físicas compartidas para la síntesis de los mundos 2 a 5.

Reutiliza Tools/sonido/nucleo.py y añade modelado modal, burbujas físicas, fricción
palo-deslizamiento, reflexiones cortas de sala y voz sin palabras basada en aliento y formantes.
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
    pasa_altos,
    pasa_bajos,
    pasa_banda,
    resonador_biquad,
    ruido_espectral_periodico,
    ruido_rosa,
    sumar_circular,
)


def modos_amortiguados(
    n: int,
    excitacion: np.ndarray,
    modos: list[tuple[float, float, float]],
) -> np.ndarray:
    """Banco de resonadores biquad para madera, metal, loza, vidrio o cavidad."""
    out = np.zeros(n, dtype=np.float64)
    for f0, q, peso in modos:
        if 30.0 < f0 < 0.45 * FS:
            out += peso * resonador_biquad(excitacion, f0, q)
    return out


def burbuja_minnaert(f0: float, tau: float, chirp: float, dur_s: float) -> np.ndarray:
    """Burbuja física con deslizamiento ascendente de frecuencia."""
    n = max(16, int(round(dur_s * FS)))
    t = np.arange(n, dtype=np.float64) / FS
    fase = 2.0 * np.pi * f0 * (t + 0.5 * chirp * t * t)
    env = (1.0 - np.exp(-t / 0.0012)) * np.exp(-t / max(tau, 0.004))
    return env * np.sin(fase)


def aplicar_eco_corto(
    x: np.ndarray,
    retardos_ms: list[tuple[float, float]],
    corte_bajos_hz: float = 4200.0,
) -> np.ndarray:
    """Suma reflexiones tempranas filtradas en agudos (galería de vidrio, biblioteca o cámara)."""
    y = np.array(x, dtype=np.float64, copy=True)
    n = len(y)
    suave = pasa_bajos(x, corte_bajos_hz, orden=2)
    for ms, gan in retardos_ms:
        desp = int(round(ms * 1e-3 * FS))
        if 0 < desp < n:
            y[desp:] += gan * suave[: n - desp]
    return y


def tren_friccion_stick_slip(
    n: int,
    tasa_hz: np.ndarray,
    rng: np.random.Generator,
    ancho_pulso_s: float = 0.0022,
) -> np.ndarray:
    """Genera un tren estocástico de micro-deslizamientos sin picos de una sola muestra."""
    fase = np.cumsum(np.clip(tasa_hz, 4.0, 90.0) / FS)
    cruces = np.where(np.floor(fase[1:]) > np.floor(fase[:-1]))[0] + 1
    imp = np.zeros(n, dtype=np.float64)
    lg = max(10, int(round(ancho_pulso_s * FS)))
    forma = np.hanning(lg)
    for c in cruces:
        desp = int(rng.integers(-6, 7))
        pos = min(max(c + desp, 0), n - lg)
        imp[pos : pos + lg] += rng.uniform(0.55, 1.15) * rng.choice([-1.0, 1.0]) * forma
    return imp


def pulso_impacto(
    n: int,
    golpes: list[tuple[float, float, float]],
    rng: np.random.Generator,
    mezcla_ruido: float = 0.35,
) -> np.ndarray:
    """Construye una excitación de impactos cortos (tiempo_s, amplitud, ancho_s)."""
    exc = np.zeros(n, dtype=np.float64)
    for t0, amp, ancho in golpes:
        i0 = int(round(t0 * FS))
        if i0 >= n:
            continue
        lg = max(6, int(round(ancho * FS)))
        pulso = np.hanning(lg) * ((1.0 - mezcla_ruido) + mezcla_ruido * rng.standard_normal(lg))
        fin = min(n, i0 + lg)
        exc[i0:fin] += amp * pulso[: fin - i0]
    return exc


def voz_aliento_sin_palabras(
    dur_s: float,
    f0_ini: float,
    f0_fin: float,
    formantes: list[tuple[float, float, float]],
    nivel_aliento: float,
    rng: np.random.Generator,
    ataque_s: float = 0.14,
    caida_s: float = 0.34,
) -> np.ndarray:
    """Sintetiza una exhalación vocal abierta sin sílabas, acento ni vibrato de coro comercial.

    Usa una fuente glotal suave (armónicos con caída natural 1/k^1.75) y soplo respiratorio
    pasados por un tracto de tres formantes estacionarios suaves.
    """
    n = int(round(dur_s * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = t / max(dur_s, 1e-4)

    # Deriva natural sin vibrato operístico ni afinación coral publicitaria.
    deriva_lenta = pasa_bajos(rng.standard_normal(n), 3.2, orden=2)
    deriva_lenta /= max(float(np.std(deriva_lenta)), 1e-6)
    f_inst = f0_ini + (f0_fin - f0_ini) * (u ** 1.15) + 1.8 * deriva_lenta
    fase = 2.0 * np.pi * np.cumsum(f_inst / FS)

    # Fuente glotal cálida y contenida (sin timbre metálico ni sílabas).
    glotal = np.zeros(n, dtype=np.float64)
    for k in range(1, 14):
        peso = 1.0 / (k ** 1.72)
        glotal += peso * np.sin(k * fase + 0.15 * k)

    # Soplo de aire respiratorio: entra ligeramente antes que la vocal y cierra al final.
    aire = pasa_banda(ruido_rosa(n, rng), 320.0, 2900.0, orden=2)
    env_vocal = envolvente_ar(n, ataque_s, caida_s, curva=1.7)
    env_aire = envolvente_ar(n, max(0.04, ataque_s * 0.55), caida_s * 1.15, curva=1.4)

    fuente = glotal * env_vocal + nivel_aliento * aire * env_aire

    # Tres formantes abiertos y constantes (vocal neutra sin articulación consonántica).
    salida = np.zeros(n, dtype=np.float64)
    for ff, q, peso in formantes:
        salida += peso * resonador_biquad(fuente, ff, q)

    # Ligero componente de soplo labial de aire natural.
    salida += 0.24 * nivel_aliento * pasa_banda(aire, 950.0, 3200.0, orden=2) * env_aire
    salida = pasa_bajos(salida, 3600.0, orden=2)
    return fundido_bordes(salida, 12.0, 36.0)


def pisada_tierra_suelta(
    n: int,
    t0: float,
    intensidad: float,
    rng: np.random.Generator,
    con_piedra: float = 0.22,
) -> np.ndarray:
    """Dibuja una sola pisada orgánica sobre tierra y polvo dentro de un búfer de tamaño n."""
    out = np.zeros(n, dtype=np.float64)
    i0 = int(round(t0 * FS))
    lg = int(round(0.18 * FS))
    if i0 >= n:
        return out
    tt = np.arange(lg, dtype=np.float64) / FS
    rosa = ruido_rosa(lg, rng)

    # Peso blando del pie sobre tierra (graves cortos 75..260 Hz) + arrastre de polvo (600..2600 Hz).
    cuerpo = pasa_banda(rosa, 72.0, 270.0, orden=3) * np.exp(-tt / 0.026) * (1.0 - np.exp(-tt / 0.004))
    polvo = pasa_banda(rng.standard_normal(lg), 580.0, 2650.0, orden=3) * np.exp(-tt / 0.042) * (1.0 - np.exp(-tt / 0.008))
    grano = pasa_banda(rng.standard_normal(lg), 1800.0, 4800.0, orden=2) * np.exp(-tt / 0.018) * con_piedra

    paso = intensidad * (0.95 * cuerpo + 0.42 * polvo + 0.16 * grano)
    fin = min(n, i0 + lg)
    out[i0:fin] += paso[: fin - i0]
    return out
